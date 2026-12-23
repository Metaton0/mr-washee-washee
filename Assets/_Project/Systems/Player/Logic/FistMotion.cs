using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Ekrandaki iki yumruğun görsel hareketi: bas = dolum başlar (yumruk geri çekilir), bırak = öne atılır.
    /// Yumruklar sırayla (sağ, sol, sağ...) atılır; itmede iki el birden gider. Yalnızca görsel; vuruşun sonucu <c>Combat</c>
    /// sistemindedir (#16).
    /// Düz C#, test edilir.
    /// </summary>
    public sealed class FistMotion
    {
        private float _charge;
        private float _lungeElapsed = -1f;
        private float _lungeStrength;
        private float _shove = -1f;
        private float _stop;
        private bool _chargeStopped;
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
            _chargeStopped = false;
            _charge = 0f;
            return true;
        }

        /// <summary>Tuş bırakıldı ama yumruk henüz atılamıyor (bekleme süresi): dolum olduğu yerde kalır.</summary>
        public void StopCharge() => _chargeStopped = true;

        /// <summary>İtme: iki el birden öne gider ve döner.</summary>
        public void BeginShove() => _shove = 0f;

        /// <summary>Vuruş donması: hareket en ileri noktasında (değdiği an) bu kadar bekler.</summary>
        public void StopOnContact(float seconds) => _stop = Mathf.Max(_stop, seconds);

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
            if (_stop > 0f && (!IsLunging || _lungeElapsed >= settings.LungeDuration * 0.5f))
            {
                _stop -= deltaTime;
                if (IsLunging)
                {
                    return;
                }
            }

            if (IsShoving)
            {
                _shove += settings.ShoveDuration <= 0f ? 1f : deltaTime / settings.ShoveDuration;
                if (_shove >= 1f)
                {
                    _shove = -1f;
                }
            }

            if (IsCharging && !_chargeStopped)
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

        public bool IsShoving => _shove >= 0f;

        /// <summary>Bu elin öne gidişi: 0 = yerinde, 1 = en ileride (yumrukta sıradaki el, itmede ikisi).</summary>
        public float Extension(bool right, in FistSettings settings)
        {
            if (IsShoving)
            {
                return Mathf.Sin(Mathf.Clamp01(_shove) * Mathf.PI);
            }

            return right == _rightActive && IsLunging && settings.LungeDuration > 0f
                ? Mathf.Sin(Mathf.Clamp01(_lungeElapsed / settings.LungeDuration) * Mathf.PI)
                : 0f;
        }

        /// <summary>Hedefsiz yumruğun gittiği yer (m); dolu yumruk daha uzağa.</summary>
        public float LungeLength(in FistSettings settings) => settings.LungeDistance * _lungeStrength;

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

            return IsLunging ? Extension(right, settings) * LungeLength(settings) : 0f;
        }
    }
}
