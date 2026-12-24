using System;
using MrWashee.Player;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MrWashee.UI
{
    /// <summary>
    /// Tab defteri (docs/21): ekranın altından kalkar, tekerlekle sayfa çevrilir. Oyuncu yürüyebilir ama yumruk atamaz.
    /// </summary>
    public sealed class NotebookController : MonoBehaviour
    {
        [SerializeField] private RectTransform _paper;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _pageNumber;

        [Tooltip("Defterin kalkma süresi (sn).")]
        [SerializeField, Min(0.01f)] private float _raiseSeconds = 0.22f;

        [Tooltip("Açıkken yazıların yenilenme aralığı (sn).")]
        [SerializeField, Min(0.05f)] private float _refreshSeconds = 0.5f;

        private const float SearchSeconds = 0.5f;

        private readonly NotebookText _text = new NotebookText(Loc.Get);
        private Func<NotebookState> _state;
        private PlayerInputReader _input;
        private float _raised;
        private float _next;
        private float _searchIn;

        public bool IsOpen { get; private set; }

        public NotebookPage Page { get; private set; }

        /// <summary>Oturum kurulunca: defterin göstereceği bilgiyi veren kaynak.</summary>
        public void Bind(Func<NotebookState> state) => _state = state;

        public void SetOpen(bool open)
        {
            IsOpen = open && _state != null;
            _next = 0f;
            if (_input != null)
            {
                _input.HandsBusy = IsOpen;
            }
        }

        public void Turn(int step)
        {
            Page = NotebookText.Turn(Page, step);
            Draw();
        }

        private void Awake() => Place();

        private void OnDisable() => SetOpen(false);

        private void Update()
        {
            if (FindLocalPlayer())
            {
                if (_input.NotebookPressedThisFrame)
                {
                    SetOpen(!IsOpen);
                }
                else if (IsOpen && (_input.Blocked || !_input.IsReading))
                {
                    SetOpen(false); // Yere düşen oyuncunun elinden defter de düşer.
                }

                var wheel = IsOpen && PlayerInputReader.HasFocus && Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
                if (Mathf.Abs(wheel) > 0.01f)
                {
                    Turn(wheel < 0f ? 1 : -1);
                }
            }

            _raised = Mathf.MoveTowards(_raised, IsOpen ? 1f : 0f, Time.unscaledDeltaTime / _raiseSeconds);
            Place();
            if (IsOpen && Time.unscaledTime >= _next)
            {
                Draw();
            }
        }

        private void Draw()
        {
            if (_state == null)
            {
                return;
            }

            _next = Time.unscaledTime + _refreshSeconds;
            _title.text = _text.Title(Page);
            _body.text = _text.Body(Page, _state());
            _pageNumber.text = ((int)Page + 1) + " / " + NotebookText.PageCount;
        }

        private void Place()
        {
            var eased = Mathf.SmoothStep(0f, 1f, _raised);
            _paper.gameObject.SetActive(_raised > 0f);
            _paper.anchoredPosition = new Vector2(_paper.anchoredPosition.x, Mathf.Lerp(-_paper.rect.height, 0f, eased));
        }

        private bool FindLocalPlayer()
        {
            if (_input != null)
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
                    _input = candidate.GetComponentInChildren<PlayerInputReader>();
                }
            }

            return _input != null;
        }
    }
}
