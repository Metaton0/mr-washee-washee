using System;
using System.Globalization;
using MrWashee.Audio;
using MrWashee.Shared;

namespace MrWashee.UI
{
    /// <summary>
    /// Oyuncunun ayarları: sınırlar, saklama ve <see cref="GameSettings"/>'e yayma. Düz C#.
    /// Bozuk ya da sınır dışı kayıt varsayılana ya da sınıra çekilir.
    /// </summary>
    public sealed class SettingsModel
    {
        private const string Prefix = "settings.";

        private readonly ISettingsStore _store;
        private readonly float[] _volumes = new float[Enum.GetValues(typeof(MixerGroup)).Length];

        public SettingsModel(ISettingsStore store, SettingsRules rules)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            Rules = rules;
            Look = Read("look", 1f, rules.LookMin, rules.LookMax);
            Fov = Read("fov", rules.FovDefault, rules.FovMin, rules.FovMax);
            Subtitle = Read("subtitle", 1f, rules.SubtitleMin, rules.SubtitleMax);
            Shake = Read("shake", 1f, 0f, 1f);
            PushToTalk = _store.Read(Prefix + "ptt") == "1";
            KeyBindings = _store.Read(Prefix + "keys") ?? string.Empty;
            for (var i = 0; i < _volumes.Length; i++)
            {
                _volumes[i] = Read(VolumeKey((MixerGroup)i), rules.VolumeDefault, 0f, 1f);
            }
        }

        public SettingsRules Rules { get; }

        public float Look { get; private set; }

        public float Fov { get; private set; }

        public float Subtitle { get; private set; }

        public float Shake { get; private set; }

        public bool PushToTalk { get; private set; }

        /// <summary>Değiştirilen tuşlar (Input System'in JSON'u); boşsa varsayılan tuşlar.</summary>
        public string KeyBindings { get; private set; }

        /// <summary>Bir ses grubunun sürgüsü değişti (0-1).</summary>
        public event Action<MixerGroup, float> VolumeChanged;

        public float Volume(MixerGroup group) => _volumes[(int)group];

        public void SetLook(float value)
        {
            Look = Clamp(value, 1f, Rules.LookMin, Rules.LookMax);
            Write("look", Look);
            Publish();
        }

        public void SetFov(float value)
        {
            Fov = Clamp(value, Rules.FovDefault, Rules.FovMin, Rules.FovMax);
            Write("fov", Fov);
            Publish();
        }

        public void SetSubtitle(float value)
        {
            Subtitle = Clamp(value, 1f, Rules.SubtitleMin, Rules.SubtitleMax);
            Write("subtitle", Subtitle);
            Publish();
        }

        public void SetShake(float value)
        {
            Shake = Clamp(value, 1f, 0f, 1f);
            Write("shake", Shake);
            Publish();
        }

        public void SetPushToTalk(bool on)
        {
            PushToTalk = on;
            _store.Write(Prefix + "ptt", on ? "1" : "0");
            Publish();
        }

        public void SetKeyBindings(string json)
        {
            KeyBindings = json ?? string.Empty;
            _store.Write(Prefix + "keys", KeyBindings);
        }

        /// <summary>Ses sürgüsü. Arayüz sesleri efekt sürgüsüne uyar (docs/21 dört sürgü sayar).</summary>
        public void SetVolume(MixerGroup group, float value)
        {
            StoreVolume(group, value);
            if (group == MixerGroup.Sfx)
            {
                StoreVolume(MixerGroup.Ui, value);
            }
        }

        public void ResetToDefaults()
        {
            SetLook(1f);
            SetFov(Rules.FovDefault);
            SetSubtitle(1f);
            SetShake(1f);
            SetPushToTalk(false);
            SetKeyBindings(string.Empty);
            for (var i = 0; i < _volumes.Length; i++)
            {
                StoreVolume((MixerGroup)i, Rules.VolumeDefault);
            }
        }

        /// <summary>Bütün ayarları yeniden yayar (açılışta ve sahne yüklenince).</summary>
        public void ApplyAll()
        {
            Publish();
            for (var i = 0; i < _volumes.Length; i++)
            {
                VolumeChanged?.Invoke((MixerGroup)i, _volumes[i]);
            }
        }

        private void StoreVolume(MixerGroup group, float value)
        {
            _volumes[(int)group] = Clamp(value, Rules.VolumeDefault, 0f, 1f);
            Write(VolumeKey(group), _volumes[(int)group]);
            VolumeChanged?.Invoke(group, _volumes[(int)group]);
        }

        private void Publish() => GameSettings.Apply(new GameSettingsValues
        {
            LookScale = Look,
            FieldOfView = Fov,
            SubtitleScale = Subtitle,
            ShakeScale = Shake,
            PushToTalk = PushToTalk
        });

        private static string VolumeKey(MixerGroup group) => "volume." + group.ToString().ToLowerInvariant();

        private float Read(string key, float fallback, float min, float max) =>
            float.TryParse(_store.Read(Prefix + key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                ? Clamp(value, fallback, min, max)
                : fallback;

        private void Write(string key, float value) =>
            _store.Write(Prefix + key, value.ToString("R", CultureInfo.InvariantCulture));

        private static float Clamp(float value, float fallback, float min, float max) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
    }
}
