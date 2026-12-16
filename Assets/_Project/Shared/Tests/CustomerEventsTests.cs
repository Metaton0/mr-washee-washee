using System;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public sealed class CustomerEventsTests
    {
        [Test]
        public void Events_CarryTheirData()
        {
            var arrived = new CustomerArrived(3, "laundry");
            Assert.AreEqual(3, arrived.CustomerId);
            Assert.AreEqual("laundry", arrived.TypeId);

            var routed = new CustomerRouted(3, "laundry", CustomerDestination.Machine, selfService: true);
            Assert.AreEqual(CustomerDestination.Machine, routed.Destination);
            Assert.IsTrue(routed.SelfService);
            Assert.AreEqual(CustomerRouted.NoSlot, routed.SlotIndex);

            var seated = new CustomerRouted(4, "regular", CustomerDestination.Casino, false, 5);
            Assert.AreEqual(5, seated.SlotIndex);
            Assert.AreEqual(CustomerRouted.NoSlot,
                new CustomerRouted(4, "regular", CustomerDestination.Casino, false, -7).SlotIndex);

            var left = new CustomerLeft(3, "laundry", CustomerLeaveReason.Impatient, 0f);
            Assert.AreEqual(CustomerLeaveReason.Impatient, left.Reason);
            Assert.AreEqual(0f, left.Mood);
        }

        [Test]
        public void EmptyTypeId_Throws()
        {
            Assert.Throws<ArgumentException>(() => new CustomerArrived(1, ""));
            Assert.Throws<ArgumentException>(() => new CustomerRouted(1, null, CustomerDestination.Casino, false));
            Assert.Throws<ArgumentException>(() => new CustomerLeft(1, "", CustomerLeaveReason.Served, 50f));
        }

        [Test]
        public void EnumValues_AreFixed()
        {
            Assert.AreEqual(0, (int)CustomerDestination.Machine);
            Assert.AreEqual(1, (int)CustomerDestination.Casino);
            Assert.AreEqual(2, (int)CustomerDestination.Outside);
            Assert.AreEqual(0, (int)CustomerLeaveReason.Served);
            Assert.AreEqual(4, (int)CustomerLeaveReason.DayEnded);
        }
    }
}
