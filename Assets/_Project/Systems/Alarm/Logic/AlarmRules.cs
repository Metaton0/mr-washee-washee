using System;

namespace MrWashee.Alarm
{
    /// <summary>Alarmın sayıları (#164, öneri). <c>AlarmConfig</c>'ten gelir.</summary>
    public sealed class AlarmRules
    {
        public AlarmRules(float countdownSeconds, int fullTeam, float extraSecondsPerMissingPlayer, float cooldownSeconds,
            float askDelaySeconds, float patienceSeconds, float lookSeconds, float falseAlarmMoodLoss)
        {
            CountdownSeconds = Math.Max(1f, countdownSeconds);
            FullTeam = Math.Max(1, fullTeam);
            ExtraSecondsPerMissingPlayer = Math.Max(0f, extraSecondsPerMissingPlayer);
            CooldownSeconds = Math.Max(0f, cooldownSeconds);
            AskDelaySeconds = Math.Max(0f, askDelaySeconds);
            PatienceSeconds = Math.Max(0f, patienceSeconds);
            LookSeconds = Math.Max(0.1f, lookSeconds);
            FalseAlarmMoodLoss = Math.Max(0f, falseAlarmMoodLoss);
        }

        public float CountdownSeconds { get; }

        /// <summary>Temel sürenin yettiği oyuncu sayısı.</summary>
        public int FullTeam { get; }

        public float ExtraSecondsPerMissingPlayer { get; }

        public float CooldownSeconds { get; }

        public float AskDelaySeconds { get; }

        /// <summary>Zil çalmadan polisin tezgahta beklediği süre.</summary>
        public float PatienceSeconds { get; }

        public float LookSeconds { get; }

        public float FalseAlarmMoodLoss { get; }

        /// <summary>Az oyuncu daha uzun süre alır; tek kişi de yetişebilmeli.</summary>
        public float SecondsFor(int players) =>
            CountdownSeconds + ExtraSecondsPerMissingPlayer * Math.Max(0, FullTeam - Math.Max(1, players));
    }
}
