using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Metin anahtarı biçimi: <c>sistem.yer.anlam</c>, İngilizce, küçük harf, tam üç parça (docs/20).
    /// Büyük/küçük harf ve karşılaştırma kültürden bağımsızdır (Türkçe "i/İ" tuzağı).
    /// </summary>
    public static class TextKey
    {
        public static bool IsValid(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            var parts = key.Split('.');
            if (parts.Length != 3)
            {
                return false;
            }

            foreach (var part in parts)
            {
                if (part.Length == 0)
                {
                    return false;
                }

                foreach (var c in part)
                {
                    if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_'))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public static string Normalize(string key) => key?.Trim().ToLowerInvariant();

        public static bool Equals(string a, string b) => string.Equals(a, b, StringComparison.Ordinal);
    }
}
