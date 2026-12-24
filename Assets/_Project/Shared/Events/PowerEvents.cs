namespace MrWashee.Shared
{
    /// <summary>
    /// Mekanın elektriği gitti ya da geldi (docs/30, öneri). Yayıncı: <c>Venue</c> (yalnızca host). Makineler durur, gazinodaki
    /// hileciler karanlıktan yararlanır, müşteriler söylenir.
    /// </summary>
    public readonly struct PowerChanged : IGameEvent
    {
        public bool IsOn { get; }

        public PowerChanged(bool isOn)
        {
            IsOn = isOn;
        }
    }
}
