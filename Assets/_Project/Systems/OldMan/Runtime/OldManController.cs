using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.OldMan
{
    /// <summary>
    /// Yaşlı adamı sahneye bağlar. Host'ta <see cref="OldManDirector"/>'ı kurar; ziyaret gelince <see cref="OldManNpc"/>'yi
    /// sokakta doğurur (ağ nesnesi), kapıdan <see cref="_standSpot"/>'a yürütür, cümleleri ona yazar, ziyaret bitince
    /// kapıdan çıkarıp kaldırır. Karar vermez.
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
        private Func<Pose?> _door;

        /// <summary>Host'ta yaşlı adam mantığı; istemcide null.</summary>
        public OldManDirector Director { get; private set; }

        /// <summary>Host'ta kayıt kaynağı (Save sistemine verilir); istemcide null.</summary>
        public OldManSaveable Saveable { get; private set; }

        /// <summary>Host: anahtarı veren yaşlı adam gidene kadar gün bekler. Adam sahnede yoksa beklenmez.</summary>
        public bool HoldsOpening => _npc != null && Director != null && Director.HoldsOpening;

        /// <summary>Host: giriş kapısı (ileri yönü içeri bakar). Bilinmiyorsa yaşlı adam doğrudan yerinde belirir.</summary>
        public void UseDoor(Func<Pose?> door) => _door = door;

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
            _subscriptions.Add(bus.Subscribe<KeysHandedOver>(HandOver));
            _subscriptions.Add(bus.Subscribe<OldManLeft>(_ => WalkOut()));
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

        /// <summary>Kapının dışında, sokakta belirdiği ve kaybolduğu yer; kapı bilinmiyorsa <c>null</c>.</summary>
        private Pose? Street()
        {
            var door = _door?.Invoke();
            if (door == null)
            {
                return null;
            }

            var inward = Vector3.ProjectOnPlane(door.Value.forward, Vector3.up).normalized;
            return new Pose(door.Value.position - inward * _config.StreetDistance, Quaternion.LookRotation(inward));
        }

        /// <summary>Anahtarı, konuşmayı bitiren oyuncuya elini uzatarak verir. Gün kapanırken bırakılan anahtarda kimse yoktur.</summary>
        private void HandOver(KeysHandedOver keys)
        {
            if (_npc == null || !keys.FromConversation)
            {
                return;
            }

            foreach (var avatar in FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
            {
                if (avatar.Id.Value == keys.Receiver.Value)
                {
                    _npc.HandOver(avatar.transform.position);
                    return;
                }
            }
        }

        private void WalkOut()
        {
            if (_npc != null)
            {
                _npc.WalkOut(Street()?.position, Despawn);
            }
        }

        private void Spawn()
        {
            if (_prefab == null)
            {
                return;
            }

            var spot = _standSpot != null ? _standSpot : transform;
            var stand = new Pose(spot.position, spot.rotation);
            if (_npc != null)
            {
                _npc.WalkIn(stand); // Çıkarken yeni ziyaret başladı: kapıdan geri döner.
                return;
            }

            var from = Street() ?? stand;
            _npc = Instantiate(_prefab, from.position, from.rotation);
            _npc.Setup(actor => Director != null && Director.Talk(actor), _config);

            _manager = _manager != null ? _manager : InstanceFinder.NetworkManager;
            _npcNetworked = _manager != null && _manager.IsServerStarted;
            if (_npcNetworked)
            {
                _manager.ServerManager.Spawn(_npc.gameObject);
            }

            _npc.WalkIn(stand);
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
            Director?.ReportGone();
        }
    }
}
