using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// v4 → v5 (#156, docs/26 §6): eşyalar ve odalar artık seviyeli (1 köhne, 2 düzgün, 3 Cozy), yeni oyun köhne başlar.
    /// Eski kayıtta mekan Cozy göründüğü için <c>state.venue.tierDefault = 3</c> yazılır: oyuncunun gördüğü mekan kötüleşmez.
    /// Alan zaten varsa dokunulmaz.
    /// </summary>
    public sealed class SaveV4ToV5 : ISaveMigration
    {
        public const string VenueKey = "venue";
        public const string TierDefaultKey = "tierDefault";
        public const int OldSaveTier = 3;

        public int FromVersion => 4;

        public void Migrate(JObject root)
        {
            if (!(root["state"] is JObject state))
            {
                state = new JObject();
                root["state"] = state;
            }

            if (!(state[VenueKey] is JObject venue))
            {
                venue = new JObject();
                state[VenueKey] = venue;
            }

            if (venue[TierDefaultKey] == null)
            {
                venue[TierDefaultKey] = OldSaveTier;
            }
        }
    }
}
