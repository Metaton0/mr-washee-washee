using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Müşteri prefab'ının köküne konur: ayaktaki müşteriye bakıp E → konuş (#191, öneri). Ne diyeceğine host'ta
    /// <see cref="CustomerDirector"/> karar verir. Masada oturana E suçlamadır (<c>Tables.CheatSuspect</c>); ikisi aynı anda açık olmaz.
    /// </summary>
    [RequireComponent(typeof(CustomerAgent))]
    public sealed class CustomerTalk : NetworkBehaviour, IInteractable
    {
        [SerializeField] private string _promptKey = "customers.prompt.talk";

        private readonly SyncVar<bool> _open = new SyncVar<bool>(false);
        private CustomerAgent _agent;
        private Action<int, PlayerId> _asked;

        public string PromptKey => _promptKey;

        private void Awake() => _agent = GetComponent<CustomerAgent>();

        /// <summary>Host: konuşma isteği kime gider (müşteri no, konuşan).</summary>
        public void Bind(Action<int, PlayerId> asked) => _asked = asked;

        /// <summary>Host: şu an konuşulabilir mi.</summary>
        public void SetOpen(bool open)
        {
            if (IsServerInitialized && _open.Value != open)
            {
                _open.Value = open;
            }
        }

        public bool CanInteract(PlayerId actor) => _open.Value && _agent != null && !_agent.IsSeated;

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized)
            {
                _asked?.Invoke(_agent.CustomerId, actor);
            }
        }
    }
}
