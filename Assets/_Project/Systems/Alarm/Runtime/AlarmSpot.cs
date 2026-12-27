using FishNet.Object;
using MrWashee.Shared;
using MrWashee.Venue;
using UnityEngine;

namespace MrWashee.Alarm
{
    /// <summary>
    /// Alarmda saklanan bir şey: masa, bar, kirli para, dönen dolap (#164). Çarpıştırıcısı yalnızca alarm sürerken ve hâlâ
    /// açıktayken çalışır; öbür zaman altındaki etkileşimi (içki verme) örtmez. Örtü her makinede yerelde iner ve kalkar.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class AlarmSpot : NetworkBehaviour, IInteractable
    {
        [SerializeField] private string _promptKey = "alarm.prompt.table";
        [Tooltip("İnen örtü; boşsa (dolap) yalnızca işaret.")]
        [SerializeField] private Transform _cover;

        [Tooltip("Örtünün açıkken yeri (yerel kayma) ve boyu; saklıyken kendi yeri ve 1.")]
        [SerializeField] private Vector3 _openOffset = new Vector3(0f, 1.1f, 0f);
        [SerializeField] private Vector3 _openScale = new Vector3(0.6f, 0.2f, 0.6f);
        [SerializeField] private Collider _collider;
        [SerializeField] private GameObject _marker;
        [SerializeField] private AudioSource _sound;

        [Tooltip("Polisin durduğu ve baktığı yer (yerel).")]
        [SerializeField] private Vector3 _lookFrom = new Vector3(0f, 0f, -1.6f);
        [SerializeField] private Vector3 _focus = new Vector3(0f, 0.8f, 0f);

        [Tooltip("Doluysa örtülecek eşya burada olmalı (yerel nokta, yarıçap w); kırılmış masa atlanır. w = 0: hep var.")]
        [SerializeField] private Vector4 _presence;

        private static readonly Collider[] Hits = new Collider[12];
        private AlarmController _controller;
        private int _index = -1;
        private Vector3 _closedPosition;
        private float _shown;
        private bool _wasHidden;

        /// <summary>Örtülmeyen, kendi açılıp kapanan şey: gizli geçit (dönen dolap).</summary>
        public bool IsGate => _cover == null;

        /// <summary>Durumu okunan geçit; henüz sahnede değilse <c>null</c>.</summary>
        public IPassageState Passage { get; private set; }

        /// <summary>Odalar ayrı sahnelerden gelir; dolap bu nesneden sonra yüklenmiş olabilir.</summary>
        internal void FindPassage()
        {
            if (IsGate && Passage == null)
            {
                Passage = FindFirstObjectByType<SecretCabinet>();
            }
        }

        public string PromptKey => _promptKey;

        public Vector3 LookFrom => transform.TransformPoint(_lookFrom);

        public Vector3 Focus => transform.TransformPoint(_focus);

        public void Configure(string promptKey, Transform cover, Vector3 openOffset, Vector3 openScale, Collider area, GameObject marker,
            AudioSource sound, Vector3 lookFrom, Vector3 focus, Vector4 presence)
        {
            _promptKey = promptKey;
            _cover = cover;
            _openOffset = openOffset;
            _openScale = openScale;
            _collider = area;
            _marker = marker;
            _sound = sound;
            _lookFrom = lookFrom;
            _focus = focus;
            _presence = presence;
        }

        internal void Attach(AlarmController controller, int index)
        {
            _controller = controller;
            _index = index;
        }

        private void Awake()
        {
            if (_cover != null)
            {
                _closedPosition = _cover.localPosition;
                _cover.gameObject.SetActive(false);
            }
            else
            {
                FindPassage();
            }

            SetActive(false);
        }

        public bool CanInteract(PlayerId actor) => _cover != null && _controller != null && _controller.NeedsHiding(_index);

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _controller != null)
            {
                _controller.Hide(_index);
            }
        }

        /// <summary>Host: örtülecek eşya yerinde mi.</summary>
        public bool IsPresent()
        {
            if (_presence.w <= 0f)
            {
                return true;
            }

            var count = Physics.OverlapSphereNonAlloc(transform.TransformPoint(_presence), _presence.w, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (Hits[i].GetComponentInParent<UnityEngine.AI.NavMeshAgent>() == null)
                {
                    return true;
                }
            }

            return false;
        }

        private void Update()
        {
            if (_controller == null)
            {
                return;
            }

            SetActive(_controller.NeedsHiding(_index));
            if (_cover == null)
            {
                return;
            }

            var hidden = _controller.IsHidden(_index);
            if (hidden && !_wasHidden && _sound != null)
            {
                _sound.Play();
            }

            _wasHidden = hidden;
            var want = hidden ? 1f : 0f;
            if (Mathf.Approximately(_shown, want))
            {
                return;
            }

            var seconds = _controller.Config.CoverSeconds;
            _shown = Mathf.MoveTowards(_shown, want, Time.deltaTime / Mathf.Max(0.05f, hidden ? seconds.x : seconds.y));
            _cover.gameObject.SetActive(_shown > 0f);
            // İnerken biraz fazla iner, geri toplanır (kumaş); kalkarken düz çekilir.
            var t = hidden ? Overshoot(_shown) : Mathf.SmoothStep(0f, 1f, _shown);
            _cover.localPosition = _closedPosition + _openOffset * (1f - Mathf.Min(1f, t));
            _cover.localScale = Vector3.LerpUnclamped(_openScale, Vector3.one, t);
        }

        /// <summary>0'dan 1'e gider, sonda biraz taşıp oturur.</summary>
        public static float Overshoot(float t)
        {
            var x = Mathf.Clamp01(t) - 1f;
            return 1f + 2.4f * x * x * x + 1.4f * x * x;
        }

        private void SetActive(bool active)
        {
            if (_collider != null && _collider.enabled != active)
            {
                _collider.enabled = active;
            }

            if (_marker != null && _marker.activeSelf != active)
            {
                _marker.SetActive(active);
            }
        }
    }
}
