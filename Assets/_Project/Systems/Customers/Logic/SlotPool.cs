using System;
using System.Collections.Generic;

namespace MrWashee.Customers
{
    /// <summary>Sabit sayıda yer (makine, koltuk): boş olanı ver, bırak. Düz C#.</summary>
    public sealed class SlotPool
    {
        private readonly int[] _owners;

        public SlotPool(int count)
        {
            _owners = new int[Math.Max(0, count)];
            for (var i = 0; i < _owners.Length; i++)
            {
                _owners[i] = -1;
            }
        }

        public int Count => _owners.Length;

        public int FreeCount
        {
            get
            {
                var free = 0;
                foreach (var owner in _owners)
                {
                    if (owner < 0)
                    {
                        free++;
                    }
                }

                return free;
            }
        }

        /// <summary>İlk boş yeri ayır; yoksa -1.</summary>
        /// <param name="allowed">Varsa yalnızca bunun izin verdiği yerler (ör. bozuk olmayan makineler).</param>
        public int Reserve(int customerId, Func<int, bool> allowed = null)
        {
            for (var i = 0; i < _owners.Length; i++)
            {
                if (_owners[i] < 0 && (allowed == null || allowed(i)))
                {
                    _owners[i] = customerId;
                    return i;
                }
            }

            return -1;
        }

        public void Release(int index)
        {
            if (index >= 0 && index < _owners.Length)
            {
                _owners[index] = -1;
            }
        }

        public void Clear()
        {
            for (var i = 0; i < _owners.Length; i++)
            {
                _owners[i] = -1;
            }
        }

        public IEnumerable<int> Owners => _owners;
    }
}
