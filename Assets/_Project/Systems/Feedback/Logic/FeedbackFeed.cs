using System;
using System.Collections.Generic;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Feedback
{
    /// <summary>Gösterilecek tek bir şey.</summary>
    public readonly struct FeedbackSignal
    {
        public FeedbackSignal(FeedbackCue cue, FeedbackPlace place, int id = 0, int amount = 0, Vector3 point = default)
        {
            Cue = cue;
            Place = place;
            Id = id;
            Amount = amount;
            Point = point;
        }

        public FeedbackCue Cue { get; }
        public FeedbackPlace Place { get; }

        /// <summary>Müşteri / makine / oyuncu numarası.</summary>
        public int Id { get; }

        /// <summary>Para (₺); işaretli. Para değilse 0.</summary>
        public int Amount { get; }

        public Vector3 Point { get; }
    }

    /// <summary>
    /// Oyun olaylarını (<see cref="EventBus"/>) gösterilecek sinyallere çevirir. Yalnızca host'ta kurulur, oyun durumuna dokunmaz.
    /// Kısa sürede art arda gelen para hareketleri tek sinyalde toplanır.
    /// </summary>
    public sealed class FeedbackFeed : IDisposable
    {
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Action<FeedbackSignal> _show;
        private readonly HashSet<string> _silentMoney;
        private readonly float _mergeSeconds;
        private readonly int[] _pending = new int[3];
        private readonly float[] _wait = new float[3];

        /// <param name="silentMoney">Gösterilmeyen para kategorileri (kayıt yükleme, ağ eşitleme, geri alma).</param>
        public FeedbackFeed(EventBus bus, float mergeSeconds, IEnumerable<string> silentMoney, Action<FeedbackSignal> show)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            _show = show ?? throw new ArgumentNullException(nameof(show));
            _mergeSeconds = Math.Max(0f, mergeSeconds);
            _silentMoney = new HashSet<string>(silentMoney ?? Array.Empty<string>());

            On<CustomerArrived>(bus, _ => Show(FeedbackCue.CustomerEntered, FeedbackPlace.Door));
            On<MoneyChanged>(bus, OnMoney);
            On<LaunderLoadStarted>(bus, e => Show(FeedbackCue.MachineStarted, FeedbackPlace.Machine, e.MachineIndex));
            On<LaunderLoadFinished>(bus, e => Show(FeedbackCue.MachineDone, FeedbackPlace.Machine, e.MachineIndex));
            On<LaundryWashed>(bus, e => Show(FeedbackCue.MachineDone, FeedbackPlace.Machine, e.MachineIndex));
            On<MachineBroke>(bus, e => Show(FeedbackCue.MachineBroke, FeedbackPlace.Machine, e.MachineIndex));
            On<MachineRepaired>(bus, e => Show(FeedbackCue.MachineRepaired, FeedbackPlace.Machine, e.MachineIndex));
            On<PropBroken>(bus, e => _show(new FeedbackSignal(FeedbackCue.PropBroke, FeedbackPlace.Point, 0, 0, e.Position)));
            On<GangArrived>(bus, _ => Show(FeedbackCue.GangArrived, FeedbackPlace.Door));
            On<GangFightStarted>(bus, _ => Show(FeedbackCue.FightStarted, FeedbackPlace.Counter));
            On<PlayerKnockedDown>(bus, e => Show(FeedbackCue.PlayerDown, FeedbackPlace.Player, e.Player.Value));
            On<DayStarted>(bus, _ => Show(FeedbackCue.DayOpened, FeedbackPlace.Door));
            On<DayEnded>(bus, _ => Show(FeedbackCue.DayClosed, FeedbackPlace.Door));
            On<DayEndAsked>(bus, _ => Show(FeedbackCue.DayEndAsked, FeedbackPlace.Counter));
            On<CheaterCaught>(bus, e => Show(FeedbackCue.CheaterCaught, FeedbackPlace.Customer, e.CustomerId));
            On<DrinkServed>(bus, e => Show(FeedbackCue.DrinkServed, FeedbackPlace.Customer, e.CustomerId));
            On<DayEventTriggered>(bus, e =>
            {
                if (e.EventId == RandomEventIds.Wedding)
                {
                    Show(FeedbackCue.WeddingArrived, FeedbackPlace.Door);
                }
                else if (e.EventId == RandomEventIds.Celebrity)
                {
                    Show(FeedbackCue.CelebrityArrived, FeedbackPlace.Door);
                }
            });
            On<CatPetted>(bus, _ => Show(FeedbackCue.CatPurred, FeedbackPlace.Cat));
        }

        /// <summary>Bekleyen para toplamlarını zamanı gelince gösterir.</summary>
        public void Tick(float deltaSeconds)
        {
            for (var i = 0; i < _pending.Length; i++)
            {
                if (_pending[i] == 0)
                {
                    continue;
                }

                _wait[i] -= deltaSeconds;
                if (_wait[i] > 0f)
                {
                    continue;
                }

                var amount = _pending[i];
                _pending[i] = 0;
                switch (i)
                {
                    case 0:
                        Show(FeedbackCue.CleanIncome, FeedbackPlace.Counter, 0, amount);
                        break;
                    case 1:
                        Show(FeedbackCue.DirtyIncome, FeedbackPlace.CashPile, 0, amount);
                        break;
                    default:
                        Show(FeedbackCue.MoneyLost, FeedbackPlace.Counter, 0, amount);
                        break;
                }
            }
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnMoney(MoneyChanged e)
        {
            if (e.Delta == 0 || _silentMoney.Contains(e.Category ?? string.Empty))
            {
                return;
            }

            var slot = e.Delta < 0 ? 2 : e.Kind == MoneyKind.Clean ? 0 : 1;
            if (_pending[slot] == 0)
            {
                _wait[slot] = _mergeSeconds;
            }

            _pending[slot] += e.Delta;
        }

        private void Show(FeedbackCue cue, FeedbackPlace place, int id = 0, int amount = 0) => _show(new FeedbackSignal(cue, place, id, amount));

        private void On<T>(EventBus bus, Action<T> handler) where T : IGameEvent => _subscriptions.Add(bus.Subscribe(handler));
    }
}
