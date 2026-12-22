using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.OldMan
{
    /// <summary>
    /// Bir ziyaretin mantıkta kullanılan değerleri, düz C#. Veri <see cref="OldManVisitDefinition"/>'dan gelir;
    /// yeni ipucu eklemek kod değil, yeni bir tanım dosyasıdır.
    /// </summary>
    public sealed class OldManVisitSpec
    {
        /// <param name="visitId">Sabit metin id (kayıtta bu durur), ör. <c>day1_keys</c>.</param>
        /// <param name="triggerDay">Bu günün başında gelir (1+). 0: gün başı yok, yalnızca <paramref name="triggerEventId"/>.</param>
        /// <param name="triggerEventId">Bu gün olayı (<see cref="DayEventTriggered"/>) gelince gelir. Boş: yalnızca gün başı.
        /// İkisi de verilirse yalnızca o günün olayında gelir.</param>
        /// <param name="lineKeys"><c>OldMan</c> tablosundaki cümle anahtarları, sırayla.</param>
        /// <param name="noteKey">Deftere yazılacak ipucu/görev anahtarı; boş olabilir.</param>
        /// <param name="givesKeys">Konuşma bitince anahtarları verir (1. gün).</param>
        /// <param name="requiredFact">Yalnızca bu hikaye bilgisi doğruysa gelir (<see cref="StoryFacts"/>), ör. <c>gang.paid</c>. Boş: her zaman.</param>
        public OldManVisitSpec(string visitId, int triggerDay, string triggerEventId, IReadOnlyList<string> lineKeys, string noteKey, bool givesKeys, string requiredFact = null)
        {
            if (string.IsNullOrEmpty(visitId))
            {
                throw new ArgumentException("Ziyaret kimliği boş olamaz.", nameof(visitId));
            }

            if (triggerDay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(triggerDay), "Gün negatif olamaz.");
            }

            if (triggerDay == 0 && string.IsNullOrEmpty(triggerEventId))
            {
                throw new ArgumentException($"'{visitId}': gün ya da gün olayı verilmeli.", nameof(triggerEventId));
            }

            if (lineKeys == null || lineKeys.Count == 0)
            {
                throw new ArgumentException($"'{visitId}': en az bir cümle olmalı.", nameof(lineKeys));
            }

            foreach (var key in lineKeys)
            {
                if (!TextKey.IsValid(key))
                {
                    throw new ArgumentException($"'{visitId}': geçersiz cümle anahtarı '{key}'.", nameof(lineKeys));
                }
            }

            if (!string.IsNullOrEmpty(noteKey) && !TextKey.IsValid(noteKey))
            {
                throw new ArgumentException($"'{visitId}': geçersiz not anahtarı '{noteKey}'.", nameof(noteKey));
            }

            VisitId = visitId;
            TriggerDay = triggerDay;
            TriggerEventId = string.IsNullOrEmpty(triggerEventId) ? null : triggerEventId;
            LineKeys = new List<string>(lineKeys).AsReadOnly();
            NoteKey = string.IsNullOrEmpty(noteKey) ? null : noteKey;
            GivesKeys = givesKeys;
            RequiredFact = string.IsNullOrEmpty(requiredFact) ? null : requiredFact;
        }

        public string VisitId { get; }

        public int TriggerDay { get; }

        public string TriggerEventId { get; }

        public IReadOnlyList<string> LineKeys { get; }

        public string NoteKey { get; }

        public bool GivesKeys { get; }

        /// <summary>Gelmesi için doğru olması gereken hikaye bilgisi; koşulsuzsa <c>null</c>.</summary>
        public string RequiredFact { get; }

        /// <summary>Gün başında mı geliyor (olay beklemeden)?</summary>
        public bool ArrivesAtDayStart(int day) => TriggerEventId == null && TriggerDay == day;

        /// <summary>Bu gün olayıyla mı geliyor?</summary>
        public bool ArrivesOnEvent(int day, string eventId) =>
            TriggerEventId != null &&
            string.Equals(TriggerEventId, eventId, StringComparison.Ordinal) &&
            (TriggerDay == 0 || TriggerDay == day);
    }
}
