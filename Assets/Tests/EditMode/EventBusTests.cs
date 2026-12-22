// @trace DR-18 DR-19 DR-20 DR-21
namespace ZombieDoomsday.EditModeTests
{
    using System;
    using NUnit.Framework;
    using ZombieDoomsday.Core.Events;

    public sealed class EventBusTests
    {
        private readonly struct TestEvent
        {
            public readonly int Value;
            public TestEvent(int value) => Value = value;
        }

        private EventBus bus;

        [SetUp]
        public void SetUp()
        {
            bus = new EventBus();
        }

        [Test]
        public void Subscribe_And_Publish_ReachesHandler()
        {
            int received = 0;
            bus.Subscribe<TestEvent>(e => received += e.Value);

            bus.Publish(new TestEvent(5));

            Assert.AreEqual(5, received);
        }

        [Test]
        public void DisposeSubscription_StopsDelivery()
        {
            int received = 0;
            var subscription = bus.Subscribe<TestEvent>(e => received++);
            bus.Publish(new TestEvent(1));
            Assert.AreEqual(1, received);

            subscription.Dispose();
            bus.Publish(new TestEvent(1));
            Assert.AreEqual(1, received);
            Assert.AreEqual(0, bus.GetSubscriptionCount<TestEvent>());
        }

        [Test]
        public void DisposeBus_ThenPublish_DoesNotThrow()
        {
            bus.Subscribe<TestEvent>(e => Assert.Fail("handler must not run after bus dispose"));
            bus.Dispose();

            Assert.DoesNotThrow(() => bus.Publish(new TestEvent(1)));
            Assert.AreEqual(0, bus.TotalSubscriptionCount);
        }

        [Test]
        public void ReentrantSubscribe_IsDeferredToNextPublish()
        {
            int secondHandlerCalls = 0;
            bus.Subscribe<TestEvent>(e =>
            {
                if (e.Value == 1)
                {
                    bus.Subscribe<TestEvent>(e2 =>
                    {
                        if (e2.Value == 1)
                        {
                            secondHandlerCalls++;
                        }
                    });
                }
            });

            bus.Publish(new TestEvent(1));
            Assert.AreEqual(0, secondHandlerCalls, "handler subscribed during publish must not fire in the same publish");

            bus.Publish(new TestEvent(1));
            Assert.AreEqual(1, secondHandlerCalls);
        }

        [Test]
        public void ReentrantUnsubscribe_TakesEffectAfterPublish()
        {
            int bCalls = 0;
            Action<TestEvent> handlerB = e => bCalls++;
            EventSubscription subscriptionB = null;
            bus.Subscribe<TestEvent>(e =>
            {
                if (e.Value == 1)
                {
                    subscriptionB.Dispose();
                }
            });
            subscriptionB = bus.Subscribe<TestEvent>(handlerB);

            bus.Publish(new TestEvent(1));
            Assert.AreEqual(0, bCalls, "B was unsubscribed mid-publish and must be skipped in that same publish");

            bus.Publish(new TestEvent(2));
            Assert.AreEqual(0, bCalls, "B must be fully removed after the publish in which it was unsubscribed");
            Assert.AreEqual(1, bus.GetSubscriptionCount<TestEvent>(), "only the first handler remains");
        }

        [Test]
        public void SubscriptionCounts_AreTracked()
        {
            Assert.AreEqual(0, bus.TotalSubscriptionCount);
            var a = bus.Subscribe<TestEvent>(e => { });
            var b = bus.Subscribe<TestEvent>(e => { });
            Assert.AreEqual(2, bus.GetSubscriptionCount<TestEvent>());
            Assert.AreEqual(2, bus.TotalSubscriptionCount);

            a.Dispose();
            b.Dispose();
            Assert.AreEqual(0, bus.TotalSubscriptionCount);
        }
    }
}
