using MrWashee.Player;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>
    /// Nişangâh ve etkileşim ipucu (docs/21, #178). Yalnızca yerel oyuncuyu okur, oyun durumuna dokunmaz.
    /// Fare serbestken (defter, bilgisayar, menü) ya da oyuncu yerdeyken gizlidir.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        private const string MouseLeftKey = "player.key.mouse_left";
        private const float SearchSeconds = 0.5f;

        [SerializeField] private HudConfig _config;
        [SerializeField] private Image _reticle;
        [SerializeField] private CanvasGroup _prompt;
        [SerializeField] private RectTransform _promptBody;
        [SerializeField] private TMP_Text _note;
        [SerializeField] private HudHintView[] _hints = new HudHintView[0];

        private readonly HudPrompt _model = new HudPrompt();
        private PlayerInteractor _interactor;
        private PlayerGrabber _grabber;
        private PlayerInputReader _input;
        private HudSituation _situation;
        private string _promptKey;
        private bool _stale = true;
        private bool _wheelsStale;
        private ChoiceWheels _wheels;
        private System.Func<int, string> _slotLabel;
        private System.Func<string> _interactLabel;
        private float _searchIn;

        /// <summary>Şu anda gösterilen durum (test ve deneme için).</summary>
        public HudSituation Situation => _situation;

        private void Awake()
        {
            _prompt.alpha = 0f;
            _reticle.enabled = false;
            _slotLabel = i => Label(_input.SlotAction(i));
            _interactLabel = () => Label(_input.InteractAction);
            _wheels = new ChoiceWheels(_config.Wheel);
        }

        private void OnDestroy() => _wheels?.Dispose();

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        private void OnLocaleChanged(Locale locale) => _stale = _wheelsStale = true;

        private void LateUpdate()
        {
            var visible = FindLocalPlayer() && _input.IsReading && !_input.Blocked && PlayerInputReader.HasFocus;
            var focused = visible ? Focused() : null;
            var held = visible ? _grabber.Held : null;
            var next = visible
                ? HudPrompt.Situation(held != null, held != null && held.IsMeleeWeapon,
                    _grabber.Target != null && !PlayerGrabber.CarriesByHold(_grabber.Target), focused != null,
                    _interactor.CarryTarget != null, _interactor.CanPutDown, _interactor.Menu.IsOpen)
                : HudSituation.None;
            var key = next == HudSituation.Interact || next == HudSituation.UseOrCarry ? focused.PromptKey
                : next == HudSituation.Holding && held.TryGetComponent<IHeldPrompt>(out var heldPrompt) ? heldPrompt.HeldPromptKey : null;
            _wheels.Tick(visible ? _interactor : null, _slotLabel, _interactLabel, _wheelsStale);
            _wheelsStale = false;
            var hint = next != HudSituation.None && next != HudSituation.Choosing && !(next == HudSituation.Interact && _wheels.OffersFocused);
            if (hint && (_stale || next != _situation || key != _promptKey))
            {
                Draw(next, key);
            }

            _situation = next;
            _promptKey = key;
            Animate(visible, hint);
        }

        private void Draw(HudSituation situation, string key)
        {
            _stale = false;
            _model.Fill(situation, key, Label(_input.InteractAction), Label(_input.PunchAction), k => Loc.Get(LocTables.UI, k));
            _note.text = _model.Note;
            _note.gameObject.SetActive(_model.Note.Length > 0);
            for (var i = 0; i < _hints.Length; i++)
            {
                if (i < _model.Hints.Count)
                {
                    _hints[i].Show(_model.Hints[i]);
                }
                else
                {
                    _hints[i].Hide();
                }
            }

            _prompt.alpha = Mathf.Min(_prompt.alpha, 0.35f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_promptBody);
        }

        private void Animate(bool visible, bool active)
        {
            var step = _config.FadeSpeed * Time.unscaledDeltaTime;
            _prompt.alpha = Mathf.MoveTowards(_prompt.alpha, active ? 1f : 0f, step);
            _promptBody.localScale = Vector3.one * Mathf.Lerp(_config.PopFrom, 1f, _prompt.alpha);

            _reticle.enabled = visible;
            var blend = 1f - Mathf.Exp(-step);
            var size = active ? _config.ReticleActiveSize : _config.ReticleSize;
            _reticle.rectTransform.sizeDelta = Vector2.Lerp(_reticle.rectTransform.sizeDelta, new Vector2(size, size), blend);
            _reticle.color = Color.Lerp(_reticle.color, active ? _config.ReticleActiveColor : _config.ReticleColor, blend);
        }

        /// <summary>Bakılan nesne az önce yok olduysa (Unity null) yok sayılır.</summary>
        private IInteractable Focused()
        {
            var focused = _interactor.Focused;
            return focused is Object unityObject && unityObject == null ? null : focused;
        }

        private static string Label(InputAction action)
        {
            if (action == null || action.controls.Count == 0)
            {
                return "?";
            }

            var control = action.controls[0];
            return control.device is Mouse && control.name == "leftButton"
                ? Loc.Get(LocTables.UI, MouseLeftKey)
                : control.displayName.ToUpperInvariant();
        }

        private bool FindLocalPlayer()
        {
            if (_interactor != null)
            {
                return true;
            }

            _searchIn -= Time.unscaledDeltaTime;
            if (_searchIn > 0f)
            {
                return false;
            }

            _searchIn = SearchSeconds;
            foreach (var candidate in FindObjectsByType<PlayerInteractor>(FindObjectsSortMode.None))
            {
                if (candidate.IsOwner)
                {
                    _interactor = candidate;
                    _grabber = candidate.GetComponentInChildren<PlayerGrabber>();
                    _input = candidate.GetComponentInChildren<PlayerInputReader>();
                    return _grabber != null && _input != null;
                }
            }

            return false;
        }
    }
}
