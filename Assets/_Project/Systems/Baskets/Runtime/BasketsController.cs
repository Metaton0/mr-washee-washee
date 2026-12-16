using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Baskets
{
    /// <summary>
    /// Sepetleri oturuma bağlar: host'ta <see cref="BasketCounter"/>'ı kurar ve zamanı ilerletir; gelen sepet için
    /// tezgaha greybox sepet koyar, açılınca içeriğe göre renklendirir, gün sonunda kaldırır.
    /// Oyun oturumu kurulunca <see cref="Bind"/> çağrılır. Sepet host'ta ağ nesnesi olarak doğar; istemciler durumunu
    /// <see cref="BasketInteractable"/>'ın SyncVar'larından görür.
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
        private readonly HashSet<int> _networked = new HashSet<int>();
        private NetworkManager _manager;

        public BasketCounter Counter { get; private set; }

        public void Bind(EventBus bus, Treasury treasury, bool isHost, RunSeed seed, int basketsDeliveredBefore = 0)
        {
            Unbind();
            if (!isHost)
            {
                // İstemci sepetleri ağdan görür; mantık ve doğurma yalnızca host'ta.
                return;
            }

            Counter = _config.CreateCounter(bus, treasury, seed, basketsDeliveredBefore);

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

            _manager = _manager != null ? _manager : InstanceFinder.NetworkManager;
            if (_manager != null && _manager.IsServerStarted)
            {
                _manager.ServerManager.Spawn(view.gameObject);
                _networked.Add(e.BasketId);
            }
        }

        private BasketInteractable Find(int basketId) => _views.TryGetValue(basketId, out var view) ? view : null;

        private void ClearViews()
        {
            foreach (var pair in _views)
            {
                var view = pair.Value;
                if (view == null)
                {
                    continue;
                }

                // NetworkBehaviour.IsSpawned ağ başlamadan NRE verir; doğurduğumuzu kendimiz biliyoruz.
                if (_networked.Contains(pair.Key) && _manager != null && _manager.IsServerStarted)
                {
                    _manager.ServerManager.Despawn(view.gameObject);
                }
                else if (Application.isPlaying)
                {
                    Destroy(view.gameObject);
                }
                else
                {
                    DestroyImmediate(view.gameObject);
                }
            }

            _views.Clear();
            _networked.Clear();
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
