using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Küçük başlangıç (#155, docs/26 §1): gazinonun arka bölümü L duvarla kapalı başlar, bar ve ön bölüm açık.</summary>
    public sealed class VenueSmallStartTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/Venue/Data/VenueLayoutConfig.asset";
        private const string BackRoomPath = "Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab";

        private static VenueLayoutConfig Config()
        {
            var config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath);
            Assert.IsNotNull(config, "VenueLayoutConfig yok");
            return config;
        }

        [Test]
        public void OpenAreasAndBackArea_DoNotOverlap_AndStayInsideCasino()
        {
            var config = Config();
            var casino = config.CasinoArea();
            var back = config.CasinoBackArea();
            Assert.IsTrue(casino.Contains(back.min) && casino.Contains(back.max - Vector2.one * 0.001f), "arka bölüm gazinonun içinde");
            foreach (var open in config.CasinoOpenAreas())
            {
                Assert.IsFalse(open.Overlaps(back), "açık alan arka bölümle çakışmaz: " + open);
                Assert.IsTrue(casino.Contains(open.min), "açık alan gazinonun içinde: " + open);
            }
        }

        [Test]
        public void OpenPart_IsSmallerThanCasino_ButAtLeastHalf()
        {
            var config = Config();
            var casino = config.CasinoArea();
            var open = 0f;
            foreach (var area in config.CasinoOpenAreas())
            {
                open += area.width * area.height;
            }

            var total = casino.width * casino.height;
            Assert.Less(open, total * 0.8f, "küçük başlar");
            Assert.Greater(open, total * 0.5f, "iki masa, kasa ve bar sığar");
        }

        [Test]
        public void BarCornerAndFrontTables_AreInOpenPart()
        {
            var config = Config();
            var casino = config.CasinoArea();
            var barCorner = new Vector2(casino.xMin + 1f, casino.yMax - 1f);
            var front = new Vector2(0f, casino.yMin + 2f);
            var open = config.CasinoOpenAreas();
            Assert.IsTrue(open[0].Contains(front) || open[1].Contains(front), "ön bölüm açık");
            Assert.IsTrue(open[0].Contains(barCorner) || open[1].Contains(barCorner), "bar köşesi açık");
            Assert.IsFalse(config.CasinoBackArea().Contains(barCorner));
        }

        [Test]
        public void BackRoomPrefab_HasClosedCasinoBackRoomAndBreakableWall()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BackRoomPath);
            Assert.IsNotNull(prefab);
            var room = prefab.transform.Find(VenueRooms.RoomObjectName(VenueRooms.CasinoBack));
            Assert.IsNotNull(room, "Room_casino_back yok");
            Assert.IsFalse(room.gameObject.activeSelf, "oda kapalı başlar");
            var wall = prefab.transform.Find("Shell/" + VenueRooms.WallObjectName(VenueRooms.CasinoBack));
            Assert.IsNotNull(wall, "ara duvar yok");
            Assert.IsTrue(wall.gameObject.activeSelf);
            Assert.AreEqual(2, wall.GetComponentsInChildren<BoxCollider>(true).Length, "L duvar: iki parça, ikisi de çarpışır");
        }

        [Test]
        public void RoomIds_AreStableText()
        {
            Assert.AreEqual("room.casino_back", VenueRooms.CasinoBack);
            Assert.AreEqual("Room_casino_back", VenueRooms.RoomObjectName(VenueRooms.CasinoBack));
            Assert.AreEqual("Wall_Breakable_casino_back", VenueRooms.WallObjectName(VenueRooms.CasinoBack));
        }
    }
}
