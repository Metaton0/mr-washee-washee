using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class SessionDirectoryLookupTests
    {
        private sealed class FakeDirectory : ISessionDirectory
        {
            public int Known = -1;
            public PlayerId Player;
            public int PlayerCount => 1;

            public bool TryGetPlayerId(int connectionId, out PlayerId player)
            {
                player = Player;
                return connectionId == Known;
            }
        }

        [Test]
        public void Resolve_UsesDirectoryWhenItKnowsTheConnection()
        {
            var directory = new FakeDirectory { Known = 3, Player = new PlayerId(7) };

            Assert.AreEqual(new PlayerId(7), SessionDirectoryLookup.Resolve(directory, 3));
        }

        [Test]
        public void Resolve_FallsBackToConnectionId()
        {
            var directory = new FakeDirectory { Known = 3, Player = new PlayerId(7) };

            Assert.AreEqual(new PlayerId(5), SessionDirectoryLookup.Resolve(directory, 5));
            Assert.AreEqual(new PlayerId(5), SessionDirectoryLookup.Resolve(null, 5));
        }
    }
}
