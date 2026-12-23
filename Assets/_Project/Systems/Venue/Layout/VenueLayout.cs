using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekanın ölçüleri (docs/26 §1, Öneri): sokak −Z'de, giriş kapısı x=0, z=0'da; sırayla çamaşırhane, depo, gazino +Z'ye.
    /// Ayrıca eski (demo) düzendeki bir noktanın yeni düzende nereye taşınacağını hesaplar. Düz C#.
    /// </summary>
    public sealed class VenueLayout
    {
        public float HalfWidth { get; }
        public float LaundromatDepth { get; }
        public float DepotDepth { get; }
        public float CasinoDepth { get; }

        /// <summary>Çamaşırhane → depo kapısı ve depo → gazino dolabının x'i (eski perde geçidinin x'i).</summary>
        public float PassageX { get; }

        public LegacyLayout Legacy { get; }

        public VenueLayout(float halfWidth, float laundromatDepth, float depotDepth, float casinoDepth, float passageX, LegacyLayout legacy)
        {
            HalfWidth = halfWidth;
            LaundromatDepth = laundromatDepth;
            DepotDepth = depotDepth;
            CasinoDepth = casinoDepth;
            PassageX = passageX;
            Legacy = legacy;
        }

        /// <summary>Depo kapısının (çamaşırhane arka duvarı) z'si.</summary>
        public float DepotStartZ => LaundromatDepth;

        /// <summary>Gizli dolabın (depo arka duvarı) z'si.</summary>
        public float CasinoStartZ => LaundromatDepth + DepotDepth;

        public float CasinoEndZ => CasinoStartZ + CasinoDepth;

        /// <summary>
        /// Eski düzendeki bir nesnenin yeni düzendeki kayması (dünya). Kurallar:
        /// <list type="bullet">
        /// <item>Sokak (z &lt; 0) ve eski binanın arkası yerinde kalır.</item>
        /// <item>Eski gazino (perdeden arka duvara) yeni gazinonun başına taşınır; bar köşesi arka duvara ve sol duvara yaslanır.</item>
        /// <item>Yan duvara yakın nesneler (makineler, bank) duvarla birlikte dışarı kayar.</item>
        /// </list>
        /// </summary>
        public Vector3 LegacyDelta(Vector3 old)
        {
            var legacy = Legacy;
            if (old.z < 0f || old.z > legacy.BackRoomEndZ)
            {
                return Vector3.zero;
            }

            var widen = HalfWidth - legacy.HalfWidth;
            var dx = Mathf.Abs(old.x) >= legacy.HalfWidth - legacy.SideBand ? Mathf.Sign(old.x) * widen : 0f;
            if (old.z < legacy.LaundromatDepth)
            {
                return new Vector3(dx, 0f, 0f);
            }

            if (legacy.IsBarCorner(old))
            {
                return new Vector3(-widen, 0f, CasinoEndZ - legacy.BackRoomEndZ);
            }

            return new Vector3(dx, 0f, CasinoStartZ - legacy.LaundromatDepth);
        }
    }

    /// <summary>Eski (demo, #5) düzenin ölçüleri; yalnızca bir kerelik taşıma için.</summary>
    public sealed class LegacyLayout
    {
        public float HalfWidth { get; }
        public float LaundromatDepth { get; }

        /// <summary>Eski gazinonun arka duvarının iç yüzü.</summary>
        public float BackRoomEndZ { get; }

        /// <summary>Yan duvardan bu kadar içerideki nesneler duvara yaslı sayılır.</summary>
        public float SideBand { get; }

        /// <summary>Bar köşesi: x bundan küçük ve z bundan büyük.</summary>
        public float BarMaxX { get; }

        public float BarMinZ { get; }

        public LegacyLayout(float halfWidth, float laundromatDepth, float backRoomEndZ, float sideBand, float barMaxX, float barMinZ)
        {
            HalfWidth = halfWidth;
            LaundromatDepth = laundromatDepth;
            BackRoomEndZ = backRoomEndZ;
            SideBand = sideBand;
            BarMaxX = barMaxX;
            BarMinZ = barMinZ;
        }

        public bool IsBarCorner(Vector3 old) => old.z >= LaundromatDepth && old.x <= BarMaxX && old.z >= BarMinZ;
    }
}
