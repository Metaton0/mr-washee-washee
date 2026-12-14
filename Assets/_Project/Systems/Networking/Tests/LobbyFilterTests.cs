using System;
using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    public class LobbyFilterTests
    {
        [Test]
        public void Matches_SameGameAndBuild_ReturnsTrue()
        {
            var filter = new LobbyFilter("mrwashee", "b1");

            Assert.IsTrue(filter.Matches("mrwashee", "b1"));
        }

        [Test]
        public void Matches_OtherGameOnSharedAppId_ReturnsFalse()
        {
            // 480 (Spacewar) başka oyunlarla paylaşılır (docs/23): yalnızca bizim anahtarımız eşleşmeli.
            var filter = new LobbyFilter("mrwashee", "b1");

            Assert.IsFalse(filter.Matches("someothergame", "b1"));
        }

        [Test]
        public void Matches_DifferentBuild_ReturnsFalse()
        {
            var filter = new LobbyFilter("mrwashee", "b1");

            Assert.IsFalse(filter.Matches("mrwashee", "b2"));
        }

        [Test]
        public void Matches_MissingLobbyData_ReturnsFalse()
        {
            var filter = new LobbyFilter("mrwashee", "b1");

            Assert.IsFalse(filter.Matches(null, null));
            Assert.IsFalse(filter.Matches("mrwashee", null));
        }

        [Test]
        public void Constructor_WithEmptyGameOrBuild_Throws()
        {
            Assert.Throws<ArgumentException>(() => new LobbyFilter("", "b1"));
            Assert.Throws<ArgumentException>(() => new LobbyFilter("mrwashee", null));
        }

        [Test]
        public void Matches_IsCaseSensitive()
        {
            var filter = new LobbyFilter("mrwashee", "b1");

            Assert.IsFalse(filter.Matches("MrWashee", "b1"));
        }
    }
}
