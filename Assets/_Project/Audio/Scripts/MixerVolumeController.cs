using UnityEngine;
using UnityEngine.Audio;

namespace MrWashee.Audio
{
    /// <summary>
    /// Ses sürgülerini <c>MrWasheeMixer</c> gruplarına bağlar: 0-1 sürgü değerini dB'ye çevirip dışa açık
    /// parametreye yazar. Ayarların kaydı ayar ekranı görevinde.
    /// </summary>
    public sealed class MixerVolumeController : MonoBehaviour
    {
        [SerializeField] private AudioMixer _mixer;
        [SerializeField] private AudioConfig _config;

        /// <summary>Grubun sesini 0-1 sürgü değeriyle ayarlar.</summary>
        public void SetVolume(MixerGroup group, float linear01)
        {
            if (_mixer == null || _config == null)
            {
                Debug.LogError($"{nameof(MixerVolumeController)}: mixer ya da ayar dosyası atanmamış.", this);
                return;
            }

            _mixer.SetFloat(MixerParameters.Volume(group), VolumeMath.LinearToDecibels(linear01, _config.SilenceDb));
        }

        /// <summary>Grubun şu anki sesi (0-1). Okunamazsa 1.</summary>
        public float GetVolume(MixerGroup group)
        {
            if (_mixer == null || _config == null || !_mixer.GetFloat(MixerParameters.Volume(group), out var db))
            {
                return 1f;
            }

            return VolumeMath.DecibelsToLinear(db, _config.SilenceDb);
        }
    }
}
