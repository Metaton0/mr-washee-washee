using System;

namespace MrWashee.Orders
{
    /// <summary>Sipariş kurallarının sayıları (docs/10 "Sipariş ve hırsız"). <c>OrdersConfig.CreateRules()</c> üretir.</summary>
    public sealed class OrderRules
    {
        public float DeliveryMinSeconds { get; }
        public float DeliveryMaxSeconds { get; }
        public float UnattendedSeconds { get; }
        public float ThiefChance { get; }
        public float InsuranceRatio { get; }
        public int MaxActiveOrders { get; }

        public OrderRules(float deliveryMinSeconds, float deliveryMaxSeconds, float unattendedSeconds, float thiefChance,
            float insuranceRatio, int maxActiveOrders)
        {
            DeliveryMinSeconds = Math.Max(0f, deliveryMinSeconds);
            DeliveryMaxSeconds = Math.Max(DeliveryMinSeconds, deliveryMaxSeconds);
            UnattendedSeconds = Math.Max(0f, unattendedSeconds);
            ThiefChance = Math.Min(1f, Math.Max(0f, thiefChance));
            InsuranceRatio = Math.Max(0f, insuranceRatio);
            MaxActiveOrders = Math.Max(1, maxActiveOrders);
        }

        /// <summary>Sigorta primi: fiyatın oranı, yukarı yuvarlanır (en az 1 ₺, fiyat 0 değilse).</summary>
        public int InsuranceFor(int price) => price <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(price * InsuranceRatio - 1e-4));
    }
}
