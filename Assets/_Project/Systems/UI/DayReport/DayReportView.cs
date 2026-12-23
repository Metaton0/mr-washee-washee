using System.Collections.Generic;
using System.Globalization;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>
    /// Defteri çizer. Rakamları değiştirmez, yalnızca yazar; metinler <c>UI</c> ve <c>Ledger</c> tablolarından.
    /// Öneri: greybox; masadaki defter ve kameranın inmesi (docs/21) oyun oturumu kurulunca.
    /// </summary>
    public sealed class DayReportView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private Transform _content;

        [Tooltip("Bölüm başlığı kalıbı (pasif).")]
        [SerializeField] private TMP_Text _sectionTemplate;

        [Tooltip("Kalem satırı kalıbı (pasif).")]
        [SerializeField] private TMP_Text _rowTemplate;

        [SerializeField] private TMP_Text _cleanBalance;
        [SerializeField] private TMP_Text _dirtyBalance;
        [SerializeField] private Button _continueButton;
        [SerializeField] private GameObject _waitingForHost;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private DayReport _report;
        private bool _canConfirm;

        public Button ContinueButton => _continueButton;

        private void Awake() => _root.SetActive(false);

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        /// <summary>Defteri gösterir. <paramref name="canConfirm"/>: host'ta "Devam", istemcide "Host bekleniyor".</summary>
        public void Show(DayReport report, bool canConfirm)
        {
            _report = report;
            _canConfirm = canConfirm;
            _root.SetActive(true);
            Render();
        }

        public void Hide()
        {
            _report = null;
            _root.SetActive(false);
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale _)
        {
            if (_report != null)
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
            _title.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "report.title"), _report.Day);

            if (_report.Sections.Count == 0)
            {
                Spawn(_rowTemplate, Loc.Get(LocTables.UI, "report.empty"));
            }

            foreach (var section in _report.Sections)
            {
                Spawn(_sectionTemplate, Loc.Get(LocTables.Ledger, section.TitleKey));
                foreach (var row in section.Rows)
                {
                    Spawn(_rowTemplate, RowText(row));
                }
            }

            if (_report.Suspicion.HasValue)
            {
                Spawn(_rowTemplate, Amount("report.suspicion", _report.Suspicion.Value));
            }

            if (_report.UpcomingBribe > 0)
            {
                Spawn(_rowTemplate, Amount("report.bribe.next", _report.UpcomingBribe));
            }

            if (_report.DebtDaysLeft > 0)
            {
                Spawn(_rowTemplate, DebtLine(_report.DebtDaysLeft, _report.DebtAmount));
            }

            _cleanBalance.text = Amount("report.balance.clean", _report.CleanBalance);
            _dirtyBalance.text = Amount("report.balance.dirty", _report.DirtyBalance);
            _continueButton.gameObject.SetActive(_canConfirm);
            _waitingForHost.SetActive(!_canConfirm);
        }

        private static string RowText(DayReportRow row)
        {
            var kind = Loc.Get(LocTables.UI, row.Kind == MoneyKind.Clean ? "report.kind.clean" : "report.kind.dirty");
            var name = Loc.Get(LocTables.Ledger, "category." + row.Category);
            var amounts = new List<string>(2);
            if (row.Income > 0)
            {
                amounts.Add(string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "report.amount.income"), row.Income));
            }

            if (row.Expense > 0)
            {
                amounts.Add(string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "report.amount.expense"), row.Expense));
            }

            return string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "report.row"), name, kind,
                string.Join("  ", amounts));
        }

        private static string Amount(string key, int value) =>
            string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, key), value);

        private static string DebtLine(int daysLeft, int amount) =>
            string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "report.debt.next"), daysLeft, amount);

        private void Spawn(TMP_Text template, string text)
        {
            var label = Instantiate(template, _content);
            label.gameObject.SetActive(true);
            label.text = text;
            _spawned.Add(label.gameObject);
        }
    }
}
