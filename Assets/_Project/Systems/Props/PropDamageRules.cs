using System;

namespace MrWashee.Props
{
    /// <summary>
    /// Bir eşya türünün kırılma sayıları, düz C#. Değerler <see cref="BreakablePropDefinition"/>'dan gelir
    /// ([docs/13](../../../../docs/13-kavga-fizik.md#kırılabilir-eşyalar)). Kodda sayı yoktur.
    /// </summary>
    public sealed class PropDamageRules
    {
        /// <param name="typeId">Sabit metin id, ör. <c>bottle</c>.</param>
        /// <param name="hitsToBreak">Kaç sert çarpmada kırılır (şişe 1, sandalye 2).</param>
        /// <param name="minImpactSpeed">Sert çarpma sayılması için en az çarpma hızı (m/sn).</param>
        /// <param name="hitCooldownSeconds">Aynı çarpmanın sekmesi iki kez sayılmasın diye iki vuruş arası en az süre.</param>
        /// <param name="repairCost">Tamir bedeli (₺, gün sonu).</param>
        public PropDamageRules(string typeId, int hitsToBreak, float minImpactSpeed, float hitCooldownSeconds, int repairCost)
        {
            if (string.IsNullOrEmpty(typeId))
            {
                throw new ArgumentException("Eşya türü boş olamaz.", nameof(typeId));
            }

            if (hitsToBreak < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(hitsToBreak), "En az 1 vuruş olmalı.");
            }

            if (!(minImpactSpeed >= 0f) || !(hitCooldownSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(minImpactSpeed), "Hız ve süre negatif olamaz.");
            }

            if (repairCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(repairCost), "Tamir bedeli negatif olamaz.");
            }

            TypeId = typeId;
            HitsToBreak = hitsToBreak;
            MinImpactSpeed = minImpactSpeed;
            HitCooldownSeconds = hitCooldownSeconds;
            RepairCost = repairCost;
        }

        public string TypeId { get; }

        public int HitsToBreak { get; }

        public float MinImpactSpeed { get; }

        public float HitCooldownSeconds { get; }

        public int RepairCost { get; }
    }
}
