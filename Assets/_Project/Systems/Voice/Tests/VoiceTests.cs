using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Voice.Tests
{
    public class VoiceTests
    {
        [Test]
        public void Gate_OpenMic_PassesAboveSensitivityAndHoldsBriefly()
        {
            var gate = new VoiceGate();

            Assert.IsFalse(gate.ShouldSend(false, false, -70f, -50f, 0.25f, 0.0), "Eşiğin altı gönderilmez.");
            Assert.IsTrue(gate.ShouldSend(false, false, -30f, -50f, 0.25f, 1.0));
            Assert.IsTrue(gate.ShouldSend(false, false, -70f, -50f, 0.25f, 1.2), "Cümle sonu kesilmez.");
            Assert.IsFalse(gate.ShouldSend(false, false, -70f, -50f, 0.25f, 1.3));
        }

        [Test]
        public void Gate_PushToTalk_OnlyWhilePressedIgnoringLevel()
        {
            var gate = new VoiceGate();

            Assert.IsFalse(gate.ShouldSend(true, false, -10f, -50f, 0.25f, 0.0), "Yüksek ses de tuşsuz gitmez.");
            Assert.IsTrue(gate.ShouldSend(true, true, -80f, -50f, 0.25f, 1.0));
            Assert.IsTrue(gate.ShouldSend(true, false, -80f, -50f, 0.25f, 1.1));
            Assert.IsFalse(gate.ShouldSend(true, false, -10f, -50f, 0.25f, 2.0));
        }

        [Test]
        public void LevelDb_SilenceAndFullScale()
        {
            Assert.AreEqual(VoiceGate.SilenceDb, VoiceGate.LevelDb(new float[64]));
            Assert.AreEqual(VoiceGate.SilenceDb, VoiceGate.LevelDb(null));
            var full = new float[64];
            for (var i = 0; i < full.Length; i++)
            {
                full[i] = 1f;
            }

            Assert.AreEqual(0f, VoiceGate.LevelDb(full), 0.001f);
        }

        [Test]
        public void Rolloff_FullNearbyZeroAtHearingDistance()
        {
            var curve = VoiceRolloff.CreateCurve(2f, 20f);

            Assert.AreEqual(1f, curve.Evaluate(0f), 0.001f);
            Assert.AreEqual(1f, curve.Evaluate(0.1f), 0.001f);
            Assert.AreEqual(0f, curve.Evaluate(1f), 0.001f, "Son nokta sıfır (MetaVoiceChat).");
            Assert.AreEqual(0.5f, curve.Evaluate(0.55f), 0.01f, "Arada doğrusal.");
        }

        [Test]
        public void Occlusion_OnlyAcrossClosedBoundary()
        {
            Assert.IsTrue(VoiceOcclusion.Separates(-1f, 2f, true));
            Assert.IsFalse(VoiceOcclusion.Separates(1f, 2f, true), "Aynı yan.");
            Assert.IsFalse(VoiceOcclusion.Separates(-1f, 2f, false), "Açık perde.");
            Assert.AreEqual(0.3f, VoiceOcclusion.Volume(true, 0.3f));
            Assert.AreEqual(1f, VoiceOcclusion.Volume(false, 0.3f));
            Assert.AreEqual(900f, VoiceOcclusion.CutoffHz(true, 900f, 22000f));
            Assert.AreEqual(22000f, VoiceOcclusion.CutoffHz(false, 900f, 22000f));
        }

        [Test]
        public void Service_PublishesSpeakingChangesOnce()
        {
            var bus = new EventBus();
            var events = new List<VoiceSpeakingChanged>();
            bus.Subscribe<VoiceSpeakingChanged>(events.Add);
            var service = new VoiceService(1f);
            service.SetBus(bus);

            service.ReportSpeaking(new PlayerId(2), true, false);
            service.ReportSpeaking(new PlayerId(2), true, false);
            Assert.IsTrue(service.IsSpeaking(new PlayerId(2)));
            service.Forget(new PlayerId(2), false);

            Assert.AreEqual(2, events.Count);
            Assert.IsTrue(events[0].IsSpeaking);
            Assert.IsFalse(events[1].IsSpeaking);
            Assert.IsFalse(service.IsSpeaking(new PlayerId(2)));
        }

        [Test]
        public void Service_VolumeClampedAndPlayerMuteIsPerPlayer()
        {
            IVoiceService service = new VoiceService(3f);
            Assert.AreEqual(1f, service.OutputVolume);
            service.OutputVolume = -1f;
            Assert.AreEqual(0f, service.OutputVolume);

            service.SetPlayerMuted(new PlayerId(1), true);
            Assert.IsTrue(service.IsPlayerMuted(new PlayerId(1)));
            Assert.IsFalse(service.IsPlayerMuted(new PlayerId(2)));
            Assert.IsFalse(service.PushToTalk, "Varsayılan açık mikrofon (docs/15).");
        }
    }
}
