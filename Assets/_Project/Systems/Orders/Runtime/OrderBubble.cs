using MrWashee.Characters;
using TMPro;
using UnityEngine;

namespace MrWashee.Orders
{
    /// <summary>Kuryenin sözü ve açılan paketten ne çıktığı: bir süre görünen, kameraya dönen balon. Yalnızca görünüş.</summary>
    public sealed class OrderBubble : MonoBehaviour
    {
        private TMP_Text _text;
        private Camera _camera;
        private float _ends;
        private bool _temporary;

        public string Shown => _text != null && _text.gameObject.activeSelf ? _text.text : string.Empty;

        /// <summary>Kişinin başının üstünde.</summary>
        public static OrderBubble Over(GameObject person, string text, float height, OrdersConfig config)
        {
            if (!person.TryGetComponent<OrderBubble>(out var bubble))
            {
                bubble = person.AddComponent<OrderBubble>();
            }

            bubble.Show(text, height, config);
            return bubble;
        }

        /// <summary>Bir yerin üstünde; süresi bitince kendini siler.</summary>
        public static OrderBubble At(Vector3 point, string text, float height, OrdersConfig config)
        {
            var bubble = new GameObject("OrderBubble").AddComponent<OrderBubble>();
            bubble._temporary = true;
            bubble.transform.position = point;
            bubble.Show(text, height, config);
            return bubble;
        }

        private void Show(string text, float height, OrdersConfig config)
        {
            if (_text == null)
            {
                _text = SpeechBubble.Create(transform, height, config.SpeechSize, config.SpeechFont, config.SpeechBubble);
            }

            _text.text = text;
            _ends = Time.time + config.SpeechSeconds;
            _text.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_text == null || !_text.gameObject.activeSelf)
            {
                return;
            }

            if (Time.time >= _ends)
            {
                _text.gameObject.SetActive(false);
                if (_temporary)
                {
                    Destroy(gameObject);
                }

                return;
            }

            _camera = _camera != null ? _camera : Camera.main;
            if (_camera != null)
            {
                _text.transform.rotation = Quaternion.LookRotation(_text.transform.position - _camera.transform.position);
            }
        }
    }
}
