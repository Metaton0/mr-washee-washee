using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Audio
{
    /// <summary>Kısa efektlerin listesi: ad → klipler, seviye, perde oynaması, duyulma uzaklığı. Sayılar buradan ayarlanır.</summary>
    [CreateAssetMenu(menuName = "MrWashee/Audio/Sfx Bank", fileName = "SfxBank")]
    public sealed class SfxBank : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Koddaki ad (sabit metin).")]
            public string Id;

            [Tooltip("Aynı sesin çeşitleri; art arda aynısı çalmaz.")]
            public AudioClip[] Clips;

            [Range(0f, 1f)] public float Volume = 0.7f;

            [Tooltip("Perdenin rastgele oynama payı (0,1 = ±%10).")]
            [Range(0f, 0.4f)] public float PitchSpread = 0.05f;

            [Tooltip("Duyulduğu uzaklık (m). 0 = yeri yok, her yerde aynı.")]
            [Min(0f)] public float Range = 12f;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        private Dictionary<string, Entry> _byId;

        public IReadOnlyList<Entry> Entries => _entries;

        public bool TryGet(string id, out Entry entry)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, Entry>();
                foreach (var item in _entries)
                {
                    _byId[item.Id] = item;
                }
            }

            entry = null;
            return !string.IsNullOrEmpty(id) && _byId.TryGetValue(id, out entry);
        }

        private void OnValidate() => _byId = null;

#if UNITY_EDITOR
        public void EditorSetEntries(Entry[] entries)
        {
            _entries = entries;
            _byId = null;
        }
#endif
    }
}
