using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Gazinonun baştan açık bölümüne dekor (docs/17, tekrar çalıştırılabilir): sol duvara iki "tek kollu" makine, ön duvara
    /// ördek yarışı panosu. Yıkılabilir duvarlara (#143, #155) bir şey asmaz. Oynanışa dokunmaz.
    /// </summary>
    public static class CasinoLookSetup
    {
        public const string PrefabPath = "Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab";
        public const string LookName = "CasinoLook";

        // Tablo (z 17,5) ile (z 20,5) arasındaki boş duvar.
        private static readonly Vector3[] SlotSpots = { new Vector3(-5.62f, 0f, 18.6f), new Vector3(-5.62f, 0f, 19.55f) };
        private static readonly Vector3 DuckRaceSpot = new Vector3(0.15f, 1.52f, 14.21f); // Sağında alarm levhası, solunda neon var.

        [MenuItem("MrWashee/Kurulum/Gazino görünüşü")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels("Casino_");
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
                foreach (var spot in SlotSpots)
                {
                    var box = Model(look, "Casino_Slot", spot, 90f).gameObject.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 0.9f, 0f);
                    box.size = new Vector3(0.8f, 1.8f, 0.66f);
                }

                Model(look, "Casino_DuckRace", DuckRaceSpot, 0f);
                Lamp(look, "Light_Slots", (SlotSpots[0] + SlotSpots[1]) / 2f + new Vector3(1.1f, 1.9f, 0f), new Color(1f, 0.72f, 0.42f), 1.3f, 3f);
                Lamp(look, "Light_DuckRace", DuckRaceSpot + new Vector3(0f, 0.9f, 0.9f), new Color(1f, 0.80f, 0.55f), 1.1f, 2.4f);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Debug.Log("[CasinoLookSetup] Tamam");
        }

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
                Debug.LogError("[CasinoLookSetup] Model yok: " + model);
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
