using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Çamaşırhanenin boş ortasına dekor (docs/17, tekrar çalıştırılabilir): yuvarlak bekleme adası ve tavana asılı iki
    /// çamaşır askısı. Kedinin durakları, yaşlı adamın ve çetenin yerleri, kapı-tezgah-depo yolu boş kalır. Oynanışa dokunmaz.
    /// </summary>
    public static class LaundromatCenterSetup
    {
        public const string PrefabPath = "Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab";
        public const string LookName = "CenterLook";
        public const string IslandName = "Laundromat_Island";
        public const string AirerName = "CeilingAirer";

        private const float SeatHeight = 0.45f;
        private const float SeatWidth = 1.64f;
        private const float CatDetourRadius = 1.05f;
        private const float DrumRadius = 0.42f;
        private const float DrumHeight = 1.55f;

        private static readonly Vector3 IslandSpot = new Vector3(0f, 0f, 6f);

        // Vantilatörün (x 0, z 4,5) ve floresanların (x 0) iki yanı. Soldaki ara duvarın (#155) arkasında, bekleme köşesinin üstünde.
        private static readonly Vector3[] AirerSpots = { new Vector3(-4.35f, 3.2f, 5.9f), new Vector3(3f, 3.2f, 5.9f) };

        [MenuItem("MrWashee/Kurulum/Çamaşırhane ortası")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels(IslandName);
            CozyKitSetup.PrepareModels(AirerName);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var old = root.transform.Find(LookName);
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                var look = new GameObject(LookName).transform;
                look.SetParent(root.transform, false);
                look.position = Vector3.zero;

                AddIslandColliders(Model(look, IslandName, IslandSpot, ShadowCastingMode.On));
                foreach (var spot in AirerSpots)
                {
                    Model(look, AirerName, spot, ShadowCastingMode.Off);
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            WriteCatObstacle();
            Debug.Log("[LaundromatCenterSetup] Tamam");
        }

        /// <summary>Kurulu askıları yerine çeker (<see cref="AirerSpots"/>); öbür dekora dokunmaz.</summary>
        public static void PlaceAirers(Transform root)
        {
            var next = 0;
            foreach (Transform item in root.Find(LookName))
            {
                if (item.name == AirerName && next < AirerSpots.Length)
                {
                    item.position = AirerSpots[next++];
                }
            }
        }

        /// <summary>Kedi düz çizgide yürür; adanın içinden geçmesin diye engel listesinin başına yazılır (ötekilere dokunmaz).</summary>
        private static void WriteCatObstacle()
        {
            var config = new SerializedObject(AssetDatabase.LoadAssetAtPath<CatConfig>(CatSetup.ConfigPath));
            var list = config.FindProperty("_obstacles");
            list.arraySize = Mathf.Max(1, list.arraySize);
            var item = list.GetArrayElementAtIndex(0);
            item.FindPropertyRelative("_position").vector3Value = IslandSpot;
            item.FindPropertyRelative("_radius").floatValue = CatDetourRadius;
            config.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(config.targetObject);
        }

        /// <summary>Yuvarlak minder dört döndürülmüş kutuyla (sekizgen), tambur kapsülle.</summary>
        private static void AddIslandColliders(Transform island)
        {
            var side = SeatWidth * Mathf.Tan(Mathf.PI / 8f);
            for (var i = 0; i < 4; i++)
            {
                var part = new GameObject("Seat_" + (i + 1)).transform;
                part.SetParent(island, false);
                part.localRotation = Quaternion.Euler(0f, 45f * i, 0f);
                var box = part.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, SeatHeight / 2f, 0f);
                box.size = new Vector3(SeatWidth, SeatHeight, side);
            }

            var drum = island.gameObject.AddComponent<CapsuleCollider>();
            drum.center = new Vector3(0f, DrumHeight / 2f, 0f);
            drum.radius = DrumRadius;
            drum.height = DrumHeight;
        }

        /// <summary>FBX kökünün kendi dönüşü bozulmasın diye model bir ara nesnenin altında durur.</summary>
        private static Transform Model(Transform parent, string model, Vector3 position, ShadowCastingMode shadows)
        {
            var pivot = new GameObject(model).transform;
            pivot.SetParent(parent, false);
            pivot.position = position;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(model));
            if (asset == null)
            {
                Debug.LogError("[LaundromatCenterSetup] Model yok: " + model);
                return pivot;
            }

            foreach (var r in ((GameObject)PrefabUtility.InstantiatePrefab(asset, pivot)).GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = shadows;
            }

            return pivot;
        }
    }
}
