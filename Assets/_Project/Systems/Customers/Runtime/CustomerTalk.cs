using System;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Müşteri prefab'ının köküne konur: müşteriye bakıp E → tezgahtaysa nereye gideceği sorulur (makine, perde, kapı; öneri,
    /// oyun testi), değilse iki çift laf edilir (#191, öneri). Kararı host'ta <see cref="CustomerDirector"/> verir. Masada oturana E
    /// suçlamadır (<c>Tables.CheatSuspect</c>); ikisi aynı anda açık olmaz. Masadaki müşterinin içki isteğini de herkese bu bileşen
    /// gösterir (<see cref="NpcMoment"/>); istek ve kazanç <c>Bar</c>'ındır.
    /// </summary>
    [RequireComponent(typeof(CustomerAgent))]
    public sealed class CustomerTalk : NetworkBehaviour, ITimedChoices
    {
        /// <summary>Tezgahtaki müşteriye sunulanlar (ağda bayt olarak gider).</summary>
        [Flags]
        public enum CounterState : byte
        {
            None = 0,
            AtCounter = 1,
            MachineFree = 2,

            /// <summary>Makine yok ama oturup bekleyebilir.</summary>
            CanWait = 4,
            SeatFree = 8
        }

        [SerializeField] private string _promptKey = "customers.prompt.talk";

        [Tooltip("Karşılama süreleri buradan okunur.")]
        [SerializeField] private CustomerFlowConfig _config;

        [Header("Tezgahtaki seçenekler (UI tablosu)")]
        [SerializeField] private string _machineKey = "entry.prompt.machine";
        [SerializeField] private string _waitKey = "entry.choice.wait";
        [SerializeField] private string _machineFullKey = "entry.prompt.machine.full";
        [SerializeField] private string _casinoKey = "entry.prompt.casino";
        [SerializeField] private string _casinoFullKey = "entry.prompt.casino.full";
        [SerializeField] private string _refuseKey = "entry.prompt.refuse";

        [Header("İçki isteği (UI tablosu)")]
        [SerializeField] private string _wantsDrinkKey = "bar.moment.wants";
        [SerializeField] private string _serveDrinkKey = "bar.moment.serve";

        private readonly SyncVar<float> _wishSeconds = new SyncVar<float>(0f);
        private readonly SyncVar<bool> _open = new SyncVar<bool>(false);
        private readonly SyncVar<byte> _counter = new SyncVar<byte>(0);
        private CustomerAgent _agent;
        private Action<int, PlayerId> _asked;
        private Action<int, PlayerId, CustomerDestination> _routed;
        private Action<int> _missed;
        private float _missedAt = float.NegativeInfinity;
        private NpcMoment _wish;

        public string PromptKey => _promptKey;

        private CounterState Counter => (CounterState)_counter.Value;

        private void Awake()
        {
            _agent = GetComponent<CustomerAgent>();
            _wish = new NpcMoment(transform, WishKey, LocalHasDrink);
            _wishSeconds.OnChange += (_, next, __) => ShowWish(next);
        }

        private void OnDisable() => NpcMoments.Remove(_wish);

        /// <inheritdoc />
        public override void OnStartClient()
        {
            base.OnStartClient();
            ShowWish(_wishSeconds.Value);
        }

        /// <summary>Host: masadaki müşteri içki istedi (kaç saniye bekler); 0 = istek bitti.</summary>
        public void SetWish(float seconds)
        {
            if (IsServerInitialized)
            {
                _wishSeconds.Value = Math.Max(0f, seconds);
            }
        }

        private void ShowWish(float seconds)
        {
            if (seconds > 0f)
            {
                _wish.Start(seconds, Time.time);
                NpcMoments.Add(_wish);
            }
            else
            {
                _wish.Stop();
                NpcMoments.Remove(_wish);
            }
        }

        /// <summary>İsteği barmen ve elinde içki olan görür; ötekilerin ekranı kalabalıklaşmaz.</summary>
        private string WishKey()
        {
            if (_agent == null || !_agent.IsSeated)
            {
                return null;
            }

            var roles = LocalPlayerInfo.Roles;
            return LocalHasDrink() ? _serveDrinkKey
                : roles != null && roles.GetRole(LocalId) == RoleId.Bartender ? _wantsDrinkKey : null;
        }

        private PlayerId LocalId => LocalPlayerInfo.IdOf(LocalConnection != null ? LocalConnection.ClientId : -1);

        private bool LocalHasDrink() => HandItems.Of(LocalId.Value) == HandItems.Drink;

        /// <summary>Host: istekler kime gider.</summary>
        /// <param name="asked">Konuşma (müşteri no, konuşan).</param>
        /// <param name="routed">Tezgahta seçim (müşteri no, seçen, nereye).</param>
        /// <param name="missed">Tezgahta süre seçim yapılmadan doldu (müşteri no).</param>
        public void Bind(Action<int, PlayerId> asked, Action<int, PlayerId, CustomerDestination> routed, Action<int> missed = null)
        {
            _missed = missed;
            _asked = asked;
            _routed = routed;
        }

        /// <summary>Host: şu an konuşulabilir mi, tezgahtaysa neler sunuluyor.</summary>
        public void SetOpen(bool open, CounterState counter = CounterState.None)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            if (_open.Value != open)
            {
                _open.Value = open;
            }

            if (_counter.Value != (byte)counter)
            {
                _counter.Value = (byte)counter;
            }
        }

        public bool CanInteract(PlayerId actor) => _agent != null && !_agent.IsSeated && (_open.Value || Counter != CounterState.None);

        /// <inheritdoc />
        public void GetChoices(PlayerId actor, List<InteractionChoice> choices)
        {
            choices.Clear();
            AddChoices(Counter, choices);
        }

        /// <summary>Boş makine yoksa ilk satır "otursun, beklesin" olur; yer hiç yoksa satır kapanır ve nedenini yazar.</summary>
        public void AddChoices(CounterState counter, List<InteractionChoice> choices)
        {
            if ((counter & CounterState.AtCounter) == 0)
            {
                return;
            }

            var machine = (counter & CounterState.MachineFree) != 0;
            var wait = (counter & CounterState.CanWait) != 0;
            var seat = (counter & CounterState.SeatFree) != 0;
            choices.Add(new InteractionChoice((int)CustomerDestination.Machine, machine ? _machineKey : wait ? _waitKey : _machineFullKey, machine || wait));
            choices.Add(new InteractionChoice((int)CustomerDestination.Casino, seat ? _casinoKey : _casinoFullKey, seat));
            choices.Add(new InteractionChoice((int)CustomerDestination.Outside, _refuseKey));
        }

        /// <inheritdoc />
        public void Choose(PlayerId actor, int choiceId)
        {
            if (IsServerInitialized && Counter != CounterState.None && Enum.IsDefined(typeof(CustomerDestination), choiceId))
            {
                _routed?.Invoke(_agent.CustomerId, actor, (CustomerDestination)choiceId);
            }
        }

        /// <inheritdoc />
        public float ChoiceSeconds(PlayerId actor)
        {
            if (_config == null || Counter == CounterState.None)
            {
                return 0f;
            }

            var roles = LocalPlayerInfo.Roles;
            return _config.GreetSecondsFor(roles != null ? roles.GetRole(actor) : default);
        }

        /// <summary>Aynı müşteriye iki oyuncu birden bakıyorsa ya da istek erken geldiyse keyfi bir turda bir kez düşer.</summary>
        public void ChoicesExpired(PlayerId actor)
        {
            if (!IsServerInitialized || _config == null || Counter == CounterState.None
                || Time.time - _missedAt < _config.GreetSecondsFor(default) * 0.9f)
            {
                return;
            }

            _missedAt = Time.time;
            _missed?.Invoke(_agent.CustomerId);
        }

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _open.Value)
            {
                _asked?.Invoke(_agent.CustomerId, actor);
            }
        }
    }
}
