using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Gazino girişindeki kapalı perdenin kumaş ayarları (#209). Yalnızca görüntü; oyun durumunu değiştirmez.</summary>
    [CreateAssetMenu(menuName = "MrWashee/Venue/Curtain Config", fileName = "CurtainConfig")]
    public sealed class CurtainConfig : ScriptableObject
    {
        [SerializeField] private CurtainSettings _settings = new();

        [Tooltip("Perdenin çevresinde kişi ve eşya aranan kutunun yarı ölçüsü (m).")]
        [SerializeField] private Vector3 _probe = new(0.9f, 1.15f, 1.3f);

        public CurtainSettings Settings => _settings;
        public Vector3 Probe => _probe;
    }
}
