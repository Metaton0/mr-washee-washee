using System;
using System.Collections.Generic;

namespace MrWashee.Upgrades
{
    /// <summary>Dekor sayıları (düz C#). Değerler <c>DecorConfig</c>'ten gelir (docs/10; yerleştirme süresi öneri).</summary>
    public readonly struct DecorRules
    {
        public DecorRules(float moodPerPiece, float maxMoodBonus, float placeSeconds)
        {
            MoodPerPiece = Math.Max(0f, moodPerPiece);
            MaxMoodBonus = Math.Max(0f, maxMoodBonus);
            PlaceSeconds = Math.Max(0f, placeSeconds);
        }

        /// <summary>Yerleştirilmiş parça başına baz mutluluk (docs/10: +2).</summary>
        public float MoodPerPiece { get; }

        /// <summary>Toplam en fazla (docs/10: +20).</summary>
        public float MaxMoodBonus { get; }

        /// <summary>Yerleştirme süresi (sn). Öneri: 5.</summary>
        public float PlaceSeconds { get; }
    }

    /// <summary>
    /// Dekor parçalarının yerleştirilmesi (docs/02: hile tespitçisi gazinoyu dekore eder; docs/10: parça başına +2 baz
    /// mutluluk, en fazla +20). Düz C#, yalnızca host. Alınan parça (<c>Owns</c>) gazinodaki yerinde bekler; tespitçi
    /// (ya da boşsa herkes) başlatır, <see cref="DecorRules.PlaceSeconds"/> sonra yerleşir. Yerleşmemiş parça mutluluk vermez.
    /// </summary>
    public sealed class DecorPlacement
    {
        private readonly DecorRules _rules;
        private readonly Func<string, bool> _owns;
        private readonly HashSet<string> _placed = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> _placing = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly List<string> _scratch = new List<string>();

        /// <param name="owns">Parça alınmış mı (<c>UpgradeShop.Owns</c>).</param>
        public DecorPlacement(DecorRules rules, Func<string, bool> owns)
        {
            _rules = rules;
            _owns = owns ?? throw new ArgumentNullException(nameof(owns));
        }

        /// <summary>Bir parça yerleşti ya da yerleştirme başladı.</summary>
        public event Action Changed;

        public IEnumerable<string> Placed => _placed;

        public IEnumerable<string> Placing => _placing.Keys;

        public int PlacedCount => _placed.Count;

        /// <summary>Yeni müşteriye eklenecek baz mutluluk.</summary>
        public float MoodBonus => Math.Min(_placed.Count * _rules.MoodPerPiece, _rules.MaxMoodBonus);

        public bool IsPlaced(string id) => id != null && _placed.Contains(id);

        public bool IsPlacing(string id) => id != null && _placing.ContainsKey(id);

        /// <summary>Alınmış, yerleşmemiş ve şu an yerleştirilmiyor.</summary>
        public bool CanPlace(string id) => id != null && _owns(id) && !_placed.Contains(id) && !_placing.ContainsKey(id);

        /// <summary>Host: yerleştirmeyi başlatır. <paramref name="durationScale"/>: süre çarpanı (en az 1).</summary>
        public bool TryStartPlacing(string id, float durationScale = 1f)
        {
            if (!CanPlace(id))
            {
                return false;
            }

            var seconds = _rules.PlaceSeconds * Math.Max(1f, durationScale);
            if (seconds <= 0f)
            {
                _placed.Add(id);
            }
            else
            {
                _placing[id] = seconds;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Host: zamanı ilerletir.</summary>
        public void Tick(float deltaSeconds)
        {
            if (_placing.Count == 0 || !(deltaSeconds > 0f))
            {
                return;
            }

            _scratch.Clear();
            _scratch.AddRange(_placing.Keys);
            var changed = false;
            foreach (var id in _scratch)
            {
                var left = _placing[id] - deltaSeconds;
                if (left > 0f)
                {
                    _placing[id] = left;
                    continue;
                }

                _placing.Remove(id);
                _placed.Add(id);
                changed = true;
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Host, kayıttan devam: alınmış parçalar yerleşmiş sayılır. Öneri: kayıt yalnızca "alındı" tutar (docs/19 şekli
        /// değişmesin); oyuncu parçayı bir kez yerleştirdikten sonra çıkıp girerse yeniden yerleştirmez.
        /// </summary>
        public void RestorePlaced(IEnumerable<string> ids)
        {
            if (ids == null)
            {
                return;
            }

            var changed = false;
            foreach (var id in ids)
            {
                if (!string.IsNullOrEmpty(id) && _placed.Add(id))
                {
                    _placing.Remove(id);
                    changed = true;
                }
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }
    }
}
