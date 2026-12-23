using System;
using UnityEngine;

namespace MrWashee.Gang
{
    /// <summary>
    /// Bir yumruğun zamanı ve hedefi (düz C#, #187): önce kol kurulur, sonra el uzanır, tam vuruş anında hedefe değer.
    /// Vuruşun ne zaman indiğini oyun kuralı söyler (<c>windupSeconds</c>); el ondan <c>reachSeconds</c> önce yola çıkar.
    /// </summary>
    public sealed class GangSwing
    {
        [Flags]
        public enum Step
        {
            None = 0,

            /// <summary>El yola çıkar: hedefin şimdiki yerine vurulur.</summary>
            Strike = 1,

            /// <summary>Vuruş iner.</summary>
            Land = 2
        }

        private float _left;
        private float _reach;
        private bool _struck;

        public bool Active { get; private set; }

        /// <param name="windupSeconds">Başlangıçtan vuruşa geçen süre.</param>
        /// <param name="reachSeconds">Elin hedefe varma süresi (animasyondan).</param>
        public void Begin(float windupSeconds, float reachSeconds)
        {
            Active = true;
            _struck = false;
            _left = Mathf.Max(0f, windupSeconds);
            _reach = Mathf.Clamp(reachSeconds, 0f, _left);
        }

        /// <summary>Vurulan, sendeleyen vuruşunu yarıda bırakır.</summary>
        public void Cancel() => Active = false;

        public Step Tick(float deltaTime)
        {
            if (!Active)
            {
                return Step.None;
            }

            _left -= deltaTime;
            var step = Step.None;
            if (!_struck && _left <= _reach)
            {
                _struck = true;
                step |= Step.Strike;
            }

            if (_left <= 0f)
            {
                Active = false;
                step |= Step.Land;
            }

            return step;
        }

        /// <summary>Yumruğun oyuncuda değeceği yer: gövdenin vurana bakan yüzü.</summary>
        /// <param name="height">Zeminden yükseklik (m).</param>
        /// <param name="depth">Oyuncunun ortasından vurana doğru uzaklık (m).</param>
        public static Vector3 OnPlayer(Vector3 attacker, Vector3 player, float height, float depth)
        {
            var back = attacker - player;
            back.y = 0f;
            back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.forward;
            return player + back * depth + Vector3.up * height;
        }

        /// <summary>Makinenin önünde, kolun tam uzandığı yer: çeteci oraya yürür, oradan vurur.</summary>
        /// <param name="distance">Makinenin merkezine uzaklık (m).</param>
        /// <param name="side">Yana kayma (m, makinenin sağına artı): tam önünde biri duruyorsa.</param>
        public static Vector3 BeforeMachine(Pose machine, float distance, float side = 0f) =>
            machine.position + machine.rotation * new Vector3(side, 0f, distance);

        /// <summary>Yumruğun makinede değeceği yer: ön yüzün vurana en yakın noktası.</summary>
        /// <param name="machine">Makinenin yeri; önü (z) odaya bakar.</param>
        /// <param name="front">Ön yüzün merkeze uzaklığı ve yüzün yarı eni (m).</param>
        public static Vector3 OnMachine(Vector3 attacker, Pose machine, Vector2 front, float height)
        {
            var local = Quaternion.Inverse(machine.rotation) * (attacker - machine.position);
            return machine.position + machine.rotation * new Vector3(Mathf.Clamp(local.x, -front.y, front.y), height, front.x);
        }
    }
}
