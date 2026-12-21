using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekan kedisinin aklı (#145, docs/30). Düz C#, yalnızca host çalıştırır. Bir noktaya yürür, varınca türüne göre bekler:
    /// zeminde oyalanır, makine üstünde uyur, rafta eşya iter (<see cref="Knocked"/>). Polis içerideyken gazino dolabının önüne
    /// gidip oturur. Sevilince bir süre mırlar (bekleme süresiyle).
    /// </summary>
    public sealed class CatBrain
    {
        private readonly CatRules _rules;
        private readonly IReadOnlyList<CatSpot> _spots;
        private readonly Random _random;
        private float _petCooldown;

        public CatBrain(CatRules rules, IReadOnlyList<CatSpot> spots, Random random, int startSpot = 0)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _spots = spots ?? throw new ArgumentNullException(nameof(spots));
            if (_spots.Count == 0)
            {
                throw new ArgumentException("Kedinin en az bir noktası olmalı.", nameof(spots));
            }

            _random = random ?? new Random(0);
            SpotIndex = Mathf.Clamp(startSpot, 0, _spots.Count - 1);
            Position = _spots[SpotIndex].Position;
            State = CatState.Idle;
            Timer = Between(_rules.IdleMin, _rules.IdleMax);
        }

        public CatState State { get; private set; }

        /// <summary>Bulunduğu ya da yürüdüğü nokta.</summary>
        public int SpotIndex { get; private set; }

        public Vector3 Position { get; private set; }

        /// <summary>Bekleme durumlarında kalan süre.</summary>
        public float Timer { get; private set; }

        public bool CopInside { get; private set; }

        public Vector3 Target => _spots[SpotIndex].Position;

        /// <summary>Durum ya da hedef değişti (ağ için).</summary>
        public event Action Changed;

        /// <summary>Raf noktasına vardı, eşya itecek. Değer: nokta sırası.</summary>
        public event Action<int> Knocked;

        public void SetCopInside(bool inside)
        {
            if (CopInside == inside)
            {
                return;
            }

            CopInside = inside;
            if (inside && State != CatState.Guarding && !(State == CatState.Walking && _spots[SpotIndex].Kind == CatSpotKind.Guard))
            {
                ChooseNext();
            }
        }

        /// <summary>Oyuncu sevdi. Bekleme süresindeyse olmaz (false).</summary>
        public bool Pet()
        {
            if (_petCooldown > 0f)
            {
                return false;
            }

            _petCooldown = _rules.PetCooldown;
            SetState(CatState.Purring, _rules.PetDuration);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _petCooldown = Math.Max(0f, _petCooldown - deltaTime);
            switch (State)
            {
                case CatState.Walking:
                    Position = Step(Position, Target, _rules.WalkSpeed, _rules.HopDistance, deltaTime);
                    if (Position == Target)
                    {
                        Arrive();
                    }

                    break;
                case CatState.Guarding:
                    if (!CopInside)
                    {
                        ChooseNext();
                    }

                    break;
                default:
                    Timer -= deltaTime;
                    if (Timer <= 0f)
                    {
                        ChooseNext();
                    }

                    break;
            }
        }

        /// <summary>
        /// Bir adım yürür: yatayda sabit hızla gider, hedefe <paramref name="hopDistance"/>'tan yakınken yüksekliği değişir (zıplama).
        /// İstemci aynı fonksiyonla kedinin yerini kendisi yürütür.
        /// </summary>
        public static Vector3 Step(Vector3 from, Vector3 to, float speed, float hopDistance, float deltaTime)
        {
            var flatFrom = new Vector2(from.x, from.z);
            var flatTo = new Vector2(to.x, to.z);
            var next = Vector2.MoveTowards(flatFrom, flatTo, speed * deltaTime);
            var left = Vector2.Distance(next, flatTo);
            float y;
            if (left <= 0.0001f)
            {
                return to;
            }

            if (hopDistance > 0f && left < hopDistance)
            {
                y = Mathf.Lerp(to.y, from.y, left / hopDistance);
            }
            else
            {
                y = from.y;
            }

            return new Vector3(next.x, y, next.y);
        }

        private void Arrive()
        {
            switch (_spots[SpotIndex].Kind)
            {
                case CatSpotKind.Sleep:
                    SetState(CatState.Sleeping, Between(_rules.SleepMin, _rules.SleepMax));
                    break;
                case CatSpotKind.Shelf:
                    SetState(CatState.Knocking, _rules.KnockDuration);
                    Knocked?.Invoke(SpotIndex);
                    break;
                case CatSpotKind.Guard:
                    SetState(CatState.Guarding, 0f);
                    if (!CopInside)
                    {
                        ChooseNext();
                    }

                    break;
                default:
                    SetState(CatState.Idle, Between(_rules.IdleMin, _rules.IdleMax));
                    break;
            }
        }

        private void ChooseNext()
        {
            if (CopInside && TryPick(CatSpotKind.Guard, out var guard))
            {
                WalkTo(guard);
                return;
            }

            var total = _rules.FloorWeight + _rules.SleepWeight + _rules.ShelfWeight;
            var kind = CatSpotKind.Floor;
            if (total > 0f)
            {
                var roll = _random.NextDouble() * total;
                if (roll < _rules.SleepWeight)
                {
                    kind = CatSpotKind.Sleep;
                }
                else if (roll < _rules.SleepWeight + _rules.ShelfWeight)
                {
                    kind = CatSpotKind.Shelf;
                }
            }

            if (TryPick(kind, out var index) || TryPick(CatSpotKind.Floor, out index))
            {
                WalkTo(index);
                return;
            }

            SetState(CatState.Idle, Between(_rules.IdleMin, _rules.IdleMax));
        }

        /// <summary>Bu türden, şu an bulunduğu nokta dışında rastgele bir nokta (tek nokta varsa o).</summary>
        private bool TryPick(CatSpotKind kind, out int index)
        {
            var candidates = new List<int>();
            for (var i = 0; i < _spots.Count; i++)
            {
                if (_spots[i].Kind == kind && i != SpotIndex)
                {
                    candidates.Add(i);
                }
            }

            if (candidates.Count == 0 && _spots[SpotIndex].Kind == kind && kind == CatSpotKind.Guard)
            {
                candidates.Add(SpotIndex);
            }

            index = candidates.Count > 0 ? candidates[_random.Next(candidates.Count)] : -1;
            return index >= 0;
        }

        private void WalkTo(int index)
        {
            SpotIndex = index;
            if (Position == Target)
            {
                Changed?.Invoke();
                Arrive();
                return;
            }

            SetState(CatState.Walking, 0f);
        }

        private void SetState(CatState state, float timer)
        {
            State = state;
            Timer = timer;
            Changed?.Invoke();
        }

        private float Between(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
