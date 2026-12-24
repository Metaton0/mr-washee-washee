namespace MrWashee.Player
{
    /// <summary>
    /// Bir tuş basışını kısa süre hatırlar: E'ye hedef nişangâha girmeden az önce basıldıysa basış boşa gitmez. Düz C#, test edilir.
    /// </summary>
    public sealed class PressBuffer
    {
        private float _until = float.NegativeInfinity;

        public void Press(float now, float seconds) => _until = now + seconds;

        public void Clear() => _until = float.NegativeInfinity;

        /// <summary>Bekleyen basış varsa kullanır (bir kez).</summary>
        public bool TryUse(float now)
        {
            if (now > _until)
            {
                return false;
            }

            Clear();
            return true;
        }
    }
}
