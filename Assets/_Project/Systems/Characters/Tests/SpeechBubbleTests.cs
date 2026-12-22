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
