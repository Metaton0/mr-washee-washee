using System;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>
    /// Bakılan kişinin seçenek listesi (docs/21, öneri): her satırda tuşu ve ne olacağı; üstünde durulan satır öne çıkar,
    /// seçilemeyen satır soluktur. Yalnızca çizer; listeyi <see cref="ChoiceMenu"/> tutar.
    /// </summary>
    public sealed class HudChoiceView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _body;
        [SerializeField] private HudHintView[] _rows = new HudHintView[0];
        [SerializeField] private Image[] _plates = new Image[0];
        [SerializeField] private CanvasGroup[] _fades = new CanvasGroup[0];
        [SerializeField] private Color _plate = new Color(0.965f, 0.91f, 0.79f, 0.94f);
        [SerializeField] private Color _plateHighlighted = new Color(1f, 0.82f, 0.45f, 1f);
        [SerializeField, Range(0f, 1f)] private float _disabledAlpha = 0.6f;

        [Tooltip("Açılma/kapanma hızı (1/sn) ve açılırken başladığı ölçek.")]
        [SerializeField, Min(0.1f)] private float _fadeSpeed = 9f;
        [SerializeField, Range(0.5f, 1f)] private float _popFrom = 0.88f;

        private ChoiceMenu _menu;
        private bool _dirty;

        /// <summary>En çok kaç seçenek gösterebilir.</summary>
        public int Capacity => _rows.Length;

        private void Awake() => _group.alpha = 0f;

        private void OnDestroy() => Listen(null);

        /// <summary>Her karede çağrılır. <paramref name="menu"/> null ise liste kapanır.</summary>
        /// <param name="keyLabel">Satırın tuş adı (0'dan).</param>
        public void Show(ChoiceMenu menu, Func<int, string> keyLabel, bool redraw)
        {
            if (!ReferenceEquals(menu, _menu))
            {
                Listen(menu);
            }

            if (menu != null && (_dirty || redraw))
            {
                _dirty = false;
                Draw(menu, keyLabel);
            }

            _group.alpha = Mathf.MoveTowards(_group.alpha, menu != null ? 1f : 0f, _fadeSpeed * Time.unscaledDeltaTime);
            _body.localScale = Vector3.one * Mathf.Lerp(_popFrom, 1f, _group.alpha);
        }

        private void Listen(ChoiceMenu menu)
        {
            if (_menu != null)
            {
                _menu.Changed -= MarkDirty;
            }

            _menu = menu;
            _dirty = menu != null;
            if (_menu != null)
            {
                _menu.Changed += MarkDirty;
            }
        }

        private void MarkDirty() => _dirty = true;

        private void Draw(ChoiceMenu menu, Func<int, string> keyLabel)
        {
            for (var i = 0; i < _rows.Length; i++)
            {
                if (i >= menu.Choices.Count)
                {
                    _rows[i].Hide();
                    continue;
                }

                var choice = menu.Choices[i];
                _rows[i].Show(new HudHint(keyLabel(i), Loc.Get(LocTables.UI, choice.TextKey)));
                _plates[i].color = i == menu.Highlighted ? _plateHighlighted : _plate;
                _fades[i].alpha = choice.Enabled ? 1f : _disabledAlpha;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
        }
    }
}
