using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Street.Tests
{
    /// <summary>Yayaya E ile selam (#191, öneri).</summary>
    public sealed class GreetingTests
    {
        private static readonly Vector3 Eye = new Vector3(0f, 1.65f, 0f);

        [Test]
        public void Aim_CatchesAPersonInFront_NotTheOneBeside()
        {
            Assert.IsTrue(PersonAim.TryHit(Eye, Vector3.forward, 2.2f, 0.32f, new Vector3(0.2f, 0f, 2f), 1.6f, out var miss, out _));
            Assert.AreEqual(0.2f, miss, 0.06f);
            Assert.IsFalse(PersonAim.TryHit(Eye, Vector3.forward, 2.2f, 0.32f, new Vector3(0.6f, 0f, 2f), 1.6f, out _, out _));
        }

        [Test]
        public void Aim_StopsAtTheRange_AndIgnoresBehind()
        {
            Assert.IsFalse(PersonAim.TryHit(Eye, Vector3.forward, 1f, 0.32f, new Vector3(0f, 0f, 2f), 1.6f, out _, out _), "Önde duvar var");
            Assert.IsFalse(PersonAim.TryHit(Eye, Vector3.forward, 2.2f, 0.32f, new Vector3(0f, 0f, -1f), 1.6f, out _, out _));
        }

        [Test]
        public void Greeted_StopsAndTurns_ThenGoesOn()
        {
            var layout = StreetTestData.Layout();
            var sim = new PedestrianSim(new WalkGraph(layout.nodes, layout.edges, layout.crossings),
                new PedestrianTuning { count = 4, couples = 0 }, layout.seats, layout.spots, 5);
            Pedestrian walker = null;
            for (var t = 0f; t < 60f && walker == null; t += 0.05f)
            {
                sim.Step(0.05f, StreetTestData.Nobody, StreetTestData.NoPlayers, _ => true, Vector2.zero);
                walker = sim.People.FirstOrDefault(p => p.State == PedestrianState.Walk && !p.OnCrossing && p.Velocity.magnitude > 0.7f);
            }

            Assert.IsNotNull(walker);
            var player = walker.Position - walker.Forward * 1.5f;
            sim.Greet(walker, player, 3.5f);
            for (var t = 0f; t < 2f; t += 0.05f)
            {
                sim.Step(0.05f, StreetTestData.Nobody, StreetTestData.NoPlayers, _ => true, Vector2.zero);
            }

            Assert.Less(walker.Velocity.magnitude, 0.05f);
            Assert.Greater(Vector2.Dot(walker.Forward, (player - walker.Position).normalized), 0.95f);

            for (var t = 0f; t < 3f; t += 0.05f)
            {
                sim.Step(0.05f, StreetTestData.Nobody, StreetTestData.NoPlayers, _ => true, Vector2.zero);
            }

            Assert.AreNotEqual(PedestrianState.Startled, walker.State);
        }

        [Test]
        public void Setup_IsWired()
        {
            var config = AssetDatabase.LoadAssetAtPath<StreetLifeConfig>("Assets/_Project/Systems/Street/Data/StreetLifeConfig.asset");
            Assert.GreaterOrEqual(config.Greetings.Length, 6, "MrWashee/Kurulum/Konuşma çalıştır.");
            Assert.IsNotNull(config.SpeechFont);
            Assert.IsNotNull(config.SpeechBubble);
        }
    }
}
