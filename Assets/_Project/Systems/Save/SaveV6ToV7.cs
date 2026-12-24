using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>Eski kayıtlarda stok ve gece düşüşünün uygulandığı gün bilinmiyor.</summary>
    public sealed class SaveV6ToV7 : ISaveMigration
    {
        /// <inheritdoc/>
        public int FromVersion => 6;

        /// <inheritdoc/>
        public void Migrate(JObject root)
        {
            if (root["state"] is JObject state)
            {
                state["orders"] ??= new JObject { ["stock"] = new JObject() };
                if (state["suspicion"] is JObject suspicion)
                {
                    suspicion["currentDay"] ??= 0;
                }
            }
        }
    }
}
