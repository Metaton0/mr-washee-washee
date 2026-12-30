using System;
using System.Collections.Generic;

namespace MrWashee.Customers
{
    /// <summary>Makine ve koltuk yerlerini ayırır, bırakır ve kapasiteyi artırır. Düz C#.</summary>
    public sealed class SlotPool
    {
        private int[] _owners;

        public SlotPool(int count)
        {
            _owners = new int[Math.Max(0, count)];
            Clear();
        }

        internal void Expand(int count)
        {
            var previous = _owners.Length;
            if (count > previous)
            {
                Array.Resize(ref _owners, count);
                for (var i = previous; i < count; i++)
                {
                    _owners[i] = -1;
                }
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

        /// <summary>Şu an ayrılabilecek bir yer var mı?</summary>
        public bool HasFree(Func<int, bool> allowed = null)
        {
            for (var i = 0; i < _owners.Length; i++)
            {
                if (_owners[i] < 0 && (allowed == null || allowed(i)))
                {
                    return true;
                }
            }

            return false;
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

        /// <summary>Yeri biliniyorsa onu ayırır; doluysa ya da öyle bir yer yoksa <c>false</c>.</summary>
        public bool TryTake(int index, int customerId)
        {
            if (!IsFree(index))
            {
                return false;
            }

            _owners[index] = customerId;
            return true;
        }

        public bool IsFree(int index) => index >= 0 && index < _owners.Length && _owners[index] < 0;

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
