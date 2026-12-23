using System;
using System.Collections.Generic;

namespace MrWashee.Venue
{
    /// <summary>
    /// Duvarı yıkılıp açılan odalar (#155). Hangisinin açık olduğunu Upgrades (build modu) belirler ve duvarı kaldırırken buraya
    /// yazar; mekandakiler (ör. kedi) kapalı odaya yürümemek için buradan okur. Oyun yokken duvarlar durur: hepsi kapalı.
    /// Düz C#.
    /// </summary>
    public static class VenueRoomState
    {
        private static readonly HashSet<string> Open = new HashSet<string>(StringComparer.Ordinal);

        public static bool IsOpen(string roomId) => roomId != null && Open.Contains(roomId);

        /// <summary>Açık odaların tamamını değiştirir.</summary>
        public static void Set(IEnumerable<string> roomIds)
        {
            Open.Clear();
            if (roomIds == null)
            {
                return;
            }

            foreach (var id in roomIds)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    Open.Add(id);
                }
            }
        }

        /// <summary>Oturum kapanınca: hepsi yeniden kapalı.</summary>
        public static void Reset() => Open.Clear();
    }
}
