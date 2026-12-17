using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Bar
{
    /// <summary>
    /// Masanın üstündeki içki bırakma yeri: elinde içki olan barmen E'ye basınca içki o masada en az içki almış oturan
    /// müşteriye gider ("E · İçki ver"). Masadaki müşteri sayısı herkese <see cref="SyncVar{T}"/> ile gider.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class DrinkTableSpot : NetworkBehaviour, IInteractable
    {
        [SerializeField] private BarCounterInteractable _counter;

        [Tooltip("0'dan masa sırası (TableSlot_N için N-1).")]
        [Min(0)] [SerializeField] private int _tableIndex;

        [Tooltip("Etkileşim ipucunun metin anahtarı (UI tablosu).")]
        [SerializeField] private string _promptKey = "bar.prompt.serve_drink";

        private readonly SyncVar<int> _seated = new SyncVar<int>();

        public string PromptKey => _promptKey;

        public int TableIndex => _tableIndex;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(BarCounterInteractable counter, int tableIndex)
        {
            _counter = counter;
            _tableIndex = tableIndex;
        }

        public bool CanInteract(PlayerId actor) => _counter != null && _counter.IsCarrying(actor) && _seated.Value > 0;

        public void Interact(PlayerId actor)
        {
            var controller = _counter != null ? _counter.Controller : null;
            var service = controller != null ? controller.Service : null;
            if (IsServerInitialized && service != null)
            {
                service.Serve(actor, _tableIndex);
                SyncState();
            }
        }

        private void Update()
        {
            if (IsServerInitialized)
            {
                SyncState();
            }
        }

        private void SyncState()
        {
            var controller = _counter != null ? _counter.Controller : null;
            var seated = controller != null && controller.Service != null ? controller.Service.SeatedAt(_tableIndex) : 0;
            if (_seated.Value != seated)
            {
                _seated.Value = seated;
            }
        }
    }
}
