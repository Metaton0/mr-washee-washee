using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>Düğmenin üstüne gelince hafif büyümesi, basınca küçülmesi. Görünüş; tıklamayı etkilemez.</summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField, Min(0.5f)] private float _hoverScale = 1.04f;
        [SerializeField, Min(0.5f)] private float _pressScale = 0.97f;
        [SerializeField, Min(1f)] private float _speed = 18f;

        /// <summary>Bir düğmeye basıldı (menü sesi).</summary>
        public static event System.Action Pressed;

        private Selectable _target;
        private bool _hover;
        private bool _press;
        private float _scale = 1f;

        private void Awake() => _target = GetComponent<Selectable>();

        private void OnDisable()
        {
            _hover = _press = false;
            _scale = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            var goal = !_target.IsInteractable() ? 1f : _press ? _pressScale : _hover ? _hoverScale : 1f;
            if (Mathf.Approximately(_scale, goal))
            {
                return;
            }

            _scale = Mathf.Lerp(goal, _scale, Mathf.Exp(-_speed * Time.unscaledDeltaTime));
            if (Mathf.Abs(_scale - goal) < 0.001f)
            {
                _scale = goal;
            }

            transform.localScale = new Vector3(_scale, _scale, 1f);
        }

        public void OnPointerEnter(PointerEventData eventData) => _hover = true;

        public void OnPointerExit(PointerEventData eventData) => _hover = _press = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            _press = true;
            if (_target.IsInteractable())
            {
                Pressed?.Invoke();
            }
        }

        public void OnPointerUp(PointerEventData eventData) => _press = false;

        // Klavyeyle gezinirken de büyür; fareyle tıklanan düğme büyük kalmaz.
        public void OnSelect(BaseEventData eventData) => _hover = eventData is AxisEventData;

        public void OnDeselect(BaseEventData eventData) => _hover = false;
    }
}
