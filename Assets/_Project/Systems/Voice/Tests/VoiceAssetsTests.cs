using MetaVoiceChat;
using MetaVoiceChat.NetProviders.FishNet;
using MetaVoiceChat.Output.OnAudioFilterReadVcOutput;
using NUnit.Framework;
using UnityEditor;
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
            Assert.IsNotNull(vc.audioInput);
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
    }
}
