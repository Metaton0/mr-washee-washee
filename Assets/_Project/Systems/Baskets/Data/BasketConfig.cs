using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Baskets
{
    /// <summary>
    /// Sepet sayıları ([docs/11](../../../../../docs/11-npc.md#sepetli-npc) öneri değerleri). Ayar burada yapılır,
    /// kodda sayı yoktur.
    /// </summary>
    [CreateAssetMenu(fileName = "BasketConfig", menuName = "MrWashee/Baskets/Basket Config")]
    public sealed class BasketConfig : ScriptableObject
    {
        [Header("İçerik olasılıkları")]
        [Tooltip("Demo günlerinde 'sadece çamaşır' olasılığı (kalanı para dolu).")]
        [Range(0f, 1f)] [SerializeField] private float _earlyLaundryChance = 0.55f;

        [Tooltip("Bu günden itibaren sonraki olasılıklar ve tuzak geçerli.")]
        [Min(1)] [SerializeField] private int _laterFromDay = 6;

        [Tooltip("Sonraki günlerde 'sadece çamaşır' olasılığı.")]
        [Range(0f, 1f)] [SerializeField] private float _laterLaundryChance = 0.5f;

        [Tooltip("Sonraki günlerde tuzak (işaretli para) olasılığı. Kalanı para dolu.")]
        [Range(0f, 1f)] [SerializeField] private float _laterMarkedChance = 0.1f;

        [Header("Miktarlar")]
        [Tooltip("Para dolu sepet en az (₺ kirli).")]
        [Min(0)] [SerializeField] private int _moneyMin = 250;

        [Tooltip("Para dolu sepet en çok (₺ kirli).")]
        [Min(0)] [SerializeField] private int _moneyMax = 600;

        [Tooltip("Çamaşır sepeti ücreti (₺ temiz).")]
        [Min(0)] [SerializeField] private int _laundryFee = 30;

        [Header("Akış")]
        [Tooltip("Açılış süresi (sn): yavaş, herkes görsün diye.")]
        [Min(0f)] [SerializeField] private float _openSeconds = 3f;

        [Tooltip("İlk sepetten sonra ek sepet şansının olduğu gün.")]
        [Min(1)] [SerializeField] private int _extraBasketDay = 5;

        [Tooltip("Ek sepet olasılığı.")]
        [Range(0f, 1f)] [SerializeField] private float _extraBasketChance = 0.3f;

        [Tooltip("Ek sepet, ilk sepet açıldıktan kaç sn sonra gelir.")]
        [Min(0f)] [SerializeField] private float _extraBasketDelaySeconds = 90f;

        public BasketRules CreateRules() => new BasketRules(
            _earlyLaundryChance, _laterFromDay, _laterLaundryChance, _laterMarkedChance,
            _moneyMin, Mathf.Max(_moneyMin, _moneyMax), _laundryFee, _openSeconds,
            _extraBasketDay, _extraBasketChance, _extraBasketDelaySeconds);

        /// <summary>Host: tezgahı kurar.</summary>
        public BasketCounter CreateCounter(EventBus bus, Treasury treasury, RunSeed seed, int basketsDeliveredBefore = 0) =>
            new BasketCounter(CreateRules(), bus, treasury, seed, basketsDeliveredBefore);
    }
}
