using MrWashee.Shared;

namespace MrWashee.Suspicion.Tests
{
    /// <summary>docs/10 tablosundaki başlangıç değerleriyle kurallar (testler için sabit fixture).</summary>
    internal static class TestRules
    {
        public const int RevealDay = 4;
        public const float MajorBrawl = 25f;
        public const float ThrownOut = 2f;
        public const float NightlyDecay = 5f;
        public const float CustomerDailyCap = 6f;

        public static SuspicionRules Docs()
        {
            var deltas = new float[System.Enum.GetValues(typeof(SuspicionIncidentKind)).Length];
            deltas[(int)SuspicionIncidentKind.CopLedIntoCasino] = 20f;
            deltas[(int)SuspicionIncidentKind.CopThrownOut] = 8f;
            deltas[(int)SuspicionIncidentKind.LaunderingNearCop] = 5f;
            deltas[(int)SuspicionIncidentKind.LaunderingOverThreshold] = 4f;
            deltas[(int)SuspicionIncidentKind.UnauthorizedCasinoEntry] = 3f;
            deltas[(int)SuspicionIncidentKind.FalseCheatAccusation] = 2f;
            deltas[(int)SuspicionIncidentKind.MarkedMoneyLaundered] = 10f;
            deltas[(int)SuspicionIncidentKind.CopServedAsCustomer] = -3f;
            deltas[(int)SuspicionIncidentKind.LaundryCustomerServed] = -0.5f;
            deltas[(int)SuspicionIncidentKind.Renovation] = 10f; // docs/10 Faz 2 öneri: yıkım günü +10
            deltas[(int)SuspicionIncidentKind.InspectionExposed] = 4f; // docs/10, Alarm önerisi (#164)
            deltas[(int)SuspicionIncidentKind.InspectionClean] = -8f;

            return new SuspicionRules(
                RevealDay, MajorBrawl, ThrownOut, NightlyDecay, CustomerDailyCap, deltas,
                watchedFrom: 20f, tailedFrom: 50f, hotFrom: 80f);
        }
    }
}
