namespace MrWashee.Shared
{
    /// <summary>
    /// Ekrana yazılan her metnin tek giriş noktası: <c>Loc.Get("UI", "menu.title.main")</c>.
    /// Düz metin koda ya da prefaba yazılmaz (docs/20).
    /// </summary>
    public static class Loc
    {
        public static ITextProvider Provider { get; set; }

        /// <summary>Metni getirir. Sağlayıcı ya da kayıt yoksa anahtarın kendisini döner (boş ekran yerine hatayı gösterir).</summary>
        public static string Get(string table, string key)
        {
            var text = Provider?.Get(table, key);
            return string.IsNullOrEmpty(text) ? key : text;
        }
    }
}
