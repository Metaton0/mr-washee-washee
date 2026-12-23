using System;
using UnityEngine;

namespace MrWashee.Feedback
{
    /// <summary>Hazır parçacık türleri; sıra <see cref="FeedbackView"/>'daki diziyle aynıdır.</summary>
    public enum Burst
    {
        None = 0,
        Stars = 1,
        Dust = 2,
        Coins = 3,
        Bills = 4,
        Sparkle = 5,
        Smoke = 6
    }

    /// <summary>Hissin sayıları: hangi olay hangi sesi, parçacığı ve yazıyı verir; adım ve konuşma ayarları.</summary>
    [CreateAssetMenu(menuName = "MrWashee/Feedback/Config", fileName = "FeedbackConfig")]
    public sealed class FeedbackConfig : ScriptableObject
    {
        [Serializable]
        public sealed class CueLook
        {
            public FeedbackCue Cue;
            [Tooltip("SfxBank adı.")] public string Sound;
            public Burst Burst;
            [Min(0)] public int Count;
            [Tooltip("Parçacığın / yazının yerden yüksekliği (m).")] public float Height = 1f;
        }

        [SerializeField] private CueLook[] _cues = Array.Empty<CueLook>();

        [Header("Para")]
        [Tooltip("Bu süre (sn) içindeki kazançlar tek yazıda toplanır.")]
        [SerializeField, Min(0f)] private float _mergeSeconds = 0.35f;
        [SerializeField] private Color _clean = new Color(0.45f, 0.95f, 0.5f);
        [SerializeField] private Color _dirty = new Color(1f, 0.78f, 0.3f);
        [SerializeField] private Color _lost = new Color(1f, 0.38f, 0.32f);
        [Tooltip("Yazının yükselişi (m), ömrü (sn), boyu (m).")]
        [SerializeField] private Vector3 _rise = new Vector3(0.7f, 1.5f, 2.6f);

        [Header("Adımlar")]
        [SerializeField] private StepSettings _steps = new StepSettings { WalkStride = 0.78f, RunStride = 1.25f, RunSpeed = 4.6f, MinSpeed = 0.35f, MaxJump = 1.5f };
        [Tooltip("Gazinonun halısı bu z'den sonra başlar (m).")]
        [SerializeField] private float _carpetFromZ = 14.05f;
        [Tooltip("Oyuncunun kendi adımı, başkasına göre.")]
        [SerializeField, Range(0f, 1f)] private float _ownStepVolume = 0.55f;

        [Header("Konuşma")]
        [Tooltip("Hecelerin arası (sn).")]
        [SerializeField, Min(0.03f)] private float _syllableSeconds = 0.095f;
        [SerializeField, Range(1, 40)] private int _maxSyllables = 14;
        [Tooltip("En kalın ve en ince karakterin perdesi.")]
        [SerializeField] private Vector2 _voicePitch = new Vector2(0.72f, 1.55f);

        [Header("Vuruş")]
        [SerializeField, Range(0, 40)] private int _hitStars = 7;
        [SerializeField, Range(0, 40)] private int _fallDust = 14;

        public float MergeSeconds => _mergeSeconds;
        public Vector3 Rise => _rise;
        public StepSettings Steps => _steps;
        public float CarpetFromZ => _carpetFromZ;
        public float OwnStepVolume => _ownStepVolume;
        public float SyllableSeconds => _syllableSeconds;
        public int MaxSyllables => _maxSyllables;
        public Vector2 VoicePitch => _voicePitch;
        public int HitStars => _hitStars;
        public int FallDust => _fallDust;

        public CueLook Look(FeedbackCue cue)
        {
            foreach (var look in _cues)
            {
                if (look.Cue == cue)
                {
                    return look;
                }
            }

            return null;
        }

        public Color MoneyColor(FeedbackCue cue) => cue == FeedbackCue.MoneyLost ? _lost : cue == FeedbackCue.CleanIncome ? _clean : _dirty;

#if UNITY_EDITOR
        public void EditorSetCues(CueLook[] cues) => _cues = cues;
#endif
    }
}
