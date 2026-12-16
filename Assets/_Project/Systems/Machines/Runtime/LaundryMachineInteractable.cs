using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Machines
{
    /// <summary>
    /// Makinenin etkileşim noktası (<see cref="IInteractable"/>): bozuk makineye E → tamir başlar. Yalnızca
    /// çamaşırhaneci (ya da onun yerine geçebilen, docs/02) tamir eder.
    /// </summary>
    /// <remarks>
    /// Oyuncunun etkileşimi (<c>PlayerInteractor</c>) <see cref="NetworkObject"/> üzerindeki <see cref="IInteractable"/>'ı
    /// bulur ve odağı istemcide seçer: bu yüzden bu bileşen makinenin <c>NetworkObject</c>'iyle aynı nesnede durur, makine
    /// durumu (tamir edilebilir mi) host'tan <see cref="SyncVar{T}"/> ile gelir. Tamir kararı host'ta, makine mantığında.
    /// Öneri: docs/10 "çamaşırhaneci basılı tutar" diyor; oyuncu sistemi şimdilik tek basış taşıdığı için E tamiri
    /// başlatır, süre (8 sn) dolunca makine çalışır. Basılı tutma Player'a gelince buraya bağlanır.
    /// </remarks>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class LaundryMachineInteractable : NetworkBehaviour, IInteractable
    {
        [SerializeField] private MachinesController _controller;

        [Tooltip("0'dan makine sırası (MachineSlot_N için N-1).")]
        [Min(0)] [SerializeField] private int _machineIndex;

        [Tooltip("Etkileşim ipucunun metin anahtarı (UI tablosu).")]
        [SerializeField] private string _promptKey = "machines.prompt.repair";

        [Tooltip("Makine bozukken görünen işaret (greybox: kırmızı levha). Herkeste SyncVar'la açılır/kapanır.")]
        [SerializeField] private GameObject _brokenIndicator;

        private readonly SyncVar<bool> _canRepair = new SyncVar<bool>();

        public string PromptKey => _promptKey;

        /// <summary>Host'tan gelen durum: makine bozuk ve tamir bekliyor.</summary>
        public bool CanRepair => _canRepair.Value;

        private void Awake()
        {
            _canRepair.OnChange += (_, next, __) => ShowBroken(next);
            ShowBroken(false);
        }

        private void ShowBroken(bool broken)
        {
            if (_brokenIndicator != null && _brokenIndicator.activeSelf != broken)
            {
                _brokenIndicator.SetActive(broken);
            }
        }

        public bool CanInteract(PlayerId actor)
        {
            if (!_canRepair.Value)
            {
                return false;
            }

            var roles = _controller != null ? _controller.Roles : null;
            return roles == null || roles.CanActAs(actor, RoleId.Laundromat);
        }

        public void Interact(PlayerId actor)
        {
            var machines = _controller != null ? _controller.Machines : null;
            if (!IsServerInitialized || machines == null || _machineIndex >= machines.Count || !machines.CanRepair(_machineIndex))
            {
                return;
            }

            var roles = _controller.Roles;
            if (roles == null || roles.CanActAs(actor, RoleId.Laundromat))
            {
                machines.TryStartRepair(_machineIndex, actor);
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
            var machines = _controller != null ? _controller.Machines : null;
            var canRepair = machines != null && _machineIndex < machines.Count && machines.CanRepair(_machineIndex);
            if (_canRepair.Value != canRepair)
            {
                _canRepair.Value = canRepair;
            }
        }
    }
}
