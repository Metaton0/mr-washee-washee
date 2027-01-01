using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>Çarkın parçaları ve ölçüleri (m): Ferhat'ın seçtiği ahşap çark (C örneği, 2027-01-01).</summary>
    public static class WheelParts
    {
        public const float Radius = 0.40f;
        public const float BallRadius = 0.034f;
        public const int RingSteps = 72;

        /// <summary>Seçeneğin yazısının ortası merkezden bu kadar uzakta, yüzü bu kadar önde.</summary>
        public const float TextRadius = Radius - 0.05f + 0.085f + 0.2075f;
        public const float TextHeight = 0.099f;
        public const float BadgeRadius = Radius + 0.455f;
        public const float BadgeHeight = 0.089f;
        public const float HalfWidth = 15f;

        private const float Inner = Radius - 0.05f;
        private const float Outer = Inner + 0.50f;
        private const int Pockets = 36;
        private const float PocketStep = 360f / Pockets;

        /// <summary>Topun merkezden uzaklığı ve yüksekliği.</summary>
        public static readonly Vector2 BallTrack = new Vector2(Inner + 0.045f, 0.10f);

        /// <summary>Gövde; malzemeler: 0 kırmızı, 1 siyah, 2 ahşap, 3 koyu, 4 altın ince telleri.</summary>
        public static WheelShape Base()
        {
            var shape = new WheelShape();
            var pocket = Profile(Radius - 0.055f, -0.02f, Radius - 0.055f, 0.012f, Radius + 0.045f, 0.03f, Radius + 0.045f, -0.02f);
            var fret = Profile(Radius - 0.055f, -0.02f, Radius - 0.055f, 0.018f, Radius + 0.045f, 0.036f, Radius + 0.045f, -0.02f);
            for (var i = 0; i < Pockets; i++)
            {
                shape.Sweep(pocket, (i * PocketStep) + 0.5f, ((i + 1) * PocketStep) - 0.5f, 2, i % 2);
                shape.Sweep(fret, (i * PocketStep) - 0.5f, (i * PocketStep) + 0.5f, 1, 4);
            }

            shape.Sweep(Profile(Radius + 0.045f, -0.05f, Radius + 0.045f, 0.04f, Radius + 0.065f, 0.055f, Radius + 0.10f, 0.05f,
                Radius + 0.115f, 0.02f, Radius + 0.105f, -0.05f), 0f, 360f, 96, 2);
            shape.Sweep(Profile(Radius - 0.08f, -0.05f, Radius - 0.08f, -0.021f, Radius + 0.10f, -0.021f, Radius + 0.10f, -0.05f), 0f, 360f, 72, 3);
            return shape.Sweep(Profile(Radius - 0.085f, -0.05f, Radius - 0.085f, 0.014f, Radius - 0.058f, 0.014f, Radius - 0.058f, -0.05f), 0f, 360f, 72, 3);
        }

        /// <summary>Kalan süre halkası: tepeden başlar, saat yönünde; dilimleri sırayla çizilir.</summary>
        public static WheelShape Ring() => new WheelShape().Sweep(
            Profile(Radius - 0.088f, -0.052f, Radius - 0.088f, 0.026f, Radius - 0.056f, 0.026f, Radius - 0.056f, -0.052f), 90f, 450f, RingSteps, 0);

        /// <summary>Tek seçeneğin cebi, sağa bakar.</summary>
        public static WheelShape Option() => new WheelShape().Sweep(
            Profile(Inner, 0.02f, Inner, 0.065f, Outer, 0.095f, Outer, 0.02f), -HalfWidth, HalfWidth, 12, 0);

        /// <summary>Cebin çerçevesi: seçiliyken altın.</summary>
        public static WheelShape Frame() => new WheelShape().Sweep(
            Profile(Inner - 0.01f, 0.01f, Inner - 0.01f, 0.053f, Outer + 0.016f, 0.083f, Outer + 0.016f, 0.01f), -HalfWidth - 1.3f, HalfWidth + 1.3f, 12, 0);

        /// <summary>Tuşun yazıldığı yuvarlak.</summary>
        public static WheelShape Badge() => new WheelShape().Sweep(Profile(0f, 0f, 0f, 0.02f, 0.042f, 0.02f, 0.042f, 0f), 0f, 360f, 24, 0);

        private static Vector2[] Profile(params float[] values)
        {
            var points = new Vector2[values.Length / 2];
            for (var i = 0; i < points.Length; i++)
            {
                points[i] = new Vector2(values[i * 2], values[(i * 2) + 1]);
            }

            return points;
        }
    }
}
