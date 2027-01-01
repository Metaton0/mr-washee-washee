using System;
using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;

namespace MrWashee.Customers.Tests
{
    public sealed class SmallTalkTests
    {
        private static readonly CustomerTypeSpec Laundry = new CustomerTypeSpec("laundry", CustomerDestination.Machine, 50f, 5f, 60f, 60f);
        private static readonly CustomerTypeSpec Regular = new CustomerTypeSpec("regular", CustomerDestination.Casino, 50f, 5f, 60f, 60f);

        private static CustomerFlow Flow(params string[] types)
        {
            var flow = new CustomerFlow(new EventBus(), new[] { Laundry, Regular }, new CustomerFlowSettings(3f, 3, 8), new Random(1)) { ExternalRouting = true };
            flow.StartDay(1, Array.ConvertAll(types, t => new PlannedArrival(0f, t)));
            flow.Tick(0.1f, false);
            return flow;
        }

        [Test]
        public void Queue_TalksAboutWaiting_ThenComplains_ButNotAtTheCounter()
        {
            var customer = Flow("laundry").Customers[0];

            Assert.AreEqual(TalkTopic.None, SmallTalk.TopicFor(customer, true, 30f));
            Assert.AreEqual(TalkTopic.Waiting, SmallTalk.TopicFor(customer, false, 30f));
            Assert.AreEqual(TalkTopic.Impatient, SmallTalk.TopicFor(customer, false, 60f));
        }

        [TestCase("laundry", CustomerDestination.Machine, TalkTopic.AtMachine)]
        [TestCase("regular", CustomerDestination.Casino, TalkTopic.None)]
        public void OnTheWay_TheyWalkAndTalk_AtTheTableTheAccusationTakesOver(string type, CustomerDestination destination, TalkTopic arrived)
        {
            var flow = Flow(type);
            var customer = flow.Customers[0];
            flow.ReportArrived(customer.Id);
            Assert.IsTrue(flow.Route(customer.Id, destination));
            Assert.AreEqual(TalkTopic.Walking, SmallTalk.TopicFor(customer, false, 30f));

            flow.ReportArrived(customer.Id);
            Assert.AreEqual(arrived, SmallTalk.TopicFor(customer, false, 30f));
        }

        [Test]
        public void Mood_IsRaisedOncePerPerson_AndLinesDoNotRepeat()
        {
            var talk = new SmallTalk();
            var random = new Random(3);
            var last = talk.Begin(7, 3, 4f, random, out var first);
            Assert.IsTrue(first);
            for (var i = 0; i < 20; i++)
            {
                var next = talk.Begin(7, 3, 4f, random, out first);
                Assert.IsFalse(first);
                Assert.AreNotEqual(last, next);
                last = next;
            }
        }

        [Test]
        public void Line_EndsAfterItsTime()
        {
            var talk = new SmallTalk();
            var ended = new List<int>();
            talk.Begin(7, 1, 4f, new Random(1), out _);
            talk.Tick(3f, ended);
            Assert.IsEmpty(ended);
            Assert.IsTrue(talk.IsSpeaking(7));
            talk.Tick(1.5f, ended);
            CollectionAssert.AreEqual(new[] { 7 }, ended);
            Assert.IsFalse(talk.IsSpeaking(7));
        }

        [Test]
        public void Cheer_RaisesMood_UpToAHundred()
        {
            var flow = Flow("laundry");
            var customer = flow.Customers[0];
            var before = customer.Mood;
            flow.Cheer(customer.Id, 8f);
            Assert.AreEqual(before + 8f, customer.Mood, 1e-3f);
            flow.Annoy(customer.Id, 3f);
            Assert.AreEqual(before + 5f, customer.Mood, 1e-3f, "Tezgahta bekletildi.");
            flow.Cheer(customer.Id, 500f);
            Assert.AreEqual(100f, customer.Mood);
        }

        [Test]
        public void Setup_IsWired_WithLinesForEveryTopic()
        {
            var config = AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>("Assets/_Project/Systems/Customers/Data/CustomerFlowConfig.asset");
            Assert.IsNotNull(config.SmallTalk, "MrWashee/Kurulum/Konuşma çalıştır.");
            Assert.IsNotNull(config.CustomerPrefab.GetComponent<CustomerTalk>());
            foreach (TalkTopic topic in Enum.GetValues(typeof(TalkTopic)))
            {
                if (topic != TalkTopic.None)
                {
                    Assert.GreaterOrEqual(config.SmallTalk.LinesFor(topic).Length, 3, topic.ToString());
                }
            }
        }
    }
}
