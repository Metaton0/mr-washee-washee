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
            Tables = _config.CreateTables(_economy, bus, treasury, isHost);
        }

        private void Update()
        {
            if (IsHost && Tables != null)
            {
                Tables.Tick(Time.deltaTime);
            }
        }

        private void Unbind()
        {
            Tables?.Dispose();
            Tables = null;
        }

        private void OnDestroy() => Unbind();
    }
}
