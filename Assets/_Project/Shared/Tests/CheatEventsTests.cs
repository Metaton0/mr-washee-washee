using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class CheatEventsTests
    {
        [Test]
        public void SignChanged_NullMethod_BecomesEmpty()
        {
            var e = new CheaterSignChanged(3, null, 1, true);

            Assert.AreEqual(3, e.CustomerId);
            Assert.AreEqual(string.Empty, e.MethodId);
            Assert.AreEqual(1, e.TableIndex);
            Assert.IsTrue(e.Active);
        }

        [Test]
        public void Accused_CarriesResultAndAccuser()
        {
            var e = new CheatAccused(4, 0, new PlayerId(2), CheatAccusationResult.FalseAccusation, null);

            Assert.AreEqual(CheatAccusationResult.FalseAccusation, e.Result);
            Assert.AreEqual(new PlayerId(2), e.Accuser);
            Assert.AreEqual(string.Empty, e.MethodId);
        }

        [Test]
        public void UncaughtCounted_NegativeValuesClampToZero()
        {
            var e = new UncaughtCheatersCounted(2, -1, -5);

            Assert.AreEqual(0, e.Count);
            Assert.AreEqual(0, e.Paid);
        }

        [Test]
        public void ResultValues_AreStable()
        {
            Assert.AreEqual(0, (int)CheatAccusationResult.Caught);
            Assert.AreEqual(5, (int)CheatAccusationResult.NotAllowed);
        }
    }
}
