using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class EventBusTests
    {
        private struct SomethingHappened : IGameEvent
        {
            public int Value;
        }

        private struct OtherThingHappened : IGameEvent
        {
        }

        [Test]
        public void Publish_CallsSubscribedListener_WithTheEvent()
        {
            var bus = new EventBus();
            var received = new List<int>();
            bus.Subscribe<SomethingHappened>(e => received.Add(e.Value));

            bus.Publish(new SomethingHappened { Value = 7 });

            CollectionAssert.AreEqual(new[] { 7 }, received);
        }

        [Test]
        public void Publish_CallsAllListeners_InSubscriptionOrder()
        {
            var bus = new EventBus();
            var order = new List<string>();
            bus.Subscribe<SomethingHappened>(_ => order.Add("a"));
            bus.Subscribe<SomethingHappened>(_ => order.Add("b"));

            bus.Publish(new SomethingHappened());

            CollectionAssert.AreEqual(new[] { "a", "b" }, order);
        }

        [Test]
        public void Publish_DoesNotCallListeners_OfOtherEventTypes()
        {
            var bus = new EventBus();
            var calls = 0;
            bus.Subscribe<OtherThingHappened>(_ => calls++);

            bus.Publish(new SomethingHappened());

            Assert.AreEqual(0, calls);
        }

        [Test]
        public void Publish_WithNoListeners_DoesNothing()
        {
            var bus = new EventBus();

            Assert.DoesNotThrow(() => bus.Publish(new SomethingHappened()));
        }

        [Test]
        public void Dispose_StopsTheListener_AndIsIdempotent()
        {
            var bus = new EventBus();
            var calls = 0;
            var subscription = bus.Subscribe<SomethingHappened>(_ => calls++);

            subscription.Dispose();
            subscription.Dispose();
            bus.Publish(new SomethingHappened());

            Assert.AreEqual(0, calls);
        }

        [Test]
        public void Unsubscribing_DuringPublish_DoesNotBreakTheCurrentDispatch()
        {
            var bus = new EventBus();
            var calls = new List<string>();
            IDisposable second = null;
            bus.Subscribe<SomethingHappened>(_ =>
            {
                calls.Add("first");
                second.Dispose();
            });
            second = bus.Subscribe<SomethingHappened>(_ => calls.Add("second"));

            Assert.DoesNotThrow(() => bus.Publish(new SomethingHappened()));
            bus.Publish(new SomethingHappened());

            // Dağıtım başladığında alınan anlık görüntü tamamlanır; sonraki yayında ikinci dinleyici yoktur.
            CollectionAssert.AreEqual(new[] { "first", "second", "first" }, calls);
        }

        [Test]
        public void Subscribe_WithNullHandler_Throws()
        {
            var bus = new EventBus();

            Assert.Throws<ArgumentNullException>(() => bus.Subscribe<SomethingHappened>(null));
        }
    }
}
