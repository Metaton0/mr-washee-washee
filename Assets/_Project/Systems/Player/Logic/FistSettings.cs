namespace MrWashee.Player
{
    /// <summary>Ekrandaki yumrukların hareketi (görsel). Değerler <see cref="PlayerConfig"/>'ten gelir.</summary>
    public readonly struct FistSettings
    {
        public FistSettings(float lungeDistance, float lungeDuration, float chargeDuration, float chargePullback, float chargedLungeMultiplier,
            float shoveDuration = 0.28f)
        {
            LungeDistance = lungeDistance;
            LungeDuration = lungeDuration;
            ChargeDuration = chargeDuration;
            ChargePullback = chargePullback;
            ChargedLungeMultiplier = chargedLungeMultiplier;
            ShoveDuration = shoveDuration;
        }

        /// <summary>Normal yumrukta yumruğun öne atılma mesafesi (m).</summary>
        public float LungeDistance { get; }
        /// <summary>Öne atılıp geri dönme süresi (sn).</summary>
        public float LungeDuration { get; }
        /// <summary>Basılı tutunca dolumun tamamlanma süresi (sn).</summary>
        public float ChargeDuration { get; }
        /// <summary>Tam dolumda yumruğun geri çekilme mesafesi (m).</summary>
        public float ChargePullback { get; }
        /// <summary>Tam dolumda öne atılma mesafesinin çarpanı.</summary>
        public float ChargedLungeMultiplier { get; }
        /// <summary>İtmede iki elin gidip dönme süresi (sn).</summary>
        public float ShoveDuration { get; }
    }
}
