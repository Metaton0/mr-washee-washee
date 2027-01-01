using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Yazar kasa (docs/21, docs/04 "Para çuvalı"): E bekleyen fişleri nakite çevirir ve kirli parayı bir çuvala doldurur;
    /// oyuncunun bilmesi gereken tek iş budur. Kasada ne fiş ne kirli para varsa ipucu çıkmaz. Bekleyen fiş
    /// sayısı herkese <see cref="SyncVar{T}"/> ile gider; kasanın ekranı (<see cref="_pendingDisplay"/>) bunu gösterir.
    /// </summary>
    /// <remarks>
    /// <c>PlayerInteractor</c> <see cref="IInteractable"/>'ı <see cref="NetworkObject"/> üzerinde bulur: bu bileşen kasanın
    /// <c>NetworkObject</c>'iyle aynı nesnede durur. Karar host'ta, <see cref="CashRegister"/>'da.
    /// </remarks>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class CashRegisterInteractable : NetworkBehaviour, IInteractable
    {
        [SerializeField] private LaunderingController _controller;

        [Tooltip("Etkileşim ipucunun metin anahtarı (UI tablosu).")]
        [SerializeField] private string _promptKey = "laundering.prompt.cash_out";

        [Tooltip("Fiş bekliyorken yanan işaret (greybox: kasanın ekranı).")]
        [SerializeField] private GameObject _pendingDisplay;

        private readonly SyncVar<int> _pending = new SyncVar<int>();
        private readonly SyncVar<bool> _hasMoney = new SyncVar<bool>();

        public string PromptKey => _promptKey;

        /// <summary>Kasada bekleyen fiş sayısı (herkeste).</summary>
        public int PendingTickets => _pending.Value;

        private void Awake()
        {
            _pending.OnChange += (_, next, __) => ShowPending(next);
            ShowPending(0);
        }

        private void ShowPending(int pending)
        {
            var show = pending > 0;
            if (_pendingDisplay != null && _pendingDisplay.activeSelf != show)
            {
                _pendingDisplay.SetActive(show);
            }
        }

        public bool CanInteract(PlayerId actor)
        {
            return _pending.Value > 0 || _hasMoney.Value; // Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.
        }

        public void Interact(PlayerId actor)
        {
            var register = _controller != null ? _controller.Register : null;
            if (!IsServerInitialized || register == null)
            {
                return;
            }

            register.CashOut(actor);
            _controller.GiveSack(actor, transform);
            SyncState();
        }

        private void Update()
        {
            if (IsServerInitialized)
            {
                SyncState();
            }
        }

        private void SyncState()
        {
            var register = _controller != null ? _controller.Register : null;
            var pending = register != null ? register.PendingTickets : 0;
            if (_pending.Value != pending)
            {
                _pending.Value = pending;
            }

            var hasMoney = register != null && _controller.Sacks.Available > 0;
            if (_hasMoney.Value != hasMoney)
            {
                _hasMoney.Value = hasMoney;
            }
        }
    }
}
