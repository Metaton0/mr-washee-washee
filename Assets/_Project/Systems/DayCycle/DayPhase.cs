namespace MrWashee.DayCycle
{
    /// <summary>Günün aşaması. Sayılar ağda ve kayıtta kullanılır, değiştirilmez.</summary>
    public enum DayPhase
    {
        /// <summary>Henüz gün başlamadı (oyun başı ya da iki gün arası: hesap ekranı/geliştirme).</summary>
        NotStarted = 0,

        /// <summary>Gün sürüyor.</summary>
        InProgress = 1,

        /// <summary>Gün bitti; hesap ekranı ve geliştirmeler, sonra yeni gün.</summary>
        Ended = 2
    }
}
