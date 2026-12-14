using System;

namespace MrWashee.Networking
{
    /// <summary>
    /// Steam lobi aramasında yalnızca bizim lobilerimizi seçer. Test AppID'si 480 (Spacewar) başka
    /// oyunlarla paylaşıldığı için lobi <c>game</c> ve <c>buildId</c> anahtarlarıyla süzülür
    /// ([docs/23](../../../../docs/23-steam.md)). Karşılaştırma büyük/küçük harfe duyarlıdır.
    /// </summary>
    public sealed class LobbyFilter
    {
        private readonly string _game;
        private readonly string _buildId;

        public string Game => _game;

        public string BuildId => _buildId;

        /// <exception cref="ArgumentException"><paramref name="game"/> ya da <paramref name="buildId"/> boşsa.</exception>
        public LobbyFilter(string game, string buildId)
        {
            if (string.IsNullOrEmpty(game))
            {
                throw new ArgumentException("game boş olamaz.", nameof(game));
            }

            if (string.IsNullOrEmpty(buildId))
            {
                throw new ArgumentException("buildId boş olamaz.", nameof(buildId));
            }

            _game = game;
            _buildId = buildId;
        }

        /// <summary>Lobinin <c>game</c> ve <c>buildId</c> verisi bu filtreyle eşleşiyor mu? Eksik veri eşleşmez.</summary>
        public bool Matches(string lobbyGame, string lobbyBuildId)
        {
            return string.Equals(_game, lobbyGame, StringComparison.Ordinal)
                   && string.Equals(_buildId, lobbyBuildId, StringComparison.Ordinal);
        }
    }
}
