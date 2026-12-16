using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Voice
{
    /// <summary>
    /// Sahnedeki sesli sohbet servisi: <see cref="VoiceService"/>'i (<see cref="IVoiceService"/>) taşır, olay yoluna bağlar.
    /// Oturum kurulunca <see cref="Bind"/> çağrılır. Sahnede yoksa oyuncu sesleri varsayılan ayarlarla yine çalışır
    /// (<see cref="Current"/>), yalnızca konuşma olayı yayınlanmaz.
    /// </summary>
    public sealed class VoiceController : MonoBehaviour
    {
        private static VoiceController _active;
        private static VoiceService _fallback;

        [SerializeField] private VoiceConfig _config;

        private VoiceService _service;

        /// <summary>Etkin servis: sahnedeki denetleyicininki, yoksa varsayılan ayarlı yedek.</summary>
        public static VoiceService Current => _active != null ? _active.Service : _fallback ??= new VoiceService(1f);

        public VoiceService Service => _service ??= new VoiceService(_config != null ? _config.DefaultOutputVolume : 1f);

        public IVoiceService Api => Service;

        /// <summary>Konuşma olaylarını bu yola yayınlar.</summary>
        public void Bind(EventBus bus) => Service.SetBus(bus);

        private void OnEnable() => _active = this;

        private void OnDisable()
        {
            if (_active == this)
            {
                _active = null;
            }

            Service.SetBus(null);
        }
    }
}
