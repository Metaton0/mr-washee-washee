using MetaVoiceChat.Input.Mic;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Voice.Editor
{
    /// <summary>Oyuncudaki mikrofon girdisini <see cref="PartyMicInput"/> yapar. Tekrar çalıştırılabilir.</summary>
    public static class VoiceSetup
    {
        public const string PlayerPath = "Assets/_Project/Systems/Player/Prefabs/Player.prefab";

        [MenuItem("MrWashee/Kurulum/Sesli Sohbet")]
        public static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                var input = root.GetComponentInChildren<VcMicAudioInput>(true);
                if (input == null)
                {
                    Debug.LogError("[VoiceSetup] Oyuncuda mikrofon girdisi yok: " + PlayerPath);
                    return;
                }

                if (input is PartyMicInput)
                {
                    return;
                }

                // Yalnızca script değişir: MetaVc'nin bağlantısı ve kapı filtresi yerinde kalır.
                var probe = new GameObject("Probe");
                var script = MonoScript.FromMonoBehaviour(probe.AddComponent<PartyMicInput>());
                Object.DestroyImmediate(probe);
                var serialized = new SerializedObject(input);
                serialized.FindProperty("m_Script").objectReferenceValue = script;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
