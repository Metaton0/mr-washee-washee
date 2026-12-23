using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    /// <summary>Elde sopa/şişe sallanır: geri, ileri, yerine (#186).</summary>
    public sealed class MeleeSwingTests
    {
        private static readonly SwingSettings Settings = new SwingSettings
        {
            WindupSeconds = 0.1f, StrikeSeconds = 0.1f, RecoverSeconds = 0.2f,
            WindupMove = new Vector3(0f, 0f, -0.1f), WindupTurn = new Vector3(-30f, 0f, 0f),
            StrikeMove = new Vector3(-0.2f, 0f, 0.3f), StrikeTurn = new Vector3(90f, 0f, 0f)
        };

        private static void Run(MeleeSwing swing, float seconds)
        {
            for (var t = 0f; t < seconds - 0.001f; t += 0.01f)
            {
                swing.Tick(0.01f, Settings);
            }
        }

        [Test]
        public void Rest_HasNoOffset()
        {
            var swing = new MeleeSwing();
            Assert.IsFalse(swing.IsSwinging);
            Assert.AreEqual(Vector3.zero, swing.Offset(Settings).position);
        }

        [Test]
        public void Swing_GoesBack_ThenForward_ThenReturns()
        {
            var swing = new MeleeSwing();
            swing.Begin();
            Run(swing, 0.09f);
            Assert.Less(swing.Offset(Settings).position.z, -0.05f, "geri çekilme");
            Run(swing, 0.1f);
            Assert.Greater(swing.Offset(Settings).position.z, 0.2f, "vuruş");
            Assert.Greater((swing.Offset(Settings).rotation * Vector3.up).z, 0.8f, "uç öne iner");
            Run(swing, 0.25f);
            Assert.IsFalse(swing.IsSwinging);
            Assert.AreEqual(Vector3.zero, swing.Offset(Settings).position);
        }

        [Test]
        public void StopOnContact_WaitsWhereTheItemTouches()
        {
            var swing = new MeleeSwing();
            swing.Begin();
            swing.StopOnContact(0.05f);
            Run(swing, 0.2f);
            var contact = swing.Offset(Settings).position;
            Assert.AreEqual(Settings.StrikeMove.z, contact.z, 0.02f, "vuruşun sonu");
            Run(swing, 0.05f);
            Assert.AreEqual(contact.z, swing.Offset(Settings).position.z, 0.02f, "değince bekler");
            Run(swing, 0.1f);
            Assert.Less(swing.Offset(Settings).position.z, contact.z - 0.05f, "sonra döner");
        }
    }
}
