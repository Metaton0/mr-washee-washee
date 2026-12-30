using FishNet;
using FishNet.Managing;
using MrWashee.Customers;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Entry
{
    /// <summary>
    /// Kapıyı sahneye bağlar (<c>Venue</c>, <see cref="CustomerDirector"/>'ın yanında). Host'ta <see cref="EntryDesk"/>'i kurar,
    /// her karede tezgahı (<see cref="CustomerDirector.Desk"/>) işletir, cümleyi <see cref="CounterSpeech"/>'e, şifreyi
    /// <see cref="PasswordNote"/>'a yazar. İstemcide yalnızca <see cref="CanRoute"/> (ipucu) çalışır.
    /// </summary>
    public sealed class EntryController : MonoBehaviour
    {
        [SerializeField] private EntryConfig _config;

        [Tooltip("Boşsa sahnede aranır.")]
        [SerializeField] private CustomerDirector _customers;

        [SerializeField] private CounterSpeech _speech;
        [SerializeField] private PasswordNote _note;

        [Tooltip("Rol sistemi bulunamazsa kaç saniyede bir tekrar aransın.")]
        [SerializeField, Min(0.1f)] private float _roleLookupInterval = 1f;

        private NetworkManager _manager;
        private EventBus _bus;
        private RunSeed? _seed;
        private IRoleService _roles;
        private bool _rolesBound;
        private float _roleLookupTimer;
        private string _writtenPassword;

        /// <summary>Host'ta kapının mantığı; kurulana kadar <c>null</c>.</summary>
        public EntryDesk Desk { get; private set; }

        /// <summary>
        /// Oyunun tohumu ve rolleri. &gt; Öneri: ortak tohumu veren oturum bağlaması gelince o çağırır; o zamana kadar
        /// kapı kendi tohumunu üretir (Customers ile aynı yol). Aynı tohum aynı şifreyi verir.
        /// </summary>
        public void Bind(RunSeed seed, IRoleService roles = null)
        {
            _seed = seed;
            if (roles != null)
            {
                _roles = roles;
                _rolesBound = true;
            }

            Desk = null; // Bir sonraki karede yeni tohumla kurulur.
        }

        /// <summary>Bu oyuncu şu an yönlendirebilir mi? İstemcide ipucu, host'ta karar için.</summary>
        public bool CanRoute(PlayerId actor)
        {
            var hasCustomer = Desk != null ? Desk.HasCustomer : _speech != null && _speech.HasCustomer;
            return hasCustomer && EntryDesk.CanRoute(actor, Roles());
        }

        /// <summary>Host: oraya şu an müşteri sığar mı? Bilinmiyorsa evet.</summary>
        public bool HasRoom(CustomerDestination destination) =>
            _customers == null || !(_customers.Desk is ICustomerRoom room) || room.HasRoom(destination);

        /// <summary>Host: çamaşırhanecinin seçimi.</summary>
        public bool TryRoute(PlayerId actor, CustomerDestination destination)
        {
            if (Desk == null || _customers == null)
            {
                return false;
            }

            var routed = Desk.TryRoute(_customers.Desk, actor, destination, Roles());
            if (routed)
            {
                ShowLine(Desk.CurrentLine);
            }

            return routed;
        }

        private void Awake()
        {
            if (_customers == null)
            {
                _customers = FindFirstObjectByType<CustomerDirector>();
            }
        }

        private void Update()
        {
            _manager = _manager != null ? _manager : InstanceFinder.NetworkManager;
            if (_manager == null || !_manager.IsServerStarted || _customers == null || _config == null)
            {
                return;
            }

            if (_customers.Bus == null || _customers.Desk == null)
            {
                return;
            }

            if (Desk == null || _bus != _customers.Bus)
            {
                CreateDesk();
            }

            Desk.SetDay(_customers.Flow != null ? _customers.Flow.DayNumber : 1);
            Desk.Tick(_customers.Desk, IsHeard(), Time.deltaTime);
            if (_writtenPassword != Desk.PasswordKey && _note != null && _note.IsServerInitialized)
            {
                _note.Write(Desk.PasswordKey);
                _writtenPassword = Desk.PasswordKey;
            }
        }

        /// <summary>Tezgahtaki müşteriyi duyacak kadar yakında bir oyuncu var mı (boş tezgaha derdini anlatmaz)?</summary>
        private bool IsHeard()
        {
            if (!_customers.Desk.TryGetWaitingCustomer(out var id, out _) || !_customers.TryGetAgent(id, out var customer))
            {
                return true;
            }

            var range = _config.ListenRange * _config.ListenRange;
            foreach (var client in _manager.ServerManager.Clients.Values)
            {
                if (client.FirstObject == null)
                {
                    continue;
                }

                var way = client.FirstObject.transform.position - customer.transform.position;
                way.y = 0f;
                if (way.sqrMagnitude <= range)
                {
                    return true;
                }
            }

            return false;
        }

        private void CreateDesk()
        {
            if (Desk != null)
            {
                Desk.LineChanged -= ShowLine;
            }

            _bus = _customers.Bus;
            _seed ??= RunSeed.CreateNew();
            Desk = new EntryDesk(_bus, _config.CreateSpec(), _seed.Value);
            Desk.LineChanged += ShowLine;
            _writtenPassword = null;
            _customers.UseRouting(TryRoute); // Tezgahtaki müşteriye E → seçim buraya gelir.
            ShowLine(Desk.CurrentLine);
        }

        private void ShowLine(CustomerLine line)
        {
            if (_speech != null)
            {
                var speaker = _customers != null && _customers.TryGetAgent(line.CustomerId, out var agent) ? agent.NetworkObject : null;
                _speech.Show(line, Desk != null && Desk.HasCustomer, speaker);
            }
        }

        private IRoleService Roles()
        {
            if (_rolesBound || _roles != null)
            {
                return _roles;
            }

            _roleLookupTimer -= Time.unscaledDeltaTime;
            if (_roleLookupTimer > 0f)
            {
                return null;
            }

            _roleLookupTimer = _roleLookupInterval;
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour is IRoleService roles)
                {
                    _roles = roles;
                    break;
                }
            }

            return _roles;
        }

        private void OnDestroy()
        {
            if (Desk != null)
            {
                Desk.LineChanged -= ShowLine;
            }
        }
    }
}
