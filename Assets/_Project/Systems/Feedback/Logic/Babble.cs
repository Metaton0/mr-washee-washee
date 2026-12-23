using System;

namespace MrWashee.Feedback
{
    /// <summary>
    /// Konuşma balonunun uydurma sesi: söz uzadıkça hece artar, her karakterin perdesi kendine özgüdür, soru sonda yükselir.
    /// </summary>
    public static class Babble
    {
        /// <summary>Sözün hece sayısı: ünlüler sayılır (TR + EN), en az 1, en çok <paramref name="max"/>.</summary>
        public static int Syllables(string text, int max)
        {
            var count = 0;
            var tag = false;
            foreach (var c in text ?? string.Empty)
            {
                if (c == '<' || c == '>')
                {
                    tag = c == '<';
                }
                else if (!tag && "aeıioöuüAEIİOÖUÜ".IndexOf(c) >= 0)
                {
                    count++;
                }
            }

            return Math.Min(Math.Max(1, max), Math.Max(1, count));
        }

        /// <summary>Karakterin perdesi: aynı <paramref name="seed"/> hep aynı değeri verir.</summary>
        public static float Voice(int seed, float low, float high)
        {
            unchecked
            {
                var h = (uint)seed * 2654435761u;
                h ^= h >> 15;
                return low + (high - low) * (h % 1000u) / 999f;
            }
        }

        /// <summary>Cümlenin ezgisi: hafif dalgalanır, soruda sona doğru yükselir, düz cümlede iner.</summary>
        public static float Melody(int index, int count, bool question)
        {
            var end = count <= 1 ? 1f : (float)index / (count - 1);
            var wave = 0.05f * (float)Math.Sin(index * 2.4);
            var last = end > 0.7f ? (end - 0.7f) / 0.3f : 0f;
            return 1f + wave + (question ? 0.28f : -0.12f) * last;
        }

        public static bool IsQuestion(string text) => (text ?? string.Empty).TrimEnd().EndsWith("?", StringComparison.Ordinal);
    }
}
