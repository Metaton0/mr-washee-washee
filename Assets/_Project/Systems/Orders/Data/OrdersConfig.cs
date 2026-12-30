using System;
using System.Collections.Generic;
using MrWashee.Shared;
using TMPro;
using UnityEngine;

namespace MrWashee.Orders
{
    /// <summary>
    /// Gün içi sipariş, kurye ve hırsız sayıları (docs/10 "Sipariş ve hırsız", Öneri). Katalog fiyatları docs'ta yok: <b>Öneri</b>.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Orders/Orders Config", fileName = "OrdersConfig")]
    public sealed class OrdersConfig : ScriptableObject
    {
        [Serializable]
        public sealed class CatalogEntry
        {
            [Tooltip("Sabit metin id (İngilizce, küçük harf). Ad metni: Orders tablosu 'item.<id>.name'.")]
            public string id;
            [Tooltip("Fiyat (temiz ₺).")]
            [Min(0)] public int price;
            [Tooltip("Paket açılınca gelen adet.")]
            [Min(1)] public int quantity = 1;
            [Tooltip("Build modunda yerleştirilen eşya (tabure, masa…); değilse sarf (stoğa girer).")]
            public bool placeable;
            [Tooltip("Sarf malzemesinin bir adedi kaç kez kullanılır (içki, yıkama, el). Etkisi Bar, Machines ve Tables ayarında.")]
            [Min(1)] public int uses = 1;
        }

        [Header("Katalog (Öneri: docs/26 §4)")]
        [SerializeField]
        private List<CatalogEntry> _catalog = new List<CatalogEntry>
        {
            new CatalogEntry { id = SupplyIds.DrinksCrate, price = 120, quantity = 1, uses = 12 },
            new CatalogEntry { id = SupplyIds.Detergent, price = 60, quantity = 1, uses = 15 },
            new CatalogEntry { id = SupplyIds.ChipSet, price = 150, quantity = 1, uses = 150 },
            new CatalogEntry { id = "stool", price = 80, quantity = 1, placeable = true }
        };

        [Header("Teslimat ve hırsız (docs/10)")]
        [Tooltip("Teslimat süresi alt sınırı (gerçek sn).")]
        [Min(0f)][SerializeField] private float _deliveryMinSeconds = 120f;
        [Tooltip("Teslimat süresi üst sınırı (gerçek sn).")]
        [Min(0f)][SerializeField] private float _deliveryMaxSeconds = 240f;
        [Tooltip("Paket bu kadar alınmazsa hırsız zarı atılır (sn).")]
        [Min(0f)][SerializeField] private float _unattendedSeconds = 45f;
        [Tooltip("Bekleme dolunca hırsız gelme olasılığı (0-1).")]
        [Range(0f, 1f)][SerializeField] private float _thiefChance = 0.4f;
        [Tooltip("Sigorta primi: fiyatın oranı.")]
        [Range(0f, 1f)][SerializeField] private float _insuranceRatio = 0.15f;
        [Tooltip("Aynı anda en fazla açık sipariş (Öneri).")]
        [Min(1)][SerializeField] private int _maxActiveOrders = 3;

        [Header("NPC'ler (Öneri)")]
        [Tooltip("Kuryenin yürüme hızı (m/sn).")]
        [Min(0.1f)][SerializeField] private float _courierSpeed = 2.2f;
        [Tooltip("Hırsızın pakete yürüme hızı (m/sn).")]
        [Min(0.1f)][SerializeField] private float _thiefWalkSpeed = 2.4f;
        [Tooltip("Hırsızın paketle kaçış hızı (m/sn); koşan oyuncudan biraz yavaş olmalı.")]
        [Min(0.1f)][SerializeField] private float _thiefRunSpeed = 4.2f;
        [Tooltip("Paketi kendi ortasından bu kadar öne bırakır, oradan kaldırır (m).")]
        [Min(0.1f)][SerializeField] private float _boxDistance = 0.6f;
        [Tooltip("Yolu daha yakına çıkmıyorsa pakete en çok bu kadar uzaktan uzanır; sokağın ucuna da bu kadar yaklaşınca gitmiş sayılır (m).")]
        [Min(0.1f)][SerializeField] private float _reachDistance = 1.1f;
        [Tooltip("Pakete dönme hızı (derece/sn).")]
        [Min(1f)][SerializeField] private float _turnSpeed = 360f;
        [Tooltip("Teslim noktasında paket varsa yenisi bu kadar ileriye bırakılır (m).")]
        [Min(0.1f)][SerializeField] private float _dropSpacing = 0.9f;
        [Tooltip("NPC hedefe ulaşamazsa bu kadar sn sonra vazgeçer (kurye paketi olduğu yere bırakır).")]
        [Min(1f)][SerializeField] private float _npcGiveUpSeconds = 40f;
        [Tooltip("İşini bitiren NPC çıkışta bu kadar sn sonra silinir.")]
        [Min(0f)][SerializeField] private float _despawnSeconds = 1f;

        [Header("Sözler (Öneri, oyun testi)")]
        [Tooltip("Kuryenin paketi bırakınca söylediği (Dialogue tablosu); biri rastgele seçilir.")]
        [SerializeField] private string[] _courierLines = Array.Empty<string>();
        [Tooltip("Açılan paketin üstünde yazan (UI tablosu; {0} eşya, {1} adet): stoğa giren, yerleştirilecek eşya.")]
        [SerializeField] private string _stockedKey = "orders.package.stocked";
        [SerializeField] private string _placeableKey = "orders.package.placeable";
        [SerializeField, Min(0.5f)] private float _speechSeconds = 5f;
        [Tooltip("Balonun yüksekliği (m): kuryenin ayağından, paketin ortasından.")]
        [SerializeField] private Vector2 _speechHeight = new Vector2(2.1f, 0.9f);
        [SerializeField, Min(0.1f)] private float _speechSize = 1.6f;
        [Tooltip("Müşterinin balonuyla aynı yazı tipi ve malzeme (Sipariş kurulumu bağlar).")]
        [SerializeField] private TMP_FontAsset _speechFont;
        [SerializeField] private Material _speechBubble;

        public IReadOnlyList<string> CourierLines => _courierLines;
        public float SpeechSeconds => _speechSeconds;
        public float CourierSpeechHeight => _speechHeight.x;
        public float PackageSpeechHeight => _speechHeight.y;
        public float SpeechSize => _speechSize;
        public TMP_FontAsset SpeechFont => _speechFont;
        public Material SpeechBubble => _speechBubble;

        /// <summary>Açılan paketin mesajının anahtarı.</summary>
        public string OpenedKey(bool placeable) => placeable ? _placeableKey : _stockedKey;

        public IReadOnlyList<CatalogEntry> CatalogEntries => _catalog;
        public float CourierSpeed => _courierSpeed;
        public float ThiefWalkSpeed => _thiefWalkSpeed;
        public float ThiefRunSpeed => _thiefRunSpeed;
        public float BoxDistance => _boxDistance;
        public float ReachDistance => _reachDistance;
        public float TurnSpeed => _turnSpeed;
        public float DropSpacing => _dropSpacing;
        public float NpcGiveUpSeconds => _npcGiveUpSeconds;
        public float DespawnSeconds => _despawnSeconds;

        public OrderRules CreateRules() =>
            new OrderRules(_deliveryMinSeconds, _deliveryMaxSeconds, _unattendedSeconds, _thiefChance, _insuranceRatio, _maxActiveOrders);

        public List<OrderCatalogItem> CreateCatalog()
        {
            var list = new List<OrderCatalogItem>();
            foreach (var entry in _catalog)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.id))
                {
                    list.Add(new OrderCatalogItem(entry.id, entry.price, entry.quantity, entry.placeable, entry.uses));
                }
            }

            return list;
        }
    }
}
