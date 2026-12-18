namespace MrWashee.Player
{
    /// <summary>Hareketin ayarları. Değerler <see cref="PlayerConfig"/>'ten gelir; testte elle kurulur.</summary>
    public readonly struct MotorSettings
    {
        public MotorSettings(float walkSpeed, float runSpeed, float crouchSpeed, float jumpSpeed, float gravity, float maxFallSpeed,
            float knockbackDrag = 14f)
        {
            KnockbackDrag = knockbackDrag < 0f ? 0f : knockbackDrag;
            WalkSpeed = walkSpeed;
            RunSpeed = runSpeed;
            CrouchSpeed = crouchSpeed;
            JumpSpeed = jumpSpeed;
            Gravity = gravity;
            MaxFallSpeed = maxFallSpeed;
        }

        public float WalkSpeed { get; }
        public float RunSpeed { get; }
        public float CrouchSpeed { get; }
        /// <summary>Zıplamanın ilk dikey hızı (m/sn).</summary>
        public float JumpSpeed { get; }
        /// <summary>Yerçekimi ivmesi (m/sn², eksi).</summary>
        public float Gravity { get; }
        /// <summary>Düşüş hızının üst sınırı (m/sn, artı).</summary>
        public float MaxFallSpeed { get; }
        /// <summary>İtilme hızının saniyede azalma miktarı (m/sn²). Kavgada itilen oyuncu kısa sürede durur.</summary>
        public float KnockbackDrag { get; }
    }
}
