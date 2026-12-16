using System.Diagnostics;
using MetaVoiceChat.Input;

namespace MrWashee.Voice
{
    /// <summary>
    /// MetaVoiceChat girdi filtresi: <see cref="VoiceGate"/> kapalıyken kareyi göndermez (açık mikrofon eşiği ya da
    /// bas-konuş). Ayarları yerel oyuncunun <see cref="PlayerVoice"/>'u verir.
    /// </summary>
    public sealed class VoiceGateFilter : VcInputFilter
    {
        private readonly VoiceGate _gate = new VoiceGate();
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        public VoiceConfig Config { get; set; }

        public bool PushToTalk { get; set; }

        public bool Pressed { get; set; }

        protected override void Filter(int index, ref float[] samples)
        {
            if (samples == null || Config == null)
            {
                return;
            }

            var level = VoiceGate.LevelDb(samples);
            if (!_gate.ShouldSend(PushToTalk, Pressed, level, Config.OpenMicSensitivityDb, Config.ReleaseHoldSeconds, _clock.Elapsed.TotalSeconds))
            {
                // MetaVoiceChat: null örnek gönderilmez, oyuncu "konuşmuyor" sayılır.
                samples = null;
            }
        }
    }
}
