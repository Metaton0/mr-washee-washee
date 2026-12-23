using MrWashee.Venue;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace MrWashee.Upgrades.Tests
{
    /// <summary>Build modu kurulumu (#143): ayar sayıları docs/10'la, sahne bağlantıları kurulum scriptiyle tutarlı mı?</summary>
    public class BuildSetupTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/Upgrades/Data/BuildConfig.asset";
        private const string OrdersConfigPath = "Assets/_Project/Systems/Orders/Data/OrdersConfig.asset";

        [Test]
        public void BuildConfig_NumbersMatchDocs10()
        {
            var config = AssetDatabase.LoadAssetAtPath<BuildConfig>(ConfigPath);

            Assert.IsNotNull(config, "BuildConfig yok: MrWashee/Kurulum/Build Modu");
            Assert.AreEqual(0.5f, config.CellSize, 1e-5f);
            Assert.AreEqual(0.5f, config.SellRefundRatio, 1e-5f);
            // Odalar sırayla açılır: önce gazinonun arka bölümü, sonra çamaşırhanenin sol bölümü (küçük başlangıç, #155), en son
            // genişletme (#143).
            var back = config.RoomEntries[0];
            Assert.AreEqual(VenueRooms.CasinoBack, back.id);
            Assert.AreEqual(600, back.price);
            Assert.AreEqual(2, back.unlockDay);
            var left = config.RoomEntries[1];
            Assert.AreEqual(VenueRooms.LaundromatLeft, left.id);
            Assert.AreEqual(900, left.price);
            Assert.AreEqual(4, left.unlockDay);
            var room = config.RoomEntries[2];
            Assert.AreEqual(VenueRooms.CasinoExtension, room.id);
            Assert.AreEqual(1500, room.price);
            Assert.AreEqual(6, room.unlockDay, "demo 1-5. günler etkilenmesin");
            Assert.IsNotNull(config.Layout);
        }

        [Test]
        public void TierConfig_Table3NeedsItsUpgrade()
        {
            var config = AssetDatabase.LoadAssetAtPath<ItemTierConfig>("Assets/_Project/Systems/Upgrades/Data/ItemTierConfig.asset");
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>("Assets/_Project/Systems/Upgrades/Data/Upgrade_Table3.asset");

            var found = false;
            foreach (var entry in config.Entries)
            {
                if (entry.id == VenueTierState.Table(3))
                {
                    found = true;
                    Assert.AreEqual(upgrade.Id, entry.requiresUpgrade);
                }
                else
                {
                    Assert.IsTrue(string.IsNullOrEmpty(entry.requiresUpgrade), entry.id);
                }
            }

            Assert.IsTrue(found);
        }

        [Test]
        public void BuildConfig_ItemPricesMatchOrdersCatalog()
        {
            var config = AssetDatabase.LoadAssetAtPath<BuildConfig>(ConfigPath);
            var orders = AssetDatabase.LoadAssetAtPath<ScriptableObject>(OrdersConfigPath);
            Assert.IsNotNull(orders, "OrdersConfig yok");
            var catalog = new SerializedObject(orders).FindProperty("_catalog");

            foreach (var item in config.Items)
            {
                var found = false;
                for (var i = 0; i < catalog.arraySize; i++)
                {
                    var entry = catalog.GetArrayElementAtIndex(i);
                    if (entry.FindPropertyRelative("id").stringValue == item.id)
                    {
                        found = true;
                        Assert.AreEqual(entry.FindPropertyRelative("price").intValue, item.price, item.id);
                        Assert.IsTrue(entry.FindPropertyRelative("placeable").boolValue, item.id + " siparişte yerleşebilir olmalı");
                    }
                }

                Assert.IsTrue(found, item.id + " sipariş kataloğunda yok");
                Assert.IsNotNull(item.material, item.id);
            }
        }

        [Test]
        public void BuildConfig_AreasComeFromVenueLayout()
        {
            var config = AssetDatabase.LoadAssetAtPath<BuildConfig>(ConfigPath);

            var open = config.CreateBaseAreas();
            var back = config.CreateRooms()[0].Area;
            var extension = config.CreateRooms()[2].Area;

            Assert.AreEqual(2, open.Count, "küçük başlangıç: gazinonun ön bölümü ve bar koridoru (#155)");
            Assert.AreEqual(new CellRect(13, 28, 24, 50), extension);
            foreach (var area in open)
            {
                Assert.IsFalse(area.Overlaps(extension), "genişletmeyle arada duvar var");
                Assert.IsFalse(area.Overlaps(back), "arka bölümle arada ara duvar var");
            }

            Assert.IsFalse(back.Overlaps(extension));
            Assert.AreEqual(default(CellRect), config.CreateRooms()[1].Area, "eşya yalnızca gazinoya konur; çamaşırhanenin alanı boş");
        }

        [Test]
        public void EveryRoom_HasItsNameInBothLanguages()
        {
            var config = AssetDatabase.LoadAssetAtPath<BuildConfig>(ConfigPath);
            foreach (var code in new[] { "tr", "en" })
            {
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(
                    $"Assets/_Project/Shared/Localization/Data/Tables/UI_{code}.asset");
                Assert.IsNotNull(table, code);
                foreach (var room in config.RoomEntries)
                {
                    var entry = table.GetEntry("build." + room.id);
                    Assert.IsNotNull(entry, $"build.{room.id} ({code}): MrWashee/Kurulum/Build Modu");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Value), room.id);
                }
            }
        }

        [Test]
        public void VenueScene_HasWiredBuildController()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Venue.unity", OpenSceneMode.Additive);
            try
            {
                BuildController controller = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    controller = controller != null ? controller : root.GetComponentInChildren<BuildController>(true);
                }

                Assert.IsNotNull(controller, "Upgrades_Build yok");
                var so = new SerializedObject(controller);
                Assert.IsNotNull(so.FindProperty("_config").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_view").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_ghostMaterial").objectReferenceValue);
                Assert.IsNotNull(controller.GetComponent<FishNet.Object.NetworkObject>());

                // Yenileme satırları panele sığmaz: liste kaydırılabilir olmalı.
                var view = new SerializedObject(so.FindProperty("_view").objectReferenceValue);
                var scroll = false;
                for (var t = (Transform)view.FindProperty("_rowsParent").objectReferenceValue; t != null; t = t.parent)
                {
                    scroll |= t.GetComponent("ScrollRect") != null;
                }

                Assert.IsTrue(scroll, "satır listesi kaydırılamıyor");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Satılan her odanın mekanda yıkılacak duvarı ve kapalı kökü vardır; yoksa para gider, bir şey açılmaz.</summary>
        [Test]
        public void EveryRoomForSale_HasItsWallAndRoot()
        {
            var config = AssetDatabase.LoadAssetAtPath<BuildConfig>(ConfigPath);
            var prefabs = new[] { "BackRoom", "Laundromat" };
            foreach (var room in config.RoomEntries)
            {
                var walls = 0;
                var roots = 0;
                foreach (var name in prefabs)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Systems/Venue/Prefabs/{name}.prefab").transform;
                    walls += Find(prefab, VenueRooms.WallObjectName(room.id)) != null ? 1 : 0;
                    roots += Find(prefab, VenueRooms.RoomObjectName(room.id)) != null ? 1 : 0;
                }

                Assert.AreEqual(1, walls, room.id + " duvarı");
                Assert.AreEqual(1, roots, room.id + " kökü");
            }
        }

        [Test]
        public void BackRoom_HasBreakableWallAndHiddenExtension()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab");
            var room = Find(prefab.transform, VenueRooms.RoomObjectName(VenueRooms.CasinoExtension));
            var wall = Find(prefab.transform, VenueRooms.WallObjectName(VenueRooms.CasinoExtension));

            Assert.IsNotNull(room, "genişletme odası yok: MrWashee/Kurulum/Venue Buyut");
            Assert.IsNotNull(wall, "yıkılabilir duvar yok");
            Assert.IsFalse(room.gameObject.activeSelf, "oda baştan kapalı");
            Assert.IsTrue(wall.gameObject.activeSelf, "duvar baştan duruyor");
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            return null;
        }
    }
}
