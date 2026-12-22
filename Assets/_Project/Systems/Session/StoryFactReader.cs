using System;
using System.Collections.Generic;
using MrWashee.OldMan;
using MrWashee.Shared;

namespace MrWashee.Session
{
    /// <summary>Hikaye bilgilerini (<see cref="StoryFacts"/>) sistemlerin kayıtlı sonuçlarından okur (#161). Düz C#.</summary>
    public static class StoryFactReader
    {
        /// <param name="outcomes">Çete karşılaşmalarının sonuçları; çete yoksa <c>null</c>.</param>
        public static bool IsTrue(string fact, IReadOnlyDictionary<string, GangOutcome> outcomes)
        {
            switch (fact)
            {
                case StoryFacts.GangPaid: return Has(outcomes, GangOutcome.Paid);
                case StoryFacts.GangFightWon: return Has(outcomes, GangOutcome.FightWon);
                case StoryFacts.GangFightLost: return Has(outcomes, GangOutcome.FightLost);
                case StoryFacts.GangNone: return outcomes == null || outcomes.Count == 0;
                default: throw new ArgumentException($"Bilinmeyen hikaye bilgisi: '{fact}'.", nameof(fact));
            }
        }

        private static bool Has(IReadOnlyDictionary<string, GangOutcome> outcomes, GangOutcome wanted)
        {
            if (outcomes == null)
            {
                return false;
            }

            foreach (var pair in outcomes)
            {
                if (pair.Value == wanted)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
