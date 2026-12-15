namespace MrWashee.Roles
{
    /// <summary>
    /// Oyuncu sayısına göre zorluk çarpanları (docs/10 "Oyuncu sayısına göre ölçek"). Değerler
    /// <see cref="PlayerScalingConfig"/>'ten gelir; kullanan sistem (Customers, Gang, Suspicion…) kendi değerine uygular.
    /// </summary>
    [System.Serializable]
    public struct PlayerScaling
    {
        [UnityEngine.Tooltip("Müşteri akışı çarpanı.")]
        public float CustomerFlow;
        [UnityEngine.Tooltip("Hileci / polis / ısrarcı sıklığı çarpanı.")]
        public float IncidentFrequency;
        [UnityEngine.Tooltip("Haraç ve rüşvet tabanı çarpanı.")]
        public float ExtortionBase;
        [UnityEngine.Tooltip("Çete kavgasındaki çeteci sayısı.")]
        public int GangMembers;

        public PlayerScaling(float customerFlow, float incidentFrequency, float extortionBase, int gangMembers)
        {
            CustomerFlow = customerFlow;
            IncidentFrequency = incidentFrequency;
            ExtortionBase = extortionBase;
            GangMembers = gangMembers;
        }
    }
}
