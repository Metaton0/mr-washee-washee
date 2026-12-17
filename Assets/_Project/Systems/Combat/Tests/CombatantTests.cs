using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Combat.Tests
{
    public sealed class CombatantTests
    {
        private static readonly RoleCombatSettings Brawler = new RoleCombatSettings(2, 0.4f, 2f, 0.35f);
        private static readonly RoleCombatSettings Other = new RoleCombatSettings(4, 0.8f, 1f, 0.45f);

        private static readonly CombatSettings Settings = new CombatSettings(
            punchShove: 0.6f, staggerSeconds: 0.45f, knockdownLaunchSpeed: 4f, chargedLaunchSpeed: 9f, launchUpSpeed: 3f,
            downSeconds: 3f, getUpSeconds: 0.8f, stunResetSeconds: 4f, pushShove: 1.2f, itemStunMultiplier: 2f,
            itemLaunchMultiplier: 1.5f);

        [Test]
        public void Punch_Staggers_AndRecovers()
        {
            var c = new Combatant();
            var r = c.Hit(HitKind.Punch, 0f, Other, Settings);
            Assert.AreEqual(HitEffect.Stagger, r.Effect);
            Assert.AreEqual(0.6f, r.ShoveDistance);
            Assert.IsTrue(r.Damaging);
            Assert.AreEqual(CombatState.Staggered, c.State);
            Assert.AreEqual(CombatTransition.Recovered, c.Tick(0.5f, false, true, Settings));
            Assert.AreEqual(CombatState.Standing, c.State);
        }

        [Test]
        public void Brawler_KnocksDownInTwoPunches_OthersInFour()
        {
            var a = new Combatant();
            a.Hit(HitKind.Punch, 0f, Brawler, Settings);
            Assert.AreEqual(HitEffect.Knockdown, a.Hit(HitKind.Punch, 0f, Brawler, Settings).Effect);
            Assert.AreEqual(CombatState.Down, a.State);

            var b = new Combatant();
            for (var i = 0; i < 3; i++)
            {
                Assert.AreEqual(HitEffect.Stagger, b.Hit(HitKind.Punch, 0f, Other, Settings).Effect);
            }

            Assert.AreEqual(HitEffect.Knockdown, b.Hit(HitKind.Punch, 0f, Other, Settings).Effect);
        }

        [Test]
        public void MixedAttackers_ShareTheStunMeter()
        {
            var c = new Combatant();
            c.Hit(HitKind.Punch, 0f, Other, Settings);   // 1/4
            c.Hit(HitKind.Punch, 0f, Other, Settings);   // 2/4
            Assert.AreEqual(HitEffect.Knockdown, c.Hit(HitKind.Punch, 0f, Brawler, Settings).Effect); // +1/2
        }

        [Test]
        public void FullChargedPunch_KnocksDownAtOnce_BrawlerFlingsTwiceAsFar()
        {
            var a = new Combatant();
            var brawler = a.Hit(HitKind.Punch, 1f, Brawler, Settings);
            Assert.AreEqual(HitEffect.Knockdown, brawler.Effect);
            Assert.AreEqual(18f, brawler.LaunchSpeed, 1e-4f);

            var b = new Combatant();
            Assert.AreEqual(9f, b.Hit(HitKind.Punch, 1f, Other, Settings).LaunchSpeed, 1e-4f);
        }

        [Test]
        public void EffectiveCharge_BrawlerFillsInHalfTheTime()
        {
            Assert.AreEqual(1f, Combatant.EffectiveCharge(0.4f, Brawler), 1e-5f);
            Assert.AreEqual(0.5f, Combatant.EffectiveCharge(0.4f, Other), 1e-5f);
            Assert.AreEqual(1f, Combatant.EffectiveCharge(5f, Other));
        }

        [Test]
        public void Push_IsHarmless_NeverStuns()
        {
            var c = new Combatant();
            for (var i = 0; i < 10; i++)
            {
                var r = c.Hit(HitKind.Push, 1f, Brawler, Settings);
                Assert.AreEqual(HitEffect.Shove, r.Effect);
                Assert.IsFalse(r.Damaging);
            }

            Assert.AreEqual(0f, c.Stun);
            Assert.AreEqual(CombatState.Standing, c.State);
        }

        [Test]
        public void Item_CountsAsTwoPunches()
        {
            var c = new Combatant();
            c.Hit(HitKind.Item, 0f, Other, Settings);
            Assert.AreEqual(0.5f, c.Stun, 1e-5f);
            Assert.AreEqual(HitEffect.Knockdown, c.Hit(HitKind.Item, 0f, Other, Settings).Effect);
        }

        [Test]
        public void Down_WaitsWhileHeldOrFlying_ThenGetsUpAndStands()
        {
            var c = new Combatant();
            c.Hit(HitKind.Punch, 1f, Other, Settings);

            Assert.AreEqual(CombatTransition.None, c.Tick(10f, held: true, resting: true, Settings));
            Assert.AreEqual(CombatTransition.None, c.Tick(10f, held: false, resting: false, Settings));
            Assert.AreEqual(CombatState.Down, c.State);

            Assert.AreEqual(CombatTransition.None, c.Tick(2f, false, true, Settings));
            Assert.AreEqual(CombatTransition.StartedGettingUp, c.Tick(1.1f, false, true, Settings));
            Assert.AreEqual(CombatState.GettingUp, c.State);
            Assert.AreEqual(CombatTransition.StoodUp, c.Tick(1f, false, true, Settings));
            Assert.AreEqual(CombatState.Standing, c.State);
            Assert.AreEqual(0f, c.Stun);
        }

        [Test]
        public void HittingSomeoneOnTheGround_RelaunchesAndResetsDownTimer()
        {
            var c = new Combatant();
            c.Hit(HitKind.Punch, 1f, Other, Settings);
            c.Tick(2.5f, false, true, Settings);
            var r = c.Hit(HitKind.Punch, 0f, Other, Settings);
            Assert.AreEqual(HitEffect.Knockdown, r.Effect);
            Assert.AreEqual(3f, c.Timer, 1e-5f);
        }

        [Test]
        public void Stun_ResetsAfterAQuietPeriod()
        {
            var c = new Combatant();
            c.Hit(HitKind.Punch, 0f, Other, Settings);
            c.Tick(4.1f, false, true, Settings);
            Assert.AreEqual(0f, c.Stun);
        }
    }
}
