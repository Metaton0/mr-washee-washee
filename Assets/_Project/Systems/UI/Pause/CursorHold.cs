using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>
    /// Açık arayüz ekranlarının fareyi serbest tutması. İlk ekran açılırken farenin durumu saklanır, son ekran
    /// kapanınca geri verilir; iki ekran üst üsteyken biri kapanınca fare kilitlenmez.
    /// </summary>
    public static class CursorHold
    {
        private static int _count;
        private static bool _wasLocked;

        public static bool IsHeld => _count > 0;

        /// <param name="wasLocked">Ekran açılmadan önce fare kilitli miydi?</param>
        public static void Acquire(bool wasLocked)
        {
            if (_count++ == 0)
            {
                _wasLocked = wasLocked;
            }

            Free();
        }

        public static void Release()
        {
            if (_count == 0 || --_count > 0 || !_wasLocked)
            {
                return;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public static void Free()
        {
            if (Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
            }

            Cursor.visible = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => _count = 0;
    }
}
