using System;
using System.Collections.Generic;

namespace MrWashee.Balance
{
    /// <summary>
    /// Demonun 5 gününü host tarafındaki kurallarla saniye saniye oynatan basit, tohumlu simülasyon (düz C#,
    /// Unity'siz). Gerçek sistemleri çalıştırmaz; aynı sayılarla aynı kuralları (docs/10, docs/04 ve kodda
    /// uygulanmış hali) taklit eder. Oyuncuların ne kadar iyi oynadığı <see cref="PlayStyle"/>'dan gelir.
    /// Amaç sayıların aralığını görmek: kesin para tahmini değil.
    /// </summary>
    public sealed class DemoSimulator
    {
        private enum Kind
        {
            Laundry,
            Regular,
            Persistent,
            Cop,
            Basket,
        }

        private enum State
        {
            Queue,
            WaitMachine,
            WaitSeat,
            AtMachine,
            Seated,
            Gone,
        }

        private sealed class Customer
        {
            public Kind Kind;
            public State State;
            public float Mood;
            public float Timer;
            public float BasePlay;
            public int Drinks;
            public bool Cheater;
            public float CatchAt = -1f;
            public bool CopKnowsPassword;
            public bool CopSpotted;
            public bool AdmittedPersistent;
            public int Table = -1;
            public int Machine = -1;
            public readonly HashSet<int> CountedLoads = new HashSet<int>();
        }

        private enum MachineState
        {
            Idle,
            Wash,
            Launder,
            Broken,
        }

        private sealed class Machine
        {
            public MachineState State;
            public float Remaining;
            public float RepairIn = -1f;
            public int Amount;
            public int LoadId;
            public Customer Customer;
        }

        private readonly BalanceParams _p;
        private readonly SimScenario _s;
        private readonly PlayStyle _st;
        private readonly Random _r;
        private readonly RunResult _result = new RunResult();

        private int _clean;
        private int _dirty;
        private float _susp;
        private float _excess;
        private bool _bribing;
        private int _pendingBribe;
        private int _tables;
        private bool _cctv;
        private Machine[] _machines;
        private int _nextLoadId;
        private bool _raided;
        private int _peakSeated;

        // Gün içi
        private DayResult _d;
        private int _day;
        private float _reliefToday;
        private int _repairBill;

        private DemoSimulator(BalanceParams p, SimScenario s, int seed)
        {
            _p = p ?? throw new ArgumentNullException(nameof(p));
            _s = s ?? throw new ArgumentNullException(nameof(s));
            _st = s.Style ?? throw new ArgumentNullException(nameof(s.Style));
            _r = new Random(seed);
        }

        public static RunResult Run(BalanceParams p, SimScenario s, int seed) => new DemoSimulator(p, s, seed).RunAll();

        private int Players => Math.Max(1, Math.Min(5, _s.Players));
        private float Flow => BalanceParams.ForPlayers(_p.FlowByPlayers, Players);
        private float Incident => BalanceParams.ForPlayers(_p.IncidentByPlayers, Players);
        private float Extortion => BalanceParams.ForPlayers(_p.ExtortionByPlayers, Players);

        private RunResult RunAll()
        {
            _clean = _p.StartingCleanMoney;
            _tables = _p.StartingTables;
            _machines = new Machine[_p.MachineCount];
            for (var i = 0; i < _machines.Length; i++)
            {
                _machines[i] = new Machine();
            }

            for (var day = 1; day <= _p.DemoDays; day++)
            {
                _day = day;
                _d = new DayResult { Day = day };
                StartDay();
                if (_raided)
                {
                    _result.Raided = true;
                    _result.RaidDay = day;
                    _d.CleanEnd = _clean;
                    _d.DirtyEnd = _dirty;
                    _d.SuspicionEnd = _susp;
                    _d.ExcessEnd = _excess;
                    _result.Days.Add(_d);
                    break;
                }

                SimulateDay();
                EndDay();
                _result.Days.Add(_d);
            }

            return _result;
        }

        // ---------------- Roller ----------------

        private bool Has(SimRole role) => _s.HasRole(role);

        private int EmptyRolesBartenderCovers()
        {
            if (!Has(SimRole.Bartender))
            {
                return 0;
            }

            var empty = 0;
            for (var i = 0; i < 4; i++)
            {
                if (!Has((SimRole)i))
                {
                    empty++;
                }
            }

            return empty;
        }

        /// <summary>
        /// Rolün işinin ne kadar verimli yapıldığı (0: kimse yapamıyor, 1: rolün sahibi). Barmen boş rolleri
        /// <see cref="BalanceParams.StandInSlowdown"/> kat yavaş yapar ve dikkatini bu işler arasında böler.
        /// </summary>
        private float Eff(SimRole role)
        {
            var covered = EmptyRolesBartenderCovers();
            if (Has(role))
            {
                return role == SimRole.Bartender ? 1f / (1 + covered) : 1f;
            }

            if (role != SimRole.Bartender && Has(SimRole.Bartender))
            {
                return 1f / (1 + covered) / Math.Max(1f, _p.StandInSlowdown);
            }

            return 0f;
        }

        /// <summary>Olasılığa dayalı becerinin, dikkat bölününce ne kadar düştüğü.</summary>
        private static float ProbScale(float eff) => eff >= 1f ? 1f : eff <= 0f ? 0f : 0.5f + 0.5f * eff;

        // ---------------- Para ve şüphe ----------------

        private int Extract(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            var fromDirty = Math.Min(amount, _dirty);
            var fromClean = Math.Min(amount - fromDirty, _clean);
            _dirty -= fromDirty;
            _clean -= fromClean;
            return fromDirty + fromClean;
        }

        private void Suspicion(float delta)
        {
            if (delta > 0f)
            {
                var room = 100f - _susp;
                var toBar = Math.Min(delta, room);
                _susp += toBar;
                _excess += delta - toBar;
            }
            else if (delta < 0f)
            {
                var amount = -delta;
                var fromExcess = Math.Min(amount, _excess);
                _excess -= fromExcess;
                _susp = Math.Max(0f, _susp - (amount - fromExcess));
            }

            if (_susp >= 100f)
            {
                _bribing = true;
            }

            _d.SuspicionPeak = Math.Max(_d.SuspicionPeak, _susp + _excess);
        }

        private int Level(float value)
        {
            if (value >= 100f)
            {
                return 4;
            }

            if (value >= _p.HotFrom)
            {
                return 3;
            }

            if (value >= _p.TailedFrom)
            {
                return 2;
            }

            return value >= _p.WatchedFrom ? 1 : 0;
        }

        // ---------------- Gün başı / sonu ----------------

        private void StartDay()
        {
            _reliefToday = 0f;
            _repairBill = 0;
            if (_day == 1)
            {
                for (var i = 0; i < _machines.Length; i++)
                {
                    _machines[i].State = i < _p.BrokenOnFirstDay ? MachineState.Broken : MachineState.Idle;
                    _machines[i].RepairIn = -1f;
                }
            }
            else
            {
                Suspicion(-_p.NightlyDecay);
            }

            // Bozuk makineler: tamir edecek biri varsa gün başında tamire başlanır.
            foreach (var m in _machines)
            {
                if (m.State == MachineState.Broken)
                {
                    ScheduleRepair(m);
                }
            }

            var amount = _pendingBribe;
            _pendingBribe = 0;
            if (amount > 0)
            {
                if (_clean + _dirty < amount)
                {
                    _raided = true;
                    return;
                }

                _d.BribePaid = Extract(amount);
                _result.BribeDays++;
            }
        }

        private void EndDay()
        {
            // Dönen aklama yükleri o an biter (docs/10).
            foreach (var m in _machines)
            {
                if (m.State == MachineState.Launder)
                {
                    _clean += m.Amount;
                    _d.Laundered += m.Amount;
                    m.State = MachineState.Idle;
                    m.Amount = 0;
                }
                else if (m.State == MachineState.Wash)
                {
                    m.State = MachineState.Idle;
                }
            }

            // Kasiyer (ya da barmen) yoksa kirli paranın bir kısmı kendiliğinden temize geçer.
            if (!Has(SimRole.Cashier) && !Has(SimRole.Bartender) && _dirty > 0)
            {
                var taken = _dirty;
                _dirty = 0;
                var clean = (int)Math.Round(taken * (double)_p.AutoLaunderShare, MidpointRounding.AwayFromZero);
                _clean += clean;
                _d.Laundered += clean;
                _d.LaunderLoss += taken - clean;
            }

            if (_d.CheatersUncaught > 0)
            {
                _d.UncaughtPenalty = Extract(_d.CheatersUncaught * _p.UncaughtCheaterPenalty);
            }

            if (_repairBill > 0)
            {
                _d.RepairBill = Extract(_repairBill);
            }

            // Geliştirme ekranı (yalnızca temiz para).
            _d.CleanBeforeUpgrades = _clean;
            _d.CctvAffordable = _day >= _p.CctvUnlockAfterDay && _clean >= _p.CctvPrice;
            if (_s.BuyCctv && !_cctv && _day >= _p.CctvUnlockAfterDay && _clean >= _p.CctvPrice)
            {
                _clean -= _p.CctvPrice;
                _d.UpgradesSpent += _p.CctvPrice;
                _cctv = true;
                _result.BoughtCctv = true;
                _result.CctvDay = _day;
            }

            // 3. masa: masalar o gün dolduysa (oturacak yer kalmadıysa) alınır.
            var seatsFull = _peakSeated >= _tables * _p.SeatsPerTable;
            if (_s.BuyTable3 && seatsFull && _tables < _p.MaxTables && _day >= _p.Table3UnlockAfterDay && _clean >= _p.Table3Price)
            {
                _clean -= _p.Table3Price;
                _d.UpgradesSpent += _p.Table3Price;
                _tables++;
                _result.BoughtTable3 = true;
                _result.Table3Day = _day;
            }

            // Rüşvet dönemi (#19): bar doluysa başlar; fazla 0 ve şüphe eşiğin altındaysa biter.
            if (_susp >= 100f)
            {
                _bribing = true;
            }
            else if (_bribing && _excess <= 0f && _susp < _p.BribeEndsBelow)
            {
                _bribing = false;
            }

            var next = _day + 1;
            _pendingBribe = _bribing && next >= _p.CopFirstDay && next <= _p.DemoDays
                ? (int)Math.Round(_p.BribeBase * (double)Extortion + _p.BribePerExcess * (double)_excess,
                    MidpointRounding.AwayFromZero)
                : 0;

            _d.CleanEnd = _clean;
            _d.DirtyEnd = _dirty;
            _d.SuspicionEnd = _susp;
            _d.ExcessEnd = _excess;
        }

        // ---------------- Gün ----------------

        private readonly List<Customer> _customers = new List<Customer>();
        private readonly List<Customer> _queue = new List<Customer>();
        private readonly List<Customer> _waitMachine = new List<Customer>();
        private readonly List<Customer> _waitSeat = new List<Customer>();
        private readonly List<Customer> _drinkOrders = new List<Customer>();
        private readonly List<KeyValuePair<float, Kind>> _arrivals = new List<KeyValuePair<float, Kind>>();
        private readonly List<bool> _copPasswords = new List<bool>();

        private float Uniform(float min, float max) => min + (float)_r.NextDouble() * (max - min);

        private bool Roll(float chance) => _r.NextDouble() < chance;

        private static int Scaled(int count, float flow) =>
            count <= 0 ? 0 : Math.Max(1, (int)Math.Round(count * Math.Max(0f, flow), MidpointRounding.AwayFromZero));

        private void PlanArrivals()
        {
            _arrivals.Clear();
            _copPasswords.Clear();
            var open = _p.OpenSeconds;
            var first = _p.FirstArrivalSeconds;
            var last = open * _p.LastArrivalFraction;
            void Add(Kind kind, int n)
            {
                for (var i = 0; i < n; i++)
                {
                    _arrivals.Add(new KeyValuePair<float, Kind>(Uniform(first, last), kind));
                }
            }

            Add(Kind.Laundry, Scaled(BalanceParams.ForDay(_p.LaundryPerDay, _day), Flow));
            Add(Kind.Regular, Scaled(BalanceParams.ForDay(_p.RegularsPerDay, _day), Flow));
            Add(Kind.Persistent, Scaled(BalanceParams.ForDay(_p.PersistentPerDay, _day), Flow));

            // Sivil polis: gün başındaki şüphe durumuna göre (#19 CopPlanner).
            var cops = 0;
            if (_day >= _p.CopFirstDay)
            {
                var level = Level(_susp);
                var table = _p.CopsPerLevel[level];
                cops = table == 0 ? 0 : Math.Max(1, (int)Math.Round(table * Incident, MidpointRounding.AwayFromZero));
                if (_day == _p.CopFirstDay)
                {
                    cops = Math.Max(1, cops);
                }

                for (var i = 0; i < cops; i++)
                {
                    var t = cops == 1
                        ? open * _p.CopWindowStart
                        : open * (_p.CopWindowStart + (_p.CopWindowEnd - _p.CopWindowStart) * i / (cops - 1));
                    _arrivals.Add(new KeyValuePair<float, Kind>(t, Kind.Cop));
                    var scripted = _day == _p.CopFirstDay && i == 0;
                    _copPasswords.Add(!scripted && level >= 3 && Roll(_p.CopPasswordChanceWhenHot));
                }
            }

            _d.Cops = cops;

            if (_day == _p.BasketDay)
            {
                _arrivals.Add(new KeyValuePair<float, Kind>(_p.BasketArrivalSeconds, Kind.Basket));
                if (Roll(_p.ExtraBasketChance))
                {
                    _arrivals.Add(new KeyValuePair<float, Kind>(_p.BasketArrivalSeconds + _p.ExtraBasketDelaySeconds, Kind.Basket));
                }
            }

            _arrivals.Sort((a, b) => a.Key.CompareTo(b.Key));
        }

        private void SimulateDay()
        {
            _peakSeated = 0;
            _customers.Clear();
            _queue.Clear();
            _waitMachine.Clear();
            _waitSeat.Clear();
            _drinkOrders.Clear();
            PlanArrivals();

            var gateEff = Eff(SimRole.Laundromat);
            var barEff = Eff(SimRole.Bartender);
            var spotEff = Eff(SimRole.CheatSpotter);
            var cashEff = Math.Max(Eff(SimRole.Cashier), 0f);

            // Masa başında durabilecek oyuncu kapasitesi.
            var attendCapacity = 0.8f * spotEff + 0.6f * Eff(SimRole.Brawler) + 0.3f * barEff + 0.2f * cashEff;

            var arrivalIndex = 0;
            var copIndex = 0;
            var gateBusy = 0f;
            Customer gateCustomer = null;
            var selfServeWait = 0f;
            var payoutTimer = 0f;
            var drinkBusy = 0f;
            var launderCooldown = 0f;
            var scriptedCheaterDone = false;
            var gangDone = _day != _p.GangDay;
            var open = _p.OpenSeconds;
            const float dt = 1f;
            var maxTime = open + 900f;

            // Günlük haksız suçlamalar.
            var falseAccusations = (int)Math.Floor(_st.FalseAccusationsPerDay);
            if (Roll(_st.FalseAccusationsPerDay - falseAccusations))
            {
                falseAccusations++;
            }

            for (var i = 0; i < falseAccusations; i++)
            {
                Suspicion(_p.FalseCheatAccusation);
            }

            for (var t = 0f; t < maxTime; t += dt)
            {
                // Varışlar
                while (arrivalIndex < _arrivals.Count && _arrivals[arrivalIndex].Key <= t)
                {
                    var kind = _arrivals[arrivalIndex].Value;
                    var c = new Customer
                    {
                        Kind = kind,
                        State = State.Queue,
                        Mood = kind == Kind.Cop ? _p.CopBaseMood : _p.RegularBaseMood,
                    };
                    if (kind == Kind.Cop)
                    {
                        c.CopKnowsPassword = copIndex < _copPasswords.Count && _copPasswords[copIndex];
                        copIndex++;
                    }

                    _customers.Add(c);
                    _queue.Add(c);
                    arrivalIndex++;
                }

                // Çete (3. gün)
                if (!gangDone && t >= _p.GangArrivalSeconds)
                {
                    gangDone = true;
                    gateBusy += ResolveGang();
                }

                // Tezgah
                if (gateEff > 0f)
                {
                    if (gateCustomer != null)
                    {
                        gateBusy -= dt;
                        if (gateBusy <= 0f)
                        {
                            _queue.Remove(gateCustomer);
                            if (gateCustomer.State == State.Queue)
                            {
                                Route(gateCustomer, operated: true, gateEff);
                            }

                            gateCustomer = null;
                        }
                    }
                    else if (gateBusy > 0f)
                    {
                        gateBusy -= dt;
                    }
                    else if (_queue.Count > 0)
                    {
                        gateCustomer = _queue[0];
                        gateBusy = _st.GateServeSeconds / gateEff;
                    }
                }
                else if (_queue.Count > 0)
                {
                    selfServeWait += dt;
                    if (selfServeWait >= _p.SelfServeDelaySeconds)
                    {
                        selfServeWait = 0f;
                        var front = _queue[0];
                        _queue.RemoveAt(0);
                        Route(front, operated: false, 0f);
                    }
                }

                // Bekleyenlerin mutluluğu düşer.
                var loss = _p.WaitMoodLossPer10s * dt / 10f;
                foreach (var c in _customers)
                {
                    if (c.State == State.Queue || c.State == State.WaitMachine || c.State == State.WaitSeat)
                    {
                        c.Mood -= c.Kind == Kind.Cop ? _p.CopWaitMoodLossPer10s * dt / 10f : loss;
                        if (c.Mood <= 0f && c != gateCustomer)
                        {
                            _queue.Remove(c);
                            _waitMachine.Remove(c);
                            _waitSeat.Remove(c);
                            c.State = State.Gone;
                            _d.CustomersLost++;
                        }
                    }
                }

                TickMachines(dt);
                AssignMachines();
                CopsWatchLaundering();

                // Koltuklar
                var seatCount = _tables * _p.SeatsPerTable;
                while (_waitSeat.Count > 0 && SeatedCount() < seatCount)
                {
                    var c = _waitSeat[0];
                    _waitSeat.RemoveAt(0);
                    Seat(c, spotEff, barEff, t, ref scriptedCheaterDone);
                }

                _peakSeated = Math.Max(_peakSeated, SeatedCount());

                // İçki servisi
                if (barEff > 0f)
                {
                    if (drinkBusy > 0f)
                    {
                        drinkBusy -= dt;
                    }
                    else
                    {
                        while (_drinkOrders.Count > 0)
                        {
                            var c = _drinkOrders[0];
                            _drinkOrders.RemoveAt(0);
                            if (c.State != State.Seated)
                            {
                                continue;
                            }

                            c.Drinks++;
                            _dirty += _p.DrinkPrice;
                            _d.Drinks += _p.DrinkPrice;
                            if (c.Drinks <= _p.MaxEffectiveDrinks)
                            {
                                c.Mood = Math.Min(100f, c.Mood + _p.DrinkMoodGain);
                                c.Timer += c.BasePlay * _p.DrinkPlayTimeBonus;
                            }

                            drinkBusy = _st.DrinkServiceSeconds / barEff;
                            break;
                        }
                    }
                }

                // Oturanlar
                foreach (var c in _customers)
                {
                    if (c.State != State.Seated)
                    {
                        continue;
                    }

                    if (c.Cheater && c.CatchAt >= 0f && t >= c.CatchAt)
                    {
                        _dirty += _p.CaughtCheaterBounty;
                        _d.Bounty += _p.CaughtCheaterBounty;
                        _d.CheatersCaught++;
                        c.State = State.Gone;
                        continue;
                    }

                    c.Timer -= dt;
                    if (c.Timer > 0f)
                    {
                        continue;
                    }

                    c.State = State.Gone;
                    _d.RegularsServed++;
                    if (c.Cheater)
                    {
                        _d.CheatersUncaught++;
                    }

                    if (c.Mood >= _p.TipMoodThreshold)
                    {
                        var tip = _r.Next(_p.TipMin, _p.TipMax + 1);
                        _dirty += tip;
                        _d.Tips += tip;
                    }

                    if (cashEff > 0f && Roll(_st.CashOutRate * ProbScale(cashEff)))
                    {
                        _dirty += _p.CashOutCommission;
                        _d.CashOut += _p.CashOutCommission;
                    }
                }

                // Masa geliri
                payoutTimer += dt;
                if (payoutTimer >= _p.PayoutIntervalSeconds)
                {
                    payoutTimer -= _p.PayoutIntervalSeconds;
                    var attended = Math.Min(1f, attendCapacity / Math.Max(1, _tables)) * _st.AttendSkill;
                    for (var table = 0; table < _tables; table++)
                    {
                        var seated = 0;
                        foreach (var c in _customers)
                        {
                            if (c.State == State.Seated && c.Table == table)
                            {
                                seated++;
                            }
                        }

                        if (seated == 0)
                        {
                            continue;
                        }

                        var isAttended = Roll(attended);
                        if (seated == 1 && !isAttended)
                        {
                            // Tek kalan başka masaya katılır; yoksa barda oyalanır ve daha az bırakır.
                            var company = CompanyTable(table);
                            if (company >= 0)
                            {
                                foreach (var c in _customers)
                                {
                                    if (c.State == State.Seated && c.Table == table)
                                    {
                                        c.Table = company;
                                    }
                                }
                            }
                            else
                            {
                                var bar = (int)Math.Round(_p.BarWaitIncome * _p.PayoutIntervalSeconds / Math.Max(1f, _p.BarWaitSeconds), MidpointRounding.AwayFromZero);
                                _dirty += bar;
                                _d.Drinks += bar;
                            }

                            continue;
                        }

                        var multiplier = isAttended ? 1f + _p.AttendedTableBonus : 1f;
                        var income = (int)Math.Round(seated * _p.TableIncomePerSeatPer10s * multiplier, MidpointRounding.AwayFromZero);
                        _dirty += income;
                        _d.TableIncome += income;
                    }
                }

                // Aklama
                launderCooldown -= dt;
                if (launderCooldown <= 0f)
                {
                    launderCooldown = TryLaunder(t >= open);
                }

                if (t >= open && arrivalIndex >= _arrivals.Count && AllGone())
                {
                    break;
                }
            }
        }

        private bool AllGone()
        {
            foreach (var c in _customers)
            {
                if (c.State != State.Gone)
                {
                    return false;
                }
            }

            return true;
        }

        private int SeatedCount()
        {
            var n = 0;
            foreach (var c in _customers)
            {
                if (c.State == State.Seated)
                {
                    n++;
                }
            }

            return n;
        }

        private float ResolveGang()
        {
            var harac = (int)Math.Round(_p.Harac * (double)Extortion, MidpointRounding.AwayFromZero);
            if (_s.Gang == GangChoice.Pay)
            {
                _d.GangTaken = Extract(harac);
                return 10f;
            }

            Suspicion(_p.MajorBrawl);
            _repairBill += (int)Math.Round(_st.GangBrawlRepairCost * Uniform(0.5f, 1.5f));
            var win = _st.FightWinChance * (Has(SimRole.Brawler) ? 1f : 0.7f);
            if (!Roll(win))
            {
                var take = (int)Math.Round(_p.FightLossTake * (double)Extortion, MidpointRounding.AwayFromZero);
                _d.GangTaken = Extract(take);
            }

            // Kavga sırasında tezgaha bakan yok.
            return 60f;
        }

        private void Route(Customer c, bool operated, float gateEff)
        {
            var ps = ProbScale(gateEff);
            switch (c.Kind)
            {
                case Kind.Laundry:
                    c.State = State.WaitMachine;
                    _waitMachine.Add(c);
                    break;
                case Kind.Regular:
                    c.State = State.WaitSeat;
                    _waitSeat.Add(c);
                    break;
                case Kind.Basket:
                    if (Roll(_p.BasketLaundryChance))
                    {
                        _clean += _p.BasketLaundryFee;
                        _d.LaundryIncome += _p.BasketLaundryFee;
                    }
                    else
                    {
                        var money = _r.Next(_p.BasketMoneyMin, _p.BasketMoneyMax + 1);
                        _dirty += money;
                        _d.BasketMoney += money;
                    }

                    c.State = State.Gone;
                    break;
                case Kind.Persistent:
                    if (!operated)
                    {
                        // Kapı kendi işler: ısrarcı bir süre sonra gider (+şüphe, docs/10).
                        if (Roll(_p.PersistentInsistChance))
                        {
                            Suspicion(_p.ThrownOut);
                        }

                        c.State = State.Gone;
                    }
                    else if (Roll(_st.GateAccuracy * ps))
                    {
                        if (Roll(_p.PersistentInsistChance))
                        {
                            Suspicion(_p.ThrownOut);
                            if (Has(SimRole.Brawler) || Eff(SimRole.Brawler) > 0f)
                            {
                                _repairBill += (int)Math.Round(_st.ThrowOutRepairCost * Uniform(0f, 2f));
                            }
                        }

                        c.State = State.Gone;
                    }
                    else
                    {
                        Suspicion(_p.UnauthorizedCasinoEntry);
                        c.AdmittedPersistent = true;
                        c.State = State.WaitSeat;
                        _waitSeat.Add(c);
                    }

                    break;
                case Kind.Cop:
                    if (!operated)
                    {
                        c.State = State.WaitMachine;
                        _waitMachine.Add(c);
                        break;
                    }

                    c.CopSpotted = Roll(_st.CopSpotRate * ps);
                    var mistake = !c.CopSpotted && (c.CopKnowsPassword || Roll((1f - _st.GateAccuracy) * 0.5f));
                    if (mistake)
                    {
                        Suspicion(_p.CopLedIntoCasino);
                        _d.CopsIntoCasino++;
                        c.State = State.Gone;
                    }
                    else if (c.CopSpotted && Roll(_st.RoughWithCopRate))
                    {
                        Suspicion(_p.CopThrownOut);
                        c.State = State.Gone;
                    }
                    else
                    {
                        c.State = State.WaitMachine;
                        _waitMachine.Add(c);
                    }

                    break;
            }
        }

        private void Seat(Customer c, float spotEff, float barEff, float t, ref bool scriptedCheaterDone)
        {
            // Kimse tek başına oynamaz: önce oyuncusu olan masa (CustomerFlow.PickSeat).
            c.Table = CompanyTable(-1);
            if (c.Table < 0)
            {
                c.Table = 0;
            }

            c.State = State.Seated;
            c.BasePlay = Uniform(_p.RegularPlayMin, _p.RegularPlayMax);
            c.Timer = c.BasePlay;

            if (!c.AdmittedPersistent)
            {
                if (_day == _p.ScriptedCheaterDay && !scriptedCheaterDone)
                {
                    scriptedCheaterDone = true;
                    c.Cheater = true;
                }
                else if (_day >= _p.FirstRandomCheatDay)
                {
                    var chance = _p.RandomCheatChance * Incident;
                    if (!Has(SimRole.CheatSpotter))
                    {
                        chance *= _p.EmptySpotterChanceMultiplier;
                    }

                    c.Cheater = Roll(chance);
                }
            }

            if (c.Cheater)
            {
                // Tespitçi yoksa herkes yakalayabilir ama daha az dikkatle.
                var catchChance = spotEff > 0f ? _st.CatchRate * ProbScale(spotEff) : _st.CatchRate * 0.5f;
                if (_cctv)
                {
                    catchChance = 1f - (1f - catchChance) * 0.5f;
                }

                if (Roll(catchChance))
                {
                    var delay = _st.CatchDelaySeconds / (spotEff > 0f ? Math.Max(0.25f, spotEff) : 0.5f);
                    c.CatchAt = t + Math.Min(delay, c.Timer * 0.9f);
                }
            }

            if (barEff > 0f && Roll(_st.DrinkRate * ProbScale(barEff)))
            {
                _drinkOrders.Add(c);
                if (Roll(0.5f))
                {
                    _drinkOrders.Add(c);
                }
            }
        }

        private int PlayersAt(int table)
        {
            var count = 0;
            foreach (var c in _customers)
            {
                if (c.State == State.Seated && c.Table == table)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Oturan biri ve boş koltuğu olan masa: önce tek kalanın yanı, sonra en kalabalık. Yoksa -1.</summary>
        private int CompanyTable(int except)
        {
            var best = -1;
            var bestScore = 0;
            for (var table = 0; table < _tables; table++)
            {
                var players = PlayersAt(table);
                if (table == except || players == 0 || players >= _p.SeatsPerTable)
                {
                    continue;
                }

                var score = players == 1 ? 100 : players;
                if (score > bestScore)
                {
                    best = table;
                    bestScore = score;
                }
            }

            return best;
        }

        // ---------------- Makineler ----------------

        private float RepairerEff() => Eff(SimRole.Laundromat);

        private void ScheduleRepair(Machine m)
        {
            var eff = RepairerEff();
            m.RepairIn = eff > 0f ? _st.RepairDelaySeconds + _p.RepairSeconds / eff : -1f;
        }

        private void TickMachines(float dt)
        {
            for (var i = 0; i < _machines.Length; i++)
            {
                var m = _machines[i];
                switch (m.State)
                {
                    case MachineState.Broken:
                        if (m.RepairIn >= 0f)
                        {
                            m.RepairIn -= dt;
                            if (m.RepairIn <= 0f)
                            {
                                m.State = MachineState.Idle;
                                m.RepairIn = -1f;
                            }
                        }

                        break;
                    case MachineState.Wash:
                        m.Remaining -= dt;
                        if (m.Remaining <= 0f)
                        {
                            var c = m.Customer;
                            m.Customer = null;
                            m.State = MachineState.Idle;
                            if (c != null)
                            {
                                c.State = State.Gone;
                                if (c.Kind == Kind.Cop)
                                {
                                    Suspicion(-_p.CopServedAsCustomer);
                                }
                                else
                                {
                                    var relief = Math.Min(_p.LaundryCustomerServed, Math.Max(0f, _p.LaundryCustomerDailyCap - _reliefToday));
                                    _reliefToday += relief;
                                    Suspicion(-relief);
                                }
                            }

                            BreakRoll(m);
                        }

                        break;
                    case MachineState.Launder:
                        m.Remaining -= dt;
                        if (m.Remaining <= 0f)
                        {
                            _clean += m.Amount;
                            _d.Laundered += m.Amount;
                            m.Amount = 0;
                            m.State = MachineState.Idle;
                            BreakRoll(m);
                        }

                        break;
                }
            }
        }

        private void BreakRoll(Machine m)
        {
            if (Roll(_p.BreakChancePerCycle))
            {
                m.State = MachineState.Broken;
                ScheduleRepair(m);
            }
        }

        private void AssignMachines()
        {
            while (_waitMachine.Count > 0)
            {
                Machine free = null;
                foreach (var m in _machines)
                {
                    if (m.State == MachineState.Idle)
                    {
                        free = m;
                        break;
                    }
                }

                if (free == null)
                {
                    return;
                }

                var c = _waitMachine[0];
                _waitMachine.RemoveAt(0);
                c.State = State.AtMachine;
                free.State = MachineState.Wash;
                free.Remaining = _p.WashCycleSeconds;
                free.Customer = c;

                // Ödeme makineye gönderilirken alınır (LaundromatMachines.StartWash).
                _clean += _p.LaundryFee;
                _d.LaundryIncome += _p.LaundryFee;
            }
        }

        private void CopsWatchLaundering()
        {
            foreach (var c in _customers)
            {
                if (c.Kind != Kind.Cop || c.State != State.AtMachine)
                {
                    continue;
                }

                foreach (var m in _machines)
                {
                    if (m.State == MachineState.Launder && c.CountedLoads.Add(m.LoadId))
                    {
                        Suspicion(_p.LaunderingNearCop);
                    }
                }
            }
        }

        private bool SpottedCopAtMachines()
        {
            foreach (var c in _customers)
            {
                if (c.Kind == Kind.Cop && c.CopSpotted && (c.State == State.AtMachine || c.State == State.WaitMachine))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Aklama kararı; bir sonraki karara kadar bekleme süresini döner.</summary>
        private float TryLaunder(bool closed)
        {
            var eff = Math.Max(Eff(SimRole.Cashier), 0f);
            if (eff <= 0f || _dirty <= 0)
            {
                return 5f;
            }

            if (_dirty < _st.LaunderMinDirty && !closed)
            {
                return 5f;
            }

            if (_st.PauseLaunderingNearCop && SpottedCopAtMachines())
            {
                return 5f;
            }

            var idle = 0;
            var active = 0;
            Machine free = null;
            foreach (var m in _machines)
            {
                if (m.State == MachineState.Idle)
                {
                    idle++;
                    free = free ?? m;
                }
                else if (m.State == MachineState.Launder)
                {
                    active++;
                }
            }

            if (free == null)
            {
                return 5f;
            }

            // Çamaşır müşterisi bekliyorsa son boş makineyi ona bırak (iyi oyuncu); kötü oyuncu umursamaz.
            if (_waitMachine.Count > 0 && idle <= 1 && _st.OverLaunderRate < 0.5f)
            {
                return 5f;
            }

            var over = active >= _p.SafeConcurrentLoads;
            if (over && !Roll(_st.OverLaunderRate))
            {
                return 10f;
            }

            var amount = Math.Min(_p.MaxLoadAmount, _dirty);
            _dirty -= amount;
            free.State = MachineState.Launder;
            free.Amount = amount;
            free.LoadId = ++_nextLoadId;
            var standIn = !Has(SimRole.Cashier);
            free.Remaining = _p.WashCycleSeconds * (standIn ? _p.StandInSlowdown : 1f);
            if (over)
            {
                Suspicion(_p.LaunderingOverThreshold);
                _d.OverThresholdLoads++;
            }

            return 5f / eff;
        }
    }
}
