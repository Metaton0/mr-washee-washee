# Tables

Gazino masaları: eski müşteri oturur, masa kirli para üretir, başında oyuncu varsa bonus. Assembly: `MrWashee.Tables`. Tasarım: [docs/02](../../../../docs/02-roller.md#masaya-bakmak-herkes), sayılar: [docs/10](../../../../docs/10-denge.md#para).

> **Durum (#14, #15):** Masa mantığı, ayar dosyası, bağlayıcı ve oyuncu algılayıcı var. Hileciler (#15): mantık, 5 yöntem, görüş taraması, suçlama noktası ve gün sonu cezası var. Sahneye yerleştirme aşağıda.

## İçerik

| Dosya                            | Ne işe yarar                                                                                                                                   |
| -------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------- |
| `CasinoTables.cs`                | Masalar (düz C#): koltuklar, oyuncu var/yok, 10 sn'lik gelir ödemesi, masa ekleme. `Shared.ICasinoTables`'ı uygular. Yalnızca host değiştirir. |
| `TableRules.cs`                  | Kurallar (düz C#). `TableConfig.CreateRules(EconomyConfig)` üretir.                                                                            |
| `Data/TableConfig.cs`+`.asset`   | Masa düzeni: başlangıç 2, en fazla 3, masa başına 4 koltuk, 10 sn aralık, oyuncu algılama kutusu.                                              |
| `Runtime/TablesController.cs`    | Oturuma bağlar (`Bind(bus, treasury, isHost)`), host'ta `Tick`.                                                                                |
| `Runtime/TableAttendanceZone.cs` | Masanın üstüne konur; host'ta kutuda `CharacterController` (oyuncu) arar, `SetAttended` bildirir.                                              |
| `Cheating/TableCheating.cs`      | Hileciler (düz C#, host): yöntem seçimi, kim hileci, işaret zamanı, görüldü kaydı, suçlama, gün sonu cezası.                                    |
| `Cheating/CheatingRules.cs`, `CheatMethod.cs` | Kurallar (düz C#). `CheatingConfig.CreateRules(EconomyConfig)` üretir.                                                            |
| `Cheating/CheatSight.cs`         | Göz hedefi görüyor mu (mesafe + açı).                                                                                                          |
| `Data/CheatingConfig.cs`+`.asset` | Hileci sayıları (docs/11): olasılık, işaret aralığı/süresi, yakalama penceresi, görüş. Para `EconomyConfig`'te.                             |
| `Data/CheatMethodDefinition.cs` + `Data/CheatMethods/*.asset` | 5 yöntem: `sleeve_card`, `marked_cards`, `partner_signal` (ortaklı), `chip_theft`, `under_table_phone`.          |
| `Runtime/CheatingController.cs`  | Oturuma bağlar (`Bind(bus, treasury, isHost, seed, roles)`), host'ta `Tick` ve görüş taraması (oyuncu gözü → işareti açık hileci).              |
| `Runtime/CheatSuspect.cs`        | Müşteri prefab'ının köküne: masadaki müşteriye E → suçlama. Oturma/işaret durumu `SyncVar` ile herkese; işaret nesnesini açıp kapatır.         |
| `Tests/`                         | EditMode testleri.                                                                                                                             |

## Kurallar

- Gelir sayıları `EconomyConfig`'te: oturan müşteri başına **10 sn'de 5 ₺ kirli**, oyuncu masadayken **+%50** (docs/10).
- Her aralıkta açık masaların toplam geliri tek kalemde kasaya yazılır: **kirli**, `table_income` ("gazino" kalemi).
- **Bonus yalnızca masa başında oyuncu varken.** Boş masada oyuncu durmak gelir getirmez.
- Perdeye yönlendirilen müşteri (`CustomerRouted`, `Casino`) açık masalardaki ilk boş koltuğa oturur, `CustomerLeft` ile kalkar. Masalar doluysa oturmaz.
- `TryAddTable()` geliştirmeyle (Upgrades) bir masa açar; sınır `TableConfig` en fazla masa.
- Koltuk: `CustomerRouted.SlotIndex` (Customers'ın ayırdığı koltuk) açık ve boşsa o, değilse ilk boş koltuk. Oturunca/kalkınca `CustomerSeated`/`CustomerUnseated` (C# olayı, hile sistemi dinler).
- > **Öneri (#159):** Az oynayan tip masaya payı kadar para bırakır (`TableConfig` > `_playShares`; obur misafir 0,1). Koltuğu yine kaplar.
- > **Öneri:** Siparişle gelen çip takımı varken oynanan el başına `TableConfig` > `_chipSetBonus` eklenir (`UseSupplies`, [docs/26](../../../../docs/26-mekan-ve-siparis.md#sarf-malzemeleri)).
- > **Öneri:** Oyuncu algılama `CharacterController` ile; müşteriler `NavMeshAgent` kullandığı için sayılmaz.

## Hileciler (#15)

Tasarım: [docs/04](../../../../docs/04-sistemler.md#hileciler-ve-cctv), [docs/11](../../../../docs/11-npc.md#hileciler). Hepsi host'ta.

- Oyun başında 5 yöntemden **3'ü** tohumla seçilir (`RunSeed`, `tables.cheating`). En az biri tek kişiliktir.
- **2. gün:** gün olayı `cheater_arrives` bir hileci getirir (masada eski müşteri varsa o, yoksa sıradaki oturan). **3. günden** itibaren oturan her eski müşteri (`regular`) **%10** ihtimalle hileci; oyuncu ölçeği (`PlayerScalingConfig.IncidentFrequency`) ve boş hile tespitçisi (×0,5) ile küçülür.
- Hileci her **8-15 sn**'de bir **1,5 sn** işaret verir → `CheaterSignChanged`. Ortaklı yöntemde aynı masadan iki kişi aynı anda işaret verir; ikisi de ayrı yakalanmalı. Ortak yoksa tek kişilik yöntem kullanılır.
- **Görüş:** host her 0,1 sn'de işareti açık hilecilere bakar; suçlayabilen bir oyuncunun gözü **6 m** içinden ve bakış yönünün **20°** içinden görüyorsa "gördü" kaydı düşer.
- **Suçlama** (`CheatSuspect`, E): herkes (rol kilidi yok, docs/02). Elinde içki olan, yakalanacak bir şey görmediyse suçlamaz, içkiyi verir. İşareti görenin ekranında hilecinin etrafında "Yakala!" belirir (`OfferCatch`, `NpcMoment`). Gördükten sonra **4 sn** (hile tespitçisi **6 sn**) içinde → yakalandı: +50 ₺ kirli (`caught_cheater_bounty`), `CheaterCaught`. Görmeden → inkar, işaret aralığı ×2. Masum → `SuspicionIncident(FalseCheatAccusation)` (+2 şüphe, Suspicion). Her sonuç `CheatAccused` ile yayınlanır.
- **Gün sonu:** yakalanmayan her hileci (kaçanlar dahil) **150 ₺** ceza → `Extract(…, uncaught_cheater_penalty)`, defterde Kesintiler'de görünür. `UncaughtCheatersCounted(gün, adet, ödenen)` bilgi olarak yayınlanır.
- > **Öneri (docs/30, #191):** Elektrik gidince (`PowerChanged`) masadaki herkes için hile zarı bir kez daha atılır. Ünlü konuğun masa payı 3 (`_playShares`).
- > **Öneri:** Görüş açısı 20° (docs/11'de "bakarken" yazıyor, açı yok).
- > **Öneri:** Senaryolu (öğretici) hilecinin işaret aralığı ×0,5 (docs/11: "işareti sık gösterir").
- > **Öneri:** Fiş çalma masada oyuncu varken işaret aralığı ×2 (docs/11: "daha az yapar").
- > **Öneri:** Barmen yerine geçtiğinde yakalamada yavaşlık yok (suçlama anlık, süre yok).

- Suçlama noktası her 0,5 sn'de masanın gerçek haliyle eşitlenir (`SyncSuspects`): müşteri sandalyesine oturunca açılır, kalkınca kapanır. Müşterinin cevabını ve gidişini Customers yapar.
- Müşteri yer değiştirirse (`CustomerPlaceChanged`) koltuğu boşalır / taşınır. Barda hile yapılmaz; masaya dönen hileci hâlâ hilecidir, zar yeniden atılmaz.

## CCTV'den işaretleme (#23)

- `RecordCameraSighting(id)`: CCTV kamerası açık işareti gördü (Cctv, `CheatingController.ScanCamera` ile). `TryMark(id, 6, 20)`: son 6 sn içinde kameradan görüldüyse 20 sn işaretli → `CheaterMarkChanged`.
- İşaretliyken **masadaki herhangi bir oyuncu** suçlayabilir ve yakalar (rol ve kendi görüşü gerekmez). Yakalanınca, kalkınca, süre dolunca ya da yeni günde işaret biter.
- `CheatSuspect` işareti `SyncVar` ile herkese gösterir: prefab'da `Mark Indicator` boşsa başın üstünde işaret küpünün malzemesiyle greybox küp kurar.
- Sayılar `Cctv/Data/CctvConfig`'te; testler `Tests/CctvMarkTests`.

## Unity'de bağlama (#15, yapıldı)

- `Venue` > `Tables`: `TablesController` (`TableConfig`, `EconomyConfig`) + `CheatingController` (`CheatingConfig`, `EconomyConfig`, `TablesController`, `Roles/Data/PlayerScalingConfig`).
- Bağlama: oturum bağlayıcısı (`Session/VenueSession`, #101) önce `tablesController.Bind(...)`, hemen ardından `cheatingController.Bind(bus, treasury, isHost, seed, roles)` çağırır; kasa oturumun tek kasasıdır. Kendi kendine bağlanma yok.
- `Customer.prefab` kökünde `CheatSuspect`; `ArmR` altında kapalı sarı küp `CheatSign` → `Sign Indicator`.
- `Venue` > `Tables` > `TableZone_1..3`: `TableAttendanceZone` (masanın başındaki oyuncu). Kurulum: `MrWashee/Kurulum/Masa başı algılama`. Oyun testine kadar sahnede yoktu; masa bonusu hiç işlemiyordu.
- `Tests/TablesWiringTests`: prefab ve sahne bağlantısı.
- Dene: host'ta `CustomerDirector.Bus.Publish(new DayEventTriggered(gün, "cheater_arrives"))` → sonraki eski müşteri masada hileci olur; küp yanıp sönerken 6 m içinden bak, E → yakalandı. Gün sonunda yakalanmayan sayısı `UncaughtCheatersCounted` ile cezalanır.

## Henüz yapılmayanlar (başka görevler)

- **Customers (müşteri davranışı):** masada yakalanmamış hileci varken masadakiler −10 (`cheaterTableMoodLoss`, docs/10). Hepsi Customers'ın mutluluk/çıkış mantığında.

- **CCTV'den işaretleme** (docs/21, #23/#30): `TableCheating.ReportSighting` aynı yoldan çağrılır.

- **Ağ:** masa durumu istemciye gerekmiyor (gelir kasadan senkron gelir); oyuncu algılama yalnızca host'ta.
- Bar/içki (#21), masa ekleme düğmesi (Upgrades, #23).

## Alarm (#164)

`AlarmStarted` ile `AlarmEnded` arasında masalar gelir yazmaz.
