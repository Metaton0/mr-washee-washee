using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Birinci şahıs hareketin kuralları: yürü, koş, eğil, zıpla, düş. Düz C#; ağ ve fizik bilmez.
    /// Ağdaki tahmin (FishNet replicate) her tick <see cref="Step"/> çağırır; durum (dikey hız, eğilme)
    /// reconcile ile geri yüklenir. Aynı girdi + aynı durum = aynı sonuç.
    /// </summary>
    public sealed class PlayerMotor
    {
        /// <summary>
        /// Yerdeyken hafif aşağı itme. CharacterController'ın "yerde" bilgisini kaybetmemesi için;
        /// oyun ayarı değil, fizik düzeltmesi.
        /// </summary>
        public const float GroundStickSpeed = -1f;

        public float VerticalVelocity { get; set; }
        public bool IsCrouched { get; set; }

        /// <summary>Dışarıdan gelen yatay itme hızı (kavga: itme, docs/13). Tahminde durumun parçasıdır.</summary>
        public Vector3 Knockback { get; set; }

        /// <summary>İtme ekler (yalnızca yatay).</summary>
        public void AddKnockback(Vector3 velocity)
        {
            velocity.y = 0f;
            Knockback += velocity;
        }

        /// <summary>
        /// Bir tick ilerletir ve bu tick'teki yer değiştirmeyi (metre) döndürür.
        /// </summary>
        /// <param name="grounded">Karakter yerde mi (CharacterController.isGrounded).</param>
        /// <param name="canStand">Eğilmişken başın üstü boş mu (tavan/masa altı kontrolü).</param>
        public Vector3 Step(in MotorInput input, in MotorSettings settings, bool grounded, bool canStand, float deltaTime)
        {
            UpdateCrouch(input.Crouch, canStand);

            var speed = SelectSpeed(input.Run, IsCrouched, settings);
            var horizontal = HorizontalVelocity(input.Move, input.Yaw, speed);

            if (grounded)
            {
                VerticalVelocity = input.Jump && !IsCrouched ? settings.JumpSpeed : GroundStickSpeed;
            }
            else
            {
                VerticalVelocity = Mathf.Max(VerticalVelocity + settings.Gravity * deltaTime, -settings.MaxFallSpeed);
            }

            var knockback = Knockback;
            Knockback = Vector3.MoveTowards(Knockback, Vector3.zero, settings.KnockbackDrag * deltaTime);

            return (horizontal + knockback + Vector3.up * VerticalVelocity) * deltaTime;
        }

        /// <summary>Eğilme tuşu bırakılınca, yalnızca başın üstü boşsa ayağa kalkar.</summary>
        public void UpdateCrouch(bool crouchHeld, bool canStand)
        {
            if (crouchHeld)
            {
                IsCrouched = true;
            }
            else if (IsCrouched && canStand)
            {
                IsCrouched = false;
            }
        }

        public static float SelectSpeed(bool run, bool crouched, in MotorSettings settings)
        {
            if (crouched)
            {
                return settings.CrouchSpeed;
            }

            return run ? settings.RunSpeed : settings.WalkSpeed;
        }

        /// <summary>
        /// Tuş girdisini bakılan yöne göre yatay hıza çevirir. Çapraz yürüyüş düz yürüyüşten hızlı olmaz.
        /// </summary>
        public static Vector3 HorizontalVelocity(Vector2 move, float yawDegrees, float speed)
        {
            var clamped = Vector2.ClampMagnitude(move, 1f);
            var direction = Quaternion.Euler(0f, yawDegrees, 0f) * new Vector3(clamped.x, 0f, clamped.y);
            return direction * speed;
        }
    }
}
