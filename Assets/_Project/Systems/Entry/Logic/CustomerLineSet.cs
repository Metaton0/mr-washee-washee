using System;
using System.Collections.Generic;

namespace MrWashee.Entry
{
    /// <summary>
    /// Bir müşteri tipinin tezgahta söyleyebileceği cümleler. Cümle anahtarı <c>Customers</c> tablosunda;
    /// kelime girecekse cümlede <c>{0}</c> durur. Düz veri; <see cref="EntryConfig"/>'ten gelir.
    /// </summary>
    public sealed class CustomerLineSet
    {
        public CustomerLineSet(string typeId, WordSource words, IReadOnlyList<string> lineKeys)
        {
            if (string.IsNullOrEmpty(typeId))
            {
                throw new ArgumentException("Müşteri tipi id'si boş olamaz.", nameof(typeId));
            }

            if (lineKeys == null || lineKeys.Count == 0)
            {
                throw new ArgumentException($"'{typeId}' için en az bir cümle gerekir.", nameof(lineKeys));
            }

            TypeId = typeId;
            Words = words;
            LineKeys = new List<string>(lineKeys);
        }

        public string TypeId { get; }

        public WordSource Words { get; }

        public IReadOnlyList<string> LineKeys { get; }
    }
}
