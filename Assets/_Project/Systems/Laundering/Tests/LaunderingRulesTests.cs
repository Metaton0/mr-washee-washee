using System;
using NUnit.Framework;

namespace MrWashee.Laundering.Tests
{
    public class LaunderingRulesTests
    {
        [Test]
        public void Rules_RejectBadNumbers()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaunderingRules(0, 2, 1.5f, 0.7f, 10, 30f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaunderingRules(150, -1, 1.5f, 0.7f, 10, 30f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaunderingRules(150, 2, 0.5f, 0.7f, 10, 30f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaunderingRules(150, 2, 1.5f, 1.2f, 10, 30f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaunderingRules(150, 2, 1.5f, 0.7f, -1, 30f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaunderingRules(150, 2, 1.5f, 0.7f, 10, 0f));
        }

        [Test]
        public void Rules_KeepTheDocsNumbers()
        {
            var rules = new LaunderingRules(150, 2, 1.5f, 0.7f, 10, 30f);

            Assert.AreEqual(150, rules.MaxLoadAmount);
            Assert.AreEqual(2, rules.SafeConcurrentLoads);
            Assert.AreEqual(1.5f, rules.StandInSlowdown);
            Assert.AreEqual(0.7f, rules.AutoLaunderShare);
        }
    }
}
