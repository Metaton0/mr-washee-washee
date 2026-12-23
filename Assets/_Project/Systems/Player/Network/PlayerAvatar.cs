using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Characters;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Ağdaki oyuncu karakterinin kökü: kimlik (<see cref="PlayerId"/>) ve "bu benim karakterim mi" ayarları.
    /// Yerel oyuncuda kamera, ses dinleyici ve ekrandaki yumruklar açılır, kendi gövdesi gizlenir;
    /// diğer oyuncuların karakterinde tersi.
    /// </summary>
    public sealed class PlayerAvatar : NetworkBehaviour
    {
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Yalnızca yerel oyuncuda açık olanlar: kamera, AudioListener, ekrandaki yumruklar.")]
        [SerializeField] private Behaviour[] _ownerOnlyComponents = new Behaviour[0];
        [SerializeField] private GameObject[] _ownerOnlyObjects = new GameObject[0];
        [Tooltip("Yerel oyuncunun kendi gözünden görmemesi gerekenler (gövde, kafa).")]
        [SerializeField] private Renderer[] _hiddenForOwner = new Renderer[0];

        [Tooltip("Karakter modeli (Characters). Sahibinde yalnızca gölgesi görünür.")]
        [SerializeField] private CharacterView _character;

        private readonly SyncVar<int> _playerId = new SyncVar<int>(-1);

        /// <summary>Oyuncunun karakter modeli: öteki oyuncuların gördüğü (sahibinde gölgesi).</summary>
        public CharacterView Character => _character;

        /// <summary>
        /// Oturumdaki kimlik. Host <see cref="AssignPlayerId"/> ile verir.
        /// > Öneri: atanmamışsa geçici olarak FishNet bağlantı numarası kullanılır; <c>Networking</c>
        /// oyuncuyu doğururken <c>SessionCoordinator</c>'ın kimliğini atamalı (bkz. README).
        /// </summary>
        public PlayerId Id => new PlayerId(_playerId.Value >= 0 ? _playerId.Value : (Owner != null ? Owner.ClientId : -1));

        /// <summary>Host, oyuncuyu doğururken kimliğini atar.</summary>
        [Server]
        public void AssignPlayerId(PlayerId id) => _playerId.Value = id.Value;

        /// <summary>
        /// Kamera ve ses dinleyici, sahibi belli olana kadar kapalı başlar; yoksa doğduğu ilk karelerde
        /// sahnede birden çok AudioListener/kamera olur (host'ta "2 audio listeners" uyarısı).
        /// </summary>
        private void Awake()
        {
            SetOwnerOnly(false);
            _playerId.OnChange += (_, __, ___) => ApplyTint();
        }

        private void ApplyTint()
        {
            if (_character != null && _character.Set != null)
            {
                _character.SetTint(_character.Set.PlayerTint(Mathf.Max(0, Id.Value)));
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyOwnership(IsOwner);
        }

        public override void OnOwnershipClient(FishNet.Connection.NetworkConnection prevOwner)
        {
            base.OnOwnershipClient(prevOwner);
            ApplyOwnership(IsOwner);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (_input != null)
            {
                _input.End();
            }
        }

        private void ApplyOwnership(bool isLocal)
        {
            SetOwnerOnly(isLocal);
            ApplyTint();
            if (_character != null)
            {
                _character.SetShadowsOnly(isLocal);
            }

            foreach (var r in _hiddenForOwner)
            {
                if (r != null)
                {
                    r.shadowCastingMode = isLocal
                        ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                        : UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }

            if (_input == null)
            {
                return;
            }

            if (isLocal)
            {
                _input.Begin();
            }
            else
            {
                _input.End();
            }
        }

        private void SetOwnerOnly(bool isLocal)
        {
            foreach (var component in _ownerOnlyComponents)
            {
                if (component != null)
                {
                    component.enabled = isLocal;
                }
            }

            foreach (var go in _ownerOnlyObjects)
            {
                if (go != null)
                {
                    go.SetActive(isLocal);
                }
            }
        }
    }
}
