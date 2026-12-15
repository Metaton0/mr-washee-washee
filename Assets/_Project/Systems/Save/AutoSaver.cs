using System;
using System.IO;
using MrWashee.Shared;

namespace MrWashee.Save
{
    /// <summary>
    /// Otomatik kayıt (docs/16 "Kayıt zamanı"): gün başında (<see cref="DayStarted"/>) o günün, gün sonunda
    /// (<see cref="DayEnded"/>) ertesi günün başlangıcı olarak kaydeder. Yalnızca host kaydeder; istemcide hiçbir şey yapmaz.
    /// </summary>
    /// <remarks>
    /// Öneri: Gün sonu hesap ekranı (#10) gelene kadar "hesap onayında kayıt" <see cref="DayEnded"/> ile alınır.
    /// Gün ortasında kayıt yoktur.
    /// </remarks>
    public sealed class AutoSaver : IDisposable
    {
        private readonly SaveService _service;
        private readonly SaveSync _sync;
        private readonly SaveMeta _run;
        private readonly IDisposable _started;
        private readonly IDisposable _ended;

        /// <summary>Kayıt diske yazıldı. Host burada kaydı istemcilere yollar (<c>SaveBlobTransfer.PublishLatest</c>).</summary>
        public event Action<SaveFile> Saved;

        /// <summary>Kayıt diske yazılamadı (disk dolu, izin yok…). Oyun sürer; bir sonraki kayıt yeniden dener.</summary>
        public event Action<Exception> Failed;

        /// <param name="run">Oyunun kimliği, tohumu, sürümü; gün alanı kullanılmaz (olaydan gelir).</param>
        /// <param name="isAuthority">Host mu. İstemci kayıt yazmaz (docs/16).</param>
        public AutoSaver(EventBus bus, SaveService service, SaveSync sync, SaveMeta run, bool isAuthority)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            _service = service ?? throw new ArgumentNullException(nameof(service));
            _sync = sync ?? throw new ArgumentNullException(nameof(sync));
            _run = run ?? throw new ArgumentNullException(nameof(run));

            if (!isAuthority)
            {
                return;
            }

            _started = bus.Subscribe<DayStarted>(e => SaveDay(e.DayNumber));
            _ended = bus.Subscribe<DayEnded>(e => SaveDay(e.DayNumber + 1));
        }

        private void SaveDay(int day)
        {
            if (!SaveFormat.IsValidDay(day))
            {
                return;
            }

            var file = _service.Capture(new SaveMeta(_run.RunId, _run.Seed, day, _run.GameVersion, _run.Build));
            try
            {
                _sync.SaveAsHost(file);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Failed?.Invoke(e);
                return;
            }

            Saved?.Invoke(file);
        }

        public void Dispose()
        {
            _started?.Dispose();
            _ended?.Dispose();
        }
    }
}
