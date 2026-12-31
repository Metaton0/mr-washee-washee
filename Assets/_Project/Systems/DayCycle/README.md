# DayCycle

Gün döngüsü: günü başlat/bitir, gün süresi, güne özel olaylar. Assembly: `MrWashee.DayCycle`. Tasarım: [docs/03](../../../../docs/03-gun-dongusu.md), [docs/05](../../../../docs/05-demo-gunler.md), [docs/10](../../../../docs/10-denge.md#gün-süresi).

> **Durum (#9, #101):** Gün mantığı, `DayDefinition`, 1. ve 3. gün var. Oyunda `Session/VenueSession` host'ta `DayCycleController`'ı kurar, `SnapshotReady`'yi istemcilere yollar (istemci `ApplySnapshot`), "Günü bitir" gün düğmesinden gelir (Session README). Hesap ekranı UI'ı `UI` sistemindedir.

## İçerik

| Dosya                              | Ne işe yarar                                                                                     |
| ---------------------------------- | ------------------------------------------------------------------------------------------------ |
| `DayCycleController.cs`            | Düz C#: `StartDay`, `Tick`, `RequestEndDay`/`ApproveEndDay`/`RejectEndDay`, anlık görüntü. Yalnızca host ilerletir. |
| `DayPlan.cs`                       | Bir günün çalışma zamanı verisi (numara, açık süre, zamana göre sıralı olaylar).                 |
| `DayEventEntry.cs`                 | Gün içi olay: tetiklenme zamanı (sn) + sabit metin `EventId`.                                    |
| `DayPhase.cs`                      | `NotStarted`, `InProgress`, `Ended` (sayılar sabit).                                             |
| `DaySnapshot.cs`                   | Günün değişmez kopyası; host'tan istemcilere gider (gün sayısı, aşama, süre).                    |
| `Data/DayDefinition.cs` + `Day1.asset`, `Day2.asset`, `Day3.asset`, `Day5.asset` | ScriptableObject: gün numarası, açık süre (720 sn), olay listesi. Sayılar burada, kodda yok. Oyunda kullanılan günler `Session/Data/SessionConfig`'te. |
| `Editor/DayCycleSetup.cs`          | Kurulum: `MrWashee/Kurulum/DayCycle` menüsü. Gün tanımlarını (olaylarıyla) oluşturur/günceller ve `SessionConfig` gün listesine sırayla ekler; tekrar çalıştırılabilir. |
| `Tests/`                           | EditMode testleri.                                                                               |

Yeni gün eklemek kod değil, yeni bir `DayDefinition` dosyasıdır (`Create > MrWashee > DayCycle > Day Definition`).

## 1. gün: Anahtarlar (#26)

Tasarım: [docs/05](../../../../docs/05-demo-gunler.md) "1. gün", sayılar [docs/10](../../../../docs/10-denge.md). `Day1.asset`: 720 sn, gün olayı yok; günün parçaları ilgili sistemlerin verisinde:

| Ne | Nerede |
| -- | ------ |
| Yaşlı adam anahtarları verir (3 cümle, deftere not) | OldMan `Day1Keys` ziyareti, gün başında gelir; `Venue`'de `OldMan` (tezgâh önü) |
| 3 makine, 2'si bozuk (kırmızı levha); çamaşırhaneci E ile tamir eder | Machines `MachineConfig`; `Venue`'de `Machines` + `LaundryMachine_1..3` |
| Perde arkasında 2 masa açık (3. masa 1. gün sonu geliştirmesi, docs/10) | Tables `TableConfig` (`startingTables: 2`), BackRoom `TableSlot_1..3` |
| Şifre tezgâhın altında; eski müşteriler şifreyle gelir (10 çamaşır, 6 eski müşteri, 1 ısrarcı) | Entry `EntryDesk` (`PasswordNote`), Customers `CustomerArrivalConfig` 1. gün |

Akış: oyuncular mekâna gelir → gün düğmesi (E) → yaşlı adam kapıdan girer, anahtarları verip gider; o çıkana kadar gün saati ve müşteriler bekler → müşteriler gelir (çamaşırcılar yalnızca çalışan makineye, eski müşteriler şifreyle masalara) → "Günü bitir" → hesap defteri.

> **Öneri:** Tasarım anahtar teslimiyle gün başlangıcının sırasını söylemiyor. En basit akış seçildi: gün düğmesiyle başlar, yaşlı adam günün başında gelir. Bekletme: `OldManController.HoldsOpening` → `SessionGraph.HoldOpeningWhile` (saat) ve `CustomerDirector.HoldArrivalsWhile` (gelişler).

## 2. gün: İlk sorunlar (#27)

Tasarım: [docs/05](../../../../docs/05-demo-gunler.md) "2. gün", [docs/11](../../../../docs/11-npc.md). `Day2.asset`: 720 sn, olay `cheater_arrives` (180. sn).

| Ne | Nerede |
| -- | ------ |
| İlk hileci (senaryolu, öğretici: işaretini sık gösterir); hile tespitçisi bakıp E ile yakalar (+50 ₺), yakalanmazsa gün sonu ceza | Tables `CheatingConfig` (`scriptedEventId`), `CheatingController` |
| Şifresiz ısrarcılar (2 kişi); reddedilince ısrar eder, kavgacı dışarı atar (+2 şüphe) | Customers `CustomerArrivalConfig` 2. gün, Entry, Combat (`ThrownOut`) |

> **Öneri:** Hileci 180. saniyede gelir: o saate kadar masada eski müşteri oturmuş olur (ilk eski müşteri ~2. dakikada). docs/10 tablosu 1. günde de 1 ısrarcı veriyor; docs/11 "2. gün ilk ısrarcı senaryoludur" diyor. Tabloya dokunmadım, 2. günde ısrarcı zaten kesin geliyor (2 kişi).

## 3. gün: Çete (#28)

Tasarım: [docs/05](../../../../docs/05-demo-gunler.md) "3. gün", sayılar [docs/10](../../../../docs/10-denge.md). `Day3.asset`: 720 sn, olay `gang_arrives` (240. sn). Çete ayrıntısı Gang README'de.

| Sonuç | Ne olur |
| ----- | ------- |
| Öde (zarfa E) | Haraç kasadan düşer (`gang_protection`), çete gider |
| Defol (lidere E) → hepsini kapıdan at | Kavga kazanılır, para gitmez; büyük arbede şüphesi |
| Defol → 90 sn dolar ya da herkes yerde | Kavga kaybedilir, çete daha fazlasını alır |

Karar 30 sn'de verilmezse reddedilmiş sayılır. Üç sonucun her birinde gün "Günü bitir" ile biter ve hesap defteri açılır (`Session/Tests`: `Day3_EachGangOutcome_EndsTheDay_AndOpensTheReport`). Sonuç kayda yazılır; çete aynı oyunda bir daha gelmez.

## 5. gün: Sepet ve CCTV (#30)

Tasarım: [docs/05](../../../../docs/05-demo-gunler.md) "5. gün". `Day5.asset`: 720 sn, 150. sn'de `basket_carrier` olayı.

| Ne | Nerede |
| -- | ------ |
| Sepetli müşteri kapıdan gelir, tezgahın yanına sepeti bırakır, "Bunu dikkatli yıkayın." der, çıkar | Customers `BasketCarriers` (`basket_carrier`) |
| İlk sepet garanti para dolu; açılınca %30 ihtimalle 90 sn sonra ikinci sepet | Baskets `BasketCounter` (`BasketCarrierArrived`) |
| CCTV 4. gün sonunda geliştirme ekranında satılır, 5. gün monitörden kullanılır | Upgrades `Upgrade_Cctv` (4. gün), Cctv `CctvMonitor` |

> **Öneri:** Sepetli günün başında değil 150. sn'de gelir: önce müşteri akışı oturur, sepet açılışını herkes görebilir.

## Gün sonu gazetesi (#140)

Tasarım: docs/27, sayılar docs/10 "Faz 2 öneri sayıları".

- `Awards/DayAwardsTracker` (düz C#, yalnızca host): gün boyunca olayları `DayStats`'a sayar (`PropBrokenBy`, `NpcKnockedDownBy`, `NpcThrownOutBy`, `CheaterCaught`, `CheatAccused`, `MachineRepaired`, `BrawlHappened`, `GangResolved`, `VenueRaided`, `PropBroken`). `DayStarted`'ta sıfırlar, `DayEnded` sırasında çete sonucu kesinleştikten sonra `AwardCalculator` ile hesaplayıp `DayAwardsReady` yayınlar. Sayaçlar kaydedilmez.
- `Awards/AwardCalculator` (düz C#, deterministik): MVP her zaman ilk (ağırlıklı puan: hileci, dışarı atma, yere serme, tamir); kalan ödüller `AwardsConfig` öncelik sırasıyla, en fazla `MaxAwards`. Değeri 0 olan oyuncu ödül almaz; eşitlikte küçük oyuncu kimliği kazanır. Manşet önceliği: baskın, çete, eşya kırımı, hileci, arbede, sakin.
- `Awards/AwardIds`, `HeadlineKeys`: sabit metin id'leri (metinleri `Ledger` tablosunda).
- `Data/AwardsConfig.asset`: en fazla ödül (6), MVP ağırlıkları (3/2/1/1), manşet eşikleri (3 eşya, 3 arbede), öncelik sırası. `Session/Data/SessionConfig._awards`'a bağlı.

> **Öneri:** `award.fixer` (en çok makine tamir eden) docs/27 listesinde yoktu, eklendi. `award.thief_lost`, `award.reckless`, `award.bartender`, `award.cat_friend` sonraya kaldı: hırsız (#142), içki servisi yapan oyuncu ve kedi henüz olay yayınlamıyor.

## Akış

1. Host `StartDay(plan)`: gün başlar, `DayStarted` yayınlanır. Plan numarası bir sonraki gün olmalı (kayıttan devamda `lastCompletedDay`).
2. Host her karede `Tick(Time.deltaTime)`: süre ilerler, zamanı gelen olaylar sırayla `DayEventTriggered` olarak yayınlanır.
3. `OpenProgress`/`IsOpen`: açık kalma süresi (12 dk) dolunca mekan kapanır, **yeni müşteri gelmez**; gün otomatik **bitmez**, oyuncular istediği an (kapanıştan önce de) "Günü bitir" der (docs/10).
4. `RequestEndDay(oyuncu)`: gün biter, `DayEnded` yayınlanır. Hesap ekranı ve geliştirmeler sonrasında, sonra yeni gün.

## Kurallar

- **Yalnızca host değiştirir.** Host olmayan `DayCycleController`'da `StartDay/Tick/RequestEndDay/Approve/Reject` istisna atar. İstemci `ApplySnapshot` ile host'un durumunu uygular; gün/aşama değişirse `DayStarted`/`DayEnded` yayınlanır, yalnızca süre değişirse yayınlanmaz. Onaylı kapanış görüntüsü `DayEnded` yerine bir kez `DayReportConfirmed` yayınlar. Gün olayları (`DayEventTriggered`) yalnızca host'ta yayınlanır, istemciye taşınmaz (olayı işleyen sistemler host mantığıdır).
- **> Öneri: "Günü bitir"** için herhangi bir oyuncu ister, **host onaylar.** Host'un kendi isteği günü hemen bitirir; başkasının isteği `PendingEndRequest` olarak bekler (`EndDayRequested` olayıyla host arayüzüne iletilir), host `ApproveEndDay()` ya da `RejectEndDay()` der. Bekleyen bir istek varken gelen ikinci istek aynı onayı bekler. Tüm oyuncuların oyu gibi ağır bir kural docs/07'de açık soru; Ferhat kararı gelene kadar bu uygulanır.
- **> Öneri: Olay kimliği** (`EventId`) sabit metin id'dir (ör. `cheater_arrives`). `DayCycle` anlamını bilmez, yalnızca zamanında yayınlar; kimlik listesi ilgili sistemlerin görevlerinde netleşir (kayıtta da bu id durur, docs/19).
- Olay zamanı açık süresini aşabilir; gün sürdüğü sürece tetiklenir. Gün bitince kalan olaylar tetiklenmez.

## Kullanım

```csharp
var cycle = new DayCycleController(bus, isAuthority: isHost, hostPlayer: session.HostPlayer);
cycle.SnapshotReady += snapshot => /* ağ katmanı istemcilere yollar */;
cycle.StartDay(day1.ToPlan());
// host, her karede:
cycle.Tick(Time.deltaTime);
```

## Rastgele olaylar (#191, docs/30, öneri)

`RandomEvents.cs` (düz C#): günün planına tohumdan 0-2 olay ekler. Aynı tohum aynı günü verir (kayıttan devam edince değişmez), her yeni oyun başkadır; dünkü olay bugün gelmez, senaryolu olay yerinde kalır. `Data/RandomEventPool.asset`: olay id'si, en erken gün, ağırlık, şanslar, zaman aralığı, en az uzaklık. Kurulum `MrWashee/Kurulum/Rastgele Olaylar` (oturuma da bağlar). Id'ler `Shared/Events/RandomEventIds.cs`; etkiler ilgili sistemde:

| Olay | Dinleyen |
| --- | --- |
| `event.power_cut` | Venue (`Power/`) → `PowerChanged` → Machines, Tables, Customers; CCTV `PowerController.IsOn`'a bakar |
| `event.wedding`, `event.celebrity` | Customers (`CustomerFlowConfig._eventGuests`), Feedback (ses) |
| `event.inspector`, `event.grocer_tip` | Suspicion (`CopDirector`) |
| `event.machine_leak` | Machines |

## Henüz yapılmayanlar (başka görevler)

- **Kayıt:** `DayNumber` ve aşamanın kayda yazılması docs/19 ile ayrı görev; kayıttan devam `lastCompletedDay` ile yapılır.
- **Gün 1-5 `DayDefinition` dosyaları ve olay kimlikleri:** ilgili sistem görevlerinde (docs/05'e göre). Şimdilik yalnızca boş `Day1`.
- **Hesap ekranı:** `Economy.Treasury.GetLedger()` verisini `UI` gösterir.
