using System.Collections;
using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using MrWashee.Networking;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Yalnızca <c>Testing/PlayerSandbox</c> deneme sahnesi için: Play'e basınca host açar, bağlanan istemciye
    /// <c>Player</c> prefab'ını doğurur ve deneme eşyalarını yerleştirir. Oyunun parçası değil; gerçek doğurma
    /// <c>Networking</c> ile #6'nın sonraki adımında gelir.
    /// Multiplayer Play Mode'da ana Editor host olur, sanal oyuncular <c>127.0.0.1</c>'e istemci olarak katılır
    /// (<see cref="LocalMultiplayerTest"/>, Networking README); deneme eşyaları yalnızca host'ta, bir kez doğar.
    /// </summary>
    public sealed class PlayerSandboxBootstrap : MonoBehaviour
    {
        [SerializeField] private NetworkObject _playerPrefab;
        [SerializeField] private Vector3 _playerSpawn = new Vector3(0f, 0.05f, 0f);
        [Tooltip("Her yeni oyuncu bir öncekinin bu kadar sağında doğar (m); üst üste doğmasınlar.")]
        [SerializeField] private float _playerSpacing = 1.2f;
        [SerializeField] private NetworkObject[] _props = new NetworkObject[0];
        [SerializeField] private Vector3[] _propPositions = new Vector3[0];
        [Tooltip("Steam olmadan denemek için devre dışı bırakılacak taşıma (FishySteamworks). Sahnede Tugboat seçili.")]
        [SerializeField] private Behaviour _disabledTransport;
        [Tooltip("Sanal oyuncunun bağlanacağı adres (Multiplayer Play Mode).")]
        [SerializeField] private string _hostAddress = "127.0.0.1";
        [Tooltip("Host henüz dinlemiyorsa istemcinin kaç kez yeniden deneyeceği.")]
        [SerializeField, Min(1)] private int _connectAttempts = 15;

        private NetworkManager _manager;
        private bool _propsSpawned;
        private int _spawnedPlayers;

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

            var role = LocalMultiplayerTest.CurrentRole(true, false);
            if (role == LocalTestRole.Client)
            {
                Debug.Log($"PlayerSandboxBootstrap: sanal oyuncu, {_hostAddress} adresindeki host'a katılıyor.", this);
                StartCoroutine(JoinHost());
                return;
            }

            _manager.SceneManager.OnClientLoadedStartScenes += SpawnPlayer;
            _manager.ServerManager.StartConnection();
            _manager.ClientManager.StartConnection();
        }

        /// <summary>Host'un dinlemesini bekler; süren bir denemeyi kesmez, yalnızca deneme durunca yeniden dener.</summary>
        private IEnumerator JoinHost()
        {
            var transport = _manager.TransportManager.Transport;
            transport.SetClientAddress(_hostAddress);
            var attempts = 1;
            _manager.ClientManager.StartConnection();
            while (!_manager.IsClientStarted)
            {
                yield return new WaitForSecondsRealtime(1f);
                if (_manager.IsClientStarted || transport.GetConnectionState(false) != LocalConnectionState.Stopped)
                {
                    continue;
                }

                if (!LocalTestRules.ShouldRetry(attempts++, _connectAttempts))
                {
                    Debug.LogWarning("PlayerSandboxBootstrap: host'a bağlanılamadı. Ana Editor'de Play açık mı?", this);
                    yield break;
                }

                _manager.ClientManager.StartConnection();
            }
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

            if (!_propsSpawned)
            {
                _propsSpawned = true;
                SpawnProps();
            }

            var index = _spawnedPlayers++;
            var player = Instantiate(_playerPrefab, _playerSpawn + Vector3.right * (_playerSpacing * index), Quaternion.identity);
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
