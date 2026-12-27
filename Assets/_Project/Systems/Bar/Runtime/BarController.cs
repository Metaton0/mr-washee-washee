using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Bar
{
    /// <summary>
    /// Barı oturuma bağlar. Oyun oturumu (<c>Session</c>) <see cref="Bind"/> çağırır. Mantık (<see cref="BarService"/>)
    /// yalnızca host'ta kurulur; istemci etkileşim ipuçları için yalnızca <see cref="Roles"/>'u kullanır.
    /// </summary>
    public sealed class BarController : MonoBehaviour
    {
        [SerializeField] private BarConfig _config;

        public BarService Service { get; private set; }

        public IRoleService Roles { get; private set; }

        public bool IsHost { get; private set; }

        public void Bind(EventBus bus, Treasury treasury, bool isHost, IRoleService roles, RunSeed seed)
        {
            Unbind();
            IsHost = isHost;
            Roles = roles;
            if (isHost && _config != null && bus != null && treasury != null)
            {
                _alarmStarted = bus.Subscribe<AlarmStarted>(_ => _paused = true);
                _alarmEnded = bus.Subscribe<AlarmEnded>(_ => _paused = false);
                Service = new BarService(_config.CreateRules(), bus, treasury, roles, seed.CreateRandom("Bar"));
            }
        }

        private void Update()
        {
            if (!_paused)
            {
                Service?.Tick(Time.deltaTime);
            }
        }

        // Alarm sürerken bar da durur (masalar gibi, #164).
        private bool _paused;
        private System.IDisposable _alarmStarted;
        private System.IDisposable _alarmEnded;

        /// <summary>Oyuncu barmen mi (rol servisi yoksa herkes)? İstemcide ipucu için.</summary>
        public bool IsBartender(PlayerId player) => Roles == null || Roles.GetRole(player) == RoleId.Bartender;

        private void Unbind()
        {
            _alarmStarted?.Dispose();
            _alarmEnded?.Dispose();
            _paused = false;
            Service?.Dispose();
            Service = null;
            Roles = null;
        }

        private void OnDestroy() => Unbind();
    }
}
