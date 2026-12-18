using System;

namespace MrWashee.Combat
{
    /// <summary>docs/13 durum makinesi: Ayakta → Sendeliyor → Yerde (ragdoll, sersem) → Kalkıyor → Ayakta. Sayılar sabittir.</summary>
    public enum CombatState : byte
    {
        Standing = 0,
        Staggered = 1,
        Down = 2,
        GettingUp = 3,
    }

    /// <summary>Vuruş türü.</summary>
    public enum HitKind : byte
    {
        /// <summary>Yumruk (sol tık); <c>charge</c> = güçlü yumruk dolumu.</summary>
        Punch = 0,
        /// <summary>İtme (sağ tık): hasarsız, geri savurur.</summary>
        Push = 1,
        /// <summary>Elde sopa/şişe ile vuruş.</summary>
        Item = 2,
    }

    /// <summary>Vuruşun hedefte doğurduğu sonuç.</summary>
    public enum HitEffect : byte
    {
        None = 0,
        /// <summary>Hasarsız geri itme (itme).</summary>
        Shove = 1,
        /// <summary>Kısa sendeleme ve geri itme.</summary>
        Stagger = 2,
        /// <summary>Yere düştü: ragdoll olup savrulur.</summary>
        Knockdown = 3,
    }

    /// <summary>Bir vuruşun sonucu.</summary>
    public readonly struct HitResult
    {
        public HitResult(HitEffect effect, float shoveDistance, float launchSpeed, bool damaging)
        {
            Effect = effect;
            ShoveDistance = shoveDistance;
            LaunchSpeed = launchSpeed;
            Damaging = damaging;
        }

        public HitEffect Effect { get; }

        /// <summary>Sendeleme/itmede geri itilme mesafesi (m).</summary>
        public float ShoveDistance { get; }

        /// <summary>Yere düşmede yatay savrulma hızı (m/sn).</summary>
        public float LaunchSpeed { get; }

        /// <summary>Gerçek vuruş mu (itme değil)? Dövülen sıradan müşteri küser.</summary>
        public bool Damaging { get; }
    }

    /// <summary>Durum geçişi (host bağlayıcısı görseli/ağı buna göre değiştirir).</summary>
    public enum CombatTransition : byte
    {
        None = 0,
        /// <summary>Sendeleme bitti, ayağa döndü.</summary>
        Recovered = 1,
        /// <summary>Yerden kalkmaya başladı (ragdoll kapanır).</summary>
        StartedGettingUp = 2,
        /// <summary>Kalkış bitti, yürümeye devam eder.</summary>
        StoodUp = 3,
    }

    /// <summary>
    /// Bir NPC'nin kavga mantığı (docs/13). Düz C#, yalnızca host'ta çalışır, test edilir.
    /// Sersemlik vuruşla birikir (vuranın rolüne göre: kavgacı 2, diğerleri 4 yumrukta düşürür), tam dolu güçlü yumruk
    /// tek başına düşürür ve uçurur. Yerde iken tutuluyorsa ya da hâlâ savruluyorsa kalkma sayacı işlemez. Ölüm yok.
    /// </summary>
    public sealed class Combatant
    {
        private const float StunEpsilon = 0.0001f;

        public CombatState State { get; private set; } = CombatState.Standing;

        /// <summary>Biriken sersemlik, 0-1 (1 = yere düşer).</summary>
        public float Stun { get; private set; }

        /// <summary>Durumun kalan süresi (sn).</summary>
        public float Timer { get; private set; }

        private float _sinceLastHit;

        /// <summary>Etkin dolum: basılı tutulan süre / rolün dolum süresi (kavgacı daha çabuk dolar).</summary>
        public static float EffectiveCharge(float heldSeconds, in RoleCombatSettings role) =>
            Math.Max(0f, Math.Min(1f, heldSeconds / role.ChargeSeconds));

        /// <param name="charge">Etkin dolum 0-1 (<see cref="EffectiveCharge"/>); 1 = tam dolu güçlü yumruk.</param>
        public HitResult Hit(HitKind kind, float charge, in RoleCombatSettings attacker, in CombatSettings settings)
        {
            _sinceLastHit = 0f;

            if (kind == HitKind.Push)
            {
                if (State == CombatState.Down)
                {
                    // Yerdekini itmek: hafifçe kaydırır, kalkma sayacını değiştirmez.
                    return new HitResult(HitEffect.Knockdown, 0f, settings.KnockdownLaunchSpeed * 0.5f, false);
                }

                return new HitResult(HitEffect.Shove, settings.PushShove, 0f, false);
            }

            var launchMultiplier = kind == HitKind.Item ? settings.ItemLaunchMultiplier : 1f;
            var fullCharge = kind == HitKind.Punch && charge >= 1f - StunEpsilon;

            if (State == CombatState.Down)
            {
                // Yerdekine vurmak onu yeniden savurur (video 0:18) ve yerde kalma süresini yeniler.
                Timer = settings.DownSeconds;
                var juggle = fullCharge
                    ? settings.ChargedLaunchSpeed * attacker.ChargeLaunchMultiplier
                    : settings.KnockdownLaunchSpeed;
                return new HitResult(HitEffect.Knockdown, 0f, juggle * launchMultiplier, true);
            }

            if (fullCharge)
            {
                return KnockDown(settings.ChargedLaunchSpeed * attacker.ChargeLaunchMultiplier * launchMultiplier, settings);
            }

            var perHit = 1f / attacker.PunchesToStun * (kind == HitKind.Item ? settings.ItemStunMultiplier : 1f);
            Stun = Math.Min(1f, Stun + perHit);
            if (Stun >= 1f - StunEpsilon)
            {
                return KnockDown(settings.KnockdownLaunchSpeed * launchMultiplier, settings);
            }

            State = CombatState.Staggered;
            Timer = settings.StaggerSeconds;
            return new HitResult(HitEffect.Stagger, settings.PunchShove, 0f, true);
        }

        /// <param name="held">Biri tutuyor mu (sersem NPC yakasından tutulur)?</param>
        /// <param name="resting">Gövde durdu mu (savrulma bitti)?</param>
        public CombatTransition Tick(float deltaTime, bool held, bool resting, in CombatSettings settings)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            _sinceLastHit += deltaTime;
            if (State != CombatState.Down && Stun > 0f && _sinceLastHit >= settings.StunResetSeconds)
            {
                Stun = 0f;
            }

            switch (State)
            {
                case CombatState.Staggered:
                    Timer -= deltaTime;
                    if (Timer <= 0f)
                    {
                        State = CombatState.Standing;
                        Timer = 0f;
                        return CombatTransition.Recovered;
                    }

                    break;
                case CombatState.Down:
                    if (held || !resting)
                    {
                        Timer = Math.Max(Timer, settings.DownSeconds * 0.5f);
                        break;
                    }

                    Timer -= deltaTime;
                    if (Timer <= 0f)
                    {
                        State = CombatState.GettingUp;
                        Timer = settings.GetUpSeconds;
                        return CombatTransition.StartedGettingUp;
                    }

                    break;
                case CombatState.GettingUp:
                    Timer -= deltaTime;
                    if (Timer <= 0f)
                    {
                        State = CombatState.Standing;
                        Timer = 0f;
                        Stun = 0f;
                        return CombatTransition.StoodUp;
                    }

                    break;
            }

            return CombatTransition.None;
        }

        private HitResult KnockDown(float launchSpeed, in CombatSettings settings)
        {
            State = CombatState.Down;
            Timer = settings.DownSeconds;
            Stun = 1f;
            return new HitResult(HitEffect.Knockdown, 0f, launchSpeed, true);
        }
    }
}
