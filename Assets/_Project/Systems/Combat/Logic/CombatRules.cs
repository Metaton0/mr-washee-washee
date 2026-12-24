using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Combat
{
    /// <summary>Konuma bağlı kurallar: dışarı atıldı mı, kavga nerede oldu. Düz C#, test edilir.</summary>
    public static class CombatRules
    {
        /// <summary>
        /// Gövde kapının dışında mı (docs/13: kapının dışına düşen NPC dışarı atılmış sayılır)? Kapının ileri yönü içeri bakar;
        /// eşikten <paramref name="margin"/> m dışarısı sokaktır.
        /// </summary>
        public static bool IsOutside(Vector3 position, Pose door, float margin)
        {
            var inward = Flat(door.forward);
            return Vector3.Dot(position - door.position, inward) < -margin;
        }

        /// <summary>Gövde dünyadan düşmüş mü: köke göre <paramref name="drop"/> m'den aşağıda (ya da konumu bozuk).</summary>
        public static bool IsLost(Vector3 body, Vector3 root, float drop) => !(body.y >= root.y - drop);

        /// <summary>Kavganın olduğu taraf: kapının dışı sokak, perdenin arkası gazino, arası çamaşırhane.</summary>
        public static BrawlArea AreaOf(Vector3 position, Pose door, Pose curtain)
        {
            if (IsOutside(position, door, 0f))
            {
                return BrawlArea.Street;
            }

            return Vector3.Dot(position - curtain.position, Flat(curtain.forward)) > 0f ? BrawlArea.Casino : BrawlArea.Laundromat;
        }

        /// <summary>Vuruş yönü: yatay, birim. Sıfırsa ileri.</summary>
        public static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0f ? direction.normalized : Vector3.forward;
        }

        /// <summary>Host'un yumruk hızı denetimi: bekleme süresinin biraz altı affedilir (gecikme toleransı).</summary>
        public static bool CooldownPassed(float secondsSinceLastHit, float cooldownSeconds, float tolerance) =>
            secondsSinceLastHit >= cooldownSeconds * Mathf.Clamp01(1f - tolerance);

        /// <summary>
        /// Host: istemcinin bildirdiği dolum süresi (sn), son vuruştan beri geçen süreyle sınırlı (gecikme payı <paramref name="tolerance"/>).
        /// Geçersiz değer (negatif, NaN) 0 sayılır.
        /// </summary>
        public static float ClampHeld(float heldSeconds, float secondsSinceLastHit, float tolerance) =>
            heldSeconds > 0f ? Mathf.Min(heldSeconds, Mathf.Max(0f, secondsSinceLastHit) * (1f + Mathf.Max(0f, tolerance))) : 0f;
    }
}
