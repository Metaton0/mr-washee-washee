using System;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Aklama ve kasa sayıları, düz C# (testte Unity'siz kurulur). Değerler <see cref="LaunderingConfig"/>'ten gelir
    /// ([docs/10](../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).
    /// </summary>
    public sealed class LaunderingRules
    {
        public LaunderingRules(int maxLoadAmount, int safeConcurrentLoads, float standInSlowdown, float autoLaunderShare,
            int cashOutCommission, float cashOutTicketSeconds, float sackFillSeconds = 1f)
        {
            if (maxLoadAmount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLoadAmount), "Bir yük en az 1 ₺ olmalı.");
            }

            if (safeConcurrentLoads < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(safeConcurrentLoads), "Güvenli yük sayısı negatif olamaz.");
            }

            if (!(standInSlowdown >= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(standInSlowdown), "Yerine geçen yavaşlığı en az 1 olmalı.");
            }

            if (!(autoLaunderShare >= 0f && autoLaunderShare <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(autoLaunderShare), "Kendiliğinden aklama payı 0-1 arasında olmalı.");
            }

            if (cashOutCommission < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cashOutCommission), "Komisyon negatif olamaz.");
            }

            if (!(cashOutTicketSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(cashOutTicketSeconds), "Fiş bekleme süresi pozitif olmalı.");
            }

            if (!(sackFillSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(sackFillSeconds), "Çuval doldurma süresi pozitif olmalı.");
            }

            MaxLoadAmount = maxLoadAmount;
            SafeConcurrentLoads = safeConcurrentLoads;
            StandInSlowdown = standInSlowdown;
            AutoLaunderShare = autoLaunderShare;
            CashOutCommission = cashOutCommission;
            CashOutTicketSeconds = cashOutTicketSeconds;
            SackFillSeconds = sackFillSeconds;
        }

        /// <summary>Bir aklama yükünün en fazla tutarı (₺). docs/10: 150.</summary>
        public int MaxLoadAmount { get; }

        /// <summary>Aynı anda şüphesiz dönebilecek yük sayısı. Bunun üstündeki her yeni yük şüphe getirir. docs/10: 2.</summary>
        public int SafeConcurrentLoads { get; }

        /// <summary>Barmen boş kasiyerin yerine aklarsa yük süresi çarpanı. docs/10: ×1,5.</summary>
        public float StandInSlowdown { get; }

        /// <summary>Kasiyer (ve yerine geçecek barmen) yoksa gün sonunda kirli paranın temize geçen payı. docs/10: %70.</summary>
        public float AutoLaunderShare { get; }

        /// <summary>Öneri: kasiyerin nakite çevirdiği her fiş için komisyon (₺, kirli).</summary>
        public int CashOutCommission { get; }

        /// <summary>Öneri: çıkan müşterinin fişi kasada kaç saniye bekler; süre dolarsa müşteri kendi çıkar (komisyon yok).</summary>
        public float CashOutTicketSeconds { get; }

        /// <summary>Öneri: kasiyerin para çuvalını doldurma süresi (sn); başkası <see cref="StandInSlowdown"/> kat uzun doldurur.</summary>
        public float SackFillSeconds { get; }
    }
}
