using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Kasadaki bir bakiye değişti. <see cref="Delta"/> gelirde pozitif, giderde negatiftir.
    /// Yayıncı: <c>Economy</c> (yalnızca host değiştirir, istemciler bu olayı senkronla alır). Para tutarları
    /// tam sayı ₺'dir. <see cref="Category"/> gün sonu hesabı için kalem kimliğidir (ör. <c>table_income</c>).
    /// </summary>
    public readonly struct MoneyChanged : IGameEvent
    {
        public MoneyKind Kind { get; }

        public int Delta { get; }

        public string Category { get; }

        /// <summary>Değişimden sonraki temiz bakiye.</summary>
        public int CleanBalance { get; }

        /// <summary>Değişimden sonraki kirli bakiye.</summary>
        public int DirtyBalance { get; }

        /// <exception cref="ArgumentException"><paramref name="category"/> boşsa.</exception>
        public MoneyChanged(MoneyKind kind, int delta, string category, int cleanBalance, int dirtyBalance)
        {
            if (string.IsNullOrEmpty(category))
            {
                throw new ArgumentException("Kalem kimliği boş olamaz.", nameof(category));
            }

            Kind = kind;
            Delta = delta;
            Category = category;
            CleanBalance = cleanBalance;
            DirtyBalance = dirtyBalance;
        }
    }
}
