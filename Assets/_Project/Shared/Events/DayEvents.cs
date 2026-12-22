using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Bir gün başladı. Yayıncı: <c>DayCycle</c> (yalnızca host). Gün numarası 1'den başlar
    /// ([docs/03](../../../../docs/03-gun-dongusu.md#akış)).
    /// </summary>
    public readonly struct DayStarted : IGameEvent
    {
        public int DayNumber { get; }

        /// <exception cref="ArgumentOutOfRangeException"><paramref name="dayNumber"/> 1'den küçükse.</exception>
        public DayStarted(int dayNumber)
        {
            DayNumber = DayRules.RequireDayNumber(dayNumber);
        }
    }

    /// <summary>
    /// Gün bitti ("Günü bitir", host onayıyla). Hesap ekranı ve geliştirme bu olayla başlar.
    /// Yayıncı: <c>DayCycle</c> (yalnızca host).
    /// </summary>
    public readonly struct DayEnded : IGameEvent
    {
        public int DayNumber { get; }

        /// <exception cref="ArgumentOutOfRangeException"><paramref name="dayNumber"/> 1'den küçükse.</exception>
        public DayEnded(int dayNumber)
        {
            DayNumber = DayRules.RequireDayNumber(dayNumber);
        }
    }

    /// <summary>
    /// Host olmayan bir oyuncu "Günü bitir"e bastı, host'un onayı bekleniyor (#176). Her basışta yeniden yayınlanır.
    /// Yayıncı: <c>Session</c> (yalnızca host).
    /// </summary>
    public readonly struct DayEndAsked : IGameEvent
    {
        public PlayerId Player { get; }

        public DayEndAsked(PlayerId player)
        {
            Player = player;
        }
    }

    /// <summary>
    /// Güne özel bir olay tetiklendi (ör. hileci gelsin). Dinleyen sistem (Customers, Cheating, Gang…)
    /// kendi olayını <see cref="EventId"/>'den tanır. Yayıncı: <c>DayCycle</c> (yalnızca host).
    /// </summary>
    /// <remarks>
    /// Öneri: Olay kimliği sabit metin id'dir (ör. <c>cheater_arrives</c>); tam liste ilgili sistemlerin
    /// görevlerinde netleşir, <c>DayCycle</c> kimliğin anlamını bilmez.
    /// </remarks>
    public readonly struct DayEventTriggered : IGameEvent
    {
        public int DayNumber { get; }

        public string EventId { get; }

        /// <exception cref="ArgumentOutOfRangeException"><paramref name="dayNumber"/> 1'den küçükse.</exception>
        /// <exception cref="ArgumentException"><paramref name="eventId"/> boşsa.</exception>
        public DayEventTriggered(int dayNumber, string eventId)
        {
            DayNumber = DayRules.RequireDayNumber(dayNumber);

            if (string.IsNullOrEmpty(eventId))
            {
                throw new ArgumentException("Olay kimliği boş olamaz.", nameof(eventId));
            }

            EventId = eventId;
        }
    }

    internal static class DayRules
    {
        public static int RequireDayNumber(int dayNumber)
        {
            if (dayNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(dayNumber), "Gün numarası 1'den başlar.");
            }

            return dayNumber;
        }
    }
}
