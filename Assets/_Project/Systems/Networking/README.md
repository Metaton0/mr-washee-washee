# Networking

Ağ, Steam lobisi ve bağlantı kopması. Assembly: `MrWashee.Networking`. Tasarım: [docs/09](../../../../docs/09-ag.md), [docs/16](../../../../docs/16-baglanti-kopmasi.md), [docs/23](../../../../docs/23-steam.md).

> **Durum (#4, 3c; #6/#7 son adım):** Oturum çekirdeği, Steam lobisi, FishNet bağlantısı, greybox `Lobby` sahnesi, kayıt baytı taşıma (host → istemci), oturum rehberi (`SessionDirectory`), lobiden mekana geçiş ("Oyunu başlat") ve oturum servisleri (`SessionServicesConfig`: rol servisi) var.

## Paketler (sürümler ekip kararıdır)

| Paket           | Sürüm      | Nerede                                                                                 |
| --------------- | ---------- | -------------------------------------------------------------------------------------- |
| FishNet         | 4.7.4      | `Packages/manifest.json`, [`versions.json`](../../../../tools/agent-env/versions.json) |
| FishySteamworks | 4.1.1      | Kaynak `Assets/Plugins/FishySteamworks/` (UPM paketi asmdef'siz olduğu için derlenmez), bkz. `README-KAYNAK.md` |
| Steamworks.NET  | 2025.165.0 | `Packages/manifest.json`                                                               |
| Multiplayer Play Mode | 2.0.2 | `Packages/manifest.json`; yalnızca Editor (yerel iki oyuncu denemesi) |

Sürüm değişikliği: `versions.json` + [docs/17](../../../../docs/17-gelistirme-ortami.md) tablosu + [ASSETS.md](../../../../ASSETS.md) aynı PR'da.

## İçerik

| Dosya                        | Ne işe yarar                                                                             |
| ---------------------------- | ---------------------------------------------------------------------------------------- |
| `MrWashee.Networking.asmdef` | Sistem assembly'si (`Shared`, FishNet, Steamworks.NET, Localization, TMP, UGUI).         |
| `SessionRules.cs`            | Kabul kuralı: oturum dolu mu (varsayılan 5 oyuncu, 6. katılamaz). Düz C#.                |
| `LobbyFilter.cs`             | Steam lobi aramasında yalnızca bizim lobilerimizi (`game` + `buildId`) seçer. Düz C#.    |
| `INetworkBackend.cs`         | Taşıma katmanı soyutlaması (istemci bağlandı/ayrıldı, host koptu, reddet). FishNet uygulaması `FishNetBackend`. |
| `SessionCoordinator.cs`      | Oyuncu listesi: `PlayerId` verir, dolu oturumu reddeder, aynı Steam kimliği dönünce eski `PlayerId`, host kopunca `HostDisconnected`. Düz C#. |
| `SessionDirectory.cs`       | `ISessionDirectory` uygulaması (host): FishNet bağlantı numarası → Steam kimliği → `PlayerId`; host'un kendi istemcisi host oyuncusu. `LobbyController.Directory` ile verilir. Düz C#. |
| `SessionState.cs`            | `Idle`, `Hosting`, `Client`, `Ended`. |
| `Data/SteamConfig.cs`        | `ScriptableObject`: AppID (480 = Spacewar), `game` anahtarı, `buildId`, en fazla oyuncu. |
| `Observing/NetworkLoadedSceneCondition.cs` + `Data/NetworkLoadedSceneCondition.asset` | `NetworkRoot` ve `LocalNetworkRoot`'taki `ObserverManager`'ın varsayılan koşulu: ağdan yüklenen sahnenin (`Venue`) nesneleri istemciye, istemci o sahneyi yükleyince gösterilir. Yerel açılan sahneler (lobi, doğrudan `Venue`) herkese açık. |
| `Observing/NetworkLoadedScenes.cs` | Ağdan yüklenen sahne adları (`StartGame` işaretler, `LobbyController` kapanınca temizlenir). |
| `FishNetBackend.cs`          | `INetworkBackend`'in FishNet uygulaması. Bağlantının Steam kimliğini FishySteamworks adresinden okur; host'un kendi istemcisini saymaz. |
| `HostClientRules.cs`         | Host'un kendi istemcisini bağlantı başlarken tanır (FishySteamworks ona 32767 numarasını ayırır). FishNet'in `IsLocalClient`'ı o anda henüz `false` döner; bu kural olmadan oturum host'u "host kimliğiyle gelen yabancı" sanıp atar. Düz C#. |
| `LobbyKeys.cs`, `LobbyInfo.cs`, `LobbyBrowser.cs` | Lobi veri anahtarları, lobi özeti, lobi listesi süzme (oyun/sürüm eşleşmesi, dolu lobiler elenir) ve `+connect_lobby` okuma. Düz C#. |
| `Steam/SteamManager.cs`      | Steam API'sini başlatır (Steamworks.NET resmî örneği, değiştirilmedi, kamu malı). Sahnede bir tane durur. |
| `Steam/SteamLobbyService.cs` | Steam lobisi: kur (yalnızca arkadaşlar), davet (Steam arayüzü), katıl, ara. `game`/`buildId` verisi lobiye yazılır, katılırken doğrulanır. |
| `UI/LobbyController.cs`      | Akışı bağlar: Steam lobisi + FishNet + `SessionCoordinator`. Oturum olaylarını `Bus` (EventBus) üzerinden yayınlar. |
| `GameStartRules.cs`          | "Oyunu başlat" kimde/ne zaman çalışır (host'un kendi istemcisi bağlanmadan çalışmaz); host'un istemcisi koptu mu; oyundayken ESC kuralı. Düz C#. |
| `GameMenu.cs`                | Duraklat menüsü ile oturum arasındaki köprü (#191): menü varsa ESC oturumu kapatmaz, menüdeki "Ana menüye dön" `RequestLeave()` ile ister. |
| `DeskSeat.cs`                | Sipariş ekranı ve kamerada kalkan oyuncunun ekranı, host onaylayana kadar kapalı kalır. Düz C#. |
| `Data/SessionServicesConfig.cs` + `.asset` | Host oturumu açınca global doğan ağ servisleri. Varsayılan: Roles'un `RoleService.prefab`'ı. Yeni: `Assets > Create > MrWashee > Networking > Session Services Config`. |
| `SessionServices.cs`         | Listeyi host'ta `SetIsGlobal(true)` ile doğurur. |
| `Prefabs/LocalNetworkRoot.prefab` | Ağsız "Mekanı gez" için yerel `NetworkManager` (Tugboat, `DontDestroyOnLoad` kapalı). Player'ın `LocalPlaySession`'ı kullanır; aynı `DefaultPrefabObjects`. |
| `UI/LobbyEscape.cs`          | Lobi ekranında ESC: lobideysen lobiden çık, değilsen ana menüye dön. Düz C#. Steam yokken de "Ana menüye dön" düğmesi ve ESC çalışır; lobi kur/ara düğmeleri kapanır. |
| `UI/LobbyView.cs`            | Greybox lobi ekranı. Metinler `Loc` ile `UI` tablosundan (`lobby.*`). **Öneri:** düzen geçici, görsel stil seçilince değişir. |
| `Prefabs/NetworkRoot.prefab` | `NetworkManager` + `TransportManager` + `FishySteamworks` (Peer To Peer). `Lobby` sahnesinde bir örneği var. |
| `Data/SteamConfig.asset`     | Varsayılan değerler: AppID 480, `game = mrwashee`, `buildId = dev`, 5 oyuncu. |
| `Saving/SaveBlobTransfer.cs` | Host `ISaveBlobSource` baytlarını (`PublishLatest`) tüm istemcilere yollar; istemci alıp `ISaveBlobStore`'a kopyasını yazar. Sürüm, boyut ve boş kayıt denetimi; host kendi istemcisine gelen mesajı yok sayar. Düz C#. |
| `Saving/ISaveBlobChannel.cs`, `Saving/FishNetSaveChannel.cs` | Taşıma soyutlaması ve FishNet uygulaması (`SaveBlobBroadcast`, güvenilir kanal). |
| `Saving/SaveBlobProtocol.cs`, `Saving/SaveBlobResult.cs` | Mesaj sürümü (`1`) ve sonuç/ret nedenleri. |
| `LocalTest/LocalTestRole.cs` | `LocalTestRules.Decide`: bu Editor yerel denemede host mu, istemci mi, hiçbiri mi; yeniden deneme sınırı; Tugboat bağlantı anahtarı (`KeyFor`). Düz C#. |
| `LocalTest/LocalMultiplayerTest.cs` | MPPM'den "ana Editor mü / etiketler" bilgisini okuyup `Decide`'a verir. Build'de her zaman `None` (`#if UNITY_EDITOR`); MPPM paketi yoksa `MRWASHEE_MPPM` tanımlanmaz, ana Editor varsayılır. |
| `Data/LocalMultiplayerTestConfig.cs` + `.asset` | Açık/kapalı, adres `127.0.0.1`, port `7770`, bağlanma deneme sayısı, `LocalNetworkRoot` prefab'ı. `Lobby` sahnesindeki `LobbyController._localTest`. |
| `Tests/`                     | EditMode testleri (`MrWashee.Networking.Tests`).                                         |

## Veri (ScriptableObject)

- `SteamConfig`: AppID, lobi anahtarı, `buildId`, en fazla oyuncu, en büyük kayıt boyutu (`MaxSaveBytes`, varsayılan 256 KiB). Sayılar kodda değil burada. Kök dizindeki `steam_appid.txt` ile **aynı AppID**'yi taşımalı (docs/23). `steam_appid.txt` `.gitignore`'da olduğu için git'e girmez; herkes kendi makinesinde `480` yazan bir dosya oluşturur.
- `SteamConfig.asset` `Data/` klasöründe hazır. Yeni bir tane: `Assets > Create > MrWashee > Networking > Steam Config`.

## Yayınladığı / dinlediği olaylar

`SessionCoordinator` yayınlar: `PlayerJoined`, `PlayerLeft`, `HostDisconnected` ([Shared README](../../Shared/README.md)). `LobbyController.Bus` bunları taşır; başka sistemler bu `EventBus` örneğini dinler.

## Lobiden mekana geçiş (#6)

> **Öneri:** Tasarımda yok; bu akış Ferhat'ın "Efe'nin kararını beklemeye gerek yok" onayıyla öneri olarak kuruldu.

- Lobi panelinde yalnızca host'ta **"Oyunu başlat"** (`lobby.button.start`). `LobbyController.StartGame()` `Venue` sahnesini FishNet `SceneManager.LoadGlobalScenes` ile **global ve additive** (`ReplaceOption.None`) yükler: `Lobby` sahnesi, oturum, Steam lobisi ve `LobbyController` yaşamaya devam eder.
- Her makinede yükleme bitince (`OnLoadEnd`) `Venue` aktif sahne olur, lobi ekranı (`LobbyView.SetVisible(false)`) ve lobi kamerası kapanır. Sonradan katılan oyuncuya FishNet global sahneyi kendisi yükler; aynı yoldan mekana girer.
- Host'un kendi istemcisi koparsa oturum kapanır: oyundayken "Host bağlantısı koptu", lobideyken "Lobiye bağlanılamadı" görünür. Yoksa host oyuncusuz ve kamerasız siyah ekranda kalırdı.
- `Lobby` sahnesi kapanınca `LobbyController` ağ yöneticisini de siler. `NetworkRoot` sahneler arası yaşar; kalırsa FishNet bir sonraki lobinin yöneticisini siler ve ikinci "Lobi kur" çalışmaz.
- Oyuncu karakterlerini Player'ın `PlayerSpawner`'ı doğurur (Player README). Kimliği `LobbyController` verir: `ISessionDirectoryProvider` (Shared) olarak `Directory`.
- Sipariş ekranı veya CCTV açıksa ESC o pencereyi kapatır. Lobi aynı karede bu tuşu işlemez. Diğer durumlarda ilk ESC fareyi bırakır (Player), fare serbestken ESC oturumdan çıkar ve ana menüye döner (eski davranış: tek sahne yükleme). Host koparsa lobi ekranı geri gelir ve "Host bağlantısı koptu" görünür.
- Host oturumu açınca (`ServerManager` başladı) `SessionServicesConfig`'teki servisler global doğar (rol servisi; lobide rol seçimi bunun için).
- `Venue`'deki sahne ağ nesneleri (gün düğmesi, kapı masası…) istemciye ancak istemci `Venue`'yi yükleyince gönderilir (`NetworkLoadedSceneCondition`, #101). Bu koşul olmadan istemci, sahneyi yüklemeden gelen nesneleri bulamıyor ("SceneId not found") ve bu nesneler istemcide hiç doğmuyordu.

## Kayıt taşıma (host → istemci)

- Oturum başladıktan sonra `Save` sistemi (#25) `LobbyController.AttachSave(source, store)` çağırır; host her otomatik kayıttan sonra `SaveTransfer.PublishLatest()` çağırır. `Networking` kaydı yalnızca bayt dizisi olarak taşır, formatı bilmez (docs/16).
- Mesaj: `SaveBlobBroadcast { Version, Data }`, güvenilir kanal, sürüm `1`. Bilinmeyen sürüm, boş ya da `MaxSaveBytes`'tan büyük veri reddedilir (`SaveBlobTransfer.Rejected`).
- Kayda yalnızca host yazar; istemci aldığı baytların kopyasını saklar. Geç katılan oyuncu bir sonraki kayıtla kaydı alır.
- İstemci kayıt kanalını bağlayınca son kaydı ister. Host yanıtı yalnızca isteği gönderen bağlantıya yollar.

## Lobiyi elle denemek

1. Steam açık olsun, kök dizinde `steam_appid.txt` (içinde `480`) bulunsun.
2. `Lobby` sahnesini aç, Play. "Lobi kur" arkadaşlara açık bir lobi kurar; "Arkadaş davet et" Steam davet penceresini açar.
3. İkinci Steam hesabı (başka makine/build) "Lobileri ara" ile katılır ya da davetle açılır (`+connect_lobby`).
4. Host kapanınca istemcide "Host bağlantısı koptu" ekranı çıkar, düğme `MainMenu`'ya döner.

## İki oyuncuyu Editor'de denemek (Multiplayer Play Mode, Steam'siz)

> **Öneri:** Tasarımda yok; build almadan denemek için Ferhat'ın onayıyla eklendi. Kararlar:
> - Yalnızca Editor'de çalışır; build'de kod yolu kapalı (`LocalMultiplayerTest.CurrentRole` build'de `None`), Steam akışı değişmez.
> - Ana Editor **host**, sanal oyuncular **istemci** (Tugboat, `127.0.0.1:7770`). Ana Editor'de Steam açıksa (Steam başlatılabildiyse) Steam akışı korunur; o zaman yerel deneme için ana Editor'e MPPM'de `Host` etiketi verilir. `Host`/`Client` etiketi her durumda kazanır.
> - Steam kimliği olmadığı için oyuncu anahtarı bağlantı numarasından üretilir (`LocalTestRules.KeyFor`); katılma, bağlantı başlangıç sahnelerini yükleyince sayılır (host'un kendi istemcisi sayılmaz).
> - Kapatmak için `LocalMultiplayerTestConfig.asset` > `Enabled` kapalı.

1. **Window > Multiplayer > Multiplayer Play Mode**. **Player 2**'yi işaretle (ilk açılış bir-iki dakika sürer).
2. Steam açıksa ana Editor satırında etiket olarak **Host** seç (etiket listesi `ProjectSettings/VirtualProjectsConfig.json`'da). Steam kapalıysa gerek yok.
3. `Lobby` sahnesini aç, **Play**. Ana Editor'de Console'da `Yerel çok oyunculu deneme: Host`, Player 2'de `... Client` yazar; lobide "Oyuncular: 2/5" görünür.
4. Her pencerede ayrı rol seç; host'ta **Oyunu başlat**. İki karakter `Venue`'da `PlayerSpawn_1`/`PlayerSpawn_2`'de doğar, birbirini görür.
5. Bitirince Play'i durdur. Sanal oyuncular kodu ve sahneyi ana projeden okur (salt okunur); değişiklikleri ana Editor'de yap.

## Kurallar

- Ağ kodu FishNet API'siyle yazılır; her zaman `using FishNet...` (NGO eklenmez) ([docs/09](../../../../docs/09-ag.md)).
- Oyun durumunu yalnızca host değiştirir. Gerçek host göçü yok: host düşerse oturum biter ([docs/16](../../../../docs/16-baglanti-kopmasi.md)).
- `Save` ağ kodunu bilmez; `Networking` kaydı bayt dizisi olarak taşır.
