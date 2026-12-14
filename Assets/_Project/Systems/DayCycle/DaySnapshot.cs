namespace MrWashee.DayCycle
{
    /// <summary>Günün değişmez kopyası: host'tan istemcilere giden durum (gün sayısı, aşama, süre).</summary>
    public sealed class DaySnapshot
    {
        public int DayNumber { get; }
        public DayPhase Phase { get; }
        public float ElapsedSeconds { get; }
        public float OpenDurationSeconds { get; }

        public DaySnapshot(int dayNumber, DayPhase phase, float elapsedSeconds, float openDurationSeconds)
        {
            DayNumber = dayNumber;
            Phase = phase;
            ElapsedSeconds = elapsedSeconds;
            OpenDurationSeconds = openDurationSeconds;
        }
    }
}
