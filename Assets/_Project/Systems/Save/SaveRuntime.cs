using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Save
{
    /// <summary>
    /// Oyun boyunca yaşayan kayıt servisi: depo, sistem kaydı (<see cref="SaveService"/>), ağ köprüsü
    /// (<see cref="SaveSync"/>) ve ana menüde seçilen oyun. Düz C#; Unity tarafı <see cref="SaveRuntimeHost"/>.
    /// </summary>
    public sealed class SaveRuntime
    {
        private readonly Func<int> _seedEntropy;

        public SaveStorage Storage { get; }

        /// <summary>Oturumdaki sistemler (<see cref="ISaveable"/>) buraya kaydolur.</summary>
        public SaveService Service { get; }

        /// <summary>Host'ta son kaydın baytları, istemcide gelen kaydın saklanması (Networking'e verilir).</summary>
        public SaveSync Sync { get; }

        public string GameVersion { get; }

        public string GameBuild => Storage.GameBuild;

        /// <summary>Ana menüde seçilen oyun; seçim yoksa <c>null</c>.</summary>
        public RunSelection Selected { get; private set; }

        /// <param name="seedEntropy">Yeni oyun tohumu için; testler sabit verir.</param>
        public SaveRuntime(SaveStorage storage, int maxSaveBytes, string gameVersion, Func<DateTime> utcNow = null,
            Func<int> seedEntropy = null)
        {
            Storage = storage ?? throw new ArgumentNullException(nameof(storage));
            GameVersion = gameVersion ?? string.Empty;
            Service = new SaveService(utcNow);
            Sync = new SaveSync(storage, maxSaveBytes);
            _seedEntropy = seedEntropy;
        }

        /// <summary>"Devam et" listesi: bu sürümün açabildiği oyunlar, en yeni önce (docs/16, docs/19).</summary>
        public IReadOnlyList<SaveRunInfo> ListContinuable() => Storage.ListRuns();

        /// <summary>"Yeni oyun" / "Oyna": yeni <c>runId</c> ve tohum, 1. gün. Diske ilk kayıt gün başında yazılır.</summary>
        public RunSelection StartNew()
        {
            var seed = RunSeed.CreateNew(_seedEntropy).Value;
            Selected = new RunSelection(SaveMeta.NewRun(seed, GameVersion, GameBuild), null);
            Sync.Select(null);
            return Selected;
        }

        /// <summary>"Devam et": oyunun en yeni geçerli kaydını seçer. Başarısızsa seçim değişmez.</summary>
        public SaveReadStatus TryContinue(string runId)
        {
            var result = Storage.LoadLatest(runId);
            if (result.Status != SaveReadStatus.Ok)
            {
                return result.Status;
            }

            var file = result.File;
            Sync.Select(file);
            // Sonraki kayıtları bu oyun yazar: sürüm ve build bu oyununki (tam sürümde devam eden demo kaydı
            // artık tam sürüm kaydıdır; demo onu açmaz).
            Selected = new RunSelection(new SaveMeta(file.RunId, file.Seed, file.Day, GameVersion, GameBuild), file);
            return SaveReadStatus.Ok;
        }

        public void ClearSelection()
        {
            Selected = null;
            Sync.Select(null);
        }

        /// <summary>
        /// Host, oturumun sistemleri <see cref="Service"/>'e kaydolduktan sonra çağırır: devamda kayıttaki durumu
        /// sistemlere dağıtır, yeni oyunda bir şey yapmaz.
        /// </summary>
        public void RestoreSelected()
        {
            var selected = RequireSelection();
            if (selected.IsContinue)
            {
                Service.Restore(selected.LoadedFile);
            }
        }

        /// <summary>Seçilen oyun için otomatik kaydı açar. Oturum bitince <see cref="AutoSaver.Dispose"/>.</summary>
        public AutoSaver CreateAutoSaver(EventBus bus, bool isAuthority) =>
            new AutoSaver(bus, Service, Sync, RequireSelection().Run, isAuthority);

        private RunSelection RequireSelection() =>
            Selected ?? throw new InvalidOperationException("Önce yeni oyun ya da devam seçilmeli.");
    }
}
