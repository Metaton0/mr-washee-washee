using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrWashee.Orders
{
    /// <summary>Tezgah bilgisayarında bir katalog satırı: ad, fiyat/süre, "Sipariş ver" düğmesi.</summary>
    public sealed class OrderTerminalRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _info;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _buttonLabel;

        public void Set(string itemName, string info, string buttonText, Action onClick)
        {
            if (_name != null)
            {
                _name.text = itemName;
            }

            if (_info != null)
            {
                _info.text = info;
            }

            if (_buttonLabel != null)
            {
                _buttonLabel.text = buttonText;
            }

            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(() => onClick?.Invoke());
            }
        }
    }
}
