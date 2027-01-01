using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Tables
{
    /// <summary>
    /// Hileci ayarları ([docs/11](../../../../../docs/11-npc.md#hileciler) öneri değerleri). Para (el konan, ceza)
    /// <see cref="EconomyConfig"/>'te. Kodda sayı yoktur.
    /// </summary>
    [CreateAssetMenu(fileName = "CheatingConfig", menuName = "MrWashee/Tables/Cheating Config")]
    public sealed class CheatingConfig : ScriptableObject
    {
        [Tooltip("Yöntem havuzu (docs/11: 5).")]
        [SerializeField] private CheatMethodDefinition[] _methodPool = new CheatMethodDefinition[0];

        [Tooltip("Her oyunda tohumla seçilen yöntem sayısı (docs/11: 3).")]
        [Min(1)] [SerializeField] private int _methodsPerRun = 3;

        [Tooltip("Hileci olabilen müşteri tipleri (eski müşteri).")]
        [SerializeField] private string[] _eligibleTypeIds = { "regular" };

        [Tooltip("Rastgele hilecinin başladığı gün (docs/11: 3).")]
        [Min(1)] [SerializeField] private int _firstRandomDay = 3;

        [Tooltip("Oturan eski müşterinin hileci olma olasılığı (docs/11: %10).")]
        [Range(0f, 1f)] [SerializeField] private float _randomChance = 0.1f;

        [Tooltip("Hile tespitçisi rolü boşsa olasılık çarpanı (docs/10: 0,5).")]
        [Min(0f)] [SerializeField] private float _emptySpotterChanceMultiplier = 0.5f;

        [Tooltip("Senaryolu hilecinin gün olayı id'si (DayDefinition olay listesinde).")]
        [SerializeField] private string _scriptedEventId = "cheater_arrives";

        [Tooltip("İşaret aralığı alt sınırı (sn, docs/11: 8).")]
        [Min(0.1f)] [SerializeField] private float _signIntervalMin = 8f;

        [Tooltip("İşaret aralığı üst sınırı (sn, docs/11: 15).")]
        [Min(0.1f)] [SerializeField] private float _signIntervalMax = 15f;

        [Tooltip("İşaretin görünme süresi (sn, docs/11: 1,5).")]
        [Min(0.1f)] [SerializeField] private float _signDuration = 1.5f;

        [Tooltip("Senaryolu (öğretici) hilecinin aralık çarpanı. Öneri: 0,5 (işareti sık gösterir).")]
        [Min(0.05f)] [SerializeField] private float _tutorialIntervalMultiplier = 0.5f;

        [Tooltip("İşaret görülmeden suçlanan hilecinin aralık çarpanı (docs/11: 2).")]
        [Min(1f)] [SerializeField] private float _deniedIntervalMultiplier = 2f;

        [Tooltip("İşareti gördükten sonra yakalama süresi (sn, docs/11: 4).")]
        [Min(0f)] [SerializeField] private float _catchWindowSeconds = 4f;

        [Tooltip("Aynı süre, hile tespitçisi için (sn). Öneri: 6.")]
        [Min(0f)] [SerializeField] private float _spotterCatchWindowSeconds = 6f;

        [Tooltip("İşareti görme mesafesi (m, docs/11: 6).")]
        [Min(0.1f)] [SerializeField] private float _sightRange = 6f;

        [Tooltip("Bakıyor sayılan açı, bakış yönünden (derece). Öneri: 20.")]
        [Range(1f, 90f)] [SerializeField] private float _sightHalfAngle = 20f;

        [Tooltip("Görüş taraması sıklığı (sn, host).")]
        [Min(0.02f)] [SerializeField] private float _sightCheckSeconds = 0.1f;

        [Tooltip("Görüş hedefi: müşterinin yerden yüksekliği (m).")]
        [Min(0f)] [SerializeField] private float _sightTargetHeight = 1.1f;

        public float SightCheckSeconds => _sightCheckSeconds;
        public float SightTargetHeight => _sightTargetHeight;
        public IReadOnlyList<CheatMethodDefinition> MethodPool => _methodPool;

        public CheatingRules CreateRules(EconomyConfig economy)
        {
            var methods = new List<CheatMethod>(_methodPool.Length);
            foreach (var definition in _methodPool)
            {
                if (definition != null)
                {
                    methods.Add(definition.CreateMethod());
                }
            }

            return new CheatingRules(
                methods, _methodsPerRun, _eligibleTypeIds, _firstRandomDay, _randomChance, _emptySpotterChanceMultiplier,
                _scriptedEventId, _signIntervalMin, _signIntervalMax, _signDuration, _tutorialIntervalMultiplier,
                _deniedIntervalMultiplier, _catchWindowSeconds, _sightRange, _sightHalfAngle,
                economy != null ? economy.CaughtCheaterBounty : 0,
                economy != null ? economy.UncaughtCheaterPenalty : 0,
                _spotterCatchWindowSeconds);
        }

        public TableCheating CreateCheating(EconomyConfig economy, EventBus bus, CasinoTables tables, Treasury treasury, IRoleService roles, RunSeed seed) =>
            new TableCheating(CreateRules(economy), bus, tables, treasury, roles, seed);
    }
}
