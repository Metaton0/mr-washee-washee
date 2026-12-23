using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Gang.Tests
{
    /// <summary>Çetecinin yumruğu tam vuruş anında hedefe değer (#187).</summary>
    public sealed class GangSwingTests
    {
        private const float Windup = 0.45f;
        private const float Reach = 0.105f;

        [Test]
        public void HandLeaves_SoThatItArrives_WhenTheHitLands([Values(0.004f, 0.016f, 0.033f)] float dt)
        {
            var swing = new GangSwing();
            swing.Begin(Windup, Reach);
            var struck = -1f;
            var landed = -1f;
            for (var t = dt; t < 1f; t += dt)
            {
                var step = swing.Tick(dt);
                if ((step & GangSwing.Step.Strike) != 0)
                {
                    Assert.Less(struck, 0f, "el bir kez yola çıkar");
                    struck = t;
                }

                if ((step & GangSwing.Step.Land) != 0)
                {
                    Assert.Less(landed, 0f, "vuruş bir kez iner");
                    landed = t;
                }
            }

            Assert.AreEqual(Windup, landed, dt + 1e-3f, "vuruşun zamanı değişmez");
            Assert.AreEqual(Windup - Reach, struck, dt + 1e-3f);
            Assert.IsFalse(swing.Active);
        }

        [Test]
        public void OneLongFrame_DoesBoth()
        {
            var swing = new GangSwing();
            swing.Begin(Windup, Reach);
            Assert.AreEqual(GangSwing.Step.Strike | GangSwing.Step.Land, swing.Tick(1f));
        }

        [Test]
        public void Cancelled_NeverLands()
        {
            var swing = new GangSwing();
            swing.Begin(Windup, Reach);
            swing.Tick(0.2f);
            swing.Cancel();
            Assert.AreEqual(GangSwing.Step.None, swing.Tick(1f));
        }

        [Test]
        public void OnPlayer_IsTheSideFacingTheAttacker()
        {
            var point = GangSwing.OnPlayer(new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0.08f, 1.4f), 1.35f, 0.25f);
            Assert.That(Vector3.Distance(new Vector3(0f, 1.43f, 1.15f), point), Is.LessThan(1e-3f));
        }

        [Test]
        public void OnMachine_IsTheNearestPointOfTheFront()
        {
            // Makine x = 5.6'da, önü -x'e bakar.
            var machine = new Pose(new Vector3(5.6f, 0f, 2.5f), Quaternion.Euler(0f, 270f, 0f));
            var front = new Vector2(0.4f, 0.25f);
            var straight = GangSwing.OnMachine(new Vector3(4.6f, 0.05f, 2.5f), machine, front, 1.2f);
            Assert.That(Vector3.Distance(new Vector3(5.2f, 1.2f, 2.5f), straight), Is.LessThan(1e-3f));

            Assert.That(Vector3.Distance(new Vector3(4.65f, 0f, 2.5f), GangSwing.BeforeMachine(machine, 0.95f)), Is.LessThan(1e-3f), "önünde durur");
            Assert.That(Vector3.Distance(new Vector3(4.65f, 0f, 3.1f), GangSwing.BeforeMachine(machine, 0.95f, 0.6f)), Is.LessThan(1e-3f), "önü doluysa yanında");
            var aside = GangSwing.OnMachine(new Vector3(4.7f, 0.05f, 3.2f), machine, front, 1.2f);
            Assert.That(Vector3.Distance(new Vector3(5.2f, 1.2f, 2.75f), aside), Is.LessThan(1e-3f), "yandan gelen kenarına vurur");
        }
    }
}
