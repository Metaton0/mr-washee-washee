using UnityEngine;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Bir geliştirme (docs/10 "Geliştirmeler"): fiyat ve açılış günü. Yeni: <c>Assets &gt; Create &gt; MrWashee &gt;
    /// Upgrades &gt; Upgrade Definition</c>, sonra <see cref="UpgradeCatalog"/>'a eklenir.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Upgrades/Upgrade Definition", fileName = "Upgrade")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        [Tooltip("Sabit metin id (kayıtta durur, yayına çıkınca değişmez). Ör. cctv, table_3.")]
        [SerializeField] private string _id = "";

        [Tooltip("Adının metin anahtarı (UI tablosu), ör. upgrades.item.cctv.")]
        [SerializeField] private string _nameKey = "";

        [Tooltip("Temiz para fiyatı (₺).")]
        [Min(0)] [SerializeField] private int _price;

        [Tooltip("Bu günün sonundaki geliştirme ekranında satışa çıkar (docs/10 \"Açılış\").")]
        [Min(1)] [SerializeField] private int _unlockAfterDay = 1;

        [SerializeField] private UpgradeEffect _effect;

        [Tooltip("Bu oda (build modu, ör. room.casino_back) açılmadan satın alınamaz. Boş: oda şartı yok (#155).")]
        [SerializeField] private string _requiresRoom = "";

        public string Id => _id;

        public string NameKey => _nameKey;

        public int Price => _price;

        public int UnlockAfterDay => _unlockAfterDay;

        public UpgradeEffect Effect => _effect;

        public string RequiresRoom => _requiresRoom;

        public UpgradeOffer CreateOffer() => new UpgradeOffer(_id, _nameKey, _price, _unlockAfterDay, _effect, _requiresRoom);
    }
}
