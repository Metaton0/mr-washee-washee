using System.Globalization;
using MrWashee.Audio;
using TMPro;
using UnityEngine;

namespace MrWashee.Feedback
{
    /// <summary>Tek bir olayın sesi, parçacığı ve yükselen para yazısı. Yalnızca görünüş.</summary>
    public sealed class FeedbackView : MonoBehaviour
    {
        [SerializeField] private FeedbackConfig _config;
        [SerializeField] private SfxPlayer _sfx;

        [Tooltip("Burst sırasıyla: Stars, Dust, Coins, Bills, Sparkle, Smoke.")]
        [SerializeField] private ParticleSystem[] _bursts;
        [SerializeField] private TextMeshPro[] _labels;

        private float[] _born;
        private Vector3[] _from;
        private int _next;
        private Camera _camera;

        public SfxPlayer Sfx => _sfx;

        private void Awake()
        {
            _born = new float[_labels.Length];
            _from = new Vector3[_labels.Length];
            foreach (var label in _labels)
            {
                label.gameObject.SetActive(false);
            }
        }

        public void Show(FeedbackCue cue, Vector3 position, int amount)
        {
            var look = _config.Look(cue);
            if (look == null)
            {
                return;
            }

            var point = position + Vector3.up * look.Height;
            _sfx.Play(look.Sound, point);
            Emit(look.Burst, point, look.Count);
            if (amount != 0)
            {
                Label(point, amount, _config.MoneyColor(cue));
            }
        }

        public void Emit(Burst burst, Vector3 point, int count)
        {
            var index = (int)burst - 1;
            if (index < 0 || index >= _bursts.Length || count <= 0)
            {
                return;
            }

            _bursts[index].transform.position = point;
            _bursts[index].Emit(count);
        }

        /// <summary>"+40 ₺": sayı ve para simgesi, çevrilecek söz yok.</summary>
        public static string Format(int amount) => (amount > 0 ? "+" : "−") + Mathf.Abs(amount).ToString(CultureInfo.InvariantCulture) + " ₺";

        private void Label(Vector3 point, int amount, Color color)
        {
            if (_labels.Length == 0)
            {
                return;
            }

            var label = _labels[_next];
            _from[_next] = point;
            _born[_next] = Time.time;
            _next = (_next + 1) % _labels.Length;
            label.text = Format(amount);
            label.color = color;
            label.transform.position = point;
            label.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_camera == null || !_camera.isActiveAndEnabled)
            {
                _camera = Camera.main;
            }

            var rise = _config.Rise;
            for (var i = 0; i < _labels.Length; i++)
            {
                var label = _labels[i];
                if (!label.gameObject.activeSelf)
                {
                    continue;
                }

                var t = (Time.time - _born[i]) / Mathf.Max(0.1f, rise.y);
                if (t >= 1f)
                {
                    label.gameObject.SetActive(false);
                    continue;
                }

                // Fırlayıp yavaşlar, sonra silinir.
                label.transform.position = _from[i] + Vector3.up * (rise.x * (1f - (1f - t) * (1f - t)));
                label.transform.localScale = Vector3.one * MrWashee.Characters.SpeechBubble.Pop(t * 6f);
                label.alpha = t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f;
                if (_camera != null)
                {
                    label.transform.rotation = _camera.transform.rotation;
                }
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(FeedbackConfig config, SfxPlayer sfx, ParticleSystem[] bursts, TextMeshPro[] labels)
        {
            _config = config;
            _sfx = sfx;
            _bursts = bursts;
            _labels = labels;
        }
#endif
    }
}
