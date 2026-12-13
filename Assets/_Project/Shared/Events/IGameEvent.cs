namespace MrWashee.Shared
{
    /// <summary>
    /// Sistemlerin birbirini doğrudan çağırmadan konuşmasını sağlayan olayların işaretçisi.
    /// Olay adları geçmiş zaman olur (<c>DayEnded</c>, <c>BrawlHappened</c>). Her olay,
    /// onu yayan sistemin değil, <c>Shared</c>'in tanımıdır. Olay tipleri küçük
    /// <c>readonly struct</c> olarak yazılır.
    /// </summary>
    public interface IGameEvent
    {
    }
}
