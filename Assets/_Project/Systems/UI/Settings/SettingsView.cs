using System.Globalization;
using System.Linq;
using MrWashee.Audio;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>Ayar ekranı (docs/21): sürgüleri, düğmeleri ve tuş atamayı <see cref="SettingsModel"/>'e bağlar.</summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] private SettingsApplier _applier;
        [SerializeField] private GameObject _panel;
        [SerializeField] private InputActionAsset _controls;

        [SerializeField] private Slider _look;
        [SerializeField] private TMP_Text _lookValue;
        [SerializeField] private Slider _fov;
        [SerializeField] private TMP_Text _fovValue;
        [SerializeField] private Slider _subtitle;
        [SerializeField] private TMP_Text _subtitleValue;
        [SerializeField] private Slider _shake;
        [SerializeField] private TMP_Text _shakeValue;

        [Tooltip("Sırayla: müzik, efekt, ortam, sesli sohbet.")]
        [SerializeField] private Slider[] _volumes = new Slider[4];
        [SerializeField] private TMP_Text[] _volumeValues = new TMP_Text[4];

        [SerializeField] private Toggle _pushToTalk;
        [SerializeField] private KeyBindingRow[] _keys = new KeyBindingRow[0];
        [SerializeField] private Button _turkish;
        [SerializeField] private Button _english;
        [SerializeField] private Button _reset;
        [SerializeField] private Button _back;

        private static readonly MixerGroup[] Groups = { MixerGroup.Music, MixerGroup.Sfx, MixerGroup.Ambience, MixerGroup.Voice };

        private int _keyFrame = -1;

        public bool IsOpen => _panel.activeSelf;

        /// <summary>Bu karenin Esc'i tuş atamadan vazgeçmek için kullanıldı mı?</summary>
        public bool UsedEscape(int frame) => _keyFrame == frame;

        public void Open()
        {
            Draw();
            _panel.SetActive(true);
        }

        public void Close() => _panel.SetActive(false);

        private void Awake()
        {
            var model = _applier.Model;
            Range(_look, model.Rules.LookMin, model.Rules.LookMax);
            Range(_fov, model.Rules.FovMin, model.Rules.FovMax);
            _fov.wholeNumbers = true;
            Range(_subtitle, model.Rules.SubtitleMin, model.Rules.SubtitleMax);
            Range(_shake, 0f, 1f);
            _subtitle.onValueChanged.AddListener(v => Set(() => model.SetSubtitle(v)));
            _shake.onValueChanged.AddListener(v => Set(() => model.SetShake(v)));
            _look.onValueChanged.AddListener(v => Set(() => model.SetLook(v)));
            _fov.onValueChanged.AddListener(v => Set(() => model.SetFov(v)));
            for (var i = 0; i < _volumes.Length; i++)
            {
                var group = Groups[i];
                Range(_volumes[i], 0f, 1f);
                _volumes[i].onValueChanged.AddListener(v => Set(() => model.SetVolume(group, v)));
            }

            _pushToTalk.onValueChanged.AddListener(v => Set(() => model.SetPushToTalk(v)));
            _turkish.onClick.AddListener(() => LocalizationBootstrap.Controller?.Change(LanguageCodes.Turkish));
            _english.onClick.AddListener(() => LocalizationBootstrap.Controller?.Change(LanguageCodes.English));
            _reset.onClick.AddListener(ResetAll);
            _back.onClick.AddListener(Close);
            LoadKeys(model.KeyBindings);
            foreach (var key in _keys)
            {
                key.Bind(_controls, OnKeyChanged);
            }

            _panel.SetActive(false);
        }

        private void Update()
        {
            if (IsOpen && _keys.Any(k => k.IsListening))
            {
                _keyFrame = Time.frameCount + 1; // Vazgeçiren Esc bir sonraki karede de ekranı kapatmasın.
            }
        }

        private void OnKeyChanged() => _applier.Model.SetKeyBindings(_controls.SaveBindingOverridesAsJson());

        private void ResetAll()
        {
            _applier.Model.ResetToDefaults();
            LoadKeys(string.Empty);
            Draw();
        }

        private void LoadKeys(string json)
        {
            _controls.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(json))
            {
                _controls.LoadBindingOverridesFromJson(json);
            }
        }

        private void Set(System.Action change)
        {
            change();
            Labels();
        }

        private void Draw()
        {
            var model = _applier.Model;
            _look.SetValueWithoutNotify(model.Look);
            _fov.SetValueWithoutNotify(model.Fov);
            _subtitle.SetValueWithoutNotify(model.Subtitle);
            _shake.SetValueWithoutNotify(model.Shake);
            for (var i = 0; i < _volumes.Length; i++)
            {
                _volumes[i].SetValueWithoutNotify(model.Volume(Groups[i]));
            }

            _pushToTalk.SetIsOnWithoutNotify(model.PushToTalk);
            foreach (var key in _keys)
            {
                key.Refresh();
            }

            Labels();
        }

        private void Labels()
        {
            var model = _applier.Model;
            _lookValue.text = model.Look.ToString("0.0", CultureInfo.InvariantCulture) + "×";
            _fovValue.text = Mathf.RoundToInt(model.Fov) + "°";
            _subtitleValue.text = Percent(model.Subtitle);
            _shakeValue.text = Percent(model.Shake);
            for (var i = 0; i < _volumeValues.Length; i++)
            {
                _volumeValues[i].text = Percent(model.Volume(Groups[i]));
            }
        }

        private static string Percent(float value) => Mathf.RoundToInt(value * 100f).ToString(CultureInfo.InvariantCulture);

        private static void Range(Slider slider, float min, float max)
        {
            slider.minValue = min;
            slider.maxValue = max;
        }
    }
}
