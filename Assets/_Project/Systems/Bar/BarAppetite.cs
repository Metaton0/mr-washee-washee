using System;

namespace MrWashee.Bar
{
    /// <summary>
    /// Bir müşteri tipinin ikramdan ne kadar aldığı (öneri, #159). Sıradan müşteri 2 içkiye kadar etkilenir;
    /// obur misafir çok daha fazla ister ve her tabağa öder.
    /// </summary>
    public readonly struct BarAppetite
    {
        public BarAppetite(string typeId, int price, float moodGain, float playTimeBonus, int maxEffective)
        {
            TypeId = typeId ?? throw new ArgumentNullException(nameof(typeId));
            Price = Math.Max(0, price);
            MoodGain = Math.Max(0f, moodGain);
            PlayTimeBonus = Math.Max(0f, playTimeBonus);
            MaxEffective = Math.Max(0, maxEffective);
        }

        public string TypeId { get; }

        /// <summary>İkram başına kirli gelir (₺).</summary>
        public int Price { get; }

        public float MoodGain { get; }

        /// <summary>Kalış süresine eklenen oran.</summary>
        public float PlayTimeBonus { get; }

        /// <summary>Etkisi olan en fazla ikram sayısı.</summary>
        public int MaxEffective { get; }

        /// <summary>Doygunluk (0 = hiç almadı, 1 = doydu). Masada en aç olan önce alır.</summary>
        public float Fullness(int served) => MaxEffective > 0 ? served / (float)MaxEffective : 1f + served;
    }
}
