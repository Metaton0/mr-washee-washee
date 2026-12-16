using FishNet.Object;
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

        public CustomerDestination Destination => _destination;

        public string PromptKey => _promptKey;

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
