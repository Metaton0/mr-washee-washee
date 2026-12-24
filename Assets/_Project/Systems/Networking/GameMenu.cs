using System;

namespace MrWashee.Networking
{
    /// <summary>
    /// Duraklat menüsü ile oturumu kuran sınıflar arasındaki köprü: menü çıkmayı ister, oturumu kuran
    /// (<see cref="LobbyController"/> ya da yerel oturum) kapatır. Düz C#.
    /// </summary>
    public static class GameMenu
    {
        /// <summary>Sahnede duraklat menüsü var mı? Varsa Esc'i o yönetir, oturum Esc ile kapanmaz.</summary>
        public static bool Present { get; set; }

        /// <summary>Oyuncu "Ana menüye dön"e bastı.</summary>
        public static event Action LeaveRequested;

        public static void RequestLeave() => LeaveRequested?.Invoke();
    }
}
