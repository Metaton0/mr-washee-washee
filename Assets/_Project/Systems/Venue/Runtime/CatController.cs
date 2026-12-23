using System;
using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekan kedisi (#145, docs/30): <see cref="CatBrain"/>'i host'ta yürütür, durumu tamponlu <c>ObserversRpc</c> ile yollar;
    /// istemci yürüyüşü aynı <see cref="CatBrain.Step"/> ile kendisi oynatır, host ara ara yerini düzeltir. E ile sevilir
    /// (<see cref="CatPetted"/>). Polis (müşteri türü <c>cop</c>) içerideyken dolabın önünde oturur. Rafta yakındaki ağ fizik
    /// nesnelerini (ör. şişe) hafifçe iter; kırılıp kırılmayacağına o nesnenin sistemi (Props) karar verir. Kediye vurulamaz.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class CatController : NetworkBehaviour, IInteractable
    {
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
        private Vector3 _target;
        private float _poseTime;
        private CatState _shownState = (CatState)byte.MaxValue;

        /// <summary>Host: kedinin aklı; istemcide null.</summary>
        public CatBrain Brain { get; private set; }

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

            Brain = new CatBrain(_config.CreateRules(), _config.Spots, random, _config.StartSpot, _config.Obstacles);
            Brain.Changed += OnChanged;
            Brain.Knocked += OnKnocked;
            transform.position = Brain.Position;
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
            _target = Brain.Target;
            if (IsServerInitialized)
            {
                RpcState((byte)Brain.State, Brain.Position, Brain.Target);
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
                Move(Brain.Position);
                _syncTimer -= dt;
                if (_syncTimer <= 0f && IsServerInitialized)
                {
                    _syncTimer = _config.SyncInterval;
                    RpcPosition(Brain.Position);
                }
            }
            else if (State == CatState.Walking && _config != null)
            {
                Move(CatBrain.Step(transform.position, _target, _config.WalkSpeed, _config.HopDistance, dt, _config.Obstacles));
            }

            Pose(dt);
        }

        private void Move(Vector3 next)
        {
            var delta = next - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.000001f)
            {
                transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            }

            transform.position = next;
        }

        /// <summary>Greybox poz: uyurken kıvrılır, nöbette dik oturur, rafta öne eğilir, sevilince hafif sallanır.</summary>
        private void Pose(float dt)
        {
            if (_animator != null)
            {
                if (_shownState != State)
                {
                    _shownState = State;
                    _animator.CrossFadeInFixedTime(State.ToString(), _poseBlend);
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
        private void RpcState(byte state, Vector3 position, Vector3 target)
        {
            if (Brain != null)
            {
                return;
            }

            State = (CatState)state;
            _target = target;
            transform.position = position;
        }

        [ObserversRpc(RunLocally = false)]
        private void RpcPosition(Vector3 position)
        {
            if (Brain != null)
            {
                return;
            }

            // Küçük kaymaları yumuşak düzelt, büyükse atla.
            transform.position = Vector3.Distance(transform.position, position) > 1f
                ? position
                : Vector3.Lerp(transform.position, position, 0.5f);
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
