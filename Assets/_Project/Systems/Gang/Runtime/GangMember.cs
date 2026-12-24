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
    /// NavMesh ile yürür, menzile girince vurur (<see cref="GangDirector.HitPlayer"/> + geri itme). Yumruğun zamanı ve değdiği
    /// yer <see cref="GangSwing"/>'de: vuruş inerken eli oyuncuda ya da makinededir. Vurulması, sersemlemesi
    /// ve dışarı atılması <c>Combat</c>'ın bedenidir (aynı prefab'da <c>CombatBody</c>); kimliğini <see cref="INpcIdentity"/> verir.
    /// Kavgadan önce sokaktan girip kapı içindeki yerinde bekler, bitince çıkışa yürür.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GangMember : NetworkBehaviour, INpcIdentity
    {
        /// <summary>Yerine bundan yakınsa varmış sayılır (m).</summary>
        private const float StandSlack = 0.12f;

        /// <summary>Bundan yavaşsa durmuş ya da önü kapalı sayılır (m/sn).</summary>
        private const float StillSpeed = 0.15f;

        private static readonly Collider[] Around = new Collider[16];

        [SerializeField] private NavMeshAgent _agent;

        private readonly List<GangTargetCandidate> _candidates = new List<GangTargetCandidate>();
        private readonly Dictionary<PlayerId, PlayerMovement> _movements = new Dictionary<PlayerId, PlayerMovement>();

        private GangDirector _director;
        private GangWrecking _wrecking;
        private Func<int, Pose?> _machinePose;
        private GangConfig _config;
        private Func<PlayerId, bool> _isBrawler;
        private Pose? _post;
        private Vector3? _exit;
        private Vector3? _thrownExit;
        private CombatBody _body;
        private float _cooldown;
        private float _retarget;
        private readonly GangSwing _swing = new GangSwing();
        private bool _swingAtMachine;
        private Pose _machine;
        private int _comebacks;
        private PlayerId _target;
        private bool _hasTarget;
        private bool _punchLeft;
        private CharacterView _view;

        public int NpcId => ObjectId;

        /// <summary>Devirme görevindeki kimlik (0 "kimse" demek olduğu için ObjectId + 1).</summary>
        private int WreckKey => ObjectId + 1;

        public string TypeId => _config != null ? _config.Settings.MemberTypeId : "gang";

        /// <summary>Herkes: çeteciler aynı yüz ve kıyafetle gelmez; kimlik ağda zaten var, ayrıca bir şey gönderilmez.</summary>
        public override void OnStartNetwork()
        {
            _view = _view != null ? _view : GetComponent<CharacterView>();
            if (_view != null && !string.IsNullOrEmpty(_view.LookId))
            {
                _view.SetLook(CharacterSet.Key(_view.LookId, ObjectId));
            }
        }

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
        public void SetWrecking(GangWrecking wrecking, Func<int, Pose?> machinePose)
        {
            _wrecking = wrecking;
            _machinePose = machinePose;
        }

        /// <summary>Host: kavgadan önce beklediği yer.</summary>
        public void SetPost(Pose post) => _post = post;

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
                _swing.Cancel(); // Yumruğa başlamışken vurulursa vuruşu yarıda kalır.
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
                _swing.Cancel();
                _wrecking?.Release(WreckKey);
                _agent.isStopped = false;
                _agent.SetDestination(_exit.Value);
                return;
            }

            var dt = Time.deltaTime;
            if (_director.Phase != GangPhase.Fighting)
            {
                _swing.Cancel();
                WaitAtPost(dt);
                return;
            }

            if (_swing.Active)
            {
                TickSwing(dt);
                return;
            }

            if (TickWrecking(dt))
            {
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
            TurnTo(targetPos, dt);
            if (_cooldown <= 0f)
            {
                _cooldown = _config.AttackCooldownSeconds;
                BeginSwing(false);
            }
        }

        private void WaitAtPost(float dt)
        {
            if (!_post.HasValue || Near(_post.Value.position, StandSlack))
            {
                _agent.isStopped = true;
                transform.rotation = _post.HasValue
                    ? Quaternion.RotateTowards(transform.rotation, _post.Value.rotation, _config.TurnSpeed * dt)
                    : transform.rotation;
                return;
            }

            _agent.isStopped = false;
            _agent.SetDestination(_post.Value.position);
        }

        private bool Near(Vector3 point, float distance)
        {
            var gap = point - transform.position;
            gap.y = 0f;
            return gap.magnitude <= distance;
        }

        private void TurnTo(Vector3 point, float dt)
        {
            var to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), _config.TurnSpeed * dt);
            }
        }

        private void BeginSwing(bool atMachine)
        {
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero; // Vururken kaymaz.
            _view = _view != null ? _view : GetComponent<CharacterView>();
            var reach = _view != null ? _view.StrikeReachSeconds : 0f;
            _swingAtMachine = atMachine;
            _swing.Begin(_config.WindupSeconds, reach);
            RpcWindUp(_punchLeft = !_punchLeft, _config.WindupSeconds);
        }

        /// <summary>
        /// Yumruk yolda: hedefe döner; el tam vaktinde uzanır, süre dolunca hedef hâlâ menzildeyse vuruş iner, kaçtıysa ıskalar.
        /// </summary>
        private void TickSwing(float dt)
        {
            PlayerMovement movement = null;
            var reachable = _swingAtMachine;
            var point = _swingAtMachine ? MachinePoint : default;
            if (!_swingAtMachine && !_director.IsPlayerDown(_target) && _movements.TryGetValue(_target, out movement) && movement != null)
            {
                var player = movement.transform.position;
                point = GangSwing.OnPlayer(transform.position, player, _config.PunchPoint.x, _config.PunchPoint.y);
                player.y = transform.position.y;
                reachable = Vector3.Distance(player, transform.position) <= _config.AttackRange + _config.MissMargin;
            }

            if (reachable)
            {
                TurnTo(point, dt);
            }

            var step = _swing.Tick(dt);
            if ((step & GangSwing.Step.Strike) != 0)
            {
                RpcStrike(_punchLeft, reachable, point);
            }

            if ((step & GangSwing.Step.Land) == 0 || !reachable)
            {
                return;
            }

            if (_swingAtMachine)
            {
                _wrecking?.Knock(WreckKey);
                return;
            }

            var push = movement.transform.position - transform.position;
            push.y = 0f;
            movement.ApplyKnockback(push.normalized * _config.HitKnockbackSpeed);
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

        /// <summary>Herkeste: yumruk kurulur (yalnızca görünüş).</summary>
        [ObserversRpc(RunLocally = true)]
        private void RpcWindUp(bool left, float seconds)
        {
            _view = _view != null ? _view : GetComponent<CharacterView>();
            if (_view != null)
            {
                _view.WindUp(left, seconds);
            }
        }

        /// <summary>Herkeste: el hedefe uzanır (yalnızca görünüş; vuruşu host uygular). Hedef kaçtıysa boşa sallar.</summary>
        [ObserversRpc(RunLocally = true)]
        private void RpcStrike(bool left, bool reaches, Vector3 point)
        {
            _view = _view != null ? _view : GetComponent<CharacterView>();
            if (_view != null)
            {
                _view.Strike(left, !left, reaches ? point : (Vector3?)null);
            }
        }

        private Vector3 MachinePoint => GangSwing.OnMachine(transform.position, _machine, _config.MachineFront, _config.MachinePunchHeight);

        /// <summary>
        /// Devirme görevi bu çetecideyse makinenin önüne, kolunun tam uzandığı yere yürür ve vurur; önünde müşteri varsa yanından.
        /// Makine yumruk inince devrilir. Görevle meşgulse <c>true</c>.
        /// </summary>
        private bool TickWrecking(float dt)
        {
            if (_wrecking == null || _machinePose == null || !_wrecking.TryTakeJob(WreckKey, out var machine))
            {
                return false;
            }

            var pose = _machinePose(machine);
            if (!pose.HasValue)
            {
                _wrecking.Release(WreckKey);
                return false;
            }

            _machine = pose.Value;
            var stand = MachineStand();
            var blocked = Near(_machine.position, _config.KnockRange) && _agent.velocity.magnitude < StillSpeed;
            if (!Near(stand, StandSlack) && !blocked)
            {
                _agent.isStopped = false;
                _agent.SetDestination(stand);
                return true;
            }

            TurnTo(MachinePoint, dt);
            BeginSwing(true);
            return true;
        }

        /// <summary>Makinenin tam önü; orada biri duruyorsa kendine yakın boş yanı.</summary>
        private Vector3 MachineStand()
        {
            var front = GangSwing.BeforeMachine(_machine, _config.MachineStand);
            if (IsFree(front))
            {
                return front;
            }

            var near = (Quaternion.Inverse(_machine.rotation) * (transform.position - _machine.position)).x >= 0f ? 1f : -1f;
            var beside = GangSwing.BeforeMachine(_machine, _config.MachineStand, near * _config.MachineSide);
            var other = GangSwing.BeforeMachine(_machine, _config.MachineStand, -near * _config.MachineSide);
            return IsFree(beside) || !IsFree(other) ? beside : other;
        }

        private bool IsFree(Vector3 spot)
        {
            var found = Physics.OverlapSphereNonAlloc(spot + Vector3.up * _config.MachinePunchHeight, _agent.radius, Around);
            for (var i = 0; i < found; i++)
            {
                var body = Around[i].GetComponentInParent<CombatBody>();
                if (body != null && body != _body)
                {
                    return false;
                }
            }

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
