namespace MrWashee.Shared
{
    /// <summary>
    /// Bir şeyin (fırlatılan eşya, savrulan NPC) şu an hangi oyuncunun "işi" olduğunu söyler (docs/27, ödül ekranı).
    /// Uygulayan: tutulabilir eşya (son tutan) ve kavga gövdesi (son vuran). Yalnızca host'ta anlamlıdır.
    /// </summary>
    public interface IPlayerAttributable
    {
        /// <summary>
        /// Sorumlu oyuncu: son <paramref name="windowSeconds"/> saniye içinde tutan ya da vuran.
        /// <paramref name="now"/> <c>Time.time</c> gibi tek bir saatten gelir.
        /// </summary>
        bool TryGetResponsiblePlayer(float now, float windowSeconds, out PlayerId player);
    }

    /// <summary>Son dokunan oyuncu ve zamanı (düz C#). <see cref="IPlayerAttributable"/> uygulayanlar paylaşır.</summary>
    public struct PlayerTouch
    {
        private bool _has;
        private PlayerId _player;
        private float _at;

        /// <summary>Oyuncu bu an dokundu (tuttu, vurdu, fırlattı).</summary>
        public void Record(PlayerId player, float now)
        {
            _has = true;
            _player = player;
            _at = now;
        }

        public void Clear() => _has = false;

        /// <summary>Son dokunuş pencerenin içindeyse oyuncuyu verir.</summary>
        public bool TryGet(float now, float windowSeconds, out PlayerId player)
        {
            player = _player;
            return _has && now - _at <= windowSeconds && now >= _at;
        }
    }
}
