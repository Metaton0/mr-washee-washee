using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Machines;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Para çuvalı (docs/04): kasada dolar, dolunca isteyen oyuncunun eline gelir, <see cref="GrabbableBody"/> ile taşınır ve
    /// fırlatılır. Boş makinenin önünde bırakılınca ya da makineye fırlatılınca içine girer. Kararı host verir.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class MoneySack : NetworkBehaviour, IHeldPrompt
    {
        private const string LoadKey = "laundering.prompt.load";

        [SerializeField] private GrabbableBody _grab;
        [Tooltip("Çuvalın modeli: dolarken büyür, makineye girerken küçülür. Kök ağ konumunu taşır, oynatılmaz.")]
        [SerializeField] private Transform _model;

        [Header("Görünüş")]
        [Tooltip("Boş çuvalın boyu (dolunun katı).")]
        [Range(0.05f, 1f)] [SerializeField] private float _emptyScale = 0.35f;
        [Tooltip("Makineye girme süresi (sn).")]
        [Min(0.05f)] [SerializeField] private float _goInSeconds = 0.35f;
        [Tooltip("Dolan çuvalı oyuncunun eline almayı deneme süresi (sn).")]
        [Min(0f)] [SerializeField] private float _handOverSeconds = 1f;

        private readonly SyncVar<int> _forPlayer = new SyncVar<int>(-1);
        private readonly SyncVar<float> _fillSeconds = new SyncVar<float>(0f);

        /// <summary>İçine girdiği makine; -1 = henüz girmedi.</summary>
        private readonly SyncVar<int> _into = new SyncVar<int>(-1);

        private LaunderingController _controller;
        private Collider[] _colliders = new Collider[0];
        private Vector3 _from;
        private float _age;
        private float _goingFor;
        private bool _full;
        private bool _handedOver;
        private bool _goesIn;
        private bool _carrying;

        private static readonly List<MoneySack> All = new List<MoneySack>();

        /// <summary>Bu makineye bir çuval giriyor ya da makine boşken yakınında dolu bir çuval var (kapak açılsın). Her makinede.</summary>
        public static bool IsComing(LaundryMachineInteractable machine, float distance)
        {
            foreach (var sack in All)
            {
                if (sack.IsGoingIn ? sack._into.Value == machine.MachineIndex && sack._goingFor < sack._goInSeconds
                    : sack._full && machine.IsFree && Vector3.Distance(sack.transform.position, machine.transform.position) <= distance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Yerel oyuncu şu an bir çuval taşıyor: boş makineler kendini belli eder (<see cref="MoneySpin"/>).</summary>
        public static bool CarriedLocally { get; private set; }

        /// <summary>Host: çuvalın numarası.</summary>
        public int SackId { get; private set; }

        public bool IsGoingIn => _into.Value >= 0;

        public string HeldPromptKey => Controller != null && Controller.FreeMachineNear(transform.position) != null ? LoadKey : null;

        private LaunderingController Controller =>
            _controller != null ? _controller : _controller = FindFirstObjectByType<LaunderingController>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CarriedLocally = false;
            All.Clear();
        }

        private void Awake()
        {
            All.Add(this);
            _grab = _grab != null ? _grab : GetComponent<GrabbableBody>();
            _colliders = GetComponentsInChildren<Collider>();
            foreach (var body in _colliders)
            {
                body.enabled = false;
            }

            ShowFill(0f);
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            SetSolid(false); // Dolana kadar tutulmaz, düşmez.
        }

        /// <summary>Host: doğmadan hemen önce.</summary>
        public void Prepare(LaunderingController controller, int sackId, PlayerId player, float fillSeconds)
        {
            _controller = controller;
            SackId = sackId;
            _forPlayer.Value = player.Value;
            _fillSeconds.Value = fillSeconds;
        }

        private void Update()
        {
            if (!IsSpawned || _fillSeconds.Value <= 0f)
            {
                return;
            }

            _age += Time.deltaTime;
            if (IsGoingIn)
            {
                GoIn();
                return;
            }

            if (!_full)
            {
                var fill = Mathf.Clamp01(_age / _fillSeconds.Value);
                ShowFill(fill);
                if (fill < 1f)
                {
                    return;
                }

                _full = true;
                SetSolid(true);
            }

            TryHandOver();
            TrackCarrying();
            if (IsServerInitialized)
            {
                TryGoIn();
            }
        }

        private void ShowFill(float fill)
        {
            if (_model != null)
            {
                _model.localScale = Vector3.one * Mathf.Lerp(_emptyScale, 1f, Mathf.SmoothStep(0f, 1f, fill));
            }
        }

        private void SetSolid(bool solid)
        {
            foreach (var body in _colliders)
            {
                body.enabled = solid;
            }

            _grab.GrabEnabled = solid;
            _grab.PhysicsEnabled = solid;
        }

        /// <summary>Kasaya basan oyuncunun kendi makinesi: dolan çuval eline gelir. Uzaklaştıysa çuval kasanın önüne düşer.</summary>
        private void TryHandOver()
        {
            if (_handedOver)
            {
                return;
            }

            _handedOver = _grab.IsHeld || _age > _fillSeconds.Value + _handOverSeconds;
            if (_handedOver)
            {
                return;
            }

            foreach (var avatar in FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
            {
                if (avatar.IsOwner && avatar.Id.Value == _forPlayer.Value && avatar.TryGetComponent<PlayerGrabber>(out var grabber))
                {
                    _handedOver = grabber.TryTake(_grab);
                }
            }
        }

        private void TrackCarrying()
        {
            if (_grab.IsHeldLocally != _carrying)
            {
                _carrying = _grab.IsHeldLocally;
                CarriedLocally = _carrying;
            }
        }

        /// <summary>Host: elden az önce çıkan çuval boş makineye yakınsa içine girer.</summary>
        private void TryGoIn()
        {
            if (_controller == null || _controller.Sacks == null || _grab.IsHeld
                || !_grab.TryGetResponsiblePlayer(Time.time, _controller.Config.SackThrowSeconds, out var player))
            {
                return;
            }

            var machine = _controller.FreeMachineNear(transform.position);
            if (machine == null)
            {
                return;
            }

            switch (_controller.Sacks.TryLoad(SackId, player, machine.MachineIndex))
            {
                case SackLoad.Loaded:
                    _grab.ServerReclaim();
                    _into.Value = machine.MachineIndex;
                    break;
                case SackLoad.Empty:
                    _controller.Despawn(this);
                    break;
            }
        }

        private void GoIn()
        {
            if (!_goesIn)
            {
                _goesIn = true;
                _from = transform.position;
                SetSolid(false);
                TrackCarrying();
            }

            _goingFor += Time.deltaTime;
            var t = Mathf.Clamp01(_goingFor / _goInSeconds);
            var machine = Controller != null ? Controller.MachineAt(_into.Value) : null;
            if (_model != null && machine != null)
            {
                _model.position = Vector3.Lerp(_from, MoneySpin.DoorOf(machine), t * t);
                _model.localScale = Vector3.one * Mathf.Lerp(1f, _emptyScale, t);
            }

            if (t >= 1f)
            {
                if (_model != null)
                {
                    _model.gameObject.SetActive(false);
                }

                if (IsServerInitialized && _controller != null)
                {
                    _controller.Despawn(this);
                }
            }
        }

        private void OnDestroy()
        {
            All.Remove(this);
            if (_carrying)
            {
                CarriedLocally = false;
            }
        }
    }
}
