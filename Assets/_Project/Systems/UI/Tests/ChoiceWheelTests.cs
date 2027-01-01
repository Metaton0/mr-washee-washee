using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.UI.Tests
{
    /// <summary>Rulet çarkı: seçeneklerin yeri, topun yolu ve parçaların şekli (docs/21).</summary>
    public sealed class ChoiceWheelTests
    {
        [Test]
        public void Options_NeverOverlap()
        {
            for (var count = 1; count <= WheelLayout.Capacity; count++)
            {
                for (var i = 0; i < count; i++)
                {
                    for (var j = 0; j < i; j++)
                    {
                        var gap = Mathf.Abs((((WheelLayout.AngleOf(i, count) - WheelLayout.AngleOf(j, count)) % 360f) + 540f) % 360f - 180f);
                        Assert.GreaterOrEqual(gap, WheelParts.HalfWidth * 2f, count + " seçenekte " + i + " ve " + j);
                    }
                }
            }
        }

        [Test]
        public void Text_IsNeverUpsideDown()
        {
            for (var angle = 0f; angle < 360f; angle += 10f)
            {
                Assert.LessOrEqual(Mathf.Abs(WheelLayout.TextTilt(angle, 1f)), 90f);
            }

            Assert.AreEqual(-6f, WheelLayout.TextTilt(174f, 1f), 0.001f);
        }

        [Test]
        public void Ball_TakesTheShortWay_AndStopsOnThePocket()
        {
            Assert.AreEqual(-20f, WheelLayout.RollTowards(-10f, 174f, 10f), 0.001f);
            Assert.AreEqual(23f, WheelLayout.RollTowards(20f, 23f, 10f), 0.001f);
        }

        [Test]
        public void Ring_EmptiesAndNeverGoesBelowZero()
        {
            Assert.AreEqual(72, WheelLayout.RingSegments(1f, 72));
            Assert.AreEqual(1, WheelLayout.RingSegments(0.001f, 72));
            Assert.AreEqual(0, WheelLayout.RingSegments(0f, 72));
            Assert.AreEqual(0f, WheelLayout.Pop(0f), 0.001f);
            Assert.AreEqual(1f, WheelLayout.Pop(1f), 0.001f);
            Assert.AreEqual(0f, WheelLayout.SpinLeft(1f), 0.001f);
        }

        [Test]
        public void Parts_FaceOutwards_AndTheMiddleStaysOpen()
        {
            foreach (var shape in new[] { WheelParts.Base(), WheelParts.Ring(), WheelParts.Option(), WheelParts.Frame() })
            {
                Assert.AreEqual(shape.Vertices.Count, shape.Normals.Count);
                Assert.Greater(shape.Vertices.Min(v => Mathf.Sqrt((v.x * v.x) + (v.y * v.y))), 0.3f, "Kişi ve arkası görünmeli.");
                foreach (var triangles in shape.Triangles)
                {
                    for (var i = 0; i < triangles.Count; i += 3)
                    {
                        var a = shape.Vertices[triangles[i]];
                        var n = Vector3.Cross(shape.Vertices[triangles[i + 1]] - a, shape.Vertices[triangles[i + 2]] - a);
                        Assert.GreaterOrEqual(Vector3.Dot(n, shape.Normals[triangles[i]]), 0f);
                    }
                }
            }
        }
    }
}
