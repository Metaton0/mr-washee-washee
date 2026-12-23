using MrWashee.Characters;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Customers.Tests
{
    /// <summary>Ayaktaki müşterinin elleri nesneye değer (#187): makine, sepet, katlı çamaşır, torba.</summary>
    public sealed class StandMovesTests
    {
        private const float ArmToWrist = 0.37f;
        private const float LongestStretch = 1.5f; // CharacterSet: kol en çok bu kadar uzar.
        private const float CounterEdge = 0.48f;
        private const float CounterTop = 1.06f;

        private static readonly Vector3 Shoulder = new Vector3(0.13f, 1.25f, 0.06f);
        private static readonly Vector3 Hip = new Vector3(0f, 0.85f, 0f);
        private static readonly Vector3 MachineFront = new Vector3(0f, -0.05f, 0.46f);
        private static readonly Vector3 BasketOnCounter = new Vector3(0f, CounterTop, 0.7f);
        private readonly StandMoves _moves = new StandMoves();

        private static StandMoment Moment(StandAct act, float seconds = 0f) =>
            new StandMoment { Act = act, Seconds = seconds, Spot = MachineFront, Shoulder = Shoulder };

        /// <summary>Omuzdan bileğe uzaklık; öne eğilince omuz kalçanın üstünde öne gelir.</summary>
        private static float Reach(StandPose pose, bool right)
        {
            var shoulder = right ? Shoulder : new Vector3(-Shoulder.x, Shoulder.y, Shoulder.z);
            shoulder = Hip + Quaternion.Euler(pose.Hands.Lean, 0f, 0f) * (shoulder - Hip) + Vector3.down * pose.Squat;
            return Vector3.Distance(shoulder, (right ? pose.Hands.Right : pose.Hands.Left).Wrist);
        }

        [Test]
        public void Machine_HandsTouchTheFront_NeverGoThroughIt_AndRestInBetween()
        {
            var touched = 0f;
            var rested = 0f;
            const float step = 0.05f;
            for (var t = 0f; t < _moves.MachineCycle; t += step)
            {
                var pose = _moves.Pose(Moment(StandAct.Machine, t));
                if (!pose.Right)
                {
                    rested += step;
                    Assert.IsFalse(pose.Left, "beklerken iki el de serbest");
                    Assert.AreEqual(0f, pose.Squat);
                    continue;
                }

                var tip = pose.Squat > 0f
                    ? StandMoves.Palm(pose.Hands.Right)
                    : pose.Hands.Right.Wrist + pose.Hands.Right.Fingers.normalized * CarryPoses.Fingertips;
                Assert.LessOrEqual(tip.z, MachineFront.z + 0.001f, "el makinenin içine girmez");
                Assert.Greater(tip.z, MachineFront.z - 0.06f, "el makineden kopmaz");
                Assert.That(tip.y, Is.InRange(0.4f, 1f), "kapak ve düğme hizası");
                Assert.Less(Reach(pose, true), ArmToWrist * LongestStretch, "kol yeter");
                touched += tip.z > MachineFront.z - 0.005f ? step : 0f;
            }

            Assert.Greater(touched, 0.5f, "gerçekten değdi");
            Assert.Greater(rested, 1f, "arada bekler");
        }

        [Test]
        public void MachineWithLaundryInHand_LeftHandKeepsIt_RightHandWorks()
        {
            var worked = false;
            for (var t = 0f; t < _moves.MachineCycle; t += 0.1f)
            {
                var moment = Moment(StandAct.Machine, t);
                moment.Laundry = true;
                moment.Work = 1f;
                var pose = _moves.Pose(moment);
                Assert.IsTrue(pose.Left);
                Assert.AreEqual(0f, pose.Squat, "eli doluyken kapağa eğilmez");
                Assert.AreEqual(pose.Laundry.y, StandMoves.Palm(pose.Hands.Left).y, 1e-3f);
                Assert.LessOrEqual(pose.Laundry.z + 0.13f, MachineFront.z, "çamaşır makineye girmez");
                worked |= pose.Right;
            }

            Assert.IsTrue(worked);
        }

        [Test]
        public void Laundry_LiesOnBothPalms_InFrontOfTheBelly_AndBeforeTheCounter()
        {
            var moment = Moment(StandAct.None);
            moment.Laundry = true;
            var pose = _moves.Pose(moment);
            Assert.IsTrue(pose.Left && pose.Right);
            foreach (var hand in new[] { pose.Hands.Left, pose.Hands.Right })
            {
                Assert.AreEqual(pose.Laundry.y, StandMoves.Palm(hand).y, 1e-3f, "avuç çamaşırın altında");
                Assert.Greater(hand.Palm.y, 0.9f, "avuç yukarı");
            }

            Assert.Greater(pose.Laundry.z - 0.13f, 0.18f, "karnın içine girmez");
            Assert.Less(pose.Laundry.z + 0.13f, CounterEdge, "tezgaha girmez");
            Assert.Less(Reach(pose, true), ArmToWrist * 1.1f);
        }

        [Test]
        public void Bag_HangsFromTheLeftHand_RightHandIsFree()
        {
            var moment = Moment(StandAct.None);
            moment.Bag = true;
            var pose = _moves.Pose(moment);
            Assert.IsTrue(pose.BagInHand);
            Assert.IsTrue(pose.Left);
            Assert.IsFalse(pose.Right);
            Assert.AreEqual(0f, pose.BagOnArm, "sapı avuçta");
            Assert.Greater(StandMoves.Palm(pose.Hands.Left).y, 0.7f, "torba yere değmez");
            Assert.Less(Reach(pose, false), ArmToWrist * 1.1f);
        }

        [Test]
        public void BagAndLaundry_BagHangsFromTheArm()
        {
            var moment = Moment(StandAct.None);
            moment.Bag = moment.Laundry = true;
            var pose = _moves.Pose(moment);
            Assert.IsTrue(pose.Left && pose.Right && pose.BagInHand);
            Assert.Greater(pose.BagOnArm, 0f);
        }

        [Test]
        public void Seated_ThingsAreOnTheFloor_HandsAreFreeForTheTable()
        {
            var moment = Moment(StandAct.None);
            moment.Bag = moment.Laundry = true;
            moment.Seat = 1f;
            var pose = _moves.Pose(moment);
            Assert.IsFalse(pose.Left || pose.Right || pose.BagInHand);
            Assert.AreEqual(0f, pose.Laundry.y, 1e-3f);
            Assert.AreEqual(0f, pose.BagFloor.y, 1e-3f);
            Assert.Greater(Mathf.Abs(pose.Laundry.x), 0.35f, "sandalyenin yanında");
            Assert.Greater(Mathf.Abs(pose.BagFloor.x), 0.35f);
        }

        [Test]
        public void Basket_IsHeldWithBothHands()
        {
            var pose = _moves.Pose(Moment(StandAct.CarryBasket));
            Assert.IsTrue(pose.Left && pose.Right);
            Assert.AreEqual(-pose.Hands.Left.Wrist.x, pose.Hands.Right.Wrist.x, 1e-3f);
            Assert.That(Vector3.Distance(pose.Basket + new Vector3(0.265f, 0.37f, 0f), StandMoves.Palm(pose.Hands.Right)), Is.LessThan(1e-3f), "avuç kulpta");
            Assert.Greater(pose.Basket.z - 0.205f, 0.18f, "karnın içine girmez");
            Assert.Less(Reach(pose, true), ArmToWrist * LongestStretch);
        }

        [Test]
        public void Basket_GoesOverTheEdge_ThenOntoTheCounter()
        {
            var last = _moves.Pose(Moment(StandAct.CarryBasket)).Basket;
            for (var put = 0f; put <= 1f; put += 0.02f)
            {
                var moment = Moment(StandAct.PutBasket);
                moment.Spot = BasketOnCounter;
                moment.Put = put;
                var pose = _moves.Pose(moment);
                Assert.Less(Vector3.Distance(last, pose.Basket), 0.05f, "sıçramaz");
                Assert.Less(Reach(pose, true), ArmToWrist * LongestStretch, "kol yeter");
                if (put > 0.5f)
                {
                    Assert.GreaterOrEqual(pose.Basket.y, CounterTop - 1e-3f, "tezgahın kenarına girmez");
                }

                last = pose.Basket;
            }

            Assert.That(Vector3.Distance(BasketOnCounter, last), Is.LessThan(0.01f));
        }

        [Test]
        public void Peeking_HandsRestOnTheCounter([Values] bool laundry, [Values] bool bag)
        {
            var moment = Moment(StandAct.None);
            moment.Peek = 1f;
            moment.Laundry = laundry;
            moment.Bag = bag;
            var pose = _moves.Pose(moment);
            Assert.IsTrue(pose.Left && pose.Right);
            Assert.AreEqual(CounterTop, StandMoves.Palm(pose.Hands.Right).y, 1e-3f);
            Assert.Greater(StandMoves.Palm(pose.Hands.Right).z, CounterEdge, "tezgahın üstünde");
            Assert.Less(pose.Hands.Right.Palm.y, -0.9f, "avuç aşağı");
            if (laundry)
            {
                Assert.AreEqual(CounterTop, pose.Laundry.y, 1e-3f, "çamaşır tezgahta");
                Assert.Greater(pose.Laundry.z - 0.13f, CounterEdge);
            }
        }

        [Test]
        public void NothingToDo_HandsAreFree()
        {
            var pose = _moves.Pose(Moment(StandAct.None));
            Assert.IsFalse(pose.Left || pose.Right || pose.BagInHand);
            Assert.AreEqual(0f, pose.Squat);
        }
    }
}
