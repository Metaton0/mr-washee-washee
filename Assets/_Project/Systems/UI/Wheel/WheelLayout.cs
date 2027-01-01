using System;

namespace MrWashee.UI
{
    /// <summary>
    /// Rulet çarkındaki seçeneklerin yeri ve hareketi (docs/21). Açılar derece, sağdan saat yönünün tersine. Düz C#, test edilir.
    /// </summary>
    public static class WheelLayout
    {
        /// <summary>Çarkta yan yana sığan en çok seçenek.</summary>
        public const int Capacity = 4;

        // İlk seçenek solda, ötekiler sağda yukarıdan aşağı: kişinin yüzü ve elleri ortada açık kalır.
        private static readonly float[][] Angles =
        {
            new[] { 16f },
            new[] { 174f, 6f },
            new[] { 174f, 23f, -14f },
            new[] { 160f, 23f, -14f, 197f }
        };

        /// <param name="index">Seçeneğin sırası (0'dan).</param>
        public static float AngleOf(int index, int count)
        {
            if (count < 1 || count > Capacity || index < 0 || index >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return Angles[count - 1][index];
        }

        /// <summary>Yazının eğimi: cebin yönüne hafifçe uyar, hiç ters dönmez.</summary>
        public static float TextTilt(float angle, float share)
        {
            var folded = Wrap(angle);
            if (Math.Abs(folded) > 90f)
            {
                folded = Wrap(folded - 180f);
            }

            return folded * share;
        }

        /// <summary>Topun bir adımı: seçili cebe kısa yoldan yuvarlanır.</summary>
        public static float RollTowards(float current, float target, float maxStep)
        {
            var way = Wrap(target - current);
            return Math.Abs(way) <= maxStep ? target : current + (Math.Sign(way) * maxStep);
        }

        /// <summary>Açılış dönüşünden kalan (1 → 0): hızlı başlar, yavaşlayarak durur.</summary>
        public static float SpinLeft(float t)
        {
            t = 1f - Math.Max(0f, Math.Min(1f, t));
            return t * t * t;
        }

        /// <summary>Hafifçe taşıp yerine oturan açılış (0 → 1).</summary>
        public static float Pop(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t)) - 1f;
            return 1f + (2.4f * t * t * t) + (1.4f * t * t);
        }

        /// <summary>Kalan süre halkasının dilim sayısı; süre bitmeden son dilim kaybolmaz.</summary>
        public static int RingSegments(float left, int segments) =>
            Math.Max(0, Math.Min(segments, (int)Math.Ceiling(left * segments)));

        private static float Wrap(float angle)
        {
            angle %= 360f;
            return angle > 180f ? angle - 360f : angle <= -180f ? angle + 360f : angle;
        }
    }
}
