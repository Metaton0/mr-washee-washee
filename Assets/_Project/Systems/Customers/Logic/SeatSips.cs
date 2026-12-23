using System;

namespace MrWashee.Customers
{
    /// <summary>Bir içkinin içiliş süreleri (sn) ve yudum sayısı.</summary>
    [Serializable]
    public struct SipTimes
    {
        /// <summary>Bardak önüne konduktan sonra ilk yudum.</summary>
        public float FirstDelay;

        /// <summary>İki yudum arası.</summary>
        public float Gap;

        /// <summary>Uzanma, kaldırma, içme ve bırakmanın toplamı.</summary>
        public float Sip;

        public int SipsPerGlass;
    }

    /// <summary>
    /// Önüne içki konan müşterinin yudumları (düz C#, yalnızca görünüş): bekler, bardağı alıp içer, bırakır; bardak her
    /// yudumda azalır, bitince boş bardak masada kalır. Yeni içki bardağı yeniden doldurur.
    /// </summary>
    public sealed class SeatSips
    {
        // Yudumun içme bölümü: seviye bu arada iner (SeatMoves.Sip ile aynı).
        public const float DrinkStart = 0.42f;
        public const float DrinkEnd = 0.7f;

        private readonly SipTimes _times;
        private int _served;
        private int _sipsLeft;
        private float _wait;
        private float _elapsed;
        private bool _sipping;

        public SeatSips(SipTimes times) => _times = times;

        /// <summary>Önünde bardak var mı (boş da olabilir).</summary>
        public bool HasGlass => _served > 0;

        public bool IsSipping => _sipping;

        /// <summary>Yudumun ilerlemesi (0-1).</summary>
        public float Phase => _sipping ? Math.Min(1f, _elapsed / Math.Max(0.01f, _times.Sip)) : 0f;

        /// <summary>Bardaktaki içki (0 boş, 1 dolu).</summary>
        public float Level
        {
            get
            {
                var total = Math.Max(1, _times.SipsPerGlass);
                var drunk = _sipping ? Math.Min(1f, Math.Max(0f, (Phase - DrinkStart) / (DrinkEnd - DrinkStart))) : 0f;
                return Math.Max(0f, (_sipsLeft - drunk) / total);
            }
        }

        /// <summary>Şimdiye kadar verilen içki sayısı; artarsa bardak dolar.</summary>
        public void SetServed(int served)
        {
            if (served > _served)
            {
                _sipsLeft = Math.Max(1, _times.SipsPerGlass);
                _wait = _times.FirstDelay;
                _sipping = false;
                _elapsed = 0f;
            }

            _served = Math.Max(0, served);
        }

        /// <param name="free">Sağ eli boş mu: çip sürerken yudum başlamaz (başlayan yarım kalmaz).</param>
        public void Tick(float deltaTime, bool free)
        {
            if (_sipping)
            {
                _elapsed += deltaTime;
                if (_elapsed >= _times.Sip)
                {
                    _sipping = false;
                    _elapsed = 0f;
                    _sipsLeft--;
                    _wait = _times.Gap;
                }

                return;
            }

            if (_served <= 0 || _sipsLeft <= 0)
            {
                return;
            }

            _wait -= deltaTime;
            if (_wait <= 0f && free)
            {
                _sipping = true;
                _elapsed = 0f;
            }
        }
    }
}
