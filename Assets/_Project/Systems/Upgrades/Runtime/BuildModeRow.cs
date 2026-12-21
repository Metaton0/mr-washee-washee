using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrWashee.Upgrades
{
    /// <summary>Build ekranında bir satır: ad, bilgi, en fazla iki düğme (greybox).</summary>
    public sealed class BuildModeRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _info;
        [SerializeField] private Button _first;
        [SerializeField] private TextMeshProUGUI _firstLabel;
        [SerializeField] private Button _second;
        [SerializeField] private TextMeshProUGUI _secondLabel;

        public void Show(string name, string info)
        {
            if (_name != null)
            {
                _name.text = name;
            }

            if (_info != null)
            {
                _info.text = info;
            }

            SetButton(_first, _firstLabel, null, false, null);
            SetButton(_second, _secondLabel, null, false, null);
        }

        public void First(string label, bool interactable, UnityEngine.Events.UnityAction onClick) =>
            SetButton(_first, _firstLabel, label, interactable, onClick);

        public void Second(string label, bool interactable, UnityEngine.Events.UnityAction onClick) =>
            SetButton(_second, _secondLabel, label, interactable, onClick);

        private static void SetButton(Button button, TextMeshProUGUI label, string text, bool interactable,
            UnityEngine.Events.UnityAction onClick)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.gameObject.SetActive(text != null);
            if (text == null)
            {
                return;
            }

            button.interactable = interactable;
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            if (label != null)
            {
                label.text = text;
            }
        }
    }
}
