using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Yalnızca <c>Testing/PlayerSandbox</c> deneme sahnesi için: Play'e basınca host açar, bağlanan istemciye
    /// <c>Player</c> prefab'ını doğurur ve deneme eşyalarını yerleştirir. Oyunun parçası değil; gerçek doğurma
    /// <c>Networking</c> ile #6'nın sonraki adımında gelir.
    /// </summary>
    public sealed class PlayerSandboxBootstrap : MonoBehaviour
    {
        [SerializeField] private NetworkObject _playerPrefab;
        [SerializeField] private Vector3 _playerSpawn = new Vector3(0f, 0.05f, 0f);
        [SerializeField] private NetworkObject[] _props = new NetworkObject[0];
        [SerializeField] private Vector3[] _propPositions = new Vector3[0];
        [Tooltip("Steam olmadan denemek için devre dışı bırakılacak taşıma (FishySteamworks). Sahnede Tugboat seçili.")]
        [SerializeField] private Behaviour _disabledTransport;

        private NetworkManager _manager;

        private void Start()
        {
            _manager = InstanceFinder.NetworkManager;
            if (_manager == null)
            {
                Debug.LogError("PlayerSandboxBootstrap: NetworkManager yok.", this);
                return;
            }

            if (_disabledTransport != null)
            {
                _disabledTransport.enabled = false;
            }

            _manager.SceneManager.OnClientLoadedStartScenes += SpawnPlayer;
            _manager.ServerManager.StartConnection();
            _manager.ClientManager.StartConnection();
        }

        private void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.SceneManager.OnClientLoadedStartScenes -= SpawnPlayer;
            }
        }

        private void SpawnPlayer(NetworkConnection connection, bool asServer)
        {
            if (!asServer || _playerPrefab == null)
            {
                return;
            }

            if (_manager.ServerManager.Clients.Count == 1)
            {
                SpawnProps();
            }

            var player = Instantiate(_playerPrefab, _playerSpawn, Quaternion.identity);
            _manager.ServerManager.Spawn(player, connection);
        }

        private void SpawnProps()
        {
            for (var i = 0; i < _props.Length; i++)
            {
                if (_props[i] == null)
                {
                    continue;
                }

                var position = i < _propPositions.Length ? _propPositions[i] : Vector3.zero;
                _manager.ServerManager.Spawn(Instantiate(_props[i], position, Quaternion.identity));
            }
        }
    }
}
