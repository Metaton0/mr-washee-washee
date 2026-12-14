namespace MrWashee.Shared
{
    /// <summary>Bir oyuncu oturuma katıldı (ya da düştükten sonra yeniden katıldı). Yayıncı: <c>Networking</c>.</summary>
    public readonly struct PlayerJoined : IGameEvent
    {
        public PlayerId Player { get; }

        public PlayerJoined(PlayerId player)
        {
            Player = player;
        }
    }

    /// <summary>
    /// Host olmayan bir oyuncu oturumdan ayrıldı ya da düştü. Oyun devam eder; rolü boş kalır
    /// ([docs/16](../../../../docs/16-baglanti-kopmasi.md)). Yayıncı: <c>Networking</c>.
    /// </summary>
    public readonly struct PlayerLeft : IGameEvent
    {
        public PlayerId Player { get; }

        public PlayerLeft(PlayerId player)
        {
            Player = player;
        }
    }

    /// <summary>
    /// İstemci tarafında host bağlantısı koptu: oturum biter, "Host bağlantısı koptu" ekranı ve
    /// ana menüye dönüş başlar ([docs/16](../../../../docs/16-baglanti-kopmasi.md)). Yayıncı: <c>Networking</c>.
    /// </summary>
    public readonly struct HostDisconnected : IGameEvent
    {
    }
}
