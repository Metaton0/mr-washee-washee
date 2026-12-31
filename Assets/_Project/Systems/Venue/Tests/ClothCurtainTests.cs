using System.Collections.Generic;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Gazino girişinin kapalı perdesi (#209): kapalı durur, geçene yol verir, yeniden kapanır.</summary>
    public sealed class ClothCurtainTests
    {
        private const float Outer = 0.698f;
        private const float Inner = -0.018f;
        private const float Top = 2.108f;
        private const float Bottom = 0.049f;
        private const float BodyRadius = 0.3f;
        private const float Frame = 1f / 60f;

        private readonly List<CurtainBody> _bodies = new();

        private static CurtainSettings Settings() =>
            AssetDatabase.LoadAssetAtPath<CurtainConfig>(CozyKitSetup.CurtainConfigPath).Settings;

        private static CurtainSim NewSim() => new(Settings(), Outer, Inner, Top, Bottom);

        private static CurtainBody Walker(float x, float z, float speed) => new()
        {
            Center = new Vector3(x, 0.9f, z), Radius = BodyRadius, HalfHeight = 0.9f, Velocity = new Vector3(0f, 0f, speed)
        };

        [Test]
        public void AtRest_ClosesTheDoorway_AndSleeps()
        {
            var sim = NewSim();
            _bodies.Clear();
            Assert.IsFalse(sim.Tick(Frame, _bodies));
            Assert.IsTrue(sim.Asleep);
            AssertClosed(sim, 0.001f);
        }

        [TestCase(0f, 3.5f, TestName = "Walk_Middle")]
        [TestCase(0.38f, 3.5f, TestName = "Walk_AlongTheFrame")]
        [TestCase(-0.15f, 6.5f, TestName = "Run_OffCentre")]
        [TestCase(0.1f, -3.5f, TestName = "Walk_BackToDepot")]
        public void Walker_IsNeverInsideTheCloth_AndItClosesAgain(float x, float speed)
        {
            var sim = NewSim();
            var opened = 0f;
            for (var z = -2f * Mathf.Sign(speed); Mathf.Abs(z) <= 2f; z += speed * Frame)
            {
                Tick(sim, Walker(x, z, speed));
                AssertClear(sim, _bodies[0]);
                opened = Mathf.Max(opened, sim.Point(1, sim.Columns, sim.Rows / 2).x - sim.Point(0, sim.Columns, sim.Rows / 2).x);
            }

            Assert.Greater(opened, BodyRadius * 2f, "Perde aralanmadı");
            Settle(sim);
        }

        [TestCase(1.2f)]
        [TestCase(3.5f)]
        [TestCase(6.5f)]
        public void Cloth_StaysStillUntilTouched_ThenIsPushedBeforeItParts(float speed)
        {
            var sim = NewSim();
            var depth = Settings().ContactDepth;
            var pushed = 0f;
            for (var z = -1.5f; z < 0f; z += speed * Frame)
            {
                Tick(sim, Walker(0f, z, speed));
                if (z < -depth - 0.01f)
                {
                    AssertClosed(sim, 0.02f);
                }

                pushed = Mathf.Max(pushed, sim.Point(1, sim.Columns, sim.Rows / 2).z);
            }

            Assert.Greater(pushed, 0.03f, "Kumaş öne itilmedi");
        }

        [Test]
        public void SeveralPeople_CanPassTogether()
        {
            var sim = NewSim();
            for (var i = 0; i < 180; i++)
            {
                var z = -2f + 3f * i * Frame;
                Tick(sim, Walker(-0.3f, z, 3f), Walker(0.3f, z - 0.2f, 3f), Walker(0f, z - 1.2f, 3f), Walker(0.1f, 2f - z, -3f));
                foreach (var body in _bodies)
                {
                    AssertClear(sim, body);
                }
            }

            Settle(sim);
        }

        [Test]
        public void LongFrameAndTeleport_KeepTheClothWhole()
        {
            var sim = NewSim();
            Tick(sim, 2f, Walker(0f, 0f, 500f));
            Tick(sim, 2f, Walker(0.3f, 0.1f, -500f));
            for (var i = 0; i < 30; i++)
            {
                Tick(sim);
            }

            for (var row = 1; row <= sim.Rows; row++)
            {
                var length = (sim.Point(1, sim.Columns, row) - sim.Point(1, sim.Columns, row - 1)).magnitude;
                Assert.Less(length, (Top - Bottom) / sim.Rows * 1.5f);
            }

            Settle(sim);
        }

        [Test]
        public void Model_ClosedPoseMatchesTheCloth()
        {
            var mesh = ClothMesh(out _);
            Assert.IsTrue(mesh.isReadable, "ClothCurtain köşeleri okur (Read/Write)");
            var skin = CurtainSkin.Create(Settings(), mesh.vertices, mesh.normals, mesh.tangents, mesh.uv, out var sim);
            AssertClosed(sim, 0.002f);
            Assert.AreEqual(Outer, sim.Rest(1, 0, 0).x, 0.003f);
            Assert.AreEqual(Top, sim.Rest(1, 0, 0).y, 0.003f);
            skin.Update();
            var rest = mesh.vertices;
            var normals = mesh.normals;
            for (var i = 0; i < rest.Length; i++)
            {
                Assert.Less(Vector3.Distance(rest[i], skin.Vertices[i]), 0.003f, "köşe " + i);
                Assert.Greater(Vector3.Dot(normals[i], skin.Normals[i]), 0.99f, "normal " + i);
            }
        }

        [Test]
        public void CasinoEntrance_HasTheClothWithItsConfig_AndNothingBlocksTheWay()
        {
            ClothMesh(out var curtain);
            Assert.IsNotNull(curtain.Config);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(3f, 0f, 14f), curtain.transform.position), 0.01f);
            Assert.IsNull(curtain.GetComponentInChildren<Collider>(true), "Perde geçişi kapatmaz.");
            Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(curtain.gameObject), "Oynayan mesh static olamaz.");
        }

        private static Mesh ClothMesh(out ClothCurtain curtain)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat));
            curtain = prefab.GetComponentInChildren<ClothCurtain>(true);
            Assert.IsNotNull(curtain, "Laundromat prefab'ında kumaş perde yok");
            return curtain.GetComponent<MeshFilter>().sharedMesh;
        }

        private void Tick(CurtainSim sim, params CurtainBody[] bodies) => Tick(sim, Frame, bodies);

        private void Tick(CurtainSim sim, float dt, params CurtainBody[] bodies)
        {
            _bodies.Clear();
            _bodies.AddRange(bodies);
            sim.Tick(dt, _bodies);
        }

        private void Settle(CurtainSim sim)
        {
            for (var i = 0; i < 900 && !sim.Asleep; i++)
            {
                Tick(sim);
            }

            Assert.IsTrue(sim.Asleep, "Kumaş 15 saniyede durulmadı");
            AssertClosed(sim, 0.05f);
        }

        /// <summary>İki kanadın iç kenarı her yükseklikte buluşur ve kumaş yerindedir.</summary>
        private static void AssertClosed(CurtainSim sim, float tolerance)
        {
            for (var row = 0; row <= sim.Rows; row++)
            {
                Assert.GreaterOrEqual(sim.Point(0, sim.Columns, row).x, sim.Point(1, sim.Columns, row).x, "aralık, satır " + row);
                for (var panel = 0; panel < CurtainSim.Panels; panel++)
                {
                    for (var column = 0; column <= sim.Columns; column++)
                    {
                        Assert.Less((sim.Point(panel, column, row) - sim.Rest(panel, column, row)).magnitude, tolerance + 0.0001f);
                    }
                }
            }
        }

        private static void AssertClear(CurtainSim sim, CurtainBody body)
        {
            for (var panel = 0; panel < CurtainSim.Panels; panel++)
            {
                for (var i = 0; i < (sim.Columns + 1) * sim.Rows; i++)
                {
                    var p = sim.Point(panel, i % (sim.Columns + 1), 1 + i / (sim.Columns + 1));
                    if (p.y > 1.5f)
                    {
                        continue; // Başın yuvarlağı.
                    }

                    // Gövde yandan ince: elips. 1 tam yüzeyi.
                    var away = new Vector2((p.x - body.Center.x) / BodyRadius, (p.z - body.Center.z) / Settings().ContactDepth).magnitude;
                    Assert.Greater(away, 0.8f, $"kumaş gövdenin içinde (kanat {panel}, z {body.Center.z:F2})");
                }
            }
        }
    }
}
