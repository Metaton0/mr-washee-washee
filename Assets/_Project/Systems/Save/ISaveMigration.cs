using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// Bir kayıt formatı sürümünden bir sonrakine geçiş (docs/19 kural 3). Ham JSON kökü üzerinde çalışır;
    /// <c>saveVersion</c>'ı <see cref="SaveMigrator"/> artırır. Yayına çıkmış migration asla silinmez.
    /// </summary>
    public interface ISaveMigration
    {
        /// <summary>Hangi sürümden (N → N+1).</summary>
        int FromVersion { get; }

        void Migrate(JObject root);
    }
}
