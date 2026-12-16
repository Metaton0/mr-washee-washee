using System.Collections.Generic;

namespace MrWashee.Networking
{
    /// <summary>
    /// FishNet'in ağdan yüklediği sahnelerin adları (lobiden "Oyunu başlat" → <c>Venue</c>). Bu sahnelerdeki ağ nesneleri
    /// bir istemciye ancak o istemci sahneyi yükleyince gösterilir (<see cref="NetworkLoadedSceneCondition"/>).
    /// Yerelde açılan sahneler (lobi, editörde doğrudan <c>Venue</c>, "Mekanı gez") listede yoktur.
    /// </summary>
    public static class NetworkLoadedScenes
    {
        private static readonly HashSet<string> Names = new HashSet<string>();

        public static void Mark(string sceneName)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                Names.Add(sceneName);
            }
        }

        public static bool Contains(string sceneName) => sceneName != null && Names.Contains(sceneName);

        public static void Clear() => Names.Clear();
    }
}
