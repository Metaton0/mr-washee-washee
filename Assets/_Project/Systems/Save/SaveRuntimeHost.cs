using System;
using UnityEngine;

namespace MrWashee.Save
{
    /// <summary>
    /// Açılışta bir kez kurulan <see cref="SaveRuntime"/> (Boot'taki <c>BootLoader</c> kurar). Sahneler arası yaşar.
    /// Kayıt klasörü <c>Application.persistentDataPath</c> (docs/19; Company/Product Name'e bağlı, #59).
    /// </summary>
    public static class SaveRuntimeHost
    {
        public static SaveRuntime Current { get; private set; }

        /// <summary>Kurulu değilse kurar. Editörde sahne doğrudan açıldığında da (Boot'suz) çalışsın diye tekrar çağrılabilir.</summary>
        public static SaveRuntime EnsureCreated(SaveConfig config)
        {
            if (Current != null)
            {
                return Current;
            }

            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            Current = new SaveRuntime(config.CreateStorage(Application.persistentDataPath), config.MaxSaveBytes,
                Application.version);
            return Current;
        }
    }
}
