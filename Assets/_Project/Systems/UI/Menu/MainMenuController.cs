using System.Collections.Generic;
using MrWashee.Save;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>
    /// Ana menü düğmelerini sahnelere bağlar. Düğmelerin OnClick'i bu sınıfın public metotlarını çağırır.
    /// Kayıt varsa "Oyna" "Yeni oyun" olur ve "Devam et" listesi görünür (<see cref="MainMenuModel"/>).
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private SceneFlowConfig _flow;
        [SerializeField] private MainMenuConfig _config;
        [SerializeField] private SaveConfig _saveConfig;

        [Tooltip("\"Oyna\" / \"Yeni oyun\" düğmesinin metni.")]
        [SerializeField] private LocalizeStringEvent _primaryLabel;

        [SerializeField] private GameObject _continueButton;
        [SerializeField] private GameObject _continuePanel;
        [SerializeField] private Transform _continueListRoot;

        [Tooltip("Liste satırı kalıbı (pasif); her oyun için kopyalanır.")]
        [SerializeField] private Button _continueEntryTemplate;

        private readonly List<(TMP_Text Label, ContinueEntry Entry)> _rows = new List<(TMP_Text, ContinueEntry)>();
        private SaveRuntime _save;

        private void Start()
        {
            // Mekân önizlemesinden dönünce fare kilitli kalmasın.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _save = SaveRuntimeHost.EnsureCreated(_saveConfig);
            _save.ClearSelection();
            Refresh();
        }

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        /// <summary>"Oyna" / "Yeni oyun": yeni oyun seçilir, lobiye gidilir.</summary>
        public void OpenLobby()
        {
            _save?.StartNew();
            Run(MenuAction.OpenLobby);
        }

        /// <summary>"Devam et": oyun listesini açar/kapatır.</summary>
        public void ToggleContinueList() => _continuePanel.SetActive(!_continuePanel.activeSelf);

        public void ExploreVenue() => Run(MenuAction.ExploreVenue);

        public void Quit() => Run(MenuAction.Quit);

        private void Continue(ContinueEntry entry)
        {
            if (_save.TryContinue(entry.RunId) == SaveReadStatus.Ok)
            {
                Run(MenuAction.OpenLobby);
                return;
            }

            // Liste açıldıktan sonra kayıt bozulduysa/silindiyse listeyi yenile.
            Refresh();
        }

        private void Refresh()
        {
            var entries = MainMenuModel.BuildContinueList(_save.ListContinuable(), _save.GameBuild,
                _config.MaxContinueEntries);

            _primaryLabel.StringReference.TableEntryReference = MainMenuModel.PrimaryButtonKey(entries.Count);
            _continueButton.SetActive(entries.Count > 0);
            _continuePanel.SetActive(false);

            foreach (var row in _rows)
            {
                Destroy(row.Label.GetComponentInParent<Button>().gameObject);
            }

            _rows.Clear();
            foreach (var entry in entries)
            {
                var button = Instantiate(_continueEntryTemplate, _continueListRoot);
                button.gameObject.SetActive(true);
                var captured = entry;
                button.onClick.AddListener(() => Continue(captured));
                _rows.Add((button.GetComponentInChildren<TMP_Text>(true), entry));
            }

            RenderRows();
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale _) => RenderRows();

        private void RenderRows()
        {
            foreach (var row in _rows)
            {
                row.Label.text = MainMenuModel.FormatEntry(Loc.Get(LocTables.UI, row.Entry.TextKey), row.Entry);
            }
        }

        private void Run(MenuAction action)
        {
            if (action == MenuAction.Quit)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }

            SceneManager.LoadScene(_flow.SceneFor(action));
        }
    }
}
