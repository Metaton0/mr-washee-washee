namespace MrWashee.Shared
{
    /// <summary>
    /// Ağ bağlantısından oturumdaki oyuncu kimliğine (<see cref="PlayerId"/>). <c>Networking</c> uygular, host'ta anlamlıdır.
    /// Diğer sistemler (Player, Roles) bir istemcinin isteğini hangi oyuncunun yaptığını buradan öğrenir;
    /// böylece aynı oyuncu düşüp dönünce de aynı kimliği alır (docs/16).
    /// </summary>
    public interface ISessionDirectory
    {
        /// <summary>FishNet bağlantı numarası (<c>NetworkConnection.ClientId</c>) bu oturumda hangi oyuncu?</summary>
        bool TryGetPlayerId(int connectionId, out PlayerId player);

        /// <summary>Oturumdaki oyuncu sayısı (host dahil).</summary>
        int PlayerCount { get; }
    }
}
