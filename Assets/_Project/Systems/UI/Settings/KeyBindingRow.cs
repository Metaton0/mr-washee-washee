using System;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>Tuş atama satırı: düğmeye bas, yeni tuşa bas. Esc vazgeçer.</summary>
    public sealed class KeyBindingRow : MonoBehaviour
    {
        [Tooltip("Player map'indeki action'ın adı.")]
        [SerializeField] private string _action;

        [Tooltip("Birleşik action'ın parçası (Move için up/down/left/right); değilse boş.")]
        [SerializeField] private string _part;

        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _key;

        private InputActionAsset _controls;
        private Action _changed;
        private InputActionRebindingExtensions.RebindingOperation _operation;

        public bool IsListening => _operation != null;

        public void Bind(InputActionAsset controls, Action changed)
        {
            _controls = controls;
            _changed = changed;
            Refresh();
        }

        public void Refresh()
        {
            if (_controls != null && TryFind(out var action, out var index))
            {
                _key.text = action.GetBindingDisplayString(index);
            }
        }

        public void Cancel() => _operation?.Cancel();

        private void Awake() => _button.onClick.AddListener(Listen);

        private void OnDisable() => Cancel();

        private void Listen()
        {
            if (_operation != null || _controls == null || !TryFind(out var action, out var index))
            {
                return;
            }

            _key.text = Loc.Get(LocTables.UI, "settings.keys.press");
            var wasEnabled = action.enabled;
            action.Disable();
            _operation = action.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Mouse>")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(_ => Finish(action, wasEnabled, true))
                .OnCancel(_ => Finish(action, wasEnabled, false))
                .Start();
        }

        private void Finish(InputAction action, bool enable, bool changed)
        {
            _operation.Dispose();
            _operation = null;
            if (enable)
            {
                action.Enable();
            }

            Refresh();
            if (changed)
            {
                _changed?.Invoke();
            }
        }

        private bool TryFind(out InputAction action, out int index)
        {
            action = _controls.FindAction("Player/" + _action);
            index = -1;
            if (action == null)
            {
                return false;
            }

            for (var i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (string.IsNullOrEmpty(_part) ? !binding.isComposite && !binding.isPartOfComposite : binding.isPartOfComposite && binding.name == _part)
                {
                    index = i;
                    return true;
                }
            }

            return false;
        }
    }
}
