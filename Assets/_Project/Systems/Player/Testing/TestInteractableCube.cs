using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Deneme için etkileşimli küp (#6 "bitti sayılır"): E'ye basınca host rengini değiştirir,
    /// tüm oyuncular aynı rengi görür. Oyunun parçası değil; yalnızca test sahnesinde kullanılır.
    /// </summary>
    public sealed class TestInteractableCube : NetworkBehaviour, IInteractable
    {
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _offColor = Color.gray;
        [SerializeField] private Color _onColor = Color.green;
        [SerializeField] private string _promptKey = "player.prompt.use";

        private readonly SyncVar<bool> _isOn = new SyncVar<bool>();
        private MaterialPropertyBlock _block;

        public string PromptKey => _promptKey;
        public bool IsOn => _isOn.Value;
        /// <summary>Kaç kez etkileşildi (yalnızca host'ta sayılır).</summary>
        public int InteractCount { get; private set; }
        public PlayerId LastActor { get; private set; }

        private void Awake()
        {
            _isOn.OnChange += OnIsOnChanged;
        }

        private void OnDestroy()
        {
            _isOn.OnChange -= OnIsOnChanged;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyColor(_isOn.Value);
        }

        public bool CanInteract(PlayerId actor) => true;

        public void Interact(PlayerId actor)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            InteractCount++;
            LastActor = actor;
            _isOn.Value = !_isOn.Value;
        }

        private void OnIsOnChanged(bool previous, bool next, bool asServer) => ApplyColor(next);

        private void ApplyColor(bool on)
        {
            if (_renderer == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", on ? _onColor : _offColor);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
