using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Yaylı kapıların ayarları (#199, Öneri). Çamaşırhane girişi ve depo kapısı aynı ayarı kullanır.</summary>
    [CreateAssetMenu(fileName = "SpringDoorConfig", menuName = "MrWashee/Venue/Spring Door Config")]
    public sealed class SpringDoorConfig : ScriptableObject
    {
        [Header("Kanat")]
        [Tooltip("Kanadın kütlesi (kg). Hafif kapı fırlatılan eşyayla da savrulur.")]
        [Min(0.5f)][SerializeField] private float _mass = 8f;

        [Tooltip("İki yöne en çok bu kadar açılır (derece).")]
        [Range(30f, 110f)][SerializeField] private float _maxAngle = 95f;

        [Header("Yay")]
        [Tooltip("Geri getiren yay. Büyük değer daha çabuk kapatır.")]
        [Min(0f)][SerializeField] private float _returnSpring = 60f;

        [Tooltip("Geri gelirken sönüm. Küçük değer kapıyı birkaç kez sallar.")]
        [Min(0f)][SerializeField] private float _returnDamper = 5f;

        [Tooltip("Biri iterken açan yay.")]
        [Min(0f)][SerializeField] private float _pushSpring = 400f;

        [Min(0f)][SerializeField] private float _pushDamper = 30f;

        [Header("İtme")]
        [Tooltip("Kapıya yürüyen kişi kanada bu kadar yaklaşınca (değince) iter; ölçü kişinin merkezinden kanat düzlemine (m).")]
        [Min(0.1f)][SerializeField] private float _pushReach = 0.5f;

        [Tooltip("Bu kadar yakındaki kişi durup beklese de kapıyı açık tutar (m).")]
        [Min(0f)][SerializeField] private float _holdReach = 0.35f;

        [Tooltip("Kapıya doğru en az bu hızla gelen iter (m/sn).")]
        [Min(0f)][SerializeField] private float _minApproachSpeed = 0.3f;

        [Tooltip("Hızlı gelen (koşan, fırlatılan) için itme mesafesine eklenen süre payı (sn).")]
        [Min(0f)][SerializeField] private float _lookAheadSeconds = 0f;

        [Tooltip("İtme mesafesinin üst sınırı (m).")]
        [Min(0.1f)][SerializeField] private float _maxReach = 0.6f;

        [Header("Ağ")]
        [Tooltip("Host açıyı en az bu kadar değişince yollar (derece).")]
        [Min(0.1f)][SerializeField] private float _syncStep = 1f;

        [Tooltip("İstemcide kanadın gelen açıya yaklaşma hızı (1/sn).")]
        [Min(1f)][SerializeField] private float _clientFollow = 18f;

        public float Mass => _mass;
        public float MaxAngle => _maxAngle;
        public float ReturnSpring => _returnSpring;
        public float ReturnDamper => _returnDamper;
        public float PushSpring => _pushSpring;
        public float PushDamper => _pushDamper;
        public float MaxReach => _maxReach;
        public float SyncStep => _syncStep;
        public float ClientFollow => _clientFollow;

        public SpringDoorRules Rules => new SpringDoorRules(_pushReach, _holdReach, _minApproachSpeed, _lookAheadSeconds, _maxReach);
    }
}
