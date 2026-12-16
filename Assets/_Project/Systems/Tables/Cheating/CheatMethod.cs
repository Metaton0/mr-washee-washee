using System;

namespace MrWashee.Tables
{
    /// <summary>
    /// Bir hile yöntemi, düz C# ([docs/11](../../../../../docs/11-npc.md#yöntemler-havuz-her-oyunda-3ü-seçilir)).
    /// <c>CheatMethodDefinition</c> üretir. Görünüşü (animasyon) yöntem id'sine göre müşteri tarafında seçilir.
    /// </summary>
    public sealed class CheatMethod
    {
        public CheatMethod(string id, bool partnered, float attendedIntervalMultiplier)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Yöntem id'si boş olamaz.", nameof(id));
            }

            if (!(attendedIntervalMultiplier >= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(attendedIntervalMultiplier), "Çarpan en az 1 olmalı.");
            }

            Id = id;
            Partnered = partnered;
            AttendedIntervalMultiplier = attendedIntervalMultiplier;
        }

        /// <summary>Sabit metin id (ör. <c>sleeve_card</c>); kayıtta ve olaylarda bu durur.</summary>
        public string Id { get; }

        /// <summary>Masadaki iki kişi birlikte yapar; ikisi de ayrı ayrı yakalanmalı (docs/11 "Ortaklı işaret").</summary>
        public bool Partnered { get; }

        /// <summary>Masa başında oyuncu varken işaret aralığı çarpanı (docs/11 "Fiş çalma": oyuncu varken daha az yapar).</summary>
        public float AttendedIntervalMultiplier { get; }
    }
}
