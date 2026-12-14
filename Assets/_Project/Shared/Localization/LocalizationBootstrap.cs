using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Açılışta dili seçer ve <see cref="Loc"/>'u bağlar. İlk kopya sahneler arası yaşar; sahne yeniden yüklenince
    /// gelen kopya kurulumu atlar ama yok edilmez (o sahnenin düğmeleri onu hedefler).
    /// Steam dili Steam başlatıldığında <see cref="SteamLanguage"/> alanına yazılır (Steam bağlantısı #4'te).
    /// </summary>
    public sealed class LocalizationBootstrap : MonoBehaviour
    {
        /// <summary>Steam'in dil adı ("turkish", "english"...). Bilinmiyorsa boş; varsayılan en olur.</summary>
        public static string SteamLanguage { get; set; } = string.Empty;

        public static LanguageController Controller { get; private set; }

        private void Awake()
        {
            if (Controller != null)
            {
                // Sahne yeniden yüklendi (ör. ana menüye dönüş): kurulum zaten yapılmış, tekrarlanmaz.
                // Kopya yok edilmez; sahnedeki düğmeler (TR/EN) bu kopyayı hedefler ve statik Controller'a ulaşır.
                return;
            }

            DontDestroyOnLoad(gameObject);
            Controller = new LanguageController(new PlayerPrefsLanguageStore());
            Controller.Initialize(SteamLanguage);
        }

        /// <summary>UI Button OnClick için: dili değiştirir ve kaydeder.</summary>
        public void SetLanguage(string code) => Controller?.Change(code);
    }
}
