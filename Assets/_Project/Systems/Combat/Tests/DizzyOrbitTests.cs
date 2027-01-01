using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Combat.Tests
{
    /// <summary>Sersemleyenin başında dönen ördekler (#218).</summary>
    public sealed class DizzyOrbitTests
    {
        private static readonly DizzySettings Settings = new DizzySettings { Count = 3, Radius = 0.25f, Speed = 200f, LineArc = 90f };

        [Test]
        public void OnlyTheKnockedDown_SeesDucks()
        {
            Assert.IsFalse(DizzyOrbit.IsDizzy(CombatState.Standing));
            Assert.IsFalse(DizzyOrbit.IsDizzy(CombatState.Staggered));
            Assert.IsTrue(DizzyOrbit.IsDizzy(CombatState.Down));
            Assert.IsTrue(DizzyOrbit.IsDizzy(CombatState.GettingUp));
        }

        [Test]
        public void Ducks_AreEvenlySpread_AndSwimForward()
        {
            for (var i = 0; i < Settings.Count; i++)
            {
                var duck = DizzyOrbit.Duck(i, 0f, Settings);
                Assert.AreEqual(Settings.Radius, duck.position.magnitude, 1e-3f);
                var next = DizzyOrbit.Duck((i + 1) % Settings.Count, 0f, Settings);
                Assert.AreEqual(120f, Vector3.Angle(duck.position, next.position), 0.1f);

                // Halka dönünce gideceği yön.
                var ahead = Quaternion.Euler(0f, 1f, 0f) * duck.position - duck.position;
                Assert.Less(Vector3.Angle(ahead, duck.rotation * Vector3.forward), 2f);
            }
        }

        [Test]
        public void Line_StartsAtTheDuck_AndStaysBehindIt()
        {
            var duck = DizzyOrbit.Duck(1, 0f, Settings);
            Assert.Less((DizzyOrbit.Trail(1, 0f, Settings) - duck.position).magnitude, 1e-3f);
            var tail = DizzyOrbit.Trail(1, 0.2f, Settings) - duck.position;
            Assert.Less(Vector3.Dot(tail, duck.rotation * Vector3.forward), 0f);
        }

        [Test]
        public void Config_HasTheDuckAndTheLine()
        {
            var dizzy = AssetDatabase.LoadAssetAtPath<CombatConfig>("Assets/_Project/Systems/Combat/Data/CombatConfig.asset").Dizzy;
            Assert.IsNotNull(dizzy.Duck);
            Assert.IsNotNull(dizzy.Line);
            Assert.Greater(dizzy.Count, 0);
            Assert.Less(dizzy.LineColor.a, 0.7f, "Çizgi belli belirsiz.");
            foreach (var material in dizzy.Duck.GetComponentInChildren<MeshRenderer>().sharedMaterials)
            {
                StringAssert.StartsWith("Assets/", AssetDatabase.GetAssetPath(material), "Kitin malzemesi bağlı olmalı.");
            }
        }
    }
}
