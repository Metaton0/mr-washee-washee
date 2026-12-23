using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekan kedisinin aklı (#145, docs/30). Düz C#, yalnızca host çalıştırır. Bir noktaya gider (<see cref="CatBody"/>), varınca
    /// türüne göre bekler: zeminde oyalanır, makine üstünde uyur, rafta eşya iter (<see cref="Knocked"/>). Polis içerideyken
    /// gazino dolabının önüne gidip oturur. Sevilince bir süre mırlar (bekleme süresiyle).
    /// </summary>
    public sealed class CatBrain
    {
        private readonly CatRules _rules;
        private readonly IReadOnlyList<CatSpot> _spots;
        private readonly Random _random;
        private readonly Func<string, bool> _isRoomOpen;
        private float _petCooldown;

        /// <param name="isRoomOpen">Noktanın odası açık mı (duvarı yıkıldı mı)? Verilmezse hepsi açık sayılır.</param>
        public CatBrain(CatRules rules, IReadOnlyList<CatSpot> spots, Random random, int startSpot = 0,
            IReadOnlyList<CatObstacle> obstacles = null, CatDoor door = default, Func<string, bool> isRoomOpen = null)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _spots = spots ?? throw new ArgumentNullException(nameof(spots));
            if (_spots.Count == 0)
            {
                throw new ArgumentException("Kedinin en az bir noktası olmalı.", nameof(spots));
            }

            _random = random ?? new Random(0);
            _isRoomOpen = isRoomOpen;
            SpotIndex = Mathf.Clamp(startSpot, 0, _spots.Count - 1);
            Body = new CatBody(_rules, _spots, obstacles, door);
            Body.Place(Target, _spots[SpotIndex].Yaw, SpotIndex);
            State = CatState.Idle;
            Timer = Between(_rules.IdleMin, _rules.IdleMax);
        }

        public CatState State { get; private set; }

        /// <summary>Bulunduğu ya da yürüdüğü nokta.</summary>
        public int SpotIndex { get; private set; }

        /// <summary>Yeri, yönü ve yolu.</summary>
        public CatBody Body { get; }

        public Vector3 Position => Body.Position;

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
            GoGuard();
        }

        /// <summary>Oyuncu sevdi. Bekleme süresindeyse ya da kedi zıplarken olmaz (false).</summary>
        public bool Pet()
        {
            if (_petCooldown > 0f || Body.InAir)
            {
                return false;
            }

            _petCooldown = _rules.PetCooldown;
            Body.Stop();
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
            Body.Tick(deltaTime);
            if (GoGuard())
            {
                return;
            }

            switch (State)
            {
                case CatState.Walking:
                    if (!Body.Walking)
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

        /// <summary>Polis içerideyken yaptığını bırakıp dolabın önüne gider; havadaysa önce konar.</summary>
        private bool GoGuard()
        {
            if (!CopInside || Body.InAir || _spots[SpotIndex].Kind == CatSpotKind.Guard || !TryPick(CatSpotKind.Guard, out var guard))
            {
                return false;
            }

            WalkTo(guard);
            return true;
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

        private bool IsReachable(CatSpot spot) => string.IsNullOrEmpty(spot.Room) || _isRoomOpen == null || _isRoomOpen(spot.Room);

        /// <summary>Bu türden, açık bir odada, şu an bulunduğu nokta dışında rastgele bir nokta (tek nokta varsa o).</summary>
        private bool TryPick(CatSpotKind kind, out int index)
        {
            var candidates = new List<int>();
            for (var i = 0; i < _spots.Count; i++)
            {
                if (_spots[i].Kind == kind && i != SpotIndex && IsReachable(_spots[i]))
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
            Body.WalkTo(index);
            if (!Body.Walking)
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
