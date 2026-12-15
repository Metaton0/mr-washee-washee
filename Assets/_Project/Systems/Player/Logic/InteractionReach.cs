using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Host'un etkileşim isteğini doğrulaması. Düz C#, test edilir.</summary>
    public static class InteractionReach
    {
        /// <summary>
        /// Oyuncunun gözü hedefin en yakın noktasına yetişiyor mu? Host, istemcinin gördüğünden
        /// biraz geride olabilir; <paramref name="tolerance"/> bu farkı affeder (docs/13: cömert tolerans).
        /// </summary>
        public static bool IsWithinReach(Vector3 eye, Vector3 closestPointOnTarget, float range, float tolerance)
        {
            var limit = range + Mathf.Max(0f, tolerance);
            return (closestPointOnTarget - eye).sqrMagnitude <= limit * limit;
        }
    }
}
