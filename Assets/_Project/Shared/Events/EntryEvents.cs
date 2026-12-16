using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Tezgaha varan müşteri cümlesini söyledi (docs/11 "Konuş"). Yayıncı: <c>Entry</c> (yalnızca host).
    /// Cümle metin anahtarıdır; her oyuncu kendi dilinde görür.
    /// </summary>
    public readonly struct CustomerSpoke : IGameEvent
    {
        public int CustomerId { get; }

        /// <summary>Müşteri tipinin sabit metin id'si (ör. <c>laundry</c>, <c>regular</c>).</summary>
        public string TypeId { get; }

        /// <summary>Cümlenin anahtarı, <c>Customers</c> tablosundan (ör. <c>entry.regular.line1</c>).</summary>
        public string LineKey { get; }

        /// <summary>Cümlenin içindeki kelimenin anahtarı (şifre ya da yanlış kelime); kelime yoksa boş.</summary>
        public string WordKey { get; }

        /// <summary>Cümlede doğru şifre geçiyor mu?</summary>
        public bool SaysPassword { get; }

        /// <exception cref="ArgumentException"><paramref name="typeId"/> ya da <paramref name="lineKey"/> boşsa.</exception>
        public CustomerSpoke(int customerId, string typeId, string lineKey, string wordKey, bool saysPassword)
        {
            if (string.IsNullOrEmpty(lineKey))
            {
                throw new ArgumentException("Cümle anahtarı boş olamaz.", nameof(lineKey));
            }

            CustomerId = customerId;
            TypeId = CustomerEventRules.RequireTypeId(typeId);
            LineKey = lineKey;
            WordKey = wordKey ?? string.Empty;
            SaysPassword = saysPassword;
        }
    }
}
