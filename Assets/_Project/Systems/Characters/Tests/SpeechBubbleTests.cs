using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Characters.Tests
{
    public sealed class SpeechBubbleTests
    {
        [Test]
        public void Outline_CoversTheText_AndTailPointsDown()
        {
            var half = new Vector2(1f, 0.3f);
            var points = SpeechBubble.Outline(half, 0.1f, 0.2f);
            Assert.AreEqual(1f, points.Max(p => p.x), 1e-4f);
            Assert.AreEqual(-1f, points.Min(p => p.x), 1e-4f);
            Assert.AreEqual(0.3f, points.Max(p => p.y), 1e-4f);
            Assert.AreEqual(-0.5f, points.Min(p => p.y), 1e-4f, "kuyruk");
        }

        [Test]
        public void LongText_GrowsUpwards_BottomStays()
        {
            var go = new GameObject("t");
            try
            {
                var text = go.AddComponent<TMPro.TextMeshPro>();
                text.fontSize = 2f;
                text.rectTransform.sizeDelta = new Vector2(4f, 1f);

                Bounds With(string value)
                {
                    text.text = value;
                    text.ForceMeshUpdate();
                    SpeechBubble.GrowUpwards(text, 2f);
                    return text.textBounds;
                }

                var two = With("aaaa\naaaa");
                var five = With("aaaa\naaaa\naaaa\naaaa\naaaa");

                Assert.AreEqual(two.min.y, five.min.y, 0.02f);
                Assert.Greater(five.max.y, two.max.y + 0.2f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Pop_StartsClosed_Overshoots_AndSettles()
        {
            Assert.AreEqual(0f, SpeechBubble.Pop(0f), 1e-4f);
            Assert.Greater(SpeechBubble.Pop(0.65f), 1f);
            Assert.AreEqual(1f, SpeechBubble.Pop(1f), 1e-4f);
            Assert.AreEqual(1f, SpeechBubble.Pop(5f), 1e-4f);
        }

        [Test]
        public void Scale_ShrinksUpClose_AndIsFullFarAway()
        {
            Assert.AreEqual(1f, SpeechBubble.ScaleAt(8f, 3.2f, 0.2f), 1e-5f);
            Assert.AreEqual(0.5f, SpeechBubble.ScaleAt(1.6f, 3.2f, 0.2f), 1e-5f);
            Assert.AreEqual(0.2f, SpeechBubble.ScaleAt(0f, 3.2f, 0.2f), 1e-5f);
        }

        [TestCase(1f, 0f)]
        [TestCase(0.5f, 0.2f)]
        [TestCase(0f, 0.4f)]
        public void Drop_LowersTheSmallBubble(float scale, float expected) =>
            Assert.AreEqual(expected, SpeechBubble.Drop(scale, 0.4f), 1e-5f);

        [Test]
        public void Outline_TurnsOneWay_EvenWhenTheTextIsTiny()
        {
            var points = SpeechBubble.Outline(new Vector2(0.05f, 0.05f), 0.2f, 0f);
            for (var i = 0; i < points.Count; i++)
            {
                var a = points[i];
                var b = points[(i + 1) % points.Count];
                Assert.GreaterOrEqual(a.x * b.y - a.y * b.x, -1e-5f);
            }
        }
    }
}
