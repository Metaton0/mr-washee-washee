using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Entry
{
    /// <summary>
    /// Günün şifresi: aynı tohumun aynı günü her zaman aynı kelimeyi verir (docs/11, tekrar oynanabilirlik; kayıttan devam da
    /// aynı kelimeyi bulur). Öneri (oyun testi): şifre her gün değişir, dünkü kelime üst üste gelmez.
    /// </summary>
    public static class PasswordPicker
    {
        /// <summary><see cref="RunSeed"/> alt dizisi; sabit metin id (docs/08).</summary>
        public const string SeedSystemId = "Entry/password";

        /// <param name="day">Oyunun günü, 1'den başlar; daha küçüğü 1 sayılır.</param>
        public static string Pick(IReadOnlyList<string> wordKeys, RunSeed seed, int day = 1)
        {
            if (wordKeys == null || wordKeys.Count == 0)
            {
                throw new ArgumentException("En az bir şifre kelimesi gerekir.", nameof(wordKeys));
            }

            var random = seed.CreateRandom(SeedSystemId);
            var index = random.Next(wordKeys.Count);
            for (var d = 2; d <= day && wordKeys.Count > 1; d++)
            {
                index = (index + 1 + random.Next(wordKeys.Count - 1)) % wordKeys.Count;
            }

            return wordKeys[index];
        }
    }
}
