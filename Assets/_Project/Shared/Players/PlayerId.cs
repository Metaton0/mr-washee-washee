using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Bir oyuncunun oturum içindeki kimliği. Değeri ağ katmanı (<c>Networking</c>) verir;
    /// diğer sistemler yalnızca karşılaştırır ve saklar, anlamını bilmez.
    /// </summary>
    public readonly struct PlayerId : IEquatable<PlayerId>
    {
        public int Value { get; }

        public PlayerId(int value)
        {
            Value = value;
        }

        public bool Equals(PlayerId other) => Value == other.Value;

        public override bool Equals(object obj) => obj is PlayerId other && Equals(other);

        public override int GetHashCode() => Value;

        public override string ToString() => Value.ToString();
    }
}
