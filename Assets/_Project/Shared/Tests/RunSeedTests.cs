using System;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class RunSeedTests
    {
        private const int SampleSeed = 123456;

        private static int[] Draw(Random random, int count)
        {
            var values = new int[count];
            for (var i = 0; i < count; i++)
            {
                values[i] = random.Next();
            }

            return values;
        }

        [Test]
        public void SameSeed_ProducesSameNumberSequence()
        {
            var first = Draw(new RunSeed(SampleSeed).CreateRandom("Tables"), 16);
            var second = Draw(new RunSeed(SampleSeed).CreateRandom("Tables"), 16);

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void DifferentSeed_ProducesDifferentNumberSequence()
        {
            var first = Draw(new RunSeed(SampleSeed).CreateRandom("Tables"), 16);
            var second = Draw(new RunSeed(SampleSeed + 1).CreateRandom("Tables"), 16);

            CollectionAssert.AreNotEqual(first, second);
        }

        [Test]
        public void DifferentSystems_GetDifferentSubSeeds()
        {
            var seed = new RunSeed(SampleSeed);

            Assert.AreNotEqual(seed.Derive("Tables"), seed.Derive("Gang"));
        }

        [Test]
        public void Derive_IsStable_ForTheSameSeedAndSystem()
        {
            Assert.AreEqual(new RunSeed(SampleSeed).Derive("Tables"), new RunSeed(SampleSeed).Derive("Tables"));
        }

        [Test]
        public void Derive_KnownSeedAndSystem_ReturnsPinnedValues()
        {
            // Kayıtlı oyunların tekrar üretilebilmesi için alt-tohum algoritması değişmemeli.
            var seed = new RunSeed(SampleSeed);

            Assert.AreEqual(-156730165, seed.Derive("Tables"));
            Assert.AreEqual(-1156749047, seed.Derive("Gang"));
        }

        [Test]
        public void CreateRandom_CalledTwice_RestartsTheSameSequence()
        {
            var seed = new RunSeed(SampleSeed);

            CollectionAssert.AreEqual(Draw(seed.CreateRandom("Gang"), 8), Draw(seed.CreateRandom("Gang"), 8));
        }

        [Test]
        public void CreateNew_UsesTheGivenEntropy()
        {
            var seed = RunSeed.CreateNew(() => 42);

            Assert.AreEqual(42, seed.Value);
        }

        [Test]
        public void CreateNew_WithoutEntropy_StillReturnsASeed()
        {
            Assert.DoesNotThrow(() => RunSeed.CreateNew());
        }

        [Test]
        public void Derive_WithEmptySystemId_Throws()
        {
            var seed = new RunSeed(SampleSeed);

            Assert.Throws<ArgumentException>(() => seed.Derive(""));
            Assert.Throws<ArgumentException>(() => seed.Derive(null));
        }

        [Test]
        public void Seeds_WithSameValue_AreEqual()
        {
            Assert.AreEqual(new RunSeed(SampleSeed), new RunSeed(SampleSeed));
            Assert.AreNotEqual(new RunSeed(SampleSeed), new RunSeed(SampleSeed + 1));
        }
    }
}
