using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Bir müşteri tipi (docs/11). Yeni tip eklemek kod değil, yeni bir dosyadır:
    /// <c>Assets &gt; Create &gt; MrWashee &gt; Customers &gt; Customer Type</c>, sonra <see cref="CustomerArrivalConfig"/>'e eklenir.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Customers/Customer Type", fileName = "CustomerType")]
    public sealed class CustomerTypeDefinition : ScriptableObject
    {
        [Tooltip("Sabit metin id (kayıtta ve olaylarda bu durur, docs/19). Ör. laundry, regular.")]
        [SerializeField] private string _id = "laundry";

        [Tooltip("Doğru hedef: Machine (çamaşır müşterisi), Casino (şifreli eski müşteri) ya da Outside (ısrarcı: reddedilmeli).")]
        [SerializeField] private CustomerDestination _destination = CustomerDestination.Machine;

        [Tooltip("Başlangıç mutluluğu 0-100. docs/10: 50.")]
        [SerializeField, Range(0f, 100f)] private float _baseMood = 50f;

        [Tooltip("Sırada / tezgahta beklerken her 10 sn'de mutluluk kaybı. docs/10: 5. Mutluluk 0 olunca çıkar (sabır).")]
        [SerializeField, Min(0f)] private float _waitMoodLossPer10s = 5f;

        [Tooltip("Hedefte geçen süre (sn), en az. Eski müşteri masada 120-180 (docs/10).")]
        [SerializeField, Min(0f)] private float _serviceSecondsMin = 60f;

        [Tooltip("Hedefte geçen süre (sn), en çok.")]
        [SerializeField, Min(0f)] private float _serviceSecondsMax = 80f;

        [Tooltip("Israrcı: reddedilince bir kez daha ısrar etme olasılığı (0-1). docs/11: 0,5. Diğer tiplerde 0.")]
        [SerializeField, Range(0f, 1f)] private float _insistChance;

        [Tooltip("Yürüme hızı (m/sn).")]
        [SerializeField, Min(0.1f)] private float _walkSpeed = 1.4f;

        [Tooltip("Greybox kapsül rengi (görsel stil kararı değildir).")]
        [SerializeField] private Color _greyboxColor = new Color(0.35f, 0.6f, 0.95f);

        public string Id => _id;

        public CustomerDestination Destination => _destination;

        public float WalkSpeed => _walkSpeed;

        public Color GreyboxColor => _greyboxColor;

        public CustomerTypeSpec ToSpec() =>
            new CustomerTypeSpec(_id, _destination, _baseMood, _waitMoodLossPer10s, _serviceSecondsMin, _serviceSecondsMax, _insistChance);
    }
}
