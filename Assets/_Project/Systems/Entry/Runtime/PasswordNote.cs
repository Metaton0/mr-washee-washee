using FishNet.Object;
using FishNet.Object.Synchronizing;
using TMPro;
using UnityEngine;

namespace MrWashee.Entry
{
    /// <summary>
    /// Tezgahın altındaki şifre kağıdı (docs/04, docs/21 "Diğer nesneler": dünyada durur, bakınca okunur; deftere
    /// yazılmaz). Görmek için tezgahın arkasına geçip eğilmek (Sol Ctrl) gerekir. Şifre host'tan <see cref="SyncVar{T}"/>
    /// ile gelir; her oyuncu kendi dilinde okur.
    /// </summary>
    public sealed class PasswordNote : NetworkBehaviour
    {
        [SerializeField] private TMP_Text _text;

        private readonly SyncVar<string> _wordKey = new SyncVar<string>(string.Empty);

        public string WordKey => _wordKey.Value;

        private void Awake() => _wordKey.OnChange += OnChanged;

        private void OnDestroy() => _wordKey.OnChange -= OnChanged;

        public override void OnStartClient()
        {
            base.OnStartClient();
            Refresh();
        }

        /// <summary>Host: oyunun şifresini kağıda yazar.</summary>
        public void Write(string wordKey)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            _wordKey.Value = wordKey ?? string.Empty;
            Refresh();
        }

        private void OnChanged(string previous, string next, bool asServer) => Refresh();

        private void Refresh()
        {
            if (_text != null)
            {
                _text.text = EntryText.Note(_wordKey.Value);
            }
        }
    }
}
