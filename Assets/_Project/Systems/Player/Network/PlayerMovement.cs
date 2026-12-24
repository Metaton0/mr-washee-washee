using FishNet.Object.Prediction;
using FishNet.Transporting;
using FishNet.Utility.Template;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Ağ senkronlu birinci şahıs hareket, FishNet client-side prediction ile (docs/09, docs/13).
    /// Sahip olan oyuncu girdisini her tick hemen uygular (gecikme hissi yok), host aynı girdiyle
    /// simüle eder ve sonucu reconcile ile düzeltir. Kurallar <see cref="PlayerMotor"/>'da.
    /// Fare ile bakış her karede yerel uygulanır; yaw/pitch girdiyle host'a gider (etkileşim yönü için).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : TickNetworkBehaviour
    {
        public struct ReplicateData : IReplicateData
        {
            public Vector2 Move;
            public bool Run;
            public bool Crouch;
            public bool Jump;
            public float Yaw;
            public float Pitch;
            private uint _tick;

            public ReplicateData(Vector2 move, bool run, bool crouch, bool jump, float yaw, float pitch)
            {
                Move = move;
                Run = run;
                Crouch = crouch;
                Jump = jump;
                Yaw = yaw;
                Pitch = pitch;
                _tick = 0;
            }

            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        public struct ReconcileData : IReconcileData
        {
            public Vector3 Position;
            public float VerticalVelocity;
            public bool IsCrouched;
            public Vector3 Knockback;
            private uint _tick;

            public ReconcileData(Vector3 position, float verticalVelocity, bool isCrouched)
            {
                Position = position;
                VerticalVelocity = verticalVelocity;
                IsCrouched = isCrouched;
                Knockback = Vector3.zero;
                _tick = 0;
            }

            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        [SerializeField] private PlayerConfig _config;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Kamerayı taşıyan, yukarı/aşağı dönen baş noktası. Yüksekliği eğilmeye göre ayarlanır.")]
        [SerializeField] private Transform _head;

        private readonly PlayerMotor _motor = new PlayerMotor();
        private CharacterController _controller;
        private ReplicateData _lastTicked;
        private float _yaw;
        private float _pitch;

        /// <summary>Bakılan yatay yön (derece). Host'ta son gelen girdiden.</summary>
        public float Yaw => _yaw;
        /// <summary>Yukarı/aşağı bakış (derece, eksi = yukarı). Host'ta son gelen girdiden.</summary>
        public float Pitch => _pitch;
        public bool IsCrouched => _motor.IsCrouched;
        public PlayerConfig Config => _config;

        /// <summary>Gözün dünya konumu. Host etkileşim mesafesini buradan ölçer.</summary>
        public Vector3 EyePosition => transform.position + Vector3.up * EyeHeight;
        public Vector3 LookDirection => LookMath.Forward(_yaw, _pitch);

        private float EyeHeight => _motor.IsCrouched ? _config.CrouchEyeHeight : _config.StandingEyeHeight;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _yaw = transform.eulerAngles.y;
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        private void Update()
        {
            if (!IsOwner || _input == null || !_input.IsReading)
            {
                return;
            }

            var look = LookMath.Apply(_yaw, _pitch, _input.LookDelta, _config.LookSensitivity * GameSettings.Current.LookScale, _config.PitchLimit);
            _yaw = look.x;
            _pitch = look.y;
            ApplyRotation();
        }

        protected override void TimeManager_OnTick()
        {
            PerformReplicate(BuildReplicateData());
        }

        protected override void TimeManager_OnPostTick()
        {
            CreateReconcile();
        }

        public override void CreateReconcile()
        {
            PerformReconcile(new ReconcileData(transform.position, _motor.VerticalVelocity, _motor.IsCrouched) { Knockback = _motor.Knockback });
        }

        private ReplicateData BuildReplicateData()
        {
            if (!IsOwner || _input == null)
            {
                return default;
            }

            return new ReplicateData(_input.Move, _input.RunHeld, _input.CrouchHeld, _input.ConsumeJump(), _yaw, _pitch);
        }

        [Replicate]
        private void PerformReplicate(ReplicateData data, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            // Başka oyuncunun karakteri (istemcide): girdisi henüz gelmemiş tick'lerde son girdiyi
            // 1 tick daha sürdürür, sonra durur. FishNet örneğindeki yöntem.
            if (!IsServerStarted && !IsOwner)
            {
                if (state.ContainsTicked())
                {
                    _lastTicked = data;
                }
                else if (state.IsFuture())
                {
                    if (data.GetTick() - _lastTicked.GetTick() > 1)
                    {
                        data = default;
                        data.Yaw = _lastTicked.Yaw;
                        data.Pitch = _lastTicked.Pitch;
                    }
                    else
                    {
                        data = _lastTicked;
                        data.Jump = false;
                    }
                }
            }

            if (!IsOwner)
            {
                _yaw = data.Yaw;
                _pitch = data.Pitch;
                ApplyRotation();
            }

            var delta = (float)TimeManager.TickDelta;
            var input = new MotorInput(data.Move, data.Run, data.Crouch, data.Jump, data.Yaw);
            var displacement = _motor.Step(input, _config.Motor, _controller.isGrounded, CanStand(), delta);
            ApplyHeight();
            _controller.Move(displacement);
        }

        [Reconcile]
        private void PerformReconcile(ReconcileData data, Channel channel = Channel.Unreliable)
        {
            _motor.VerticalVelocity = data.VerticalVelocity;
            _motor.IsCrouched = data.IsCrouched;
            _motor.Knockback = data.Knockback;

            // CharacterController kapatılmadan konum değişirse fizik eski yerde kalır (FishNet örneği).
            _controller.enabled = false;
            transform.position = data.Position;
            ApplyHeight();
            _controller.enabled = true;
        }

        /// <summary>
        /// Host: oyuncuyu iter (kavgada dost teması yalnızca itme, docs/13). Tahminli hareketin durumuna yazılır;
        /// sahibi reconcile ile alır (FishNet'in dış kuvvet yöntemi).
        /// </summary>
        [FishNet.Object.Server]
        public void ApplyKnockback(Vector3 velocity) => _motor.AddKnockback(velocity);

        private void ApplyRotation()
        {
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_head != null)
            {
                _head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void ApplyHeight()
        {
            var height = _motor.IsCrouched ? _config.CrouchHeight : _config.StandingHeight;
            _controller.height = height;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);

            if (_head != null)
            {
                var local = _head.localPosition;
                _head.localPosition = new Vector3(local.x, EyeHeight, local.z);
            }
        }

        /// <summary>Eğilmişken ayağa kalkacak yer var mı? Kapsülün ayakta olacağı boşluğu yoklar.</summary>
        private bool CanStand()
        {
            if (!_motor.IsCrouched)
            {
                return true;
            }

            var radius = _controller.radius;
            var bottom = transform.position + Vector3.up * (radius + _controller.skinWidth);
            var top = transform.position + Vector3.up * (_config.StandingHeight - radius);
            return OverlapsOnlySelf(bottom, top, radius * 0.95f);
        }

        private readonly Collider[] _overlaps = new Collider[8];

        private bool OverlapsOnlySelf(Vector3 bottom, Vector3 top, float radius)
        {
            var count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (_overlaps[i] != _controller && !_overlaps[i].transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
