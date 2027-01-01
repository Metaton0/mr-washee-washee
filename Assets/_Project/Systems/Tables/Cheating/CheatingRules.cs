using System;
using System.Collections.Generic;

namespace MrWashee.Tables
{
    /// <summary>
    /// Hileci kuralları, düz C# ([docs/11](../../../../../docs/11-npc.md#hileciler), [docs/10](../../../../../docs/10-denge.md)).
    /// <c>CheatingConfig.CreateRules</c> üretir; sayılar SO'da, kodda yok.
    /// </summary>
    public sealed class CheatingRules
    {
        public CheatingRules(
            IReadOnlyList<CheatMethod> methodPool,
            int methodsPerRun,
            IReadOnlyCollection<string> eligibleTypeIds,
            int firstRandomDay,
            float randomChance,
            float emptySpotterChanceMultiplier,
            string scriptedEventId,
            float signIntervalMin,
            float signIntervalMax,
            float signDuration,
            float tutorialIntervalMultiplier,
            float deniedIntervalMultiplier,
            float catchWindowSeconds,
            float sightRange,
            float sightHalfAngle,
            int caughtBounty,
            int uncaughtPenalty,
            float spotterCatchWindowSeconds = 0f)
        {
            if (methodPool == null || methodPool.Count == 0)
            {
                throw new ArgumentException("En az bir hile yöntemi olmalı.", nameof(methodPool));
            }

            var single = 0;
            foreach (var method in methodPool)
            {
                if (method == null)
                {
                    throw new ArgumentException("Yöntem listesinde boş öğe var.", nameof(methodPool));
                }

                if (!method.Partnered)
                {
                    single++;
                }
            }

            if (single == 0)
            {
                throw new ArgumentException("En az bir tek kişilik yöntem olmalı (öğretici hileci için).", nameof(methodPool));
            }

            if (methodsPerRun < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(methodsPerRun));
            }

            if (!(signIntervalMin > 0f) || signIntervalMax < signIntervalMin)
            {
                throw new ArgumentOutOfRangeException(nameof(signIntervalMin), "İşaret aralığı pozitif, alt sınır ≤ üst sınır olmalı.");
            }

            if (!(signDuration > 0f) || !(catchWindowSeconds >= 0f) || !(sightRange > 0f) || !(sightHalfAngle > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(signDuration), "Süreler ve görüş değerleri pozitif olmalı.");
            }

            if (!(randomChance >= 0f && randomChance <= 1f) || !(emptySpotterChanceMultiplier >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(randomChance));
            }

            if (!(tutorialIntervalMultiplier > 0f) || !(deniedIntervalMultiplier >= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(deniedIntervalMultiplier));
            }

            if (caughtBounty < 0 || uncaughtPenalty < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(uncaughtPenalty), "Para değerleri negatif olamaz.");
            }

            MethodPool = methodPool;
            MethodsPerRun = Math.Min(methodsPerRun, methodPool.Count);
            EligibleTypeIds = new HashSet<string>(eligibleTypeIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            FirstRandomDay = firstRandomDay;
            RandomChance = randomChance;
            EmptySpotterChanceMultiplier = emptySpotterChanceMultiplier;
            ScriptedEventId = scriptedEventId ?? string.Empty;
            SignIntervalMin = signIntervalMin;
            SignIntervalMax = signIntervalMax;
            SignDuration = signDuration;
            TutorialIntervalMultiplier = tutorialIntervalMultiplier;
            DeniedIntervalMultiplier = deniedIntervalMultiplier;
            CatchWindowSeconds = catchWindowSeconds;
            SpotterCatchWindowSeconds = Math.Max(catchWindowSeconds, spotterCatchWindowSeconds);
            SightRange = sightRange;
            SightHalfAngle = sightHalfAngle;
            CaughtBounty = caughtBounty;
            UncaughtPenalty = uncaughtPenalty;
        }

        /// <summary>Yöntem havuzu (docs/11: 5 yöntem).</summary>
        public IReadOnlyList<CheatMethod> MethodPool { get; }

        /// <summary>Her oyunda seçilen yöntem sayısı (docs/11: 3).</summary>
        public int MethodsPerRun { get; }

        /// <summary>Hileci olabilen müşteri tipleri (eski müşteri: <c>regular</c>).</summary>
        public HashSet<string> EligibleTypeIds { get; }

        /// <summary>Rastgele hilecinin başladığı gün (docs/11: 3).</summary>
        public int FirstRandomDay { get; }

        /// <summary>Masaya oturan uygun müşterinin hileci olma olasılığı (docs/11: %10), ölçekten önce.</summary>
        public float RandomChance { get; }

        /// <summary>Hile tespitçisi rolü boşsa olasılık çarpanı (docs/10: ×0,5).</summary>
        public float EmptySpotterChanceMultiplier { get; }

        /// <summary>Senaryolu hilecinin gün olayı (2. gün: <c>cheater_arrives</c>).</summary>
        public string ScriptedEventId { get; }

        public float SignIntervalMin { get; }

        public float SignIntervalMax { get; }

        /// <summary>İşaretin görünme süresi (docs/11: 1,5 sn).</summary>
        public float SignDuration { get; }

        /// <summary>Senaryolu (öğretici) hilecinin aralık çarpanı: işareti sık gösterir.</summary>
        public float TutorialIntervalMultiplier { get; }

        /// <summary>İşaret görülmeden suçlanan hilecinin aralık çarpanı (docs/11: iki katı).</summary>
        public float DeniedIntervalMultiplier { get; }

        /// <summary>İşareti gördükten sonra yakalamak için süre (docs/11: 4 sn).</summary>
        public float CatchWindowSeconds { get; }

        /// <summary>Aynı süre, hile tespitçisi için (öneri); ötekilerden kısa olamaz.</summary>
        public float SpotterCatchWindowSeconds { get; }

        /// <summary>İşareti görme mesafesi (docs/11: 6 m).</summary>
        public float SightRange { get; }

        /// <summary>"Bakıyor" sayılan açı, bakış yönünden (derece).</summary>
        public float SightHalfAngle { get; }

        /// <summary>Yakalanan hilecinin el konan parası (₺ kirli, <c>EconomyConfig</c>).</summary>
        public int CaughtBounty { get; }

        /// <summary>Gün sonu yakalanmayan hileci başına ceza (₺, <c>EconomyConfig</c>).</summary>
        public int UncaughtPenalty { get; }
    }
}
