namespace MrWashee.Suspicion
{
    /// <summary>Şüphe eşik durumları ([docs/10](../../../../docs/10-denge.md#eşikler-ve-sivil-polis-sıklığı)).</summary>
    public enum SuspicionLevel
    {
        /// <summary>0-19: sakin.</summary>
        Calm = 0,

        /// <summary>20-49: göz var.</summary>
        Watched = 1,

        /// <summary>50-79: takip.</summary>
        Tailed = 2,

        /// <summary>80-99: sıcak.</summary>
        Hot = 3,

        /// <summary>100: dolu, rüşvet dönemi.</summary>
        Full = 4,
    }
}
