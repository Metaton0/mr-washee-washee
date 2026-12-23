namespace MrWashee.Shared
{
    /// <summary>Alarmın nasıl bittiği (#164, öneri). Sayılar sabittir.</summary>
    public enum AlarmResult
    {
        /// <summary>Boşuna basıldı: arkaya bakan olmadı.</summary>
        FalseAlarm = 0,

        /// <summary>Polis baktı, hiçbir şey bulamadı.</summary>
        Clean = 1,

        /// <summary>Polis açıkta bir şey gördü.</summary>
        Caught = 2,

        /// <summary>Polis bakamadan gitti ya da gün bitti.</summary>
        Cancelled = 3,
    }

    /// <summary>
    /// Gizli zile basıldı: gazino saklanıyor (yalnızca host). Masalar durur (<c>Tables</c>), müşteriler telaşlanır (<c>Customers</c>).
    /// </summary>
    public readonly struct AlarmStarted : IGameEvent
    {
        public float Seconds { get; }

        public AlarmStarted(float seconds)
        {
            Seconds = seconds;
        }
    }

    /// <summary>Alarm bitti, gazino açılıyor (yalnızca host).</summary>
    public readonly struct AlarmEnded : IGameEvent
    {
        public AlarmResult Result { get; }

        /// <summary>Polisin gördüğü açıktaki şey sayısı.</summary>
        public int Exposed { get; }

        /// <summary>Masadaki müşterilerin kaybettiği mutluluk (0 ve üstü).</summary>
        public float MoodLoss { get; }

        public AlarmEnded(AlarmResult result, int exposed, float moodLoss)
        {
            Result = result;
            Exposed = exposed;
            MoodLoss = moodLoss < 0f ? 0f : moodLoss;
        }
    }
}
