# Shared / Localization

Oyundaki her metnin Türkçe + İngilizce gelmesini sağlayan altyapı. Tasarım kaynağı: [docs/20-dil.md](../../../../docs/20-dil.md). Paket: `com.unity.localization` (sürüm [`versions.json`](../../../../tools/agent-env/versions.json)'da sabit).

## Kullanım

- Koda ya da prefaba **düz metin yazılmaz**. Metin `Loc.Get(LocTables.UI, "menu.sample.greeting")` ile ya da sahnede `LocalizeStringEvent` ile tablodan gelir.
- **Anahtar biçimi:** `sistem.yer.anlam`, tam üç parça, İngilizce, küçük harf, `a-z 0-9 _` (`entry.password.prompt`). Biçimi `TextKey.IsValid` denetler.
- **Tablolar:** `UI`, `Dialogue`, `Customers`, `OldMan`, `Ledger`, `Tutorial` (`LocTables`). Bir sistemin metni kendi tablosunda; hepsi `Data/Tables/` altında.
- **Yeni metin:** Türkçe hücreyi yaz, İngilizce çeviriyi aynı PR'da ekle. Çeviri bilinmiyorsa İngilizce hücreye `[TODO] ` ile başlayan geçici metin yaz.
- **Büyük/küçük harf:** `ToUpperInvariant()` / `ToLowerInvariant()`, karşılaştırma `StringComparison.Ordinal`. (`TextKey.Normalize`, `TextKey.Equals` bunu yapar.)
- **Font:** Türkçe karakterli (ğüşıİöçĞÜŞÖÇ) TextMeshPro font asset'i `Fonts/NotoSans-Regular SDF.asset` (Noto Sans, OFL). Yeni TMP metinlerde bunu ata.
- **Atlas Static:** font asset'i Static atlas modundadır; Play modunda ve build'de dosya değişmez. Atlasta ASCII, Türkçe harfler, ₺ ve tablolardaki tüm karakterler var. Tabloya atlasta olmayan bir karakter eklenirse (ör. yeni sembol) atlasa eklenmeli: font asset'i geçici olarak Dynamic'e al, `TryAddCharacters` ile ekle, tekrar Static yap. Eksik karakter ekranda kare olarak görünür.

## Başlangıç dili ve değiştirme

`LocalizationBootstrap` (ilk kopya sahneler arası yaşar; sahne yeniden yüklenince gelen kopya kurulumu atlar ama yok edilmez, çünkü o sahnenin dil düğmeleri onu hedefler) açılışta `LanguageController.Initialize` çağırır:

1. `PlayerPrefs`'te kayıtlı dil (`language`) varsa o.
2. Yoksa Steam dili `turkish` ise `tr`, değilse `en` (`LanguageResolver`).

Ayarlardan değişim: `LocalizationBootstrap.Controller.Change("tr" | "en")`; seçim `PlayerPrefs`'e yazılır, `LocalizeStringEvent` bağlı metinleri yeni karede günceller.
`LocalizationBootstrap.SteamLanguage` alanına Steam dili, Steam başlatılınca (#4) yazılır. Şimdilik boş, yani Steam bağlanana kadar varsayılan `en`.

## Dosyalar

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Loc.cs` | `Loc.Get(table, key)`: metni getirir; yoksa anahtarın kendisini döner. |
| `ITextProvider.cs`, `UnityTextProvider.cs` | Metin kaynağı arayüzü ve Unity Localization uygulaması. |
| `LanguageCodes.cs`, `LanguageResolver.cs` | Dil kodları ve başlangıç dili seçimi (düz C#). |
| `ILanguageStore.cs`, `PlayerPrefsLanguageStore.cs` | Seçilen dilin saklanması. |
| `LanguageController.cs` | Dili uygular ve saklar. |
| `LocalizationBootstrap.cs` | Açılışta bağlayan `MonoBehaviour`. |
| `TextKey.cs`, `LocTables.cs` | Anahtar biçimi ve tablo adları. |
| `Data/` | `Localization Settings`, `Locales/` (tr, en), `Tables/` (6 tablo). |
| `Fonts/` | Noto Sans (OFL) ve TMP font asset'i. |

## Örnek

`MainMenu` sahnesinde `UI/menu.sample.greeting` tablodan gelir; "Türkçe" / "English" düğmeleri dili değiştirir. Bu geçici bir örnektir, ana menü gerçek arayüzü gelince değişir.
