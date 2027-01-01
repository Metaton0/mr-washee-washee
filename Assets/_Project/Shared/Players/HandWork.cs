using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>Oyuncunun bir aletle yaptığı iş: hangi alet, nerede (dünya).</summary>
    public readonly struct HandJob
    {
        public HandJob(string tool, Vector3 point, Vector3 normal)
        {
            Tool = tool;
            Point = point;
            Normal = normal;
        }

        public string Tool { get; }

        /// <summary>Aletin değdiği yer (ör. makinenin vidası).</summary>
        public Vector3 Point { get; }

        /// <summary>Yüzeyden oyuncuya bakan yön.</summary>
        public Vector3 Normal { get; }
    }

    /// <summary>
    /// Oyuncuların elindeki süren işler (ör. makine tamiri), bu makinede. Yalnızca görünüş: kimin ne yaptığını ilgili sistem
    /// ağdan bilir ve buraya yazar, oyuncunun elleri buradan okur. Bir oyuncunun aynı anda birden çok işi olabilir
    /// (iki makinenin tamiri birlikte sürer); eller yakındakinde görünür.
    /// </summary>
    public static class HandWork
    {
        /// <summary>İngiliz anahtarı (makine tamiri).</summary>
        public const string Wrench = "wrench";

        private static readonly Dictionary<object, KeyValuePair<int, HandJob>> Jobs = new Dictionary<object, KeyValuePair<int, HandJob>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Jobs.Clear();

        /// <summary>İş başladı. <paramref name="source"/> işin yapıldığı nesne (ör. makine); her nesnede tek iş olur.</summary>
        public static void Begin(object source, int player, HandJob job) => Jobs[source] = new KeyValuePair<int, HandJob>(player, job);

        public static void End(object source) => Jobs.Remove(source);

        /// <summary>Oyuncunun <paramref name="from"/> noktasına en yakın işi.</summary>
        public static bool TryGetNearest(int player, Vector3 from, out HandJob job)
        {
            job = default;
            var best = float.MaxValue;
            foreach (var entry in Jobs.Values)
            {
                var distance = (entry.Value.Point - from).sqrMagnitude;
                if (entry.Key != player || distance >= best)
                {
                    continue;
                }

                best = distance;
                job = entry.Value;
            }

            return best < float.MaxValue;
        }
    }
}
