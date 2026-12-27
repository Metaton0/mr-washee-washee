using System.Collections.Generic;
using System.Linq;
using MrWashee.Customers;
using MrWashee.Roles;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Entry.Tests
{
    public sealed class EntryDeskTests
    {
        private static readonly string[] Passwords = { "entry.word.rabbit", "entry.word.turtle", "entry.word.lemon" };
        private static readonly string[] Decoys = { "entry.word.cat", "entry.word.chicken" };

        private static readonly CustomerTypeSpec Laundry =
            new CustomerTypeSpec("laundry", CustomerDestination.Machine, 50f, 5f, 60f, 60f);

        private static readonly CustomerTypeSpec Regular =
            new CustomerTypeSpec("regular", CustomerDestination.Casino, 50f, 5f, 120f, 180f);

        private static readonly PlayerId Worker = new PlayerId(1);
        private static readonly PlayerId Brawler = new PlayerId(2);

        private EventBus _bus;
        private List<CustomerSpoke> _spoke;
        private List<CustomerRouted> _routed;
        private List<CustomerLeft> _left;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _spoke = new List<CustomerSpoke>();
            _routed = new List<CustomerRouted>();
            _left = new List<CustomerLeft>();
            _bus.Subscribe<CustomerSpoke>(e => _spoke.Add(e));
            _bus.Subscribe<CustomerRouted>(e => _routed.Add(e));
            _bus.Subscribe<CustomerLeft>(e => _left.Add(e));
        }

        private static EntrySpec Spec() => new EntrySpec(Passwords, Decoys, new[]
        {
            new CustomerLineSet("laundry", WordSource.None, new[] { "entry.laundry.line1", "entry.laundry.line2" }),
            new CustomerLineSet("regular", WordSource.Password, new[] { "entry.regular.line1", "entry.regular.line2" }),
            new CustomerLineSet("insistent", WordSource.Decoy, new[] { "entry.insistent.line1" }),
        });

        private EntryDesk Entry(int seed = 7) => new EntryDesk(_bus, Spec(), new RunSeed(seed));

        private CustomerFlow Flow(params string[] types)
        {
            var flow = new CustomerFlow(_bus, new[] { Laundry, Regular }, new CustomerFlowSettings(3f, 3, 8), new System.Random(1));
            flow.StartDay(1, types.Select((t, i) => new PlannedArrival(0.1f * (i + 1), t)).ToArray());
            flow.Tick(1f, false);
            return flow;
        }

        /// <summary>Sıranın başındaki müşteri tezgaha yürüdü.</summary>
        private static void FrontArrives(CustomerFlow flow) => flow.ReportArrived(flow.Queue[0].Id);

        private static RoleAssignments Roles()
        {
            var roles = new RoleAssignments();
            roles.TryClaim(Worker, RoleId.Laundromat);
            roles.TryClaim(Brawler, RoleId.Brawler);
            return roles;
        }

        [Test]
        public void Room_SaysWhenEveryMachineIsTaken()
        {
            var flow = Flow("laundry");
            Assert.IsTrue(flow.HasRoom(CustomerDestination.Machine));
            flow.MachineAvailable = index => index == 0; // Ötekiler bozuk ya da aklıyor.
            FrontArrives(flow);
            Assert.IsTrue(flow.Route(flow.Queue[0].Id, CustomerDestination.Machine));
            Assert.IsFalse(flow.HasRoom(CustomerDestination.Machine));
            Assert.IsTrue(flow.HasRoom(CustomerDestination.Casino));
            Assert.IsTrue(flow.HasRoom(CustomerDestination.Outside));
        }

        [Test]
        public void SameSeed_GivesSamePassword()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                Assert.AreEqual(Entry(seed).PasswordKey, Entry(seed).PasswordKey);
                Assert.Contains(Entry(seed).PasswordKey, Passwords);
            }
        }

        [Test]
        public void DifferentSeeds_PickDifferentPasswords()
        {
            var picked = Enumerable.Range(0, 50).Select(s => PasswordPicker.Pick(Passwords, new RunSeed(s))).Distinct();
            Assert.Greater(picked.Count(), 1, "Şifre her oyunda değişebilmeli (docs/11 tekrar oynanabilirlik).");
        }

        [Test]
        public void Password_ChangesEveryDay_AndIsTheSameAfterReload()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var words = Enumerable.Range(1, 5).Select(day => PasswordPicker.Pick(Passwords, new RunSeed(seed), day)).ToArray();
                for (var i = 1; i < words.Length; i++)
                {
                    Assert.AreNotEqual(words[i - 1], words[i], "Dünkü şifre bugün geçmemeli.");
                }

                CollectionAssert.AreEqual(words, Enumerable.Range(1, 5).Select(day => PasswordPicker.Pick(Passwords, new RunSeed(seed), day)));
                Assert.AreEqual(PasswordPicker.Pick(Passwords, new RunSeed(seed)), words[0]);
            }
        }

        [Test]
        public void NewDay_RegularSaysTheNewPassword_DecoyNeverDoes()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var entry = Entry(seed);
                var first = entry.PasswordKey;
                entry.SetDay(2);
                Assert.AreNotEqual(first, entry.PasswordKey);

                var desk = new FakeDesk { WaitingId = 1, WaitingType = "regular" };
                entry.Tick(desk);
                Assert.AreEqual(entry.PasswordKey, entry.CurrentLine.WordKey);
                desk.WaitingId = 2;
                desk.WaitingType = "insistent";
                entry.Tick(desk);
                Assert.AreNotEqual(entry.PasswordKey, entry.CurrentLine.WordKey);
            }
        }

        [Test]
        public void EmptyCounter_CustomerWaitsThenCalls_AndAsksWhenSomeoneComes()
        {
            var entry = new EntryDesk(_bus, new EntrySpec(Passwords, Decoys, Spec().LineSets, new[] { "entry.call.line1" }, 5f), new RunSeed(3));
            var desk = new FakeDesk { WaitingId = 8, WaitingType = "laundry" };
            entry.Tick(desk, false, 4f);
            Assert.IsTrue(entry.HasCustomer);
            Assert.IsTrue(entry.CurrentLine.IsEmpty, "Boş tezgaha derdini anlatmaz.");

            entry.Tick(desk, false, 2f);
            Assert.AreEqual("entry.call.line1", entry.CurrentLine.LineKey);
            Assert.IsEmpty(_spoke, "Seslenmek sipariş değildir.");

            entry.Tick(desk, true, 0.1f);
            StringAssert.StartsWith("entry.laundry.", entry.CurrentLine.LineKey);
            Assert.AreEqual(1, _spoke.Count);

            entry.Tick(desk, false, 60f);
            StringAssert.StartsWith("entry.laundry.", entry.CurrentLine.LineKey);
            Assert.AreEqual(1, _spoke.Count, "Bir kez söyler.");
        }

        [Test]
        public void Tick_TakesOverDesk()
        {
            var flow = Flow();
            Entry().Tick(flow);
            Assert.IsTrue(flow.ExternalRouting);
        }

        [Test]
        public void RegularCustomer_SaysPassword_InLine()
        {
            var flow = Flow("regular");
            FrontArrives(flow);
            var entry = Entry();
            entry.Tick(flow);

            Assert.IsTrue(entry.HasCustomer);
            Assert.IsTrue(entry.CurrentLine.SaysPassword);
            Assert.AreEqual(entry.PasswordKey, entry.CurrentLine.WordKey);
            StringAssert.StartsWith("entry.regular.", entry.CurrentLine.LineKey);
            Assert.AreEqual(1, _spoke.Count);
            Assert.IsTrue(_spoke[0].SaysPassword);
            Assert.AreEqual("regular", _spoke[0].TypeId);
        }

        [Test]
        public void LaundryCustomer_SaysNoWord()
        {
            var flow = Flow("laundry");
            FrontArrives(flow);
            var entry = Entry();
            entry.Tick(flow);

            Assert.IsFalse(entry.CurrentLine.SaysPassword);
            Assert.AreEqual(string.Empty, entry.CurrentLine.WordKey);
            StringAssert.StartsWith("entry.laundry.", entry.CurrentLine.LineKey);
        }

        [Test]
        public void DecoyType_SaysWrongWord_NeverPassword()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var desk = new FakeDesk { WaitingId = 5, WaitingType = "insistent" };
                var entry = Entry(seed);
                entry.Tick(desk);
                Assert.IsFalse(entry.CurrentLine.SaysPassword);
                Assert.IsNotEmpty(entry.CurrentLine.WordKey);
                Assert.AreNotEqual(entry.PasswordKey, entry.CurrentLine.WordKey);
            }
        }

        [Test]
        public void TypeWithoutLines_IsSilent_ButRoutable()
        {
            var desk = new FakeDesk { WaitingId = 3, WaitingType = "gang" };
            var entry = Entry();
            entry.Tick(desk);

            Assert.IsTrue(entry.HasCustomer);
            Assert.IsTrue(entry.CurrentLine.IsEmpty);
            Assert.IsEmpty(_spoke);
            Assert.IsTrue(entry.TryRoute(desk, Worker, CustomerDestination.Outside, null));
            Assert.AreEqual((3, CustomerDestination.Outside), desk.LastRoute);
        }

        [Test]
        public void CustomerSpeakingAsRegular_SaysPassword_KeepsOwnType()
        {
            var desk = new SpeakAsDesk { WaitingId = 9, WaitingType = "cop", AsType = "regular" };
            var entry = Entry();
            entry.Tick(desk);

            Assert.AreEqual(1, _spoke.Count);
            Assert.AreEqual("cop", _spoke[0].TypeId, "Olaydaki tip müşterinin kendi tipi kalır.");
            Assert.IsTrue(_spoke[0].SaysPassword);
            Assert.AreEqual(entry.PasswordKey, _spoke[0].WordKey);
            StringAssert.StartsWith("entry.regular.", _spoke[0].LineKey);
        }

        [Test]
        public void CustomerWithoutSpeakAs_UsesOwnLines()
        {
            var desk = new SpeakAsDesk { WaitingId = 9, WaitingType = "laundry", AsType = null };
            var entry = Entry();
            entry.Tick(desk);

            Assert.AreEqual(1, _spoke.Count);
            Assert.IsFalse(_spoke[0].SaysPassword);
            StringAssert.StartsWith("entry.laundry.", _spoke[0].LineKey);
        }

        [Test]
        public void SameCustomer_SpeaksOnce()
        {
            var flow = Flow("regular");
            FrontArrives(flow);
            var entry = Entry();
            entry.Tick(flow);
            entry.Tick(flow);
            entry.Tick(flow);
            Assert.AreEqual(1, _spoke.Count);
        }

        [Test]
        public void Worker_RoutesRegularToCasino_Correctly()
        {
            var flow = Flow("regular");
            FrontArrives(flow);
            var entry = Entry();
            entry.Tick(flow);

            Assert.IsTrue(entry.TryRoute(flow, Worker, CustomerDestination.Casino, Roles()));
            Assert.AreEqual(1, _routed.Count);
            Assert.AreEqual(CustomerDestination.Casino, _routed[0].Destination);
            Assert.IsFalse(_routed[0].SelfService);
            Assert.IsEmpty(_left, "Doğru yönlendirilen eski müşteri çıkmaz.");
            Assert.AreEqual(CustomerState.ToDestination, flow.Customers[0].State);
            Assert.IsFalse(entry.HasCustomer);
        }

        [Test]
        public void Worker_RoutesLaundryToMachine_Correctly()
        {
            var flow = Flow("laundry");
            FrontArrives(flow);
            var entry = Entry();
            entry.Tick(flow);

            Assert.IsTrue(entry.TryRoute(flow, Worker, CustomerDestination.Machine, Roles()));
            Assert.AreEqual(CustomerDestination.Machine, _routed.Single().Destination);
            Assert.IsEmpty(_left);
        }

        [Test]
        public void WrongRoute_CustomerLeavesMisrouted()
        {
            var flow = Flow("laundry");
            FrontArrives(flow);
            var entry = Entry();
            entry.Tick(flow);

            Assert.IsTrue(entry.TryRoute(flow, Worker, CustomerDestination.Casino, Roles()));
            Assert.AreEqual(CustomerDestination.Casino, _routed.Single().Destination);
            Assert.AreEqual(CustomerLeaveReason.Misrouted, _left.Single().Reason);
        }

        [Test]
        public void Refuse_CustomerLeavesRefused()
        {
            var flow = Flow("regular");
            FrontArrives(flow);
            var entry = Entry();
            entry.Tick(flow);

            Assert.IsTrue(entry.TryRoute(flow, Worker, CustomerDestination.Outside, Roles()));
            Assert.AreEqual(CustomerLeaveReason.Refused, _left.Single().Reason);
        }

        [Test]
        public void OtherRole_CanRoute_NoRoleLock()
        {
            var flow = Flow("regular");
            FrontArrives(flow);
            var entry = Entry();
            entry.Tick(flow);

            Assert.IsTrue(entry.TryRoute(flow, Brawler, CustomerDestination.Casino, Roles()), "Rol kilidi yok (docs/02).");
            Assert.AreEqual(1, _routed.Count);
            Assert.IsFalse(entry.HasCustomer);
        }

        [Test]
        public void Bartender_CanRoute_WhenLaundromatEmpty()
        {
            var roles = new RoleAssignments();
            var bartender = new PlayerId(9);
            roles.TryClaim(bartender, RoleId.Bartender);
            Assert.IsTrue(EntryDesk.CanRoute(bartender, roles), "Barmen boş rolün yerine geçebilir (docs/02).");
        }

        [Test]
        public void NoWaitingCustomer_CannotRoute()
        {
            var flow = Flow("regular"); // sırada ama tezgaha varmadı
            var entry = Entry();
            entry.Tick(flow);

            Assert.IsFalse(entry.HasCustomer);
            Assert.IsFalse(entry.TryRoute(flow, Worker, CustomerDestination.Casino, Roles()));
        }

        [Test]
        public void NextCustomer_GetsNewLine_AfterRouting()
        {
            var flow = Flow("regular", "laundry");
            FrontArrives(flow);
            var entry = Entry();
            var lines = new List<CustomerLine>();
            entry.LineChanged += lines.Add;
            entry.Tick(flow);
            entry.TryRoute(flow, Worker, CustomerDestination.Casino, Roles());
            FrontArrives(flow);
            entry.Tick(flow);

            Assert.AreEqual(2, _spoke.Count);
            Assert.AreEqual("laundry", _spoke[1].TypeId);
            Assert.AreEqual(3, lines.Count, "konuştu → boşaldı → yeni müşteri konuştu");
            Assert.IsTrue(lines[1].IsEmpty);
        }

        [Test]
        public void ImpatientCustomer_ClearsLine()
        {
            var desk = new FakeDesk { WaitingId = 4, WaitingType = "regular" };
            var entry = Entry();
            entry.Tick(desk);
            desk.WaitingId = 0;
            entry.Tick(desk);

            Assert.IsFalse(entry.HasCustomer);
            Assert.IsTrue(entry.CurrentLine.IsEmpty);
        }

        [Test]
        public void SameSeed_GivesSameLines()
        {
            string Run()
            {
                var desk = new FakeDesk();
                var entry = Entry(42);
                var said = new List<string>();
                for (var id = 1; id <= 10; id++)
                {
                    desk.WaitingId = id;
                    desk.WaitingType = id % 3 == 0 ? "insistent" : id % 2 == 0 ? "regular" : "laundry";
                    entry.Tick(desk);
                    said.Add(entry.CurrentLine.LineKey + "/" + entry.CurrentLine.WordKey);
                }

                return string.Join(",", said);
            }

            Assert.AreEqual(Run(), Run());
        }

        [Test]
        public void Spec_RejectsEmptyPasswordList()
        {
            Assert.Throws<System.ArgumentException>(() => new EntrySpec(new string[0], Decoys, null));
            Assert.Throws<System.ArgumentException>(() => new CustomerLineSet("laundry", WordSource.None, new string[0]));
        }

        private sealed class SpeakAsDesk : ICustomerDesk, ICustomerSpeakAs
        {
            public int WaitingId;
            public string WaitingType;
            public string AsType;

            public bool ExternalRouting { get; set; }

            public bool TryGetWaitingCustomer(out int customerId, out string customerTypeId)
            {
                customerId = WaitingId;
                customerTypeId = WaitingType;
                return WaitingId != 0;
            }

            public bool Route(int customerId, CustomerDestination destination) => customerId == WaitingId;

            public bool TryGetSpeakAs(int customerId, out string speakAsTypeId)
            {
                speakAsTypeId = customerId == WaitingId ? AsType : null;
                return speakAsTypeId != null;
            }
        }

        private sealed class FakeDesk : ICustomerDesk
        {
            public int WaitingId;
            public string WaitingType;
            public (int, CustomerDestination) LastRoute;

            public bool ExternalRouting { get; set; }

            public bool TryGetWaitingCustomer(out int customerId, out string customerTypeId)
            {
                customerId = WaitingId;
                customerTypeId = WaitingType;
                return WaitingId != 0;
            }

            public bool Route(int customerId, CustomerDestination destination)
            {
                if (customerId != WaitingId)
                {
                    return false;
                }

                LastRoute = (customerId, destination);
                WaitingId = 0;
                return true;
            }
        }
    }
}
