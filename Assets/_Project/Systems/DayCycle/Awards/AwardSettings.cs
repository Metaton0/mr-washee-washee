using System;
using System.Collections.Generic;

namespace MrWashee.DayCycle
{
    /// <summary>
    /// Ödül ekranının sayıları (docs/10 "Faz 2 öneri sayıları"). <see cref="AwardsConfig"/> üretir; testler doğrudan kurar. Düz C#.
    /// </summary>
    public sealed class AwardSettings
    {
        /// <summary>Ekranda en fazla ödül (MVP dahil).</summary>
        public int MaxAwards { get; }

        /// <summary>MVP puanı: yakalanan hileci başına.</summary>
        public int MvpCheaterWeight { get; }

        /// <summary>MVP puanı: dışarı atılan NPC başına.</summary>
        public int MvpThrownOutWeight { get; }

        /// <summary>MVP puanı: yere serilen NPC başına.</summary>
        public int MvpKnockDownWeight { get; }

        /// <summary>MVP puanı: tamir edilen makine başına.</summary>
        public int MvpRepairWeight { get; }

        /// <summary>Manşet: bu kadar eşya kırıldıysa "eşyalar kırıldı" manşeti.</summary>
        public int SmashedHeadlineMinProps { get; }

        /// <summary>Manşet: bu kadar arbede olduysa "arbede" manşeti.</summary>
        public int BrawlHeadlineMinBrawls { get; }

        /// <summary>MVP'den sonra ödüllerin öncelik sırası (yalnızca kazananı olanlar gösterilir).</summary>
        public IReadOnlyList<string> Priority { get; }

        public AwardSettings(int maxAwards, int mvpCheaterWeight, int mvpThrownOutWeight, int mvpKnockDownWeight,
            int mvpRepairWeight, int smashedHeadlineMinProps, int brawlHeadlineMinBrawls, IReadOnlyList<string> priority)
        {
            if (maxAwards < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAwards));
            }

            MaxAwards = maxAwards;
            MvpCheaterWeight = mvpCheaterWeight;
            MvpThrownOutWeight = mvpThrownOutWeight;
            MvpKnockDownWeight = mvpKnockDownWeight;
            MvpRepairWeight = mvpRepairWeight;
            SmashedHeadlineMinProps = Math.Max(1, smashedHeadlineMinProps);
            BrawlHeadlineMinBrawls = Math.Max(1, brawlHeadlineMinBrawls);
            Priority = priority ?? Array.Empty<string>();
        }
    }
}
