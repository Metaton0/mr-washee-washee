using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// v2 → v3 (#144, docs/28): <c>state.debt</c> eklendi (büyük mafya vadesi). Eski kayda varsayılan yazılır: vade henüz haber
    /// verilmedi, ilk vade sırada, kalan yok, ödenemeyen yok, yaptırım yok. Haber günü geçmiş eski bir kayıtta haber sıradaki gün
    /// sonunda verilir. Var olan <c>state.debt</c>'ye dokunulmaz.
    /// </summary>
    public sealed class SaveV2ToV3 : ISaveMigration
    {
        public const string DebtKey = "debt";

        public int FromVersion => 2;

        public void Migrate(JObject root)
        {
            if (!(root["state"] is JObject state))
            {
                state = new JObject();
                root["state"] = state;
            }

            if (state[DebtKey] is JObject)
            {
                return;
            }

            state[DebtKey] = new JObject
            {
                ["announced"] = false,
                ["index"] = 0,
                ["carry"] = 0,
                ["strikes"] = 0,
                ["lost"] = false,
                ["penalty"] = string.Empty,
                ["penaltyUntil"] = 0
            };
        }
    }
}
