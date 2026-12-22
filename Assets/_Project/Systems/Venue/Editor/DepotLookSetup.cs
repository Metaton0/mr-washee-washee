using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Deponun görünüşü (docs/17, tekrar çalıştırılabilir): <c>Laundromat.prefab</c>'daki düz raf ve koli kutularının çizimini
    /// kapatır (çarpıştırıcıları kalır), yerlerine dolu rafları, kazanı, kayıp çorap panosunu ve bir lamba kurar.
    /// Oynanışa dokunmaz.
    /// </summary>
    public static class DepotLookSetup
    {
        public const string PrefabPath = "Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab";
        public const string LookName = "DepotLook";

        private static readonly string[] Boxes = { "Shelf_1", "Shelf_2", "Shelf_3", "Parcel_1", "Parcel_2" };

        [MenuItem("MrWashee/Kurulum/Depo görünüşü")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels("Depot_");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var depot = root.transform.Find("Depot");
                var old = depot != null ? depot.Find(LookName) : null;
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                var look = new GameObject(LookName).transform;
                look.SetParent(depot, false);
                look.position = Vector3.zero;
                foreach (var r in depot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (System.Array.IndexOf(Boxes, r.name) < 0)
                    {
                        continue;
                    }

                    r.enabled = false;
                    // Raf kutusunun yerine, tabanı yere oturan model; önü odaya bakar.
                    var floor = new Vector3(r.transform.position.x, 0f, r.transform.position.z);
                    switch (r.name)
                    {
                        case "Shelf_3":
                            Model(look, "Depot_ShelfLong", floor, 180f);
                            break;
                        case "Shelf_1":
                        case "Shelf_2":
                            Model(look, "Depot_ShelfShort", floor, 90f);
                            break;
                        case "Parcel_1":
                            Model(look, "Depot_Parcels", floor, 200f);
                            break;
                    }
                }

                var boiler = Model(look, "Depot_Boiler", BoilerSpot, 180f).gameObject.AddComponent<CapsuleCollider>();
                boiler.center = new Vector3(0f, 0.9f, 0f);
                boiler.height = 1.8f;
                boiler.radius = 0.4f;
                Model(look, "Depot_SockWall", SockWallSpot, 0f);
                // Tavandaki tek floresan soldaki yarıya yetmiyordu.
                Lamp(look, "Light_Socks", SockWallSpot + new Vector3(0f, 1.1f, 1.3f), new Color(1f, 0.82f, 0.58f), 1.5f, 4.2f);
                Lamp(look, "Light_Shelves", new Vector3(-4.3f, 2.5f, 12f), new Color(1f, 0.82f, 0.58f), 1.6f, 4f);
                Lamp(look, "Light_Boiler", BoilerSpot + new Vector3(0f, 0.75f, -0.7f), new Color(1f, 0.45f, 0.18f), 0.8f, 1.8f);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Debug.Log("[DepotLookSetup] Tamam");
        }

        // Dönen dolabın açılınca süpürdüğü alanın (x 1,9-2,4) solunda kalır.
        private static readonly Vector3 BoilerSpot = new Vector3(0.75f, 0f, 13.55f);
        private static readonly Vector3 SockWallSpot = new Vector3(-2.2f, 1.62f, 10.2f);

        private static void Lamp(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
        }

        /// <summary>FBX kökünün kendi dönüşü bozulmasın diye model bir ara nesnenin altında durur.</summary>
        private static Transform Model(Transform parent, string model, Vector3 position, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(model));
            var pivot = new GameObject(model).transform;
            pivot.SetParent(parent, false);
            pivot.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (asset == null)
            {
                Debug.LogError("[DepotLookSetup] Model yok: " + model);
                return pivot;
            }

            foreach (var r in ((GameObject)PrefabUtility.InstantiatePrefab(asset, pivot)).GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            return pivot;
        }
    }
}
