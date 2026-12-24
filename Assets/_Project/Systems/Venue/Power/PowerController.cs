using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue
{
    /// <summary>
    /// Sigorta kutusu ve mekanın karanlığı (docs/30 elektrik kesintisi, öneri). Kararı host verir (<see cref="PowerGrid"/>), herkes
    /// <see cref="SyncVar{T}"/>'dan görür: kapalı alanı kaplayan bir Volume kararır, kutunun kırmızı lambası yanıp söner, E şalteri
    /// kaldırır. Işık ayarlarına ve pişmiş ışığa dokunmaz.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class PowerController : NetworkBehaviour, IInteractable
    {
        [SerializeField] private PowerConfig _config;
        [SerializeField] private Volume _dark;
        [SerializeField] private Transform _lever;
        [SerializeField] private Light _lamp;
        [SerializeField] private AudioSource _down;
        [SerializeField] private AudioSource _up;
        [SerializeField] private string _promptKey = "venue.prompt.fuse";

        private readonly SyncVar<bool> _out = new SyncVar<bool>(false);
        private PowerGrid _grid;
        private bool _shown;

        /// <summary>Elektrik var mı (host ve istemci).</summary>
        public bool IsOn => !_out.Value;

        public string PromptKey => _promptKey;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(PowerConfig config, Volume dark, Transform lever, Light lamp, AudioSource down, AudioSource up)
        {
            _config = config;
            _dark = dark;
            _lever = lever;
            _lamp = lamp;
            _down = down;
            _up = up;
        }

        /// <summary>Oturum kurulunca çağrılır; olayı yalnızca host dinler.</summary>
        public void Bind(EventBus bus, bool isHost)
        {
            _grid?.Dispose();
            _grid = isHost && _config != null ? new PowerGrid(bus, _config.OutageSeconds) : null;
        }

        public bool CanInteract(PlayerId actor) => !IsOn;

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _grid != null)
            {
                _grid.Restore();
                Sync();
            }
        }

        private void Awake() => Show(0f);

        private void OnDestroy() => _grid?.Dispose();

        private void Update()
        {
            if (IsServerInitialized && _grid != null)
            {
                _grid.Tick(Time.deltaTime);
                Sync();
            }

            var target = IsOn ? 0f : 1f;
            if (_dark == null || _config == null || (_dark.weight == target && target == 0f))
            {
                return;
            }

            var seconds = IsOn ? _config.FadeInSeconds : _config.FadeOutSeconds;
            Show(Mathf.MoveTowards(_dark.weight, target, Time.deltaTime / Mathf.Max(0.01f, seconds)));
        }

        private void Sync()
        {
            if (_out.Value == _grid.IsOn)
            {
                _out.Value = !_grid.IsOn;
            }
        }

        private void Show(float dark)
        {
            if (_dark != null)
            {
                _dark.weight = dark;
                _dark.enabled = dark > 0f;
            }

            var off = dark > 0f && !IsOn;
            if (off != _shown)
            {
                _shown = off;
                var sound = off ? _down : _up;
                if (sound != null)
                {
                    sound.Play();
                }
            }

            if (_lamp != null)
            {
                _lamp.enabled = off;
                _lamp.intensity = off && _config != null && Mathf.Repeat(Time.time * _config.BlinksPerSecond, 1f) < 0.6f ? _config.LampIntensity : 0f;
            }

            if (_lever != null && _config != null)
            {
                _lever.localRotation = Quaternion.Euler(Mathf.Lerp(_config.LeverUp, _config.LeverDown, IsOn ? dark : 1f), 0f, 0f);
            }
        }
    }
}
