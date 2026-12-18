using System;

namespace MrWashee.Voice
{
    /// <summary>
    /// Mikrofon kapısı, düz C#: açık mikrofonda ses eşiği geçince, bas-konuşta tuş basılıyken açılır; bırakınca kısa bir
    /// süre daha açık kalır (cümle sonu kesilmesin). Kapalıyken ses gönderilmez ve oyuncu "konuşmuyor" sayılır.
    /// </summary>
    public sealed class VoiceGate
    {
        /// <summary>Sessizlik tabanı (dB).</summary>
        public const float SilenceDb = -80f;

        private double _lastActive = double.NegativeInfinity;

        /// <param name="pushToTalk">Bas-konuş açık mı (kapalıysa açık mikrofon).</param>
        /// <param name="pressed">Bas-konuş tuşu basılı mı.</param>
        /// <param name="levelDb">Bu karenin ses seviyesi (dB, bkz. <see cref="LevelDb"/>).</param>
        /// <param name="sensitivityDb">Açık mikrofonda kapının açıldığı eşik (dB).</param>
        /// <param name="holdSeconds">Etkinlik bitince kapının açık kaldığı süre (sn).</param>
        /// <param name="now">Şimdiki zaman (sn).</param>
        public bool ShouldSend(bool pushToTalk, bool pressed, float levelDb, float sensitivityDb, float holdSeconds, double now)
        {
            var active = pushToTalk ? pressed : levelDb >= sensitivityDb;
            if (active)
            {
                _lastActive = now;
                return true;
            }

            return now - _lastActive <= Math.Max(0f, holdSeconds);
        }

        /// <summary>Örneklerin RMS seviyesi (dB), en az <see cref="SilenceDb"/>.</summary>
        public static float LevelDb(float[] samples)
        {
            if (samples == null || samples.Length == 0)
            {
                return SilenceDb;
            }

            double sum = 0;
            foreach (var sample in samples)
            {
                sum += sample * sample;
            }

            var rms = Math.Sqrt(sum / samples.Length);
            return rms <= 0.0001 ? SilenceDb : Math.Max(SilenceDb, (float)(20.0 * Math.Log10(rms)));
        }
    }
}
