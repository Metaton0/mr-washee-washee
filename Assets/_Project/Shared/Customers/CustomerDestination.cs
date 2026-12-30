namespace MrWashee.Shared
{
    /// <summary>
    /// Tezgahtaki müşterinin yönlendirildiği yer (docs/11). Sayılar sabittir, ağda bu sayı gider;
    /// değerlerin yerini değiştirme.
    /// </summary>
    public enum CustomerDestination
    {
        /// <summary>Boş bir çamaşır makinesi.</summary>
        Machine = 0,
        /// <summary>Perdenin arkası: gazino masası.</summary>
        Casino = 1,
        /// <summary>Reddedildi, dışarı.</summary>
        Outside = 2,
    }

    /// <summary>Müşterinin mekandan çıkma nedeni. Sayılar sabittir.</summary>
    public enum CustomerLeaveReason
    {
        /// <summary>Hizmet aldı (yıkama bitti / masada oyununu bitirdi).</summary>
        Served = 0,
        /// <summary>Sabrı (mutluluğu) bitti.</summary>
        Impatient = 1,
        /// <summary>Tezgahta reddedildi.</summary>
        Refused = 2,
        /// <summary>Yanlış yere yönlendirildi (çamaşır müşterisi gazinoya ya da tersi), kırılıp çıktı.</summary>
        Misrouted = 3,
        /// <summary>Gün bitti.</summary>
        DayEnded = 4,
        /// <summary>Sersemletilip kapıdan dışarı atıldı (<c>Combat</c>, docs/13).</summary>
        ThrownOut = 5,
        /// <summary>Dövüldü (sersemletildi ya da yere düştü), kalkınca küsüp çıktı (öneri, docs/13).</summary>
        Assaulted = 6,
        /// <summary>Arkaya bakmak isteyen polis turunu bitirip çıktı (#164). Şüphesini denetim olayları yazar.</summary>
        Inspected = 7,
        /// <summary>Masumken hileci diye suçlandı, kırılıp çıktı (docs/11).</summary>
        Accused = 8,
        /// <summary>Hile yaparken yakalandı, masadan kalkıp gidiyor (öneri).</summary>
        CaughtCheating = 9,
    }
}
