using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>Sarf malzemesinin açık paketi kayda girdi. Eski kayıtta açık paket yok; el değmemiş stok aynen kalır.</summary>
    public sealed class SaveV7ToV8 : ISaveMigration
    {
        /// <inheritdoc/>
        public int FromVersion => 7;

        /// <inheritdoc/>
        public void Migrate(JObject root)
        {
            if (root["state"]?["orders"] is JObject orders)
            {
                orders["open"] ??= new JObject();
            }
        }
    }
}
