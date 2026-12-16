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

        /// <summary>Doğru hedef: çamaşır müşterisi makine, eski müşteri gazino.</summary>
        public CustomerDestination Destination { get; }

        /// <summary>Başlangıç mutluluğu (0-100).</summary>
        public float BaseMood { get; }

        /// <summary>Sırada / tezgahta beklerken her 10 sn'de mutluluk kaybı.</summary>
        public float WaitMoodLossPer10s { get; }

        public float ServiceSecondsMin { get; }

        public float ServiceSecondsMax { get; }

        public CustomerTypeSpec(string id, CustomerDestination destination, float baseMood, float waitMoodLossPer10s,
            float serviceSecondsMin, float serviceSecondsMax)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Müşteri tipi id'si boş olamaz.", nameof(id));
            }

            if (destination == CustomerDestination.Outside)
            {
                throw new ArgumentException("Bir müşteri tipinin hedefi dışarı olamaz.", nameof(destination));
            }

            Id = id;
            Destination = destination;
            BaseMood = Math.Max(0f, Math.Min(100f, baseMood));
            WaitMoodLossPer10s = Math.Max(0f, waitMoodLossPer10s);
            ServiceSecondsMin = Math.Max(0f, Math.Min(serviceSecondsMin, serviceSecondsMax));
            ServiceSecondsMax = Math.Max(ServiceSecondsMin, serviceSecondsMax);
        }
    }
}
