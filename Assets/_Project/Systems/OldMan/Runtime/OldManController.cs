using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.OldMan
{
    /// <summary>
    /// Yaşlı adamı sahneye bağlar. Host'ta <see cref="OldManDirector"/>'ı kurar; ziyaret gelince
    /// <see cref="OldManNpc"/>'yi <see cref="_standSpot"/>'ta doğurur (ağ nesnesi), cümleleri ona yazar, ziyaret bitince kaldırır.
    /// Karar vermez.
    /// </summary>
    public sealed class OldManController : MonoBehaviour
    {
        [SerializeField] private OldManConfig _config;
        [SerializeField] private OldManNpc _prefab;
        [Tooltip("Yaşlı adamın durduğu yer (tezgah önü).")]
        [SerializeField] private Transform _standSpot;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private NetworkManager _manager;
        private OldManNpc _npc;
        private bool _npcNetworked;

        /// <summary>Host'ta yaşlı adam mantığı; istemcide null.</summary>
        public OldManDirector Director { get; private set; }

        /// <summary>Host'ta kayıt kaynağı (Save sistemine verilir); istemcide null.</summary>
        public OldManSaveable Saveable { get; private set; }

        /// <summary>Gün döngüsünün olay yoluna bağlar. Yalnızca host'ta mantık kurulur.</summary>
        /// <param name="isFact">Host: hikaye bilgisi doğru mu (<see cref="StoryFacts"/>).</param>
        public void Bind(EventBus bus, bool isHost, Func<string, bool> isFact = null)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            Unbind();
            if (!isHost || _config == null)
            {
                return;
            }

            Director = _config.CreateDirector(bus, isFact);
            Saveable = new OldManSaveable(Director);
            _subscriptions.Add(bus.Subscribe<OldManArrived>(_ => Spawn()));
            _subscriptions.Add(bus.Subscribe<OldManSpoke>(e => _npc?.SetLine(e.LineKey)));
            _subscriptions.Add(bus.Subscribe<OldManLeft>(_ => Despawn()));
        }

        private void Update() => Director?.Tick(Time.deltaTime);

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            Despawn();
            Director?.Dispose();
            Director = null;
            Saveable = null;
        }

        private void Spawn()
        {
            Despawn();
            if (_prefab == null)
            {
                return;
            }

            var spot = _standSpot != null ? _standSpot : transform;
            _npc = Instantiate(_prefab, spot.position, spot.rotation);
            _npc.Setup(actor => Director != null && Director.Talk(actor));

            _manager = _manager != null ? _manager : InstanceFinder.NetworkManager;
            _npcNetworked = _manager != null && _manager.IsServerStarted;
            if (_npcNetworked)
            {
                _manager.ServerManager.Spawn(_npc.gameObject);
            }
        }

        private void Despawn()
        {
            if (_npc == null)
            {
                return;
            }

            // IsSpawned ağ başlamadan sorgulanamaz (FishNet NRE); doğurduğumuzu kendimiz biliyoruz.
            if (_npcNetworked && _manager != null && _manager.IsServerStarted)
            {
                _manager.ServerManager.Despawn(_npc.gameObject);
            }
            else if (Application.isPlaying)
            {
                Destroy(_npc.gameObject);
            }
            else
            {
                DestroyImmediate(_npc.gameObject);
            }

            _npc = null;
            _npcNetworked = false;
        }
    }
}
