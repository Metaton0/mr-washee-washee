# Suspicion

Şüphe barı: polisin şüphesi. Assembly: `MrWashee.Suspicion`. Tasarım: [docs/04](../../../../docs/04-sistemler.md#şüphe-barı-ve-polis), sayılar: [docs/10](../../../../docs/10-denge.md#şüphe-suspicionconfig).

> **Durum (#18, #19):** Şüphe mantığı, ayar dosyası, kayıt, HUD barı, polis rüşveti, baskın (kaybetme ekranı) ve günlük sivil polis planı var ve oturuma (`Session/VenueSession`) bağlı: plan Customers'a gider (polisler müşteri olarak doğar), rüşvet hesap defterinde görünür, baskında gün durur, baskın istemcilere ağdan gider. HUD ve baskın ekranı sahneye `Editor/SuspicionSetup` ile kurulur.

## İçerik

| Dosya                              | Ne işe yarar                                                                       |
| ---------------------------------- | ---------------------------------------------------------------------------------- |
| `SuspicionMeter.cs`                | Şüphe barı (düz C#): 0-100 değer, fazla, gün/görünürlük. Yalnızca host değiştirir. |
| `IncidentWatch.cs`                 | Host'ta meter kurar: müşteri/aklama olaylarından üç şüphe olayını yayınlar (çamaşır müşterisi hizmet aldı, şifre söylemeyen gazinoya alındı, polis çamaşırhanedeyken aklama yükü; polis başına yük başına bir kez; polisin gördüğü para çuvalı da sayılır, o çuval makineye girince ikinci kez sayılmaz). Öneri: "4 m" yerine "polis çamaşırhanede". |
| `SuspicionRules.cs`                | Kurallar (düz C#): miktarlar ve eşikler. `SuspicionConfig.CreateRules()` üretir.   |
| `SuspicionLevel.cs`                | Eşik durumları: Sakin, Göz var, Takip, Sıcak, Dolu.                                |
| `SuspicionSnapshot.cs`             | Değişmez kopya; host'tan istemcilere gider.                                        |
| `SuspicionSaveable.cs`             | Kayda katılım (`Shared.ISaveable`, anahtar `suspicion`): `value`, `excess`.        |
| `Data/SuspicionConfig.cs`+`.asset` | Tüm sayılar (docs/10 başlangıç değerleri). Kodda sayı yok.                         |
| `UI/SuspicionBarView.cs`           | HUD bar (greybox): 4. günden önce gizli, `Image.fillAmount` ile doluluk.           |
| `Police/BribeRules.cs`             | Rüşvet tutarı: taban × oyuncu çarpanı + fazla × ek.                                |
| `Police/PoliceBribe.cs`            | Rüşvet dönemi, gün sonu duyurusu, gün başı ödeme ya da baskın (düz C#, host).      |
| `Police/CopPlanner.cs`             | `CopRules`, `CopRoster` (oyunun kılık/işaret seçimi), günlük polis planı.          |
| `Police/CopDirector.cs`            | Gün başında planı `CopVisitsPlanned` ile yayınlar (host).                          |
| `UI/RaidScreenFlow.cs`             | Baskın ekranı akışı (düz C#): `VenueRaided` gelince bir kez açılır.                |
| `UI/RaidScreenView.cs` + `Prefabs/RaidScreen.prefab` | Baskın ekranı (greybox, ekran üstü). "Ana menüye dön" bağlantıyı kapatıp `MainMenu`'yü yükler. |
| `Editor/SuspicionSetup.cs`         | Kurulum scripti: Venue'ye `Suspicion_Hud` (bar) ve `RaidScreen` koyar (aşağıda).    |
| `Tests/`                           | EditMode testleri.                                                                 |

## Olaylar (`Shared/Events/SuspicionEvents.cs`)

Dinlenen (yalnızca host'ta):

| Olay                                  | Yayıncı                          | Etki                                                                                   |
| ------------------------------------- | -------------------------------- | -------------------------------------------------------------------------------------- |
| `DayStarted`                          | DayCycle                         | Gün ≥ 2 ise gece düşüşü (−5); müşteri düşüş sayacı sıfırlanır; görünürlük güncellenir. |
| `DayEventTriggered` | DayCycle | `event.inspector` arkaya da bakan bir polis, `event.grocer_tip` plan dışı bir polis gönderir (docs/30, öneri): gün içinde ek `CopVisitsPlanned`. |
| `BrawlHappened { Scale, LocationId }` | Fighting / Gang                  | `Major` → +25. `Small` şüphe değiştirmez (docs/10'da yok).                             |
| `ThrownOut { NpcId }`                 | Fighting                         | +2 (sokakta olay).                                                                     |
| `SuspicionIncident { Kind }`          | Police, Laundry, Cheating, Door… | Miktar `SuspicionConfig`'ten (docs/10 tablosu). `Renovation` (Upgrades build modu, duvar yıkma, #143): +10 (docs/10 Faz 2 öneri). |

Yayınlanan: `SuspicionChanged { Value, Excess, IsRevealed }`. Her değişimde ve her gün başında.

Polis (yalnızca host): `PoliceBribeDue`, `PoliceBribePaid`, `VenueRaided`, `CopVisitsPlanned` ([Shared README](../../Shared/README.md#polis-olayları-19)).

## Kurallar

- **Yalnızca host değiştirir.** İstemci (`isAuthority: false`) olayları dinlemez; `ApplySnapshot` ile host'un durumunu uygular. Host'ta her değişimde `SnapshotReady` tetiklenir.
- Bar **4. günden önce gizli** (`IsRevealed == false`), ama şüphe arkada sayılır (docs/10, onaylı).
- Normal çamaşır müşterisi düşüşü günde en fazla 6 (−0,5 × 12).
- "Polis 4 m içindeyken aklama…" satırı polis başına yük başına bir kez sayılır; tekrarı **yayıncı sistem** önler, bu sistem her olayı uygular.
- > **Öneri (docs/10):** Şüphe 100'e ulaşınca bar dolu kalır, sonraki artışlar `Excess` (fazla) olarak birikir; düşüşler önce fazladan düşer. Rüşvet (#19) bu fazladan hesaplanır.

## Rüşvet ve baskın (#19)

Tasarım: [docs/04](../../../../docs/04-sistemler.md#şüphe-barı-ve-polis), [docs/10](../../../../docs/10-denge.md#rüşvet-ve-baskın).

1. Şüphe bir an bile 100'e ulaşınca **rüşvet dönemi** başlar.
2. Her gün sonunda (`DayEnded`) dönem kontrol edilir: fazla 0 ve şüphe 80'in (`bribeEndsBelow`) altındaysa biter. Sürüyorsa ertesi günün rüşveti hesaplanır: **250 ₺ × oyuncu çarpanı + 5 ₺ × fazla**, `PoliceBribeDue` ile duyurulur (hesap ekranı gösterecek).
3. Ertesi gün başında (`DayStarted`) duyurulan tutar `Treasury.Extract` ile alınır (kalem `police_bribe`, önce kirli sonra temiz). Gece düşüşü tutarı değiştirmez.
4. Kasadaki toplam (kirli + temiz) yetmezse **baskın**: `VenueRaided`, mekan kapanır, `RaidScreen` açılır, oyuncu ana menüye döner.

> **Öneri:** Rüşvet yalnızca barın açıldığı günden (4. gün) itibaren alınır; şüphe daha önce dolarsa dönem başlar ama ilk rüşvet 4. gün.

> **Öneri:** "Ödenemez" = kasadaki kirli + temiz toplamı rüşvetten az. Baskında para alınmaz (oyun biter).

> **Öneri:** Oyuncu sayısı çarpanı yalnızca tabana uygulanır (docs/10 "Haraç, rüşvet tabanı"), fazla başına ek değişmez.

Baskın sonrası kayda ne olacağı açık soru ([docs/07](../../../../docs/07-acik-sorular.md)): şimdilik kayıt silinmez, ödenemeyen tutar gün başı kaydında korunur; ana menüye dönülür.

## Sivil polis (#19)

Tasarım: [docs/11](../../../../docs/11-npc.md#sivil-polis), sıklık [docs/10](../../../../docs/10-denge.md#eşikler-ve-sivil-polis-sıklığı).

- Oyun başında seed'in `Suspicion/copRoster` dizisinden 6 kılıktan 3'ü, 8 işaretten 5'i seçilir (`CopRoster`); oyun boyunca sabit.
- Her gün başında `CopDirector` günün planını yayınlar (`CopVisitsPlanned`): sayı şüphe durumuna göre (Sakin 0, Göz var 1, Takip 2, Sıcak 3, Dolu 3; 5 oyuncu) × oyuncu çarpanı (docs/10, en az 1). Her polis bir kılık ve geçerli işaretlerden 2'si; Sıcak/Dolu'da %50 şifreyi bilir.
- 4. gün ilk ziyaret senaryolu: 3 işaret, şifreyi bilmez, şüphe ne olursa olsun gelir.
- Plan gece düşüşünden sonraki şüpheyle yapılır: `SuspicionMeter`, `CopDirector`'dan önce kurulmalı.

Kılık id'leri: `retired_uncle`, `student`, `housewife`, `courier`, `suit_clerk`, `tracksuit_youth`. İşaret id'leri: `empty_bag`, `clean_laundry`, `police_boots`, `radio_static`, `curtain_glance`, `too_many_questions`, `unknown_price`, `counter_peek`. Kayıtta ve ağda bu id'ler durur, değiştirilmez.

> **Öneri:** 4. günün senaryolu polisi o günün sayısına dahildir (en az 1); şüphe yüksekse diğerleri ayrıca gelir.

## Kayıt

`SuspicionSaveable` (`SaveKey = "suspicion"`, docs/19 `state.suspicion`): `{ "value": …, "excess": …, "bribing": …, "pendingBribe": …, "currentDay": … }`. `bribing` (rüşvet dönemi) ve `pendingBribe` (bir sonraki gün başında alınacak rüşvet) host'ta `PoliceBribe` verilince yazılır. Eski kayıtta `bribing` yoksa `false` (şüphe 100'se dönem yine açılır); `pendingBribe` yoksa kayıttaki şüpheden yeniden hesaplanır. `pendingBribe` gerekli: borç yalnızca ödeme gerçekleşince sıfırlanır. `currentDay` son başlayan gündür. Aynı sabah tekrar yüklenirse gece düşüşü tekrarlanmaz.

- Yükleme yalnızca host'ta. Kayıtta `suspicion` yoksa değer değişmez; eksik/geçersiz alan 0, değer 0-100'e sıkıştırılır, bar dolu değilse fazla 0 olur.
- Alan adları ve anahtar yayına çıktıktan sonra değişmez.

## Kullanım

Oturumda `SessionGraph.CreateHost` hepsini doğru sırayla kurar (ölçer → rüşvet → polis planı → gün döngüsü); `VenueSession` sahnedeki bar ve baskın ekranını bağlar, `CopVisitsPlanned`'ı `CustomerDirector.PlanCops`'a verir, `PoliceBribeDue` ve `VenueRaided`'ı istemcilere yollar. Elle kurmak gerekirse:

```csharp
var meter = config.CreateMeter(bus, isAuthority: isHost);
meter.SnapshotReady += snapshot => /* ağ katmanı istemcilere yollar */;
var bribe = new PoliceBribe(config.CreateBribeRules(), meter, treasury, bus, () => scaling.For(players).ExtortionBase); // host
var cops = new CopDirector(config.CreateCopRules(), meter, bus, seed, () => scaling.For(players).IncidentFrequency); // host, meter'dan sonra
saveService.Register(new SuspicionSaveable(meter, bribe));
barView.Bind(bus, meter);
raidScreen.Bind(bus); // herkes
```

Oyuncu sayısı çarpanı duyuru anında okunur (oyuncu ayrılırsa ertesi günün rüşveti yeni sayıyla hesaplanır).

## Kurulum scripti

`MrWashee/Kurulum/Suspicion` (Unity açıkken menü ya da tek MCP çağrısı) ya da kapalıyken:
`Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Suspicion.Editor.SuspicionSetup.Run -quit`.
Venue'ye `Suspicion_Hud` (sağ üstte greybox kırmızı bar + "Şüphe" başlığı, 4. günden önce gizli) ve `RaidScreen` örneğini koyar. Tekrar çalıştırılabilir. Çalıştırınca [docs/25-obje-envanteri.json](../../../../docs/25-obje-envanteri.json)'da `suspicion_bar` ve `raid_screen` `hazir` yapılır.

## Açık sorular / sonraki görevler

- Küçük kavga (`BrawlScale.Small`) docs/10 tablosunda yok, şüphe değiştirmiyor. Gerekirse docs/07'ye soru.
- Baskından sonra kayda ne olacağı açık ([docs/07](../../../../docs/07-acik-sorular.md)): şimdilik son kayıt kalır; o kayıttan devam edilirse rüşvet yine ödenemez ve baskın tekrar olur.

## Arkaya bakan polis (öneri, #164)

- `CopPlanner`: günün ilk polisi `CopVisit.Inspects` olabilir; şansı şüphe durumuna göre (`SuspicionConfig._copInspectChance`). 4. günün senaryolu polisi hep bakar.
- Yeni olay türleri: `InspectionExposed` (+4, açıkta kalan her şey için), `InspectionClean` (−8). `Alarm` yayınlar.
