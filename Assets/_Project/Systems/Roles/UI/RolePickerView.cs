using System;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MrWashee.Roles
{
    /// <summary>
    /// Lobi panelinde 5 rol düğmesi (greybox). Boş rol seçilir; dolu rolün düğmesi kapalı ve sahibi yazar;
    /// kendi rolün vurgulu, basınca bırakılır. İstek reddedilirse kısa uyarı. Metinler <see cref="Loc"/> ile UI tablosundan.
    /// Rol servisi (<see cref="RoleNetworkService"/>) host oturumu açınca ağda doğar; burası onu sahnede arar.
    /// &gt; Öneri: düzen geçici, görsel stil seçilince değişir.
    /// </summary>
    public sealed class RolePickerView : MonoBehaviour
    {
        [Tooltip("docs/02 sırasıyla 5 rol; düğmelerle aynı sırada.")]
        [SerializeField] private RoleDefinition[] _roles = new RoleDefinition[0];
        [SerializeField] private Button[] _buttons = new Button[0];
        [SerializeField] private TMP_Text _warning;
        [SerializeField] private Color _freeColor = new Color(1f, 1f, 1f, 0.15f);
        [SerializeField] private Color _mineColor = new Color(0.95f, 0.75f, 0.2f, 0.6f);
        [SerializeField] private Color _takenColor = new Color(1f, 1f, 1f, 0.05f);
        [SerializeField] private Color _textColor = Color.white;
        [Tooltip("Seçtiğin rolün yazısı; vurgulu zeminin üstünde okunmalı.")]
        [SerializeField] private Color _mineTextColor = Color.black;
        [SerializeField, Min(0f)] private float _warningSeconds = 2.5f;

        private RoleNetworkService _service;
        private float _warningUntil;

        private void Awake()
        {
            for (var i = 0; i < _buttons.Length; i++)
            {
                var index = i;
                _buttons[i].onClick.AddListener(() => OnClicked(index));
            }

            SetWarning(false);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            Render();
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            Detach();
        }

        private void Update()
        {
            if (_service == null)
            {
                // Servis host'ta oturum açılınca, istemcide ağdan gelince doğar.
                var found = FindFirstObjectByType<RoleNetworkService>();
                if (found != null)
                {
                    Attach(found);
                }
            }

            if (_warning != null && _warning.gameObject.activeSelf && Time.unscaledTime > _warningUntil)
            {
                SetWarning(false);
            }
        }

        private void Attach(RoleNetworkService service)
        {
            _service = service;
            _service.RolesUpdated += Render;
            _service.ClaimRejected += OnClaimRejected;
            Render();
        }

        private void Detach()
        {
            if (_service == null)
            {
                return;
            }

            _service.RolesUpdated -= Render;
            _service.ClaimRejected -= OnClaimRejected;
            _service = null;
        }

        private void OnClicked(int index)
        {
            if (_service == null || index >= _roles.Length || _roles[index] == null)
            {
                return;
            }

            var role = _roles[index].Role;
            var hasLocal = _service.TryGetLocalPlayer(out var local);
            var state = RoleSlotView.StateOf(_service, role, hasLocal, local, out _);
            if (state == RoleSlotState.Mine)
            {
                _service.ReleaseRole();
            }
            else if (state == RoleSlotState.Free)
            {
                _service.RequestRole(role);
            }
        }

        private void OnClaimRejected(RoleId role, ClaimResult result)
        {
            if (_warning == null)
            {
                return;
            }

            _warning.text = Loc.Get(LocTables.UI, "roles.status.taken");
            _warningUntil = Time.unscaledTime + _warningSeconds;
            SetWarning(true);
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale _) => Render();

        private void Render()
        {
            if (_service == null && !isActiveAndEnabled)
            {
                return;
            }

            var local = default(PlayerId);
            var hasLocal = _service != null && _service.TryGetLocalPlayer(out local);
            var count = Math.Min(_roles.Length, _buttons.Length);
            for (var i = 0; i < count; i++)
            {
                var definition = _roles[i];
                var button = _buttons[i];
                if (definition == null || button == null)
                {
                    continue;
                }

                var state = RoleSlotView.StateOf(_service, definition.Role, hasLocal, local, out var owner);
                // Kendi kimliği gelmeden (bağlantı hazır değilken) istek gidemez; düğme de basılamaz görünür.
                button.interactable = hasLocal && RoleSlotView.IsInteractable(state);
                var image = button.targetGraphic as Image;
                if (image != null)
                {
                    image.color = state == RoleSlotState.Mine ? _mineColor : state == RoleSlotState.Taken ? _takenColor : _freeColor;
                }

                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = LabelFor(definition, state, owner);
                    label.color = state == RoleSlotState.Mine ? _mineTextColor : _textColor;
                }
            }
        }

        private static string LabelFor(RoleDefinition definition, RoleSlotState state, PlayerId owner)
        {
            var name = Loc.Get(LocTables.UI, definition.NameKey);
            switch (state)
            {
                case RoleSlotState.Mine:
                    return name + "\n<size=70%>" + Loc.Get(LocTables.UI, "roles.picker.you") + "</size>";
                case RoleSlotState.Taken:
                    return name + "\n<size=70%>" +
                           string.Format(Loc.Get(LocTables.UI, "roles.picker.player"), RoleSlotView.DisplayNumber(owner)) +
                           "</size>";
                default:
                    return name;
            }
        }

        private void SetWarning(bool visible)
        {
            if (_warning != null)
            {
                _warning.gameObject.SetActive(visible);
            }
        }
    }
}
