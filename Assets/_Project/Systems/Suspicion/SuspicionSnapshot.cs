namespace MrWashee.Suspicion
{
    /// <summary>Şüphenin değişmez kopyası; host'tan istemcilere gider.</summary>
    public readonly struct SuspicionSnapshot
    {
        public SuspicionSnapshot(float value, float excess, int currentDay)
        {
            Value = value;
            Excess = excess;
            CurrentDay = currentDay;
        }

        public float Value { get; }

        public float Excess { get; }

        /// <summary>Host'un bildiği gün (0: henüz gün başlamadı).</summary>
        public int CurrentDay { get; }
    }
}
