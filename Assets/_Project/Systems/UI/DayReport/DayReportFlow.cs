using System;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.UI
{
    /// <summary>
    /// Gün sonu hesap ekranının akışı (docs/03, docs/21). Gün bitince (<see cref="DayEnded"/>) açılır; host
    /// "Devam"a basınca <see cref="DayReportConfirmed"/> yayınlanır (gün sonu kaydı bununla alınır) ve kapanır.
    /// İstemcide "Devam" yoktur; ekran yeni gün başlayınca (<see cref="DayStarted"/>) kapanır. Düz C#.
    /// </summary>
    public sealed class DayReportFlow : IDisposable
    {
        private readonly EventBus _bus;
        private readonly Func<TreasurySnapshot> _snapshot;
        private readonly DayReportLayout _layout;
        private readonly IDisposable[] _subscriptions;

        /// <summary>Host mu. Yalnızca host onaylar.</summary>
        public bool IsAuthority { get; }

        /// <summary>Açık defter; kapalıyken <c>null</c>.</summary>
        public DayReport Current { get; private set; }

        /// <summary>Son gösterilen defter; kapandıktan sonra da kalır (Tab defterinin "dünün hesabı" sayfası). Henüz yoksa <c>null</c>.</summary>
        public DayReport Last { get; private set; }

        public bool IsOpen => Current != null;

        /// <summary>Host bu günün hesabını onayladı (ikinci onay yayınlanmaz).</summary>
        public bool IsConfirmed { get; private set; }

        /// <summary>Defter açıldı ya da rakamları yenilendi.</summary>
        public event Action<DayReport> Shown;

        public event Action Closed;

        /// <param name="snapshot">Kasanın o anki görüntüsü (istemcide host'tan gelen); genelde <c>treasury.CreateSnapshot</c>.</param>
        public DayReportFlow(EventBus bus, Func<TreasurySnapshot> snapshot, DayReportLayout layout, bool isAuthority)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            IsAuthority = isAuthority;
            _subscriptions = new[]
            {
                bus.Subscribe<DayEnded>(e => Open(e.DayNumber)),
                bus.Subscribe<DayStarted>(_ => Close()),
                // İstemcide: host "Devam"a basınca oturum bu olayı istemcinin yoluna da yayınlar.
                bus.Subscribe<DayReportConfirmed>(_ => Close()),
                // Kalem değişince (istemcide host'un anlık görüntüsü gelince) açık defter yenilenir.
                bus.Subscribe<MoneyChanged>(_ => Refresh()),
                // Ertesi günün polis rüşveti (Suspicion, docs/10): defterde önceden görünür.
                bus.Subscribe<PoliceBribeDue>(OnBribeDue),
                // Şüphe durumu (docs/03): host'ta Suspicion yayınlar, istemcide senkronla gelir.
                bus.Subscribe<SuspicionChanged>(OnSuspicionChanged),
                bus.Subscribe<DebtStatusChanged>(OnDebtStatus)
            };
        }

        /// <summary>Açık defteri kasanın güncel görüntüsüyle yeniden kurar (ör. istemcide anlık görüntü geldikten sonra).</summary>
        public void Refresh()
        {
            if (IsOpen)
            {
                Show(Current.Day);
            }
        }

        /// <summary>Host "Devam": onayı yayınlar ve defteri kapatır. İstemcide istisna; açık değilse ya da zaten onaylandıysa bir şey yapmaz.</summary>
        /// <returns>Onay yayınlandı mı.</returns>
        public bool Confirm()
        {
            if (!IsAuthority)
            {
                throw new InvalidOperationException("Gün sonu hesabını yalnızca host onaylar.");
            }

            if (!IsOpen || IsConfirmed)
            {
                return false;
            }

            var day = Current.Day;
            IsConfirmed = true;
            Close();
            _bus.Publish(new DayReportConfirmed(day));
            return true;
        }

        /// <summary>Bilinen en son rüşvet duyurusu: (rüşvetin alınacağı gün, tutar).</summary>
        private int _bribeDay;
        private int _bribeAmount;

        /// <summary>Bilinen son mafya vadesi (#144): haber verildiyse vade günü ve tutar.</summary>
        private DebtStatusChanged _debt;

        private void OnDebtStatus(DebtStatusChanged e)
        {
            _debt = e;
            Refresh();
        }

        private void OnBribeDue(PoliceBribeDue e)
        {
            _bribeDay = e.DayNumber;
            _bribeAmount = e.Amount;
            Refresh();
        }

        /// <summary>Bilinen son şüphe: bar açıksa 0-100 tam sayı, kapalıysa ya da hiç gelmediyse <c>null</c>.</summary>
        private int? _suspicion;

        private void OnSuspicionChanged(SuspicionChanged e)
        {
            // Bar açılmadan (1-3. gün, docs/10) şüphe defterde de görünmez.
            var value = e.IsRevealed ? (int?)(int)Math.Round(e.Value, MidpointRounding.AwayFromZero) : null;
            if (value == _suspicion)
            {
                return;
            }

            _suspicion = value;
            Refresh();
        }

        private void Open(int day)
        {
            IsConfirmed = false;
            Show(day);
        }

        private void Show(int day)
        {
            var report = DayReportModel.Build(day, _snapshot(), _layout);
            report = report.WithSuspicion(_suspicion);
            report = _debt.Announced && _debt.DueDay > day ? report.WithDebt(_debt.DueDay - day, _debt.Amount) : report;
            Current = _bribeDay == day + 1 && _bribeAmount > 0 ? report.WithUpcomingBribe(_bribeAmount) : report;
            Last = Current;
            Shown?.Invoke(Current);
        }

        private void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            Current = null;
            Closed?.Invoke();
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }
        }
    }
}
