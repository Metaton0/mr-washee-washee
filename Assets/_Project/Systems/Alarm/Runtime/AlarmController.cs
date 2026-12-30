using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using MrWashee.Venue;
using UnityEngine;

namespace MrWashee.Alarm
{
    /// <summary>
    /// Alarmı (<see cref="AlarmLogic"/>) sahneye ve ağa bağlar (#164). Kararı host verir; evre, kalan süre ve örtülenler
    /// <see cref="SyncVar{T}"/> ile herkese gider. Görünüş <see cref="AlarmView"/> ve <see cref="AlarmSpot"/>'ta.
    /// </summary>
    public sealed class AlarmController : NetworkBehaviour, IInspectionSite
    {
        [SerializeField] private AlarmConfig _config;
        [Tooltip("Saklanacak şeyler, polisin gezdiği sırayla (dolap ilk).")]
        [SerializeField] private AlarmSpot[] _spots = Array.Empty<AlarmSpot>();

        private readonly SyncVar<byte> _phase = new SyncVar<byte>(0);
        private readonly SyncVar<byte> _seconds = new SyncVar<byte>(0);
        private readonly SyncVar<int> _needs = new SyncVar<int>(0);
        private readonly SyncVar<int> _hidden = new SyncVar<int>(0);
        private readonly SyncVar<bool> _asked = new SyncVar<bool>(false);
        private Func<int> _players;

        public AlarmConfig Config => _config;

        public AlarmLogic Logic { get; private set; }

        public AlarmPhase Phase => (AlarmPhase)_phase.Value;

        public bool Ringing => Phase != AlarmPhase.Idle;

        /// <summary>Geri sayımdan kalan tam saniye.</summary>
        public int SecondsLeft => _seconds.Value;

        /// <summary>Polis arkaya bakmak istedi, zil henüz çalmadı: ördek dikkat çeker (öğretir).</summary>
        public bool BellWanted => _asked.Value && !Ringing;

        /// <summary>Bu şey alarmda hâlâ açıkta mı.</summary>
        public bool NeedsHiding(int spot) => (_needs.Value & (1 << spot)) != 0;

        public bool IsHidden(int spot) => (_hidden.Value & (1 << spot)) != 0;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(AlarmConfig config, AlarmSpot[] spots)
        {
            _config = config;
            _spots = spots;
        }

        private void Awake()
        {
            for (var i = 0; i < _spots.Length; i++)
            {
                _spots[i].Attach(this, i);
            }
        }

        public void Bind(EventBus bus, bool isHost, Func<int> players)
        {
            Unbind();
            if (!isHost || _config == null)
            {
                return;
            }

            _players = players;
            Logic = new AlarmLogic(bus, _config.CreateRules(), _spots.Length, Array.FindIndex(_spots, s => s.IsGate));
        }

        public bool CanRing => IsServerInitialized ? Logic != null && Logic.CanRing : !Ringing;

        /// <summary>Host: zile basıldı.</summary>
        public void Ring()
        {
            if (Logic == null)
            {
                return;
            }

            RefreshPresence();
            if (Logic.Ring(_players != null ? _players() : 1))
            {
                Sync();
            }
        }

        /// <summary>Host: oyuncu bir şeyi sakladı.</summary>
        public void Hide(int spot)
        {
            if (Logic != null && Logic.Hide(spot))
            {
                Sync();
            }
        }

        private void Update()
        {
            if (Logic == null || !IsServerInitialized)
            {
                return;
            }

            ReadPassages();
            Logic.Tick(Time.deltaTime);
            Sync();
        }

        private void ReadPassages()
        {
            for (var i = 0; i < _spots.Length; i++)
            {
                if (_spots[i].Passage != null)
                {
                    Logic.SetHidden(i, !_spots[i].Passage.IsOpen);
                }
            }
        }

        private void Sync()
        {
            var needs = 0;
            var hidden = 0;
            for (var i = 0; i < _spots.Length; i++)
            {
                needs |= Logic.NeedsHiding(i) ? 1 << i : 0;
                hidden |= Logic.Ringing && Logic.IsHidden(i) ? 1 << i : 0;
            }

            Set(_phase, (byte)Logic.Phase);
            Set(_seconds, (byte)Mathf.Clamp(Mathf.CeilToInt(Logic.TimeLeft), 0, 255));
            Set(_needs, needs);
            Set(_hidden, hidden);
            Set(_asked, Logic.Inspecting);
        }

        private static void Set<T>(SyncVar<T> variable, T value)
        {
            if (!System.Collections.Generic.EqualityComparer<T>.Default.Equals(variable.Value, value))
            {
                variable.Value = value;
            }
        }

        private void RefreshPresence()
        {
            for (var i = 0; i < _spots.Length; i++)
            {
                _spots[i].FindPassage();
                Logic.SetPresent(i, _spots[i].IsPresent());
            }

            ReadPassages();
        }

        private void Unbind()
        {
            Logic?.Dispose();
            Logic = null;
        }

        private void OnDestroy() => Unbind();

        // ---- Polisin turu (CustomerDirector sorar) ----
        float IInspectionSite.AskDelaySeconds => Logic != null ? Logic.Rules.AskDelaySeconds : 0f;

        float IInspectionSite.LookSeconds => Logic != null ? Logic.Rules.LookSeconds : 1f;

        int IInspectionSite.PointCount => Logic != null ? Logic.Route.Count : 0;

        Vector3 IInspectionSite.PointAt(int index) => _spots[Logic.Route[index]].LookFrom;

        Vector3 IInspectionSite.FocusAt(int index) => _spots[Logic.Route[index]].Focus;

        string IInspectionSite.Ask()
        {
            RefreshPresence();
            Logic?.BeginInspection();
            return _config.AskLine;
        }

        bool IInspectionSite.MayEnter(float waitedSeconds) => Logic == null || Logic.MayEnter(waitedSeconds);

        string IInspectionSite.Look(int index)
        {
            var gate = Logic != null && Logic.IsGate(index);
            if (Logic != null && Logic.Look(index))
            {
                return _config.ExposedLine(index);
            }

            return !gate ? _config.HiddenLine(index) : Logic.RoomFound ? _config.HeardLine : _config.ShelfLine;
        }

        string IInspectionSite.Verdict() => Logic != null && Logic.Verdict() ? _config.CleanLine : _config.CaughtLine;

        bool IInspectionSite.StayedOutside => Logic != null && Logic.StayedOutside;

        void IInspectionSite.Finish() => Logic?.FinishInspection();

        void IInspectionSite.Cancel() => Logic?.CancelInspection();
    }
}
