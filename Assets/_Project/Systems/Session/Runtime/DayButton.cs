using FishNet.Object;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Session
{
    /// <summary>
    /// Gün düğmesi (greybox): gün kapalıyken E → günü başlat, gün sürerken E → "Günü bitir" (docs/03).
    /// İstemcinin basışı etkileşim yolundan (<c>PlayerInteractor</c> ServerRpc) host'a gelir; host isterse gün biter,
    /// istemci isterse host'un aynı düğmeye basıp onaylaması beklenir.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class DayButton : NetworkBehaviour, IInteractable
    {
        public const string StartKey = "session.prompt.start_day";
        public const string EndKey = "session.prompt.end_day";

        public string PromptKey
        {
            get
            {
                var graph = VenueSession.Current != null ? VenueSession.Current.Graph : null;
                return graph != null && graph.DayRunning ? EndKey : StartKey;
            }
        }

        public bool CanInteract(PlayerId actor)
        {
            var graph = VenueSession.Current != null ? VenueSession.Current.Graph : null;
            return graph != null && (graph.DayRunning || graph.CanStartDay);
        }

        public void Interact(PlayerId actor)
        {
            if (!IsServerInitialized || VenueSession.Current == null)
            {
                return;
            }

            VenueSession.Current.Press(actor);
        }
    }
}
