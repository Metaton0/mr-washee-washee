using System;
using FishNet.Object;
using MrWashee.Customers;
using MrWashee.Machines;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Feedback
{
    /// <summary>
    /// Host'ta olayları dinler, yerini bulur ve herkese yollar; her makine sesi, parçacığı ve yazıyı kendisi gösterir
    /// (<see cref="FeedbackView"/>). Oyun durumuna dokunmaz.
    /// </summary>
    public sealed class FeedbackController : NetworkBehaviour
    {
        [SerializeField] private FeedbackConfig _config;
        [SerializeField] private FeedbackView _view;

        [Header("Yerler")]
        [SerializeField] private Transform _counter;
        [SerializeField] private Transform _door;
        [SerializeField] private Transform _cashPile;

        private FeedbackFeed _feed;

        /// <summary>Oturum kurulunca çağrılır; olayları yalnızca host bilir.</summary>
        public void Bind(EventBus bus, bool isHost, System.Collections.Generic.IEnumerable<string> silentMoney)
        {
            _feed?.Dispose();
            _feed = isHost ? new FeedbackFeed(bus, _config.MergeSeconds, silentMoney, Send) : null;
        }

        private void Update() => _feed?.Tick(Time.deltaTime);

        private void OnDestroy() => _feed?.Dispose();

        private void Send(FeedbackSignal signal)
        {
            if (IsServerInitialized && TryFind(signal, out var position))
            {
                RpcShow((byte)signal.Cue, position, signal.Amount);
            }
        }

        [ObserversRpc]
        private void RpcShow(byte cue, Vector3 position, int amount) => _view.Show((FeedbackCue)cue, position, amount);

        private bool TryFind(FeedbackSignal signal, out Vector3 position)
        {
            position = default;
            switch (signal.Place)
            {
                case FeedbackPlace.Counter:
                    position = _counter.position;
                    return true;
                case FeedbackPlace.Door:
                    position = _door.position;
                    return true;
                case FeedbackPlace.CashPile:
                    position = _cashPile.position;
                    return true;
                case FeedbackPlace.Point:
                    position = signal.Point;
                    return true;
                case FeedbackPlace.Machine:
                    return Find<LaundryMachineInteractable>(m => m.MachineIndex == signal.Id, out position);
                case FeedbackPlace.Customer:
                    return Find<CustomerAgent>(c => c.CustomerId == signal.Id, out position);
                case FeedbackPlace.Player:
                    return Find<PlayerAvatar>(p => p.Id.Value == signal.Id, out position);
                case FeedbackPlace.Cat:
                    return Find<MrWashee.Venue.CatController>(_ => true, out position);
                default:
                    return false;
            }
        }

        private static bool Find<T>(Predicate<T> match, out Vector3 position) where T : Component
        {
            foreach (var item in FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                if (match(item))
                {
                    position = item.transform.position;
                    return true;
                }
            }

            position = default;
            return false;
        }

#if UNITY_EDITOR
        public void EditorSetup(FeedbackConfig config, FeedbackView view, Transform counter, Transform door, Transform cashPile)
        {
            _config = config;
            _view = view;
            _counter = counter;
            _door = door;
            _cashPile = cashPile;
        }
#endif
    }
}
