using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Upgrades.Tests
{
    /// <summary>docs/10 dekor: parça başına +2 baz mutluluk (en fazla +20), hile tespitçisi yerleştirir (#134).</summary>
    public class DecorPlacementTests
    {
        private const float Place = 5f;
        private readonly HashSet<string> _owned = new HashSet<string>();

        private DecorPlacement Decor(float max = 20f) => new DecorPlacement(new DecorRules(2f, max, Place), _owned.Contains);

        [SetUp]
        public void SetUp() => _owned.Clear();

        [Test]
        public void NotOwned_CannotPlace_NoBonus()
        {
            var decor = Decor();
            Assert.IsFalse(decor.TryStartPlacing(UpgradeIds.DecorLamp));
            Assert.AreEqual(0f, decor.MoodBonus);
        }

        [Test]
        public void Owned_PlacedAfterPlaceSeconds_GivesBonus()
        {
            _owned.Add(UpgradeIds.DecorLamp);
            var decor = Decor();

            Assert.IsTrue(decor.TryStartPlacing(UpgradeIds.DecorLamp));
            Assert.IsTrue(decor.IsPlacing(UpgradeIds.DecorLamp));
            Assert.IsFalse(decor.TryStartPlacing(UpgradeIds.DecorLamp), "Aynı parça iki kez başlatılmaz.");
            Assert.AreEqual(0f, decor.MoodBonus, "Yerleşmeden mutluluk yok.");

            decor.Tick(Place - 0.1f);
            Assert.IsFalse(decor.IsPlaced(UpgradeIds.DecorLamp));
            decor.Tick(0.2f);

            Assert.IsTrue(decor.IsPlaced(UpgradeIds.DecorLamp));
            Assert.AreEqual(2f, decor.MoodBonus);
            Assert.IsFalse(decor.CanPlace(UpgradeIds.DecorLamp));
        }

        [Test]
        public void Bonus_CappedAtMax()
        {
            var ids = new[] { "a", "b", "c" };
            _owned.UnionWith(ids);
            var decor = Decor(max: 5f);
            foreach (var id in ids)
            {
                decor.TryStartPlacing(id);
            }

            decor.Tick(Place);

            Assert.AreEqual(3, decor.PlacedCount);
            Assert.AreEqual(5f, decor.MoodBonus);
        }

        [Test]
        public void RestorePlaced_CountsAsPlaced()
        {
            var decor = Decor();
            decor.RestorePlaced(new[] { UpgradeIds.DecorRug, UpgradeIds.DecorPainting });

            Assert.IsTrue(decor.IsPlaced(UpgradeIds.DecorRug));
            Assert.AreEqual(4f, decor.MoodBonus);
        }

        [Test]
        public void ShopRestore_RaisesRestored_ButBuyDoesNot()
        {
            var bus = new EventBus();
            var treasury = new Treasury(1000, bus, isAuthority: true);
            var lamp = new UpgradeOffer(UpgradeIds.DecorLamp, "upgrades.item.decor_lamp", 50, 1, UpgradeEffect.Decor);
            var rug = new UpgradeOffer(UpgradeIds.DecorRug, "upgrades.item.decor_rug", 100, 1, UpgradeEffect.Decor);
            var shop = new UpgradeShop(new[] { lamp, rug }, bus, treasury, true, _ => true);
            var restored = new List<string>();
            shop.Restored += ids => restored.AddRange(ids);

            bus.Publish(new DayReportConfirmed(1));
            Assert.AreEqual(UpgradeBuyResult.Bought, shop.TryBuy(UpgradeIds.DecorLamp));
            Assert.IsEmpty(restored, "Yeni alınan parça yerleştirilmeyi bekler.");

            shop.Restore(new[] { UpgradeIds.DecorLamp, UpgradeIds.DecorRug });
            CollectionAssert.AreEqual(new[] { UpgradeIds.DecorRug }, restored.ToArray(), "Zaten alınmış olan tekrar sayılmaz.");
            shop.Dispose();
        }

        [Test]
        public void Roles_AnyonePlaces_NoRoleLock()
        {
            var spotter = new PlayerId(1);
            var brawler = new PlayerId(2);
            var roles = new Roles();
            roles.Set(spotter, RoleId.CheatSpotter);
            roles.Set(brawler, RoleId.Brawler);

            Assert.IsTrue(DecorRoles.CanPlace(roles, spotter));
            Assert.IsTrue(DecorRoles.CanPlace(roles, brawler), "Rol kilidi yok (docs/02).");
            Assert.IsTrue(DecorRoles.CanPlace(null, brawler), "Rol servisi yoksa herkes.");

            roles.Remove(spotter);
            Assert.IsTrue(DecorRoles.CanPlace(roles, brawler), "Tespitçi yoksa dekoru herkes yerleştirir (docs/10).");
        }

        private sealed class Roles : IRoleService
        {
            private readonly Dictionary<PlayerId, RoleId> _roles = new Dictionary<PlayerId, RoleId>();

            public void Set(PlayerId player, RoleId role) => _roles[player] = role;

            public void Remove(PlayerId player) => _roles.Remove(player);

            public RoleId GetRole(PlayerId player) => _roles.TryGetValue(player, out var role) ? role : RoleId.None;

            public bool TryGetPlayer(RoleId role, out PlayerId player)
            {
                foreach (var pair in _roles.Where(p => p.Value == role))
                {
                    player = pair.Key;
                    return true;
                }

                player = default;
                return false;
            }

            public IReadOnlyList<RoleId> EmptyRoles => new RoleId[0];

            public bool CanActAs(PlayerId player, RoleId role) => GetRole(player) == role;
        }
    }
}
