using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Customers
{
    /// <summary>
    /// Mekanın NavMesh'i host'ta, alt sahneler yüklenince çalışma anında kurulur. Venue prefab'larına dokunulmaz;
    /// ağ nesneleri (oyuncular, müşteriler) engel sayılmaz. &gt; Öneri: mekan büyüyünce bake'li bir yüzeye geçilebilir.
    /// </summary>
    public static class RuntimeNavMesh
    {
        /// <summary>Kurulan NavMesh'in üçgen sayısı 0 değilse <c>true</c>. Eski veri kaldırılıp yenisi eklenir.</summary>
        public static bool Build(Bounds bounds, float agentRadius, ref NavMeshDataInstance instance)
        {
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(IsNetworked);

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = agentRadius;
            // Tabure ve bank gibi alçak mobilyanın üstüne çıkmasın: yalnızca eşik kadar basamak (varsayılan 0,75 m idi).
            settings.agentClimb = 0.2f;
            settings.agentHeight = 1.8f;
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data == null)
            {
                return false;
            }

            if (instance.valid)
            {
                instance.Remove();
            }

            instance = NavMesh.AddNavMeshData(data);
            var triangulation = NavMesh.CalculateTriangulation();
            return instance.valid && triangulation.indices != null && triangulation.indices.Length > 0;
        }

        private static bool IsNetworked(NavMeshBuildSource source) =>
            source.component != null && source.component.GetComponentInParent<NetworkObject>() != null;
    }
}
