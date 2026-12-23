using UnityEngine;
using UnityEngine.Audio;

namespace MrWashee.Audio
{
    /// <summary>
    /// Kısa efektleri çalar: sabit sayıda <see cref="AudioSource"/>'u sırayla kullanır, boş yoksa en eskisini keser.
    /// Yalnızca yerel; ağdan gelen olayı çağıran bildirir.
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        [SerializeField] private SfxBank _bank;
        [SerializeField] private AudioMixerGroup _sfx;
        [SerializeField] private AudioMixerGroup _ui;

        [Tooltip("Aynı anda çalabilen efekt sayısı.")]
        [SerializeField, Range(4, 48)] private int _voices = 24;

        [Tooltip("Sesin tam duyulduğu uzaklık (m).")]
        [SerializeField, Min(0.1f)] private float _fullVolumeDistance = 1.5f;

        private AudioSource[] _sources;
        private int _next;
        private int _lastClip;

        public SfxBank Bank => _bank;

        private void Awake()
        {
            _sources = new AudioSource[_voices];
            for (var i = 0; i < _voices; i++)
            {
                var go = new GameObject("Voice_" + i);
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.dopplerLevel = 0f;
                source.minDistance = _fullVolumeDistance;
                _sources[i] = source;
            }
        }

        /// <returns>Bankada böyle bir ses yoksa false.</returns>
        public bool Play(string id, Vector3 position, float pitch = 1f, float volume = 1f)
        {
            if (_sources == null || _bank == null || !_bank.TryGet(id, out var entry) || entry.Clips == null || entry.Clips.Length == 0)
            {
                return false;
            }

            var pick = Random.Range(0, entry.Clips.Length);
            if (pick == _lastClip)
            {
                pick = (pick + 1) % entry.Clips.Length;
            }

            _lastClip = pick;
            var source = Take();
            source.transform.position = position;
            source.clip = entry.Clips[pick];
            source.volume = entry.Volume * volume;
            source.pitch = pitch * (1f + Random.Range(-entry.PitchSpread, entry.PitchSpread));
            source.spatialBlend = entry.Range > 0f ? 1f : 0f;
            source.maxDistance = Mathf.Max(entry.Range, _fullVolumeDistance + 0.1f);
            source.outputAudioMixerGroup = entry.Range > 0f ? _sfx : _ui;
            source.Play();
            return true;
        }

        private AudioSource Take()
        {
            for (var i = 0; i < _sources.Length; i++)
            {
                var candidate = _sources[(_next + i) % _sources.Length];
                if (!candidate.isPlaying)
                {
                    _next = (_next + i + 1) % _sources.Length;
                    return candidate;
                }
            }

            var oldest = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            return oldest;
        }

#if UNITY_EDITOR
        public void EditorSetup(SfxBank bank, AudioMixerGroup sfx, AudioMixerGroup ui)
        {
            _bank = bank;
            _sfx = sfx;
            _ui = ui;
        }
#endif
    }
}
