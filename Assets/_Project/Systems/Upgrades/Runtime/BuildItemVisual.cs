using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Upgrades
{
    /// <summary>Sahnedeki yerleşmiş eşya (greybox kutu). Fizik engel denetimi bunları yok sayar (mantık zaten bilir).</summary>
    public sealed class BuildItemVisual : MonoBehaviour
    {
        public int PlacementId { get; private set; }

        private BuildPlacement _last;
        private bool _placed;

        public static BuildItemVisual Create(Transform parent, int placementId, BuildConfig.ItemEntry entry)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Build_" + entry.id + "_" + placementId;
            go.transform.SetParent(parent, false);
            if (entry.material != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = entry.material;
            }

            var visual = go.AddComponent<BuildItemVisual>();
            visual.PlacementId = placementId;
            // Müşteri yürüme yüzeyi yeniden kurulunca etrafından dolaşsın.
            go.AddComponent<NavMeshObstacle>().carving = false;
            return visual;
        }

        /// <summary>Konumu yerleşime göre ayarlar; değiştiyse <c>true</c>.</summary>
        public bool Place(BuildConfig config, BuildConfig.ItemEntry entry, BuildPlacement placement)
        {
            if (_placed && _last.X == placement.X && _last.Z == placement.Z && _last.Rotation == placement.Rotation)
            {
                return false;
            }

            _placed = true;
            _last = placement;
            Pose(transform, config, entry, placement);
            return true;
        }

        /// <summary>Kutuyu hücrelerin ortasına, zemine oturtur.</summary>
        public static void Pose(Transform target, BuildConfig config, BuildConfig.ItemEntry entry, BuildPlacement placement)
        {
            var spec = new BuildItemSpec(entry.id, entry.price, entry.widthCells, entry.depthCells);
            var cells = spec.Footprint(placement.X, placement.Z, placement.Rotation);
            var size = config.CellSize;
            var center = new Vector3((cells.MinX + cells.MaxX) * 0.5f * size, entry.size.y * 0.5f, (cells.MinZ + cells.MaxZ) * 0.5f * size);
            target.SetPositionAndRotation(center, Quaternion.Euler(0f, placement.Rotation * 90f, 0f));
            target.localScale = entry.size;
        }
    }
}
