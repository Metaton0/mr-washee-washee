using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Oyuncunun bakış ışını. Göz, oyuncunun kendi kapsülünün içinde durduğu için düz <c>Physics.Raycast</c>
    /// aşağı bakınca kendi CharacterController'ına çarpabilir; bu yardımcı oyuncunun kendi collider'larını atlar.
    /// </summary>
    public static class PlayerRaycast
    {
        private static readonly RaycastHit[] Buffer = new RaycastHit[16];

        public static bool TryHit(
            Vector3 origin,
            Vector3 direction,
            float range,
            LayerMask layers,
            QueryTriggerInteraction triggers,
            Transform self,
            out RaycastHit hit)
        {
            var count = Physics.RaycastNonAlloc(origin, direction, Buffer, range, layers, triggers);
            hit = default;
            var best = float.MaxValue;

            for (var i = 0; i < count; i++)
            {
                var candidate = Buffer[i];
                if (candidate.distance >= best || (self != null && candidate.collider.transform.IsChildOf(self)))
                {
                    continue;
                }

                best = candidate.distance;
                hit = candidate;
            }

            return best < float.MaxValue;
        }
    }
}
