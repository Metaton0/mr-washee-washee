namespace MrWashee.Shared
{
    /// <summary>Gün içi online sipariş verildi (Orders, docs/26 §4). <see cref="Cost"/> sigorta dahil ödenen temiz para.</summary>
    public readonly struct OrderPlaced : IGameEvent
    {
        public int OrderId { get; }
        public string ItemId { get; }
        public bool Insured { get; }
        public int Cost { get; }

        public OrderPlaced(int orderId, string itemId, bool insured, int cost)
        {
            OrderId = orderId;
            ItemId = itemId ?? string.Empty;
            Insured = insured;
            Cost = cost < 0 ? 0 : cost;
        }
    }

    /// <summary>Kurye paketi teslim noktasına (depo) bıraktı.</summary>
    public readonly struct OrderDelivered : IGameEvent
    {
        public int OrderId { get; }

        public OrderDelivered(int orderId)
        {
            OrderId = orderId;
        }
    }

    /// <summary>Hırsız paketi kaptı.</summary>
    public readonly struct OrderStolen : IGameEvent
    {
        public int OrderId { get; }

        public OrderStolen(int orderId)
        {
            OrderId = orderId;
        }
    }

    /// <summary>Hırsız yere serildi, paket düştü ve geri alınabilir.</summary>
    public readonly struct OrderRecovered : IGameEvent
    {
        public int OrderId { get; }

        public OrderRecovered(int orderId)
        {
            OrderId = orderId;
        }
    }

    /// <summary>Hırsız paketle kaçtı. <see cref="Refund"/> sigortadan geri gelen temiz para (sigortasızsa 0).</summary>
    public readonly struct OrderLost : IGameEvent
    {
        public int OrderId { get; }
        public string ItemId { get; }
        public int Refund { get; }

        public OrderLost(int orderId, string itemId, int refund)
        {
            OrderId = orderId;
            ItemId = itemId ?? string.Empty;
            Refund = refund < 0 ? 0 : refund;
        }
    }

    /// <summary>Paket açıldı; içerik stoğa ya da yerleştirilmeyi bekleyenlere geçti.</summary>
    public readonly struct OrderOpened : IGameEvent
    {
        public int OrderId { get; }
        public string ItemId { get; }
        public int Quantity { get; }
        public bool Placeable { get; }

        public OrderOpened(int orderId, string itemId, int quantity, bool placeable)
        {
            OrderId = orderId;
            ItemId = itemId ?? string.Empty;
            Quantity = quantity < 1 ? 1 : quantity;
            Placeable = placeable;
        }
    }
}
