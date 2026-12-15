# UI

Menüler, HUD, gün sonu hesap ekranı ve defter. Assembly: `MrWashee.UI`. Tasarım: [docs/21](../../../../docs/21-kontroller-ve-arayuz.md), metinler [docs/20](../../../../docs/20-dil.md).

> **Durum (#62, #25):** Açılış akışı (`Boot` → `MainMenu` → `Lobby` / `Venue`) ve ana menüde kayıt ("Devam et" / "Yeni oyun") var. HUD ve hesap ekranı (#10) sonra gelir.

## Açılış akışı

| Sahne | Ne olur |
| ----- | ------- |
| `Boot` (build'de ilk sahne) | `BootLoader` kayıt servisini kurar (`SaveRuntimeHost.EnsureCreated`) ve `MainMenu`'yü yükler. Açılışta bir kez kurulacak servisler buraya bağlanır. |
| `MainMenu` | Kayıt yoksa "Oyna", varsa "Devam et" (oyun listesi) + "Yeni oyun" (docs/21, Ferhat'ın kararı). Hepsi seçimi `SaveRuntime`'a yazar ve → `Lobby` (Steam lobisi, #4). "Mekanı gez" → `Venue` (tek kişilik greybox önizleme, #5). "Çık" → oyunu kapatır. Dil düğmeleri (Türkçe/English) olduğu gibi duruyor. |

Düğmelerin `OnClick`'i `MainMenuController.OpenLobby / ToggleContinueList / ExploreVenue / Quit`'i çağırır. Liste satırları `ContinueEntryTemplate`'ten kodla kopyalanır; metni kod yazar (gün ve tarih), dil değişince yenilenir. Editörde `MainMenu` doğrudan açılırsa (Boot'suz) kayıt servisi menüde kurulur. **Öneri:** menü düzeni geçici, görsel stil seçilince değişir.

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Menu/MenuAction.cs` | Menü eylemleri. |
| `Menu/SceneFlow.cs` | Eylem → sahne adı. Düz C#. |
| `Menu/BootLoader.cs` | `Boot` sahnesinde; ana menüyü yükler. |
| `Menu/MainMenuController.cs` | Ana menü düğmelerini sahnelere bağlar; kayda göre "Oyna"/"Yeni oyun" ve "Devam et" listesi; menüye dönünce fareyi serbest bırakır. |
| `Menu/MainMenuModel.cs`, `Menu/ContinueEntry.cs` | Kayda göre menü: ilk düğme metni, "Devam et" satırları (en yeni önce, demo işareti), satır metni. Düz C#. |
| `Data/MainMenuConfig.cs` + `.asset` | "Devam et" listesinde en fazla oyun (5). |
| `Data/SceneFlowConfig.cs` | `ScriptableObject`: ana menü, lobi ve mekân önizleme sahnelerinin adları. |
| `Data/SceneFlowConfig.asset` | Varsayılan: `MainMenu`, `Lobby`, `Venue`. Yeni: `Assets > Create > MrWashee > UI > Scene Flow Config`. |
| `Tests/` | EditMode: eylem eşlemesi, `Boot` build'de ilk, config'teki sahneler build'de, `Boot`/`MainMenu` bağlantıları ve eksik script yok, menü modeli, kayıt düğmeleri/liste kalıbı bağlantıları. |

## Metinler

`UI` tablosu: `menu.main.play`, `menu.main.new_game`, `menu.main.continue`, `menu.main.continue_entry` (`{0}` gün, `{1}` tarih), `menu.main.continue_demo_entry`, `menu.main.explore`, `menu.main.quit` (TR + EN).

## Yayınladığı / dinlediği olaylar

Yok.
