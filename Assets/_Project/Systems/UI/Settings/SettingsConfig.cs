using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>Ayar ekranının sınırları ve varsayılanları (docs/21).</summary>
    [CreateAssetMenu(fileName = "SettingsConfig", menuName = "MrWashee/UI/Settings Config")]
    public sealed class SettingsConfig : ScriptableObject
    {
        [Tooltip("Fare hassasiyeti çarpanı; 1 = PlayerConfig'teki değer.")]
        [SerializeField, Min(0.01f)] private float _lookMin = 0.2f;
        [SerializeField, Min(0.01f)] private float _lookMax = 3f;

        [Tooltip("Görüş açısı (docs/21: 60-100).")]
        [SerializeField, Range(30f, 120f)] private float _fovMin = 60f;
        [SerializeField, Range(30f, 120f)] private float _fovMax = 100f;
        [SerializeField, Range(30f, 120f)] private float _fovDefault = 70f;

        [Tooltip("Ses sürgülerinin başlangıcı (0-1).")]
        [SerializeField, Range(0f, 1f)] private float _volumeDefault = 1f;

        [Tooltip("Konuşma balonu yazısının boy çarpanı.")]
        [SerializeField, Min(0.1f)] private float _subtitleMin = 0.8f;
        [SerializeField, Min(0.1f)] private float _subtitleMax = 1.6f;

        public SettingsRules CreateRules() => new SettingsRules(_lookMin, _lookMax, _fovMin, _fovMax, _fovDefault, _volumeDefault,
            _subtitleMin, _subtitleMax);
    }
}
