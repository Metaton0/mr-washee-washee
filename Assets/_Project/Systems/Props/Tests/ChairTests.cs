using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Props.Tests
{
    /// <summary>İtilen sandalye oturanın altına gelir (#159).</summary>
    public sealed class ChairTests
    {
        private GameObject _near;
        private GameObject _far;
        private GameObject _guest;

        [SetUp]
        public void SetUp()
        {
            _near = Make(new Vector3(0.5f, 0f, 0f));
            _far = Make(new Vector3(0.9f, 0f, 0f));
            _guest = new GameObject("Guest", typeof(CapsuleCollider));
            _guest.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_near);
            Object.DestroyImmediate(_far);
            Object.DestroyImmediate(_guest);
        }

        [Test]
        public void Nearest_FreeChair_ComesUnderTheGuest_AndIsThenTaken()
        {
            var chairs = new ISeatFurniture[] { _far.GetComponent<Chair>(), _near.GetComponent<Chair>() };
            var chair = SeatFurniture.Nearest(chairs, Vector3.zero, 1.2f);
            Assert.AreSame(chairs[1], chair);

            chair.PullUnder(_guest.transform);

            Assert.AreEqual(0f, Vector3.Distance(_guest.transform.position, _near.transform.position), 1e-4f);
            Assert.AreEqual(90f, _near.transform.eulerAngles.y, 0.01f);
            Assert.IsFalse(chair.IsFree);
            Assert.AreSame(chairs[0], SeatFurniture.Nearest(chairs, Vector3.zero, 1.2f), "Dolu sandalye ikinci kez verilmez.");

            chair.StandUp();
            Assert.IsTrue(chair.IsFree, "Kalkınca boşalır.");
            Assert.AreEqual(RigidbodyConstraints.FreezeAll, _near.GetComponent<Rigidbody>().constraints, "Kalkan uzaklaşmadan fizik açılmaz, yoksa sandalye fırlar.");
        }

        [Test]
        public void HeldOrDistantChair_IsNotTaken()
        {
            _near.GetComponent<Rigidbody>().isKinematic = true;
            var chairs = new ISeatFurniture[] { _far.GetComponent<Chair>(), _near.GetComponent<Chair>() };
            Assert.IsNull(SeatFurniture.Nearest(chairs, Vector3.zero, 0.8f));
        }

        [Test]
        public void ChairPrefab_CanBePulled()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Systems/Props/Prefabs/Chair.prefab");
            Assert.IsNotNull(prefab.GetComponent<ISeatFurniture>());
        }

        [Test]
        public void Chair_BrushedByAWalker_SlidesButDoesNotTip()
        {
            var body = _near.GetComponent<Rigidbody>();
            var chair = _near.GetComponent<Chair>();

            chair.Brushed(_guest.GetComponent<Collider>());
            Assert.AreEqual(RigidbodyConstraints.None, body.constraints, "NPC olmayan şey sandalyeyi devirebilir.");

            _guest.AddComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            chair.Brushed(_guest.GetComponent<Collider>());
            Assert.AreEqual(RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ, body.constraints);
        }

        private static GameObject Make(Vector3 position)
        {
            var go = new GameObject("Chair", typeof(Rigidbody), typeof(BoxCollider), typeof(Chair));
            go.transform.position = position;
            return go;
        }
    }
}
