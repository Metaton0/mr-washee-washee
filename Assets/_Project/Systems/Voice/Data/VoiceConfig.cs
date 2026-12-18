using UnityEngine;

namespace MrWashee.Voice
{
    /// <summary>Sesli sohbetin ayarlanabilir sayıları (docs/15: duyma mesafesi, duvar kısması, varsayılan seviye).</summary>
    [CreateAssetMenu(fileName = "VoiceConfig", menuName = "MrWashee/Voice/Voice Config")]
    public sealed class VoiceConfig : ScriptableObject
    {
        [Tooltip("Bu mesafeden uzaktaki oyuncu duyulmaz (m).")]
        [Min(1f)] [SerializeField] private float _hearingDistance = 20f;

        [Tooltip("Bu mesafeye kadar tam ses (m); sonra duyma mesafesine kadar doğrusal azalır.")]
        [Min(0f)] [SerializeField] private float _fullVolumeDistance = 2f;

        [Tooltip("Kapalı perde/kapının öbür yanındaki oyuncunun ses çarpanı (0-1).")]
        [Range(0f, 1f)] [SerializeField] private float _wallVolume = 0.3f;

        [Tooltip("Kapalı perde/kapının öbür yanındaki sesin alçak geçiren kesim frekansı (Hz).")]
        [Min(10f)] [SerializeField] private float _wallCutoffHz = 900f;

        [Tooltip("Arada engel yokken kesim frekansı (Hz); 22000 = filtre etkisiz.")]
        [Min(10f)] [SerializeField] private float _openCutoffHz = 22000f;

        [Tooltip("Diğer oyuncuların varsayılan ses seviyesi (0-1).")]
        [Range(0f, 1f)] [SerializeField] private float _defaultOutputVolume = 1f;

        [Tooltip("Açık mikrofonda bu seviyenin altı gönderilmez (dB, -80 sessiz, 0 en yüksek).")]
        [Range(-80f, 0f)] [SerializeField] private float _openMicSensitivityDb = -50f;

        [Tooltip("Konuşma ya da bas-konuş bitince mikrofonun açık kaldığı süre (sn).")]
        [Min(0f)] [SerializeField] private float _releaseHoldSeconds = 0.25f;

        public float HearingDistance => _hearingDistance;

        public float FullVolumeDistance => _fullVolumeDistance;

        public float WallVolume => _wallVolume;

        public float WallCutoffHz => _wallCutoffHz;

        public float OpenCutoffHz => _openCutoffHz;

        public float DefaultOutputVolume => _defaultOutputVolume;

        public float OpenMicSensitivityDb => _openMicSensitivityDb;

        public float ReleaseHoldSeconds => _releaseHoldSeconds;
    }
}
