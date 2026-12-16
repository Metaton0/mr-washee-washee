namespace MrWashee.Props
{
    /// <summary>
    /// İstemcinin bildirdiği çarpmayı host'un kabul kuralı, düz C#. İstemci yalnızca kendi simüle ettiği
    /// (sahibi olduğu) cismin çarpmasını bildirebilir; cisim eşyaya yakın olmalı; hız sınırlanır.
    /// </summary>
    public static class ImpactReportRules
    {
        /// <param name="hasConfig">Sınırlar okunabiliyor mu (yoksa rapor reddedilir).</param>
        /// <param name="senderOwnsImpactor">Bildiren bağlantı çarpan cismin (ya da eşyanın kendisinin) sahibi mi.</param>
        /// <param name="distance">Çarpan cisim ile eşya arasındaki mesafe (m), host'un gördüğü konumlarla.</param>
        /// <param name="maxDistance">Kabul edilen en büyük mesafe (m).</param>
        public static bool IsAcceptable(bool hasConfig, bool senderOwnsImpactor, float distance, float maxDistance) =>
            hasConfig && senderOwnsImpactor && distance >= 0f && distance <= maxDistance;

        /// <summary>Bildirilen hızı 0 ile <paramref name="maxSpeed"/> arasına sıkıştırır; sayı değilse 0.</summary>
        public static float ClampSpeed(float speed, float maxSpeed)
        {
            if (float.IsNaN(speed) || speed <= 0f || !(maxSpeed > 0f))
            {
                return 0f;
            }

            return speed > maxSpeed ? maxSpeed : speed;
        }
    }
}
