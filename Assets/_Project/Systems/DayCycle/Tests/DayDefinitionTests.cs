using NUnit.Framework;
using UnityEngine;

namespace MrWashee.DayCycle.Tests
{
    public class DayDefinitionTests
    {
        private DayDefinition _definition;

        [SetUp]
        public void SetUp() => _definition = ScriptableObject.CreateInstance<DayDefinition>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_definition);

        [Test]
        public void Defaults_MatchTheBalanceDocument()
        {
            // docs/10-denge.md#gün-süresi: 12 dk = 720 sn
            Assert.AreEqual(1, _definition.DayNumber);
            Assert.AreEqual(720f, _definition.OpenDurationSeconds);
            Assert.AreEqual(0, _definition.Events.Count);
        }

        [Test]
        public void ToPlan_OfAnEmptyDefinition_ProducesAValidPlan()
        {
            var plan = _definition.ToPlan();

            Assert.AreEqual(_definition.DayNumber, plan.DayNumber);
            Assert.AreEqual(_definition.OpenDurationSeconds, plan.OpenDurationSeconds);
            Assert.AreEqual(0, plan.Events.Count);
        }
    }
}
