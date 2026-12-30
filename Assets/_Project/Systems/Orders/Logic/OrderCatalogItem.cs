using System;

namespace MrWashee.Orders
{
    /// <summary>Katalogdaki bir satır (docs/26 §4). Fiyat temiz para; <see cref="Placeable"/> eşyalar build modunda yerleştirilir.</summary>
    public readonly struct OrderCatalogItem
    {
        /// <summary>Sabit metin id (kayıtta ve olaylarda bu durur).</summary>
        public string Id { get; }

        public int Price { get; }

        /// <summary>Paket açılınca gelen adet.</summary>
        public int Quantity { get; }

        public bool Placeable { get; }

        /// <summary>Sarf malzemesinin bir adedi kaç kez kullanılır (kasada kaç içki, kutuda kaç yıkama).</summary>
        public int Uses { get; }

        public OrderCatalogItem(string id, int price, int quantity, bool placeable, int uses = 1)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Katalog id boş olamaz.", nameof(id));
            }

            Id = id;
            Price = price < 0 ? 0 : price;
            Quantity = quantity < 1 ? 1 : quantity;
            Placeable = placeable;
            Uses = uses < 1 ? 1 : uses;
        }
    }
}
