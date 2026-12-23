using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>
    /// Gün sonu gazetesini çizer (docs/27): başlık, manşet, ödül satırları, "Geç" ve "Fotoğraf". Rakam üretmez,
    /// yalnızca yazar. Açılırken gazete dönerek büyür (basılma). Fotoğraf <c>persistentDataPath/Screenshots/</c>'a kaydedilir.
    /// Öneri: greybox; dış çizgili (outline) dil yalnızca bu ekranda (docs/12).
    /// </summary>
    public sealed class DayAwardsView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;

        [Tooltip("Basılma animasyonunda dönüp büyüyen gazete kağıdı.")]
        [SerializeField] private RectTransform _paper;

        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _headline;
        [SerializeField] private Transform _rows;

        [Tooltip("Ödül satırı kalıbı (pasif).")]
        [SerializeField] private TMP_Text _rowTemplate;

        [Tooltip("Ödül yoksa görünen satır.")]
        [SerializeField] private TMP_Text _empty;

        [SerializeField] private Button _skipButton;
        [SerializeField] private TMP_Text _skipLabel;
        [SerializeField] private Button _photoButton;
        [SerializeField] private TMP_Text _photoLabel;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private DayAwardsReady? _awards;
        private float _printSeconds;
        private float _printElapsed;

        public Button SkipButton => _skipButton;

        public Button PhotoButton => _photoButton;

        private void Awake() => _root.SetActive(false);

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        /// <summary>Gazeteyi gösterir; <paramref name="printSeconds"/> basılma animasyonu süresi (0 = animasyonsuz).</summary>
        public void Show(DayAwardsReady awards, float printSeconds)
        {
            _awards = awards;
            _printSeconds = Mathf.Max(0f, printSeconds);
            _printElapsed = 0f;
            _root.SetActive(true);
            Render();
            ApplyPrint();

            // Klavye/gamepad: "Geç" seçili gelir.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_skipButton.gameObject);
            }
        }

        public void Hide()
        {
            _awards = null;
            _root.SetActive(false);
        }

        /// <summary>Ekran görüntüsünü kaydeder; dosya yolunu döner.</summary>
        public string SavePhoto()
        {
            var folder = Path.Combine(Application.persistentDataPath, "Screenshots");
            Directory.CreateDirectory(folder);
            var day = _awards.HasValue ? _awards.Value.DayNumber : 0;
            var path = Path.Combine(folder, string.Format(CultureInfo.InvariantCulture, "day{0}_{1:yyyyMMdd_HHmmss}.png", day, DateTime.Now));
            ScreenCapture.CaptureScreenshot(path);
            return path;
        }

        private void Update()
        {
            if (_awards.HasValue && _printElapsed < _printSeconds)
            {
                _printElapsed += Time.unscaledDeltaTime;
                ApplyPrint();
            }
        }

        private void ApplyPrint()
        {
            if (_paper == null)
            {
                return;
            }

            var t = _printSeconds <= 0f ? 1f : Mathf.Clamp01(_printElapsed / _printSeconds);
            var ease = 1f - (1f - t) * (1f - t) * (1f - t);
            _paper.localScale = Vector3.one * Mathf.LerpUnclamped(0.05f, 1f, ease);
            _paper.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(720f, -3f, ease));
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale _)
        {
            if (_awards.HasValue)
            {
                Render();
            }
        }

        private void Render()
        {
            foreach (var go in _spawned)
            {
                Destroy(go);
            }

            _spawned.Clear();
            var awards = _awards.Value;
            _title.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, DayAwardsText.TitleKey), awards.DayNumber);
            _headline.text = Loc.Get(LocTables.Ledger, awards.HeadlineKey);
            _skipLabel.text = Loc.Get(LocTables.UI, DayAwardsText.SkipKey);
            _photoLabel.text = Loc.Get(LocTables.UI, DayAwardsText.PhotoKey);

            _empty.gameObject.SetActive(awards.Awards.Count == 0);
            _empty.text = Loc.Get(LocTables.UI, DayAwardsText.EmptyKey);
            foreach (var award in awards.Awards)
            {
                var row = Instantiate(_rowTemplate, _rows);
                row.text = DayAwardsText.Row(award);
                row.gameObject.SetActive(true);
                _spawned.Add(row.gameObject);
            }
        }
    }
}
