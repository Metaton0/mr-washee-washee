using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Characters.Tests
{
    /// <summary>Yaşam ritmi: göz kırpar, ağırlık değiştirir, alışkanlığını yalnızca boşken yapar (#191).</summary>
    public sealed class LifeMovesTests
    {
        private const float Dt = 1f / 60f;
        private static readonly Manner Tie = new Manner { Habit = Habit.Tie, HabitSeconds = 2f, HabitEvery = 6f, Sway = 0.02f };

        [Test]
        public void Blink_ClosesFully_AndIsShort()
        {
            var life = new LifeRhythm(LifeTimes.Default, 7);
            var closed = 0f;
            var blinks = 0;
            var wasOpen = true;
            for (var t = 0f; t < 60f; t += Dt)
            {
                life.Tick(Dt, default, true, true);
                closed += life.Lids > 0.5f ? Dt : 0f;
                if (life.Lids > 0.95f && wasOpen)
                {
                    blinks++;
                }

                wasOpen = life.Lids < 0.1f || (wasOpen && life.Lids <= 0.95f);
            }

            Assert.Greater(blinks, 8);
            Assert.Less(closed, 5f, "Gözler çoğunlukla açık.");
        }

        [Test]
        public void SameSeed_SameRhythm_OtherSeedDiffers()
        {
            var a = new LifeRhythm(LifeTimes.Default, 1);
            var b = new LifeRhythm(LifeTimes.Default, 1);
            var c = new LifeRhythm(LifeTimes.Default, 2);
            var differs = false;
            for (var i = 0; i < 1200; i++)
            {
                a.Tick(Dt, Tie, true, true);
                b.Tick(Dt, Tie, true, true);
                c.Tick(Dt, Tie, true, true);
                Assert.AreEqual(a.Lids, b.Lids);
                Assert.AreEqual(a.Weight, b.Weight);
                differs |= Mathf.Abs(a.Weight - c.Weight) > 0.1f || Mathf.Abs(a.Lids - c.Lids) > 0.1f;
            }

            Assert.IsTrue(differs);
        }

        [Test]
        public void Habit_RunsWhenFree_AndLetsGoWhenBusy()
        {
            var life = new LifeRhythm(LifeTimes.Default, 3);
            var peak = 0f;
            for (var i = 0; i < 600 && peak < 0.99f; i++)
            {
                life.Tick(Dt, Tie, true, true);
                peak = Mathf.Max(peak, life.HabitWeight);
            }

            Assert.Greater(peak, 0.98f);
            for (var i = 0; i < 40; i++)
            {
                life.Tick(Dt, Tie, true, false);
            }

            Assert.AreEqual(0f, life.HabitWeight, 1e-4f);
        }

        [Test]
        public void Habit_DoesNotRunWhileWalking_UnlessItIsAStrap()
        {
            var strap = new Manner { Habit = Habit.Strap, HabitSeconds = 2f, HabitEvery = 4f, HabitWalking = true };
            var plain = new LifeRhythm(LifeTimes.Default, 3);
            var held = new LifeRhythm(LifeTimes.Default, 3);
            for (var i = 0; i < 1800; i++)
            {
                plain.Tick(Dt, Tie, false, true);
                held.Tick(Dt, strap, false, true);
                Assert.AreEqual(0f, plain.HabitWeight);
            }

            Assert.AreEqual(1f, held.HabitWeight, 1e-3f, "Yürürken askıyı bırakmaz.");
        }

        [Test]
        public void Weight_StaysInRange_AndIsZeroWhenWalking()
        {
            var life = new LifeRhythm(LifeTimes.Default, 5);
            for (var i = 0; i < 3000; i++)
            {
                life.Tick(Dt, default, true, true);
                Assert.LessOrEqual(Mathf.Abs(life.Weight), 1f);
            }

            for (var i = 0; i < 240; i++)
            {
                life.Tick(Dt, default, false, true);
            }

            Assert.Less(Mathf.Abs(life.Weight), 0.02f);
        }

        [Test]
        public void HandsOfEveryHabit_AreWithinArmsReach_AndOutsideTheBody()
        {
            var mouth = new Vector3(0f, 1.52f, 0.14f);
            var shoulder = new Vector3(0.17f, 1.38f, 0.01f);
            foreach (Habit habit in System.Enum.GetValues(typeof(Habit)))
            {
                for (var phase = 0f; phase <= 1f; phase += 0.1f)
                {
                    var pose = HabitPoses.Pose(habit, phase, mouth, shoulder, 0.02f, out var left, out var right);
                    if (right)
                    {
                        Assert.Less(Vector3.Distance(pose.Right.Wrist, shoulder), 0.56f, habit + " yetişmez.");
                        Assert.Greater(pose.Right.Wrist.z, 0.1f, habit + " gövdenin içinde.");
                    }

                    Assert.IsTrue(!left || right);
                }
            }
        }
    }
}
