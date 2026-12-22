namespace MrWashee.Venue
{
    /// <summary>
    /// Depodaki dönen dolabın kararı (docs/26 §2, Öneri). Yalnızca host çalıştırır. Düz C#.
    /// <list type="bullet">
    /// <item>Oyuncu E ile açar/kapatır.</item>
    /// <item>Müşteri (NPC) yaklaşınca kendiliğinden açılır; yakında müşteri kalmayınca <c>closeDelay</c> sonra kendiliğinden kapanır.
    /// Oyuncunun açtığı dolap kendiliğinden kapanmaz.</item>
    /// </list>
    /// </summary>
    public sealed class CabinetLogic
    {
        private readonly float _closeDelay;
        private float _quietFor;

        public bool IsOpen { get; private set; }

        /// <summary>Dolabı müşteri açtı (oyuncu açtıysa false).</summary>
        public bool OpenedByNpc { get; private set; }

        public CabinetLogic(float closeDelay, bool open = false)
        {
            _closeDelay = closeDelay < 0f ? 0f : closeDelay;
            IsOpen = open;
        }

        /// <summary>Oyuncu E'ye bastı: açıksa kapatır, kapalıysa açar.</summary>
        public void Toggle()
        {
            IsOpen = !IsOpen;
            OpenedByNpc = false;
            _quietFor = 0f;
        }

        /// <summary>Her kare: yakında müşteri var mı. Durum değiştiyse <c>true</c>.</summary>
        public bool Tick(float deltaSeconds, bool npcNearby)
        {
            if (npcNearby)
            {
                _quietFor = 0f;
                if (!IsOpen)
                {
                    IsOpen = true;
                    OpenedByNpc = true;
                    return true;
                }

                return false;
            }

            if (!IsOpen || !OpenedByNpc)
            {
                return false;
            }

            _quietFor += deltaSeconds;
            if (_quietFor < _closeDelay)
            {
                return false;
            }

            IsOpen = false;
            OpenedByNpc = false;
            _quietFor = 0f;
            return true;
        }
    }
}
