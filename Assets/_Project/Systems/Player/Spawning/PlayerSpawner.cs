using System.Collections.Generic;
using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Object;
using FishNet.Transporting;
using MrWashee.Shared;
using MrWashee.Venue;
using UnityEngine;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace MrWashee.Player
{
    /// <summary>
    /// <c>Venue</c> sahnesinde durur. Yalnızca host'ta çalışır: bir oyuncu mekanı yükleyince (FishNet sahne olayları)
    /// o bağlantıya <c>Player</c> prefab'ını doğurur, kimliğini (<see cref="PlayerAvatar.AssignPlayerId"/>) verir ve
    /// çamaşırhanedeki <c>PlayerSpawn_1..5</c> noktalarından birine koyar. Ayrılan oyuncunun karakterini FishNet kaldırır;
    /// dönen oyuncu yeniden doğar. Nokta seçimi <see cref="SpawnSlots"/>'ta.
    /// </summary>
    public sealed class PlayerSpawner : MonoBehaviour
    {
        [SerializeField] private NetworkObject _playerPrefab;
        [Tooltip("Doğma noktası bulunamazsa kullanılan yer.")]
        [SerializeField] private Vector3 _fallbackPosition = new Vector3(0f, 0.05f, -2.5f);
        [Tooltip("Zemine gömülmesin diye noktanın üstüne eklenen pay (m).")]
        [SerializeField] private float _heightOffset = 0.05f;
        [SerializeField] private int _slotCount = 5;

        private readonly Dictionary<int, int> _slotByConnection = new Dictionary<int, int>();
        private readonly List<NetworkConnection> _pending = new List<NetworkConnection>();
        private NetworkManager _manager;
        private bool _subscribed;

        /// <summary>
        /// Ağsız "Mekanı gez" (<see cref="LocalPlaySession"/>): mekan FishNet ile değil açılış sahnesi olarak yüklendi;
        /// başlangıç sahnelerini yükleyen her bağlantıya doğurulur.
        /// </summary>
        public bool SpawnOnStartScenes { get; set; }

        private void Update()
        {
            if (!_subscribed)
            {
                TrySubscribe();
            }

            if (_pending.Count > 0 && _manager != null && _manager.IsServerStarted)
            {
                SpawnPending();
            }
        }

        private void OnDestroy() => Unsubscribe();

        private void TrySubscribe()
        {
            _manager = InstanceFinder.NetworkManager;
            if (_manager == null || !_manager.IsServerStarted)
            {
                return;
            }

            _subscribed = true;
            _manager.SceneManager.OnClientPresenceChangeEnd += OnPresenceChanged;
            _manager.SceneManager.OnClientLoadedStartScenes += OnLoadedStartScenes;
            _manager.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;

            // Abone olmadan önce mekana gelmiş bağlantılar (host'un kendi istemcisi dahil).
            if (_manager.SceneManager.SceneConnections.TryGetValue(gameObject.scene, out var present))
            {
                foreach (var connection in present)
                {
                    Enqueue(connection);
                }
            }

            if (SpawnOnStartScenes)
            {
                foreach (var connection in _manager.ServerManager.Clients.Values)
                {
                    if (connection.LoadedStartScenes(true))
                    {
                        Enqueue(connection);
                    }
                }
            }
        }

        private void Unsubscribe()
        {
            if (!_subscribed || _manager == null)
            {
                return;
            }

            _subscribed = false;
            _manager.SceneManager.OnClientPresenceChangeEnd -= OnPresenceChanged;
            _manager.SceneManager.OnClientLoadedStartScenes -= OnLoadedStartScenes;
            _manager.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
        }

        private void OnPresenceChanged(ClientPresenceChangeEventArgs args)
        {
            if (args.Added && args.Scene == gameObject.scene)
            {
                Enqueue(args.Connection);
            }
        }

        private void OnLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer && SpawnOnStartScenes)
            {
                Enqueue(connection);
            }
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
            {
                _slotByConnection.Remove(connection.ClientId);
                _pending.Remove(connection);
            }
        }

        private void Enqueue(NetworkConnection connection)
        {
            if (connection == null || !connection.IsActive || _pending.Contains(connection) ||
                _slotByConnection.ContainsKey(connection.ClientId))
            {
                return;
            }

            _pending.Add(connection);
        }

        private void SpawnPending()
        {
            var anchors = FindSpawnAnchors();
            if (anchors == null)
            {
                // Alt sahneler (çamaşırhane) bir sonraki karede yüklenir; noktalar gelene kadar bekle.
                return;
            }

            var directory = SessionDirectoryLookup.FindDirectory();
            foreach (var connection in _pending.ToArray())
            {
                _pending.Remove(connection);
                if (connection.IsActive)
                {
                    Spawn(connection, directory, anchors);
                }
            }
        }

        private void Spawn(NetworkConnection connection, ISessionDirectory directory, Transform[] anchors)
        {
            if (_playerPrefab == null)
            {
                Debug.LogError("PlayerSpawner: Player prefab'ı atanmamış.", this);
                return;
            }

            var id = SessionDirectoryLookup.Resolve(directory, connection.ClientId);
            var slot = SpawnSlots.Pick(id.Value, _slotByConnection.Values, anchors.Length);
            _slotByConnection[connection.ClientId] = slot;

            var position = _fallbackPosition;
            var rotation = Quaternion.identity;
            if (slot >= 0 && anchors[slot] != null)
            {
                position = anchors[slot].position + Vector3.up * _heightOffset;
                rotation = Quaternion.Euler(0f, anchors[slot].eulerAngles.y, 0f);
            }

            var player = Instantiate(_playerPrefab, position, rotation);
            UnitySceneManager.MoveGameObjectToScene(player.gameObject, gameObject.scene);
            _manager.ServerManager.Spawn(player, connection);
            var avatar = player.GetComponent<PlayerAvatar>();
            if (avatar != null)
            {
                avatar.AssignPlayerId(id);
            }
        }

        /// <summary>Yüklü sahnelerde <c>Anchors/PlayerSpawn_1..N</c>; hiçbiri yoksa null.</summary>
        private Transform[] FindSpawnAnchors()
        {
            for (var s = 0; s < UnitySceneManager.sceneCount; s++)
            {
                var scene = UnitySceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    var anchorRoot = root.transform.Find(VenueAnchors.Root);
                    if (anchorRoot == null || anchorRoot.Find(VenueAnchors.Numbered(VenueAnchors.PlayerSpawnPrefix, 1)) == null)
                    {
                        continue;
                    }

                    var result = new Transform[_slotCount];
                    for (var i = 0; i < _slotCount; i++)
                    {
                        result[i] = anchorRoot.Find(VenueAnchors.Numbered(VenueAnchors.PlayerSpawnPrefix, i + 1));
                    }

                    return result;
                }
            }

            return null;
        }
    }
}
