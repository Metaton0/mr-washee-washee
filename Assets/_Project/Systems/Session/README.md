# Session

Oyun oturumunun tek bağlama noktası (composition root). Assembly: `MrWashee.Session`. Issue #101.

Sistemler birbirini tanımaz; `Networking` de sistemleri tanımaz. Hepsini tanıyan tek yer burası: `Venue` sahnesindeki
`VenueSession` ortak parçaları kurar ve sahnedeki sistemlere dağıtır.

## Ne kurulur

| Parça | Host | İstemci |
| ----- | ---- | ------- |
| Olay yolu (`EventBus`) | Lobiden gelindiyse `LobbyController.Bus`, yoksa yeni | aynı |
| Tohum (`RunSeed`) | Ana menüde seçilen oyunun tohumu (`SaveRuntime.Selected`), yoksa yeni | aynı yol |
| Kasa (`Treasury`) | `EconomyConfig.CreateTreasury(bus, true)` — tek kasa | yetkisiz; host'un anlık görüntüsü (ObserversRpc) |
| Şüphe (`SuspicionMeter`) | `SuspicionConfig.CreateMeter(bus, true)` | yetkisiz; anlık görüntü |
| Gün (`DayCycleController`) | yetkili; gün tanımları `SessionConfig`'ten | yetkisiz; anlık görüntü `DayStarted`/`DayEnded` yayınlar |
| Polis (`PoliceBribe`, `CopDirector`, #19) | ölçerden sonra, gün döngüsünden önce kurulur; oyuncu çarpanı `SessionConfig.PlayerScaling`'ten | yok; `PoliceBribeDue` ve `VenueRaided` ObserversRpc ile gelir |

Bağlanan sistemler (sahnede ne varsa): `CustomerDirector` (olay yolu + tohum, host), `EntryController` (host),
`GangController`, `TablesController`, `CheatingController`, `MachinesController`, `BarController` (içki ve bahşiş, #21),
`LaunderingController` (makinelerden sonra; aklama eylemini makinelere verir), `BasketsController`,
`OldManController`, `PropsController`, `DayReportController` (hesap defteri), `SuspicionBarView`, `RaidScreenView` (herkes),
`UpgradesController` (masalardan sonra; 3. masa geliştirmesi `TablesController.Tables`'a masa ekler, #23), `OrdersController` (barın ardından; gün içi sipariş, kurye, hırsız, #142), `BuildController` (siparişin ardından; gün sonu build modu ve duvar yıkma, `state.venue` kaydı, müşteri NavMesh'ini yeniden kurmak için `CustomerDirector`'ı alır, #143), `DebtController` (büyük mafyanın vadesi, `state.debt` kaydı; seed'den `"Debt"` rastgelesi ve oyuncu sayısının "Haraç, rüşvet tabanı" çarpanı, #144), `CatController` (mekan kedisi; seed'den `"Cat"` rastgelesi, akıl yalnızca host'ta, #145). CCTV monitörü
bağlanmaz: CCTV'nin alınıp alınmadığını `IUpgradeState`'ten sorar.

Polis (#19): host'ta günün `CopVisitsPlanned` planı `CustomerDirector.PlanCops`'a verilir (polisler müşteri olarak doğar).
Baskında (`VenueRaided`) `SessionGraph.IsRaided` olur: gün sayacı durur, gün bitirilemez, yeni gün açılmaz; host bir sonraki
karede müşteri akışını durdurur. Baskın ekranı açılır, "Ana menüye dön" bağlantıyı kapatır.

Kayıt: host'ta `TreasurySaveable`, `SuspicionSaveable` (rüşvet dönemi ve bekleyen rüşvetle), `GangSaveable`, `OldManSaveable`, `UpgradesSaveable` ve `OrderBook` `SaveService`'e kaydolur;
devam edilen oyunda `SaveRuntime.RestoreSelected()` durumu yükler, gün `LastCompletedDay`'den sürer. `AutoSaver` gün
başında ve hesap onayında yazar; lobiden gelindiyse `LobbyController.AttachSave` ile kayıt istemcilere de gider. Devamda ilk otomatik kayıttan önce de seçilen kayıt gönderilebilir.
"Mekanı gez" ve editörde doğrudan `Venue` (seçilmiş oyun yok): kayıt yazılmaz.

## Gün akışı

1. Gün düğmesi (`DayButton`, çamaşırhanede tezgâhın yanında) — E: günü başlat. Host `DayStarted(N)` yayınlar, müşteriler gelir, gün olayları (`DayEventTriggered`) `SessionConfig`'teki gün tanımlarından zamanında tetiklenir; üstüne tohumdan çekilen rastgele olaylar eklenir (`SessionConfig._randomEvents`, [DayCycle](../DayCycle/README.md)).
2. Aynı düğme — E: "Günü bitir". Host basarsa gün biter; istemci basarsa host'un da basması (onay) beklenir (docs/03).
3. `DayEnded` → hesap defteri iki oyuncuda da açılır (`DayReportController`). Host "Devam" → `DayReportConfirmed` → kayıt; ancak bundan sonra yeni gün açılabilir. Onay bilgisi son gün görüntüsünde kalır. Geç katılan oyuncuda defter yeniden açılmaz.

İstemcinin basışı mevcut etkileşim yolundan (`PlayerInteractor` → ServerRpc) host'a gider; oyun durumunu yalnızca host değiştirir.

**1. gün:** yaşlı adam anahtarları verip gidene kadar `SessionGraph.OpeningHeld` doğrudur; gün saati, gün olayları ve müşteri gelişleri bekler (docs/05). "Günü bitir" çalışır.

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `SessionGraph.cs` | Ortak parçalar ve gün kuralları (gün sürerken / hesap onaylanmadan yeni gün yok). Düz C#. |
| `DayPlanBook.cs` | Gün numarası → plan; tanımsız gün varsayılan süreyle. Düz C#. |
| `SnapshotCodec.cs` | Kasa görüntüsü ↔ RPC dizileri. Düz C#. |
| `Runtime/VenueSession.cs` | Sahne ağ nesnesi: kurar, bağlar, görüntüleri yollar (`ObserversRpc`, `BufferLast`: geç katılan da alır). |
| `Runtime/DayButton.cs` | Gün düğmesi (`IInteractable`). |
| `Data/SessionConfig.cs` + `.asset` | Kasa, şüphe ayarları ve gün tanımları (`DayCycle/Data/Day*.asset`). |
| `Tests/` | EditMode: gün sırası, devam, istemci onayı, istemci aynı bakiyeyi görür, büyük arbede şüpheyi artırır, haraç + masa geliri + yakalanmayan hileci tek kasada. |

## Sistemlerin eski kendi kendine bağlanması

- `CustomerDirector`: kendi olay yolu/tohumu yalnızca bağlayıcı yokken (sistemin kendi test sahnesi) kullanılır; `Venue`'de `Bind` ile ortak yola geçer. Editör test günü bağlanınca çalışmaz; günü düğme başlatır.
- `GangController.TryAutoBind` ve ayrı kasası kaldırıldı.
- `CheatingController.TryAutoBind` (#15) kaldırıldı.
- `PlayerCombat` olay yolu değişince yeniden abone olur.

## Metinler

`UI` tablosu: `session.prompt.start_day` ("E · Günü başlat" / "E · Start the day"), `session.prompt.end_day` ("E · Günü bitir" / "E · End the day").

## Gün sonu gazetesi (#140)

Host'ta `SessionConfig.Awards` doluysa `DayAwardsTracker` kurulur (oyuncu listesi sahnedeki `PlayerAvatar`'lardan). `DayAwardsReady` ve `DayAwardsDismissed` istemcilere `ObserversRpc` ile gider (tampon yok: geç katılan eski gazeteyi görmez). `DayAwardsController`'lar `Bind(bus, isHost)` ile bağlanır.

## Günü bitir isteği (#176)

> **Öneri:** Kural aynı (istemci ister, host onaylar), istek artık görünüyor. `SessionGraph.RequestEndDay` istemciden gelen her basışta `DayEndAsked` yayınlar (Feedback tezgahta zil çalar); `DayButton` onay bekleyene kadar herkeste atar ve kırmızı yanar. Host "Arkadaşın günü bitirmek istiyor", diğerleri "Host'un onayı bekleniyor" görür (`DayPrompt`). Hız, büyüme ve parlaklık `SessionConfig`'te. Kurulum: `MrWashee/Kurulum/Günü bitir isteği`.

## Alarm (#164)

`VenueSession` sahnedeki `AlarmController`'ı oyuncu sayısıyla bağlar ve `CustomerDirector`'a inceleme yeri olarak verir. Alarm sahnede yoksa polis eskisi gibi davranır.
