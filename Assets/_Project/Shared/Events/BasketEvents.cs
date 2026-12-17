namespace MrWashee.Shared
{
    /// <summary>Sepetten ne çıktı ([docs/11](../../../../docs/11-npc.md#sepetli-npc)). Sayılar sabittir (ağda bu sayı gider).</summary>
    public enum BasketContent
    {
        /// <summary>Sadece çamaşır: normal yıkama ücreti (temiz).</summary>
        Laundry = 0,

        /// <summary>Para dolu: kirli para, aklanması gerekir.</summary>
        Money = 1,

        /// <summary>Tuzak: işaretli para. Para gibi görünür; aklanırsa şüphe artar.</summary>
        MarkedMoney = 2,
    }

    /// <summary>Tezgaha bir sepet bırakıldı (içerik henüz bilinmiyor). Yayıncı: <c>Baskets</c> (yalnızca host).</summary>
    public readonly struct BasketDelivered : IGameEvent
    {
        /// <summary>Oyun içi sepet numarası (1'den).</summary>
        public int BasketId { get; }

        public int DayNumber { get; }

        public BasketDelivered(int basketId, int dayNumber)
        {
            BasketId = basketId;
            DayNumber = dayNumber;
        }
    }

    /// <summary>Sepet açılmaya başladı (herkesin göreceği yavaş açılış). Yayıncı: <c>Baskets</c> (yalnızca host).</summary>
    public readonly struct BasketOpeningStarted : IGameEvent
    {
        public int BasketId { get; }

        /// <summary>Açılışın süresi (sn); görünüm animasyonu buna göre oynar.</summary>
        public float DurationSeconds { get; }

        public BasketOpeningStarted(int basketId, float durationSeconds)
        {
            BasketId = basketId;
            DurationSeconds = durationSeconds;
        }
    }

    /// <summary>Sepet açıldı ve içeriği belli oldu. Yayıncı: <c>Baskets</c> (yalnızca host).</summary>
    public readonly struct BasketOpened : IGameEvent
    {
        public int BasketId { get; }

        public BasketContent Content { get; }

        /// <summary>Çıkan para (₺, kirli); çamaşırsa 0.</summary>
        public int Amount { get; }

        public BasketOpened(int basketId, BasketContent content, int amount)
        {
            BasketId = basketId;
            Content = content;
            Amount = amount;
        }
    }

    /// <summary>
    /// Sepetli NPC tezgaha vardı ve sepeti bıraktı (docs/11). Yayıncı: <c>Customers</c> (host). <c>Baskets</c> bunu
    /// <c>basket_arrives</c> gün olayı gibi karşılar: tezgaha bir sepet koyar.
    /// </summary>
    public readonly struct BasketCarrierArrived : IGameEvent
    {
        public int DayNumber { get; }

        public BasketCarrierArrived(int dayNumber)
        {
            DayNumber = dayNumber;
        }
    }
}
