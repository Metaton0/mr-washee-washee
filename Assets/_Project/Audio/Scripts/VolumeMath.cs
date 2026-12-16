using System;

namespace MrWashee.Audio
{
    /// <summary>Sürgü değeri (0-1, doğrusal) ile mixer dB'si arasında dönüşüm. Düz C#.</summary>
    public static class VolumeMath
    {
        /// <summary>
        /// 0-1 doğrusal değeri dB'ye çevirir (20·log10). 0 ve altı <paramref name="silenceDb"/> (sessiz) olur;
        /// sonuç hiçbir zaman <paramref name="silenceDb"/>'nin altına inmez, 1'in üstü 0 dB'ye sıkıştırılır.
        /// </summary>
        public static float LinearToDecibels(float linear, float silenceDb)
        {
            if (float.IsNaN(linear) || linear <= 0f)
            {
                return silenceDb;
            }

            var db = 20f * (float)Math.Log10(Math.Min(1f, linear));
            return Math.Max(silenceDb, db);
        }

        /// <summary><see cref="LinearToDecibels"/>'in tersi; <paramref name="silenceDb"/> ve altı 0 olur.</summary>
        public static float DecibelsToLinear(float decibels, float silenceDb)
        {
            if (float.IsNaN(decibels) || decibels <= silenceDb)
            {
                return 0f;
            }

            return (float)Math.Min(1d, Math.Pow(10d, decibels / 20d));
        }
    }
}
