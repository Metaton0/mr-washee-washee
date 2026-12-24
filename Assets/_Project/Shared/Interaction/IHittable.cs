using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Yumrukla, itmeyle ya da eldeki eşyayla vurulabilen cansız nesne (docs/13). Vuranı <c>Combat</c> bulur, hasara nesne karar verir.
    /// </summary>
    public interface IHittable
    {
        /// <summary>Şu an vurulabilir mi? (Kırık eşya vurulamaz.)</summary>
        bool CanBeHit { get; }

        /// <summary>
        /// Host: <paramref name="speed"/> (m/sn) hızında bir çarpma kadar sert vuruş, <paramref name="direction"/> yönünde.
        /// <paramref name="by"/> vuran oyuncu (bilinmiyorsa null).
        /// </summary>
        void ServerHit(float speed, Vector3 direction, PlayerId? by);
    }
}
