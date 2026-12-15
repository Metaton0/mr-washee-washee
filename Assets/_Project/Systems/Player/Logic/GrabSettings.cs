namespace MrWashee.Player
{
    /// <summary>Tutma ve fırlatma ayarları. Değerler <see cref="PlayerConfig"/>'ten gelir; testte elle kurulur.</summary>
    public readonly struct GrabSettings
    {
        public GrabSettings(
            float grabRange,
            float holdDistance,
            float breakDistance,
            float maxMass,
            float throwSpeed,
            float throwReferenceMass,
            float throwMinSpeedFraction,
            float hostThrowTolerance,
            float ownershipMinTime,
            float ownershipReturnTime,
            float restSpeed)
        {
            GrabRange = grabRange;
            HoldDistance = holdDistance;
            BreakDistance = breakDistance;
            MaxMass = maxMass;
            ThrowSpeed = throwSpeed;
            ThrowReferenceMass = throwReferenceMass;
            ThrowMinSpeedFraction = throwMinSpeedFraction;
            HostThrowTolerance = hostThrowTolerance;
            OwnershipMinTime = ownershipMinTime;
            OwnershipReturnTime = ownershipReturnTime;
            RestSpeed = restSpeed;
        }

        /// <summary>Eşyayı tutabilmek için gözden en fazla uzaklık (m).</summary>
        public float GrabRange { get; }
        /// <summary>Tutulan eşyanın gözün önünde durduğu uzaklık (m).</summary>
        public float HoldDistance { get; }
        /// <summary>Eşya tutma noktasından bu kadar uzaklaşırsa (duvara takıldı vb.) bırakılır (m).</summary>
        public float BreakDistance { get; }
        /// <summary>Tutulabilecek en ağır eşya (kg).</summary>
        public float MaxMass { get; }
        /// <summary>Hafif eşyanın fırlatma hızı (m/sn).</summary>
        public float ThrowSpeed { get; }
        /// <summary>Bu kütleye kadar eşya tam hızla gider; daha ağırı orantılı yavaşlar (kg).</summary>
        public float ThrowReferenceMass { get; }
        /// <summary>En ağır eşyanın bile alacağı en düşük hız oranı (0-1).</summary>
        public float ThrowMinSpeedFraction { get; }
        /// <summary>Host'un kabul ettiği fırlatma hızı fazlası (oran; 0,25 = %25 fazlası affedilir).</summary>
        public float HostThrowTolerance { get; }
        /// <summary>Bırakılan eşyanın sahipliği en erken bu süre sonra host'a döner (sn).</summary>
        public float OwnershipMinTime { get; }
        /// <summary>Eşya durmasa bile sahiplik bu süre sonunda host'a döner (sn).</summary>
        public float OwnershipReturnTime { get; }
        /// <summary>Bu hızın altındaki eşya "durdu" sayılır (m/sn).</summary>
        public float RestSpeed { get; }
    }
}
