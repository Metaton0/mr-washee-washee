using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using TMPro;
using UnityEngine;

namespace MrWashee.Entry
{
    /// <summary>
    /// Tezgahtaki müşterinin söylediği cümle, tezgahın üstünde altyazı balonunda (docs/21: NPC konuşmaları için balon;
    /// seslendirme yokken). Cümle ve kelime anahtarı host'tan <see cref="SyncVar{T}"/> ile gelir, her oyuncu kendi
    /// dilinde görür. Greybox; görünüş stil seçilince değişir.
    /// </summary>
    public sealed class CounterSpeech : NetworkBehaviour
    {
        [SerializeField] private TMP_Text _bubble;

        private readonly SyncVar<string> _lineKey = new SyncVar<string>(string.Empty);
        private readonly SyncVar<string> _wordKey = new SyncVar<string>(string.Empty);
        private readonly SyncVar<bool> _hasCustomer = new SyncVar<bool>(false);
        private Camera _camera;

        /// <summary>Tezgahta yönlendirilmeyi bekleyen müşteri var mı (istemcide etkileşim ipucu için)?</summary>
        public bool HasCustomer => _hasCustomer.Value;

        public string LineKey => _lineKey.Value;

        public string WordKey => _wordKey.Value;

        private void Awake()
        {
            _lineKey.OnChange += OnChanged;
            _wordKey.OnChange += OnChanged;
        }

        private void OnDestroy()
        {
            _lineKey.OnChange -= OnChanged;
            _wordKey.OnChange -= OnChanged;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Refresh();
        }

        /// <summary>Host: tezgahtaki müşterinin cümlesi (boş satır = tezgah boş ya da müşteri konuşmuyor).</summary>
        public void Show(CustomerLine line, bool hasCustomer)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            _hasCustomer.Value = hasCustomer;
            _wordKey.Value = line.WordKey ?? string.Empty;
            _lineKey.Value = line.LineKey ?? string.Empty;
            Refresh();
        }

        private void OnChanged(string previous, string next, bool asServer) => Refresh();

        private void Refresh()
        {
            if (_bubble != null)
            {
                _bubble.text = EntryText.Line(_lineKey.Value, _wordKey.Value);
            }
        }

        private void LateUpdate()
        {
            if (_bubble == null || string.IsNullOrEmpty(_bubble.text))
            {
                return;
            }

            _camera = _camera != null ? _camera : Camera.main;
            if (_camera != null)
            {
                _bubble.transform.rotation = Quaternion.LookRotation(_bubble.transform.position - _camera.transform.position);
            }
        }
    }
}
