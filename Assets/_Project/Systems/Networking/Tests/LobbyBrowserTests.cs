using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    public class LobbyBrowserTests
    {
        private static LobbyInfo Lobby(ulong id, string game, string build, int members, int max) =>
            new LobbyInfo(id, "host" + id, game, build, members, max);

        private readonly LobbyFilter _filter = new LobbyFilter("mrwashee", "dev");

        [Test]
        public void Select_KeepsOnlyOurGameAndBuild()
        {
            var lobbies = new List<LobbyInfo>
            {
                Lobby(1, "mrwashee", "dev", 1, 5),
                Lobby(2, "otherGame", "dev", 1, 5),
                Lobby(3, "mrwashee", "old", 1, 5),
            };

            var result = LobbyBrowser.Select(lobbies, _filter);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(1UL, result[0].LobbyId);
        }

        [Test]
        public void Select_DropsFullLobbies()
        {
            var lobbies = new List<LobbyInfo>
            {
                Lobby(1, "mrwashee", "dev", 5, 5),
                Lobby(2, "mrwashee", "dev", 4, 5),
            };

            var result = LobbyBrowser.Select(lobbies, _filter);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(2UL, result[0].LobbyId);
        }

        [Test]
        public void Select_WithNullList_ReturnsEmpty()
        {
            Assert.AreEqual(0, LobbyBrowser.Select(null, _filter).Count);
        }

        [Test]
        public void IsJoinable_RejectsVersionMismatch()
        {
            Assert.IsTrue(LobbyBrowser.IsJoinable(Lobby(1, "mrwashee", "dev", 1, 5), _filter));
            Assert.IsFalse(LobbyBrowser.IsJoinable(Lobby(1, "mrwashee", "x", 1, 5), _filter));
        }

        [TestCase("+connect_lobby 109775241234567890", 109775241234567890UL, true)]
        [TestCase("game.exe +connect_lobby 42", 42UL, true)]
        [TestCase("game.exe", 0UL, false)]
        [TestCase("+connect_lobby", 0UL, false)]
        [TestCase("+connect_lobby abc", 0UL, false)]
        [TestCase("+connect_lobby 0", 0UL, false)]
        public void TryGetConnectLobby_ParsesSteamLaunchArgs(string line, ulong expected, bool ok)
        {
            var args = line.Split(' ');

            var found = LobbyBrowser.TryGetConnectLobby(args, out var id);

            Assert.AreEqual(ok, found);
            Assert.AreEqual(expected, id);
        }

        [Test]
        public void LobbyKeys_AreTheOnesFromTheDesign()
        {
            Assert.AreEqual("game", LobbyKeys.Game);
            Assert.AreEqual("buildId", LobbyKeys.BuildId);
        }
    }
}
