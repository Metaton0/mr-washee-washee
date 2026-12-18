using System;
using System.Collections.Generic;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Gang
{
    /// <summary>
    /// Çetenin kaydı ([docs/19](../../../../docs/19-kayit.md)): <c>{ "outcomes": { "day3_harac": "paid" } }</c>.
    /// Anahtar karşılaşma id'si, değer sabit metin sonuç id'si (<see cref="GangOutcomeIds"/>); ileriki günler bundan dallanır.
    /// </summary>
    public sealed class GangSaveable : ISaveable
    {
        private readonly GangDirector _director;

        public GangSaveable(GangDirector director)
        {
            _director = director ?? throw new ArgumentNullException(nameof(director));
        }

        public string SaveKey => "gang";

        public object Capture()
        {
            var outcomes = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in _director.Outcomes)
            {
                outcomes[pair.Key] = GangOutcomeIds.ToId(pair.Value);
            }

            return new GangState { outcomes = outcomes };
        }

        public void Restore(JToken state)
        {
            var restored = new List<KeyValuePair<string, GangOutcome>>();
            var outcomes = state != null && state.Type == JTokenType.Object ? state["outcomes"] : null;
            if (outcomes != null && outcomes.Type == JTokenType.Object)
            {
                foreach (var property in ((JObject)outcomes).Properties())
                {
                    if (property.Value.Type == JTokenType.String
                        && GangOutcomeIds.TryParse((string)property.Value, out var outcome))
                    {
                        restored.Add(new KeyValuePair<string, GangOutcome>(property.Name, outcome));
                    }
                }
            }

            _director.Restore(restored);
        }

        private sealed class GangState
        {
            // ReSharper disable once InconsistentNaming: JSON alan adı
            public SortedDictionary<string, string> outcomes;
        }
    }

    /// <summary>Sonuçların kayıttaki sabit metin id'leri. Yayına çıktıktan sonra değişmez.</summary>
    public static class GangOutcomeIds
    {
        public const string Paid = "paid";
        public const string FightWon = "fight_won";
        public const string FightLost = "fight_lost";

        public static string ToId(GangOutcome outcome)
        {
            switch (outcome)
            {
                case GangOutcome.Paid: return Paid;
                case GangOutcome.FightWon: return FightWon;
                case GangOutcome.FightLost: return FightLost;
                default: throw new ArgumentOutOfRangeException(nameof(outcome));
            }
        }

        public static bool TryParse(string id, out GangOutcome outcome)
        {
            switch (id)
            {
                case Paid: outcome = GangOutcome.Paid; return true;
                case FightWon: outcome = GangOutcome.FightWon; return true;
                case FightLost: outcome = GangOutcome.FightLost; return true;
                default: outcome = default; return false;
            }
        }
    }
}
