using System;
using MrWashee.Shared;

namespace MrWashee.Customers
{
    /// <summary>
    /// Bir müşteri tipinin mantığın kullandığı değerleri (<see cref="CustomerTypeDefinition"/>'dan gelir).
    /// Düz veri; testler doğrudan kurar.
    /// </summary>
    public readonly struct CustomerTypeSpec
    {
        public string Id { get; }

        /// <summary>Doğru hedef: çamaşır müşterisi makine, eski müşteri gazino, ısrarcı dışarı (reddedilmeli).</summary>
        public CustomerDestination Destination { get; }

        /// <summary>Başlangıç mutluluğu (0-100).</summary>
        public float BaseMood { get; }

        /// <summary>Sırada / tezgahta beklerken her 10 sn'de mutluluk kaybı.</summary>
        public float WaitMoodLossPer10s { get; }

        public float ServiceSecondsMin { get; }

        public float ServiceSecondsMax { get; }

        /// <summary>
        /// Reddedilince bir kez daha ısrar etme olasılığı (0-1). docs/11 ısrarcı: %50. İkinci retten sonra
        /// tezgahta oyalanıp perdeye yürür; kavgacı dışarı atar ya da sabrı bitince gider.
        /// </summary>
        public float InsistChance { get; }

        /// <summary>Hedefteyken (masada) her 10 sn'de mutluluk kaybı; 0 = yok (obur misafir: yiyecek gelmezse söylenir).</summary>
        public float TableMoodLossPer10s { get; }

        /// <summary>Tek başına oynamaz: masada kimse yoksa barda bekler (öneri).</summary>
        public bool NeedsCompany { get; }

        /// <summary>Yanlışlıkla gazinoya girince kalıp oynama olasılığı (0-1; öneri).</summary>
        public float CasinoCuriosity { get; }

        /// <summary>Gazinoyu görüp ilgilenmezse çamaşırı için tezgaha geri döner mi? Hayırsa çıkar.</summary>
        public bool ComesBack { get; }

        /// <summary>Reddedilmesi gereken tip mi (ısrarcı / meraklı)?</summary>
        public bool IsTrespasser => Destination == CustomerDestination.Outside;

        public CustomerTypeSpec(string id, CustomerDestination destination, float baseMood, float waitMoodLossPer10s,
            float serviceSecondsMin, float serviceSecondsMax, float insistChance = 0f, float tableMoodLossPer10s = 0f,
            bool needsCompany = false, float casinoCuriosity = 0f, bool comesBack = false)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Müşteri tipi id'si boş olamaz.", nameof(id));
            }

            Id = id;
            Destination = destination;
            BaseMood = Math.Max(0f, Math.Min(100f, baseMood));
            WaitMoodLossPer10s = Math.Max(0f, waitMoodLossPer10s);
            ServiceSecondsMin = Math.Max(0f, Math.Min(serviceSecondsMin, serviceSecondsMax));
            ServiceSecondsMax = Math.Max(ServiceSecondsMin, serviceSecondsMax);
            TableMoodLossPer10s = Math.Max(0f, tableMoodLossPer10s);
            InsistChance = Math.Max(0f, Math.Min(1f, insistChance));
            NeedsCompany = needsCompany;
            CasinoCuriosity = Math.Max(0f, Math.Min(1f, casinoCuriosity));
            ComesBack = comesBack;
        }
    }
}
