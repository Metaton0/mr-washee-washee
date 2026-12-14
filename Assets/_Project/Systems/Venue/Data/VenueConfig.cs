using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekan sahnesinin ayarları: additive yüklenen alt sahneler ve geçici önizleme yürüyücüsünün değerleri.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Venue/Venue Config", fileName = "VenueConfig")]
    public sealed class VenueConfig : ScriptableObject
    {
        [Tooltip("Venue sahnesi açılınca additive yüklenen alt sahneler (docs/14).")]
        [SerializeField] private string[] _subScenes = { "Venue_Laundromat", "Venue_BackRoom", "Venue_Bar", "Venue_Lighting" };

        [Tooltip("Önizlemede ESC ile dönülen sahne.")]
        [SerializeField] private string _exitScene = "MainMenu";

        [Header("Önizleme yürüyücüsü (geçici, #6 gelince kalkar)")]
        [SerializeField, Min(0f)] private float _walkSpeed = 3.5f;
        [SerializeField, Min(0f)] private float _runSpeed = 6f;
        [Tooltip("Fare hareketinin piksel başına derece karşılığı.")]
        [SerializeField, Min(0f)] private float _lookSensitivity = 0.12f;
        [SerializeField, Range(10f, 89f)] private float _pitchLimit = 85f;
        [SerializeField] private float _gravity = -20f;

        public string[] SubScenes => _subScenes;
        public string ExitScene => _exitScene;
        public float WalkSpeed => _walkSpeed;
        public float RunSpeed => _runSpeed;
        public float LookSensitivity => _lookSensitivity;
        public float PitchLimit => _pitchLimit;
        public float Gravity => _gravity;
    }
}
