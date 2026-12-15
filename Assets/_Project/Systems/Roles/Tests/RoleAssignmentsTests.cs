using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Roles.Tests
{
    public sealed class RoleAssignmentsTests
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        [Test]
        public void FivePlayers_CanTakeFiveDifferentRoles()
        {
            var roles = new RoleAssignments();
            for (var i = 0; i < RoleIds.All.Length; i++)
            {
                Assert.AreEqual(ClaimResult.Granted, roles.TryClaim(new PlayerId(i + 1), RoleIds.All[i]));
            }

            Assert.AreEqual(5, roles.AssignedCount);
            Assert.IsEmpty(roles.EmptyRoles);
        }

        [Test]
        public void SameRole_CannotBeTakenByTwoPlayers()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.Brawler);

            Assert.AreEqual(ClaimResult.Taken, roles.TryClaim(B, RoleId.Brawler));
            Assert.AreEqual(RoleId.None, roles.GetRole(B));
            Assert.IsTrue(roles.TryGetPlayer(RoleId.Brawler, out var holder));
            Assert.AreEqual(A, holder);
        }

        [Test]
        public void ClaimingOwnRoleAgain_IsGrantedWithoutEvent()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.Cashier);
            var events = 0;
            roles.Changed += _ => events++;

            Assert.AreEqual(ClaimResult.Granted, roles.TryClaim(A, RoleId.Cashier));
            Assert.AreEqual(0, events);
        }

        [Test]
        public void SwitchingRole_FreesThePreviousOne()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.Cashier);
            roles.TryClaim(A, RoleId.Bartender);

            Assert.AreEqual(RoleId.Bartender, roles.GetRole(A));
            Assert.IsFalse(roles.TryGetPlayer(RoleId.Cashier, out _));
            Assert.AreEqual(ClaimResult.Granted, roles.TryClaim(B, RoleId.Cashier));
        }

        [Test]
        public void NoneOrUnknownRole_IsRejected()
        {
            var roles = new RoleAssignments();
            Assert.AreEqual(ClaimResult.UnknownRole, roles.TryClaim(A, RoleId.None));
            Assert.AreEqual(ClaimResult.UnknownRole, roles.TryClaim(A, (RoleId)42));
        }

        [Test]
        public void FewerPlayers_EmptyRolesStayEmpty()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.Laundromat);
            roles.TryClaim(B, RoleId.Brawler);

            CollectionAssert.AreEqual(new[] { RoleId.CheatSpotter, RoleId.Cashier, RoleId.Bartender }, roles.EmptyRoles);
        }

        [Test]
        public void Changed_ReportsPreviousAndNewRole()
        {
            var roles = new RoleAssignments();
            var events = new List<RoleChanged>();
            roles.Changed += events.Add;

            roles.TryClaim(A, RoleId.Cashier);
            roles.TryClaim(A, RoleId.Brawler);
            roles.Release(A);

            Assert.AreEqual(3, events.Count);
            Assert.AreEqual((RoleId.None, RoleId.Cashier), (events[0].PreviousRole, events[0].NewRole));
            Assert.AreEqual((RoleId.Cashier, RoleId.Brawler), (events[1].PreviousRole, events[1].NewRole));
            Assert.AreEqual((RoleId.Brawler, RoleId.None), (events[2].PreviousRole, events[2].NewRole));
        }

        [Test]
        public void PlayerLeft_FreesRole_AndRejoinGetsItBackIfStillFree()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.CheatSpotter);

            roles.PlayerLeft(A);
            Assert.IsFalse(roles.TryGetPlayer(RoleId.CheatSpotter, out _));

            Assert.AreEqual(RoleId.CheatSpotter, roles.PlayerJoined(A));
            Assert.AreEqual(RoleId.CheatSpotter, roles.GetRole(A));
        }

        [Test]
        public void Rejoin_RoleTakenMeanwhile_StaysWithoutRole()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.CheatSpotter);
            roles.PlayerLeft(A);
            roles.TryClaim(B, RoleId.CheatSpotter);

            Assert.AreEqual(RoleId.None, roles.PlayerJoined(A));
            Assert.AreEqual(RoleId.None, roles.GetRole(A));
        }

        [Test]
        public void NewPlayerJoining_GetsNoRoleAutomatically()
        {
            Assert.AreEqual(RoleId.None, new RoleAssignments().PlayerJoined(A));
        }

        [Test]
        public void CanActAs_OwnRoleYes_OtherRoleNo()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.Brawler);
            roles.TryClaim(B, RoleId.Cashier);

            Assert.IsTrue(roles.CanActAs(A, RoleId.Brawler));
            Assert.IsFalse(roles.CanActAs(A, RoleId.Cashier));
            Assert.IsFalse(roles.CanActAs(A, RoleId.Laundromat));
        }

        [Test]
        public void CanActAs_BartenderCoversOnlyEmptyRoles()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.Bartender);
            roles.TryClaim(B, RoleId.Cashier);

            Assert.IsTrue(roles.CanActAs(A, RoleId.Laundromat));
            Assert.IsFalse(roles.CanActAs(A, RoleId.Cashier));
        }

        [Test]
        public void CanActAs_PlayerWithoutRole_No()
        {
            Assert.IsFalse(new RoleAssignments().CanActAs(A, RoleId.Laundromat));
        }

        [Test]
        public void Clear_EmptiesEverythingAndForgetsRejoinMemory()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(A, RoleId.Brawler);
            roles.TryClaim(B, RoleId.Cashier);
            roles.PlayerLeft(B);

            roles.Clear();

            Assert.AreEqual(0, roles.AssignedCount);
            Assert.AreEqual(RoleId.None, roles.PlayerJoined(B));
        }
    }
}
