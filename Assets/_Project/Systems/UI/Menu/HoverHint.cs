using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MrWashee.UI
{
    /// <summary>İpucu: fare bu öğenin üstündeyken ekranın ipucu satırında açıklaması yazar.</summary>
    public sealed class HoverHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("UI tablosundaki anahtar.")]
        [SerializeField] private string _key;
        [SerializeField] private TMP_Text _label;

        private bool _shown;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _shown = true;
            _label.text = Loc.Get(LocTables.UI, _key);
        }

        public void OnPointerExit(PointerEventData eventData) => Clear();

        private void OnDisable() => Clear();

        private void Clear()
        {
            if (_shown && _label != null)
            {
                _label.text = string.Empty;
            }

            _shown = false;
        }
    }
}
