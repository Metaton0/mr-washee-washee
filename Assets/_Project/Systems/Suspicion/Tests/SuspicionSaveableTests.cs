using MrWashee.Shared;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Suspicion.Tests
{
    public class SuspicionSaveableTests
    {
        private EventBus _bus;
        private SuspicionMeter _meter;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _meter = new SuspicionMeter(TestRules.Docs(), _bus, isAuthority: true);
        }

        [TearDown]
        public void TearDown() => _meter.Dispose();

        [Test]
        public void SaveKey_IsSuspicion()
        {
            Assert.AreEqual("suspicion", new SuspicionSaveable(_meter).SaveKey);
        }

        [Test]
        public void CaptureThenRestore_RoundTrips()
        {
            for (var i = 0; i < 5; i++)
            {
                _bus.Publish(new BrawlHappened(BrawlScale.Major, "casino"));
            }

            var json = JToken.FromObject(new SuspicionSaveable(_meter).Capture());

            using (var fresh = new SuspicionMeter(TestRules.Docs(), new EventBus(), isAuthority: true))
            {
                new SuspicionSaveable(fresh).Restore(json);

                Assert.AreEqual(100f, fresh.Value);
                Assert.AreEqual(25f, fresh.Excess);
            }
        }

        [Test]
        public void Restore_MissingState_KeepsValue()
        {
            _bus.Publish(new ThrownOut("npc"));

            new SuspicionSaveable(_meter).Restore(null);

            Assert.AreEqual(TestRules.ThrownOut, _meter.Value);
        }

        [Test]
        public void Restore_ClampsInvalidValues()
        {
            new SuspicionSaveable(_meter).Restore(JObject.Parse("{\"value\": 250, \"excess\": -3}"));

            Assert.AreEqual(100f, _meter.Value);
            Assert.AreEqual(0f, _meter.Excess);
        }

        [Test]
        public void Restore_ExcessIgnoredWhenBarNotFull()
        {
            new SuspicionSaveable(_meter).Restore(JObject.Parse("{\"value\": 30, \"excess\": 12}"));

            Assert.AreEqual(30f, _meter.Value);
            Assert.AreEqual(0f, _meter.Excess);
        }

        [Test]
        public void Restore_OnClient_Throws()
        {
            using (var client = new SuspicionMeter(TestRules.Docs(), new EventBus(), isAuthority: false))
            {
                Assert.Throws<System.InvalidOperationException>(
                    () => new SuspicionSaveable(client).Restore(JObject.Parse("{\"value\": 10}")));
            }
        }
    }
}
