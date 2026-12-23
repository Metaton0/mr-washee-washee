using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Upgrades
{
    /// <summary>Satın alma denemesinin sonucu.</summary>
    public enum UpgradeBuyResult
    {
        Bought = 0,

        /// <summary>Geliştirme ekranı kapalı (yalnızca gün sonu hesabından sonra, yeni gün başlayana kadar açık).</summary>
        ShopClosed = 1,

        /// <summary>Katalogda yok.</summary>
        Unknown = 2,

        AlreadyOwned = 3,

        /// <summary>Henüz satışa çıkmadı (açılış günü gelmedi).</summary>
        Locked = 4,

        /// <summary>Temiz para yetmiyor (geliştirmeler yalnızca temiz parayla, docs/07 karar).</summary>
        NotEnoughCleanMoney = 5,

        /// <summary>Etki uygulanamadı (ör. masa sınırı); para alınmadı.</summary>
        CannotApply = 6,

        /// <summary>Geliştirmenin durduğu oda henüz açılmadı (küçük başlangıç, #155); para alınmadı.</summary>
        RoomRequired = 7,
    }

    /// <summary>
    /// Geliştirme ekranının mantığı, düz C# (docs/03 adım 5, docs/10 "Geliştirmeler", docs/21). Host gün sonu
    /// hesabını onaylayınca (<see cref="DayReportConfirmed"/>) açılır, yeni gün başlayınca (<see cref="DayStarted"/>)
    /// kapanır. Satışta: açılış günü gelmiş ve alınmamış geliştirmeler. Satın alma yalnızca host'ta, temiz parayla
    /// (<see cref="MoneyCategories.Upgrade"/>). Alınanlar kayda yazılır (<see cref="UpgradesSaveable"/>).
    /// </summary>
    public sealed class UpgradeShop : IDisposable
    {
        private readonly List<UpgradeOffer> _catalog;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly Func<UpgradeOffer, bool> _apply;
        private readonly Func<string, bool> _isRoomOpen;
        private readonly HashSet<string> _owned = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _ownedOrder = new List<string>();
        private readonly IDisposable[] _subscriptions;

        /// <param name="apply">Etkiyi uygular (ör. masa açar); uygulanamazsa <c>false</c> döner, para alınmaz.
        /// <c>null</c>: her etki uygulanmış sayılır.</param>
        /// <param name="isRoomOpen">Oda açık mı (build modu, #155); <c>null</c>: her oda açık sayılır. Kayıttan devamda
        /// (<see cref="Restore"/>) sorulmaz.</param>
        public UpgradeShop(IEnumerable<UpgradeOffer> catalog, EventBus bus, Treasury treasury, bool isAuthority,
            Func<UpgradeOffer, bool> apply = null, Func<string, bool> isRoomOpen = null)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _apply = apply;
            _isRoomOpen = isRoomOpen;
            IsAuthority = isAuthority;
            _catalog = new List<UpgradeOffer>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var offer in catalog)
            {
                if (offer != null && ids.Add(offer.Id))
                {
                    _catalog.Add(offer);
                }
            }

            _subscriptions = isAuthority
                ? new[]
                {
                    bus.Subscribe<DayReportConfirmed>(e => SetOpenDay(e.DayNumber)),
                    bus.Subscribe<DayStarted>(_ => SetOpenDay(0)),
                }
                : Array.Empty<IDisposable>();
        }

        public bool IsAuthority { get; }

        /// <summary>Ekranın açıldığı (biten) gün; kapalıyken 0.</summary>
        public int OpenDay { get; private set; }

        public bool IsOpen => OpenDay > 0;

        public IReadOnlyList<UpgradeOffer> Catalog => _catalog;

        /// <summary>Alınanlar, alınma sırasıyla.</summary>
        public IReadOnlyList<string> Owned => _ownedOrder;

        /// <summary>Ekran açıldı/kapandı ya da alınanlar değişti.</summary>
        public event Action Changed;

        /// <summary>Kayıttan geri konan id'ler (<see cref="Restore"/>; yeni alınanlar değil). Dekor bunlarla yerleşmiş sayılır.</summary>
        public event Action<IReadOnlyList<string>> Restored;

        public bool Owns(string id) => id != null && _owned.Contains(id);

        public bool TryGetOffer(string id, out UpgradeOffer offer)
        {
            offer = _catalog.Find(o => string.Equals(o.Id, id, StringComparison.Ordinal));
            return offer != null;
        }

        /// <summary>Şu an satışta olanlar (ekran açıkken): açılış günü gelmiş ve alınmamış, katalog sırasıyla.</summary>
        public List<UpgradeOffer> GetOffers()
        {
            var result = new List<UpgradeOffer>();
            if (!IsOpen)
            {
                return result;
            }

            foreach (var offer in _catalog)
            {
                if (offer.UnlockAfterDay <= OpenDay && !_owned.Contains(offer.Id))
                {
                    result.Add(offer);
                }
            }

            return result;
        }

        /// <summary>Host: geliştirmeyi temiz parayla alır ve etkisini uygular.</summary>
        public UpgradeBuyResult TryBuy(string id)
        {
            if (!IsAuthority)
            {
                throw new InvalidOperationException("Geliştirmeyi yalnızca host alır.");
            }

            if (!IsOpen)
            {
                return UpgradeBuyResult.ShopClosed;
            }

            if (!TryGetOffer(id, out var offer))
            {
                return UpgradeBuyResult.Unknown;
            }

            if (_owned.Contains(offer.Id))
            {
                return UpgradeBuyResult.AlreadyOwned;
            }

            if (offer.UnlockAfterDay > OpenDay)
            {
                return UpgradeBuyResult.Locked;
            }

            if (!string.IsNullOrEmpty(offer.RequiresRoom) && _isRoomOpen != null && !_isRoomOpen(offer.RequiresRoom))
            {
                return UpgradeBuyResult.RoomRequired;
            }

            if (_treasury.CleanBalance < offer.Price)
            {
                return UpgradeBuyResult.NotEnoughCleanMoney;
            }

            if (_apply != null && !_apply(offer))
            {
                return UpgradeBuyResult.CannotApply;
            }

            if (offer.Price > 0 && !_treasury.TrySpendClean(offer.Price, MoneyCategories.Upgrade))
            {
                return UpgradeBuyResult.NotEnoughCleanMoney;
            }

            AddOwned(offer.Id);
            _bus.Publish(new UpgradePurchased(offer.Id, offer.Price));
            Changed?.Invoke();
            return UpgradeBuyResult.Bought;
        }

        /// <summary>
        /// Host, kayıttan devam: alınmış geliştirmeleri geri koyar ve etkilerini uygular (para alınmaz). Katalogda
        /// olmayan id de alınmış sayılır ve kayıtta korunur (ileriki sürümün geliştirmesi kaybolmasın).
        /// </summary>
        public void Restore(IEnumerable<string> ids)
        {
            if (ids == null)
            {
                return;
            }

            var changed = false;
            var restored = new List<string>();
            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id) || _owned.Contains(id))
                {
                    continue;
                }

                AddOwned(id);
                restored.Add(id);
                changed = true;
                if (_apply != null && TryGetOffer(id, out var offer))
                {
                    _apply(offer);
                }
            }

            if (changed)
            {
                Restored?.Invoke(restored);
                Changed?.Invoke();
            }
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }
        }

        private void AddOwned(string id)
        {
            _owned.Add(id);
            _ownedOrder.Add(id);
        }

        private void SetOpenDay(int day)
        {
            if (OpenDay == day)
            {
                return;
            }

            OpenDay = day;
            _bus.Publish(new UpgradeShopChanged(day));
            Changed?.Invoke();
        }
    }
}
