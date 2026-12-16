using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Baskets
{
    /// <summary>
    /// Sepetleri oturuma bağlar: host'ta <see cref="BasketCounter"/>'ı kurar ve zamanı ilerletir; gelen sepet için
    /// tezgaha greybox sepet koyar, açılınca içeriğe göre renklendirir, gün sonunda kaldırır.
    /// Oyun oturumu kurulunca <see cref="Bind"/> çağrılır. Ağ senkronu ayrı görevde.
    /// </summary>
    public sealed class BasketsController : MonoBehaviour
    {
        [SerializeField] private BasketConfig _config;

        [Tooltip("Tezgahta sepetin konacağı yer (Venue'daki CounterCustomer yakını).")]
        [SerializeField] private Transform _counterSpot;

        [Tooltip("Tezgaha konan sepet (BasketInteractable taşır).")]
        [SerializeField] private BasketInteractable _basketPrefab;

        [Tooltip("Aynı anda birden fazla sepet varsa aralarındaki mesafe (m).")]
        [SerializeField] private Vector3 _stackOffset = new Vector3(0.6f, 0f, 0f);

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Dictionary<int, BasketInteractable> _views = new Dictionary<int, BasketInteractable>();

        public BasketCounter Counter { get; private set; }

        public void Bind(EventBus bus, Treasury treasury, bool isHost, RunSeed seed, int basketsDeliveredBefore = 0)
        {
            Unbind();
            if (isHost)
            {
                Counter = _config.CreateCounter(bus, treasury, seed, basketsDeliveredBefore);
            }

            _subscriptions.Add(bus.Subscribe<BasketDelivered>(OnDelivered));
            _subscriptions.Add(bus.Subscribe<BasketOpeningStarted>(e => Find(e.BasketId)?.ShowOpening(e.DurationSeconds)));
            _subscriptions.Add(bus.Subscribe<BasketOpened>(e => Find(e.BasketId)?.ShowContent(e.Content)));
            _subscriptions.Add(bus.Subscribe<DayEnded>(_ => ClearViews()));
        }

        private void Update() => Counter?.Tick(Time.deltaTime);

        private void OnDelivered(BasketDelivered e)
        {
            if (_basketPrefab == null || _counterSpot == null)
            {
                return;
            }

            var position = _counterSpot.position + (_counterSpot.rotation * (_stackOffset * _views.Count));
            var view = Instantiate(_basketPrefab, position, _counterSpot.rotation);
            view.Setup(this, e.BasketId);
            _views[e.BasketId] = view;
        }

        private BasketInteractable Find(int basketId) => _views.TryGetValue(basketId, out var view) ? view : null;

        private void ClearViews()
        {
            foreach (var view in _views.Values)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            _views.Clear();
        }

        private void Unbind()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            Counter?.Dispose();
            Counter = null;
            ClearViews();
        }

        private void OnDestroy() => Unbind();
    }
}
