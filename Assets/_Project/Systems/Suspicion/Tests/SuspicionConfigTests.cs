using System;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Suspicion.Tests
{
    public class SuspicionConfigTests
    {
        private SuspicionConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<SuspicionConfig>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        [Test]
        public void Defaults_MatchDocsTable()
        {
            var rules = _config.CreateRules();
            var docs = TestRules.Docs();

            Assert.AreEqual(docs.RevealDay, rules.RevealDay);
            Assert.AreEqual(docs.MajorBrawl, rules.MajorBrawl);
            Assert.AreEqual(docs.ThrownOut, rules.ThrownOut);
            Assert.AreEqual(docs.NightlyDecay, rules.NightlyDecay);
            Assert.AreEqual(docs.CustomerServedDailyCap, rules.CustomerServedDailyCap);
            Assert.AreEqual(docs.WatchedFrom, rules.WatchedFrom);
            Assert.AreEqual(docs.TailedFrom, rules.TailedFrom);
            Assert.AreEqual(docs.HotFrom, rules.HotFrom);

            foreach (SuspicionIncidentKind kind in Enum.GetValues(typeof(SuspicionIncidentKind)))
            {
                Assert.AreEqual(docs.GetIncidentDelta(kind), rules.GetIncidentDelta(kind), 0.0001f, kind.ToString());
            }
        }

        [Test]
        public void Reducers_AreNegative()
        {
            var rules = _config.CreateRules();

            Assert.Less(rules.GetIncidentDelta(SuspicionIncidentKind.CopServedAsCustomer), 0f);
            Assert.Less(rules.GetIncidentDelta(SuspicionIncidentKind.LaundryCustomerServed), 0f);
        }

        [Test]
        public void Rules_RejectUnorderedThresholds()
        {
            Assert.Throws<ArgumentException>(() => new SuspicionRules(
                4, 25f, 2f, 5f, 6f, new float[9], watchedFrom: 50f, tailedFrom: 20f, hotFrom: 80f));
        }

        [Test]
        public void Rules_RejectWrongIncidentCount()
        {
            Assert.Throws<ArgumentException>(() => new SuspicionRules(
                4, 25f, 2f, 5f, 6f, new float[3], watchedFrom: 20f, tailedFrom: 50f, hotFrom: 80f));
        }
    }
}
