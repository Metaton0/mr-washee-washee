using MetaVoiceChat;
using MetaVoiceChat.NetProviders.FishNet;
using MetaVoiceChat.Output.OnAudioFilterReadVcOutput;
using NUnit.Framework;
using MrWashee.Venue;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrWashee.Voice.Tests
{
    public class VoiceAssetsTests
    {
        private const string PlayerPath = "Assets/_Project/Systems/Player/Prefabs/Player.prefab";
        private const string ConfigPath = "Assets/_Project/Systems/Voice/Data/VoiceConfig.asset";

        [Test]
        public void Config_ExistsWithSaneValues()
        {
            var config = AssetDatabase.LoadAssetAtPath<VoiceConfig>(ConfigPath);

            Assert.IsNotNull(config, ConfigPath);
            Assert.Less(config.FullVolumeDistance, config.HearingDistance);
            Assert.Less(config.WallCutoffHz, config.OpenCutoffHz);
            Assert.That(config.WallVolume, Is.InRange(0f, 1f));
        }

        [Test]
        public void PlayerVoiceRig_IsWiredForProximityChat()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
            var rig = player.GetComponentInChildren<PlayerVoice>(true)?.gameObject;
            Assert.IsNotNull(rig, "Oyuncuda VoiceRig olmalı.");

            var vc = rig.GetComponent<MetaVc>();
            Assert.IsNotNull(vc);
            Assert.IsNotNull(rig.GetComponent<FishNetNetProvider>());
            Assert.IsInstanceOf<PartyMicInput>(vc.audioInput, "Tek oyuncuda mikrofon açılmaz: MrWashee/Kurulum/Sesli Sohbet.");
            Assert.AreSame(rig.GetComponent<VoiceGateFilter>(), vc.audioInput.optionalFirstInputFilter, "Mikrofon kapıdan geçer.");

            var output = vc.audioOutput as OnAudioFilterReadVcOutput;
            Assert.IsNotNull(output, "v4.3 önerisi: OnAudioFilterReadVcOutput.");
            var mouth = output.GetComponent<AudioSource>();
            Assert.AreEqual(1f, mouth.spatialBlend, "3D yakınlık sesi.");
            Assert.IsNotNull(mouth.outputAudioMixerGroup, "Ses ayarındaki Voice sürgüsü etkilesin.");
            Assert.AreEqual("Voice", mouth.outputAudioMixerGroup.name);
            Assert.IsNotNull(output.GetComponent<AudioLowPassFilter>());

            var voice = new SerializedObject(rig.GetComponent<PlayerVoice>());
            Assert.IsNotNull(voice.FindProperty("_config").objectReferenceValue);
            Assert.AreSame(mouth, voice.FindProperty("_mouth").objectReferenceValue);
        }

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(5, true)]
        public void Mic_OpensOnlyWhenSomeoneCanHear(int players, bool needed)
        {
            Assert.AreEqual(needed, MicRules.NeedsMic(players));
        }

        [Test]
        public void PlayerPrefab_HasVoiceRigUnderItsNetworkObject()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);

            var provider = player.GetComponentInChildren<FishNetNetProvider>(true);
            Assert.IsNotNull(provider, "Oyuncuda VoiceRig olmalı.");
            Assert.AreSame(player.GetComponent<FishNet.Object.NetworkObject>(),
                provider.GetComponentInParent<FishNet.Object.NetworkObject>(true));
            Assert.AreEqual(1, player.GetComponentsInChildren<FishNet.Object.NetworkObject>(true).Length,
                "Ses ayrı bir ağ nesnesi değil, oyuncunun parçası.");
        }
    
        [Test]
        public void VenueScene_HasControllerAndBoundaryAtTheCurtain()
        {
            var laundromat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab");
            Transform curtain = null;
            foreach (var t in laundromat.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == VenueAnchors.CurtainPassage)
                {
                    curtain = t;
                }
            }

            Assert.IsNotNull(curtain, "Perde yer işareti");
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Venue.unity", OpenSceneMode.Additive);
            try
            {
                VoiceController controller = null;
                VoiceBoundary boundary = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    controller ??= root.GetComponentInChildren<VoiceController>(true);
                    boundary ??= root.GetComponentInChildren<VoiceBoundary>(true);
                }

                Assert.IsNotNull(controller, "Venue sahnesinde VoiceController yok");
                Assert.IsNotNull(new SerializedObject(controller).FindProperty("_config").objectReferenceValue);
                Assert.IsNotNull(boundary, "Perdede VoiceBoundary yok");
                Assert.Less(Vector3.Distance(curtain.position, boundary.transform.position), 0.01f, "Sınır perdenin yerinde.");
                Assert.Greater(Vector3.Dot(curtain.forward, boundary.transform.forward), 0.99f, "+Z gazinoyu gösterir.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
}
}
