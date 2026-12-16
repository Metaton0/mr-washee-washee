using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Entry
{
    /// <summary>Oyunun (run) şifresi: aynı tohum her zaman aynı kelimeyi verir (docs/11, tekrar oynanabilirlik).</summary>
    public static class PasswordPicker
    {
        /// <summary><see cref="RunSeed"/> alt dizisi; sabit metin id (docs/08).</summary>
        public const string SeedSystemId = "Entry/password";

        public static string Pick(IReadOnlyList<string> wordKeys, RunSeed seed)
        {
            if (wordKeys == null || wordKeys.Count == 0)
            {
                throw new ArgumentException("En az bir şifre kelimesi gerekir.", nameof(wordKeys));
            }

            return wordKeys[seed.CreateRandom(SeedSystemId).Next(wordKeys.Count)];
        }
    }
}
