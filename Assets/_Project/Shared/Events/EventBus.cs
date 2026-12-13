using System;
using System.Collections.Generic;

namespace MrWashee.Shared
{
    /// <summary>
    /// Tip güvenli, tek iş parçacıklı (ana thread) olay yayınlama/dinleme mekanizması.
    /// Statik değildir: her oyun/test kendi örneğini kullanır, böylece mantık Unity açılmadan test edilir.
    /// Oyun durumunu değiştiren olayları yalnızca host yayınlar; ağ üzerinden taşıma bu sınıfın işi değildir.
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        /// <summary>
        /// <typeparamref name="T"/> olayını dinlemeye başlar. Dönen nesne <see cref="IDisposable.Dispose"/>
        /// edilince dinleme biter; birden fazla çağrı zararsızdır.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="handler"/> boşsa.</exception>
        public IDisposable Subscribe<T>(Action<T> handler) where T : IGameEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var type = typeof(T);
            if (!_handlers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>();
                _handlers[type] = list;
            }

            list.Add(handler);
            return new Subscription(this, type, handler);
        }

        /// <summary>
        /// Olayı o an kayıtlı dinleyicilere, kayıt sırasıyla iletir. Dağıtım sırasında yapılan
        /// abonelik değişiklikleri bu yayını etkilemez, sonrakini etkiler. Dinleyici hata fırlatırsa
        /// hata yutulmaz, yayıncıya ulaşır.
        /// </summary>
        public void Publish<T>(T gameEvent) where T : IGameEvent
        {
            if (!_handlers.TryGetValue(typeof(T), out var list) || list.Count == 0)
            {
                return;
            }

            var snapshot = list.ToArray();
            foreach (var handler in snapshot)
            {
                ((Action<T>)handler)(gameEvent);
            }
        }

        private void Unsubscribe(Type type, Delegate handler)
        {
            if (_handlers.TryGetValue(type, out var list))
            {
                list.Remove(handler);
            }
        }

        private sealed class Subscription : IDisposable
        {
            private EventBus _bus;
            private readonly Type _type;
            private readonly Delegate _handler;

            public Subscription(EventBus bus, Type type, Delegate handler)
            {
                _bus = bus;
                _type = type;
                _handler = handler;
            }

            public void Dispose()
            {
                if (_bus == null)
                {
                    return;
                }

                _bus.Unsubscribe(_type, _handler);
                _bus = null;
            }
        }
    }
}
