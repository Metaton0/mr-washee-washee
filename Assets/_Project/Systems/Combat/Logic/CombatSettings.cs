using System;

namespace MrWashee.Combat
{
    /// <summary>Rol başına kavga gücü (docs/13 "Başlangıç sayıları"): kavgacı belirgin şekilde güçlü.</summary>
    public readonly struct RoleCombatSettings
    {
        public RoleCombatSettings(int punchesToStun, float chargeSeconds, float chargeLaunchMultiplier, float cooldownSeconds)
        {
            PunchesToStun = Math.Max(1, punchesToStun);
            ChargeSeconds = Math.Max(0.01f, chargeSeconds);
            ChargeLaunchMultiplier = Math.Max(0f, chargeLaunchMultiplier);
            CooldownSeconds = Math.Max(0f, cooldownSeconds);
        }

        /// <summary>Kaç sade yumrukta yere düşürür (kavgacı 2, diğerleri 4).</summary>
        public int PunchesToStun { get; }

        /// <summary>Güçlü yumruğun dolma süresi (sn; kavgacı 0,4, diğerleri 0,8).</summary>
        public float ChargeSeconds { get; }

        /// <summary>Güçlü yumrukla fırlatma çarpanı (kavgacı ×2, diğerleri ×1).</summary>
        public float ChargeLaunchMultiplier { get; }

        /// <summary>İki yumruk arası en kısa süre (sn; kavgacı 0,35, diğerleri 0,45).</summary>
        public float CooldownSeconds { get; }
    }

    /// <summary>Eşyaya vuruşun sayıları (<see cref="CombatConfig"/>'ten gelir).</summary>
    public readonly struct PropHitSettings
    {
        public PropHitSettings(float punchSpeed, float chargedSpeed, float itemSpeed, float shoveSpeed)
        {
            PunchSpeed = Math.Max(0f, punchSpeed);
            ChargedSpeed = Math.Max(0f, chargedSpeed);
            ItemSpeed = Math.Max(0f, itemSpeed);
            ShoveSpeed = Math.Max(0f, shoveSpeed);
        }

        public float PunchSpeed { get; }

        public float ChargedSpeed { get; }

        public float ItemSpeed { get; }

        public float ShoveSpeed { get; }

        /// <summary>Eşyaya vuruş sertliği (m/sn). İtme hasarsızdır: 0.</summary>
        public float ImpactSpeed(HitKind kind, float charge) => kind switch
        {
            HitKind.Push => 0f,
            HitKind.Item => ItemSpeed,
            _ => charge >= 1f ? ChargedSpeed : PunchSpeed
        };

        /// <summary>Serbest eşyanın savrulma hızı (m/sn): sert vuruş daha uzağa atar.</summary>
        public float LaunchSpeed(HitKind kind, float charge) =>
            PunchSpeed > 0f ? ShoveSpeed * Math.Max(1f, ImpactSpeed(kind, charge) / PunchSpeed) : ShoveSpeed;
    }

    /// <summary>Herkes için aynı kavga sayıları (<see cref="CombatConfig"/>'ten gelir; testte elle kurulur).</summary>
    public readonly struct CombatSettings
    {
        public CombatSettings(
            float punchShove,
            float staggerSeconds,
            float knockdownLaunchSpeed,
            float chargedLaunchSpeed,
            float launchUpSpeed,
            float downSeconds,
            float getUpSeconds,
            float stunResetSeconds,
            float pushShove,
            float itemStunMultiplier,
            float itemLaunchMultiplier)
        {
            PunchShove = Math.Max(0f, punchShove);
            StaggerSeconds = Math.Max(0.01f, staggerSeconds);
            KnockdownLaunchSpeed = Math.Max(0f, knockdownLaunchSpeed);
            ChargedLaunchSpeed = Math.Max(0f, chargedLaunchSpeed);
            LaunchUpSpeed = Math.Max(0f, launchUpSpeed);
            DownSeconds = Math.Max(0f, downSeconds);
            GetUpSeconds = Math.Max(0f, getUpSeconds);
            StunResetSeconds = Math.Max(0.01f, stunResetSeconds);
            PushShove = Math.Max(0f, pushShove);
            ItemStunMultiplier = Math.Max(1f, itemStunMultiplier);
            ItemLaunchMultiplier = Math.Max(1f, itemLaunchMultiplier);
        }

        /// <summary>Sade yumrukta hedefin geri itildiği mesafe (m).</summary>
        public float PunchShove { get; }

        /// <summary>Sendeleme süresi (sn): kontrolü kısa süre kaybolur.</summary>
        public float StaggerSeconds { get; }

        /// <summary>Yumruk sayısı dolunca yere düşerken savrulma hızı (m/sn).</summary>
        public float KnockdownLaunchSpeed { get; }

        /// <summary>Tam dolu güçlü yumrukla savrulma hızı (m/sn; rol çarpanıyla çarpılır). "Küçük yumruk, devasa savrulma".</summary>
        public float ChargedLaunchSpeed { get; }

        /// <summary>Savrulurken yukarı hız (m/sn).</summary>
        public float LaunchUpSpeed { get; }

        /// <summary>Yerde (ragdoll, sersem) kalma süresi (sn). docs/13: 3.</summary>
        public float DownSeconds { get; }

        /// <summary>Kalkış süresi (sn).</summary>
        public float GetUpSeconds { get; }

        /// <summary>Bu süre vurulmayan hedefin biriken sersemliği sıfırlanır (sn).</summary>
        public float StunResetSeconds { get; }

        /// <summary>İtmede (sağ tık) hedefin savrulduğu mesafe (m). Hasarsız.</summary>
        public float PushShove { get; }

        /// <summary>Eşyayla vuruş kaç yumruk sayılır (sopa/şişe yumruktan güçlü).</summary>
        public float ItemStunMultiplier { get; }

        /// <summary>Eşyayla vuruşta savrulma çarpanı.</summary>
        public float ItemLaunchMultiplier { get; }
    }
}
