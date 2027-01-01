using TMPro;
using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>NPC'nin arkasında açılan rulet çarkının görünüşü (docs/21). Süreler burada değil, seçeneğin sahibi sistemdedir.</summary>
    [CreateAssetMenu(menuName = "MrWashee/UI/Choice Wheel Config", fileName = "ChoiceWheelConfig")]
    public sealed class ChoiceWheelConfig : ScriptableObject
    {
        [Header("Malzemeler")]
        [SerializeField] private Material _red;
        [SerializeField] private Material _black;
        [SerializeField] private Material _wood;
        [Tooltip("Seçilmeyen cebin çerçevesi, biten sürenin izi, tuş yuvarlağı.")]
        [SerializeField] private Material _dark;
        [SerializeField] private Material _gold;
        [SerializeField] private Material _ball;
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private Color _textColor = new Color(1f, 0.95f, 0.86f);
        [Tooltip("Seçilemeyen seçeneğin yazısı.")]
        [SerializeField] private Color _textDisabled = new Color(1f, 0.95f, 0.86f, 0.5f);

        [Header("Yer (m)")]
        [Tooltip("Çarkın ortası, ayaktaki kişide yerden yükseklik.")]
        [SerializeField, Min(0f)] private float _standingHeight = 1.47f;
        [Tooltip("Çarkın ortası, masada oturan kişide.")]
        [SerializeField, Min(0f)] private float _seatedHeight = 1.3f;
        [Tooltip("Kişinin ne kadar arkasında durur.")]
        [SerializeField, Min(0f)] private float _behind = 0.25f;
        [Tooltip("Bu uzaklığa kadar gerçek boyunda; daha uzakta okunsun diye büyür.")]
        [SerializeField, Min(0.1f)] private float _fullSizeDistance = 2.4f;
        [Tooltip("Uzakta en çok kaç kat büyür (büyüdükçe arkasını daha çok kapatır).")]
        [SerializeField, Min(1f)] private float _maxScale = 1.5f;
        [Tooltip("Kendiliğinden beliren seçenek (Yakala!, İçki) en çok bu uzaklıktan görünür.")]
        [SerializeField, Min(1f)] private float _momentRange = 9f;

        [Header("Yazı")]
        [SerializeField, Min(0.01f)] private float _textSize = 1.05f;
        [SerializeField, Min(0.01f)] private float _keySize = 0.6f;
        [Tooltip("Yazının, cebin eğimine ne kadar uyduğu.")]
        [SerializeField, Range(0f, 1f)] private float _textTilt = 0.4f;

        [Header("Hareket")]
        [SerializeField, Min(0.01f)] private float _openSeconds = 0.28f;
        [SerializeField, Min(0.01f)] private float _closeSeconds = 0.12f;
        [Tooltip("Açılırken cepler ve top bu kadar döner (derece).")]
        [SerializeField] private float _spinDegrees = 420f;
        [SerializeField, Min(0.01f)] private float _spinSeconds = 0.7f;
        [Tooltip("Topun seçilen cebe yuvarlanma hızı (derece/sn).")]
        [SerializeField, Min(1f)] private float _ballSpeed = 1100f;
        [Tooltip("Seçili cep bu kadar dışarı ve öne çıkar (m).")]
        [SerializeField, Min(0f)] private float _selectedOut = 0.05f;
        [SerializeField, Min(0.1f)] private float _selectSpeed = 14f;

        public Material Red => _red;
        public Material Black => _black;
        public Material Wood => _wood;
        public Material Dark => _dark;
        public Material Gold => _gold;
        public Material Ball => _ball;
        public TMP_FontAsset Font => _font;
        public Color TextColor => _textColor;
        public Color TextDisabled => _textDisabled;
        public float StandingHeight => _standingHeight;
        public float SeatedHeight => _seatedHeight;
        public float Behind => _behind;
        public float MomentRange => _momentRange;
        public float TextSize => _textSize;
        public float KeySize => _keySize;
        public float TextTilt => _textTilt;
        public float OpenSeconds => _openSeconds;
        public float CloseSeconds => _closeSeconds;
        public float SpinDegrees => _spinDegrees;
        public float SpinSeconds => _spinSeconds;
        public float BallSpeed => _ballSpeed;
        public float SelectedOut => _selectedOut;
        public float SelectSpeed => _selectSpeed;

        /// <summary>Uzaktan da okunsun diye çarkın boyu.</summary>
        public float ScaleAt(float distance) => Mathf.Clamp(distance / _fullSizeDistance, 1f, _maxScale);
    }
}
