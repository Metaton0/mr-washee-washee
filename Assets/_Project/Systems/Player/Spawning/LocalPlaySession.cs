using System.Collections;
using FishNet;
using FishNet.Managing;
using MrWashee.Networking;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.InputSystem;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace MrWashee.Player
{
    /// <summary>
    /// <c>Venue</c> sahnesinde, <see cref="PlayerSpawner"/>'ın yanında. Mekan ağ oturumu olmadan açıldıysa
    /// (ana menüdeki "Mekanı gez" ya da editörde doğrudan Play) yerel bir host (Tugboat) kurar ve başlatır;
    /// aynı <see cref="PlayerSpawner"/> oyuncuyu doğurur. Lobiden gelindiyse (ağ zaten açık) hiçbir şey yapmaz.
    /// &gt; Öneri: tek kişilik deneme yolu; oturum ve rol servisi kurulmaz.
    /// </summary>
    public sealed class LocalPlaySession : MonoBehaviour
    {
        [SerializeField] private PlayerSpawner _spawner;
        [Tooltip("Tugboat'lu yerel NetworkManager (Networking/Prefabs/LocalNetworkRoot). DontDestroyOnLoad kapalı.")]
        [SerializeField] private GameObject _localNetworkRoot;
        [Tooltip("Yerel oturumda fare serbestken ESC ile dönülen sahne.")]
        [SerializeField] private string _exitScene = "MainMenu";

        private NetworkManager _manager;
        private bool _cursorWasFree = true;
        private bool _wasConnected;

        /// <summary>Bu sahne yerel host'u kendisi kurdu mu?</summary>
        public bool IsActive { get; private set; }

        private IEnumerator Start()
        {
            var existing = InstanceFinder.NetworkManager;
            if (existing != null && (existing.IsServerStarted || existing.IsClientStarted))
            {
                yield break; // Lobi oturumu: oyuncuları PlayerSpawner sahne olaylarıyla doğurur.
            }

            if (_localNetworkRoot == null)
            {
                Debug.LogError("LocalPlaySession: LocalNetworkRoot atanmamış.", this);
                yield break;
            }

            if (existing != null)
            {
                // Önceki lobiden kalan, durmuş (Steam taşımalı) yönetici: yenisi doğmadan önce kaldır.
                Destroy(existing.gameObject);
                yield return null;
            }

            // Metin sağlayıcısını ana menü kurar; sahne doğrudan açıldıysa ekranda anahtar adları görünmesin.
            Loc.Provider ??= new UnityTextProvider();
            IsActive = true;
            GameMenu.LeaveRequested += Leave;
            _spawner.SpawnOnStartScenes = true;
            var root = Instantiate(_localNetworkRoot);
            UnitySceneManager.MoveGameObjectToScene(root, gameObject.scene);
            _manager = root.GetComponent<NetworkManager>();
            _manager.ServerManager.StartConnection();
            _manager.ClientManager.StartConnection();
        }

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }

            // Yerel bağlantı koparsa oyuncu ve kamerası silinir: siyah ekranda bırakma, menüye dön.
            var connected = _manager != null && _manager.IsClientStarted;
            if (_wasConnected && !connected)
            {
                Leave();
                return;
            }

            _wasConnected = connected;

            // İlk ESC fareyi bırakır (PlayerInputReader); fare serbestken ESC çıkar.
            var cursorWasFree = _cursorWasFree;
            _cursorWasFree = Cursor.lockState != CursorLockMode.Locked;
            var keyboard = Keyboard.current;
            if (!GameMenu.Present && keyboard != null && keyboard.escapeKey.wasPressedThisFrame && cursorWasFree)
            {
                Leave();
            }
        }

        private void OnDestroy() => GameMenu.LeaveRequested -= Leave;

        private void Leave()
        {
            IsActive = false;
            GameMenu.LeaveRequested -= Leave;
            if (_manager != null)
            {
                if (_manager.IsClientStarted)
                {
                    _manager.ClientManager.StopConnection();
                }

                if (_manager.IsServerStarted)
                {
                    _manager.ServerManager.StopConnection(true);
                }
            }

            UnitySceneManager.LoadScene(_exitScene);
        }
    }
}
