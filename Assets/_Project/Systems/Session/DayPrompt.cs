using System;

namespace MrWashee.Session
{
    /// <summary>Gün düğmesinin yazısı ve "onay bekliyor" atışı.</summary>
    public static class DayPrompt
    {
        public const string StartKey = "session.prompt.start_day";
        public const string EndKey = "session.prompt.end_day";

        /// <summary>Host'a: başka bir oyuncu günü bitirmek istiyor.</summary>
        public const string ApproveKey = "session.prompt.end_day_approve";

        /// <summary>Diğerlerine: host'un onayı bekleniyor.</summary>
        public const string WaitingKey = "session.prompt.end_day_waiting";

        public static string KeyFor(bool dayRunning, bool asked, bool isHost)
        {
            if (!dayRunning)
            {
                return StartKey;
            }

            return !asked ? EndKey : isHost ? ApproveKey : WaitingKey;
        }

        /// <summary>0 (sönük) ile 1 (tepe) arasında yumuşak atış.</summary>
        public static float Pulse(float seconds, float perSecond) =>
            0.5f - (0.5f * (float)Math.Cos(seconds * perSecond * 2d * Math.PI));
    }
}
