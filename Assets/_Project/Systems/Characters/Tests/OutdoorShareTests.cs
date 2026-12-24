using NUnit.Framework;

namespace MrWashee.Characters.Tests
{
    public sealed class OutdoorShareTests
    {
        [Test]
        public void Share_IsZeroInside_OneOutside_AndRisesThroughTheDoor()
        {
            Assert.AreEqual(0f, OutdoorShare.At(3f, 0f, 1.4f));
            Assert.AreEqual(1f, OutdoorShare.At(-5f, 0f, 1.4f));
            var last = 0f;
            for (var z = 0f; z >= -1.4f; z -= 0.1f)
            {
                var share = OutdoorShare.At(z, 0f, 1.4f);
                Assert.GreaterOrEqual(share, last);
                last = share;
            }

            Assert.AreEqual(0.5f, OutdoorShare.At(-0.7f, 0f, 1.4f), 0.01f);
        }

        [Test]
        public void ZeroBlend_SwitchesAtTheThreshold()
        {
            Assert.AreEqual(0f, OutdoorShare.At(0.01f, 0f, 0f));
            Assert.AreEqual(1f, OutdoorShare.At(-0.01f, 0f, 0f));
        }
    }
}
