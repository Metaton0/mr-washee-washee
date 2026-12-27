using System;
using System.Collections.Generic;

namespace MrWashee.Entry
{
    /// <summary>Kapı mantığının kullandığı değerler (<see cref="EntryConfig"/>'ten gelir). Düz veri; testler doğrudan kurar.</summary>
    public sealed class EntrySpec
    {
        private readonly Dictionary<string, CustomerLineSet> _lines = new Dictionary<string, CustomerLineSet>(StringComparer.Ordinal);

        /// <param name="passwordWordKeys">Şifre olabilecek kelimeler; her oyunda tohumdan biri seçilir.</param>
        /// <param name="decoyWordKeys">Yalnızca yanlış kelime olarak geçen benzer kelimeler (ör. "kedi", "tavuk").</param>
        /// <param name="callLineKeys">Tezgahta kimse yokken seslendiği cümleler ("Kimse yok mu?").</param>
        /// <param name="callAfterSeconds">Seslenmeden önce kimseyi beklediği süre (sn).</param>
        public EntrySpec(IReadOnlyList<string> passwordWordKeys, IReadOnlyList<string> decoyWordKeys,
            IEnumerable<CustomerLineSet> lineSets, IReadOnlyList<string> callLineKeys = null, float callAfterSeconds = 0f)
        {
            if (passwordWordKeys == null || passwordWordKeys.Count == 0)
            {
                throw new ArgumentException("En az bir şifre kelimesi gerekir.", nameof(passwordWordKeys));
            }

            foreach (var key in passwordWordKeys)
            {
                if (string.IsNullOrEmpty(key))
                {
                    throw new ArgumentException("Şifre kelimesi boş olamaz.", nameof(passwordWordKeys));
                }
            }

            PasswordWordKeys = new List<string>(passwordWordKeys);
            DecoyWordKeys = decoyWordKeys != null ? new List<string>(decoyWordKeys) : new List<string>();
            CallLineKeys = callLineKeys != null ? new List<string>(callLineKeys) : new List<string>();
            CallAfterSeconds = Math.Max(0f, callAfterSeconds);
            if (lineSets != null)
            {
                foreach (var set in lineSets)
                {
                    _lines[set.TypeId] = set;
                }
            }
        }

        public IReadOnlyList<string> PasswordWordKeys { get; }

        public IReadOnlyList<string> DecoyWordKeys { get; }

        public IReadOnlyList<string> CallLineKeys { get; }

        public float CallAfterSeconds { get; }

        public IEnumerable<CustomerLineSet> LineSets => _lines.Values;

        /// <summary>Bu tipin cümleleri; tanımlı değilse <c>null</c> (müşteri tezgahta konuşmaz).</summary>
        public CustomerLineSet LinesFor(string typeId) =>
            typeId != null && _lines.TryGetValue(typeId, out var set) ? set : null;
    }
}
