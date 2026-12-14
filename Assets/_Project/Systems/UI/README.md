# UI

Menüler, HUD, gün sonu hesap ekranı ve defter. Assembly: `MrWashee.UI`. Tasarım: [docs/21](../../../../docs/21-kontroller-ve-arayuz.md), metinler [docs/20](../../../../docs/20-dil.md).

> **Durum (#62):** Yalnızca açılış akışı var: `Boot` → `MainMenu` → `Lobby` / `Venue`. HUD ve hesap ekranı (#10) sonra gelir.

## Açılış akışı

| Sahne | Ne olur |
| ----- | ------- |
| `Boot` (build'de ilk sahne) | `BootLoader` hemen `MainMenu`'yü yükler. Açılışta bir kez kurulacak servisler ileride buraya bağlanır. |
| `MainMenu` | "Oyna" → `Lobby` (Steam lobisi, #4). "Mekanı gez" → `Venue` (tek kişilik greybox önizleme, #5). "Çık" → oyunu kapatır. Dil düğmeleri (Türkçe/English) olduğu gibi duruyor. |

Düğmelerin `OnClick`'i `MainMenuController.OpenLobby / ExploreVenue / Quit`'i çağırır. **Öneri:** menü düzeni geçici, görsel stil seçilince değişir.

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Menu/MenuAction.cs` | Menü eylemleri. |
| `Menu/SceneFlow.cs` | Eylem → sahne adı. Düz C#. |
| `Menu/BootLoader.cs` | `Boot` sahnesinde; ana menüyü yükler. |
| `Menu/MainMenuController.cs` | Ana menü düğmelerini sahnelere bağlar; menüye dönünce fareyi serbest bırakır. |
| `Data/SceneFlowConfig.cs` | `ScriptableObject`: ana menü, lobi ve mekân önizleme sahnelerinin adları. |
| `Data/SceneFlowConfig.asset` | Varsayılan: `MainMenu`, `Lobby`, `Venue`. Yeni: `Assets > Create > MrWashee > UI > Scene Flow Config`. |
| `Tests/` | EditMode: eylem eşlemesi, `Boot` build'de ilk, config'teki sahneler build'de, `Boot`/`MainMenu` bağlantıları ve eksik script yok. |

## Metinler

`UI` tablosu: `menu.main.play`, `menu.main.explore`, `menu.main.quit` (TR + EN).

## Yayınladığı / dinlediği olaylar

Yok.
