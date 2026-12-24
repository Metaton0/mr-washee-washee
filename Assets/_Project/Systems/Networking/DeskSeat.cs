namespace MrWashee.Networking
{
    /// <summary>
    /// Başına oturulan ekranın yereldeki hali. Oyuncu kalkınca ekran hemen kapanır; host yeri boşaltana kadar
    /// yer hâlâ dolu görünse de ekran geri açılmaz. Düz C#.
    /// </summary>
    public sealed class DeskSeat
    {
        private bool _leaving;

        /// <summary>Oyuncu kalktı, host'un onayı bekleniyor.</summary>
        public void Leave() => _leaving = true;

        /// <param name="occupiedByMe">Host'un bildirdiği hal: yerde bu oyuncu mu oturuyor?</param>
        /// <returns>Ekran açık olmalı mı?</returns>
        public bool ShouldView(bool occupiedByMe)
        {
            if (!occupiedByMe)
            {
                _leaving = false;
            }

            return occupiedByMe && !_leaving;
        }
    }
}
