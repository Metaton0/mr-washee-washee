using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Voice
{
    /// <summary>
    /// <see cref="IVoiceService"/>'in düz C# uygulaması: bu makinenin sesli sohbet ayarları ve kimin konuştuğu.
    /// Konuşma değişince <see cref="VoiceSpeakingChanged"/> yayınlar (bağlı bir olay yolu varsa).
    /// </summary>
    public sealed class VoiceService : IVoiceService
    {
        private readonly HashSet<PlayerId> _speaking = new HashSet<PlayerId>();
        private readonly HashSet<PlayerId> _muted = new HashSet<PlayerId>();
        private float _outputVolume;
        private EventBus _bus;

        public VoiceService(float defaultOutputVolume)
        {
            OutputVolume = defaultOutputVolume;
        }

        public bool IsMicMuted { get; set; }

        public bool IsDeafened { get; set; }

        public bool PushToTalk { get; set; }

        public float OutputVolume
        {
            get => _outputVolume;
            set => _outputVolume = float.IsNaN(value) ? 0f : Math.Max(0f, Math.Min(1f, value));
        }

        /// <summary>Olayların yayınlanacağı yol; <c>null</c> verilirse yayın durur.</summary>
        public void SetBus(EventBus bus) => _bus = bus;

        public bool IsSpeaking(PlayerId player) => _speaking.Contains(player);

        public void SetPlayerMuted(PlayerId player, bool muted)
        {
            if (muted)
            {
                _muted.Add(player);
            }
            else
            {
                _muted.Remove(player);
            }
        }

        public bool IsPlayerMuted(PlayerId player) => _muted.Contains(player);

        /// <summary>Ses bileşeni bildirir: oyuncu konuşmaya başladı ya da sustu. Değişiklik yoksa yayınlamaz.</summary>
        public void ReportSpeaking(PlayerId player, bool speaking, bool isLocal)
        {
            var changed = speaking ? _speaking.Add(player) : _speaking.Remove(player);
            if (changed)
            {
                _bus?.Publish(new VoiceSpeakingChanged(player, speaking, isLocal));
            }
        }

        /// <summary>Oyuncu ayrıldı: konuşuyorsa susmuş sayılır.</summary>
        public void Forget(PlayerId player, bool isLocal) => ReportSpeaking(player, false, isLocal);
    }
}
