using System;

namespace MrWashee.Save
{
    /// <summary>
    /// Ana menüde seçilen oyun: yeni oyun ya da bir kayıttan devam. Oturum kurulurken okunur.
    /// </summary>
    public sealed class RunSelection
    {
        /// <summary>
        /// Oyunun kimliği ve tohumu. <see cref="SaveMeta.Day"/> başlanacak gün: yeni oyunda 1, devamda kayıttaki gün
        /// (kayıt o günün başındaki durumdur, docs/16).
        /// </summary>
        public SaveMeta Run { get; }

        /// <summary>Devam edilen kayıt; yeni oyunda <c>null</c>.</summary>
        public SaveFile LoadedFile { get; }

        public bool IsContinue => LoadedFile != null;

        /// <summary><c>DayCycleController(..., lastCompletedDay)</c> için: başlanacak günden bir önceki.</summary>
        public int LastCompletedDay => Run.Day - 1;

        internal RunSelection(SaveMeta run, SaveFile loadedFile)
        {
            Run = run ?? throw new ArgumentNullException(nameof(run));
            LoadedFile = loadedFile;
        }
    }
}
