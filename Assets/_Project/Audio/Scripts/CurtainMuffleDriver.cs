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

        [Tooltip("Perde geçişi (Venue'daki CurtainPassage yer işareti).")]
        [SerializeField] private Transform _curtain;

        [Tooltip("Boşsa sahnedeki AudioListener aranır.")]
        [SerializeField] private Transform _listener;

        [Tooltip("Perdenin +Z yönü çamaşırhaneyi gösteriyorsa işaretle.")]
        [SerializeField] private bool _invert;

        private float _currentHz;

        private void OnEnable() => _currentHz = _config != null ? _config.CurtainClosedCutoffHz : 0f;

        private void Update()
        {
            if (_mixer == null || _config == null || _curtain == null)
            {
                return;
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

            var openness = CurtainMuffle.Openness(depth, _config.CurtainBlendWidth);
            var target = CurtainMuffle.CutoffHz(openness, _config.CurtainClosedCutoffHz, _config.CurtainOpenCutoffHz);
            _currentHz = _config.CurtainSmoothing <= 0f
                ? target
                : Mathf.Lerp(_currentHz, target, 1f - Mathf.Exp(-_config.CurtainSmoothing * Time.deltaTime));

            _mixer.SetFloat(MixerParameters.MusicLowpassCutoff, _currentHz);
        }
    }
}
