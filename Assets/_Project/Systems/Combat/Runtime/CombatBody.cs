using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Characters;
using MrWashee.Customers;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Combat
{
    /// <summary>
    /// Bir NPC'nin kavga tarafı (docs/13). Kararı host verir (<see cref="Combatant"/>), durum ağda senkrondur:
    /// sendeleme (kısa itme, NavMesh üzerinde, duvardan geçmez), yere düşme (ragdoll + savrulma), kalkma.
    /// Ragdoll'da yalnızca pelvis ağda gider (istemci yetkili <c>NetworkTransform</c>, sahipsizken host);
    /// uzuvları her makine yerelde simüle eder. Sersemken pelvis <see cref="GrabbableBody"/> ile tutulur ve fırlatılır;
    /// kapının dışına düşen NPC dışarı atılmış sayılır (<see cref="ThrownOut"/>).
    /// </summary>
    public sealed class CombatBody : NetworkBehaviour, IPlayerAttributable
    {
        [SerializeField] private CombatConfig _config;
        [SerializeField] private Ragdoll _ragdoll;
        [Tooltip("Pelvisteki tutulabilir gövde.")]
        [SerializeField] private GrabbableBody _grab;
        [SerializeField] private CustomerAgent _agent;

        private CharacterView _view;
        private DizzyRing _dizzy;
        private readonly SyncVar<CombatState> _state = new SyncVar<CombatState>(CombatState.Standing);

        private readonly Combatant _logic = new Combatant();
        private INpcIdentity _identity;
        private UnityEngine.AI.NavMeshAgent _navAgent;
        private CustomerDirector _director;
        private Vector3 _shoveVelocity;
        private float _shoveLeft;
        private float _pushRecoverLeft;
        private bool _thrownOut;
        private bool _reportedAssault;
        private PlayerTouch _lastHitter;

        /// <summary>Her makinede: bu gövde bir vuruş yedi (ses, parçacık).</summary>
        public event System.Action<CombatBody, HitEffect> HitShown;

        public CombatState State => _state.Value;

        public bool IsDown => _state.Value == CombatState.Down;

        private void Awake()
        {
            _state.OnChange += OnStateChanged;
            _view = GetComponent<CharacterView>();
            _identity = GetComponent<INpcIdentity>();
            _navAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (_ragdoll != null && _config != null)
            {
                _ragdoll.Limit(_config.RagdollMaxSpeed, _config.RagdollMaxPushOut);
            }

            if (_grab != null)
            {
                _grab.PhysicsEnabled = false;
                _grab.GrabEnabled = false;
                _grab.LetGo += OnLetGo;
            }
        }

        private void OnEnable()
        {
            if (_view != null)
            {
                _view.Posed += ShowDizzy;
            }
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                _view.Posed -= ShowDizzy;
            }

            if (_dizzy != null)
            {
                Destroy(_dizzy.gameObject);
                _dizzy = null;
            }
        }

        /// <summary>Yerdeyken ve kalkarken başında ördekler döner (docs/13 "baş dönmesi"). Yalnızca görünüş, her makinede.</summary>
        private void ShowDizzy()
        {
            var dizzy = DizzyOrbit.IsDizzy(_state.Value);
            if (_dizzy == null)
            {
                if (!dizzy || _config == null || _config.Dizzy.Duck == null)
                {
                    return;
                }

                _dizzy = DizzyRing.Create(_view, _config.Dizzy);
            }

            _dizzy.Tick(dizzy, _grab != null && _grab.IsHeldLocally, Time.deltaTime);
        }

        private void OnDestroy()
        {
            _state.OnChange -= OnStateChanged;
            if (_grab != null)
            {
                _grab.LetGo -= OnLetGo;
            }
        }

        private void OnLetGo(Vector3 velocity)
        {
            if (_ragdoll != null)
            {
                _ragdoll.LetGo(velocity);
            }
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            Apply(_state.Value, CombatState.Standing);
        }

        private void OnStateChanged(CombatState previous, CombatState next, bool asServer)
        {
            // Host hem sunucu hem istemci: aynı değişikliği iki kez uygulamasın.
            if (!asServer && IsServerStarted)
            {
                return;
            }

            Apply(next, previous);
        }

        private void Apply(CombatState state, CombatState previous)
        {
            if (state == CombatState.Staggered && previous != CombatState.Staggered && _view != null)
            {
                _view.Play(CharacterView.Actions.Hit);
            }

            var down = state == CombatState.Down;
            if (_ragdoll != null && _ragdoll.Active != down)
            {
                _ragdoll.SetActive(down);
            }

            if (_grab != null)
            {
                _grab.GrabEnabled = down;
                _grab.PhysicsEnabled = down;
            }
        }

        // ---- Host ----

        /// <summary>Host: vuruşu uygular. <paramref name="charge"/> etkin dolum (0-1), <paramref name="direction"/> vuruş yönü.</summary>
        [Server]
        public HitResult ServerHit(HitKind kind, float charge, RoleCombatSettings attacker, Vector3 direction) =>
            ServerHit(kind, charge, attacker, direction, null);

        /// <summary>
        /// Vuranı bilinen vuruş (docs/27): yere serdiyse <see cref="NpcKnockedDownBy"/> yayınlanır, vuran
        /// dışarı atma ve eşya kırma için "son dokunan" olarak tutulur.
        /// </summary>
        [Server]
        public HitResult ServerHit(HitKind kind, float charge, RoleCombatSettings attacker, Vector3 direction, PlayerId? by)
        {
            if (by.HasValue)
            {
                _lastHitter.Record(by.Value, Time.time);
            }

            var settings = _config.Settings;
            var wasDown = _logic.State == CombatState.Down;
            var result = _logic.Hit(kind, charge, attacker, settings);
            var flat = CombatRules.Flat(direction);

            switch (result.Effect)
            {
                case HitEffect.Shove:
                case HitEffect.Stagger:
                    SuspendWalking(true);
                    var shoveTime = Mathf.Max(0.05f, settings.StaggerSeconds * 0.5f);
                    _shoveVelocity = flat * (result.ShoveDistance / shoveTime);
                    _shoveLeft = shoveTime;
                    if (result.Effect == HitEffect.Stagger)
                    {
                        _state.Value = CombatState.Staggered;
                    }
                    else
                    {
                        _pushRecoverLeft = settings.StaggerSeconds;
                    }

                    break;
                case HitEffect.Knockdown:
                    if (!wasDown)
                    {
                        SuspendWalking(false);
                        _shoveLeft = 0f;
                        _pushRecoverLeft = 0f;
                        _state.Value = CombatState.Down;
                        Apply(CombatState.Down, CombatState.Standing);
                        if (by.HasValue && NpcKey(out var downKey))
                        {
                            Publish(new NpcKnockedDownBy(downKey, by.Value));
                        }
                    }

                    // Tutulan (başka makinenin simüle ettiği) gövdeye kuvvet uygulanamaz; yalnızca serbestken savrulur.
                    if (_grab == null || _grab.SimulatesPhysics)
                    {
                        _ragdoll.Launch(flat * result.LaunchSpeed + Vector3.up * _config.LaunchUpSpeed);
                    }

                    break;
            }

            if (result.Effect != HitEffect.None)
            {
                RpcHit(result.Effect);
            }

            if (result.Damaging)
            {
                Publish(new BrawlHappened(BrawlScale.Small, BrawlAreas.ToLocationId(AreaOf(transform.position))));
                if (!_reportedAssault && _agent != null && Director() != null)
                {
                    _reportedAssault = true;
                    _director.ReportAssaulted(_agent.CustomerId);
                }
            }

            return result;
        }

        [ObserversRpc]
        private void RpcHit(HitEffect effect) => HitShown?.Invoke(this, effect);

        private void Update()
        {
            if (_ragdoll != null && _grab != null)
            {
                _ragdoll.HoldUp(_grab.IsHeld, _grab.IsHeldLocally);
            }

            if (!IsServerInitialized || _config == null)
            {
                return;
            }

            var dt = Time.deltaTime;
            if (_shoveLeft > 0f)
            {
                Shove(_shoveVelocity * dt);
                _shoveLeft -= dt;
            }

            if (_pushRecoverLeft > 0f)
            {
                _pushRecoverLeft -= dt;
                if (_pushRecoverLeft <= 0f && _logic.State == CombatState.Standing)
                {
                    ResumeWalking();
                }
            }

            if (_logic.State == CombatState.Down && _ragdoll != null
                && CombatRules.IsLost(_ragdoll.PelvisPosition, transform.position, _config.LostDrop))
            {
                BringBack();
            }

            var held = _grab != null && _grab.HolderClientId >= 0;
            var resting = _ragdoll == null || _ragdoll.PelvisSpeed < _config.RestSpeed;
            var transition = _logic.Tick(dt, held, resting, _config.Settings);

            if (_logic.State == CombatState.Down)
            {
                CheckThrownOut();
            }

            switch (transition)
            {
                case CombatTransition.Recovered:
                    _state.Value = CombatState.Standing;
                    ResumeWalking();
                    break;
                case CombatTransition.StartedGettingUp:
                    StandUpWhereTheBodyLies();
                    _state.Value = CombatState.GettingUp;
                    break;
                case CombatTransition.StoodUp:
                    _state.Value = CombatState.Standing;
                    ResumeWalking();
                    break;
            }
        }

        /// <summary>Dünyadan düşen beden kökün (yere serildiği yerin) üstüne döner; oradan normal kalkar (#177).</summary>
        private void BringBack()
        {
            if (_grab != null && _grab.Owner.IsValid)
            {
                _grab.ServerReclaim();
            }

            _ragdoll.RestorePose();
        }

        /// <summary>Kök, pelvisin düştüğü yere taşınır; ragdoll kapanınca beden orada ayağa kalkar.</summary>
        private void StandUpWhereTheBodyLies()
        {
            if (_grab != null && _grab.Owner.IsValid)
            {
                _grab.ServerReclaim();
            }

            if (_ragdoll == null)
            {
                return;
            }

            var pelvis = _ragdoll.PelvisPosition;
            var ground = new Vector3(pelvis.x, transform.position.y, pelvis.z);
            if (UnityEngine.AI.NavMesh.SamplePosition(ground, out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas))
            {
                ground = hit.position;
            }

            var yaw = Quaternion.Euler(0f, _ragdoll.Pelvis != null ? _ragdoll.Pelvis.rotation.eulerAngles.y : transform.eulerAngles.y, 0f);
            transform.SetPositionAndRotation(ground, yaw);
            _ragdoll.SetActive(false);
        }

        /// <summary>Host: bu gövde bir daha dışarı atılırsa yeniden <see cref="ThrownOut"/> yayınlansın (geri dönen çeteci).</summary>
        public void AllowThrowOutAgain() => _thrownOut = false;

        private void CheckThrownOut()
        {
            if (_thrownOut || _ragdoll == null || Director() == null || !_director.TryGetDoor(out var door))
            {
                return;
            }

            if (!CombatRules.IsOutside(_ragdoll.PelvisPosition, door, _config.ThrownOutMargin))
            {
                return;
            }

            _thrownOut = true;
            var thrown = false;
            if (_agent != null)
            {
                if (_director.ThrowOut(_agent.CustomerId))
                {
                    Publish(new ThrownOut(BrawlAreas.NpcKey(TypeId, _agent.CustomerId)));
                    thrown = true;
                }
            }
            else if (_identity != null)
            {
                // Müşteri olmayan NPC (ör. çeteci, #17): akışta kaydı yok, olayı yalnızca Combat yayınlar.
                Publish(new ThrownOut(BrawlAreas.NpcKey(TypeId, _identity.NpcId)));
                thrown = true;
            }

            // Ödül ekranı (docs/27): atanı biliniyorsa ek olay.
            if (thrown && NpcKey(out var key) && TryGetResponsiblePlayer(Time.time, _config.AttributionWindowSeconds, out var by))
            {
                Publish(new NpcThrownOutBy(key, by));
            }
        }

        /// <summary>
        /// Host: bu NPC'nin "kimin işi" olduğu (docs/27): şu an ya da yakın zamanda tutan/fırlatan, yoksa son vuran.
        /// </summary>
        public bool TryGetResponsiblePlayer(float now, float windowSeconds, out PlayerId player)
        {
            if (_grab != null && _grab.TryGetResponsiblePlayer(now, windowSeconds, out player))
            {
                return true;
            }

            return _lastHitter.TryGet(now, windowSeconds, out player);
        }

        private bool NpcKey(out string key)
        {
            if (_agent != null)
            {
                key = BrawlAreas.NpcKey(TypeId, _agent.CustomerId);
                return true;
            }

            if (_identity != null)
            {
                key = BrawlAreas.NpcKey(TypeId, _identity.NpcId);
                return true;
            }

            key = null;
            return false;
        }

        private BrawlArea AreaOf(Vector3 position)
        {
            if (Director() == null || !_director.TryGetDoor(out var door))
            {
                return BrawlArea.Laundromat;
            }

            return CombatRules.AreaOf(position, door, _director.Curtain);
        }

        private string TypeId
        {
            get
            {
                if (_agent != null && !string.IsNullOrEmpty(_agent.TypeId))
                {
                    return _agent.TypeId;
                }

                return _identity != null && !string.IsNullOrEmpty(_identity.TypeId) ? _identity.TypeId : "unknown";
            }
        }

        // ---- Yürüyüş: müşteride CustomerAgent, diğer NPC'lerde (çeteci) doğrudan NavMeshAgent ----

        private bool _navSuspended;

        private void SuspendWalking(bool keepAgent)
        {
            if (_agent != null)
            {
                _agent.Suspend(keepAgent);
                return;
            }

            if (_navAgent == null || !_navAgent.enabled)
            {
                return;
            }

            _navSuspended = true;
            if (_navAgent.isOnNavMesh)
            {
                _navAgent.isStopped = true;
                _navAgent.velocity = Vector3.zero;
            }

            if (!keepAgent)
            {
                _navAgent.enabled = false;
            }
        }

        private void Shove(Vector3 delta)
        {
            if (_agent != null)
            {
                _agent.Shove(delta);
            }
            else if (_navAgent != null && _navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.Move(delta);
            }
        }

        private void ResumeWalking()
        {
            if (_agent != null)
            {
                _agent.Resume(transform.position);
                return;
            }

            if (_navAgent == null || !_navSuspended)
            {
                return;
            }

            _navSuspended = false;
            _navAgent.enabled = true;
            if (_navAgent.isOnNavMesh || _navAgent.Warp(transform.position))
            {
                _navAgent.isStopped = false;
            }
        }

        /// <summary>Kavga yüzünden yürüyemiyor (sendeliyor, yerde, kalkıyor). NPC'nin kendi yapay zekâsı bu sırada hedef vermemeli.</summary>
        public bool Incapacitated => _state.Value != CombatState.Standing || _shoveLeft > 0f;

        private CustomerDirector Director()
        {
            if (_director == null)
            {
                _director = FindFirstObjectByType<CustomerDirector>();
            }

            return _director;
        }

        private void Publish<T>(T gameEvent) where T : struct, IGameEvent
        {
            var bus = Director() != null ? _director.Bus : null;
            bus?.Publish(gameEvent);
        }

#if UNITY_EDITOR
        public void EditorSetup(CombatConfig config, Ragdoll ragdoll, GrabbableBody grab, CustomerAgent agent)
        {
            _config = config;
            _ragdoll = ragdoll;
            _grab = grab;
            _agent = agent;
        }
#endif
    }
}
