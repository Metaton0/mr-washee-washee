using System;

namespace MrWashee.Audio
{
    /// <summary>
    /// Perde boğukluğu hesabı ([docs/22](../../../../docs/22-muzik-ve-ses.md#atmosfer-yönü-öneri)). Düz C#.
    /// Perde önünde (çamaşırhane) arka müzik low-pass'li, perdeden geçince net.
    /// </summary>
    /// <remarks>
    /// Öneri: Perde şu an açılıp kapanan bir nesne değil, bir geçiş (<c>CurtainPassage</c>). Bu yüzden "açıklık"
    /// dinleyicinin perdeye göre derinliğinden hesaplanır: perdenin <paramref name="blendWidth"/> kadar önünde 0
    /// (boğuk), aynı kadar arkasında 1 (net), arada yumuşak geçiş.
    /// </remarks>
    public static class CurtainMuffle
    {
        /// <param name="depthBehindCurtain">Dinleyicinin perde düzlemine göre derinliği (m); pozitif = gazino tarafı.</param>
        /// <param name="blendWidth">Geçişin yarı genişliği (m), pozitif.</param>
        /// <returns>0 (tam boğuk) ile 1 (net) arası.</returns>
        public static float Openness(float depthBehindCurtain, float blendWidth)
        {
            if (float.IsNaN(depthBehindCurtain))
            {
                return 0f;
            }

            if (blendWidth <= 0f)
            {
                return depthBehindCurtain >= 0f ? 1f : 0f;
            }

            var t = (depthBehindCurtain + blendWidth) / (2f * blendWidth);
            return Math.Min(1f, Math.Max(0f, t));
        }

        /// <summary>
        /// Geçit kapısı hesaba katılmış açıklık (docs/26): kapı açıkken çamaşırhaneden de en az
        /// <paramref name="openAudibility"/> kadar duyulur; kapalıyken yalnızca derinlik.
        /// </summary>
        public static float Openness(float depthBehindCurtain, float blendWidth, bool passageOpen, float openAudibility)
        {
            var byDepth = Openness(depthBehindCurtain, blendWidth);
            return passageOpen ? Math.Max(byDepth, Math.Min(1f, Math.Max(0f, openAudibility))) : byDepth;
        }

        /// <summary>
        /// Açıklığa göre kesim frekansı. Kulak frekansı logaritmik duyduğu için iki uç arasında logaritmik
        /// ara değer alınır.
        /// </summary>
        public static float CutoffHz(float openness, float closedHz, float openHz)
        {
            if (closedHz <= 0f || openHz <= 0f)
            {
                throw new ArgumentOutOfRangeException(closedHz <= 0f ? nameof(closedHz) : nameof(openHz), "Frekans pozitif olmalı.");
            }

            var t = float.IsNaN(openness) ? 0f : Math.Min(1f, Math.Max(0f, openness));
            var logClosed = Math.Log(closedHz);
            var logOpen = Math.Log(openHz);
            return (float)Math.Exp(logClosed + ((logOpen - logClosed) * t));
        }
    }
}
