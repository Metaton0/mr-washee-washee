using System;

namespace MrWashee.Venue
{
    /// <summary>Kedinin sayıları (<c>CatConfig</c>'ten). Süreler saniye, hız m/sn.</summary>
    public sealed class CatRules
    {
        public float WalkSpeed { get; }
        public float HopSpeed { get; }
        public float TurnSpeed { get; }
        public float CrouchSeconds { get; }
        public float HopPitch { get; }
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

        public CatRules(float walkSpeed, float hopSpeed, float turnSpeed, float crouchSeconds, float hopPitch, float idleMin, float idleMax, float sleepMin, float sleepMax,
            float knockDuration, float petDuration, float petCooldown, float floorWeight, float sleepWeight, float shelfWeight)
        {
            WalkSpeed = Math.Max(0.05f, walkSpeed);
            HopSpeed = Math.Max(0.1f, hopSpeed);
            TurnSpeed = Math.Max(1f, turnSpeed);
            CrouchSeconds = Math.Max(0f, crouchSeconds);
            HopPitch = Math.Max(0f, hopPitch);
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
