using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Tables
{
    /// <summary>
    /// Masaları oturuma bağlar ve host'ta zamanı ilerletir. Oyun oturumu kurulunca <see cref="Bind"/> çağrılır.
    /// </summary>
    public sealed class TablesController : MonoBehaviour
    {
        [SerializeField] private TableConfig _config;
        [SerializeField] private EconomyConfig _economy;

        public CasinoTables Tables { get; private set; }

        public TableConfig Config => _config;

        public bool IsHost { get; private set; }

        public void Bind(EventBus bus, Treasury treasury, bool isHost)
        {
            Unbind();
            IsHost = isHost;
            _alarmStarted = bus.Subscribe<AlarmStarted>(_ => _paused = true);
            _alarmEnded = bus.Subscribe<AlarmEnded>(_ => _paused = false);
            Tables = _config.CreateTables(_economy, bus, treasury, isHost);
        }

        private void Update()
        {
            if (IsHost && Tables != null && !_paused)
            {
                Tables.Tick(Time.deltaTime);
            }
        }

        // Alarm sürerken oyun durur, masalar kazandırmaz (#164, öneri).
        private bool _paused;
        private System.IDisposable _alarmStarted;
        private System.IDisposable _alarmEnded;

        private void Unbind()
        {
            _alarmStarted?.Dispose();
            _alarmEnded?.Dispose();
            _paused = false;
            Tables?.Dispose();
            Tables = null;
        }

        private void OnDestroy() => Unbind();
    }
}
