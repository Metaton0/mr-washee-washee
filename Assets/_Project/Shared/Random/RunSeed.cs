using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Bir oyunun (run) tohumu. Aynı tohum aynı oyunu üretir; her sistem kendi sabit
    /// <c>systemId</c>'siyle ondan bağımsız bir alt-tohum ve <see cref="System.Random"/> alır.
    /// Tohum kayıtta düz <c>int</c> olarak durur (bkz. docs/19-kayit.md).
    /// </summary>
    public readonly struct RunSeed : IEquatable<RunSeed>
    {
        private const uint FnvOffsetBasis = 2166136261u;
        private const uint FnvPrime = 16777619u;

        /// <summary>Kayda yazılan ham tohum değeri.</summary>
        public int Value { get; }

        /// <summary>Var olan bir tohumdan kurar (kayıttan okurken ya da tekrar üretirken).</summary>
        public RunSeed(int value)
        {
            Value = value;
        }

        /// <summary>
        /// Yeni oyun için tohum üretir. <paramref name="entropy"/> verilmezse sistem rastgeleliği
        /// kullanılır; testler sabit bir değer verir.
        /// </summary>
        public static RunSeed CreateNew(Func<int> entropy = null)
        {
            var value = entropy != null ? entropy() : Guid.NewGuid().GetHashCode();
            return new RunSeed(value);
        }

        /// <summary>
        /// Sistem için kararlı alt-tohum. <c>string.GetHashCode</c> oturumlar arası değiştiği için
        /// kullanılmaz; sabit bir FNV-1a karması kullanılır. <paramref name="systemId"/> sabit metin id'dir
        /// (liste sırası ya da GUID değil).
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="systemId"/> boş ya da null ise.</exception>
        public int Derive(string systemId)
        {
            if (string.IsNullOrEmpty(systemId))
            {
                throw new ArgumentException("systemId boş olamaz.", nameof(systemId));
            }

            unchecked
            {
                var hash = FnvOffsetBasis;
                var seed = (uint)Value;
                for (var shift = 0; shift < 32; shift += 8)
                {
                    hash = (hash ^ ((seed >> shift) & 0xFFu)) * FnvPrime;
                }

                foreach (var character in systemId)
                {
                    hash = (hash ^ (character & 0xFFu)) * FnvPrime;
                    hash = (hash ^ ((uint)character >> 8)) * FnvPrime;
                }

                return (int)hash;
            }
        }

        /// <summary>
        /// Sistem için alt-tohumlu yeni bir <see cref="System.Random"/>. Aynı <paramref name="systemId"/>
        /// ile her çağrı aynı diziyi baştan başlatır; diziyi sistem kendi içinde tek örnekle tüketmelidir.
        /// </summary>
        public Random CreateRandom(string systemId)
        {
            return new Random(Derive(systemId));
        }

        public bool Equals(RunSeed other) => Value == other.Value;

        public override bool Equals(object obj) => obj is RunSeed other && Equals(other);

        public override int GetHashCode() => Value;

        public override string ToString() => Value.ToString();
    }
}
