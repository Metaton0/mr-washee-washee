using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Ekrandaki iki yumruğun görsel hareketi: bas = dolum başlar (yumruk geri çekilir), bırak = öne atılır.
    /// Yumruklar sırayla (sağ, sol, sağ...) atılır. Yalnızca görsel; vuruşun sonucu <c>Combat</c> sistemindedir (#16).
    /// Düz C#, test edilir.
    /// </summary>
    public sealed class FistMotion
    {
        private float _charge;
        private float _lungeElapsed = -1f;
        private float _lungeStrength;
        private bool _rightActive = true;

        public bool IsCharging { get; private set; }
        public bool IsLunging => _lungeElapsed >= 0f;
        /// <summary>Dolum oranı, 0-1.</summary>
        public float Charge01 => _charge;
        /// <summary>Şu an hareket eden (ya da sıradaki) yumruk sağ mı?</summary>
        public bool RightActive => _rightActive;

        /// <summary>Yumruk tuşuna basıldı. Önceki yumruk hâlâ havadaysa yok sayılır.</summary>
        public bool BeginCharge()
        {
            if (IsLunging || IsCharging)
            {
                return false;
            }

            IsCharging = true;
            _charge = 0f;
            return true;
        }

        /// <summary>Yumruk tuşu bırakıldı: yumruk öne atılır. Dolum oranını döndürür (0-1); dolum yoksa -1.</summary>
        public float Release(in FistSettings settings)
        {
            if (!IsCharging)
            {
                return -1f;
            }

            IsCharging = false;
            _lungeStrength = Mathf.Lerp(1f, settings.ChargedLungeMultiplier, _charge);
            _lungeElapsed = 0f;
            return _charge;
        }

        public void Tick(in FistSettings settings, float deltaTime)
        {
            if (IsCharging)
            {
                _charge = settings.ChargeDuration <= 0f ? 1f : Mathf.Clamp01(_charge + deltaTime / settings.ChargeDuration);
            }

            if (IsLunging)
            {
                _lungeElapsed += deltaTime;
                if (_lungeElapsed >= settings.LungeDuration)
                {
                    _lungeElapsed = -1f;
                    _charge = 0f;
                    _rightActive = !_rightActive;
                }
            }
        }

        /// <summary>Yumruğun dinlenme yerinden ileri kayması (m). Eksi = geri çekilmiş.</summary>
        public float ForwardOffset(bool right, in FistSettings settings)
        {
            if (right != _rightActive)
            {
                return 0f;
            }

            if (IsCharging)
            {
                return -settings.ChargePullback * _charge;
            }

            if (IsLunging && settings.LungeDuration > 0f)
            {
                var t = Mathf.Clamp01(_lungeElapsed / settings.LungeDuration);
                return Mathf.Sin(t * Mathf.PI) * settings.LungeDistance * _lungeStrength;
            }

            return 0f;
        }
    }
}
