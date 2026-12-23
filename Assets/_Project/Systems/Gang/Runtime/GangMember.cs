using System;
using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Characters;
using MrWashee.Combat;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Gang
{
    /// <summary>
    /// Bir çeteci (greybox). Host'ta kavga sırasında hedef seçer (<see cref="GangTargeting"/>: önce kavgacı, sonra en yakın),
    /// NavMesh ile yürür, menzile girince vurur (<see cref="GangDirector.HitPlayer"/> + geri itme). Vurulması, sersemlemesi
    /// ve dışarı atılması <c>Combat</c>'ın bedenidir (aynı prefab'da <c>CombatBody</c>); kimliğini <see cref="INpcIdentity"/> verir.
    /// Kavga dışında durur ya da çıkışa yürür.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GangMember : NetworkBehaviour, INpcIdentity
    {
        [SerializeField] private NavMeshAgent _agent;

        private readonly List<GangTargetCandidate> _candidates = new List<GangTargetCandidate>();
        private readonly Dictionary<PlayerId, PlayerMovement> _movements = new Dictionary<PlayerId, PlayerMovement>();

        private GangDirector _director;
        private GangWrecking _wrecking;
        private Func<int, Vector3?> _machinePosition;
        private GangConfig _config;
        private Func<PlayerId, bool> _isBrawler;
        private Vector3? _exit;
        private Vector3? _thrownExit;
        private CombatBody _body;
        private float _cooldown;
        private float _retarget;
        private float _windup;
        private bool _swinging;
        private int _comebacks;
        private PlayerId _target;
        private bool _hasTarget;
        private bool _punchLeft;
        private CharacterView _view;

        public int NpcId => ObjectId;

        /// <summary>Devirme görevindeki kimlik (0 "kimse" demek olduğu için ObjectId + 1).</summary>
        private int WreckKey => ObjectId + 1;

        public string TypeId => _config != null ? _config.Settings.MemberTypeId : "gang";

        /// <summary>Host: doğduktan sonra yöneticiye bağlar.</summary>
        public void Setup(GangDirector director, GangConfig config, Func<PlayerId, bool> isBrawler)
        {
            _director = director;
            _config = config;
            _isBrawler = isBrawler ?? (_ => false);
            _cooldown = config != null ? config.AttackCooldownSeconds : 0f; // Kavga başlar başlamaz vurmasın, oyuncu tepki verebilsin.
            _agent = _agent != null ? _agent : GetComponent<NavMeshAgent>();
            _body = GetComponent<CombatBody>();
            if (_agent != null && IsServerInitialized)
            {
                // Prefab'da kapalı (istemcide NavMesh yok); yürütmeyi yalnızca host yapar.
                _agent.enabled = true;
                _agent.Warp(transform.position);
            }
        }

        /// <summary>Host: kavgada makine devirme görevi (docs/11) ve makinenin yeri. İkisi de yoksa devirmez.</summary>
        public void SetWrecking(GangWrecking wrecking, Func<int, Vector3?> machinePosition)
        {
            _wrecking = wrecking;
            _machinePosition = machinePosition;
        }

        /// <summary>Dışarı atılan çeteci kalkınca kavgaya dönmez, buraya yürür.</summary>
        public void SetThrownExit(Vector3 exit) => _thrownExit = exit;

        /// <summary>Host: kavga bitti, çıkışa yürü.</summary>
        public void Leave(Vector3 exit) => _exit = exit;

        private void Update()
        {
            if (!IsServerInitialized || _director == null || _config == null || _agent == null || !_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            if (_body != null && _body.Incapacitated)
            {
                _swinging = false; // Yumruğa başlamışken vurulursa vuruşu yarıda kalır.
                // Sendelerken bekleme süresi işler: yavaş vuran oyuncu karşılık yer. Yere serilen baştan bekler.
                _cooldown = _body.IsDown ? _config.AttackCooldownSeconds : _cooldown - Time.deltaTime;
                return; // Sendeleme / yerde: Combat yönetir.
            }

            var key = BrawlAreas.NpcKey(TypeId, NpcId);
            if (!_exit.HasValue && _thrownExit.HasValue && _director.WasThrownOut(key))
            {
                _exit = _thrownExit;
            }
            else if (_director.TimesThrownOut(key) > _comebacks)
            {
                // Dışarı atıldı ama pes etmedi: kalktı, daha hızlı geri geliyor; yeniden atılabilir.
                _comebacks++;
                _agent.speed *= _config.ComebackSpeedMultiplier;
                if (_body != null)
                {
                    _body.AllowThrowOutAgain();
                }
            }

            if (_exit.HasValue)
            {
                _wrecking?.Release(WreckKey);
                _agent.isStopped = false;
                _agent.SetDestination(_exit.Value);
                return;
            }

            if (_director.Phase != GangPhase.Fighting)
            {
                _agent.isStopped = true;
                return;
            }

            if (TickWrecking())
            {
                return;
            }

            var dt = Time.deltaTime;
            if (_swinging)
            {
                TickSwing(dt);
                return;
            }

            _cooldown -= dt;
            _retarget -= dt;
            if (_retarget <= 0f || !_hasTarget || _director.IsPlayerDown(_target))
            {
                _retarget = _config.RetargetSeconds;
                _hasTarget = PickTarget(out _target);
            }

            if (!_hasTarget || !_movements.TryGetValue(_target, out var movement) || movement == null)
            {
                _agent.isStopped = true;
                _cooldown = _config.AttackCooldownSeconds; // Yerden kalkana hemen vurmasın.
                return;
            }

            var targetPos = movement.transform.position;
            var toTarget = targetPos - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude > _config.AttackRange)
            {
                _agent.isStopped = false;
                _agent.SetDestination(targetPos);
                return;
            }

            _agent.isStopped = true;
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            }

            if (_cooldown <= 0f)
            {
                _cooldown = _config.AttackCooldownSeconds;
                _swinging = true;
                _windup = _config.WindupSeconds;
                RpcSwing(_punchLeft = !_punchLeft);
            }
        }

        /// <summary>Yumruk yolda: süre dolunca hedef hâlâ menzildeyse iner, kaçtıysa ıskalar.</summary>
        private void TickSwing(float dt)
        {
            _windup -= dt;
            if (_windup > 0f)
            {
                return;
            }

            _swinging = false;
            if (_director.IsPlayerDown(_target) || !_movements.TryGetValue(_target, out var movement) || movement == null)
            {
                return;
            }

            var toTarget = movement.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude > _config.AttackRange + _config.MissMargin)
            {
                return;
            }

            movement.ApplyKnockback(toTarget.normalized * _config.HitKnockbackSpeed);
            if (_director.HitPlayer(_target))
            {
                RpcTaunt();
            }
        }

        /// <summary>Herkeste: yere serdiği oyuncuya el sallar.</summary>
        [ObserversRpc(RunLocally = true)]
        private void RpcTaunt()
        {
            _view = _view != null ? _view : GetComponent<CharacterView>();
            if (_view != null)
            {
                _view.Play(CharacterView.Actions.Wave);
            }
        }

        /// <summary>Herkeste: yumruk animasyonu (yalnızca görünüş; vuruşu host zaten uyguladı).</summary>
        [ObserversRpc(RunLocally = true)]
        private void RpcSwing(bool left)
        {
            _view = _view != null ? _view : GetComponent<CharacterView>();
            if (_view != null)
            {
                _view.Play(left ? CharacterView.Actions.PunchL : CharacterView.Actions.PunchR);
            }
        }

        /// <summary>Devirme görevi bu çetecideyse makineye yürür, varınca devirir. Görevle meşgulse <c>true</c>.</summary>
        private bool TickWrecking()
        {
            if (_wrecking == null || _machinePosition == null || !_wrecking.TryTakeJob(WreckKey, out var machine))
            {
                return false;
            }

            var spot = _machinePosition(machine);
            if (!spot.HasValue)
            {
                _wrecking.Release(WreckKey);
                return false;
            }

            var toMachine = spot.Value - transform.position;
            toMachine.y = 0f;
            if (toMachine.magnitude > _config.KnockRange)
            {
                _agent.isStopped = false;
                _agent.SetDestination(spot.Value);
                return true;
            }

            _agent.isStopped = true;
            if (toMachine.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(toMachine.normalized, Vector3.up);
            }

            _wrecking.Knock(WreckKey);
            RpcSwing(false);
            return true;
        }

        private bool PickTarget(out PlayerId target)
        {
            _candidates.Clear();
            _movements.Clear();
            foreach (var avatar in FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
            {
                var movement = avatar.GetComponentInChildren<PlayerMovement>();
                if (movement == null)
                {
                    continue;
                }

                var id = avatar.Id;
                _movements[id] = movement;
                var distance = Vector3.Distance(transform.position, avatar.transform.position);
                _candidates.Add(new GangTargetCandidate(id, _isBrawler(id), _director.IsPlayerDown(id), distance));
            }

            return GangTargeting.TryPick(_candidates, out target);
        }
    }
}
