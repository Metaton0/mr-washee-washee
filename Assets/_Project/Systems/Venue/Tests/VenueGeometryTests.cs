using System.Collections.Generic;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Tests
{
    /// <summary>Faz 2 mekan ölçüsü (docs/26 §1-2, #141): düzen hesabı, dolap mantığı, kurulan sahne.</summary>
    public sealed class VenueGeometryTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/Venue/Data/VenueLayoutConfig.asset";
        private const string LaundromatPath = "Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab";
        private const string VenueScene = "Assets/_Project/Scenes/Venue.unity";

        private static VenueLayout Layout() =>
            new VenueLayout(6f, 10f, 4f, 11f, 3f, new LegacyLayout(5f, 8f, 17.2f, 1.5f, -1.9f, 14.4f));

        [Test]
        public void Layout_RoomBoundaries_FollowDocs()
        {
            var layout = Layout();

            Assert.AreEqual(10f, layout.DepotStartZ);
            Assert.AreEqual(14f, layout.CasinoStartZ);
            Assert.AreEqual(25f, layout.CasinoEndZ);
        }

        [Test]
        public void LegacyDelta_StreetAndCenter_StayPut()
        {
            var layout = Layout();

            Assert.AreEqual(Vector3.zero, layout.LegacyDelta(new Vector3(2f, 0f, -3f)));
            Assert.AreEqual(Vector3.zero, layout.LegacyDelta(new Vector3(-2.5f, 0f, 2.5f)));
        }

        [Test]
        public void LegacyDelta_SideWallItem_MovesWithWall()
        {
            Assert.AreEqual(new Vector3(1f, 0f, 0f), Layout().LegacyDelta(new Vector3(4.6f, 0.45f, 1.5f)));
            Assert.AreEqual(new Vector3(-1f, 0f, 0f), Layout().LegacyDelta(new Vector3(-4.65f, 0.2f, 6f)));
        }

        [Test]
        public void LegacyDelta_OldCurtainAndTables_MoveToCasinoStart()
        {
            Assert.AreEqual(new Vector3(0f, 0f, 6f), Layout().LegacyDelta(new Vector3(3f, 0f, 8f)));
            Assert.AreEqual(new Vector3(0f, 0f, 6f), Layout().LegacyDelta(new Vector3(0.6f, 0f, 14.3f)));
        }

        [Test]
        public void LegacyDelta_BarCorner_LeansOnBackAndLeftWall()
        {
            var delta = Layout().LegacyDelta(new Vector3(-3.4f, 1.2f, 16.8f));

            Assert.AreEqual(-1f, delta.x, 1e-4f);
            Assert.AreEqual(25f - 17.2f, delta.z, 1e-4f);
        }

        [Test]
        public void Cabinet_Toggle_OpensAndCloses()
        {
            var logic = new CabinetLogic(2f);

            logic.Toggle();
            Assert.IsTrue(logic.IsOpen);
            logic.Toggle();
            Assert.IsFalse(logic.IsOpen);
        }

        [Test]
        public void Cabinet_NpcNearby_OpensThenClosesAfterDelay()
        {
            var logic = new CabinetLogic(2f);

            Assert.IsTrue(logic.Tick(0.1f, true));
            Assert.IsTrue(logic.IsOpen);
            Assert.IsFalse(logic.Tick(1.5f, false));
            Assert.IsTrue(logic.IsOpen);
            Assert.IsTrue(logic.Tick(0.6f, false));
            Assert.IsFalse(logic.IsOpen);
        }

        [Test]
        public void Cabinet_OpenedByPlayer_StaysOpenWithoutNpc()
        {
            var logic = new CabinetLogic(2f);
            logic.Toggle();

            Assert.IsFalse(logic.Tick(10f, false));
            Assert.IsTrue(logic.IsOpen);
        }

        [Test]
        public void Config_Asset_ExistsAndMigrated()
        {
            var config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath);

            Assert.IsNotNull(config);
            Assert.IsTrue(config.LegacyMigrated, "Kurulum (MrWashee/Kurulum/Venue Buyut) çalıştırılmalı.");
            Assert.AreEqual(25f, config.CreateLayout().CasinoEndZ, 1e-4f);
        }

        [Test]
        public void Laundromat_HasDepotWithShelves()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LaundromatPath);
            var depot = prefab.transform.Find("Depot");

            Assert.IsNotNull(depot);
            Assert.IsNotNull(depot.Find("Props/Shelf_1"));
            Assert.IsNotNull(depot.Find("Shell/Wall_Back"));
        }

        [Test]
        public void CurtainPassage_IsOnDepotBackWall()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LaundromatPath);
            var passage = prefab.transform.Find(VenueAnchors.Root + "/" + VenueAnchors.CurtainPassage);

            Assert.IsNotNull(passage);
            Assert.AreEqual(14f, passage.position.z, 0.01f);
        }

        [Test]
        public void CasinoEntrance_HasTheLaundromatCurtain_DrawnClosed()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LaundromatPath);
            var curtains = new List<Transform>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if ((t.name == "CurtainDoor" || t.name == "CurtainFrame") && t.parent.name.StartsWith(CozyKitSetup.KitRootName))
                {
                    curtains.Add(t);
                }
            }

            curtains.Sort((a, b) => a.position.z.CompareTo(b.position.z));
            Assert.AreEqual(2, curtains.Count, "Depo kapısı ve gazino girişi");
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(3f, 0f, 10f), curtains[0].position), 0.01f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(3f, 0f, 14f), curtains[1].position), 0.01f);
            Assert.AreEqual("CurtainDoor", curtains[0].name, "Depo kapısındaki perde iki yana açık kalır");
            Assert.AreEqual("CurtainFrame", curtains[1].name, "Gazino girişindeki perde kapalıdır");
            Assert.AreSame(curtains[0].GetComponent<MeshRenderer>().sharedMaterial, curtains[1].GetComponent<MeshRenderer>().sharedMaterial);
            Assert.AreEqual(0f, Quaternion.Angle(curtains[0].rotation, curtains[1].rotation), 0.1f);
            Assert.IsNull(curtains[1].GetComponentInChildren<Collider>(true), "Perde geçişi kapatmaz.");
        }

        [Test]
        public void VenueScene_HasNoCabinetAtTheCasinoEntrance()
        {
            var scene = EditorSceneManager.OpenScene(VenueScene, OpenSceneMode.Additive);
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    Assert.IsNull(root.GetComponentInChildren<SecretCabinet>(true), root.name);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
