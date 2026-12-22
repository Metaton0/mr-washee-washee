using System;

namespace MrWashee.Venue
{
    /// <summary>Kedinin sayıları (<c>CatConfig</c>'ten). Süreler saniye, hız m/sn.</summary>
    public sealed class CatRules
    {
        public float WalkSpeed { get; }
        public float HopDistance { get; }
        public float IdleMin { get; }
        public float IdleMax { get; }
        public float SleepMin { get; }
        public float SleepMax { get; }
        public float KnockDuration { get; }
        public float PetDuration { get; }
        public float PetCooldown { get; }
        public float FloorWeight { get; }
        public float SleepWeight { get; }
        public float ShelfWeight { get; }

        public CatRules(float walkSpeed, float hopDistance, float idleMin, float idleMax, float sleepMin, float sleepMax,
            float knockDuration, float petDuration, float petCooldown, float floorWeight, float sleepWeight, float shelfWeight)
        {
            WalkSpeed = Math.Max(0.05f, walkSpeed);
            HopDistance = Math.Max(0f, hopDistance);
            IdleMin = Math.Max(0f, idleMin);
            IdleMax = Math.Max(IdleMin, idleMax);
            SleepMin = Math.Max(0f, sleepMin);
            SleepMax = Math.Max(SleepMin, sleepMax);
            KnockDuration = Math.Max(0f, knockDuration);
            PetDuration = Math.Max(0f, petDuration);
            PetCooldown = Math.Max(0f, petCooldown);
            FloorWeight = Math.Max(0f, floorWeight);
            SleepWeight = Math.Max(0f, sleepWeight);
            ShelfWeight = Math.Max(0f, shelfWeight);
        }
    }
}
