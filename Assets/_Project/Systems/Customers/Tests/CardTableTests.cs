using System;
using System.Collections.Generic;
using MrWashee.Characters;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Customers.Tests
{
    /// <summary>Masadakiler birlikte bir el oynar (#159): sıra döner, biri kazanır, hareketler geçerlidir.</summary>
    public sealed class CardTableTests
    {
        private static readonly CardRoundTimes Times = new CardRoundTimes { Deal = 1f, Think = 2f, Bet = 1f, Reveal = 1f, Result = 2f, Rest = 1f };
        private const float Top = 0.78f;
        private static readonly Vector3 Head = new Vector3(0f, 1.05f, 0.05f);

        private static CardTable Table(params object[] who)
        {
            var table = new CardTable(Times, new System.Random(7));
            for (var i = 0; i < who.Length; i++)
            {
                table.Join(who[i], i);
            }

            return table;
        }

        [Test]
        public void Turns_GoAround_OneAtATime()
        {
            object a = "a", b = "b", c = "c";
            var table = Table(a, b, c);
            Assert.AreEqual(SeatAct.Deal, table.At(a, 0d).Act);

            var order = new[] { a, b, c };
            for (var i = 0; i < order.Length; i++)
            {
                var now = Times.Deal + i * (Times.Think + Times.Bet) + 0.5f;
                Assert.AreEqual(SeatAct.Think, table.At(order[i], now).Act);
                Assert.AreEqual(SeatAct.Bet, table.At(order[i], now + Times.Think).Act);
                var other = table.At(order[(i + 1) % 3], now);
                Assert.AreEqual(SeatAct.Watch, other.Act);
                Assert.AreSame(order[i], other.Focus, "Herkes sırası gelene bakar.");
            }
        }

        [Test]
        public void Result_HasExactlyOneWinner_AndEveryoneSeesTheSame()
        {
            object a = "a", b = "b", c = "c";
            var table = Table(a, b, c);
            table.At(a, 0d);
            var now = Times.Total(3) - Times.Rest - 0.5f;
            var wins = 0;
            foreach (var who in new[] { a, b, c })
            {
                var moment = table.At(who, now);
                wins += moment.Act == SeatAct.Win ? 1 : 0;
                Assert.AreSame(table.Winner, moment.Focus);
            }

            Assert.AreEqual(1, wins);
        }

        [Test]
        public void Newcomer_WatchesWithoutCards_ThenJoinsTheNextRound()
        {
            object a = "a", b = "b";
            var table = Table(a);
            table.At(a, 0d);
            table.Join(b, 1f);
            Assert.AreEqual(SeatAct.Watch, table.At(b, 1.5d).Act);
            Assert.IsFalse(table.At(b, 1.5d).HasCards);

            var next = table.At(b, Times.Total(1) + 0.1d);
            Assert.AreEqual(SeatAct.Deal, next.Act);
            Assert.AreEqual(2, table.PlayerCount);
        }

        [Test]
        public void Leaving_MidRound_DoesNotBreakTheRound()
        {
            object a = "a", b = "b";
            var table = Table(a, b);
            table.At(a, 0d);
            table.Leave(a);
            Assert.AreEqual(1, table.MemberCount);
            Assert.DoesNotThrow(() => table.At(b, 2d));
            table.At(b, Times.Total(2) + 0.1d);
            Assert.AreEqual(1, table.PlayerCount);
        }

        [Test]
        public void Alone_SometimesWins_SometimesLoses()
        {
            object a = "a";
            var table = Table(a);
            var acts = new HashSet<SeatAct>();
            for (var round = 0; round < 40; round++)
            {
                table.At(a, round * 100d);
                acts.Add(table.At(a, round * 100d + Times.Total(1) - Times.Rest - 0.5d).Act);
            }

            CollectionAssert.AreEquivalent(new[] { SeatAct.Win, SeatAct.Lose }, acts);
        }

        [Test]
        public void EveryMove_KeepsHandsOverTheTable_AndWithinReach([Values] SeatAct act, [Values(0, 1, 2, 3, 4, 5)] int variant)
        {
            var moves = new SeatMoves();
            for (var t = 0f; t <= 1f; t += 0.05f)
            {
                var pose = moves.Pose(new SeatMoment(act, t, null, variant, true, true), Top, Head, true);
                foreach (var hand in new[] { pose.Left, pose.Right })
                {
                    Assert.GreaterOrEqual(hand.Wrist.y, Top, "El masanın içine girmesin.");
                    Assert.Less(Mathf.Abs(hand.Wrist.x), 0.45f);
                    Assert.Less(hand.Wrist.z, 0.6f);
                    Assert.Greater(hand.Fingers.magnitude, 0.1f);
                    Assert.Greater(Vector3.Cross(hand.Fingers, hand.Palm).magnitude, 0.05f, "Parmak ve avuç yönü aynı olmasın.");
                }
            }
        }

        [TestCase(0.99f)]
        [TestCase(0.89f)]
        [TestCase(0.81f)]
        public void Cards_StayBelowAndAheadOfTheFace_ForEveryHeight(float headHeight)
        {
            const float top = 0.75f;
            var moves = new SeatMoves();
            var head = new Vector3(0f, headHeight, 0.15f);
            var moment = new SeatMoment(SeatAct.Watch, 0.5f, null, 0, true, true);
            var wrist = moves.Pose(moment, top, head, true).Left.Wrist;
            Assert.GreaterOrEqual(wrist.y, top + 0.03f, "El masanın içinde.");
            Assert.LessOrEqual(wrist.y, Mathf.Max(top + 0.05f, headHeight - 0.13f), "El yüzün önünde.");
            Assert.GreaterOrEqual(wrist.z - head.z, 0.15f, "El yüze değiyor.");
        }
    }
}
