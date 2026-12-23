using System;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Elde sopa/şişe sallamanın sayıları (<see cref="PlayerConfig"/>). Göze göre: x sağ, y yukarı, z öne.</summary>
    [Serializable]
    public struct SwingSettings
    {
        [Tooltip("Geri çekilme, vuruş ve dönüş süreleri (sn).")]
        [Min(0f)] public float WindupSeconds;
        [Min(0.01f)] public float StrikeSeconds;
        [Min(0.01f)] public float RecoverSeconds;

        [Tooltip("Geri çekilince elin kayması (m) ve eşyanın dönmesi (derece).")]
        public Vector3 WindupMove;
        public Vector3 WindupTurn;

        [Tooltip("Vuruşun sonunda elin kayması (m) ve eşyanın dönmesi (derece).")]
        public Vector3 StrikeMove;
        public Vector3 StrikeTurn;
    }

    /// <summary>
    /// Elde tutulan eşyayla vuruşun hareketi: kısa geri çekilme, hızlı vuruş, yavaş dönüş. Yalnızca görünüş; vuruşu
    /// <c>Combat</c> yapar. Düz C#, test edilir.
    /// </summary>
    public sealed class MeleeSwing
    {
        private float _elapsed = -1f;
        private float _stop;

        public bool IsSwinging => _elapsed >= 0f;

        public void Begin()
        {
            _elapsed = 0f;
            _stop = 0f;
        }

        /// <summary>Vuruş donması: eşya değdiği anda (vuruşun sonunda) bu kadar bekler.</summary>
        public void StopOnContact(float seconds) => _stop = Mathf.Max(_stop, seconds);

        public void Tick(float deltaTime, in SwingSettings settings)
        {
            if (!IsSwinging)
            {
                _stop = 0f;
                return;
            }

            if (_stop > 0f && _elapsed >= settings.WindupSeconds + settings.StrikeSeconds)
            {
                _stop -= deltaTime;
                return;
            }

            _elapsed += deltaTime;
            if (_elapsed >= settings.WindupSeconds + settings.StrikeSeconds + settings.RecoverSeconds)
            {
                _elapsed = -1f;
            }
        }

        /// <summary>Eşyanın duruşuna eklenecek kayma ve dönme.</summary>
        public Pose Offset(in SwingSettings settings)
        {
            if (!IsSwinging)
            {
                return Pose.identity;
            }

            var windup = new Pose(settings.WindupMove, Quaternion.Euler(settings.WindupTurn));
            var strike = new Pose(settings.StrikeMove, Quaternion.Euler(settings.StrikeTurn));
            if (_elapsed < settings.WindupSeconds)
            {
                return Blend(Pose.identity, windup, Mathf.SmoothStep(0f, 1f, _elapsed / settings.WindupSeconds));
            }

            var left = _elapsed - settings.WindupSeconds;
            if (left < settings.StrikeSeconds)
            {
                var t = left / settings.StrikeSeconds;
                return Blend(windup, strike, t * t * (3f - 2f * t));
            }

            left -= settings.StrikeSeconds;
            return Blend(strike, Pose.identity, Mathf.SmoothStep(0f, 1f, left / settings.RecoverSeconds));
        }

        private static Pose Blend(Pose a, Pose b, float t) =>
            new Pose(Vector3.Lerp(a.position, b.position, t), Quaternion.Slerp(a.rotation, b.rotation, t));
    }
}
