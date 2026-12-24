namespace MrWashee.Street
{
    /// <summary>Ayağın bastığı yükseklik: noktayı örten zemin kutularının en üstü (kaldırım, asfalt, park basamağı).</summary>
    public static class StreetGround
    {
        /// <summary>Örten kutu yoksa <paramref name="fallback"/> döner.</summary>
        public static float HeightAt(StreetRect[] floors, float x, float z, float fallback)
        {
            var found = false;
            var top = fallback;
            foreach (var floor in floors)
            {
                if (System.Math.Abs(x - floor.x) > floor.sizeX * 0.5f || System.Math.Abs(z - floor.z) > floor.sizeZ * 0.5f
                    || (found && floor.top <= top))
                {
                    continue;
                }

                found = true;
                top = floor.top;
            }

            return top;
        }
    }
}
