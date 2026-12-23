using System;
using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekan kedisi (#145, docs/30): <see cref="CatBrain"/>'i host'ta yürütür, durumu tamponlu <c>ObserversRpc</c> ile yollar;
    /// istemci aynı yolu aynı <see cref="CatBody"/> ile kendisi yürür, host ara ara ne kadar yürüdüğünü söyler. E ile sevilir
    /// (<see cref="CatPetted"/>). Polis (müşteri türü <c>cop</c>) içerideyken dolabın önünde oturur. Rafta yakındaki ağ fizik
    /// nesnelerini (ör. şişe) hafifçe iter; kırılıp kırılmayacağına o nesnenin sistemi (Props) karar verir. Kediye vurulamaz.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class CatController : NetworkBehaviour, IInteractable
    {
        /// <summary>Animatördeki zıplama durumu; klibin anını <see cref="CatBody"/> verir.</summary>
        public const string JumpState = "Jumping";

        [SerializeField] private CatConfig _config;

        [Tooltip("Görünüş (poz için ölçeklenir/eğilir).")]
        [SerializeField] private Transform _visual;

        [Tooltip("Model animasyonu (durum adları CatState ile aynı). Boşsa greybox poz.")]
        [SerializeField] private Animator _animator;

        [Tooltip("Durumlar arası geçiş (sn).")]
        [SerializeField, Min(0f)] private float _poseBlend = 0.25f;

        [SerializeField] private string _promptKey = "venue.cat.pet";

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly HashSet<int> _copsInside = new HashSet<int>();
        private EventBus _bus;
        private float _syncTimer;
        private CatBody _body;
        private float _poseTime;
        private CatState _shownState = (CatState)byte.MaxValue;

        /// <summary>Host: kedinin aklı; istemcide null.</summary>
        public CatBrain Brain { get; private set; }

        /// <summary>Host'ta aklın bedeni, istemcide kendi yürüttüğü.</summary>
        private CatBody Body => Brain != null ? Brain.Body
            : _body = _body ?? (_config != null && _config.Spots.Count > 0
                ? new CatBody(_config.CreateRules(), _config.Spots, _config.Obstacles, _config.Door)
                : null);

        public CatState State { get; private set; }

        public new bool IsHost { get; private set; }

        public string PromptKey => _promptKey;

        public bool CanInteract(PlayerId actor) => true;

        /// <summary>Oturum başlarken (Session). Host kediyi yürütür; istemci yalnızca gösterir.</summary>
        public void Bind(EventBus bus, bool isHost, System.Random random)
        {
            Unbind();
            _bus = bus;
            IsHost = isHost;
            if (!isHost || _config == null || _config.Spots.Count == 0)
            {
                return;
            }

            Brain = new CatBrain(_config.CreateRules(), _config.Spots, random, _config.StartSpot, _config.Obstacles, _config.Door,
                VenueRoomState.IsOpen);
            Brain.Changed += OnChanged;
            Brain.Knocked += OnKnocked;
            Show(Brain.Body);
            if (bus != null)
            {
                _subscriptions.Add(bus.Subscribe<CustomerArrived>(e => OnCop(e.TypeId, e.CustomerId, true)));
                _subscriptions.Add(bus.Subscribe<CustomerLeft>(e => OnCop(e.TypeId, e.CustomerId, false)));
                _subscriptions.Add(bus.Subscribe<DayStarted>(_ => ClearCops()));
            }

            OnChanged();
        }

        /// <summary>Yalnızca host (PlayerInteractor doğrular).</summary>
        public void Interact(PlayerId actor)
        {
            if (Brain == null || !Brain.Pet())
            {
                return;
            }

            _bus?.Publish(new CatPetted(actor));
        }

        private void OnCop(string typeId, int customerId, bool inside)
        {
            if (typeId != CustomerTypeIds.Cop)
            {
                return;
            }

            if (inside)
            {
                _copsInside.Add(customerId);
            }
            else
            {
                _copsInside.Remove(customerId);
            }

            Brain.SetCopInside(_copsInside.Count > 0);
        }

        private void ClearCops()
        {
            _copsInside.Clear();
            Brain?.SetCopInside(false);
        }

        private void OnChanged()
        {
            State = Brain.State;
            if (IsServerInitialized)
            {
                RpcState((byte)Brain.State, Brain.Position, Brain.Body.Yaw, Brain.SpotIndex);
            }
        }

        private void OnKnocked(int spotIndex)
        {
            var spot = _config.Spots[spotIndex].Position;
            var pushed = 0;
            var seen = new HashSet<Rigidbody>();
            foreach (var hit in Physics.OverlapSphere(spot, _config.KnockRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var body = hit.attachedRigidbody;
                if (body == null || body.isKinematic || !seen.Add(body) || body.GetComponentInParent<NetworkObject>() == null
                    || body.GetComponent<CharacterController>() != null)
                {
                    continue;
                }

                var away = body.worldCenterOfMass - spot;
                away.y = 0f;
                if (away.sqrMagnitude < 0.0001f)
                {
                    away = transform.forward;
                }

                body.AddForce(away.normalized * _config.KnockImpulse, ForceMode.Impulse);
                pushed++;
            }

            _bus?.Publish(new CatKnockedItem(spotIndex, pushed));
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (Brain != null)
            {
                Brain.Tick(dt);
                _syncTimer -= dt;
                if (_syncTimer <= 0f && Brain.Body.Walking && IsServerInitialized)
                {
                    _syncTimer = _config.SyncInterval;
                    RpcWalked(Brain.Body.Walked);
                }
            }
            else
            {
                _body?.Tick(dt); // Host'un durumu gelince kurulur.
            }

            var body = Brain != null ? Brain.Body : _body;
            if (body != null)
            {
                Show(body);
            }

            Pose(dt, body);
        }

        private void Show(CatBody body) => transform.SetPositionAndRotation(body.Position, Quaternion.Euler(-body.Pitch, body.Yaw, 0f));

        /// <summary>Greybox poz: uyurken kıvrılır, nöbette dik oturur, rafta öne eğilir, sevilince hafif sallanır.</summary>
        private void Pose(float dt, CatBody body)
        {
            if (_animator != null)
            {
                if (body != null && body.Hopping && _animator.isActiveAndEnabled)
                {
                    // Klibin anı zıplamadan gelir: çömelirken başı, havadayken ortası, konarken yere bastığı an.
                    var clip = _config.JumpClip;
                    _animator.Play(JumpState, 0, body.InAir ? Mathf.Lerp(clip.x, clip.y, body.Air) : clip.x * body.Crouch);
                    _shownState = (CatState)byte.MaxValue;
                }
                else
                {
                    // İstemci host'tan önce varabilir: durum gelene kadar olduğu yerde adım atmaz.
                    var shown = State == CatState.Walking && body != null && !body.Walking ? CatState.Idle : State;
                    if (_shownState != shown)
                    {
                        _shownState = shown;
                        _animator.CrossFadeInFixedTime(shown.ToString(), _poseBlend);
                    }
                }

                return;
            }

            if (_visual == null)
            {
                return;
            }

            _poseTime += dt;
            var scale = Vector3.one;
            var tilt = 0f;
            switch (State)
            {
                case CatState.Sleeping:
                    scale = new Vector3(1.15f, 0.6f, 0.8f);
                    break;
                case CatState.Guarding:
                    scale = new Vector3(0.9f, 1.15f, 0.85f);
                    break;
                case CatState.Knocking:
                    tilt = 18f + Mathf.Sin(_poseTime * 9f) * 10f;
                    break;
                case CatState.Purring:
                    scale = Vector3.one * (1f + Mathf.Sin(_poseTime * 14f) * 0.03f);
                    break;
            }

            _visual.localScale = Vector3.Lerp(_visual.localScale, scale, Mathf.Clamp01(dt * 6f));
            _visual.localRotation = Quaternion.Euler(tilt, 0f, 0f);
        }

        [ObserversRpc(BufferLast = true, RunLocally = false)]
        private void RpcState(byte state, Vector3 position, float yaw, int spot)
        {
            if (Brain != null || Body == null || spot < 0 || spot >= _config.Spots.Count)
            {
                return;
            }

            State = (CatState)state;
            Body.Place(position, yaw, spot);
            if (State == CatState.Walking)
            {
                Body.WalkTo(spot);
            }
        }

        [ObserversRpc(RunLocally = false)]
        private void RpcWalked(float seconds)
        {
            if (Brain == null)
            {
                _body?.Follow(seconds);
            }
        }

        private void Unbind()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            _copsInside.Clear();
            if (Brain != null)
            {
                Brain.Changed -= OnChanged;
                Brain.Knocked -= OnKnocked;
            }

            Brain = null;
        }

        private void OnDestroy() => Unbind();
    }
}
