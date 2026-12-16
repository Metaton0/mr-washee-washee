using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using TMPro;
using UnityEngine;

namespace MrWashee.OldMan
{
    /// <summary>
    /// Yaşlı adam prefab'ı (greybox): tezgahta durur, söylediği cümleyi başının üstünde altyazı balonunda gösterir
    /// (docs/20: seslendirme yokken balon). Cümle anahtarı host'tan <see cref="SyncVar{T}"/> ile gelir, her oyuncu kendi
    /// dilinde görür. <b>E</b> ile konuşulur; karar <see cref="OldManDirector"/>'da (host).
    /// </summary>
    public sealed class OldManNpc : NetworkBehaviour, IInteractable
    {
        [SerializeField] private TMP_Text _bubble;
        [SerializeField] private string _promptKey = "player.prompt.use";

        private readonly SyncVar<string> _lineKey = new SyncVar<string>(string.Empty);
        private Func<PlayerId, bool> _talk;
        private Camera _camera;

        public string PromptKey => _promptKey;

        /// <summary>Şu an gösterilen cümlenin anahtarı.</summary>
        public string LineKey => _lineKey.Value;

        private void Awake()
        {
            _lineKey.OnChange += OnLineChanged;
        }

        private void OnDestroy()
        {
            _lineKey.OnChange -= OnLineChanged;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ShowLine(_lineKey.Value);
        }

        /// <summary>Host: konuşma isteğini yöneticiye bağlar.</summary>
        public void Setup(Func<PlayerId, bool> talk) => _talk = talk;

        /// <summary>Host: gösterilecek cümle.</summary>
        public void SetLine(string lineKey)
        {
            _lineKey.Value = lineKey ?? string.Empty;
            ShowLine(_lineKey.Value);
        }

        public bool CanInteract(PlayerId actor) => !string.IsNullOrEmpty(_lineKey.Value);

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized)
            {
                _talk?.Invoke(actor);
            }
        }

        private void LateUpdate()
        {
            if (_bubble == null)
            {
                return;
            }

            _camera = _camera != null ? _camera : Camera.main;
            if (_camera != null)
            {
                _bubble.transform.rotation = Quaternion.LookRotation(_bubble.transform.position - _camera.transform.position);
            }
        }

        private void OnLineChanged(string previous, string next, bool asServer) => ShowLine(next);

        private void ShowLine(string key)
        {
            if (_bubble != null)
            {
                _bubble.text = string.IsNullOrEmpty(key) ? string.Empty : Loc.Get(LocTables.OldMan, key);
            }
        }
    }
}
