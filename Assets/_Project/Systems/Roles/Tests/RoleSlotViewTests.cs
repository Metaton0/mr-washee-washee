using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Roles.Tests
{
    public sealed class RoleSlotViewTests
    {
        private static readonly PlayerId Me = new PlayerId(0);
        private static readonly PlayerId Other = new PlayerId(1);

        private static RoleAssignments WithRoles()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(Me, RoleId.Cashier);
            roles.TryClaim(Other, RoleId.Brawler);
            return roles;
        }

        [Test]
        public void FreeRole_IsFreeAndClickable()
        {
            var state = RoleSlotView.StateOf(WithRoles(), RoleId.Bartender, true, Me, out _);

            Assert.AreEqual(RoleSlotState.Free, state);
            Assert.IsTrue(RoleSlotView.IsInteractable(state));
        }

        [Test]
        public void OwnRole_IsMineAndClickableToRelease()
        {
            var state = RoleSlotView.StateOf(WithRoles(), RoleId.Cashier, true, Me, out var owner);

            Assert.AreEqual(RoleSlotState.Mine, state);
            Assert.AreEqual(Me, owner);
            Assert.IsTrue(RoleSlotView.IsInteractable(state));
        }

        [Test]
        public void OthersRole_IsTakenClosedAndShowsOwner()
        {
            var state = RoleSlotView.StateOf(WithRoles(), RoleId.Brawler, true, Me, out var owner);

            Assert.AreEqual(RoleSlotState.Taken, state);
            Assert.AreEqual(Other, owner);
            Assert.IsFalse(RoleSlotView.IsInteractable(state));
            Assert.AreEqual(2, RoleSlotView.DisplayNumber(owner));
        }

        [Test]
        public void UnknownLocalPlayer_SeesEveryOwnedRoleAsTaken()
        {
            Assert.AreEqual(RoleSlotState.Taken, RoleSlotView.StateOf(WithRoles(), RoleId.Cashier, false, default, out _));
        }

        [Test]
        public void NoService_AllFree()
        {
            Assert.AreEqual(RoleSlotState.Free, RoleSlotView.StateOf(null, RoleId.Cashier, true, Me, out _));
        }

        [TestCase(LanguageCodes.Turkish)]
        [TestCase(LanguageCodes.English)]
        public void PickerTexts_AreFilledInUiTable(string locale)
        {
            var collection = UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection(LocTables.UI);
            var table = collection.GetTable(locale) as UnityEngine.Localization.Tables.StringTable;
            Assert.IsNotNull(table, locale);
            foreach (var key in new List<string> { "roles.picker.title", "roles.picker.you", "roles.picker.player", "roles.status.taken" })
            {
                Assert.IsTrue(TextKey.IsValid(key), key);
                var entry = table.GetEntry(key);
                Assert.IsNotNull(entry, locale + ": " + key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Value), locale + ": " + key);
            }

            StringAssert.Contains("{0}", table.GetEntry("roles.picker.player").Value);
        }
    }
}
