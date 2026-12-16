using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Voice
{
    /// <summary>
    /// Sesi kısan sınır (perde ya da kapı): bir düzlem. İki yanındaki oyuncular kapalıyken birbirini kısık ve boğuk duyar.
    /// Düzlemin <c>+Z</c> yönü bir yanı (ör. gazino), <c>-Z</c> öbür yanı gösterir. Kapı sistemi <see cref="IsClosed"/>'u
    /// değiştirebilir; şimdilik varsayılan kapalı.
    /// </summary>
    public sealed class VoiceBoundary : MonoBehaviour
    {
        private static readonly List<VoiceBoundary> Instances = new List<VoiceBoundary>();

        [Tooltip("Sınır kapalı mı? Kapalıyken iki yan birbirini kısık duyar.")]
        [SerializeField] private bool _closed = true;

        public bool IsClosed
        {
            get => _closed;
            set => _closed = value;
        }

        public static IReadOnlyList<VoiceBoundary> All => Instances;

        private void OnEnable() => Instances.Add(this);

        private void OnDisable() => Instances.Remove(this);

        /// <summary>Noktanın düzleme göre işaretli mesafesi.</summary>
        public float SideOf(Vector3 point) => Vector3.Dot(point - transform.position, transform.forward);

        /// <summary>İki nokta arasında kapalı bir sınır var mı?</summary>
        public static bool AnySeparates(Vector3 listener, Vector3 speaker)
        {
            foreach (var boundary in Instances)
            {
                if (boundary != null && VoiceOcclusion.Separates(boundary.SideOf(listener), boundary.SideOf(speaker), boundary.IsClosed))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
