using UnityEngine;

namespace MrWashee.Audio
{
    /// <summary>
    /// Ses ayarları ([docs/22](../../../../../docs/22-muzik-ve-ses.md#teknik)). Hepsi öneri değerlerdir; ayar burada
    /// yapılır, kodda sayı yoktur.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "MrWashee/Audio/Audio Config")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Tooltip("Sürgü 0'dayken mixer'a yazılan dB (sessiz).")]
        [SerializeField] private float _silenceDb = -80f;

        [Tooltip("Perde önünde (boğuk) müzik low-pass kesim frekansı (Hz).")]
        [Min(10f)] [SerializeField] private float _curtainClosedCutoffHz = 800f;

        [Tooltip("Perde arkasında (net) müzik low-pass kesim frekansı (Hz).")]
        [Min(10f)] [SerializeField] private float _curtainOpenCutoffHz = 22000f;

        [Tooltip("Perdenin iki yanında boğuktan nete geçiş mesafesi (m, yarı genişlik).")]
        [Min(0f)] [SerializeField] private float _curtainBlendWidth = 1.5f;

        [Tooltip("Kesim frekansının hedefe yaklaşma hızı (1/sn). 0: anında.")]
        [Min(0f)] [SerializeField] private float _curtainSmoothing = 8f;

        [Tooltip("Gizli geçit (depodaki dolap, docs/26) açıkken çamaşırhaneden duyulan en az açıklık (0-1). Kapalıyken yalnızca derinlik.")]
        [Range(0f, 1f)] [SerializeField] private float _openPassageAudibility = 0.6f;

        public float SilenceDb => _silenceDb;
        public float CurtainClosedCutoffHz => _curtainClosedCutoffHz;
        public float CurtainOpenCutoffHz => _curtainOpenCutoffHz;
        public float CurtainBlendWidth => _curtainBlendWidth;
        public float CurtainSmoothing => _curtainSmoothing;
        public float OpenPassageAudibility => _openPassageAudibility;
    }
}
