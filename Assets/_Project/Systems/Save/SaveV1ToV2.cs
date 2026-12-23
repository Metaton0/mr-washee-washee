using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// v1 → v2 (#143, docs/26 §3): <c>state.venue</c> eklendi (açılan odalar, build modu yerleşimleri, yerleşmemiş eşyalar).
    /// Eski kayda varsayılan yerleşim yazılır: oda yok, yerleşim yok, eşya yok (demo mekanı olduğu gibi).
    /// Var olan <c>state.venue</c>'ye dokunulmaz.
    /// </summary>
    public sealed class SaveV1ToV2 : ISaveMigration
    {
        public const string VenueKey = "venue";

        public int FromVersion => 1;

        public void Migrate(JObject root)
        {
            if (!(root["state"] is JObject state))
            {
                state = new JObject();
                root["state"] = state;
            }

            if (state[VenueKey] is JObject)
            {
                return;
            }

            state[VenueKey] = new JObject
            {
                ["rooms"] = new JArray(),
                ["placements"] = new JArray(),
                ["inventory"] = new JArray()
            };
        }
    }
}
