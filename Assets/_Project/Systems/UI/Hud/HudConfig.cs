using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>HUD'un sayıları ve renkleri (docs/21 "HUD (en az)").</summary>
    [CreateAssetMenu(menuName = "MrWashee/UI/Hud Config", fileName = "HudConfig")]
    public sealed class HudConfig : ScriptableObject
    {
        [Header("Nişangâh")]
        [Tooltip("Boştayken çap (1080p piksel).")]
        [SerializeField, Min(1f)] private float _reticleSize = 9f;
        [Tooltip("Bir şey yapılabiliyorken çap.")]
        [SerializeField, Min(1f)] private float _reticleActiveSize = 16f;
        [SerializeField] private Color _reticleColor = new Color(1f, 1f, 1f, 0.8f);
        [SerializeField] private Color _reticleActiveColor = new Color(1f, 0.86f, 0.45f, 0.95f);

        [Header("İpucu")]
        [Tooltip("Belirme ve kaybolma hızı (1/sn).")]
        [SerializeField, Min(0.1f)] private float _fadeSpeed = 12f;
        [Tooltip("Belirirken başladığı büyüklük oranı.")]
        [SerializeField, Range(0.5f, 1f)] private float _popFrom = 0.86f;

        [Header("Seçenekler")]
        [Tooltip("NPC'nin arkasında açılan rulet çarkı.")]
        [SerializeField] private ChoiceWheelConfig _wheel;

        public ChoiceWheelConfig Wheel => _wheel;
        public float ReticleSize => _reticleSize;
        public float ReticleActiveSize => _reticleActiveSize;
        public Color ReticleColor => _reticleColor;
        public Color ReticleActiveColor => _reticleActiveColor;
        public float FadeSpeed => _fadeSpeed;
        public float PopFrom => _popFrom;
    }
}
