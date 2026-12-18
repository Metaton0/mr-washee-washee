using System.Globalization;
using MrWashee.Shared;
using TMPro;
using UnityEngine;

namespace MrWashee.Cctv
{
    /// <summary>
    /// Monitördeyken ekranın üstündeki yazılar (greybox): kamera adı, tuş ipucu, işaretleme sonucu. Metinler <c>UI</c>
    /// tablosundan. Görüntünün kendisi kameradan gelir.
    /// </summary>
    public sealed class CctvScreenView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _cameraLabel;
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private TMP_Text _status;

        [Tooltip("Sonuç yazısı bu kadar sn görünür.")]
        [Min(0.1f)] [SerializeField] private float _statusSeconds = 2f;

        private float _statusUntil;

        private void Awake()
        {
            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        public void Show()
        {
            if (_root != null)
            {
                _root.SetActive(true);
            }

            if (_hint != null)
            {
                _hint.text = Loc.Get(LocTables.UI, "cctv.hint");
            }

            if (_status != null)
            {
                _status.text = string.Empty;
            }
        }

        public void Hide()
        {
            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        /// <param name="nameKey">Kamera adının metin anahtarı; boşsa "Kamera N".</param>
        public void ShowCamera(int index, int count, string nameKey)
        {
            if (_cameraLabel == null)
            {
                return;
            }

            var name = string.IsNullOrEmpty(nameKey)
                ? string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "cctv.camera"), index + 1)
                : Loc.Get(LocTables.UI, nameKey);
            _cameraLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "cctv.camera_label"),
                index + 1, count, name);
        }

        public void ShowStatus(string key)
        {
            if (_status == null)
            {
                return;
            }

            _status.text = Loc.Get(LocTables.UI, key);
            _statusUntil = Time.unscaledTime + _statusSeconds;
        }

        private void Update()
        {
            if (_status != null && _status.text.Length > 0 && Time.unscaledTime > _statusUntil)
            {
                _status.text = string.Empty;
            }
        }
    }
}
