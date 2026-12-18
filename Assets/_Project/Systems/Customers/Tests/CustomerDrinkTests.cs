using System;
using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Customers.Tests
{
    /// <summary>İçkinin müşteriye etkisi (Bar → <see cref="DrinkServed"/> → <see cref="CustomerFlow.ApplyDrink"/>).</summary>
    public sealed class CustomerDrinkTests
    {
        private static readonly CustomerTypeSpec Regular =
            new CustomerTypeSpec("regular", CustomerDestination.Casino, 50f, 5f, 100f, 100f);

        private EventBus _bus;
        private List<CustomerLeft> _left;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _left = new List<CustomerLeft>();
            _bus.Subscribe<CustomerLeft>(_left.Add);
        }

        private Customer SeatedRegular(out CustomerFlow flow)
        {
            flow = new CustomerFlow(_bus, new[] { Regular }, new CustomerFlowSettings(3f, 3, 8), new Random(1));
            flow.StartDay(1, new[] { new PlannedArrival(0f, "regular") });
            flow.Tick(0.1f, false);
            var customer = flow.Customers[0];
            flow.ReportArrived(customer.Id);
            Assert.IsTrue(flow.Route(customer.Id, CustomerDestination.Casino));
            flow.ReportArrived(customer.Id);
            Assert.AreEqual(CustomerState.AtDestination, customer.State);
            return customer;
        }

        [Test]
        public void Drink_RaisesMood_AndPlayTime()
        {
            var customer = SeatedRegular(out var flow);
            var moodBefore = customer.Mood;

            Assert.IsTrue(flow.ApplyDrink(customer.Id, 30f, 0.3f));

            Assert.AreEqual(moodBefore + 30f, customer.Mood, 0.01f);
            Assert.AreEqual(1, customer.Drinks);

            flow.Tick(100f, false);
            Assert.IsEmpty(_left, "İçkili müşteri 100 sn'de kalkmaz.");
            flow.Tick(30f, false);
            Assert.AreEqual(1, _left.Count);
            Assert.AreEqual(CustomerLeaveReason.Served, _left[0].Reason);
            Assert.GreaterOrEqual(_left[0].Mood, 70f);
        }

        [Test]
        public void WithoutDrink_LeavesSooner_AndLessHappy()
        {
            var customer = SeatedRegular(out var flow);

            flow.Tick(100f, false);

            Assert.AreEqual(1, _left.Count);
            Assert.Less(_left[0].Mood, 70f, "İçkisiz müşteri bahşiş eşiğine varmaz.");
        }

        [Test]
        public void Mood_IsCappedAt100()
        {
            var customer = SeatedRegular(out var flow);

            flow.ApplyDrink(customer.Id, 30f, 0f);
            flow.ApplyDrink(customer.Id, 30f, 0f);

            Assert.AreEqual(100f, customer.Mood, 0.01f);
        }

        [Test]
        public void DrinkBeforeSitting_ExtendsPlayOnArrival()
        {
            var flow = new CustomerFlow(_bus, new[] { Regular }, new CustomerFlowSettings(3f, 3, 8), new Random(1));
            flow.StartDay(1, new[] { new PlannedArrival(0f, "regular") });
            flow.Tick(0.1f, false);
            var customer = flow.Customers[0];
            flow.ReportArrived(customer.Id);
            flow.Route(customer.Id, CustomerDestination.Casino);

            flow.ApplyDrink(customer.Id, 30f, 0.3f);
            flow.ReportArrived(customer.Id);
            flow.Tick(129f, false);

            Assert.IsEmpty(_left);
            flow.Tick(1.5f, false);
            Assert.AreEqual(1, _left.Count);
        }

        [Test]
        public void UnknownOrLeavingCustomer_GetsNothing()
        {
            var customer = SeatedRegular(out var flow);
            flow.Tick(100f, false);

            Assert.IsFalse(flow.ApplyDrink(customer.Id, 30f, 0.3f));
            Assert.IsFalse(flow.ApplyDrink(999, 30f, 0.3f));
        }
    }
}
