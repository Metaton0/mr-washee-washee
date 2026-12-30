using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Alarm
{
    /// <summary>Alarmın evresi. Sayılar ağdan gider, değiştirilmez.</summary>
    public enum AlarmPhase : byte
    {
        /// <summary>Gazino açık.</summary>
        Idle = 0,

        /// <summary>Zil çaldı, geri sayım.</summary>
        Countdown = 1,

        /// <summary>Süre doldu, polis içeride ya da yolda.</summary>
        Inspection = 2,
    }

    /// <summary>
    /// Gizli zil ve gazinoyu saklama (#164, öneri; docs/04 "Alarm"). Düz C#, yalnızca host. Zil geri sayımı başlatır; saklanacak
    /// şeyler (<c>spot</c>) tek tek örtülür. Polis bakarken açıkta olan her şey şüphe yazar, hiçbir şey bulamazsa şüphe düşer.
    /// Polis yokken basılan zil boşunadır: masadakilerin keyfi kaçar.
    /// <para>Gizli geçit (dönen dolap) ilk duraktır: zil çalmış ve dolap kapalıysa polis yalnızca bir raf görür, odayı bulamaz.
    /// Örtüler, oda bulunduysa ya da dolap açıkken gerekir (öneri, oyun testi).</para>
    /// </summary>
    public sealed class AlarmLogic : IDisposable
    {
        private readonly EventBus _bus;
        private readonly AlarmRules _rules;
        private readonly bool[] _hidden;
        private readonly bool[] _present;
        private readonly List<int> _route = new List<int>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly int _gate;
        private bool _dayRunning;
        private float _cooldown;
        private int _exposed;
        private int _looked;

        /// <param name="gate">Gazinoyu saklayan geçidin sırası (dönen dolap); yoksa -1.</param>
        public AlarmLogic(EventBus bus, AlarmRules rules, int spotCount, int gate = -1)
        {
            _gate = gate >= 0 && gate < spotCount ? gate : -1;
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _hidden = new bool[Math.Max(0, spotCount)];
            _present = new bool[_hidden.Length];
            for (var i = 0; i < _present.Length; i++)
            {
                _present[i] = true;
            }

            _subscriptions.Add(_bus.Subscribe<DayStarted>(_ => _dayRunning = true));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(_ => EndDay()));
        }

        public AlarmRules Rules => _rules;

        public AlarmPhase Phase { get; private set; }

        public bool Ringing => Phase != AlarmPhase.Idle;

        /// <summary>Geri sayımdan kalan (sn).</summary>
        public float TimeLeft { get; private set; }

        /// <summary>Polis istedi ve henüz gazinodan çıkmadı.</summary>
        public bool Inspecting { get; private set; }

        /// <summary>Polis gizli odayı bu turda buldu mu: dolap açıktı ya da müzik kesilmediği için arkasını duydu.</summary>
        public bool RoomFound { get; private set; }

        /// <summary>Polis dolaba baktı, raf sandı ve arkaya geçmedi.</summary>
        public bool StayedOutside => Inspecting && _gate >= 0 && _looked > 0 && !RoomFound && _route.Count > 0 && _route[0] == _gate;

        public int SpotCount => _hidden.Length;

        /// <summary>Polisin gezeceği duraklar (yerinde olan şeyler), sırayla.</summary>
        public IReadOnlyList<int> Route => _route;

        public bool CanRing => _dayRunning && !Ringing && _cooldown <= 0f;

        public bool IsHidden(int spot) => _hidden[spot];

        /// <summary>Alarmda örtülmesi beklenen şey mi. Dolap kapalı ve oda bulunmamışsa içeride örtülecek bir şey yoktur.</summary>
        public bool NeedsHiding(int spot) => Ringing && _present[spot] && !_hidden[spot] && (spot == _gate || RoomVisible);

        private bool RoomVisible => _gate < 0 || RoomFound || !_hidden[_gate];

        /// <summary>Bu durak gizli geçit mi.</summary>
        public bool IsGate(int stop) => stop >= 0 && stop < _route.Count && _route[stop] == _gate;

        /// <summary>Zile basıldı.</summary>
        public bool Ring(int players)
        {
            if (!CanRing)
            {
                return false;
            }

            Phase = AlarmPhase.Countdown;
            TimeLeft = _rules.SecondsFor(players);
            Uncover();
            _bus.Publish(new AlarmStarted(TimeLeft));
            return true;
        }

        /// <summary>Oyuncu bir şeyi sakladı.</summary>
        public bool Hide(int spot)
        {
            if (!NeedsHiding(spot))
            {
                return false;
            }

            _hidden[spot] = true;
            return true;
        }

        /// <summary>Durumu başka sistemden okunan şey (dönen dolap kapalı mı).</summary>
        public void SetHidden(int spot, bool hidden) => _hidden[spot] = hidden;

        /// <summary>Yerinde olmayan şey (kırılmış masa) saklanmaz, polis de bakmaz.</summary>
        public void SetPresent(int spot, bool present) => _present[spot] = present;

        public void Tick(float deltaTime)
        {
            if (Phase == AlarmPhase.Idle)
            {
                _cooldown = Math.Max(0f, _cooldown - deltaTime);
                return;
            }

            if (Phase != AlarmPhase.Countdown)
            {
                return;
            }

            TimeLeft = Math.Max(0f, TimeLeft - deltaTime);
            if (TimeLeft > 0f)
            {
                return;
            }

            if (Inspecting)
            {
                Phase = AlarmPhase.Inspection;
            }
            else
            {
                End(AlarmResult.FalseAlarm, _rules.FalseAlarmMoodLoss);
            }
        }

        /// <summary>Polis arkaya bakmak istedi: durakları belirler.</summary>
        public void BeginInspection()
        {
            Inspecting = true;
            RoomFound = false;
            _exposed = 0;
            _looked = 0;
            _route.Clear();
            for (var i = 0; i < _present.Length; i++)
            {
                if (_present[i])
                {
                    _route.Add(i);
                }
            }
        }

        /// <summary>Zil çalıyorsa geri sayımın sonunda, çalmıyorsa sabrı bitince yürür.</summary>
        public bool MayEnter(float waited) => Ringing ? Phase == AlarmPhase.Inspection : waited >= _rules.PatienceSeconds;

        /// <returns>Açıkta mıydı.</returns>
        public bool Look(int stop)
        {
            _looked++;
            if (IsGate(stop))
            {
                RoomFound = !_hidden[_gate] || !Ringing;
                if (!RoomFound)
                {
                    _route.RemoveRange(stop + 1, _route.Count - stop - 1); // Bir raf gördü, arkasını aramaz.
                }
            }

            if (stop < 0 || stop >= _route.Count || _hidden[_route[stop]])
            {
                return false;
            }

            _exposed++;
            _bus.Publish(new SuspicionIncident(SuspicionIncidentKind.InspectionExposed));
            return true;
        }

        /// <returns>Hiçbir şey bulamadı mı.</returns>
        public bool Verdict()
        {
            var clean = _exposed == 0 && _looked > 0;
            if (clean)
            {
                _bus.Publish(new SuspicionIncident(SuspicionIncidentKind.InspectionClean));
            }

            return clean;
        }

        public void FinishInspection()
        {
            Inspecting = false;
            RoomFound = false;
            End(_exposed > 0 ? AlarmResult.Caught : AlarmResult.Clean, 0f);
        }

        /// <summary>Polis turu bitiremeden gitti.</summary>
        public void CancelInspection()
        {
            Inspecting = false;
            RoomFound = false;
            End(AlarmResult.Cancelled, 0f);
        }

        public void Dispose()
        {
            foreach (var s in _subscriptions)
            {
                s.Dispose();
            }

            _subscriptions.Clear();
        }

        /// <summary>Örtüler kalkar; dolabın durumu kendinden okunduğu için kalır.</summary>
        private void Uncover()
        {
            for (var i = 0; i < _hidden.Length; i++)
            {
                _hidden[i] &= i == _gate;
            }
        }

        private void EndDay()
        {
            _dayRunning = false;
            Inspecting = false;
            RoomFound = false;
            End(AlarmResult.Cancelled, 0f);
            _cooldown = 0f;
        }

        private void End(AlarmResult result, float moodLoss)
        {
            if (!Ringing)
            {
                return;
            }

            Phase = AlarmPhase.Idle;
            TimeLeft = 0f;
            _cooldown = _rules.CooldownSeconds;
            Uncover();
            _bus.Publish(new AlarmEnded(result, _exposed, moodLoss));
            _exposed = 0;
        }
    }
}
