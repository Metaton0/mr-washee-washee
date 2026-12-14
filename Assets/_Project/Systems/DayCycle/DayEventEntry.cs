using System;
using UnityEngine;

namespace MrWashee.DayCycle
{
    /// <summary>
    /// Gün içinde bir olayın tetikleneceği an. <c>EventId</c> sabit metin id'dir (ör. <c>cheater_arrives</c>).
    /// </summary>
    /// <remarks>
    /// Öneri: Kimliğin anlamını <c>DayCycle</c> bilmez; <c>DayEventTriggered</c> ile yayınlar, ilgili sistem
    /// (Customers, Cheating, Gang…) kendi kimliğini tanır. Kimlik listesi o sistemlerin görevlerinde netleşir.
    /// </remarks>
    [Serializable]
    public sealed class DayEventEntry
    {
        [Tooltip("Gün başlayalı kaç saniye sonra tetiklenir.")]
        [Min(0f)] [SerializeField] private float _timeSeconds;

        [Tooltip("Sabit metin id (ör. cheater_arrives).")]
        [SerializeField] private string _eventId = "";

        public float TimeSeconds => _timeSeconds;

        public string EventId => _eventId;

        /// <summary>Unity serileştirmesi için.</summary>
        public DayEventEntry()
        {
        }

        /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeSeconds"/> negatifse.</exception>
        /// <exception cref="ArgumentException"><paramref name="eventId"/> boşsa.</exception>
        public DayEventEntry(float timeSeconds, string eventId)
        {
            if (timeSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(timeSeconds), "Olay zamanı negatif olamaz.");
            }

            if (string.IsNullOrEmpty(eventId))
            {
                throw new ArgumentException("Olay kimliği boş olamaz.", nameof(eventId));
            }

            _timeSeconds = timeSeconds;
            _eventId = eventId;
        }
    }
}
