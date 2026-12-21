using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.DayCycle
{
    /// <summary>
    /// Gün sonu ödül ekranının ayarları (docs/27, sayılar docs/10 "Faz 2 öneri sayıları"). Kodda sayı yok.
    /// </summary>
    [CreateAssetMenu(fileName = "AwardsConfig", menuName = "MrWashee/DayCycle/Awards Config")]
    public sealed class AwardsConfig : ScriptableObject
    {
        [Tooltip("Ekranda en fazla ödül (MVP dahil).")]
        [Min(1)][SerializeField] private int _maxAwards = 6;

        [Tooltip("MVP puanı: yakalanan hileci başına.")]
        [Min(0)][SerializeField] private int _mvpCheaterWeight = 3;

        [Tooltip("MVP puanı: dışarı atılan NPC başına.")]
        [Min(0)][SerializeField] private int _mvpThrownOutWeight = 2;

        [Tooltip("MVP puanı: yere serilen NPC başına.")]
        [Min(0)][SerializeField] private int _mvpKnockDownWeight = 1;

        [Tooltip("MVP puanı: tamir edilen makine başına.")]
        [Min(0)][SerializeField] private int _mvpRepairWeight = 1;

        [Tooltip("Bu kadar eşya kırıldıysa manşet \"eşyalar kırıldı\" olur.")]
        [Min(1)][SerializeField] private int _smashedHeadlineMinProps = 3;

        [Tooltip("Bu kadar arbede olduysa manşet \"arbede\" olur.")]
        [Min(1)][SerializeField] private int _brawlHeadlineMinBrawls = 3;

        [Tooltip("MVP'den sonra ödüllerin sırası (sabit id'ler, AwardIds). Kazananı olmayan atlanır.")]
        [SerializeField]
        private List<string> _priority = new List<string>
        {
            AwardIds.CheatHunter,
            AwardIds.Brawler,
            AwardIds.Bouncer,
            AwardIds.Breaker,
            AwardIds.BigLoser,
            AwardIds.Fixer,
            AwardIds.Zen
        };

        public AwardSettings CreateSettings() => new AwardSettings(_maxAwards, _mvpCheaterWeight, _mvpThrownOutWeight,
            _mvpKnockDownWeight, _mvpRepairWeight, _smashedHeadlineMinProps, _brawlHeadlineMinBrawls, _priority.ToArray());
    }
}
