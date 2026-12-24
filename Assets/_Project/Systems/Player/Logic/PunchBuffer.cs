namespace MrWashee.Player
{
    /// <summary>
    /// Yumruk tuşunun belleği: önceki yumruk havadayken ya da vuruş beklemesi dolmadan basılan tuş kaybolmaz, ilk uygun anda
    /// yumruğa döner. En çok bir yumruk bekler (tuşa hızlı basmak yumruk biriktirmez). Düz C#, test edilir.
    /// </summary>
    public sealed class PunchBuffer
    {
        private bool _waiting;
        private bool _released;

        /// <summary>Tuşa basıldı.</summary>
        public void Press(FistMotion motion)
        {
            _released = false;
            _waiting = !motion.BeginCharge() && !motion.IsCharging;
        }

        /// <summary>Tuş bırakıldı.</summary>
        public void Release(FistMotion motion)
        {
            if (motion.IsCharging)
            {
                motion.StopCharge();
                _released = true;
            }
            else if (_waiting)
            {
                _released = true;
            }
        }

        /// <summary>Her karede: bekleyen basışı başlatır. Yumruk şimdi atılacaksa <c>true</c> (bir kez).</summary>
        /// <param name="ready">Vuruş bekleme süresi doldu mu?</param>
        public bool Tick(FistMotion motion, bool ready)
        {
            if (_waiting && motion.BeginCharge())
            {
                _waiting = false;
                if (_released)
                {
                    motion.StopCharge();
                }
            }

            if (!_released || !ready || !motion.IsCharging)
            {
                return false;
            }

            _released = false;
            return true;
        }
    }
}
