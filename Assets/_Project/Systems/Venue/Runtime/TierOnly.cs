using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue
{
    /// <summary>
    /// Bir seviye grubunun (ör. <c>item.machine_1</c>, <c>room.casino.surface</c>) yalnızca belirli seviyelerinde görünen parça
    /// (docs/26 §6, #156). Nesneyi kapatmaz (makine gibi eşyalarda çarpışma ve ağ nesnesi yerinde kalır): kendisinin ve
    /// çocuklarının çizici, ışık ve Volume'larını açıp kapatır; süslerde (<c>_colliders</c>) çarpışmayı da. Seviye <see cref="VenueTierState"/>'ten gelir. Kurulum: <c>Editor/VenueTierSetup</c>.
    /// </summary>
    public sealed class TierOnly : MonoBehaviour
    {
        [SerializeField] private string _groupId = "";
        [Range(1, 3)][SerializeField] private int _minTier = 3;
        [Range(1, 3)][SerializeField] private int _maxTier = 3;

        [Tooltip("Görünmezken çarpışması da kapansın (süs eşyaları: oyuncu görünmeyen palmiyeye takılmasın).")]
        [SerializeField] private bool _colliders;

        public bool TogglesColliders => _colliders;
        public string GroupId => _groupId;
        public int MinTier => _minTier;
        public int MaxTier => _maxTier;

        /// <summary>Kurulum scripti için.</summary>
        public void Configure(string groupId, int minTier, int maxTier, bool colliders = false)
        {
            _colliders = colliders;
            _groupId = groupId;
            _minTier = Mathf.Clamp(minTier, VenueTierState.MinTier, VenueTierState.MaxTier);
            _maxTier = Mathf.Clamp(maxTier, _minTier, VenueTierState.MaxTier);
        }

        public bool IsVisibleAt(int tier) => VenueTierState.InRange(tier, _minTier, _maxTier);

        private void Awake()
        {
            VenueTierState.Changed += Apply;
            Apply();
        }

        private void OnDestroy() => VenueTierState.Changed -= Apply;

        private void Apply()
        {
            if (this != null)
            {
                Show(IsVisibleAt(VenueTierState.Get(_groupId)));
            }
        }

        /// <summary>Parçayı gösterir ya da gizler (kurulum scripti de kullanır: sahne Cozy haliyle kaydedilir).</summary>
        public void Show(bool on)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = on;
                // FishNet, host nesneyi görünce önceden açık olan çizicileri yeniden açar (SetRenderersVisible); bu bayrağa dokunmaz.
                r.forceRenderingOff = !on;
            }

            foreach (var v in GetComponentsInChildren<Volume>(true))
            {
                v.enabled = on;
            }

            foreach (var l in GetComponentsInChildren<Light>(true))
            {
                l.enabled = on;
            }

            if (_colliders)
            {
                foreach (var c in GetComponentsInChildren<Collider>(true))
                {
                    c.enabled = on;
                }
            }
        }
    }
}
