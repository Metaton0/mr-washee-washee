using System;
using System.Globalization;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using TMPro;
using UnityEngine;

namespace MrWashee.Gang
{
    /// <summary>Tezgahtaki iki etkileşimden hangisi (docs/11 "Çete": "Öde" / "Defol").</summary>
    public enum GangChoice : byte
    {
        Pay = 0,
        Refuse = 1,
    }

    /// <summary>
    /// Tezgahtaki seçim nesnesi (greybox): lider (<see cref="GangChoice.Refuse"/>, "Defol") ya da tezgaha konan para zarfı
    /// (<see cref="GangChoice.Pay"/>, "Öde"). <b>E</b> ile seçilir; karar <see cref="GangDirector"/>'da (host).
    /// Varsa başının üstündeki balonda liderin cümlesi gösterilir; anahtar host'tan <see cref="SyncVar{T}"/> ile gelir.
    /// </summary>
    public sealed class GangChoiceTarget : NetworkBehaviour, IInteractable
    {
        [SerializeField] private GangChoice _choice;
        [Tooltip("UI tablosundaki ipucu anahtarı (gang.prompt.pay / gang.prompt.refuse).")]
        [SerializeField] private string _promptKey = "gang.prompt.pay";
        [Tooltip("İsteğe bağlı: liderin altyazı balonu.")]
        [SerializeField] private TMP_Text _bubble;

        private readonly SyncVar<string> _lineKey = new SyncVar<string>(string.Empty);
        private readonly SyncVar<int> _amount = new SyncVar<int>(0);
        private readonly SyncVar<bool> _open = new SyncVar<bool>(false);
        private Func<GangChoice, PlayerId, bool> _choose;
        private Camera _camera;

        public GangChoice Choice => _choice;

        public string PromptKey => _promptKey;

        private void Awake()
        {
            _lineKey.OnChange += OnLineChanged;
            _amount.OnChange += OnAmountChanged;
        }

        private void OnDestroy()
        {
            _lineKey.OnChange -= OnLineChanged;
            _amount.OnChange -= OnAmountChanged;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ShowLine();
        }

        /// <summary>Host: seçimi yöneticiye bağlar.</summary>
        public void Setup(Func<GangChoice, PlayerId, bool> choose) => _choose = choose;

        /// <summary>Host: seçim açık mı (karar aşaması).</summary>
        public void SetOpen(bool open) => _open.Value = open;

        /// <summary>Host: balondaki cümle ve içindeki tutar (<c>{0}</c>).</summary>
        public void SetLine(string lineKey, int amount)
        {
            _amount.Value = amount;
            _lineKey.Value = lineKey ?? string.Empty;
            ShowLine();
        }

        public bool CanInteract(PlayerId actor) => _open.Value;

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _open.Value)
            {
                _choose?.Invoke(_choice, actor);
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

        private void OnLineChanged(string previous, string next, bool asServer) => ShowLine();

        private void OnAmountChanged(int previous, int next, bool asServer) => ShowLine();

        private void ShowLine()
        {
            if (_bubble == null)
            {
                return;
            }

            var key = _lineKey.Value;
            _bubble.text = string.IsNullOrEmpty(key)
                ? string.Empty
                : string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.Dialogue, key), _amount.Value);
        }
    }
}
