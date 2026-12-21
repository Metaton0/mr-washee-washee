using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.DayCycle
{
    /// <summary>Hesaplanan gün sonu ekranı: manşet ve ödüller.</summary>
    public sealed class DayAwards
    {
        public string HeadlineKey { get; }

        public IReadOnlyList<AwardResult> Awards { get; }

        public DayAwards(string headlineKey, IReadOnlyList<AwardResult> awards)
        {
            HeadlineKey = headlineKey;
            Awards = awards;
        }
    }

    /// <summary>
    /// Gün sonu ödüllerini ve manşeti seçer (docs/27). Düz C#, deterministik: aynı sayaçlar aynı sonucu verir.
    /// <list type="bullet">
    /// <item>Değeri 0 olan oyuncuya ödül verilmez (Sakin kalan hariç: o "hiç kavga etmeyen" ödülüdür).</item>
    /// <item>Eşitlikte oyuncu kimliği küçük olan kazanır.</item>
    /// <item>MVP her zaman ilk sırada (kimsenin puanı yoksa MVP de yok); kalanlar <see cref="AwardSettings.Priority"/> sırasıyla.</item>
    /// </list>
    /// </summary>
    public static class AwardCalculator
    {
        public static DayAwards Calculate(DayStats stats, IReadOnlyCollection<PlayerId> roster, AwardSettings settings)
        {
            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var players = Players(stats, roster);
            var awards = new List<AwardResult>();

            if (TryBest(players, stats, p => MvpScore(p, settings), out var mvp))
            {
                awards.Add(new AwardResult(AwardIds.Mvp, mvp.Player, mvp.Value));
            }

            foreach (var id in settings.Priority)
            {
                if (awards.Count >= settings.MaxAwards)
                {
                    break;
                }

                if (TryAward(id, players, stats, out var award))
                {
                    awards.Add(award);
                }
            }

            return new DayAwards(Headline(stats, settings), awards);
        }

        /// <summary>Manşet: en büyük olay. Sıra: baskın, çete, eşya kırımı, hileci, arbede, sakin.</summary>
        public static string Headline(DayStats stats, AwardSettings settings)
        {
            if (stats.Raided)
            {
                return HeadlineKeys.Raided;
            }

            if (stats.Gang.HasValue)
            {
                switch (stats.Gang.Value)
                {
                    case GangOutcome.FightWon:
                        return HeadlineKeys.GangWon;
                    case GangOutcome.Paid:
                        return HeadlineKeys.GangPaid;
                    default:
                        return HeadlineKeys.GangLost;
                }
            }

            if (stats.PropsBrokenTotal >= settings.SmashedHeadlineMinProps)
            {
                return HeadlineKeys.PropsSmashed;
            }

            if (stats.CheatersCaughtTotal > 0)
            {
                return HeadlineKeys.CheatersCaught;
            }

            if (stats.Brawls >= settings.BrawlHeadlineMinBrawls)
            {
                return HeadlineKeys.Brawls;
            }

            return HeadlineKeys.Quiet;
        }

        private static int MvpScore(PlayerDayStats p, AwardSettings s) =>
            p.CheatersCaught * s.MvpCheaterWeight + p.ThrownOut * s.MvpThrownOutWeight +
            p.KnockDowns * s.MvpKnockDownWeight + p.MachineRepairs * s.MvpRepairWeight;

        private static bool TryAward(string id, List<PlayerId> players, DayStats stats, out AwardResult award)
        {
            award = default;
            Func<PlayerDayStats, int> value;
            switch (id)
            {
                case AwardIds.Breaker:
                    value = p => p.PropsBroken;
                    break;
                case AwardIds.Brawler:
                    value = p => p.KnockDowns;
                    break;
                case AwardIds.CheatHunter:
                    value = p => p.CheatersCaught;
                    break;
                case AwardIds.Bouncer:
                    value = p => p.ThrownOut;
                    break;
                case AwardIds.BigLoser:
                    value = p => p.RepairCost;
                    break;
                case AwardIds.Fixer:
                    value = p => p.MachineRepairs;
                    break;
                case AwardIds.Zen:
                    return TryZen(players, stats, out award);
                default:
                    return false;
            }

            if (!TryBest(players, stats, value, out var best))
            {
                return false;
            }

            award = new AwardResult(id, best.Player, best.Value);
            return true;
        }

        /// <summary>
        /// Sakin kalan: hiç NPC yere sermemiş, eşya kırmamış oyuncu; ancak başka biri kavga ettiyse ya da eşya kırdıysa
        /// (herkes sakinse ödülün anlamı yok) ve en az iki oyuncu varsa. Birden çok sakin varsa kimliği küçük olan.
        /// </summary>
        private static bool TryZen(List<PlayerId> players, DayStats stats, out AwardResult award)
        {
            award = default;
            if (players.Count < 2)
            {
                return false;
            }

            var anyChaos = false;
            var calm = new List<PlayerId>();
            foreach (var player in players)
            {
                var p = Get(stats, player);
                if (p.KnockDowns == 0 && p.PropsBroken == 0)
                {
                    calm.Add(player);
                }
                else
                {
                    anyChaos = true;
                }
            }

            if (!anyChaos || calm.Count == 0)
            {
                return false;
            }

            award = new AwardResult(AwardIds.Zen, calm[0], 0);
            return true;
        }

        private static bool TryBest(List<PlayerId> players, DayStats stats, Func<PlayerDayStats, int> value, out AwardResult best)
        {
            best = default;
            var found = false;
            foreach (var player in players)
            {
                var v = value(Get(stats, player));
                if (v <= 0)
                {
                    continue;
                }

                // Oyuncular kimliğe göre sıralı: eşitlikte ilk (küçük kimlik) kalır.
                if (!found || v > best.Value)
                {
                    best = new AwardResult(null, player, v);
                    found = true;
                }
            }

            return found;
        }

        private static PlayerDayStats Get(DayStats stats, PlayerId player) =>
            stats.Players.TryGetValue(player, out var p) ? p : Empty;

        private static readonly PlayerDayStats Empty = new PlayerDayStats();

        /// <summary>Kadro + sayaçta görünen herkes, kimliğe göre sıralı.</summary>
        private static List<PlayerId> Players(DayStats stats, IReadOnlyCollection<PlayerId> roster)
        {
            var set = new HashSet<PlayerId>();
            if (roster != null)
            {
                foreach (var player in roster)
                {
                    set.Add(player);
                }
            }

            foreach (var player in stats.Players.Keys)
            {
                set.Add(player);
            }

            var list = new List<PlayerId>(set);
            list.Sort((a, b) => a.Value.CompareTo(b.Value));
            return list;
        }
    }
}
