using UnityEngine;

namespace MrWashee.Networking
{
    /// <summary>
    /// Steam bağlantı ayarları. AppID, lobi anahtarı ve oyuncu sınırı kodda değil burada durur
    /// ([docs/23](../../../../docs/23-steam.md)). Varsayılan AppID 480 (Spacewar), gerçek AppID gelene kadar.
    /// <c>steam_appid.txt</c> ile aynı değeri taşımalıdır.
    /// </summary>
    [CreateAssetMenu(fileName = "SteamConfig", menuName = "MrWashee/Networking/Steam Config")]
    public sealed class SteamConfig : ScriptableObject
    {
        [Tooltip("Steam AppID. 480 = Spacewar (test). steam_appid.txt ile aynı olmalı.")]
        [SerializeField] private uint _appId = 480;

        [Tooltip("Lobi aramasında 'game' anahtarının değeri.")]
        [SerializeField] private string _gameKey = "mrwashee";

        [Tooltip("Lobi aramasında 'buildId' anahtarı. Farklı sürümler birbirini görmez. Öneri: her demo sürümünde artır.")]
        [SerializeField] private string _buildId = "dev";

        [Tooltip("Oturumdaki en fazla oyuncu (host dahil).")]
        [Min(1)]
        [SerializeField] private int _maxPlayers = 5;

        [Tooltip("Host'tan istemciye giden kayıt baytlarının en büyük boyutu (bayt). Kayıt küçük bir JSON'dur (docs/16); bundan büyüğü gönderilmez, alınmaz.")]
        [Min(1)]
        [SerializeField] private int _maxSaveBytes = 262144;

        public uint AppId => _appId;

        public string GameKey => _gameKey;

        public string BuildId => _buildId;

        public int MaxPlayers => _maxPlayers;

        public int MaxSaveBytes => _maxSaveBytes;

        public SessionRules CreateRules() => new SessionRules(_maxPlayers);

        public LobbyFilter CreateFilter() => new LobbyFilter(_gameKey, _buildId);
    }
}
