using System;

namespace MrWashee.Entry
{
    /// <summary>Tezgahtaki müşterinin söylediği cümle: cümle anahtarı + içindeki kelimenin anahtarı.</summary>
    public readonly struct CustomerLine : IEquatable<CustomerLine>
    {
        public static readonly CustomerLine Empty = default;

        public CustomerLine(int customerId, string typeId, string lineKey, string wordKey, bool saysPassword)
        {
            CustomerId = customerId;
            TypeId = typeId;
            LineKey = lineKey;
            WordKey = wordKey ?? string.Empty;
            SaysPassword = saysPassword;
        }

        public int CustomerId { get; }

        public string TypeId { get; }

        /// <summary><c>Customers</c> tablosundaki cümle; boşsa tezgahta kimse konuşmuyor.</summary>
        public string LineKey { get; }

        /// <summary>Cümledeki kelime (<c>Customers</c> tablosu); kelime yoksa boş.</summary>
        public string WordKey { get; }

        public bool SaysPassword { get; }

        public bool IsEmpty => string.IsNullOrEmpty(LineKey);

        public bool Equals(CustomerLine other) =>
            CustomerId == other.CustomerId && string.Equals(TypeId, other.TypeId, StringComparison.Ordinal) &&
            string.Equals(LineKey, other.LineKey, StringComparison.Ordinal) &&
            string.Equals(WordKey, other.WordKey, StringComparison.Ordinal) && SaysPassword == other.SaysPassword;

        public override bool Equals(object obj) => obj is CustomerLine other && Equals(other);

        public override int GetHashCode() => CustomerId;
    }
}
