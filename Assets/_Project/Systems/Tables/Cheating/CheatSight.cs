using System;
using UnityEngine;

namespace MrWashee.Tables
{
    /// <summary>Bir göz, hedefi görüyor mu (mesafe + bakış açısı). Düz matematik, host'ta kullanılır.</summary>
    public static class CheatSight
    {
        /// <param name="eye">Gözün dünya konumu.</param>
        /// <param name="lookDirection">Bakış yönü (birim olmak zorunda değil).</param>
        /// <param name="target">Hedef nokta (ör. müşterinin göğsü).</param>
        public static bool CanSee(Vector3 eye, Vector3 lookDirection, Vector3 target, float range, float halfAngleDegrees)
        {
            var toTarget = target - eye;
            var distance = toTarget.magnitude;
            if (distance > range)
            {
                return false;
            }

            if (distance < 1e-4f)
            {
                return true;
            }

            var look = lookDirection.magnitude;
            if (look < 1e-6f)
            {
                return false;
            }

            var cos = Vector3.Dot(toTarget / distance, lookDirection / look);
            return cos >= Math.Cos(halfAngleDegrees * Math.PI / 180.0);
        }
    }
}
