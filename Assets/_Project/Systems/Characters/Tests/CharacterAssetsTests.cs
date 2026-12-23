using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Characters.Tests
{
    /// <summary>Görünüş listesi, modeller ve giydirilmiş prefab'lar eksiksiz mi.</summary>
    public sealed class CharacterAssetsTests
    {
        private const string Systems = "Assets/_Project/Systems/";
        private const string SetPath = Systems + "Characters/Data/CharacterSet.asset";
        private static readonly string[] Bones =
        {
            "Body", "Abdomen", "Torso", "Head", "UpperArm.L", "LowerArm.L", "Wrist.L", "UpperArm.R", "LowerArm.R", "Wrist.R",
            "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R"
        };

        private static readonly string[] AllLooks =
        {
            "retired_uncle", "student", "housewife", "courier", "suit_clerk", "tracksuit_youth", "neighbour", "gang_member",
            "gang_leader", "old_man", "thief", "employee", "glutton"
        };

        private static CharacterSet Set()
        {
            var set = AssetDatabase.LoadAssetAtPath<CharacterSet>(SetPath);
            Assert.IsNotNull(set, SetPath);
            return set;
        }

        [TestCaseSource(nameof(AllLooks))]
        public void Look_HasAModel_WithEveryBoneTheViewMoves(string id)
        {
            var look = Set().Find(id);
            Assert.IsNotNull(look, id);
            Assert.IsNotNull(look.Prefab, id + " prefab");
            foreach (var bone in Bones)
            {
                Assert.IsNotNull(look.Prefab.Bone(bone), id + ": " + bone);
            }

            // Gövde kemiği bacakları taşır; yoksa oturunca beden yukarıda kalır, bacak uzar.
            Assert.IsTrue(look.Prefab.Bone("UpperLeg.L").IsChildOf(look.Prefab.Bone("Body")), id + ": gövde kemiği");
        }

        [TestCaseSource(nameof(AllLooks))]
        public void Look_HasEveryClip_AndLodsAndMaterials(string id)
        {
            var prefab = Set().Find(id).Prefab;
            var clips = prefab.Animator.runtimeAnimatorController.animationClips.Select(c => c.name).ToArray();
            foreach (var clip in new[] { "Idle", "Walk", "Run", "Hit", "PunchL", "PunchR", "Interact", "Wave" })
            {
                CollectionAssert.Contains(clips, clip, id);
            }

            var renderer = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.IsTrue(renderer.sharedMaterials.All(m => m != null), id + " malzeme");
            Assert.Greater(renderer.sharedMesh.lodCount, 1, id + " uzaktan sadeleşmeli");
        }

        [TestCaseSource(nameof(AllLooks))]
        public void Look_IsStillDrawn_WhenTheBodyFliesAwayFromItsRoot(string id)
        {
            var visual = Object.Instantiate(Set().Find(id).Prefab);
            try
            {
                var body = visual.Bone("Body");
                var standing = visual.Renderer.bounds;
                visual.FollowWithBounds(body);

                // Unity sınırı bu kemikle taşır: beden kökten ne kadar uzağa giderse gitsin kutu üstünde kalır.
                Assert.AreEqual(body, visual.Renderer.rootBone, id);
                var box = visual.Renderer.localBounds;
                box.Expand(0.01f);
                Assert.IsTrue(box.Contains(body.InverseTransformPoint(standing.min)), id + " ayaklar");
                Assert.IsTrue(box.Contains(body.InverseTransformPoint(standing.max)), id + " baş");
                Assert.IsTrue(box.Contains(Vector3.zero), id + " gövde");
            }
            finally
            {
                Object.DestroyImmediate(visual.gameObject);
            }
        }

        [Test]
        public void PlayerCamera_IsTheMainCamera_SoTextsFaceThePlayer()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(Systems + "Player/Prefabs/Player.prefab");
            Assert.AreEqual("MainCamera", player.GetComponentInChildren<Camera>(true).tag);
        }

        [Test]
        public void EverydayLook_IsStable_AndNeighboursDiffer()
        {
            var set = Set();
            for (var i = 0; i < 12; i++)
            {
                var look = set.EverydayLook(i);
                Assert.IsNotNull(set.Find(look), look);
                Assert.AreEqual(look, set.EverydayLook(i));
                Assert.AreNotEqual(look, set.EverydayLook(i + 1));
                Assert.AreNotEqual("glutton", look, "Obur yalnızca kendi tipinde.");
                Assert.AreNotEqual(set.EverydayTint(i), set.EverydayTint(i + 1), "Yan yana gelenler aynı renk giymesin.");
            }

            Assert.DoesNotThrow(() => set.EverydayLook(-3));
        }

        [Test]
        public void OnlyTheGlutton_Eats()
        {
            var set = Set();
            CollectionAssert.AreEqual(new[] { "glutton" }, AllLooks.Where(id => set.Find(id).Eats).ToArray());
        }

        [TestCase("Customers/Prefabs/Customer.prefab")]
        [TestCase("Gang/Prefabs/GangMember.prefab")]
        [TestCase("Gang/Prefabs/GangLeader.prefab")]
        [TestCase("OldMan/Prefabs/OldMan.prefab")]
        [TestCase("Orders/Prefabs/OrderCourier.prefab")]
        [TestCase("Orders/Prefabs/OrderThief.prefab")]
        [TestCase("Player/Prefabs/Player.prefab")]
        public void NpcPrefab_IsDressed(string path)
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(Systems + path).GetComponent<CharacterView>();
            Assert.IsNotNull(view, path);
            Assert.AreSame(Set(), view.Set, path);
            Assert.AreEqual(!path.StartsWith("Player/"), view.GetComponent<CharacterLife>() != null, "NPC canlı durur; oyuncuyu oyuncu yönetir.");
        }

        [Test]
        public void SetLook_ShowsTheModel_AndHidesTheGreybox()
        {
            var root = new GameObject("npc");
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(root.transform, false);
            try
            {
                var view = root.AddComponent<CharacterView>();
                view.Configure(Set(), string.Empty, null, new Renderer[] { box.GetComponent<MeshRenderer>() });

                view.SetLook("yok_boyle_biri");
                Assert.IsNull(view.Visual);
                Assert.IsTrue(box.GetComponent<MeshRenderer>().enabled, "Bilinmeyen görünüşte kutu kalır.");

                view.SetLook("glutton");
                Assert.AreEqual("glutton", view.LookId);
                Assert.IsTrue(view.Eats);
                Assert.IsNotNull(view.Visual);
                Assert.IsFalse(box.GetComponent<MeshRenderer>().enabled);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
