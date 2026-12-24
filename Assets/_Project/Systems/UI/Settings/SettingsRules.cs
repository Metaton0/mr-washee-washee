namespace MrWashee.UI
{
    /// <summary>Ayarların sınırları ve varsayılanları. Düz C#.</summary>
    public readonly struct SettingsRules
    {
        public SettingsRules(float lookMin, float lookMax, float fovMin, float fovMax, float fovDefault, float volumeDefault,
            float subtitleMin = 0.8f, float subtitleMax = 1.6f)
        {
            LookMin = lookMin;
            LookMax = lookMax;
            FovMin = fovMin;
            FovMax = fovMax;
            FovDefault = fovDefault;
            VolumeDefault = volumeDefault;
            SubtitleMin = subtitleMin;
            SubtitleMax = subtitleMax;
        }

        public float LookMin { get; }

        public float LookMax { get; }

        public float FovMin { get; }

        public float FovMax { get; }

        public float FovDefault { get; }

        public float VolumeDefault { get; }

        public float SubtitleMin { get; }

        public float SubtitleMax { get; }
    }
}
