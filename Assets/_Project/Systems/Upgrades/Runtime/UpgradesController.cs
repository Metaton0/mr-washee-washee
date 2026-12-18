using System;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Geliştirmeleri oturuma bağlar (#23). Host'ta <see cref="UpgradeShop"/>'u kurar ve etkileri uygular (masa açar);
    /// ekranın açık olduğu gün ve alınanlar herkese <see cref="SyncVar{T}"/> ile gider. <see cref="IUpgradeState"/>:
    /// CCTV monitörü "CCTV alındı mı" diye buradan sorar. <c>Session/VenueSession</c> <see cref="Bind"/>'ı çağırır.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class UpgradesController : NetworkBehaviour, IUpgradeState
    {
        private const char Separator = ',';

        [SerializeField] private UpgradeCatalog _catalog;

        [Tooltip("Geliştirme ekranı (greybox). Boş olabilir.")]
        [SerializeField] private UpgradeScreenView _view;

        private readonly SyncVar<int> _shopDay = new SyncVar<int>();
        private readonly SyncVar<string> _ownedList = new SyncVar<string>(string.Empty);
        private readonly HashSet<string> _ownedCache = new HashSet<string>(StringComparer.Ordinal);
        private List<UpgradeOffer> _offers;
        private ICasinoTables _tables;
        private IExpandableMachines _machines;
        private IDisposable _money;

        public UpgradeShop Shop { get; private set; }

        /// <summary>Host: kayda katılım (<c>state.upgrades</c>).</summary>
        public UpgradesSaveable Saveable { get; private set; }

        /// <summary>Oturum bağlarken verilen host bilgisi (FishNet'in <c>NetworkBehaviour.IsHost</c>'u yerine).</summary>
        public new bool IsHost { get; private set; }

        /// <summary>Kasa (ekrandaki temiz para için; istemcide host'un anlık görüntüsü).</summary>
        public Treasury Treasury { get; private set; }

        /// <summary>Ekranın açıldığı (biten) gün; kapalıyken 0. Herkeste.</summary>
        public int OpenDay => Shop != null ? Shop.OpenDay : _shopDay.Value;

        public bool IsShopOpen => OpenDay > 0;

        public event Action Changed;

        private void Awake()
        {
            _offers = _catalog != null ? _catalog.CreateOffers() : new List<UpgradeOffer>();
            _shopDay.OnChange += (_, __, ___) => Changed?.Invoke();
            _ownedList.OnChange += (_, next, __) =>
            {
                ParseOwned(next);
                Changed?.Invoke();
            };
        }

        /// <summary>Oturum başlarken. Tekrar çağrılırsa eski bağ kapanır.</summary>
        /// <param name="tables">Masalar (3. masa geliştirmesi açar). Host'ta gerekir.</param>
        public void Bind(EventBus bus, Treasury treasury, bool isHost, ICasinoTables tables)
        {
            Unbind();
            IsHost = isHost;
            Treasury = treasury;
            _tables = tables;
            if (bus != null)
            {
                _money = bus.Subscribe<MoneyChanged>(_ => Changed?.Invoke());
            }

            if (isHost && bus != null && treasury != null)
            {
                Shop = new UpgradeShop(_offers, bus, treasury, true, Apply);
                Shop.Changed += PushState;
                Saveable = new UpgradesSaveable(Shop);
                PushState();
            }

            if (_view != null)
            {
                _view.Bind(this);
            }
        }

        /// <summary>
        /// Host: makineler (yeni makine geliştirmesi ekler). <see cref="Bind"/>'dan sonra, kayıt yüklenmeden önce çağrılır;
        /// kayıttan devamda alınmış makine bununla yeniden kurulur.
        /// </summary>
        public void UseMachines(IExpandableMachines machines) => _machines = machines;

        public bool Owns(string upgradeId) =>
            upgradeId != null && (Shop != null ? Shop.Owns(upgradeId) : _ownedCache.Contains(upgradeId));

        /// <summary>Ekranda gösterilecekler (herkeste aynı): açılış günü gelmiş, alınmamış, katalog sırasıyla.</summary>
        public List<UpgradeOffer> GetVisibleOffers()
        {
            var result = new List<UpgradeOffer>();
            var day = OpenDay;
            if (day <= 0)
            {
                return result;
            }

            foreach (var offer in _offers)
            {
                if (offer.UnlockAfterDay <= day && !Owns(offer.Id))
                {
                    result.Add(offer);
                }
            }

            return result;
        }

        /// <summary>Host: ekrandaki "Satın al".</summary>
        public UpgradeBuyResult Buy(string upgradeId) =>
            Shop != null ? Shop.TryBuy(upgradeId) : UpgradeBuyResult.ShopClosed;

        private bool Apply(UpgradeOffer offer)
        {
            switch (offer.Effect)
            {
                case UpgradeEffect.CasinoTable:
                    return _tables != null && _tables.TryAddTable();
                case UpgradeEffect.LaundryMachine:
                    return _machines != null && _machines.TryAddMachine();
                default:
                    return true; // CCTV: monitör IUpgradeState'ten sorar.
            }
        }

        private void PushState()
        {
            if (Shop != null)
            {
                _ownedCache.Clear();
                _ownedCache.UnionWith(Shop.Owned);
            }

            if (IsServerInitialized && Shop != null)
            {
                _shopDay.Value = Shop.OpenDay;
                _ownedList.Value = string.Join(Separator.ToString(), Shop.Owned);
            }

            Changed?.Invoke();
        }

        private void ParseOwned(string list)
        {
            _ownedCache.Clear();
            if (string.IsNullOrEmpty(list))
            {
                return;
            }

            foreach (var id in list.Split(Separator))
            {
                if (id.Length > 0)
                {
                    _ownedCache.Add(id);
                }
            }
        }

        private void Unbind()
        {
            _money?.Dispose();
            _money = null;
            if (Shop != null)
            {
                Shop.Changed -= PushState;
                Shop.Dispose();
                Shop = null;
            }

            Saveable = null;
        }

        private void OnDestroy() => Unbind();
    }
}
