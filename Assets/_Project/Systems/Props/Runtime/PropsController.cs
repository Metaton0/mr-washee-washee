using System;
using System.Collections.Generic;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Props
{
    /// <summary>
    /// Kırılabilir eşyaları olay yoluna bağlar (host): kırılanı <see cref="PropBroken"/> olarak yayınlar, günün tamir hesabını
    /// tutar (<see cref="RepairBill"/>), yeni gün başında bütün eşyaları tamir eder. Karar vermez.
    /// </summary>
    public sealed class PropsController : MonoBehaviour
    {
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private EventBus _bus;

        /// <summary>Host'ta günün tamir hesabı; istemcide null.</summary>
        public RepairBill Bill { get; private set; }

        public void Bind(EventBus bus, bool isHost)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            Unbind();
            if (!isHost)
            {
                return;
            }

            _bus = bus;
            Bill = new RepairBill(bus);
            BreakableProp.BrokenOnServer += OnBroken;
            _subscriptions.Add(bus.Subscribe<DayStarted>(_ => RepairAll()));
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            BreakableProp.BrokenOnServer -= OnBroken;
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            Bill?.Dispose();
            Bill = null;
            _bus = null;
        }

        private void OnBroken(BreakableProp prop, Vector3 direction)
        {
            var definition = prop.Definition;
            var rules = definition.CreateRules();
            _bus?.Publish(new PropBroken(prop.ObjectId, rules.TypeId, rules.RepairCost, prop.transform.position));
            if (prop.TryGetBreaker(out var breaker))
            {
                _bus?.Publish(new PropBrokenBy(prop.ObjectId, breaker, rules.RepairCost));
            }
        }

        private static void RepairAll()
        {
            foreach (var prop in BreakableProp.All.ToArrayCopy())
            {
                if (prop.IsBroken)
                {
                    prop.Repair();
                }
            }
        }
    }

    internal static class ListCopy
    {
        public static T[] ToArrayCopy<T>(this IReadOnlyList<T> list)
        {
            var copy = new T[list.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = list[i];
            }

            return copy;
        }
    }
}
