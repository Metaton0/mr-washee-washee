using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Entry
{
    /// <summary>
    /// Tezgahtaki yönlendirme noktası (greybox blok): çamaşırhaneci müşteriyi dinler, bakıp <b>E</b>'ye basar:
    /// makineye, perdeye (gazino) ya da dışarı. Çetenin "Öde" / "Defol" tezgah etkileşimiyle aynı kalıp (docs/11).
    /// </summary>
    /// <remarks>
    /// <c>PlayerInteractor</c> etkileşimi <see cref="NetworkObject"/> üzerinde aradığı için her nokta kendi ağ nesnesidir.
    /// Karar host'ta (<see cref="EntryController"/> → <see cref="EntryDesk"/>).
    /// </remarks>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class RouteButton : NetworkBehaviour, IInteractable
    {
        [SerializeField] private EntryController _controller;
        [SerializeField] private CustomerDestination _destination = CustomerDestination.Machine;

        [Tooltip("UI tablosu: entry.prompt.machine / entry.prompt.casino / entry.prompt.refuse.")]
        [SerializeField] private string _promptKey = "entry.prompt.machine";

        [Tooltip("UI tablosu: orada boş yer yokken yazılır (#191). Boşsa ipucu değişmez.")]
        [SerializeField] private string _fullPromptKey = string.Empty;

        private readonly SyncVar<bool> _full = new SyncVar<bool>(false);

        public CustomerDestination Destination => _destination;

        /// <summary>Boş makine ya da koltuk yoksa bunu söyler; yoksa düğme basılınca sessiz kalıyordu.</summary>
        public string PromptKey => _full.Value && !string.IsNullOrEmpty(_fullPromptKey) ? _fullPromptKey : _promptKey;

        private void Update()
        {
            if (IsServerInitialized && _controller != null && _fullPromptKey.Length > 0)
            {
                _full.Value = !_controller.HasRoom(_destination);
            }
        }

        public bool CanInteract(PlayerId actor) => _controller != null && _controller.CanRoute(actor);

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _controller != null)
            {
                _controller.TryRoute(actor, _destination);
            }
        }
    }
}
