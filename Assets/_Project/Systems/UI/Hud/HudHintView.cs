using TMPro;
using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>Tek ipucu satırı: tuş kutucuğu ve yazısı.</summary>
    public sealed class HudHintView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _key;
        [SerializeField] private TMP_Text _text;

        public void Show(HudHint hint)
        {
            _key.text = hint.Key;
            _text.text = hint.Text;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
