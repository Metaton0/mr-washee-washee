using System;
using MrWashee.Shared;

namespace MrWashee.DayCycle
{
    /// <summary>
    /// Gün döngüsü (düz C#): günü başlatır, süreyi ilerletir, gün olaylarını zamanında yayınlar, günü bitirir.
    /// Yalnızca host (<c>isAuthority</c>) ilerletir; istemci host'tan gelen <see cref="DaySnapshot"/>'ı uygular
    /// (AGENTS.md: oyun durumunu — gün dahil — yalnızca host değiştirir).
    /// </summary>
    /// <remarks>
    /// Öneri: "Günü bitir" için herhangi bir oyuncu ister, host onaylar. Host kendi isteğinde gün hemen biter;
    /// başka oyuncunun isteği <see cref="PendingEndRequest"/> olarak bekler, host <see cref="ApproveEndDay"/> ya da
    /// <see cref="RejectEndDay"/> der. Oylama gibi daha ağır bir kural docs/07'de açık soru.
    /// </remarks>
    public sealed class DayCycleController
    {
        private readonly EventBus _bus;
        private readonly bool _isAuthority;
        private readonly PlayerId _hostPlayer;

        private DayPlan _plan;
        private int _nextEventIndex;
        private float _openDurationSeconds;
        private bool _reportConfirmed;

        public DayPhase Phase { get; private set; } = DayPhase.NotStarted;

        /// <summary>Sürmekte olan ya da son biten günün numarası; hiç gün başlamadıysa son tamamlanan gün (başta 0).</summary>
        public int DayNumber { get; private set; }

        public float ElapsedSeconds { get; private set; }

        /// <summary>0..1: açık kalma süresinin ne kadarı geçti (müşteri akışı bu sürede gelir).</summary>
        public float OpenProgress =>
            _openDurationSeconds <= 0f ? 0f : Math.Min(1f, ElapsedSeconds / _openDurationSeconds);

        /// <summary>Mekan açık mı: gün sürüyor ve açık kalma süresi dolmadı. Dolunca yeni müşteri gelmez.</summary>
        public bool IsOpen => Phase == DayPhase.InProgress && ElapsedSeconds < _openDurationSeconds;

        /// <summary>Host onayını bekleyen "Günü bitir" isteğinin sahibi; yoksa <c>null</c>.</summary>
        public PlayerId? PendingEndRequest { get; private set; }

        /// <summary>Host için: başka bir oyuncu günü bitirmek istedi (onay penceresi göstermek için).</summary>
        public event Action<PlayerId> EndDayRequested;

        /// <summary>Başlama ve bitişte (host'ta) ağ katmanının istemcilere yollaması için.</summary>
        public event Action<DaySnapshot> SnapshotReady;

        /// <param name="lastCompletedDay">Kayıttan devam ediliyorsa son tamamlanan gün; yeni oyunda 0.</param>
        public DayCycleController(EventBus bus, bool isAuthority, PlayerId hostPlayer, int lastCompletedDay = 0)
        {
            if (lastCompletedDay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lastCompletedDay), "Gün sayısı negatif olamaz.");
            }

            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _isAuthority = isAuthority;
            _hostPlayer = hostPlayer;
            DayNumber = lastCompletedDay;
        }

        /// <summary>Günü başlatır (host). Plan numarası bir sonraki gün olmalı.</summary>
        /// <exception cref="InvalidOperationException">Gün zaten sürüyorsa ya da host değilse.</exception>
        /// <exception cref="ArgumentException">Plan numarası sıradaki gün değilse.</exception>
        public void StartDay(DayPlan plan)
        {
            RequireAuthority();
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (Phase == DayPhase.InProgress)
            {
                throw new InvalidOperationException("Gün zaten sürüyor.");
            }

            if (plan.DayNumber != DayNumber + 1)
            {
                throw new ArgumentException($"Sıradaki gün {DayNumber + 1}, plan {plan.DayNumber}.", nameof(plan));
            }

            _plan = plan;
            _nextEventIndex = 0;
            _openDurationSeconds = plan.OpenDurationSeconds;
            ElapsedSeconds = 0f;
            PendingEndRequest = null;
            DayNumber = plan.DayNumber;
            Phase = DayPhase.InProgress;

            _bus.Publish(new DayStarted(DayNumber));
            RaiseSnapshot();
        }

        /// <summary>Süreyi ilerletir ve zamanı gelen gün olaylarını sırayla yayınlar (host, her karede).</summary>
        public void Tick(float deltaSeconds)
        {
            RequireAuthority();
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Geçen süre negatif olamaz.");
            }

            if (Phase != DayPhase.InProgress)
            {
                return;
            }

            ElapsedSeconds += deltaSeconds;

            while (_nextEventIndex < _plan.Events.Count && _plan.Events[_nextEventIndex].TimeSeconds <= ElapsedSeconds)
            {
                var entry = _plan.Events[_nextEventIndex++];
                _bus.Publish(new DayEventTriggered(DayNumber, entry.EventId));
            }
        }

        /// <summary>
        /// Bir oyuncu "Günü bitir"e bastı (host tarafında çağrılır). Host'un kendi isteği günü hemen bitirir;
        /// başkasının isteği host onayını bekler. Gün sürmüyorsa <c>false</c>.
        /// </summary>
        public bool RequestEndDay(PlayerId requester)
        {
            RequireAuthority();
            if (Phase != DayPhase.InProgress)
            {
                return false;
            }

            if (requester.Equals(_hostPlayer))
            {
                EndDay();
                return true;
            }

            if (PendingEndRequest.HasValue)
            {
                return true; // İlk istek bekliyor; ikincisi aynı onayı bekler.
            }

            PendingEndRequest = requester;
            EndDayRequested?.Invoke(requester);
            return true;
        }

        /// <summary>Host bekleyen isteği onaylar: gün biter.</summary>
        /// <exception cref="InvalidOperationException">Bekleyen istek yoksa.</exception>
        public void ApproveEndDay()
        {
            RequireAuthority();
            if (!PendingEndRequest.HasValue)
            {
                throw new InvalidOperationException("Onay bekleyen \"Günü bitir\" isteği yok.");
            }

            EndDay();
        }

        /// <summary>Host bekleyen isteği reddeder: gün sürer.</summary>
        public void RejectEndDay()
        {
            RequireAuthority();
            PendingEndRequest = null;
        }

        public DaySnapshot CreateSnapshot() => new DaySnapshot(DayNumber, Phase, ElapsedSeconds, _openDurationSeconds);

        /// <summary>
        /// İstemci: host'tan gelen durumu uygular. Gün sayısı ya da aşama değiştiyse
        /// <see cref="DayStarted"/> / <see cref="DayEnded"/> yayınlar; yalnızca süre değiştiyse yayınlamaz.
        /// Onaylı kapanışta yalnızca DayReportConfirmed yayınlanır.
        /// </summary>
        public void ApplySnapshot(DaySnapshot snapshot, bool reportConfirmed = false)
        {
            if (_isAuthority)
            {
                throw new InvalidOperationException("Host kendi gününe anlık görüntü uygulamaz.");
            }

            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var confirmed = snapshot.Phase == DayPhase.Ended && reportConfirmed;
            var changed = snapshot.DayNumber != DayNumber || snapshot.Phase != Phase || confirmed != _reportConfirmed;
            _reportConfirmed = confirmed;

            DayNumber = snapshot.DayNumber;
            Phase = snapshot.Phase;
            ElapsedSeconds = snapshot.ElapsedSeconds;
            _openDurationSeconds = snapshot.OpenDurationSeconds;

            if (!changed)
            {
                return;
            }

            if (Phase == DayPhase.InProgress)
            {
                _bus.Publish(new DayStarted(DayNumber));
            }
            else if (confirmed)
            {
                _bus.Publish(new DayReportConfirmed(DayNumber));
            }
            else if (Phase == DayPhase.Ended)
            {
                _bus.Publish(new DayEnded(DayNumber));
            }
        }

        private void EndDay()
        {
            PendingEndRequest = null;
            Phase = DayPhase.Ended;
            _bus.Publish(new DayEnded(DayNumber));
            RaiseSnapshot();
        }

        private void RaiseSnapshot() => SnapshotReady?.Invoke(CreateSnapshot());

        private void RequireAuthority()
        {
            if (!_isAuthority)
            {
                throw new InvalidOperationException("Günü yalnızca host ilerletir.");
            }
        }
    }
}
