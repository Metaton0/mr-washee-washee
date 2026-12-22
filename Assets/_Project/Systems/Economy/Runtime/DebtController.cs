using System;
using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Economy
{
    /// <summary>
    /// Büyük mafyanın vadesini oturuma bağlar (#144, docs/28). Host'ta <see cref="MafiaDebt"/>'i kurar. Durum herkese tamponlu
    /// <c>ObserversRpc</c> ile gider; istemci kendi olay yolunda <see cref="DebtStatusChanged"/> yayınlar (hesap defteri satırı).
    /// Haber, ödeme, yaptırım ve oyun sonu bildirimi herkeste <see cref="MafiaNoticeView"/>'da açılır.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class DebtController : NetworkBehaviour
    {
        [SerializeField] private DebtConfig _config;

        [Tooltip("Bildirim ekranı (greybox). Boş olabilir.")]
        [SerializeField] private MafiaNoticeView _view;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private EventBus _bus;

        public DebtConfig Config => _config;

        /// <summary>Host: borç mantığı; istemcide null.</summary>
        public MafiaDebt Debt { get; private set; }

        /// <summary>Host: kayda katılım (<c>state.debt</c>).</summary>
        public DebtSaveable Saveable { get; private set; }

        public new bool IsHost { get; private set; }

        /// <summary>Bilinen son durum (herkeste).</summary>
        public DebtStatusChanged Status { get; private set; }

        /// <summary>Mekan mafyaya geçti mi (herkeste).</summary>
        public bool IsLost { get; private set; }

        /// <summary>Oturum başlarken. <paramref name="playerScale"/>: "Haraç, rüşvet tabanı" çarpanı (5 oyuncu = 1).</summary>
        public void Bind(EventBus bus, Treasury treasury, bool isHost, System.Random random, float playerScale)
        {
            Unbind();
            _bus = bus;
            IsHost = isHost;
            if (_view != null)
            {
                _view.Bind(this);
            }

            if (!isHost || bus == null || treasury == null || _config == null)
            {
                return;
            }

            Debt = new MafiaDebt(_config.CreateRules(), bus, treasury, random, playerScale);
            Debt.Changed += Push;
            Saveable = new DebtSaveable(Debt);
            _subscriptions.Add(bus.Subscribe<DebtAnnounced>(e => Notice(MafiaNotice.Announced, e.DueDay, e.Amount, 0)));
            _subscriptions.Add(bus.Subscribe<DebtSettled>(OnSettled));
            _subscriptions.Add(bus.Subscribe<MafiaPenaltyStarted>(e => Notice(Kind(e.Kind), e.UntilDay, 0, 0)));
            _subscriptions.Add(bus.Subscribe<MafiaTookOver>(e => Notice(MafiaNotice.TookOver, e.DayNumber, e.Due, e.Paid)));
            Push();
        }

        private void OnSettled(DebtSettled e)
        {
            if (e.Remaining <= 0)
            {
                Notice(MafiaNotice.Paid, e.Paid, Debt.DueDay, Debt.DueAmount);
            }
            else if (!Debt.Lost)
            {
                Notice(MafiaNotice.Partial, e.Paid, e.Remaining, Debt.Carry);
            }
        }

        private static MafiaNotice Kind(MafiaPenaltyKind kind) =>
            kind == MafiaPenaltyKind.RoomLocked ? MafiaNotice.RoomLocked : MafiaNotice.MachineSeized;

        private void Notice(MafiaNotice kind, int a, int b, int c)
        {
            if (kind == MafiaNotice.TookOver)
            {
                IsLost = true;
            }

            ShowLocal(kind, a, b, c);
            if (IsServerInitialized)
            {
                RpcNotice((byte)kind, a, b, c);
            }
        }

        private void ShowLocal(MafiaNotice kind, int a, int b, int c)
        {
            if (_view != null)
            {
                _view.Show(kind, a, b, c);
            }
        }

        private void Push()
        {
            if (Debt == null)
            {
                return;
            }

            Status = Debt.Status();
            IsLost = Debt.Lost;
            if (IsServerInitialized)
            {
                RpcStatus(Status.Announced, Status.DueDay, Status.Amount, Status.Strikes, Debt.Lost);
            }
        }

        [ObserversRpc(BufferLast = true, RunLocally = false)]
        private void RpcStatus(bool announced, int dueDay, int amount, int strikes, bool lost)
        {
            if (Debt != null)
            {
                return;
            }

            Status = new DebtStatusChanged(announced, dueDay, amount, strikes);
            _bus?.Publish(Status);
            if (lost && !IsLost)
            {
                IsLost = true;
                ShowLocal(MafiaNotice.TookOver, 0, 0, 0);
            }
        }

        [ObserversRpc(RunLocally = false)]
        private void RpcNotice(byte kind, int a, int b, int c)
        {
            if (Debt != null)
            {
                return;
            }

            if ((MafiaNotice)kind == MafiaNotice.TookOver)
            {
                IsLost = true;
            }

            ShowLocal((MafiaNotice)kind, a, b, c);
        }

        private void Unbind()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            if (Debt != null)
            {
                Debt.Changed -= Push;
                Debt.Dispose();
            }

            Debt = null;
            Saveable = null;
        }

        private void OnDestroy() => Unbind();
    }

    /// <summary>Mafya bildirimi türü (ağda bayt olarak gider).</summary>
    public enum MafiaNotice : byte
    {
        /// <summary>a = vade günü, b = tutar.</summary>
        Announced = 0,

        /// <summary>a = ödenen, b = sıradaki vade günü, c = sıradaki tutar.</summary>
        Paid = 1,

        /// <summary>a = ödenen, b = kalan, c = sonraki vadeye eklenen.</summary>
        Partial = 2,

        /// <summary>a = yaptırımın bittiği gün.</summary>
        RoomLocked = 3,

        /// <summary>a = yaptırımın bittiği gün.</summary>
        MachineSeized = 4,

        /// <summary>a = gün.</summary>
        TookOver = 5
    }
}
