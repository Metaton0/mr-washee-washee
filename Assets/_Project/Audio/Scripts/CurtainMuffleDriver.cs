using MrWashee.Shared;
using UnityEngine;
using UnityEngine.Audio;

namespace MrWashee.Audio
{
    /// <summary>
    /// Perde boğukluğunu mixer'a uygular: dinleyicinin perdeye göre derinliğinden <see cref="CurtainMuffle"/> ile
    /// kesim frekansını bulur, <see cref="MixerParameters.MusicLowpassCutoff"/>'a yumuşak geçişle yazar.
    /// Perde transformunun ileri yönü (+Z) gazino tarafını göstermeli; göstermiyorsa <c>_invert</c>.
    /// Yalnızca yerel ses; oyun durumuna dokunmaz.
    /// </summary>
    public sealed class CurtainMuffleDriver : MonoBehaviour
    {
        [SerializeField] private AudioMixer _mixer;
        [SerializeField] private AudioConfig _config;

        [Tooltip("Perde geçişi (Venue'daki CurtainPassage yer işareti). Boşsa alt sahnede adıyla aranır.")]
        [SerializeField] private Transform _curtain;

        [Tooltip("Boşsa sahnede IPassageState (depodaki dolap) aranır; yoksa yalnızca derinlik.")]
        [SerializeField] private MonoBehaviour _passage;

        [Tooltip("Geçidi ve dinleyiciyi arama aralığı (sn); alt sahneler geç yüklenir.")]
        [Min(0.1f)] [SerializeField] private float _searchInterval = 1f;

        private const string PassageAnchorName = "CurtainPassage";
        private float _searchLeft;
        private IPassageState _passageState;

        [Tooltip("Boşsa sahnedeki AudioListener aranır.")]
        [SerializeField] private Transform _listener;

        [Tooltip("Perdenin +Z yönü çamaşırhaneyi gösteriyorsa işaretle.")]
        [SerializeField] private bool _invert;

        private float _currentHz;

        private void OnEnable() => _currentHz = _config != null ? _config.CurtainClosedCutoffHz : 0f;

        private void Update()
        {
            if (_mixer == null || _config == null)
            {
                return;
            }

            if (_curtain == null || _passageState == null)
            {
                Search();
                if (_curtain == null)
                {
                    return;
                }
            }

            if (_listener == null)
            {
                var found = FindFirstObjectByType<AudioListener>();
                if (found == null)
                {
                    return;
                }

                _listener = found.transform;
            }

            var depth = Vector3.Dot(_listener.position - _curtain.position, _curtain.forward);
            if (_invert)
            {
                depth = -depth;
            }

            var open = _passageState != null && _passageState.IsOpen;
            var openness = CurtainMuffle.Openness(depth, _config.CurtainBlendWidth, open, _config.OpenPassageAudibility);
            var target = CurtainMuffle.CutoffHz(openness, _config.CurtainClosedCutoffHz, _config.CurtainOpenCutoffHz);
            _currentHz = _config.CurtainSmoothing <= 0f
                ? target
                : Mathf.Lerp(_currentHz, target, 1f - Mathf.Exp(-_config.CurtainSmoothing * Time.deltaTime));

            _mixer.SetFloat(MixerParameters.MusicLowpassCutoff, _currentHz);
        }

        private void Search()
        {
            _searchLeft -= Time.unscaledDeltaTime;
            if (_searchLeft > 0f)
            {
                return;
            }

            _searchLeft = _searchInterval;
            _passageState ??= _passage as IPassageState;
            if (_passageState == null)
            {
                foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                {
                    if (behaviour is IPassageState state)
                    {
                        _passageState = state;
                        break;
                    }
                }
            }

            if (_curtain == null)
            {
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    if (t.name == PassageAnchorName)
                    {
                        _curtain = t;
                        break;
                    }
                }
            }
        }
    }
}
