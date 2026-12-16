namespace MrWashee.Entry
{
    /// <summary>Bir müşteri tipinin cümlesine hangi kelime girer (docs/11 "Şifre varyasyonları").</summary>
    public enum WordSource
    {
        /// <summary>Kelime yok (çamaşır müşterisi: "Bir yıkama lütfen").</summary>
        None = 0,
        /// <summary>Doğru şifre (eski müşteri, hileci).</summary>
        Password = 1,
        /// <summary>Benzer ama yanlış kelime (ısrarcı / meraklı).</summary>
        Decoy = 2,
    }
}
