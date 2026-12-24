using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Ağda kimliği olmayan, yalnızca bu makinede yaşayan etkileşimli nesnelerin kaynağı (ör. canlı sokağın yayaları).
    /// </summary>
    public interface ILocalInteractionSource
    {
        /// <summary>Bakış çizgisine en yakın nesne; erişimde yoksa <c>false</c>.</summary>
        /// <param name="range">En fazla uzaklık (m): önde duvar varsa duvara kadar.</param>
        bool TryFind(Vector3 origin, Vector3 direction, float range, out IInteractable target, out Vector3 point);
    }

    /// <summary>
    /// Yerel etkileşimler. <see cref="IInteractable.Interact"/> burada host'ta değil, basan oyuncunun makinesinde çağrılır:
    /// oyun durumunu (para, şüphe, gün) değiştiremez, yalnızca görünüştür.
    /// </summary>
    public static class LocalInteractables
    {
        private static readonly List<ILocalInteractionSource> Sources = new List<ILocalInteractionSource>();

        public static void Add(ILocalInteractionSource source)
        {
            if (source != null && !Sources.Contains(source))
            {
                Sources.Add(source);
            }
        }

        public static void Remove(ILocalInteractionSource source) => Sources.Remove(source);

        public static bool TryFind(Vector3 origin, Vector3 direction, float range, out IInteractable target, out Vector3 point)
        {
            foreach (var source in Sources)
            {
                if (source.TryFind(origin, direction, range, out target, out point))
                {
                    return true;
                }
            }

            target = null;
            point = default;
            return false;
        }
    }
}
