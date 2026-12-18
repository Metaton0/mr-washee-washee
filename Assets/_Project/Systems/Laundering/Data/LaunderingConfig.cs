using UnityEngine;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Aklama ve kasa sayıları ([docs/10](../../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).
    /// Başlangıç değerleri docs/10'dan (öneri); ayar burada yapılır, kodda sayı yoktur. Yük süresi makinenin yıkama
    /// süresidir (<c>MachineConfig</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "LaunderingConfig", menuName = "MrWashee/Laundering/Laundering Config")]
    public sealed class LaunderingConfig : ScriptableObject
    {
        [Tooltip("Bir aklama yükünün en fazla tutarı (₺, kirli → temiz).")]
        [Min(1)] [SerializeField] private int _maxLoadAmount = 150;

        [Tooltip("Aynı anda şüphesiz dönebilecek yük sayısı. Üstündeki her yeni yük şüphe getirir (miktar SuspicionConfig'te).")]
        [Min(0)] [SerializeField] private int _safeConcurrentLoads = 2;

        [Tooltip("Barmen boş kasiyerin yerine aklarsa yük süresi çarpanı.")]
        [Min(1f)] [SerializeField] private float _standInSlowdown = 1.5f;

        [Tooltip("Kasiyer yoksa gün sonunda kirli paranın kendiliğinden temize geçen payı (0-1).")]
        [Range(0f, 1f)] [SerializeField] private float _autoLaunderShare = 0.85f;

        [Tooltip("Öneri: kasiyerin nakite çevirdiği her fiş için komisyon (₺, kirli).")]
        [Min(0)] [SerializeField] private int _cashOutCommission = 10;

        [Tooltip("Öneri: çıkan müşterinin fişi kasada kaç saniye bekler.")]
        [Min(1f)] [SerializeField] private float _cashOutTicketSeconds = 30f;

        public int MaxLoadAmount => _maxLoadAmount;
        public int SafeConcurrentLoads => _safeConcurrentLoads;
        public float StandInSlowdown => _standInSlowdown;
        public float AutoLaunderShare => _autoLaunderShare;
        public int CashOutCommission => _cashOutCommission;
        public float CashOutTicketSeconds => _cashOutTicketSeconds;

        public LaunderingRules CreateRules() => new LaunderingRules(_maxLoadAmount, _safeConcurrentLoads, _standInSlowdown,
            _autoLaunderShare, _cashOutCommission, _cashOutTicketSeconds);
    }
}
