using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Session
{
    /// <summary>
    /// Gün düğmesi (greybox): gün kapalıyken E → günü başlat, gün sürerken E → "Günü bitir" (docs/03).
    /// İstemcinin basışı etkileşim yolundan (<c>PlayerInteractor</c> ServerRpc) host'a gelir; host isterse gün biter,
    /// istemci isterse host'un aynı düğmeye basıp onaylaması beklenir; o sırada düğme herkeste atar ve kırmızı yanar (#176).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class DayButton : NetworkBehaviour, IInteractable
    {
        [SerializeField] private SessionConfig _config;

        [Tooltip("Onay beklerken büyüyüp küçülen görünüm.")]
        [SerializeField] private Transform _body;

        [SerializeField] private Light _lamp;

        private readonly SyncVar<bool> _asked = new SyncVar<bool>(false);
        private Vector3 _restScale;
        private bool _pulsing;

        public string PromptKey
        {
            get
            {
                var graph = VenueSession.Current != null ? VenueSession.Current.Graph : null;
                return DayPrompt.KeyFor(graph != null && graph.DayRunning, _asked.Value, IsServerInitialized);
            }
        }

        private void Awake()
        {
            if (_body != null)
            {
                _restScale = _body.localScale;
            }

            Show(false);
        }

        private void Update()
        {
            if (IsServerInitialized)
            {
                var graph = VenueSession.Current != null ? VenueSession.Current.Graph : null;
                var asked = graph != null && graph.EndDayAsked;
                if (_asked.Value != asked)
                {
                    _asked.Value = asked;
                }
            }

            if (_asked.Value || _pulsing)
            {
                Show(_asked.Value);
            }
        }

        private void Show(bool asked)
        {
            _pulsing = asked;
            var pulse = asked && _config != null ? DayPrompt.Pulse(Time.time, _config.AskPulsesPerSecond) : 0f;
            if (_body != null)
            {
                _body.localScale = _restScale * (1f + (pulse * (_config != null ? _config.AskGrow : 0f)));
            }

            if (_lamp != null)
            {
                _lamp.enabled = asked;
                _lamp.intensity = pulse * (_config != null ? _config.AskLight : 0f);
            }
        }

        public bool CanInteract(PlayerId actor)
        {
            var graph = VenueSession.Current != null ? VenueSession.Current.Graph : null;
            return graph != null && (graph.DayRunning || graph.CanStartDay);
        }

        public void Interact(PlayerId actor)
        {
            if (!IsServerInitialized || VenueSession.Current == null)
            {
                return;
            }

            VenueSession.Current.Press(actor);
        }
    }
}
