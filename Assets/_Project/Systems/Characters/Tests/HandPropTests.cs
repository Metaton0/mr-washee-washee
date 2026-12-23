using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Characters.Tests
{
    /// <summary>NPC'nin elindeki eşya (#187): elde gider, taşıyan düşünce yere iner, kalkınca ele döner.</summary>
    public sealed class HandPropTests
    {
        private const float Step = 0.02f;
        private const float Reach = 1f;
        private static readonly Pose Held = new Pose(new Vector3(2.4f, 0.95f, 3f), Quaternion.Euler(0f, 90f, 0f));

        private GameObject _item;

        [SetUp]
        public void SetUp() => _item = new GameObject("Esya");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_item);

        [Test]
        public void Carried_StaysWhereTheHandsHoldIt()
        {
            new HandProp(_item.transform, 0f, 0.3f, Reach).Place(Held, false, 0f, Step);
            Assert.That(Vector3.Distance(Held.position, _item.transform.position), Is.LessThan(1e-3f));
            Assert.AreEqual(90f, _item.transform.eulerAngles.y, 0.1f);
        }

        [Test]
        public void CarrierDown_ItemFallsWhereItWas_ThenComesBackToTheHands()
        {
            var prop = new HandProp(_item.transform, 0.4f, 0.3f, Reach);
            prop.Place(Held, false, 0f, Step);
            var far = new Pose(new Vector3(6f, 0.9f, 3f), Quaternion.identity); // Ragdoll taşıyanı savurur; eşya peşinden gitmez.
            for (var i = 0; i < 60; i++)
            {
                prop.Place(far, true, 0f, Step);
                Assert.GreaterOrEqual(_item.transform.position.y, 0.4f - 1e-3f, "sarkan boyu zemine batmaz");
            }

            Assert.That(Vector3.Distance(new Vector3(2.4f, 0.4f, 3f), _item.transform.position), Is.LessThan(1e-3f));

            var last = _item.transform.position;
            for (var i = 0; i < 20; i++)
            {
                prop.Place(Held, false, 0f, Step);
                Assert.Less(Vector3.Distance(last, _item.transform.position), 0.1f, "ele sıçramaz");
                last = _item.transform.position;
            }

            Assert.That(Vector3.Distance(Held.position, last), Is.LessThan(1e-3f));
        }

        [Test]
        public void CarrierThrownFar_ItemStaysOnTheFloor_UntilHeReachesIt()
        {
            var prop = new HandProp(_item.transform, 0f, 0.3f, Reach);
            prop.Place(Held, false, 0f, Step);
            prop.Place(Held, true, 0f, Step);
            var far = new Pose(Held.position + Vector3.right * (Reach + 0.1f), Quaternion.identity);
            for (var i = 0; i < 60; i++)
            {
                prop.Place(far, false, 0f, Step);
            }

            Assert.IsFalse(prop.InHand, "uzaktan eline uçmaz");
            Assert.That(Vector3.Distance(new Vector3(2.4f, 0f, 3f), _item.transform.position), Is.LessThan(1e-3f), "düşmeyi bitirdi, yerde");

            prop.Place(Held, false, 0f, Step);
            Assert.IsTrue(prop.InHand, "yanına gelince alır");
        }
    }
}
