# UI

Menüler, HUD, gün sonu hesap ekranı ve defter. Assembly: `MrWashee.UI`. Tasarım: [docs/21](../../../../docs/21-kontroller-ve-arayuz.md), metinler [docs/20](../../../../docs/20-dil.md).

> **Durum (#62, #25, #10):** Açılış akışı (`Boot` → `MainMenu` → `Lobby` / `Venue`), ana menüde kayıt ("Devam et" / "Yeni oyun") ve gün sonu hesap defteri (`DayReportBook` prefab'ı) var. HUD: nişangâh ve etkileşim ipucu (#178). Duraklat menüsü, ayarlar ve Tab defteri (#191).

## Açılış akışı

| Sahne | Ne olur |
| ----- | ------- |
| `Boot` (build'de ilk sahne) | `BootLoader` kayıt servisini kurar (`SaveRuntimeHost.EnsureCreated`) ve `MainMenu`'yü yükler. Açılışta bir kez kurulacak servisler buraya bağlanır. |
| `MainMenu` | Kayıt yoksa "Oyna", varsa "Devam et" (oyun listesi) + "Yeni oyun" (docs/21, Ferhat'ın kararı). Hepsi seçimi `SaveRuntime`'a yazar ve → `Lobby` (Steam lobisi, #4). "Mekanı gez" → `Venue` (tek kişilik; ağ yoksa yerel host kurulur ve Player sisteminin gerçek oyuncusu doğar, #6). Oyunda ilk ESC fareyi bırakır, fare serbestken ESC ana menüye döner. "Çık" → oyunu kapatır. Dil düğmeleri (Türkçe/English) olduğu gibi duruyor. |
| `Lobby` | Steam lobisi (#4). Host'ta "Oyunu başlat" → `Venue` tüm oyunculara additive yüklenir, lobi ekranı ve kamerası kapanır (Networking README). Lobi panelinde rol düğmeleri (Roles). |

Düğmelerin `OnClick`'i `MainMenuController.OpenLobby / ToggleContinueList / ExploreVenue / Quit`'i çağırır. Liste satırları `ContinueEntryTemplate`'ten kodla kopyalanır; metni kod yazar (gün ve tarih), dil değişince yenilenir. Editörde `MainMenu` doğrudan açılırsa (Boot'suz) kayıt servisi menüde kurulur. **Öneri:** menü düzeni geçici, görsel stil seçilince değişir.

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Menu/MenuAction.cs` | Menü eylemleri. |
| `Menu/SceneFlow.cs` | Eylem → sahne adı. Düz C#. |
| `Menu/BootLoader.cs` | `Boot` sahnesinde; ana menüyü yükler. |
| `Menu/MainMenuController.cs` | Ana menü düğmelerini sahnelere bağlar; kayda göre "Oyna"/"Yeni oyun" ve "Devam et" listesi; menüye dönünce fareyi serbest bırakır. |
| `Menu/MainMenuModel.cs`, `Menu/ContinueEntry.cs` | Kayda göre menü: ilk düğme metni, "Devam et" satırları (en yeni önce, demo işareti), satır metni. Düz C#. |
| `DayReport/DayReportFlow.cs`, `DayReportModel.cs`, `DayReport.cs`, `DayReportLayout.cs` | Gün sonu hesabı akışı ve defter modeli. Düz C#. |
| `DayReport/DayReportController.cs`, `DayReportView.cs` | Oturuma bağlar / defteri çizer. |
| `Data/DayReportConfig.cs` + `.asset` | Defter bölümleri, gizli kalemler. |
| `Prefabs/DayReportBook.prefab` | Greybox defter (ekran üstü). |
| `Data/MainMenuConfig.cs` + `.asset` | "Devam et" listesinde en fazla oyun (5). |
| `Data/SceneFlowConfig.cs` | `ScriptableObject`: ana menü, lobi ve mekân önizleme sahnelerinin adları. |
| `Data/SceneFlowConfig.asset` | Varsayılan: `MainMenu`, `Lobby`, `Venue`. Yeni: `Assets > Create > MrWashee > UI > Scene Flow Config`. |
| `Tests/` | EditMode: eylem eşlemesi, `Boot` build'de ilk, config'teki sahneler build'de, `Boot`/`MainMenu` bağlantıları ve eksik script yok, menü modeli, kayıt düğmeleri/liste kalıbı bağlantıları. |

## Gün sonu hesabı (#10)

Tasarım: [docs/03](../../../../docs/03-gun-dongusu.md#gün-sonu-hesap-ekranı), [docs/21](../../../../docs/21-kontroller-ve-arayuz.md#gün-sonu-hesabı).

- `DayReportFlow` (düz C#): `DayEnded(N)` gelince defteri açar. Host "Devam"a basınca `DayReportConfirmed(N)` yayınlar ve kapanır; `Save` gün sonu kaydını bununla alır. İstemcide "Devam" yerine "Host bekleniyor" yazar, defter `DayStarted` gelince kapanır. Açıkken `MoneyChanged` gelirse rakamlar yenilenir (istemcide host'un anlık görüntüsü geç gelebilir).
- `DayReportModel` (düz C#): defteri `TreasurySnapshot`'tan kurar. **Hesap yapmaz:** her satır Economy'nin kalem kaydı (`LedgerLine`, kalem + para türü + gelir/gider), alttaki tutarlar Economy'nin bakiyesi. Yalnızca sıralar ve gruplar. İstemci host'un anlık görüntüsünü uyguladığı için herkes aynı rakamı görür.
- `DayReportConfig`: bölümler ve sırası, gizlenen kalemler (`sync`, `save_load`), düzende olmayan kalem için "Diğer".
  > **Öneri:** Varsayılan gruplama: Çamaşırhane (yıkama ücreti), Gazino (masa, içki, sepet parası, yakalanan hileci), Bahşiş, Aklama (kazanç değil, kirlinin temize dönmesi; oyun testinde çamaşırhane geliri sanılıyordu), Kesintiler (yakalanmayan hileci, haraç, rüşvet).
- `DayReportController`, oyun oturumu kurulunca `Bind(bus, treasury, isHost)` ile bağlanır. `DayReportView` çizer, rakam değiştirmez.
  > **Öneri:** Defter şimdilik ekran üstü greybox (`Prefabs/DayReportBook.prefab`). Masadaki defter ve kameranın inmesi (docs/21) oyun oturumu ve `Player`'ın `IUsableDevice`'ı gelince.

Bağlama (#101): `Session/VenueSession` `Bind`'ı çağırır; host "Devam"a basınca `DayReportConfirmed` istemcilere de gider ve istemcinin defteri de kapanır.

Ertesi günün polis rüşveti (#19): `PoliceBribeDue` (host'ta Suspicion yayınlar, istemciye ağdan gelir) defterde bakiyelerin üstünde bir satır olarak görünür (`report.bribe.next`), yalnızca ertesi güne aitse ve tutar > 0 ise. Olay defterden önce ya da sonra gelebilir.

Büyük mafyanın vadesi (#144): `DebtStatusChanged` (host'ta Economy yayınlar, istemciye ağdan gelir) vade haber verildiyse defterde "Mafya vadesine N gün: X ₺" satırı olarak görünür (`report.debt.next`, `DayReport.DebtDaysLeft/DebtAmount`). Haber verilmeden satır yok.

Şüphe durumu (docs/03): `SuspicionChanged` (host'ta Suspicion yayınlar, istemciye ağdan gelir) defterde bakiyelerin üstünde bir satır olarak görünür (`report.suspicion`, "Şüphe durumu: 63 / 100"), yalnızca bar açıksa (`IsRevealed`, 4. günden itibaren, docs/10). Olay defterden önce ya da sonra gelebilir; açık defter yenilenir.

> **Öneri:** Satırın biçimi (0-100 tam sayı, en yakına yuvarlanır; bar doluyken biriken fazla gösterilmez, o rüşvet satırına yansır) ve yeri (rüşvetin üstü) docs/03'te yok.

Geliştirme ekranına geçiş: "Devam"dan sonra yayınlanan `DayReportConfirmed` ile Upgrades açar (`UpgradeShop`), bkz. [Upgrades README](../Upgrades/README.md).

## Gün sonu gazetesi (#140)

Tasarım: docs/27.

- `DayAwards/DayAwardsFlow` (düz C#): `DayAwardsReady` gelince açılır, hesap defterinin üstünde durur (canvas sırası 15; defter 10, baskın 20). `AwardsShowSeconds` (25 sn, `DayReportConfig`) dolunca kendiliğinden kapanır. Host "Geç" → `DayAwardsDismissed`, herkeste kapanır; istemcinin "Geç"i yalnızca kendinde kapatır. `DayStarted`'ta da kapanır.
- `DayAwardsView`: başlık, manşet, ödül satırları, "Geç" ve "Fotoğraf çek". Açılırken gazete dönerek büyür (`AwardsPrintSeconds`). Fotoğraf `persistentDataPath/Screenshots/dayN_tarih.png`. Klavye/gamepad için "Geç" seçili gelir.
- `DayAwardsController`: oturum kurulunca `Bind(bus, isHost)` (`Session/VenueSession`).
- `Editor/DayAwardsSetup`: `MrWashee/Kurulum/Gun Sonu Gazetesi`. `AwardsConfig` + `SessionConfig` bağı, TR+EN metinler, `Prefabs/DayAwardsPaper.prefab` ve Venue'de örneği; tekrar çalıştırılabilir.
  > **Öneri:** Oyuncu adı şimdilik "Oyuncu N" (`awards.screen.player`); Steam adı oturum rehberine gelince değişir. Görünüş greybox; Cozy stil (#145) gelince değişir.

## Metinler

`UI` tablosu: `report.*` (defter başlığı, satır kalıbı, tutar, bakiye, ertesi günün rüşveti, şüphe durumu, "Devam", "Host bekleniyor"), `menu.main.play`, `menu.main.new_game`, `menu.main.continue`, `menu.main.continue_entry` (`{0}` gün, `{1}` tarih), `menu.main.continue_demo_entry`, `menu.main.explore`, `menu.main.quit` (TR + EN). `awards.screen.*` (gazete başlığı, satır kalıbı, "Geç", "Fotoğraf çek", "Oyuncu N", boş gün). `Ledger` tablosu: `section.*` (defter bölümleri) ve `category.<MoneyCategories id>` (kalem adları). `ledger.headline.*` (gazete manşetleri), `award.<ad>.name` ve `award.<ad>.stamp` (ödül adı ve damgası).

## Yayınladığı / dinlediği olaylar

- Yayınlar: `DayReportConfirmed` (yalnızca host, "Devam").
- Yayınlar: `DayAwardsDismissed` (yalnızca host, gazetede "Geç").
- Dinler: `DayEnded`, `DayStarted`, `DayReportConfirmed` (istemcide kapanır), `MoneyChanged`, `PoliceBribeDue`, `SuspicionChanged`, `DebtStatusChanged` (`DayReportFlow`).
- Dinler: `DayAwardsReady`, `DayAwardsDismissed`, `DayStarted` (`DayAwardsFlow`).

## HUD (#178)

`Hud/HudView.cs` (`Prefabs/PlayerHud.prefab`, `Venue` sahnesinde) yerel oyuncuyu okur: `PlayerInteractor.Focused`, `PlayerGrabber.Target` / `Held`. Neyin yazılacağına `HudPrompt` (düz C#) karar verir; sıra oyunun tuş önceliğiyle aynı: eldeki eşya, tutma, etkileşim.

- Eldeki eşya `Shared.IHeldPrompt` ile E'nin ne yapacağını söyleyebilir (ör. çuval: "Makineye at"). `.info` ile biten anahtar yalnızca bilgidir, tuş kutucuğu çıkmaz.
- Metin `IInteractable.PromptKey`'in `UI` tablosundaki karşılığıdır. Son satır yapılacak iş, önceki satırlar açıklama; baştaki "E · " atılır, tuş adı action'dan kutucuğa yazılır.
- Fare serbestken (defter, bilgisayar, Esc) ve oyuncu yerdeyken HUD gizlidir.
- `Wheel/`: NPC'nin arkasında açılan rulet çarkı ([docs/21](../../../../docs/21-kontroller-ve-arayuz.md#npc-seçenekleri)). `ChoiceWheels` hangi çarkların açık olduğunu tutar: E ile açılan seçenekler (`PlayerInteractor.Menu`) ve kendiliğinden belirenler (`NpcMoments`). `ChoiceWheelView` çizer, parçaları `WheelParts` + `WheelShape` çalışırken kurar (model dosyası yok), yerler ve hareket `WheelLayout`. Malzemeler `Art/Wheel/`, ayar `Data/ChoiceWheelConfig.asset` (`HudConfig` bağlar). Seçilemeyen seçenek soluk yazılır ve nedenini söyler.
- Sayılar ve renkler: `Data/HudConfig.asset`. Kurulum: `MrWashee/Kurulum/HUD`.

## Duraklat, ayarlar ve defter (#191)

Tasarım: [docs/21](../../../../docs/21-kontroller-ve-arayuz.md). Kurulum: `MrWashee/Kurulum/Menü ve Ayarlar` (`Editor/MenuSetup.cs`). `Upgrades`, `Gun Sonu Gazetesi` ya da `Suspicion` kurulumundan sonra yeniden çalıştırılır; renkleri ve fare bileşenini o ekler.

- `Pause/PauseMenu.cs` (`Prefabs/PauseMenu.prefab`, `Venue`): Esc açar ve kapatır, oyun durmaz. Açık pencerenin (kamera, sipariş) Esc'i önce o pencereyi kapatır (`GameStartRules.IsEscapeClaimed`). Oturumu kendisi kapatmaz: `GameMenu.RequestLeave()` → `LobbyController` ya da `LocalPlaySession`.
- `Pause/CursorHold.cs`: ekran açıkken fareyi serbest tutar, son ekran kapanınca eski haline döndürür. Defter ve gazetenin kökünde `FreeCursorWhileShown` bunu kullanır.
- `Settings/SettingsModel.cs` (düz C#): sınırlar, saklama (`PlayerPrefs`, `settings.*`), `GameSettings`'e (Shared) yayma. Sınırlar `Data/SettingsConfig.asset`'te. `SettingsApplier` sahne açılınca uygular ve ses sürgülerini mixer'a bağlar; efekt sürgüsü arayüz seslerini de yönetir.
- `Settings/KeyBindingRow.cs`: tuş atama. Yalnızca klavye tuşu kabul eder, Esc vazgeçer.
- `Notebook/NotebookText.cs` (düz C#) + `NotebookController.cs` (`Prefabs/Notebook.prefab`): Tab defteri. Bilgiyi `VenueSession` verir; notlar host'tan istemciye gider.
  > **Öneri:** Sayfa yalnızca fare tekerleğiyle döner; A/D yürümeyle çakışıyor.
- `Menu/PanelFade.cs`, `HoverHint.cs`, `MenuSounds.cs`, `Pause/ButtonFeel.cs`: geçiş, ipucu satırı, düğme sesi ve düğmenin büyüyüp küçülmesi.
