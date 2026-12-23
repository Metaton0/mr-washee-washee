using FishNet.Component.Transforming;
using MrWashee.Characters.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MrWashee.Gang.Editor
{
    /// <summary>
    /// Çetenin liderini yürütür ve tezgahtaki yerini kurar (#187). Tekrar çalıştırılabilir. Unity açıkken
    /// <c>MrWashee/Kurulum/Cete</c>, kapalıyken <c>-batchmode -executeMethod MrWashee.Gang.Editor.GangSetup.Run</c>.
    /// </summary>
    public static class GangSetup
    {
        public const string LeaderPath = "Assets/_Project/Systems/Gang/Prefabs/GangLeader.prefab";
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";

        private const string MemberPath = "Assets/_Project/Systems/Gang/Prefabs/GangMember.prefab";

        // Tezgahın kapı tarafındaki boş ucu: sıranın başı, düğmeler ve bilgisayar öbür tarafta kalır.
        private static readonly Vector3 LeaderSpot = new Vector3(-1.72f, 0f, 1.45f);
        private static readonly Vector3 PaySpot = new Vector3(-2.28f, 1.138f, 1.58f);

        [MenuItem("MrWashee/Kurulum/Cete")]
        public static void Run()
        {
            LetLeaderWalk();
            CharacterSetup.Ground();
            PlaceSpots();
            AssetDatabase.SaveAssets();
            Debug.Log("[GangSetup] Tamam: lider yürüyor, yeri ve zarfın yeri kuruldu.");
        }

        private static void LetLeaderWalk()
        {
            var member = AssetDatabase.LoadAssetAtPath<GameObject>(MemberPath).GetComponent<NavMeshAgent>();
            var root = PrefabUtility.LoadPrefabContents(LeaderPath);
            try
            {
                var agent = Ensure<NavMeshAgent>(root);
                EditorUtility.CopySerialized(member, agent);
                agent.enabled = false; // İstemcide NavMesh yok; host GangLeader.WalkTo'da açar.
                agent.stoppingDistance = 0f;

                var sync = new SerializedObject(Ensure<NetworkTransform>(root));
                sync.FindProperty("_clientAuthoritative").boolValue = false;
                sync.FindProperty("_synchronizeScale").boolValue = false;
                sync.ApplyModifiedPropertiesWithoutUndo();

                var leader = new SerializedObject(Ensure<GangLeader>(root));
                leader.FindProperty("_agent").objectReferenceValue = agent;
                leader.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, LeaderPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static T Ensure<T>(GameObject root) where T : Component
        {
            var part = root.GetComponent<T>();
            return part != null ? part : root.AddComponent<T>();
        }

        private static void PlaceSpots()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            scene = scene.isLoaded ? scene : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
            {
                var gang = root.GetComponentInChildren<GangController>(true);
                if (gang != null)
                {
                    var so = new SerializedObject(gang);
                    Move(so, "_leaderSpot", LeaderSpot);
                    Move(so, "_paySpot", PaySpot);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void Move(SerializedObject gang, string field, Vector3 position)
        {
            ((Transform)gang.FindProperty(field).objectReferenceValue).position = position;
        }
    }
}
