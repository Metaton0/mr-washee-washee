using System;

namespace MrWashee.Shared
{
    /// <summary>Kavganın olduğu taraf (docs/13 "Şüpheye etkisi": çamaşırhane sokaktan görünür, gazino gizli).</summary>
    public enum BrawlArea
    {
        /// <summary>Çamaşırhane (ön taraf, sokaktan görünür).</summary>
        Laundromat = 0,
        /// <summary>Perdenin arkası: gazino.</summary>
        Casino = 1,
        /// <summary>Kapının dışı, sokak.</summary>
        Street = 2,
    }

    /// <summary>
    /// Bir NPC'ye vuruldu (yumruk, güçlü yumruk, eşyayla vuruş). Yayıncı: <c>Combat</c> (yalnızca host).
    /// <c>Suspicion</c> dinler; şüpheyi kavga sistemi değiştirmez (docs/13).
    /// </summary>
    public readonly struct BrawlHappened : IGameEvent
    {
        public BrawlArea Area { get; }

        /// <summary>Büyüklük: 1 = tek vuruş, 2 = biri yere düştü (ragdoll), 3 = çete arbedesi (#17).</summary>
        public int Size { get; }

        /// <summary>Vurulanın sabit metin tip id'si (ör. <c>persistent</c>); bilinmiyorsa <c>unknown</c>.</summary>
        public string TargetTypeId { get; }

        /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> 1'den küçükse.</exception>
        public BrawlHappened(BrawlArea area, int size, string targetTypeId)
        {
            if (size < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            Area = area;
            Size = size;
            TargetTypeId = string.IsNullOrEmpty(targetTypeId) ? "unknown" : targetTypeId;
        }
    }

    /// <summary>Sersem bir müşteri kapıdan dışarı atıldı (docs/13 "Dışarı atma"). Yayıncı: <c>Combat</c> (yalnızca host).</summary>
    public readonly struct ThrownOut : IGameEvent
    {
        public int CustomerId { get; }

        public string TypeId { get; }

        /// <exception cref="ArgumentException"><paramref name="typeId"/> boşsa.</exception>
        public ThrownOut(int customerId, string typeId)
        {
            CustomerId = customerId;
            TypeId = CustomerEventRules.RequireTypeId(typeId);
        }
    }
}
