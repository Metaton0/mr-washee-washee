using System;
using System.Collections.Generic;

namespace MrWashee.Props
{
    /// <summary>
    /// Aynı anda en fazla <see cref="Capacity"/> enkaz parçası (docs/13: ~40). Yenisi gelince en eskiler çıkar.
    /// Düz C#, her makinede yerel.
    /// </summary>
    public sealed class DebrisQueue<T> where T : class
    {
        private readonly LinkedList<T> _items = new LinkedList<T>();

        public DebrisQueue(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Kapasite en az 1 olmalı.");
            }

            Capacity = capacity;
        }

        public int Capacity { get; }

        public int Count => _items.Count;

        /// <summary>Yeni parçayı ekler; sınır aşılırsa çıkarılması gereken en eski parçaları döner.</summary>
        public IReadOnlyList<T> Add(T item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            _items.AddLast(item);
            var evicted = new List<T>();
            while (_items.Count > Capacity)
            {
                evicted.Add(_items.First.Value);
                _items.RemoveFirst();
            }

            return evicted;
        }

        /// <summary>Süresi dolan parça kendini çıkarır.</summary>
        public bool Remove(T item) => item != null && _items.Remove(item);

        public void Clear() => _items.Clear();
    }
}
