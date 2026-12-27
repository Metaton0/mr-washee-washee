namespace MrWashee.Player
{
    /// <summary>Tuşun ne işe yaradığı belli oldu mu.</summary>
    public enum PressKind
    {
        None = 0,

        /// <summary>Basıp hemen bıraktı.</summary>
        Tap = 1,

        /// <summary>Basılı tuttu.</summary>
        Hold = 2
    }

    /// <summary>
    /// Aynı tuşun kısa ve uzun basışını ayırır (docs/21: pakette E = aç, basılı tut = taşı). Düz C#, test edilir.
    /// </summary>
    public sealed class TapOrHold
    {
        private float _pressedAt;

        /// <summary>Basıldı, kısa mı uzun mu henüz belli değil.</summary>
        public bool IsPending { get; private set; }

        public void Press(float now)
        {
            _pressedAt = now;
            IsPending = true;
        }

        public void Cancel() => IsPending = false;

        /// <summary>Her karede: sonuç belli olduğu karede bir kez döner.</summary>
        /// <param name="down">Tuş hâlâ basılı mı.</param>
        public PressKind Tick(bool down, float now, float holdSeconds)
        {
            if (!IsPending)
            {
                return PressKind.None;
            }

            if (now - _pressedAt >= holdSeconds)
            {
                IsPending = false;
                return down ? PressKind.Hold : PressKind.Tap;
            }

            if (down)
            {
                return PressKind.None;
            }

            IsPending = false;
            return PressKind.Tap;
        }
    }
}
