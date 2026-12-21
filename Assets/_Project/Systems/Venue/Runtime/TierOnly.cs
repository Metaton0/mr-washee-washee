using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue
{
    /// <summary>
    /// Bir seviye grubunun (ör. <c>item.machine_1</c>, <c>room.casino.surface</c>) yalnızca belirli seviyelerinde görünen parça
    /// (docs/26 §6, #156). Nesneyi kapatmaz (çarpışma ve ağ nesneleri yerinde kalır): kendisinin ve çocuklarının çiziciler ile
    /// Volume'larını açıp kapatır. Seviye <see cref="VenueTierState"/>'ten gelir. Kurulum: <c>Editor/VenueTierSetup</c>.
    /// </summary>
    public sealed class TierOnly : MonoBehaviour
    {
        [SerializeField] private string _groupId = "";
        [Range(1, 3)][SerializeField] private int _minTier = 3;
        [Range(1, 3)][SerializeField] private int _maxTier = 3;

        public string GroupId => _groupId;
        public int MinTier => _minTier;
        public int MaxTier => _maxTier;

        /// <summary>Kurulum scripti için.</summary>
        public void Configure(string groupId, int minTier, int maxTier)
        {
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
            if (this == null)
            {
                return;
            }

            var on = IsVisibleAt(VenueTierState.Get(_groupId));
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = on;
            }

            foreach (var v in GetComponentsInChildren<Volume>(true))
            {
                v.enabled = on;
            }
        }
    }
}
