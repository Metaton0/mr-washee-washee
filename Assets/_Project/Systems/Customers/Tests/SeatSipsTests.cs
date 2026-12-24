using MrWashee.Characters;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Customers.Tests
{
    /// <summary>İçki verilen müşteri gerçekten içer: bardak yudum yudum azalır, yeni içki doldurur.</summary>
    public sealed class SeatSipsTests
    {
        private static readonly SipTimes Times = new SipTimes { FirstDelay = 1f, Gap = 2f, Sip = 1f, SipsPerGlass = 2 };

        private static void Run(SeatSips sips, float seconds, bool free = true)
        {
            for (var t = 0f; t < seconds - 0.001f; t += 0.05f)
            {
                sips.Tick(0.05f, free);
            }
        }

        [Test]
        public void NoDrink_NoGlass_NoSip()
        {
            var sips = new SeatSips(Times);
            Run(sips, 10f);
            Assert.IsFalse(sips.HasGlass);
            Assert.IsFalse(sips.IsSipping);
        }

        [Test]
        public void Glass_EmptiesSipBySip_ThenStaysEmpty()
        {
            var sips = new SeatSips(Times);
            sips.SetServed(1);
            Assert.AreEqual(1f, sips.Level, 1e-4f);
            Run(sips, 2.4f);
            Assert.AreEqual(0.5f, sips.Level, 1e-3f);
            Run(sips, 10f);
            Assert.AreEqual(0f, sips.Level, 1e-3f);
            Assert.IsTrue(sips.HasGlass);
            Assert.IsFalse(sips.IsSipping);
        }

        [Test]
        public void NewDrink_RefillsGlass_SameCountDoesNot()
        {
            var sips = new SeatSips(Times);
            sips.SetServed(1);
            Run(sips, 12f);
            sips.SetServed(1);
            Assert.AreEqual(0f, sips.Level, 1e-3f);
            sips.SetServed(2);
            Assert.AreEqual(1f, sips.Level, 1e-4f);
        }

        [Test]
        public void BusyHand_WaitsToSip_ButFinishesStartedSip()
        {
            var sips = new SeatSips(Times);
            sips.SetServed(1);
            Run(sips, 5f, false);
            Assert.IsFalse(sips.IsSipping);
            Run(sips, 0.2f);
            Assert.IsTrue(sips.IsSipping);
            Run(sips, 1.2f, false);
            Assert.IsFalse(sips.IsSipping);
            Assert.AreEqual(0.5f, sips.Level, 1e-3f);
        }

        [Test]
        public void SipPose_BringsHandFromTableToMouth_AndBack()
        {
            var moves = new SeatMoves();
            var head = new Vector3(0f, 1.05f, 0.05f);
            const float top = 0.78f;
            var glass = new Vector3(0.3f, top, 0.34f);
            var rest = new SeatActing { Right = new HandPose(new Vector3(0.16f, top, 0.3f), Vector3.forward, Vector3.down, 0.2f) };
            var shape = new GlassShape(0.048f, 0.146f, 0.07f);
            float Mouth(float phase) => Vector3.Distance(moves.Sip(rest, phase, glass, head, shape, 28f).Right.Wrist, head);
            Assert.Less(Mouth(0.55f), 0.3f);
            Assert.Less(Vector3.Distance(moves.Sip(rest, 0.23f, glass, head, shape, 28f).Right.Wrist, glass), 0.2f);
            Assert.Greater(Mouth(0.9f), Mouth(0.55f));
            Assert.Less(moves.Sip(rest, 0.55f, glass, head, shape, 28f).Nod, 0f, "Baş içerken geriye yatar.");
        }
    }
}
