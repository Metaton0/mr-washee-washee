using UnityEngine;
using UnityEngine.UI;

namespace MrWashee.Audio
{
    /// <summary>Bir UI <see cref="Slider"/>'ı (0-1) bir mixer grubuna bağlar. Ayar ekranı ve test sahnesi kullanır.</summary>
    [RequireComponent(typeof(Slider))]
    public sealed class MixerVolumeSlider : MonoBehaviour
    {
        [SerializeField] private MixerGroup _group;
        [SerializeField] private MixerVolumeController _controller;

        private Slider _slider;

        private void Awake()
        {
            _slider = GetComponent<Slider>();
            _slider.minValue = 0f;
            _slider.maxValue = 1f;
        }

        private void OnEnable()
        {
            if (_controller != null)
            {
                _slider.SetValueWithoutNotify(_controller.GetVolume(_group));
            }

            _slider.onValueChanged.AddListener(OnChanged);
        }

        private void OnDisable() => _slider.onValueChanged.RemoveListener(OnChanged);

        private void OnChanged(float value)
        {
            if (_controller != null)
            {
                _controller.SetVolume(_group, value);
            }
        }
    }
}
