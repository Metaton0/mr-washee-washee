using System.Collections.Generic;
using FishNet.Object;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Bar.Editor
{
    /// <summary>
    /// Barı Venue'ye kurar (docs/17 "Kurulum scriptleri"). Tekrar çalıştırılabilir: var olanı bulur ve günceller.
    /// Unity açıkken menüden (<c>MrWashee/Kurulum/Bar</c>), kapalıyken
    /// <c>Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Bar.Editor.BarSetup.Run -quit</c>.
    /// </summary>
    /// <remarks>
    /// Kurulan: <c>Bar_Logic</c> (<see cref="BarController"/> + <see cref="BarConfig"/>), bar tezgahında <c>Bar_Counter_Drinks</c>
    /// (<see cref="BarCounterInteractable"/>, bar tezgahının üstünde, <c>Bar_Top</c>) ve her <c>TableSlot_N</c> masasının üstünde
    /// <c>Bar_DrinkSpot_N</c> (<see cref="DrinkTableSpot"/>, tetik çarpıştırıcı: fiziği engellemez, bakınca vurulur).
    /// </remarks>
    public static class BarSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ConfigPath = "Assets/_Project/Systems/Bar/Data/BarConfig.asset";
        public const string LogicName = "Bar_Logic";
        public const string CounterName = "Bar_Counter_Drinks";
        public const string SpotPrefix = "Bar_DrinkSpot_";

        private const string ServePointAnchor = "Bar_Top";
        private const string TableSlotPrefix = "TableSlot_";

        [MenuItem("MrWashee/Kurulum/Bar")]
        public static void Run()
        {
            var scene = OpenVenue();
            var anchorScenes = OpenAnchorScenes();
            try
            {
                RunIn(scene);
            }
            finally
            {
                foreach (var opened in anchorScenes)
                {
                    EditorSceneManager.CloseScene(opened, true);
                }
            }
        }

        private static void RunIn(Scene scene)
        {
            var config = AssetDatabase.LoadAssetAtPath<BarConfig>(ConfigPath);
            if (config == null)
            {
                Debug.LogError($"[BarSetup] {ConfigPath} yok.");
                return;
            }

            var servePoint = FindAnchor(scene, ServePointAnchor);
            if (servePoint == null)
            {
                Debug.LogError($"[BarSetup] Venue'de '{ServePointAnchor}' (bar tezgahı) yok.");
                return;
            }

            var logic = FindOrCreate(scene, LogicName, null);
            var controller = GetOrAdd<BarController>(logic);
            var so = new SerializedObject(controller);
            so.FindProperty("_config").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();

            var counter = FindOrCreate(scene, CounterName, servePoint);
            GetOrAdd<NetworkObject>(counter);
            var counterCollider = GetOrAdd<BoxCollider>(counter);
            counterCollider.isTrigger = true;
            counterCollider.center = new Vector3(0f, 0.2f, 0f);
            counterCollider.size = new Vector3(1.4f, 0.4f, 0.9f);
            var counterInteractable = GetOrAdd<BarCounterInteractable>(counter);
            counterInteractable.Configure(controller);
            EditorUtility.SetDirty(counterInteractable);

            var tables = 0;
            foreach (var slot in FindNumbered(scene, TableSlotPrefix))
            {
                var index = tables++;
                var spot = FindOrCreate(scene, SpotPrefix + (index + 1), slot);
                GetOrAdd<NetworkObject>(spot);
                var collider = GetOrAdd<BoxCollider>(spot);
                collider.isTrigger = true;
                collider.center = new Vector3(0f, 0.85f, 0f);
                collider.size = new Vector3(1.8f, 0.3f, 1.8f);
                var table = GetOrAdd<DrinkTableSpot>(spot);
                table.Configure(counterInteractable, index);
                EditorUtility.SetDirty(table);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BarSetup] Tamam: {LogicName}, {CounterName}, {tables} masa yeri ({ScenePath}).");
        }

        // Çapalar (TableSlot_N, Counter_Top, CurtainPassage, Bar_Top) Venue'nin alt sahnelerindeki prefab'larda
        // (Venue_Laundromat, Venue_BackRoom, Venue_Bar). Kurulum onları geçici açar, yalnızca konum okur, kaydetmeden kapatır.
        private static readonly string[] AnchorScenes =
        {
            "Assets/_Project/Scenes/Venue_Laundromat.unity",
            "Assets/_Project/Scenes/Venue_BackRoom.unity",
            "Assets/_Project/Scenes/Venue_Bar.unity",
        };

        private static System.Collections.Generic.List<Scene> OpenAnchorScenes()
        {
            var opened = new System.Collections.Generic.List<Scene>();
            foreach (var path in AnchorScenes)
            {
                var existing = SceneManager.GetSceneByPath(path);
                if ((!existing.IsValid() || !existing.isLoaded) && System.IO.File.Exists(path))
                {
                    opened.Add(EditorSceneManager.OpenScene(path, OpenSceneMode.Additive));
                }
            }

            return opened;
        }

        /// <summary>Çapayı önce Venue'de, yoksa açık alt sahnelerde arar.</summary>
        private static Transform FindAnchor(Scene scene, string name)
        {
            var found = FindInScene(scene, name);
            for (var i = 0; found == null && i < SceneManager.sceneCount; i++)
            {
                var other = SceneManager.GetSceneAt(i);
                if (other != scene && other.isLoaded)
                {
                    found = FindInScene(other, name);
                }
            }

            return found;
        }

        private static Scene OpenVenue()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var open = SceneManager.GetSceneAt(i);
                if (open.path == ScenePath)
                {
                    return open;
                }
            }

            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        private static GameObject FindOrCreate(Scene scene, string name, Transform anchor)
        {
            var existing = FindInScene(scene, name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null)
            {
                SceneManager.MoveGameObjectToScene(go, scene);
            }

            if (anchor != null)
            {
                go.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            }

            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component =>
            go.TryGetComponent<T>(out var found) ? found : go.AddComponent<T>();

        private static Transform FindInScene(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name)
                    {
                        return t;
                    }
                }
            }

            return null;
        }

        private static List<Transform> FindNumbered(Scene scene, string prefix)
        {
            var found = new List<Transform>();
            for (var n = 1; ; n++)
            {
                var t = FindAnchor(scene, prefix + n);
                if (t == null)
                {
                    return found;
                }

                found.Add(t);
            }
        }
    }
}
