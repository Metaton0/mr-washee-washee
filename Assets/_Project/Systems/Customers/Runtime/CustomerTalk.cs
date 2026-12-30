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
    /// suçlamadır (<c>Tables.CheatSuspect</c>); ikisi aynı anda açık olmaz.
    /// </summary>
    [RequireComponent(typeof(CustomerAgent))]
    public sealed class CustomerTalk : NetworkBehaviour, IChoiceInteractable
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

        [Header("Tezgahtaki seçenekler (UI tablosu)")]
        [SerializeField] private string _machineKey = "entry.prompt.machine";
        [SerializeField] private string _waitKey = "entry.choice.wait";
        [SerializeField] private string _machineFullKey = "entry.prompt.machine.full";
        [SerializeField] private string _casinoKey = "entry.prompt.casino";
        [SerializeField] private string _casinoFullKey = "entry.prompt.casino.full";
        [SerializeField] private string _refuseKey = "entry.prompt.refuse";

        private readonly SyncVar<bool> _open = new SyncVar<bool>(false);
        private readonly SyncVar<byte> _counter = new SyncVar<byte>(0);
        private CustomerAgent _agent;
        private Action<int, PlayerId> _asked;
        private Action<int, PlayerId, CustomerDestination> _routed;

        public string PromptKey => _promptKey;

        private CounterState Counter => (CounterState)_counter.Value;

        private void Awake() => _agent = GetComponent<CustomerAgent>();

        /// <summary>Host: istekler kime gider.</summary>
        /// <param name="asked">Konuşma (müşteri no, konuşan).</param>
        /// <param name="routed">Tezgahta seçim (müşteri no, seçen, nereye).</param>
        public void Bind(Action<int, PlayerId> asked, Action<int, PlayerId, CustomerDestination> routed)
        {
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

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _open.Value)
            {
                _asked?.Invoke(_agent.CustomerId, actor);
            }
        }
    }
}
