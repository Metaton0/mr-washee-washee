using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Machines
{
    /// <summary>
    /// Makinenin etkileşim noktası (<see cref="IInteractable"/>): bozuk makineye E → tamir başlar. Yalnızca
    /// çamaşırhaneci (ya da onun yerine geçebilen, docs/02) tamir eder. Boş ve çalışan makineye kasiyer E'ye basınca
    /// aklama yükü konur (<see cref="MachinesController.LaunderAction"/>, #20).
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

        [Tooltip("Aklama ipucunun metin anahtarı (UI tablosu).")]
        [SerializeField] private string _launderPromptKey = "machines.launder.info";

        [Tooltip("Makine bozukken görünen işaret (greybox: kırmızı levha). Herkeste SyncVar'la açılır/kapanır.")]
        [SerializeField] private GameObject _brokenIndicator;

        [Tooltip("Tamirde İngiliz anahtarının oturduğu vida ve baktığı yön (makineye göre).")]
        [SerializeField] private Vector3 _boltPoint = new Vector3(-0.325f, 0.23f, -0.27f);
        [SerializeField] private Vector3 _boltNormal = Vector3.left;

        /// <summary>Tamir eden oyuncu; yoksa -1. Ellerindeki anahtar herkeste buna göre görünür (<see cref="HandWork"/>).</summary>
        private readonly SyncVar<int> _repairer = new SyncVar<int>(-1);
        private readonly SyncVar<LaundryLoad> _laundry = new SyncVar<LaundryLoad>(LaundryLoad.None);
        private readonly SyncVar<bool> _canRepair = new SyncVar<bool>();
        private readonly SyncVar<bool> _isFree = new SyncVar<bool>();
        private readonly SyncVar<bool> _isLaundering = new SyncVar<bool>();

        public string PromptKey => _canRepair.Value ? _promptKey : _launderPromptKey;

        /// <summary>Host'tan gelen durum: makine bozuk ve tamir bekliyor.</summary>
        public bool CanRepair => _canRepair.Value;

        public int MachineIndex => _machineIndex;

        /// <summary>Host'tan gelen durum: makine çalışıyor ve boş (para çuvalı alabilir).</summary>
        public bool IsFree => _isFree.Value;

        /// <summary>Host'tan gelen durum: içinde para dönüyor.</summary>
        public bool IsLaundering => _isLaundering.Value;

        private void Awake()
        {
            _canRepair.OnChange += (_, next, __) => ShowBroken(next);
            _repairer.OnChange += (_, next, __) => ShowRepairer(next);
            ShowBroken(false);
        }

        private void Start()
        {
            if (_controller != null && _controller.Config != null)
            {
                LaundrySpin.Attach(this, _controller.Config.Tumble);
            }
        }

        private void OnDisable() => HandWork.End(this);

        /// <summary>Host'tan gelen durum: camda görünen çamaşır.</summary>
        public LaundryLoad Laundry => _laundry.Value;

        private void ShowRepairer(int player)
        {
            if (player < 0)
            {
                HandWork.End(this);
                return;
            }

            HandWork.Begin(this, player, new HandJob(HandWork.Wrench, transform.TransformPoint(_boltPoint), transform.TransformDirection(_boltNormal)));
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
            if (_canRepair.Value)
            {
                return true; // Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir. Çamaşırhaneci olmayan daha yavaş tamir eder.
            }

            var launder = _controller != null ? _controller.LaunderAction : null;
            return _isFree.Value && launder != null && launder.CanLaunder(actor);
        }

        public void Interact(PlayerId actor)
        {
            var machines = _controller != null ? _controller.Machines : null;
            if (!IsServerInitialized || machines == null || _machineIndex >= machines.Count)
            {
                return;
            }

            if (machines.CanRepair(_machineIndex))
            {
                machines.TryStartRepair(_machineIndex, actor, _controller.RepairScaleFor(actor));
            }
            else
            {
                _controller.LaunderAction?.TryLaunder(actor, _machineIndex);
            }

            SyncState();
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
            var valid = machines != null && _machineIndex < machines.Count;
            var canRepair = valid && machines.CanRepair(_machineIndex);
            if (_canRepair.Value != canRepair)
            {
                _canRepair.Value = canRepair;
            }

            var repairer = valid ? machines.GetRepairer(_machineIndex)?.Value ?? -1 : -1;
            if (_repairer.Value != repairer)
            {
                _repairer.Value = repairer;
            }

            var laundry = valid ? machines.GetLaundry(_machineIndex) : LaundryLoad.None;
            if (_laundry.Value != laundry)
            {
                _laundry.Value = laundry;
            }

            var isFree = valid && machines.IsFree(_machineIndex);
            if (_isFree.Value != isFree)
            {
                _isFree.Value = isFree;
            }

            var isLaundering = valid && machines.IsLaundering(_machineIndex);
            if (_isLaundering.Value != isLaundering)
            {
                _isLaundering.Value = isLaundering;
            }
        }
    }
}
