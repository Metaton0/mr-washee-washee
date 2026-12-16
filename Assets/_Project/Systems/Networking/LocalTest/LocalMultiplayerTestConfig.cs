using UnityEngine;

namespace MrWashee.Networking
{
    /// <summary>
    /// Editor'de build almadan iki-dört oyuncu denemesi (Multiplayer Play Mode, Tugboat, Steam yok).
    /// Build'de hiç çalışmaz. &gt; Öneri: tasarımda yok, geliştirme aracı.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Networking/Local Multiplayer Test Config", fileName = "LocalMultiplayerTestConfig")]
    public sealed class LocalMultiplayerTestConfig : ScriptableObject
    {
        [Tooltip("Açıkken Editor'de Lobby sahnesi Steam yerine yerel Tugboat oturumu açar.")]
        [SerializeField] private bool _enabled = true;
        [SerializeField] private string _address = "127.0.0.1";
        [SerializeField] private ushort _port = 7770;
        [Tooltip("İstemci, host açılana kadar kaç kez denesin (saniyede bir).")]
        [SerializeField, Min(1)] private int _connectAttempts = 15;
        [Tooltip("Tugboat'lu NetworkManager (Prefabs/LocalNetworkRoot). Lobby'deki Steam'li yöneticinin yerine geçer.")]
        [SerializeField] private GameObject _localNetworkRoot;

        public bool Enabled => _enabled;
        public string Address => _address;
        public ushort Port => _port;
        public int ConnectAttempts => _connectAttempts;
        public GameObject LocalNetworkRoot => _localNetworkRoot;
    }
}
