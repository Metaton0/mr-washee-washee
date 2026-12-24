using System.Collections.Generic;
using System.Linq;
using FishNet.Object;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>
    /// Küçük başlangıç (#155, docs/26 §1): gazinonun arka bölümü ve çamaşırhanenin sol bölümü L duvarla kapalı başlar; bar, ön bölüm
    /// ve tezgahın arkası açık.
    /// </summary>
    public sealed class VenueSmallStartTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/Venue/Data/VenueLayoutConfig.asset";
        private const string BackRoomPath = "Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab";

        /// <summary>Oyuncunun kapsülü: yarıçap + deri payı ve boy (m). Player prefab'ındaki CharacterController ile aynı.</summary>
        private const float PlayerRadius = 0.38f;
        private const float PlayerHeight = 1.8f;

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
        public void LaundromatPrefab_HasClosedLeftRoomAndBreakableWall()
        {
            var prefab = Laundromat();
            var room = prefab.Find(VenueRooms.RoomObjectName(VenueRooms.LaundromatLeft));
            Assert.IsNotNull(room, "Room_laundromat_left yok: MrWashee/Kurulum/Venue Kucuk Baslangic");
            Assert.IsFalse(room.gameObject.activeSelf, "oda kapalı başlar");
            var wall = LeftWall();
            Assert.IsTrue(wall.gameObject.activeSelf);
            Assert.AreEqual(2, wall.GetComponentsInChildren<BoxCollider>(true).Length, "L duvar: iki parça, ikisi de çarpışır");

            var area = Config().LaundromatLeftArea();
            var pieces = WallBounds();
            Assert.AreEqual(area.yMin, pieces[0].max.z, 0.01f, "enine parça alanın önünde");
            Assert.AreEqual(area.xMax, pieces[1].min.x, 0.01f, "boyuna parça alanın sağında");
            Assert.AreEqual(area.yMax, pieces[1].max.z, 0.01f, "arka duvara kadar");
        }

        [Test]
        public void LeftArea_IsLaundromatOnly_AndLeavesTheBiggerPartOpen()
        {
            var config = Config();
            var layout = config.CreateLayout();
            var area = config.LaundromatLeftArea();
            Assert.GreaterOrEqual(area.xMin, -layout.HalfWidth);
            Assert.LessOrEqual(area.yMax, layout.LaundromatDepth);
            Assert.Greater(area.width * area.height, 10f, "açılınca fark edilsin");
            Assert.Less(area.width * area.height, layout.HalfWidth * 2f * layout.LaundromatDepth * 0.3f, "asıl oda baştan açık");
        }

        /// <summary>Duvar dururken oyuncu tezgahın arkasına iki ucundan da girer, adanın iki yanından da geçer.</summary>
        [Test]
        public void WithTheWallStanding_PlayerWalksAroundCounterAndIsland()
        {
            var root = PrefabUtility.LoadPrefabContents(VenueLayoutSetup.LaundromatPath);
            try
            {
                Physics.SyncTransforms();
                AssertWalkable(root.scene.GetPhysicsScene(), new Vector2(-1.5f, 1.2f), new Vector2(-1.7f, 0.6f), new Vector2(-4f, 0.6f),
                    new Vector2(-4f, 4.3f), new Vector2(-1.9f, 4.3f), new Vector2(-1.9f, 7.3f), new Vector2(0f, 7.35f),
                    new Vector2(1f, 7.35f), new Vector2(1.9f, 6f));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssertWalkable(PhysicsScene physics, params Vector2[] path)
        {
            var hits = new Collider[8];
            for (var i = 1; i < path.Length; i++)
            {
                for (var t = 0f; t <= 1f; t += 0.02f)
                {
                    var p = Vector2.Lerp(path[i - 1], path[i], t);
                    // Zemine değmesin diye biraz yukarıdan başlar.
                    var count = physics.OverlapCapsule(new Vector3(p.x, PlayerRadius + 0.05f, p.y), new Vector3(p.x, PlayerHeight - PlayerRadius, p.y),
                        PlayerRadius, hits, ~0, QueryTriggerInteraction.Ignore);
                    Assert.AreEqual(0, count, $"({p.x:F2}, {p.y:F2}): geçişi kapatan {(count > 0 ? hits[0].name : "")}");
                }
            }
        }

        [Test]
        public void PlayerCapsule_IsTheOneTheTestsUse()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Systems/Player/Prefabs/Player.prefab").GetComponent<CharacterController>();
            Assert.AreEqual(PlayerRadius, player.radius + player.skinWidth, 0.001f);
            Assert.AreEqual(PlayerHeight, player.height, 0.001f);
        }

        private const float FloorTop = 0.02f;

        [Test]
        public void NoDecor_CrossesTheLeftWall()
        {
            var walls = WallBounds();
            foreach (var r in Laundromat().GetComponentsInChildren<MeshRenderer>())
            {
                // Kapalı çizim: eski gri kutu; görünmez, yalnızca çarpışır.
                if (IsShell(r.transform) || !r.enabled)
                {
                    continue;
                }

                var b = r.bounds;
                if (b.max.y < FloorTop)
                {
                    continue; // Sokağın zemini binanın da altından geçer; duvar onun üstünde başlar.
                }

                foreach (var wall in walls)
                {
                    var inside = wall;
                    inside.Expand(-0.02f);
                    Assert.IsFalse(b.Intersects(inside), $"{r.name} ara duvarın içinden geçiyor: {b.min} - {b.max}");
                }
            }
        }

        [Test]
        public void NothingUsable_IsLockedInTheLeftRoom()
        {
            var config = Config();
            var area = config.LaundromatLeftArea();
            var closed = Rect.MinMaxRect(area.xMin, area.yMin - config.WallThickness, area.xMax + config.WallThickness, area.yMax);
            foreach (Transform anchor in Laundromat().Find(VenueAnchors.Root))
            {
                Assert.IsFalse(closed.Contains(new Vector2(anchor.position.x, anchor.position.z)), "yer işareti kapalı bölümde: " + anchor.name);
            }

            var scene = EditorSceneManager.OpenScene(VenueLayoutSetup.ScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (var item in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<NetworkObject>(true)))
                {
                    var p = item.transform.position;
                    Assert.IsFalse(closed.Contains(new Vector2(p.x, p.z)), "kapalı bölümde kaldı: " + item.name);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void LeftWall_LooksLikeTheOtherWalls_AndIsNotBaked()
        {
            var wall = LeftWall();
            foreach (var piece in wall.Cast<Transform>().Where(t => t.GetComponent<MeshRenderer>() != null))
            {
                Assert.AreEqual("Cozy_Wall", piece.GetComponent<MeshRenderer>().sharedMaterial.name, piece.name);
                Assert.IsNotNull(piece.Find(CozyKitSetup.WainscotName), piece.name + ": lambri yok");
                foreach (var r in piece.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.AreEqual(ReceiveGI.LightProbes, r.receiveGI, r.name + " pişirmede yoktu");
                    Assert.IsNotNull(r.GetComponent<MeshFilter>().sharedMesh, r.name);
                }
            }
        }

        /// <summary>Köşede kaplama duvarın ucunu da sarar: altındaki duvar rengi şerit halinde görünmez.</summary>
        [TestCase("Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab", VenueTierSetup.BreakableLeftWall)]
        [TestCase(BackRoomPath, VenueTierSetup.BreakableBackWall)]
        public void CornerOfTheWall_IsCovered(string prefab, string path)
        {
            var wall = AssetDatabase.LoadAssetAtPath<GameObject>(prefab).transform.Find(path);
            var across = wall.Find(wall.name + VenueLayoutSetup.AcrossSuffix);
            var along = wall.Find(wall.name + VenueLayoutSetup.AlongSuffix);
            var box = CozyKitSetup.BoxBounds(across);
            foreach (var name in new[] { CozyKitSetup.WainscotName, CozyKitSetup.RailName })
            {
                var cover = CozyKitSetup.BoxBounds(across.Find(name));
                Assert.Less(cover.min.x, box.min.x - 0.01f, name);
                Assert.Greater(cover.max.x, box.max.x + 0.01f, name);
                // Boyuna parçanın kaplamasıyla aynı düzlemde değil (titremesin): enine olan önde.
                var side = CozyKitSetup.BoxBounds(along.Find(name));
                Assert.IsTrue(cover.min.x < side.min.x - 0.001f || cover.max.x > side.max.x + 0.001f, name + " köşede çakışıyor");
            }
        }

        private static Transform Laundromat()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VenueLayoutSetup.LaundromatPath);
            Assert.IsNotNull(prefab);
            return prefab.transform;
        }

        private static Transform LeftWall()
        {
            var wall = Laundromat().Find("Shell/" + VenueRooms.WallObjectName(VenueRooms.LaundromatLeft));
            Assert.IsNotNull(wall, "ara duvar yok: MrWashee/Kurulum/Venue Kucuk Baslangic");
            return wall;
        }

        /// <summary>Enine ve boyuna parça.</summary>
        private static List<Bounds> WallBounds()
        {
            var wall = LeftWall();
            return new[] { VenueLayoutSetup.AcrossSuffix, VenueLayoutSetup.AlongSuffix }
                .Select(suffix => CozyKitSetup.BoxBounds(wall.Find(wall.name + suffix))).ToList();
        }

        /// <summary>Duvar, zemin, tavan ve onların kaplaması (köşelerde birbirine değerler).</summary>
        private static bool IsShell(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                if (t.name.StartsWith("Wall_") || t.name == "Floor" || t.name == "Ceiling" || t.name == "Street")
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void RoomIds_AreStableText()
        {
            Assert.AreEqual("room.laundromat_left", VenueRooms.LaundromatLeft);
            Assert.AreEqual("Room_laundromat_left", VenueRooms.RoomObjectName(VenueRooms.LaundromatLeft));
            Assert.AreEqual("Wall_Breakable_laundromat_left", VenueRooms.WallObjectName(VenueRooms.LaundromatLeft));
            Assert.AreEqual("room.casino_back", VenueRooms.CasinoBack);
            Assert.AreEqual("Room_casino_back", VenueRooms.RoomObjectName(VenueRooms.CasinoBack));
            Assert.AreEqual("Wall_Breakable_casino_back", VenueRooms.WallObjectName(VenueRooms.CasinoBack));
        }
    }
}
