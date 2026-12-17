using UnityEngine;

namespace MrWashee.Cctv
{
    /// <summary>
    /// CCTV sayıları ([docs/11](../../../../../docs/11-npc.md#cctv)): işaretleme penceresi ve süresi, kameranın
    /// işareti görme mesafesi/açısı.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Cctv/Cctv Config", fileName = "CctvConfig")]
    public sealed class CctvConfig : ScriptableObject
    {
        [Tooltip("Kameradan işaret görüldükten sonra kişiyi işaretlemek için süre (sn, docs/11: 6).")]
        [Min(0.1f)] [SerializeField] private float _markWindowSeconds = 6f;

        [Tooltip("İşaretli kişi bu kadar parlak görünür, masadaki herkes yakalayabilir (sn, docs/11: 20).")]
        [Min(0.1f)] [SerializeField] private float _markSeconds = 20f;

        [Tooltip("Kamera işareti bu mesafeye kadar görür (m). Öneri.")]
        [Min(0.1f)] [SerializeField] private float _sightRange = 9f;

        [Tooltip("Kameranın görüş yarı açısı (derece). Öneri.")]
        [Range(1f, 90f)] [SerializeField] private float _sightHalfAngle = 35f;

        [Tooltip("Host kameradan bakan işareti bu sıklıkla tarar (sn).")]
        [Min(0.02f)] [SerializeField] private float _sightCheckSeconds = 0.1f;

        public float MarkWindowSeconds => _markWindowSeconds;

        public float MarkSeconds => _markSeconds;

        public float SightRange => _sightRange;

        public float SightHalfAngle => _sightHalfAngle;

        public float SightCheckSeconds => _sightCheckSeconds;
    }
}
