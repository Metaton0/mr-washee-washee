using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>Ana menü ve lobide düğme sesi. Mekânda aynı sesi <c>Feedback</c> çalar; lobi ekranı gizliyken susar.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class MenuSounds : MonoBehaviour
    {
        [SerializeField] private AudioClip _click;
        [SerializeField, Range(0f, 0.3f)] private float _pitchSpread = 0.05f;

        private AudioSource _source;
        private Canvas _canvas;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _canvas = GetComponentInParent<Canvas>();
        }

        private void OnEnable() => ButtonFeel.Pressed += Play;

        private void OnDisable() => ButtonFeel.Pressed -= Play;

        private void Play()
        {
            if (_canvas != null && !_canvas.enabled)
            {
                return;
            }

            _source.pitch = 1f + Random.Range(-_pitchSpread, _pitchSpread);
            _source.PlayOneShot(_click);
        }
    }
}
