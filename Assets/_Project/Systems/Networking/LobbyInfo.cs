namespace MrWashee.Networking
{
    /// <summary>Arama sonucundaki bir lobinin özeti (Steam'den bağımsız düz veri).</summary>
    public readonly struct LobbyInfo
    {
        public ulong LobbyId { get; }
        public string HostName { get; }
        public string Game { get; }
        public string BuildId { get; }
        public int Members { get; }
        public int MaxMembers { get; }

        public LobbyInfo(ulong lobbyId, string hostName, string game, string buildId, int members, int maxMembers)
        {
            LobbyId = lobbyId;
            HostName = hostName;
            Game = game;
            BuildId = buildId;
            Members = members;
            MaxMembers = maxMembers;
        }
    }
}
