using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Küçük başlangıcın köşeli ara duvarları (#155, docs/26 §1). Tekrar çalıştırılabilir; ışık pişirmez, odaların geri kalanına
    /// dokunmaz. Çamaşırhanenin sol bölümünü kapatan duvarı kurup öbür duvarlar gibi kaplar ve baştan görünmesi ya da ulaşılması
    /// gereken eşyayı duvarın önüne alır: <c>CozyKitConfig</c>'teki dekor yerleri, tavandaki askı, sahnedeki deneme eşyaları.
    /// Gazinodaki duvarın (tam kurulumda kurulur ve pişer) yalnızca kaplamasını yerinde yeniler.
    /// Menü <c>MrWashee/Kurulum/Venue Kucuk Baslangic</c>; kapalıyken
    /// <c>-batchmode -executeMethod MrWashee.Venue.Editor.SmallStartSetup.Run -quit</c>.
    /// </summary>
    public static class SmallStartSetup
    {
        public const string ProbeAnchorName = "Cozy_ProbeAnchor";
        public const string TestPropsName = "TestProps";

        /// <summary>Deneme eşyalarının (geçici) yeri: tezgahın arkasında, ara duvarın önünde.</summary>
        private static readonly Dictionary<string, Vector3> TestSpots = new Dictionary<string, Vector3>
        {
            { "GrabbableCube_1", new Vector3(-5.6f, 0.25f, 4.4f) },
            { "GrabbableCube_2", new Vector3(-5f, 0.25f, 4.4f) },
            { "TestBat", new Vector3(-5.7f, 0.1f, 3.4f) }
        };

        /// <summary>
        /// Duvarın ışığının okunduğu yer: köşesinden tezgahın arkasına doğru (m). Orada prob, komşu (pişmiş) duvarların parlaklığını
        /// verir; tezgah lambasının yanındaki problar on kat parlaktır.
        /// </summary>
        private static readonly Vector3 ProbeOffset = new Vector3(-0.9f, 2f, -1.6f);

        [MenuItem("MrWashee/Kurulum/Venue Kucuk Baslangic")]
        public static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(VenueLayoutSetup.ConfigPath);
            if (config == null || !config.LegacyMigrated)
            {
                Debug.LogError("[SmallStartSetup] Önce MrWashee/Kurulum/Venue Buyut çalışmalı.");
                return;
            }

            EditPrefab(VenueLayoutSetup.LaundromatPath, root =>
            {
                var wall = VenueLayoutSetup.BuildLaundromatLeft(root.transform.Find("Shell"), config);
                var anchor = new GameObject(ProbeAnchorName).transform;
                anchor.SetParent(wall, false);
                anchor.position = new Vector3(config.LaundromatLeftWallX(), 0f, config.LaundromatLeftWallZ()) + ProbeOffset;
                CozyKitSetup.DressWall(root, KitRoom.Laundromat, wall, "Wall", anchor);
                VenueTierSetup.ApplyLeftWall(root.transform);
                LaundromatCenterSetup.PlaceAirers(root.transform);
            });
            EditPrefab(VenueLayoutSetup.BackRoomPath, root =>
            {
                var wall = root.transform.Find(VenueTierSetup.BreakableBackWall);
                if (wall != null)
                {
                    CozyKitSetup.DressWall(root, KitRoom.BackRoom, wall, "CasinoWall");
                }
            });
            CozyKitSetup.RunPlacements();
            PlaceTestProps();
            AssetDatabase.SaveAssets();
            Debug.Log("[SmallStartSetup] Tamam");
        }

        private static void PlaceTestProps()
        {
            var scene = SceneManager.GetSceneByPath(VenueLayoutSetup.ScenePath);
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(VenueLayoutSetup.ScenePath, OpenSceneMode.Single);
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != TestPropsName)
                {
                    continue;
                }

                foreach (Transform item in root.transform)
                {
                    if (TestSpots.TryGetValue(item.name, out var spot))
                    {
                        item.position = spot;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
