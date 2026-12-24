using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Suspicion
{
    /// <summary>Sivil polis kuralları (docs/11 "Sivil polis", docs/10 "Eşikler ve sivil polis sıklığı").</summary>
    public sealed class CopRules
    {
        public CopRules(
            IReadOnlyList<string> disguiseIds,
            IReadOnlyList<string> signIds,
            int disguisesPerRun,
            int validSignsPerRun,
            int signsPerCop,
            int scriptedSigns,
            IReadOnlyList<int> copsPerLevel,
            float passwordChanceWhenHot,
            int firstDay,
            IReadOnlyList<float> inspectChancePerLevel = null)
        {
            DisguiseIds = disguiseIds ?? throw new ArgumentNullException(nameof(disguiseIds));
            SignIds = signIds ?? throw new ArgumentNullException(nameof(signIds));
            CopsPerLevel = copsPerLevel ?? throw new ArgumentNullException(nameof(copsPerLevel));
            if (CopsPerLevel.Count != Enum.GetValues(typeof(SuspicionLevel)).Length)
            {
                throw new ArgumentException("Her şüphe durumu için bir polis sayısı gerekir.", nameof(copsPerLevel));
            }

            DisguisesPerRun = Clamp(disguisesPerRun, 1, DisguiseIds.Count);
            ValidSignsPerRun = Clamp(validSignsPerRun, 1, SignIds.Count);
            SignsPerCop = Clamp(signsPerCop, 1, ValidSignsPerRun);
            ScriptedSigns = Clamp(scriptedSigns, 1, ValidSignsPerRun);
            PasswordChanceWhenHot = float.IsNaN(passwordChanceWhenHot) ? 0f : Math.Max(0f, Math.Min(1f, passwordChanceWhenHot));
            FirstDay = Math.Max(1, firstDay);
            _inspectChance = inspectChancePerLevel;
        }

        public IReadOnlyList<string> DisguiseIds { get; }

        public IReadOnlyList<string> SignIds { get; }

        /// <summary>Her oyunda seçilen kılık sayısı (docs/11: 3).</summary>
        public int DisguisesPerRun { get; }

        /// <summary>Her oyunda geçerli işaret sayısı (docs/11: 5).</summary>
        public int ValidSignsPerRun { get; }

        /// <summary>Her polisin gösterdiği işaret (docs/11: 2).</summary>
        public int SignsPerCop { get; }

        /// <summary>Senaryolu ilk ziyaretin işareti (docs/11: 3).</summary>
        public int ScriptedSigns { get; }

        /// <summary><see cref="SuspicionLevel"/> sırasıyla günlük polis (5 oyuncu; docs/10: 0, 1, 2, 3, 3).</summary>
        public IReadOnlyList<int> CopsPerLevel { get; }

        /// <summary>Sıcak ve dolu durumda polisin şifreyi bilme olasılığı (docs/11: %50).</summary>
        public float PasswordChanceWhenHot { get; }

        /// <summary>Polisin gelebileceği ilk gün; o gün ilk ziyaret senaryoludur (docs/11: 4. gün).</summary>
        public int FirstDay { get; }

        private readonly IReadOnlyList<float> _inspectChance;

        /// <summary>Günün ilk polisinin arkaya bakmak isteme olasılığı (#164, öneri). Ayar yoksa 0.</summary>
        public float InspectChance(SuspicionLevel level) =>
            _inspectChance != null && (int)level < _inspectChance.Count ? Math.Max(0f, Math.Min(1f, _inspectChance[(int)level])) : 0f;

        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
    }

    /// <summary>Bu oyunun kılık ve geçerli işaret seçimi (seed'le, oyun boyunca sabit).</summary>
    public sealed class CopRoster
    {
        public CopRoster(IReadOnlyList<string> disguiseIds, IReadOnlyList<string> validSignIds)
        {
            DisguiseIds = disguiseIds ?? throw new ArgumentNullException(nameof(disguiseIds));
            ValidSignIds = validSignIds ?? throw new ArgumentNullException(nameof(validSignIds));
        }

        public IReadOnlyList<string> DisguiseIds { get; }

        public IReadOnlyList<string> ValidSignIds { get; }

        /// <summary>Seed'in <c>Suspicion/copRoster</c> alt dizisinden seçer: aynı seed aynı polisleri verir.</summary>
        public static CopRoster Create(CopRules rules, RunSeed seed)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var random = seed.CreateRandom("Suspicion/copRoster");
            return new CopRoster(
                CopPlanner.Pick(rules.DisguiseIds, rules.DisguisesPerRun, random),
                CopPlanner.Pick(rules.SignIds, rules.ValidSignsPerRun, random));
        }
    }

    /// <summary>Günün sivil polis planı (düz C#).</summary>
    public static class CopPlanner
    {
        /// <summary>
        /// Günlük polis sayısı: şüphe durumunun sayısı × oyuncu çarpanı (docs/10 "Hileci / polis / ısrarcı sıklığı"),
        /// en yakın tam sayı; tabloda 0'dan büyükse en az 1. İlk gün senaryolu ziyaret her zaman olur.
        /// </summary>
        public static int CountFor(CopRules rules, int dayNumber, SuspicionLevel level, float frequencyMultiplier)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (dayNumber < rules.FirstDay)
            {
                return 0;
            }

            var tableCount = Math.Max(0, rules.CopsPerLevel[(int)level]);
            var multiplier = float.IsNaN(frequencyMultiplier) ? 1f : Math.Max(0f, frequencyMultiplier);
            var count = tableCount == 0
                ? 0
                : Math.Max(1, (int)Math.Round(tableCount * multiplier, MidpointRounding.AwayFromZero));

            return dayNumber == rules.FirstDay ? Math.Max(1, count) : count;
        }

        public static List<CopVisit> Plan(CopRules rules, CopRoster roster, int dayNumber, SuspicionLevel level,
            float frequencyMultiplier, Random random)
        {
            if (roster == null)
            {
                throw new ArgumentNullException(nameof(roster));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var count = CountFor(rules, dayNumber, level, frequencyMultiplier);
            var hot = level >= SuspicionLevel.Hot;
            var visits = new List<CopVisit>(count);
            for (var i = 0; i < count; i++)
            {
                var scripted = dayNumber == rules.FirstDay && i == 0;
                var disguise = roster.DisguiseIds.Count > 0 ? roster.DisguiseIds[random.Next(roster.DisguiseIds.Count)] : string.Empty;
                var signs = Pick(roster.ValidSignIds, scripted ? rules.ScriptedSigns : rules.SignsPerCop, random);
                var knowsPassword = !scripted && hot && random.NextDouble() < rules.PasswordChanceWhenHot;
                // Zar her ziyarette atılır ki sıradaki polisin görünüşü ayara göre kaymasın.
                var roll = random.NextDouble();
                var inspects = i == 0 && (scripted ? rules.InspectChance(SuspicionLevel.Full) > 0f : roll < rules.InspectChance(level));
                visits.Add(new CopVisit(disguise, signs, knowsPassword, scripted, inspects));
            }

            return visits;
        }

        /// <summary>Plan dışı tek ziyaret (rastgele olay): şifreyi bilmez, işaretleri vardır.</summary>
        public static CopVisit Extra(CopRules rules, CopRoster roster, bool inspects, Random random)
        {
            var disguise = roster.DisguiseIds.Count > 0 ? roster.DisguiseIds[random.Next(roster.DisguiseIds.Count)] : string.Empty;
            return new CopVisit(disguise, Pick(roster.ValidSignIds, rules.SignsPerCop, random), false, false, inspects);
        }

        /// <summary>Listeden tekrarsız <paramref name="count"/> öğe seçer (kısmi Fisher-Yates), liste sırası korunmaz.</summary>
        internal static string[] Pick(IReadOnlyList<string> source, int count, Random random)
        {
            var pool = new List<string>(source);
            var n = Math.Max(0, Math.Min(count, pool.Count));
            for (var i = 0; i < n; i++)
            {
                var j = i + random.Next(pool.Count - i);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            return pool.GetRange(0, n).ToArray();
        }
    }
}
