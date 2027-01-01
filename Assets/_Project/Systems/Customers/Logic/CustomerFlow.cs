using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Customers
{
    /// <summary>Bir müşterinin mantık tarafı. <see cref="CustomerFlow"/> tutar.</summary>
    public sealed class Customer
    {
        internal Customer(int id, CustomerTypeSpec type)
        {
            Id = id;
            Type = type;
            Mood = type.BaseMood;
            Target = new CustomerTarget(CustomerTargetKind.QueueSlot, 0);
        }

        public int Id { get; }

        public CustomerTypeSpec Type { get; }

        public CustomerState State { get; internal set; }

        public CustomerTarget Target { get; internal set; }

        /// <summary>Hedefine vardı mı (yürüme bitti)?</summary>
        public bool AtTarget { get; internal set; }

        /// <summary>Mutluluk 0-100 (docs/10).</summary>
        public float Mood { get; internal set; }

        internal float Timer { get; set; }

        /// <summary>Masadaki/hedefteki toplam hizmet süresi (sn); içki bonusu bunun oranıdır.</summary>
        internal float ServiceSeconds { get; set; }

        /// <summary>Hedefe varmadan alınan içkilerin bekleyen süre oranı (varınca eklenir).</summary>
        internal float PendingPlayBonus { get; set; }

        /// <summary>Bugün aldığı içki sayısı (Bar).</summary>
        public int Drinks { get; internal set; }

        // Ayrılmış yerler; -1 = yok. Makinesi yıkarken sandalyede oturan ikisini birden tutar.
        internal int MachineSlot { get; set; } = -1;

        internal int SeatSlot { get; set; } = -1;

        internal int ChairSlot { get; set; } = -1;

        internal int StoolSlot { get; set; } = -1;

        /// <summary>Makinede geçirdiği süre (sn).</summary>
        internal float Worked { get; set; }

        internal bool RestDecided { get; set; }

        /// <summary>Masada kimse olmadan (barda: biri gelmişken) geçen süre (sn).</summary>
        internal float Alone { get; set; }

        internal bool SelfService { get; set; }

        internal bool Explored { get; set; }

        /// <summary>Yıkama sürerken makinesinin önünde yere oturdu.</summary>
        public bool OnFloor { get; internal set; }

        /// <summary>Israrcı bir kez ısrar etti mi?</summary>
        public bool Insisted { get; internal set; }
    }

    /// <summary>Akışın ayarları (<see cref="CustomerFlowConfig"/>'ten gelir).</summary>
    public readonly struct CustomerFlowSettings
    {
        /// <summary>Kapı kendi işlerken sıranın başındaki müşteri kaç saniye sonra geçer (öneri).</summary>
        public float SelfServeDelaySeconds { get; }

        public int MachineCount { get; }

        public int SeatCount { get; }

        /// <summary>Masa başına koltuk (koltuk sırası = masa × bu + koltuk); 0 = masalar bilinmiyor, ilk boş koltuk verilir.</summary>
        public int SeatsPerTable { get; }

        /// <summary>Bekleme sandalyesi sayısı.</summary>
        public int ChairCount { get; }

        /// <summary>Müşterinin oturabildiği bar taburesi sayısı.</summary>
        public int StoolCount { get; }

        public CustomerHabits Habits { get; }

        public CustomerFlowSettings(float selfServeDelaySeconds, int machineCount, int seatCount, int seatsPerTable = 0,
            int chairCount = 0, int stoolCount = 0, CustomerHabits habits = default)
        {
            SeatsPerTable = Math.Max(0, seatsPerTable);
            ChairCount = Math.Max(0, chairCount);
            StoolCount = Math.Max(0, stoolCount);
            Habits = habits;
            SelfServeDelaySeconds = Math.Max(0f, selfServeDelaySeconds);
            MachineCount = Math.Max(0, machineCount);
            SeatCount = Math.Max(0, seatCount);
        }
    }

    /// <summary>
    /// Gün içi müşteri akışı (yalnızca host): plana göre gelir, tezgah önünde sıraya girer, yönlendirilir,
    /// hedefte bekler, çıkar. Sabrı biten çıkar. Yürümeyi bilmez: hedefi verir, Unity tarafı yürütüp
    /// <see cref="ReportArrived"/> der. Düz C#; <c>CustomerDirector</c> bağlar.
    /// </summary>
    public sealed partial class CustomerFlow : ICustomerDesk, ICustomerSpeakAs, ICustomerRoom
    {
        private readonly EventBus _bus;
        private readonly Dictionary<string, CustomerTypeSpec> _types = new Dictionary<string, CustomerTypeSpec>();
        private readonly CustomerFlowSettings _settings;
        private readonly Random _random;
        private readonly List<Customer> _customers = new List<Customer>();
        private readonly List<Customer> _tickCustomers = new List<Customer>();
        private readonly List<Customer> _queue = new List<Customer>();
        private readonly SlotPool _machines;
        private readonly SlotPool _seats;
        private readonly SlotPool _chairs;
        private readonly SlotPool _stools;
        private readonly List<Customer> _waiters = new List<Customer>();
        private List<PlannedArrival> _plan = new List<PlannedArrival>();
        private int _nextArrival;
        private int _nextId = 1;
        private float _frontWait;

        public CustomerFlow(EventBus bus, IEnumerable<CustomerTypeSpec> types, CustomerFlowSettings settings, Random random)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            foreach (var type in types)
            {
                _types[type.Id] = type;
            }

            _settings = settings;
            _machines = new SlotPool(settings.MachineCount);
            _seats = new SlotPool(settings.SeatCount);
            _chairs = new SlotPool(settings.ChairCount);
            _stools = new SlotPool(settings.StoolCount);
        }

        /// <summary>Yeni müşteri ağda doğsun (kapıda).</summary>
        public event Action<Customer> Spawned;

        /// <summary>Müşteri çıktı, ağdan kaldırılsın.</summary>
        public event Action<Customer> Despawned;

        /// <summary>Müşteri kendi kendine bir şey yaptı (cümlesi için).</summary>
        public event Action<Customer, CustomerMoment> Happened;

        public bool DayRunning { get; private set; }

        public int DayNumber { get; private set; }

        /// <summary>Gelişler bekletiliyor: geliş saati ilerlemez, içerideki müşteriler normal sürer.</summary>
        public bool ArrivalsHeld { get; set; }

        /// <summary>Gün başından beri geçen süre (sn); <see cref="ArrivalsHeld"/> iken ilerlemez.</summary>
        public float Elapsed { get; private set; }

        public IReadOnlyList<Customer> Customers => _customers;

        public IReadOnlyList<Customer> Queue => _queue;

        public int RemainingArrivals => _plan.Count - _nextArrival;

        public int FreeMachines => _machines.FreeCount;

        public int FreeSeats => _seats.FreeCount;

        /// <summary>Host: açık masaların koltuk sayısını mevcut yerleri koruyarak artırır.</summary>
        public void ExpandSeats(int count) => _seats.Expand(count);

        /// <summary>Host: akışı kurarken geç bağlanabilen mekan hizmetlerini ve polis ziyaretlerini bağlar.</summary>
        public void BindServices(Func<ILaundryMachines> machines, Func<IVenueMoodBonus> mood, CopVisits cops)
        {
            MachineAvailable = index =>
            {
                var source = machines();
                return source == null || (index < source.Count && source.IsFree(index));
            };
            BaseMoodBonus = () => mood()?.BaseMoodBonus ?? 0f;
            SpeakAs = cops.SpeakAs;
        }

        /// <inheritdoc />
        public bool ExternalRouting { get; set; }

        /// <summary>
        /// Makine yeri kullanılabilir mi (Machines bağlıysa: makine kurulu ve boş). Null: hepsi kullanılabilir.
        /// Kullanılabilir makine yoksa çamaşır müşterisi sırada bekler.
        /// </summary>
        public Func<int, bool> MachineAvailable { get; set; }

        /// <summary>Koltuğa oturulabilir mi (masası ve sandalyesi sağlam mı)? Null: hepsine oturulur.</summary>
        public Func<int, bool> SeatAvailable { get; set; }

        /// <summary>Masanın başında oyuncu var mı? Null: yok.</summary>
        public Func<int, bool> TableAttended { get; set; }

        /// <summary>Boş makine yokken müşteri oturup bekleyebilir mi (boş bekleme sandalyesi var mı)?</summary>
        public bool CanWaitForMachine => _chairs.HasFree();

        public void StartDay(int dayNumber, IReadOnlyList<PlannedArrival> plan)
        {
            if (DayRunning)
            {
                EndDay();
            }

            DayNumber = dayNumber;
            DayRunning = true;
            Elapsed = 0f;
            _plan = plan != null ? new List<PlannedArrival>(plan) : new List<PlannedArrival>();
            _nextArrival = 0;
            _frontWait = 0f;
        }

        /// <summary>
        /// Gün sürerken plana geliş ekler (ör. sivil polis, <see cref="CopVisits"/>). Zamanı geçmişse hemen gelir.
        /// Gün yoksa bir şey olmaz.
        /// </summary>
        public void AddArrivals(IEnumerable<PlannedArrival> arrivals)
        {
            if (!DayRunning || arrivals == null)
            {
                return;
            }

            var upcoming = _plan.GetRange(_nextArrival, _plan.Count - _nextArrival);
            upcoming.AddRange(arrivals);
            upcoming.Sort((a, b) => a.Time.CompareTo(b.Time));
            _plan.RemoveRange(_nextArrival, _plan.Count - _nextArrival);
            _plan.AddRange(upcoming);
        }

        /// <summary>Gün bitti: içerideki herkes çıkar (öneri: hesap ekranı açılırken mekan boşalır).</summary>
        public void EndDay()
        {
            DayRunning = false;
            foreach (var customer in _customers.ToArray())
            {
                if (customer.State != CustomerState.Leaving && customer.State != CustomerState.Gone)
                {
                    Leave(customer, CustomerLeaveReason.DayEnded);
                }

                Remove(customer);
            }

            _plan.Clear();
            _nextArrival = 0;
            _waiters.Clear();
            _machines.Clear();
            _seats.Clear();
            _chairs.Clear();
            _stools.Clear();
        }

        /// <param name="selfService">Kapı kendi mi işlesin (çamaşırhaneci yok ya da yönlendiren sistem yok)?</param>
        public void Tick(float deltaTime, bool selfService)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            if (DayRunning && !ArrivalsHeld)
            {
                Elapsed += deltaTime;
                while (_nextArrival < _plan.Count && _plan[_nextArrival].Time <= Elapsed)
                {
                    Arrive(_plan[_nextArrival].TypeId);
                    _nextArrival++;
                }
            }

            _tickCustomers.Clear();
            _tickCustomers.AddRange(_customers);
            foreach (var customer in _tickCustomers)
            {
                TickCustomer(customer, deltaTime);
            }

            TickWaiters();
            TickCompany(deltaTime);
            TickFront(deltaTime, selfService);
        }

        /// <summary>Unity tarafı: müşteri şu anki hedefine vardı.</summary>
        public void ReportArrived(int customerId)
        {
            var customer = Find(customerId);
            if (customer == null || customer.AtTarget)
            {
                return;
            }

            customer.AtTarget = true;
            switch (customer.State)
            {
                case CustomerState.ToDestination:
                    customer.State = CustomerState.AtDestination;
                    customer.ServiceSeconds = NextServiceSeconds(customer.Type);
                    customer.Timer = customer.ServiceSeconds * (1f + customer.PendingPlayBonus);
                    customer.PendingPlayBonus = 0f;
                    break;
                case CustomerState.Exploring:
                    customer.Timer = _settings.Habits.ExploreSeconds;
                    Happened?.Invoke(customer, CustomerMoment.Surprised);
                    break;
                case CustomerState.Leaving:
                    Remove(customer);
                    break;
            }
        }

        /// <inheritdoc />
        public bool TryGetWaitingCustomer(out int customerId, out string customerTypeId)
        {
            var front = WaitingCustomer;
            customerId = front?.Id ?? 0;
            customerTypeId = front?.Type.Id;
            return front != null;
        }

        /// <summary>
        /// Yeni gelen müşterinin baz mutluluğuna eklenen değer (docs/10: yerleştirilmiş dekor, en fazla +20; Upgrades).
        /// <c>null</c> ya da 0 ise eklenmez. <c>CustomerDirector</c> bağlar.
        /// </summary>
        public Func<float> BaseMoodBonus { get; set; }

        /// <summary>
        /// Müşteri numarası → tezgahta cümlesini söylediği başka tip (ör. şifreyi bilen polis için <c>regular</c>);
        /// yoksa <c>null</c>. <c>CustomerDirector</c> bağlar.
        /// </summary>
        public Func<int, string> SpeakAs { get; set; }

        /// <inheritdoc />
        public bool TryGetSpeakAs(int customerId, out string speakAsTypeId)
        {
            speakAsTypeId = SpeakAs?.Invoke(customerId);
            return !string.IsNullOrEmpty(speakAsTypeId);
        }

        /// <summary>Sıranın başında, tezgaha varmış ve yönlendirilmeyi bekleyen müşteri.</summary>
        public Customer WaitingCustomer =>
            _queue.Count > 0 && _queue[0].AtTarget && _queue[0].State == CustomerState.InQueue ? _queue[0] : null;

        /// <inheritdoc />
        public bool Route(int customerId, CustomerDestination destination) => Route(customerId, destination, false);

        /// <summary>Orada boş yer var mı (bozuk ve aklayan makine sayılmaz)? Dışarısı hep boştur.</summary>
        public bool HasRoom(CustomerDestination destination) =>
            destination == CustomerDestination.Machine ? _machines.HasFree(MachineAvailable)
            : destination != CustomerDestination.Casino || _seats.HasFree(SeatAvailable);

        private bool Route(int customerId, CustomerDestination destination, bool selfService)
        {
            var customer = WaitingCustomer;
            if (customer == null || customer.Id != customerId)
            {
                return false;
            }

            if (destination == CustomerDestination.Outside)
            {
                Publish(new CustomerRouted(customer.Id, customer.Type.Id, destination, selfService));
                Refuse(customer);
                return true;
            }

            // Israrcıyı içeri almak (docs/11 "İçeri alırsan +3 şüphe"): gazinoda oturur; bedeli Suspicion öder.
            var letIn = customer.Type.IsTrespasser && destination == CustomerDestination.Casino;
            if (destination != customer.Type.Destination && !letIn)
            {
                // Öneri: yanlış yere yollanan müşteri şaşırıp/kırılıp çıkar (docs/11); bedeli ilgili sistemler öder.
                Publish(new CustomerRouted(customer.Id, customer.Type.Id, destination, selfService));
                if (destination != CustomerDestination.Casino || _settings.Habits.ExploreSeconds <= 0f || customer.Explored)
                {
                    Leave(customer, CustomerLeaveReason.Misrouted);
                    return true;
                }

                // Perdeden geçen önce içeriyi görür, sonra karar verir (EndExploring).
                customer.Explored = true;
                RemoveFromQueue(customer);
                customer.State = CustomerState.Exploring;
                SetTarget(customer, new CustomerTarget(CustomerTargetKind.InsideCurtain, 0));
                Publish(new CustomerPlaceChanged(customer.Id, customer.Type.Id, CasinoPlace.Away, CustomerRouted.NoSlot));
                return true;
            }

            customer.SelfService = selfService;
            return destination == CustomerDestination.Machine
                ? TryGiveMachine(customer) || TryWaitForMachine(customer)
                : TryLetIntoCasino(customer);
        }

        private bool TryGiveMachine(Customer customer)
        {
            var slot = _machines.Reserve(customer.Id, MachineAvailable);
            if (slot < 0)
            {
                return false;
            }

            RemoveFromQueue(customer);
            _waiters.Remove(customer);
            ReleaseSlots(customer);
            customer.MachineSlot = slot;
            customer.State = CustomerState.ToDestination;
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.Machine, slot));
            Publish(new CustomerRouted(customer.Id, customer.Type.Id, CustomerDestination.Machine, customer.SelfService, slot));
            return true;
        }

        /// <summary>Boş makine yok: bekleme sandalyesine oturur, tezgah boşalır. Makine boşalınca sırayla geçerler.</summary>
        private bool TryWaitForMachine(Customer customer)
        {
            var chair = _chairs.Reserve(customer.Id);
            if (chair < 0)
            {
                return false;
            }

            RemoveFromQueue(customer);
            _waiters.Add(customer);
            customer.ChairSlot = chair;
            customer.State = CustomerState.WaitingForMachine;
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.WaitingChair, chair));
            Happened?.Invoke(customer, CustomerMoment.WaitsForMachine);
            return true;
        }

        private void TickWaiters()
        {
            while (_waiters.Count > 0)
            {
                var first = _waiters[0];
                if (!TryGiveMachine(first))
                {
                    return;
                }

                Happened?.Invoke(first, CustomerMoment.GotMachine);
            }
        }

        private bool TryLetIntoCasino(Customer customer)
        {
            var seat = PickSeat(customer, out var company);
            if (seat < 0)
            {
                return false;
            }

            RemoveFromQueue(customer);
            customer.State = CustomerState.ToDestination;
            if (!company && AvoidsPlayingAlone(customer) && _stools.HasFree())
            {
                Publish(new CustomerRouted(customer.Id, customer.Type.Id, CustomerDestination.Casino, customer.SelfService));
                MoveToBar(customer);
                return true;
            }

            _seats.TryTake(seat, customer.Id);
            customer.SeatSlot = seat;
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.Seat, seat));
            Publish(new CustomerRouted(customer.Id, customer.Type.Id, CustomerDestination.Casino, customer.SelfService, seat));
            return true;
        }

        /// <summary>Gördüğünü beğenen masaya oturur, çamaşırı için gelen tezgaha döner, işi olmayan (polis) çıkar.</summary>
        private void EndExploring(Customer customer)
        {
            var stays = customer.Type.CasinoCuriosity > 0f && _random.NextDouble() < customer.Type.CasinoCuriosity;
            var seat = stays ? PickSeat(customer, out _) : -1;
            if (seat >= 0)
            {
                customer.State = CustomerState.ToDestination;
                Happened?.Invoke(customer, CustomerMoment.StaysToPlay);
                MoveToSeat(customer, seat);
                return;
            }

            if (!customer.Type.ComesBack)
            {
                Leave(customer, CustomerLeaveReason.Misrouted);
                return;
            }

            customer.State = CustomerState.InQueue;
            _queue.Add(customer);
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.QueueSlot, _queue.Count - 1));
            Happened?.Invoke(customer, CustomerMoment.BackToCounter);
        }

        /// <summary>Çamaşırı makineye atan bir yer bulup oturur, bitmeye yakın makinesine döner.</summary>
        private void TickWash(Customer customer, float deltaTime)
        {
            var habits = _settings.Habits;
            if (habits.LoadSeconds <= 0f || habits.ChairShare + habits.FloorShare <= 0f)
            {
                return;
            }

            customer.Worked += customer.AtTarget && customer.Target.Kind == CustomerTargetKind.Machine ? deltaTime : 0f;
            if (!customer.RestDecided && customer.Worked >= habits.LoadSeconds)
            {
                customer.RestDecided = true;
                if (customer.Timer < habits.UnloadSeconds * 2f)
                {
                    return;
                }

                var roll = _random.NextDouble();
                if (roll < habits.ChairShare && _chairs.FreeCount > habits.SparedChairs)
                {
                    customer.ChairSlot = _chairs.Reserve(customer.Id);
                    SetTarget(customer, new CustomerTarget(CustomerTargetKind.WaitingChair, customer.ChairSlot));
                }
                else
                {
                    customer.OnFloor = roll >= habits.ChairShare && roll < habits.ChairShare + habits.FloorShare;
                }
            }
            else if (customer.Timer <= habits.UnloadSeconds && (customer.OnFloor || customer.ChairSlot >= 0))
            {
                customer.OnFloor = false;
                _chairs.Release(customer.ChairSlot);
                customer.ChairSlot = -1;
                SetTarget(customer, new CustomerTarget(CustomerTargetKind.Machine, customer.MachineSlot));
            }
        }

        /// <summary>
        /// Reddedildi. Sıradan müşteri çıkar. Israrcı (docs/11): <see cref="CustomerTypeSpec.InsistChance"/> olasılıkla
        /// bir kez daha ısrar eder (tezgahta kalır, yeniden reddedilmeli); ikinci retten sonra perdeye yürüyüp oyalanır.
        /// </summary>
        private void Refuse(Customer customer)
        {
            if (!customer.Type.IsTrespasser)
            {
                Leave(customer, CustomerLeaveReason.Refused);
                return;
            }

            if (!customer.Insisted)
            {
                customer.Insisted = true;
                if (_random.NextDouble() < customer.Type.InsistChance)
                {
                    _frontWait = 0f;
                    return;
                }

                Leave(customer, CustomerLeaveReason.Refused);
                return;
            }

            RemoveFromQueue(customer);
            customer.State = CustomerState.Lingering;
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.Curtain, 0));
        }

        /// <summary>Alarm (#164): gazinoda oyun durdu; masadaki müşterinin süresi ve mutluluğu işlemez.</summary>
        public bool CasinoPaused { get; set; }

        /// <summary>Alarm (#164): masada oturan herkesin mutluluğu düşer (boşuna basılan zil).</summary>
        public void LowerCasinoMood(float amount)
        {
            foreach (var customer in _customers)
            {
                if (AtTable(customer))
                {
                    customer.Mood = Math.Max(0f, customer.Mood - Math.Max(0f, amount));
                }
            }
        }

        /// <summary>Mekandaki herkesin keyfi düşer (ör. elektrik yok); gidenlere dokunmaz.</summary>
        public void LowerEveryonesMood(float amount)
        {
            foreach (var customer in _customers)
            {
                if (customer.State != CustomerState.Leaving && customer.State != CustomerState.Gone)
                {
                    customer.Mood = Math.Max(0f, customer.Mood - Math.Max(0f, amount));
                }
            }
        }

        /// <summary>Müşterinin keyfini artırır (ör. onunla konuşuldu); en fazla 100.</summary>
        public void Cheer(int customerId, float amount)
        {
            var customer = Find(customerId);
            if (customer != null)
            {
                customer.Mood = Math.Min(100f, customer.Mood + Math.Max(0f, amount));
            }
        }

        /// <summary>Müşterinin keyfini azaltır (ör. tezgahta bekletildi); 0'a inerse sabrı biter ve çıkar.</summary>
        public void Annoy(int customerId, float amount)
        {
            var customer = Find(customerId);
            if (customer != null)
            {
                customer.Mood = Math.Max(0f, customer.Mood - Math.Max(0f, amount));
            }
        }

        /// <summary>Gazinoda, yerinde: masada ya da barda.</summary>
        private static bool AtTable(Customer customer) =>
            customer.State == CustomerState.AtDestination && (customer.SeatSlot >= 0 || customer.StoolSlot >= 0);

        public Customer Get(int customerId) => Find(customerId);

        /// <summary>Müşteri sıradan ya da makineden ayrılır, tezgahın yanında bekler (<see cref="InspectionTour"/>).</summary>
        internal void BeginInspection(Customer customer)
        {
            RemoveFromQueue(customer);
            ReleaseSlots(customer);
            customer.State = CustomerState.Inspecting;
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.CounterSide, 0));
        }

        internal void SendInspector(Customer customer, CustomerTarget target)
        {
            if (customer.State == CustomerState.Inspecting)
            {
                SetTarget(customer, target);
            }
        }

        internal void EndInspection(Customer customer)
        {
            if (customer.State == CustomerState.Inspecting)
            {
                Leave(customer, CustomerLeaveReason.Inspected);
            }
        }

        /// <summary>Kavga: sersem müşteri kapıdan dışarı atıldı. Sokağa yürüyüp gider.</summary>
        public bool ThrowOut(int customerId) => ForceLeave(customerId, CustomerLeaveReason.ThrownOut);

        /// <summary>
        /// Kavga: müşteri dövüldü. Israrcı aldırmaz, geri gelir (docs/13 video 0:26); sıradan müşteri küsüp çıkar (öneri).
        /// </summary>
        public bool ReportAssaulted(int customerId)
        {
            var customer = Find(customerId);
            if (customer == null || customer.Type.IsTrespasser)
            {
                return false;
            }

            return ForceLeave(customerId, CustomerLeaveReason.Assaulted);
        }

        /// <summary>Hile suçlaması (docs/11): masum kırılıp çıkar, yakalanan hileci kalkıp gider (öneri).</summary>
        public bool LeaveAccused(int customerId, bool caught) =>
            ForceLeave(customerId, caught ? CustomerLeaveReason.CaughtCheating : CustomerLeaveReason.Accused);

        private bool ForceLeave(int customerId, CustomerLeaveReason reason)
        {
            var customer = Find(customerId);
            if (customer == null || customer.State == CustomerState.Leaving || customer.State == CustomerState.Gone)
            {
                return false;
            }

            Leave(customer, reason);
            return true;
        }

        private void Arrive(string typeId)
        {
            if (!_types.TryGetValue(typeId, out var type))
            {
                return;
            }

            var customer = new Customer(_nextId++, type) { State = CustomerState.InQueue };
            var bonus = BaseMoodBonus != null ? BaseMoodBonus() : 0f;
            if (bonus > 0f)
            {
                customer.Mood = Math.Min(100f, customer.Mood + bonus);
            }

            _customers.Add(customer);
            _queue.Add(customer);
            customer.Target = new CustomerTarget(CustomerTargetKind.QueueSlot, _queue.Count - 1);
            Publish(new CustomerArrived(customer.Id, type.Id));
            Spawned?.Invoke(customer);
        }

        private void TickCustomer(Customer customer, float deltaTime)
        {
            switch (customer.State)
            {
                case CustomerState.InQueue:
                    customer.Mood = Math.Max(0f, customer.Mood - customer.Type.WaitMoodLossPer10s * deltaTime / 10f);
                    if (customer.Mood <= 0f)
                    {
                        Leave(customer, CustomerLeaveReason.Impatient);
                    }

                    break;
                case CustomerState.Lingering:
                    customer.Mood = Math.Max(0f, customer.Mood - customer.Type.WaitMoodLossPer10s * deltaTime / 10f);
                    if (customer.Mood <= 0f)
                    {
                        Leave(customer, CustomerLeaveReason.Impatient);
                    }

                    break;
                case CustomerState.WaitingForMachine:
                    customer.Mood = Math.Max(0f, customer.Mood -
                        customer.Type.WaitMoodLossPer10s * _settings.Habits.SeatedWaitMoodFactor * deltaTime / 10f);
                    if (customer.Mood <= 0f)
                    {
                        Leave(customer, CustomerLeaveReason.Impatient);
                    }

                    break;
                case CustomerState.Exploring:
                    if (!customer.AtTarget)
                    {
                        break;
                    }

                    customer.Timer -= deltaTime;
                    if (customer.Timer <= 0f)
                    {
                        EndExploring(customer);
                    }

                    break;
                case CustomerState.AtDestination:
                    if (CasinoPaused && AtTable(customer))
                    {
                        break;
                    }

                    customer.Timer -= deltaTime;
                    if (customer.MachineSlot >= 0)
                    {
                        TickWash(customer, deltaTime);
                    }

                    if (customer.Type.TableMoodLossPer10s > 0f)
                    {
                        customer.Mood = Math.Max(0f, customer.Mood - customer.Type.TableMoodLossPer10s * deltaTime / 10f);
                        if (customer.Mood <= 0f)
                        {
                            Leave(customer, CustomerLeaveReason.Impatient);
                            break;
                        }
                    }

                    if (customer.Timer <= 0f)
                    {
                        Leave(customer, CustomerLeaveReason.Served);
                    }

                    break;
            }
        }

        private void TickFront(float deltaTime, bool selfService)
        {
            var front = WaitingCustomer;
            if (front == null)
            {
                _frontWait = 0f;
                return;
            }

            if (!selfService)
            {
                _frontWait = 0f;
                return;
            }

            _frontWait += deltaTime;
            if (_frontWait >= _settings.SelfServeDelaySeconds && Route(front.Id, front.Type.Destination, true))
            {
                _frontWait = 0f;
            }
        }

        private void Leave(Customer customer, CustomerLeaveReason reason)
        {
            RemoveFromQueue(customer);
            ReleaseSlots(customer);
            customer.State = CustomerState.Leaving;
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.Exit, 0));
            Publish(new CustomerLeft(customer.Id, customer.Type.Id, reason, customer.Mood));
            if (reason == CustomerLeaveReason.Misrouted || reason == CustomerLeaveReason.Impatient)
            {
                Happened?.Invoke(customer, reason == CustomerLeaveReason.Misrouted ? CustomerMoment.Offended : CustomerMoment.GaveUp);
            }
        }

        private void Remove(Customer customer)
        {
            RemoveFromQueue(customer);
            ReleaseSlots(customer);
            customer.State = CustomerState.Gone;
            if (_customers.Remove(customer))
            {
                Despawned?.Invoke(customer);
            }
        }

        private void ReleaseSlots(Customer customer)
        {
            _waiters.Remove(customer);
            _machines.Release(customer.MachineSlot);
            _seats.Release(customer.SeatSlot);
            _chairs.Release(customer.ChairSlot);
            _stools.Release(customer.StoolSlot);
            customer.MachineSlot = customer.SeatSlot = customer.ChairSlot = customer.StoolSlot = -1;
            customer.OnFloor = false;
        }

        private void RemoveFromQueue(Customer customer)
        {
            var index = _queue.IndexOf(customer);
            if (index < 0)
            {
                return;
            }

            _queue.RemoveAt(index);
            if (index == 0)
            {
                _frontWait = 0f;
            }

            // Arkadakiler bir yer öne geçer.
            for (var i = index; i < _queue.Count; i++)
            {
                SetTarget(_queue[i], new CustomerTarget(CustomerTargetKind.QueueSlot, i));
            }
        }

        private static void SetTarget(Customer customer, CustomerTarget target)
        {
            if (customer.Target.Equals(target))
            {
                return;
            }

            customer.Target = target;
            customer.AtTarget = false;
        }

        private float NextServiceSeconds(CustomerTypeSpec type) =>
            type.ServiceSecondsMin + (float)_random.NextDouble() * (type.ServiceSecondsMax - type.ServiceSecondsMin);

        /// <summary>
        /// Host: barmen müşteriye içki verdi (<see cref="DrinkServed"/>). Mutluluk artar (en fazla 100), oynama süresi
        /// hizmet süresinin <paramref name="playTimeBonus"/> oranı kadar uzar; müşteri henüz masaya varmadıysa varınca eklenir.
        /// Çıkan ya da gitmiş müşteride bir şey olmaz.
        /// </summary>
        public bool ApplyDrink(int customerId, float moodGain, float playTimeBonus)
        {
            var customer = Find(customerId);
            if (customer == null || customer.State == CustomerState.Leaving || customer.State == CustomerState.Gone)
            {
                return false;
            }

            customer.Drinks++;
            customer.Mood = Math.Min(100f, customer.Mood + Math.Max(0f, moodGain));
            var bonus = Math.Max(0f, playTimeBonus);
            if (customer.State == CustomerState.AtDestination)
            {
                customer.Timer += customer.ServiceSeconds * bonus;
            }
            else
            {
                customer.PendingPlayBonus += bonus;
            }

            return true;
        }

        private Customer Find(int id)
        {
            foreach (var customer in _customers)
            {
                if (customer.Id == id)
                {
                    return customer;
                }
            }

            return null;
        }

        private void Publish<T>(T gameEvent) where T : struct, IGameEvent => _bus.Publish(gameEvent);
    }
}
