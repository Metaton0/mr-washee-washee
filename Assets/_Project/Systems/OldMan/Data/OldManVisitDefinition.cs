using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.OldMan
{
    /// <summary>
    /// Yaşlı adamın bir ziyareti: ne zaman gelir, ne der, deftere ne yazar. Yeni ipucu/görev eklemek için kod değil
    /// bu dosyadan yenisi (<c>Create > MrWashee > OldMan > Visit</c>) + <c>OldMan</c> tablosuna metin + <see cref="OldManConfig"/> listesine ekleme.
    /// </summary>
    [CreateAssetMenu(fileName = "OldManVisit", menuName = "MrWashee/OldMan/Visit")]
    public sealed class OldManVisitDefinition : ScriptableObject
    {
        [Tooltip("Sabit metin id (kayıtta bu durur), ör. day1_keys. Değiştirme.")]
        [SerializeField] private string _visitId = "";

        [Tooltip("Bu günün başında gelir. 0: yalnızca gün olayıyla.")]
        [Min(0)] [SerializeField] private int _triggerDay;

        [Tooltip("Bu gün olayı (DayDefinition) gelince gelir. Boş: gün başında.")]
        [SerializeField] private string _triggerEventId = "";

        [Tooltip("OldMan tablosundaki cümle anahtarları, sırayla (oldman.<ziyaret>.<cümle>).")]
        [SerializeField] private List<string> _lineKeys = new List<string>();

        [Tooltip("Deftere ('Notlar') yazılacak ipucu/görev anahtarı. Boş olabilir.")]
        [SerializeField] private string _noteKey = "";

        [Tooltip("Konuşma bitince anahtarları verir (1. gün).")]
        [SerializeField] private bool _givesKeys;

        [Tooltip("Yalnızca bu hikaye bilgisi doğruysa gelir (StoryFacts), ör. gang.paid. Boş: her zaman.")]
        [SerializeField] private string _requiredFact = "";

        public string VisitId => _visitId;

        public OldManVisitSpec ToSpec() => new OldManVisitSpec(_visitId, _triggerDay, _triggerEventId, _lineKeys, _noteKey, _givesKeys, _requiredFact);
    }
}
