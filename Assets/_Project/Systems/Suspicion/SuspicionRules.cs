using System;
using MrWashee.Shared;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Şüphe sayıları, düz C# (testte Unity'siz kurulur). Değerler <see cref="SuspicionConfig"/>'ten gelir;
    /// kodda sayı yoktur ([docs/10](../../../../docs/10-denge.md#şüphe-suspicionconfig)).
    /// Artıranlar pozitif, azaltanlar da pozitif tutulur; yön <see cref="SuspicionMeter"/>'dadır.
    /// </summary>
    public sealed class SuspicionRules
    {
        /// <summary>Barın tavanı (docs/10: şüphe 0-100).</summary>
        public const float MaxValue = 100f;

        private readonly float[] _incidentDeltas;

        /// <param name="revealDay">Barın oyunculara açıldığı gün (docs/10: 4).</param>
        /// <param name="majorBrawl">Büyük arbede artışı.</param>
        /// <param name="thrownOut">Biri dışarı atıldı artışı.</param>
        /// <param name="nightlyDecay">Her gün başında düşüş (ilk gün hariç).</param>
        /// <param name="customerServedDailyCap">Normal müşteri düşüşünün günlük üst sınırı.</param>
        /// <param name="incidentDeltas"><see cref="SuspicionIncidentKind"/> sırasıyla işaretli değişimler (azaltanlar negatif).</param>
        /// <param name="watchedFrom">"Göz var" eşiği.</param>
        /// <param name="tailedFrom">"Takip" eşiği.</param>
        /// <param name="hotFrom">"Sıcak" eşiği.</param>
        public SuspicionRules(
            int revealDay,
            float majorBrawl,
            float thrownOut,
            float nightlyDecay,
            float customerServedDailyCap,
            float[] incidentDeltas,
            float watchedFrom,
            float tailedFrom,
            float hotFrom)
        {
            if (revealDay < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(revealDay), "Gün 1'den küçük olamaz.");
            }

            RequireNonNegative(majorBrawl, nameof(majorBrawl));
            RequireNonNegative(thrownOut, nameof(thrownOut));
            RequireNonNegative(nightlyDecay, nameof(nightlyDecay));
            RequireNonNegative(customerServedDailyCap, nameof(customerServedDailyCap));

            var kindCount = Enum.GetValues(typeof(SuspicionIncidentKind)).Length;
            if (incidentDeltas == null || incidentDeltas.Length != kindCount)
            {
                throw new ArgumentException($"Her olay türü için bir değer gerekli ({kindCount}).", nameof(incidentDeltas));
            }

            if (!(0f < watchedFrom && watchedFrom < tailedFrom && tailedFrom < hotFrom && hotFrom < MaxValue))
            {
                throw new ArgumentException("Eşikler 0 < göz var < takip < sıcak < 100 sırasında olmalı.");
            }

            RevealDay = revealDay;
            MajorBrawl = majorBrawl;
            ThrownOut = thrownOut;
            NightlyDecay = nightlyDecay;
            CustomerServedDailyCap = customerServedDailyCap;
            _incidentDeltas = (float[])incidentDeltas.Clone();
            WatchedFrom = watchedFrom;
            TailedFrom = tailedFrom;
            HotFrom = hotFrom;
        }

        public int RevealDay { get; }

        public float MajorBrawl { get; }

        public float ThrownOut { get; }

        public float NightlyDecay { get; }

        public float CustomerServedDailyCap { get; }

        public float WatchedFrom { get; }

        public float TailedFrom { get; }

        public float HotFrom { get; }

        /// <summary>Olay türünün işaretli değişimi (artıran pozitif, azaltan negatif).</summary>
        public float GetIncidentDelta(SuspicionIncidentKind kind)
        {
            var index = (int)kind;
            if (index < 0 || index >= _incidentDeltas.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            return _incidentDeltas[index];
        }

        /// <summary>Değerin eşik durumu (docs/10 eşik tablosu).</summary>
        public SuspicionLevel GetLevel(float value)
        {
            if (value >= MaxValue)
            {
                return SuspicionLevel.Full;
            }

            if (value >= HotFrom)
            {
                return SuspicionLevel.Hot;
            }

            if (value >= TailedFrom)
            {
                return SuspicionLevel.Tailed;
            }

            return value >= WatchedFrom ? SuspicionLevel.Watched : SuspicionLevel.Calm;
        }

        private static void RequireNonNegative(float value, string name)
        {
            if (value < 0f || float.IsNaN(value))
            {
                throw new ArgumentOutOfRangeException(name, "Değer negatif olamaz.");
            }
        }
    }
}
