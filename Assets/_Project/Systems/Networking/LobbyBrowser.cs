using System;
using System.Collections.Generic;

namespace MrWashee.Networking
{
    /// <summary>Lobi listesini süzer ve Steam başlatma argümanlarını okur. Düz C#.</summary>
    public static class LobbyBrowser
    {
        private const string ConnectArg = "+connect_lobby";

        /// <summary>Yalnızca bizim oyunumuzun/sürümümüzün ve dolu olmayan lobilerini döner.</summary>
        public static List<LobbyInfo> Select(IEnumerable<LobbyInfo> lobbies, LobbyFilter filter)
        {
            var result = new List<LobbyInfo>();
            if (lobbies == null)
            {
                return result;
            }

            foreach (var lobby in lobbies)
            {
                if (IsJoinable(lobby, filter) && lobby.Members < lobby.MaxMembers)
                {
                    result.Add(lobby);
                }
            }

            return result;
        }

        /// <summary>Oyun ve sürüm eşleşiyor mu (doluluk ayrıca denetlenir).</summary>
        public static bool IsJoinable(LobbyInfo lobby, LobbyFilter filter) =>
            filter.Matches(lobby.Game, lobby.BuildId);

        /// <summary>Steam davetiyle açılışta gelen <c>+connect_lobby &lt;id&gt;</c> argümanını okur.</summary>
        public static bool TryGetConnectLobby(IReadOnlyList<string> args, out ulong lobbyId)
        {
            lobbyId = 0;
            if (args == null)
            {
                return false;
            }

            for (var i = 0; i < args.Count - 1; i++)
            {
                if (string.Equals(args[i], ConnectArg, StringComparison.Ordinal)
                    && ulong.TryParse(args[i + 1], out var parsed)
                    && parsed != 0)
                {
                    lobbyId = parsed;
                    return true;
                }
            }

            return false;
        }
    }
}
