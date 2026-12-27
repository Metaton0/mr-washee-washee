using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Customers.Tests
{
    /// <summary>Oyun testinden sonraki davranışlar: oturarak bekleme, masada yalnız kalmama, yanlışlıkla gazinoya girme.</summary>
    public sealed class CustomerHabitsTests
    {
        private const int SeatsPerTable = 4;

        private static readonly CustomerHabits Habits = new CustomerHabits
        {
            LoadSeconds = 6f,
            UnloadSeconds = 9f,
            ChairShare = 1f,
            SparedChairs = 1,
            SeatedWaitMoodFactor = 0.4f,
            AloneSeconds = 12f,
            CompanySeconds = 1f,
            ExploreSeconds = 4f
        };

        private EventBus _bus;
        private List<CustomerRouted> _routed;
        private List<CustomerPlaceChanged> _places;
        private List<CustomerLeft> _left;
        private List<CustomerMoment> _moments;
        private CustomerFlow _flow;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _routed = new List<CustomerRouted>();
            _places = new List<CustomerPlaceChanged>();
            _left = new List<CustomerLeft>();
            _moments = new List<CustomerMoment>();
            _bus.Subscribe<CustomerRouted>(_routed.Add);
            _bus.Subscribe<CustomerPlaceChanged>(_places.Add);
            _bus.Subscribe<CustomerLeft>(_left.Add);
        }

        private void Open(CustomerHabits habits, int machines = 4, int tables = 2, int chairs = 4, int stools = 3, float curiosity = 0f,
            bool comesBack = true, params string[] arrivals)
        {
            var types = new[]
            {
                new CustomerTypeSpec("laundry", CustomerDestination.Machine, 50f, 5f, 60f, 60f, casinoCuriosity: curiosity, comesBack: comesBack),
                new CustomerTypeSpec("regular", CustomerDestination.Casino, 50f, 5f, 200f, 200f, needsCompany: true),
                new CustomerTypeSpec("glutton", CustomerDestination.Casino, 50f, 5f, 200f, 200f)
            };
            _flow = new CustomerFlow(_bus, types,
                new CustomerFlowSettings(3f, machines, tables * SeatsPerTable, SeatsPerTable, chairs, stools, habits), new Random(1));
            _flow.Happened += (_, moment) => _moments.Add(moment);
            _flow.StartDay(1, arrivals.Select(type => new PlannedArrival(0f, type)).ToArray());
            _flow.Tick(0f, false);
        }

        /// <summary>Sıradaki ilk müşteri tezgaha gelir ve yönlendirilir.</summary>
        private Customer Send(CustomerDestination destination, bool arrives = true)
        {
            var customer = _flow.Queue[0];
            _flow.ReportArrived(customer.Id);
            Assert.IsTrue(_flow.Route(customer.Id, destination), "Yönlendirme kabul edilmedi.");
            if (arrives)
            {
                _flow.ReportArrived(customer.Id);
            }

            return customer;
        }

        private void Run(float seconds)
        {
            for (var t = 0f; t < seconds; t += 0.5f)
            {
                _flow.Tick(0.5f, false);
            }
        }

        // ---- Boş makine beklerken ----

        [Test]
        public void NoFreeMachine_CustomerSitsAndWaits_ThenTakesTheFirstFreeOne()
        {
            Open(Habits, machines: 1, arrivals: new[] { "laundry", "laundry", "laundry" });
            var first = Send(CustomerDestination.Machine);
            Assert.IsTrue(_flow.CanWaitForMachine);
            Assert.IsFalse(_flow.HasRoom(CustomerDestination.Machine));

            var second = Send(CustomerDestination.Machine);
            var third = Send(CustomerDestination.Machine);
            Assert.AreEqual(CustomerState.WaitingForMachine, second.State);
            Assert.AreEqual(CustomerTargetKind.WaitingChair, second.Target.Kind);
            Assert.AreNotEqual(second.Target.Index, third.Target.Index);
            Assert.AreEqual(1, _routed.Count, "Bekleyen henüz makineye gitmedi; ücret de ödemez.");
            CollectionAssert.IsEmpty(_flow.Queue, "Tezgah boşalır.");

            Run(61f);
            Assert.AreEqual(CustomerState.Leaving, first.State);
            Assert.AreEqual(CustomerTargetKind.Machine, second.Target.Kind);
            Assert.AreEqual(CustomerState.WaitingForMachine, third.State, "Sırayla geçerler.");
            Assert.AreEqual(second.Id, _routed.Last().CustomerId);
            Assert.AreEqual(0, _routed.Last().SlotIndex);
            CollectionAssert.Contains(_moments, CustomerMoment.GotMachine);
        }

        [Test]
        public void NoFreeMachineAndNoChair_RouteIsRefused_CustomerStaysAtTheCounter()
        {
            Open(Habits, machines: 1, chairs: 0, arrivals: new[] { "laundry", "laundry" });
            Send(CustomerDestination.Machine);
            var second = _flow.Queue[0];
            _flow.ReportArrived(second.Id);

            Assert.IsFalse(_flow.CanWaitForMachine);
            Assert.IsFalse(_flow.Route(second.Id, CustomerDestination.Machine));
            Assert.AreEqual(second, _flow.WaitingCustomer);
        }

        [Test]
        public void SeatedWaiting_LosesMoodSlowly_AndGivesUpInTheEnd()
        {
            Open(Habits, machines: 1, arrivals: new[] { "laundry", "laundry" });
            _flow.MachineAvailable = _ => false; // Makine bozuldu.
            var customer = Send(CustomerDestination.Machine);

            Run(10f);
            Assert.AreEqual(50f - 5f * Habits.SeatedWaitMoodFactor, customer.Mood, 0.01f);

            Run(260f);
            Assert.AreEqual(CustomerLeaveReason.Impatient, _left.First(l => l.CustomerId == customer.Id).Reason);
            Assert.IsTrue(_flow.CanWaitForMachine);
            CollectionAssert.Contains(_moments, CustomerMoment.GaveUp);
        }

        // ---- Yıkama sürerken ----

        [Test]
        public void WhileWashing_SitsDown_ReturnsToTheMachineBeforeItEnds()
        {
            Open(Habits, machines: 2, arrivals: new[] { "laundry" });
            var customer = Send(CustomerDestination.Machine);
            Run(5f);
            Assert.AreEqual(CustomerTargetKind.Machine, customer.Target.Kind, "Önce makineyi doldurur.");

            Run(2f);
            Assert.AreEqual(CustomerTargetKind.WaitingChair, customer.Target.Kind);
            Assert.AreEqual(CustomerState.AtDestination, customer.State);
            Assert.AreEqual(1, _flow.FreeMachines, "Makinesi onun kalır.");
            _flow.ReportArrived(customer.Id);

            Run(45f);
            Assert.AreEqual(CustomerTargetKind.Machine, customer.Target.Kind, "Bitmeye yakın kalkar.");
            Run(9f);
            Assert.AreEqual(CustomerLeaveReason.Served, _left.Single().Reason);
            Assert.AreEqual(2, _flow.FreeMachines);
        }

        [Test]
        public void WhileWashing_LastChairIsLeftForThoseWaiting_OthersMaySitOnTheFloor()
        {
            Open(Habits, machines: 2, chairs: 1, arrivals: new[] { "laundry" });
            var customer = Send(CustomerDestination.Machine);
            Run(8f);
            Assert.AreEqual(CustomerTargetKind.Machine, customer.Target.Kind);
            Assert.IsFalse(customer.OnFloor);

            var floor = Habits;
            floor.ChairShare = 0f;
            floor.FloorShare = 1f;
            Open(floor, machines: 2, arrivals: new[] { "laundry" });
            customer = Send(CustomerDestination.Machine);
            Run(8f);
            Assert.IsTrue(customer.OnFloor);
            Assert.AreEqual(CustomerTargetKind.Machine, customer.Target.Kind, "Makinesinin önünden ayrılmaz.");
            Run(44f);
            Assert.IsFalse(customer.OnFloor, "Bitmeye yakın kalkar.");
        }

        // ---- Masada yalnız kalmama ----

        [Test]
        public void FirstGambler_WaitsAtTheBar_SitsDownWhenSomebodyCanPlay()
        {
            Open(Habits, arrivals: new[] { "regular", "regular" });
            var first = Send(CustomerDestination.Casino);
            Assert.AreEqual(CustomerTargetKind.BarStool, first.Target.Kind);
            Assert.AreEqual(CustomerRouted.NoSlot, _routed.Single().SlotIndex, "Koltuğu yok.");
            Assert.AreEqual(CasinoPlace.Bar, _places.Single().Place);
            CollectionAssert.Contains(_moments, CustomerMoment.AloneAtBar);

            var second = Send(CustomerDestination.Casino);
            Assert.AreEqual(CustomerTargetKind.BarStool, second.Target.Kind);

            Run(2f);
            Assert.AreEqual(CustomerTargetKind.Seat, first.Target.Kind);
            Assert.AreEqual(CustomerTargetKind.Seat, second.Target.Kind);
            Assert.AreEqual(first.Target.Index / SeatsPerTable, second.Target.Index / SeatsPerTable, "Aynı masaya otururlar.");
            Assert.AreNotEqual(first.Target.Index, second.Target.Index);
            Assert.AreEqual(2, _places.Count(p => p.Place == CasinoPlace.Table));
        }

        [Test]
        public void AttendedTable_IsCompanyEnough()
        {
            Open(Habits, arrivals: new[] { "regular", "regular" });
            var atBar = Send(CustomerDestination.Casino);
            _flow.TableAttended = table => table == 1;
            Run(2f);
            Assert.AreEqual(CustomerTargetKind.Seat, atBar.Target.Kind);
            Assert.AreEqual(1, atBar.Target.Index / SeatsPerTable);

            var next = Send(CustomerDestination.Casino);
            Assert.AreEqual(1, next.Target.Index / SeatsPerTable, "Yeni gelen onun yanına oturur, bara uğramaz.");
        }

        [Test]
        public void LeftAloneAtTheTable_GoesToTheBarAfterAWhile()
        {
            Open(Habits, arrivals: new[] { "regular", "glutton" });
            _flow.TableAttended = _ => true;
            var player = Send(CustomerDestination.Casino);
            Assert.AreEqual(CustomerTargetKind.Seat, player.Target.Kind);

            _flow.TableAttended = null;
            Run(11f);
            Assert.AreEqual(CustomerTargetKind.Seat, player.Target.Kind);
            Run(2f);
            Assert.AreEqual(CustomerTargetKind.BarStool, player.Target.Kind);
            Assert.AreEqual(CustomerState.AtDestination, player.State);
            Assert.AreEqual(8, _flow.FreeSeats);
        }

        [Test]
        public void NobodyHasToSitAlone_ButOneWhoDoesNotMind_KeepsTheTable()
        {
            Open(Habits, arrivals: new[] { "glutton" });
            var customer = Send(CustomerDestination.Casino);
            Run(30f);
            Assert.AreEqual(CustomerTargetKind.Seat, customer.Target.Kind);
            CollectionAssert.IsEmpty(_places);
        }

        [Test]
        public void NoFreeStool_LonelyPlayerKeepsTheSeat()
        {
            Open(Habits, stools: 0, arrivals: new[] { "regular" });
            var customer = Send(CustomerDestination.Casino);
            Run(30f);
            Assert.AreEqual(CustomerTargetKind.Seat, customer.Target.Kind);
        }

        [Test]
        public void TimeAtTheBar_CountsAsHisVisit()
        {
            Open(Habits, arrivals: new[] { "regular" });
            var customer = Send(CustomerDestination.Casino);
            Run(201f);
            Assert.AreEqual(CustomerState.Leaving, customer.State);
            Assert.AreEqual(CustomerLeaveReason.Served, _left.Single().Reason);
        }

        // ---- Kırılan sandalye / masa ----

        [Test]
        public void UnusableSeats_AreNeverGiven_AndLostSeatMovesTheCustomer()
        {
            Open(Habits, tables: 1, arrivals: new[] { "glutton", "glutton" });
            var broken = new HashSet<int> { 0 };
            _flow.SeatAvailable = seat => !broken.Contains(seat);
            var customer = Send(CustomerDestination.Casino);
            Assert.AreEqual(1, customer.Target.Index);

            broken.Add(1);
            Assert.IsTrue(_flow.LoseSeat(customer.Id));
            Assert.AreEqual(2, customer.Target.Index);

            broken.UnionWith(new[] { 2, 3 });
            Assert.IsFalse(_flow.HasRoom(CustomerDestination.Casino));
            Assert.IsTrue(_flow.LoseSeat(customer.Id));
            Assert.AreEqual(CustomerTargetKind.BarStool, customer.Target.Kind, "Masa kalmadıysa bara geçer.");
            Assert.IsFalse(_flow.LoseSeat(customer.Id), "Zaten koltuğu yok.");
        }

        // ---- Yıkamaya gelip perdeden geçirilen ----

        [Test]
        public void LaundryCustomerLedThroughTheCurtain_LooksAround_ComesBackToTheCounter()
        {
            Open(Habits, arrivals: new[] { "laundry" });
            var customer = Send(CustomerDestination.Casino);
            Assert.AreEqual(CustomerState.Exploring, customer.State);
            Assert.AreEqual(CustomerTargetKind.InsideCurtain, customer.Target.Kind);
            Assert.AreEqual(CustomerDestination.Casino, _routed.Single().Destination, "Gizli yeri gördü; şüphe sistemi duyar.");
            Assert.AreEqual(CasinoPlace.Away, _places.Single().Place);

            Run(5f);
            CollectionAssert.IsEmpty(_left, "Dükkanı terk etmez.");
            Assert.AreEqual(customer, _flow.Queue.Single());
            CollectionAssert.AreEqual(new[] { CustomerMoment.Surprised, CustomerMoment.BackToCounter }, _moments);

            Send(CustomerDestination.Machine);
            Assert.AreEqual(CustomerTargetKind.Machine, customer.Target.Kind, "Bu sefer çamaşırını yıkatır.");
        }

        [Test]
        public void SecondTimeThroughTheCurtain_HeLeaves()
        {
            Open(Habits, arrivals: new[] { "laundry" });
            var customer = Send(CustomerDestination.Casino);
            Run(5f);
            _flow.ReportArrived(customer.Id);
            Assert.IsTrue(_flow.Route(customer.Id, CustomerDestination.Casino));
            Assert.AreEqual(CustomerLeaveReason.Misrouted, _left.Single().Reason);
        }

        [Test]
        public void CuriousLaundryCustomer_StaysToPlay()
        {
            Open(Habits, curiosity: 1f, arrivals: new[] { "laundry" });
            var customer = Send(CustomerDestination.Casino);
            Run(5f);
            Assert.AreEqual(CustomerTargetKind.Seat, customer.Target.Kind);
            Assert.AreEqual(CasinoPlace.Table, _places.Last().Place);
            _flow.ReportArrived(customer.Id);
            Assert.AreEqual(CustomerState.AtDestination, customer.State);
            Run(61f);
            Assert.AreEqual(CustomerLeaveReason.Served, _left.Single().Reason);
        }

        [Test]
        public void OneWithNoReasonToReturn_LeavesAfterLookingAround()
        {
            Open(Habits, comesBack: false, arrivals: new[] { "laundry" });
            Send(CustomerDestination.Casino);
            Run(5f);
            Assert.AreEqual(CustomerLeaveReason.Misrouted, _left.Single().Reason);
        }

        [Test]
        public void HabitsTurnedOff_KeepTheOldRules()
        {
            Open(default, arrivals: new[] { "regular", "laundry" });
            var player = Send(CustomerDestination.Casino);
            Assert.AreEqual(0, player.Target.Index);
            Run(30f);
            Assert.AreEqual(CustomerTargetKind.Seat, player.Target.Kind);
            var laundry = Send(CustomerDestination.Casino, false);
            Assert.AreEqual(CustomerState.Leaving, laundry.State);
        }

        [Test]
        public void EndOfDay_FreesEveryPlace()
        {
            Open(Habits, machines: 1, arrivals: new[] { "laundry", "laundry", "regular" });
            Send(CustomerDestination.Machine);
            Send(CustomerDestination.Machine);
            Send(CustomerDestination.Casino);
            _flow.EndDay();
            Assert.AreEqual(1, _flow.FreeMachines);
            Assert.AreEqual(8, _flow.FreeSeats);
            Assert.IsTrue(_flow.CanWaitForMachine);
        }

        // ---- Hile suçlaması (docs/11) ----

        [Test]
        public void FalseAccusation_SendsHimAway_AndSoursTheTable()
        {
            Open(Habits, arrivals: new[] { "glutton", "glutton", "glutton" });
            var accused = Send(CustomerDestination.Casino);
            var neighbour = Send(CustomerDestination.Casino);
            var table = accused.Target.Index / SeatsPerTable;
            Assert.AreEqual(table, neighbour.Target.Index / SeatsPerTable);

            Assert.IsTrue(_flow.LeaveAccused(accused.Id, caught: false));
            _flow.LowerTableMood(table, 10f);
            _flow.LowerTableMood(table + 1, 10f);
            Assert.AreEqual(CustomerLeaveReason.Accused, _left.Single().Reason);
            Assert.AreEqual(40f, neighbour.Mood, 0.01f);
            Assert.IsFalse(_flow.LeaveAccused(accused.Id, caught: false), "Zaten gidiyor.");
        }

        // ---- Tezgahtaki seçenekler ----

        [Test]
        public void CounterChoices_SayWhyALineIsClosed()
        {
            var go = new UnityEngine.GameObject("talk");
            try
            {
                go.SetActive(false);
                var talk = go.AddComponent<CustomerTalk>();
                var choices = new List<InteractionChoice>();
                talk.AddChoices(CustomerTalk.CounterState.None, choices);
                CollectionAssert.IsEmpty(choices, "Tezgahta değilse sıradan konuşma.");

                talk.AddChoices(CustomerTalk.CounterState.AtCounter | CustomerTalk.CounterState.CanWait, choices);
                CollectionAssert.AreEqual(new[] { "entry.choice.wait", "entry.prompt.casino.full", "entry.prompt.refuse" }, choices.Select(c => c.TextKey));
                CollectionAssert.AreEqual(new[] { true, false, true }, choices.Select(c => c.Enabled));
                Assert.AreEqual((int)CustomerDestination.Machine, choices[0].Id);

                choices.Clear();
                talk.AddChoices(CustomerTalk.CounterState.AtCounter | CustomerTalk.CounterState.SeatFree, choices);
                CollectionAssert.AreEqual(new[] { "entry.prompt.machine.full", "entry.prompt.casino", "entry.prompt.refuse" }, choices.Select(c => c.TextKey));
                Assert.IsFalse(choices[0].Enabled);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
