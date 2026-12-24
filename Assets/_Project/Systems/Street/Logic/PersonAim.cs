using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Collider'ı olmayan yayaya nişan: bakış çizgisi ayaktan başa uzanan çizgiye ne kadar yakın geçiyor. Düz C#.</summary>
    public static class PersonAim
    {
        private const int Steps = 6;

        /// <param name="feet">Ayakların yeri.</param>
        /// <param name="height">Tepeye kadar boy (m).</param>
        /// <param name="miss">Çizgiye en yakın uzaklık (m).</param>
        /// <param name="point">Bakılan yer (kişinin üstünde).</param>
        public static bool TryHit(Vector3 origin, Vector3 direction, float range, float radius, Vector3 feet, float height, out float miss, out Vector3 point)
        {
            miss = float.PositiveInfinity;
            point = feet;
            for (var i = 0; i <= Steps; i++)
            {
                var body = feet + Vector3.up * (height * i / Steps);
                var along = Vector3.Dot(body - origin, direction);
                if (along < 0f || along > range + radius)
                {
                    continue;
                }

                var d = Vector3.Distance(origin + direction * along, body);
                if (d < miss)
                {
                    miss = d;
                    point = body;
                }
            }

            return miss <= radius;
        }
    }
}
