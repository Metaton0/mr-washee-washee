namespace MrWashee.Shared
{
    /// <summary>Gün sonu build modu açıldı/kapandı (docs/26 §3, Upgrades). Yalnızca host yayınlar.</summary>
    public readonly struct BuildModeChanged : IGameEvent
    {
        public bool IsOpen { get; }

        public BuildModeChanged(bool isOpen)
        {
            IsOpen = isOpen;
        }
    }

    /// <summary>Duvar yıkıldı, oda açıldı (kalıcı). <see cref="RoomId"/> sabit metin id, ör. <c>room.casino_ext</c>.</summary>
    public readonly struct RoomOpened : IGameEvent
    {
        public string RoomId { get; }

        public RoomOpened(string roomId)
        {
            RoomId = roomId ?? string.Empty;
        }
    }

    /// <summary>Build modunda bir eşya yerleşti, taşındı ya da satıldı.</summary>
    public readonly struct BuildItemChanged : IGameEvent
    {
        public enum ChangeKind : byte
        {
            Placed,
            Moved,
            Sold
        }

        public ChangeKind Kind { get; }
        public string ItemId { get; }
        public int PlacementId { get; }

        /// <summary>Satışta geri gelen temiz para, diğerlerinde 0.</summary>
        public int Refund { get; }

        public BuildItemChanged(ChangeKind kind, string itemId, int placementId, int refund)
        {
            Kind = kind;
            ItemId = itemId ?? string.Empty;
            PlacementId = placementId;
            Refund = refund < 0 ? 0 : refund;
        }
    }
}
