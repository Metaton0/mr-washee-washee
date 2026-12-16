using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Machines
{
    /// <summary>
    /// Makinenin etkileşim noktası (<see cref="IInteractable"/>): bozuk makineye E → tamir başlar. Yalnızca
    /// çamaşırhaneci (ya da onun yerine geçebilen, docs/02) tamir eder.
    /// </summary>
    /// <remarks>
    /// Öneri: docs/10 "çamaşırhaneci basılı tutar" diyor; oyuncu sistemi şimdilik tek basış taşıdığı için E tamiri
    /// başlatır, süre (8 sn) dolunca makine çalışır. Basılı tutma Player'a gelince buraya bağlanır.
    /// </remarks>
    public sealed class LaundryMachineInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private MachinesController _controller;

        [Tooltip("0'dan makine sırası (MachineSlot_N için N-1).")]
        [Min(0)] [SerializeField] private int _machineIndex;

        [Tooltip("Etkileşim ipucunun metin anahtarı (UI tablosu).")]
        [SerializeField] private string _promptKey = "player.prompt.use";

        public string PromptKey => _promptKey;

        public bool CanInteract(PlayerId actor)
        {
            var machines = _controller != null ? _controller.Machines : null;
            if (machines == null || _machineIndex >= machines.Count || !machines.CanRepair(_machineIndex))
            {
                return false;
            }

            var roles = _controller.Roles;
            return roles == null || roles.CanActAs(actor, RoleId.Laundromat);
        }

        public void Interact(PlayerId actor)
        {
            if (CanInteract(actor))
            {
                _controller.Machines.TryStartRepair(_machineIndex, actor);
            }
        }
    }
}
