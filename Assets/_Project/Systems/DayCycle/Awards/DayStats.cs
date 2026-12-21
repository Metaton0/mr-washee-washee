using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.DayCycle
{
    /// <summary>Bir oyuncunun gün içi sayaçları (docs/27). Düz C#.</summary>
    public sealed class PlayerDayStats
    {
        public int PropsBroken { get; set; }

        /// <summary>Kırdığı eşyaların tamir bedeli toplamı (₺).</summary>
        public int RepairCost { get; set; }

        public int KnockDowns { get; set; }

        public int ThrownOut { get; set; }

        public int CheatersCaught { get; set; }

        public int FalseAccusations { get; set; }

        public int MachineRepairs { get; set; }
    }

    /// <summary>
    /// Günün sayaçları (docs/27): oyuncu başına ve gün geneli. Host tutar, gün başında sıfırlanır; kaydedilmez.
    /// Düz C#; olayları <see cref="DayAwardsTracker"/> işler.
    /// </summary>
    public sealed class DayStats
    {
        private readonly Dictionary<PlayerId, PlayerDayStats> _players = new Dictionary<PlayerId, PlayerDayStats>();

        public IReadOnlyDictionary<PlayerId, PlayerDayStats> Players => _players;

        /// <summary>Bugün çeteyle ne oldu; çete gelmediyse <c>null</c>.</summary>
        public GangOutcome? Gang { get; set; }

        public bool Raided { get; set; }

        /// <summary>Bugünkü arbede sayısı (<see cref="BrawlHappened"/>, kim olursa olsun).</summary>
        public int Brawls { get; set; }

        /// <summary>Bugün kırılan tüm eşyalar (kıranı bilinmeyenler dahil).</summary>
        public int PropsBrokenTotal { get; set; }

        public int CheatersCaughtTotal { get; set; }

        /// <summary>Oyuncunun sayaçları; yoksa açar.</summary>
        public PlayerDayStats For(PlayerId player)
        {
            if (!_players.TryGetValue(player, out var stats))
            {
                stats = new PlayerDayStats();
                _players.Add(player, stats);
            }

            return stats;
        }

        public void Reset()
        {
            _players.Clear();
            Gang = null;
            Raided = false;
            Brawls = 0;
            PropsBrokenTotal = 0;
            CheatersCaughtTotal = 0;
        }
    }
}
