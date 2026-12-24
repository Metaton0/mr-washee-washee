using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Elektrik kesintisinin sayıları (docs/30, öneri).</summary>
    [CreateAssetMenu(menuName = "MrWashee/Venue/Power Config", fileName = "PowerConfig")]
    public sealed class PowerConfig : ScriptableObject
    {
        [Tooltip("Kimse sigortaya gitmezse elektrik bu kadar sonra kendiliğinden gelir (sn).")]
        [SerializeField, Min(0f)] private float _outageSeconds = 60f;

        [Tooltip("Işıkların sönme ve yanma süresi (sn).")]
        [SerializeField] private Vector2 _fadeSeconds = new Vector2(0.12f, 0.5f);

        [Tooltip("Sigorta kutusundaki lambanın saniyedeki yanıp sönmesi ve parlaklığı.")]
        [SerializeField, Min(0f)] private float _blinksPerSecond = 1.6f;

        [SerializeField, Min(0f)] private float _lampIntensity = 5f;

        [Tooltip("Şalterin inik ve kalkık açısı (derece).")]
        [SerializeField] private Vector2 _leverAngles = new Vector2(55f, -55f);

        public float OutageSeconds => _outageSeconds;

        public float FadeOutSeconds => _fadeSeconds.x;

        public float FadeInSeconds => _fadeSeconds.y;

        public float BlinksPerSecond => _blinksPerSecond;

        public float LampIntensity => _lampIntensity;

        public float LeverDown => _leverAngles.x;

        public float LeverUp => _leverAngles.y;
    }
}
