using System.Collections.Generic;
using MrWashee.Characters;
using MrWashee.Player;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>
    /// Sokaktaki oyuncuları ve NPC'leri izler: araçlar önlerinde durur, yayalar çevrelerinden dolaşır. Yalnızca okur.
    /// </summary>
    public sealed class StreetPeople
    {
        /// <summary>Kapının bu kadar içindekiler de sayılır (z, m).</summary>
        private const float Threshold = 1.2f;
        private const float MaxSpeed = 7f;
        private const float DoorHalf = 1.2f;

        private sealed class Seen
        {
            public CharacterView View;
            public Vector2 Last;
            public Vector2 Velocity;
            public bool WasDown;
        }

        private readonly List<Seen> _seen = new List<Seen>();
        private readonly List<PlayerAvatar> _players = new List<PlayerAvatar>();
        private readonly List<RoadPerson> _people = new List<RoadPerson>();
        private readonly List<Vector2> _watchers = new List<Vector2>();

        public IReadOnlyList<RoadPerson> People => _people;

        /// <summary>Sokaktaki oyuncuların yeri.</summary>
        public IReadOnlyList<Vector2> Watchers => _watchers;

        public IReadOnlyList<PlayerAvatar> Players => _players;

        /// <summary>Sokakta yerde yatan biri (varsa).</summary>
        public Vector2? Fallen { get; private set; }

        /// <summary>Biri bu karede yere serildi.</summary>
        public bool JustFell { get; private set; }

        /// <summary>Sahnedeki karakterleri yeniden arar (seyrek çağrılır).</summary>
        public void Scan(Transform space)
        {
            _players.Clear();
            _players.AddRange(Object.FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None));
            var views = Object.FindObjectsByType<CharacterView>(FindObjectsSortMode.None);
            _seen.RemoveAll(s => s.View == null || System.Array.IndexOf(views, s.View) < 0);
            foreach (var view in views)
            {
                if (view.GetComponentInParent<StreetPedestrian>() != null || _seen.Exists(s => s.View == view))
                {
                    continue;
                }

                _seen.Add(new Seen { View = view, Last = Flat(space, view.transform.position), WasDown = view.IsDown });
            }
        }

        public void Tick(Transform space, float radius, float dt)
        {
            _people.Clear();
            _watchers.Clear();
            Fallen = null;
            JustFell = false;
            foreach (var s in _seen)
            {
                if (s.View == null || !s.View.isActiveAndEnabled)
                {
                    continue;
                }

                var at = Flat(space, s.View.transform.position);
                var velocity = dt > 0f ? (at - s.Last) / dt : Vector2.zero;
                s.Velocity = Vector2.Lerp(s.Velocity, velocity.magnitude > MaxSpeed ? Vector2.zero : velocity, 0.3f);
                s.Last = at;
                var fell = s.View.IsDown && !s.WasDown;
                s.WasDown = s.View.IsDown;
                if (!IsOutside(at))
                {
                    continue;
                }

                _people.Add(new RoadPerson(at, s.Velocity, radius));
                if (s.View.IsDown)
                {
                    Fallen = at;
                    JustFell |= fell;
                }
            }

            foreach (var player in _players)
            {
                if (player != null)
                {
                    var at = Flat(space, player.transform.position);
                    if (IsOutside(at))
                    {
                        _watchers.Add(at);
                    }
                }
            }
        }

        private static bool IsOutside(Vector2 at) => at.y < 0f || at.y < Threshold && Mathf.Abs(at.x) < DoorHalf || Mathf.Abs(at.x) > 12.3f && at.y < 8f;

        public static Vector2 Flat(Transform space, Vector3 world)
        {
            var local = space.InverseTransformPoint(world);
            return new Vector2(local.x, local.z);
        }
    }
}
