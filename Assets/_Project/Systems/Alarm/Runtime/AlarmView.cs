using System;
using TMPro;
using UnityEngine;

namespace MrWashee.Alarm
{
    /// <summary>Alarmın odadaki görünüşü ve sesi: kırmızı ışık, geri sayım kutusu, kesilen müzik (#164). Yalnızca görünüş.</summary>
    public sealed class AlarmView : MonoBehaviour
    {
        [SerializeField] private AlarmController _controller;
        [SerializeField] private Light[] _lights = Array.Empty<Light>();
        [Tooltip("İkaz lambaları; camı alarm yokken sönüktür.")]
        [SerializeField] private Renderer[] _lamps = Array.Empty<Renderer>();
        [SerializeField] private TextMeshPro[] _timers = Array.Empty<TextMeshPro>();
        [Tooltip("Alarmda kesilen müzik (pikap).")]
        [SerializeField] private AudioSource[] _music = Array.Empty<AudioSource>();
        [Tooltip("Saniye başı tik; son saniyelerde incelir.")]
        [SerializeField] private AudioSource _tick;
        [Tooltip("Zil çalınca bir kez.")]
        [SerializeField] private AudioSource _buzz;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _block;
        private float[] _lightPower;
        private float[] _musicVolume;
        private float _level;
        private float _mute;
        private int _lastSecond = -1;
        private bool _wasRinging;

        public void Configure(AlarmController controller, Light[] lights, Renderer[] lamps, TextMeshPro[] timers, AudioSource[] music, AudioSource tick, AudioSource buzz)
        {
            _controller = controller;
            _lights = lights;
            _lamps = lamps;
            _timers = timers;
            _music = music;
            _tick = tick;
            _buzz = buzz;
        }

        private void Awake()
        {
            _lightPower = Array.ConvertAll(_lights, l => l.intensity);
            _musicVolume = Array.ConvertAll(_music, a => a.volume);
            ShowLights(0f);
            foreach (var timer in _timers)
            {
                timer.text = string.Empty;
            }
        }

        private void Update()
        {
            if (_controller == null || _controller.Config == null)
            {
                return;
            }

            var config = _controller.Config;
            var ringing = _controller.Ringing;
            if (ringing != _wasRinging)
            {
                _wasRinging = ringing;
                _lastSecond = -1;
                if (ringing && _buzz != null)
                {
                    _buzz.Play();
                }

                foreach (var timer in _timers)
                {
                    timer.text = string.Empty;
                }
            }

            _level = Mathf.MoveTowards(_level, ringing ? 1f : 0f, Time.deltaTime * 4f);
            if (_level > 0f || _lights.Length > 0 && _lights[0].enabled)
            {
                var wave = 0.5f + 0.5f * Mathf.Cos(Time.time * config.Pulse.x * Mathf.PI * 2f);
                ShowLights(_level * Mathf.Lerp(config.Pulse.y, 1f, wave));
            }

            _mute = Mathf.MoveTowards(_mute, ringing ? 1f : 0f, Time.deltaTime / Mathf.Max(0.05f, ringing ? config.MusicFade.x : config.MusicFade.y));
            for (var i = 0; i < _music.Length; i++)
            {
                _music[i].volume = _musicVolume[i] * (1f - _mute);
                // Pikabın iğnesi kayar gibi: kesilirken tizliği düşer.
                _music[i].pitch = Mathf.Lerp(1f, 0.35f, _mute);
            }

            if (!ringing || _controller.SecondsLeft == _lastSecond)
            {
                return;
            }

            _lastSecond = _controller.SecondsLeft;
            foreach (var timer in _timers)
            {
                timer.text = _lastSecond.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
            }

            if (_tick != null && _lastSecond > 0)
            {
                _tick.pitch = _lastSecond <= 5 ? 1.35f : 1f;
                _tick.Play();
            }
        }

        private void ShowLights(float level)
        {
            for (var i = 0; i < _lights.Length; i++)
            {
                _lights[i].enabled = level > 0.001f;
                _lights[i].intensity = _lightPower[i] * level;
            }

            _block = _block ?? new MaterialPropertyBlock();
            foreach (var lamp in _lamps)
            {
                var materials = lamp.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null && materials[i].IsKeywordEnabled("_EMISSION"))
                    {
                        _block.SetColor(EmissionId, materials[i].GetColor(EmissionId) * level);
                        lamp.SetPropertyBlock(_block, i);
                    }
                }
            }
        }
    }
}
