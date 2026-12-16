# Suspicion

Şüphe barı: polisin şüphesi. Assembly: `MrWashee.Suspicion`. Tasarım: [docs/04](../../../../docs/04-sistemler.md#şüphe-barı-ve-polis), sayılar: [docs/10](../../../../docs/10-denge.md#şüphe-suspicionconfig).

> **Durum (#18, #19):** Şüphe mantığı, ayar dosyası, kayıt, HUD bar view'ı, polis rüşveti, baskın (kaybetme ekranı) ve günlük sivil polis planı var. Polislerin müşteri olarak doğması Customers'ta; ağ ve oturum bağlaması (Economy'deki gibi) ayrı görevde.

## İçerik

| Dosya                              | Ne işe yarar                                                                       |
| ---------------------------------- | ---------------------------------------------------------------------------------- |
| `SuspicionMeter.cs`                | Şüphe barı (düz C#): 0-100 değer, fazla, gün/görünürlük. Yalnızca host değiştirir. |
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
| `Tests/`                           | EditMode testleri.                                                                 |

## Olaylar (`Shared/Events/SuspicionEvents.cs`)

Dinlenen (yalnızca host'ta):

| Olay                                  | Yayıncı                          | Etki                                                                                   |
| ------------------------------------- | -------------------------------- | -------------------------------------------------------------------------------------- |
| `DayStarted`                          | DayCycle                         | Gün ≥ 2 ise gece düşüşü (−5); müşteri düşüş sayacı sıfırlanır; görünürlük güncellenir. |
| `BrawlHappened { Scale, LocationId }` | Fighting / Gang                  | `Major` → +25. `Small` şüphe değiştirmez (docs/10'da yok).                             |
| `ThrownOut { NpcId }`                 | Fighting                         | +2 (sokakta olay).                                                                     |
| `SuspicionIncident { Kind }`          | Police, Laundry, Cheating, Door… | Miktar `SuspicionConfig`'ten (docs/10 tablosu).                                        |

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

Baskın sonrası kayda ne olacağı açık soru ([docs/07](../../../../docs/07-acik-sorular.md)): şimdilik kayıt silinmez, son gün sonu kaydı kalır; ana menüye dönülür.

## Sivil polis (#19)

Tasarım: [docs/11](../../../../docs/11-npc.md#sivil-polis), sıklık [docs/10](../../../../docs/10-denge.md#eşikler-ve-sivil-polis-sıklığı).

- Oyun başında seed'in `Suspicion/copRoster` dizisinden 6 kılıktan 3'ü, 8 işaretten 5'i seçilir (`CopRoster`); oyun boyunca sabit.
- Her gün başında `CopDirector` günün planını yayınlar (`CopVisitsPlanned`): sayı şüphe durumuna göre (Sakin 0, Göz var 1, Takip 2, Sıcak 3, Dolu 3; 5 oyuncu) × oyuncu çarpanı (docs/10, en az 1). Her polis bir kılık ve geçerli işaretlerden 2'si; Sıcak/Dolu'da %50 şifreyi bilir.
- 4. gün ilk ziyaret senaryolu: 3 işaret, şifreyi bilmez, şüphe ne olursa olsun gelir.
- Plan gece düşüşünden sonraki şüpheyle yapılır: `SuspicionMeter`, `CopDirector`'dan önce kurulmalı.

Kılık id'leri: `retired_uncle`, `student`, `housewife`, `courier`, `suit_clerk`, `tracksuit_youth`. İşaret id'leri: `empty_bag`, `clean_laundry`, `police_boots`, `radio_static`, `curtain_glance`, `too_many_questions`, `unknown_price`, `counter_peek`. Kayıtta ve ağda bu id'ler durur, değiştirilmez.

> **Öneri:** 4. günün senaryolu polisi o günün sayısına dahildir (en az 1); şüphe yüksekse diğerleri ayrıca gelir.

## Kayıt

`SuspicionSaveable` (`SaveKey = "suspicion"`, docs/19 `state.suspicion`): `{ "value": …, "excess": …, "bribing": … }`. `bribing` (rüşvet dönemi) host'ta `PoliceBribe` verilince yazılır; eski kayıtta yoksa `false` (şüphe 100'se dönem yine açılır). Ertesi günün rüşveti kaydedilmez, yüklenince kayıttaki şüpheden yeniden hesaplanır.

- Yükleme yalnızca host'ta. Kayıtta `suspicion` yoksa değer değişmez; eksik/geçersiz alan 0, değer 0-100'e sıkıştırılır, bar dolu değilse fazla 0 olur.
- Alan adları ve anahtar yayına çıktıktan sonra değişmez.

## Kullanım

```csharp
var meter = config.CreateMeter(bus, isAuthority: isHost);
meter.SnapshotReady += snapshot => /* ağ katmanı istemcilere yollar */;
var bribe = new PoliceBribe(config.CreateBribeRules(scaling.ExtortionBase), meter, treasury, bus); // host
var cops = new CopDirector(config.CreateCopRules(), meter, bus, seed, () => scaling.IncidentFrequency); // host, meter'dan sonra
saveService.Register(new SuspicionSaveable(meter, bribe));
barView.Bind(bus, meter);
raidScreen.Bind(bus); // herkes
```

## Açık sorular / sonraki görevler

- Küçük kavga (`BrawlScale.Small`) docs/10 tablosunda yok, şüphe değiştirmiyor. Gerekirse docs/07'ye soru.
- **Polisleri müşteri olarak doğurmak (Customers):** `CopVisitsPlanned`'ı dinleyip polis müşterisini kılığı ve işaretleriyle yürütmek, tezgahta 60-90 sn oyalanma, şüphe olaylarını (`CopServedAsCustomer`, `CopLedIntoCasino`, `CopThrownOut`, `LaunderingNearCop`) yayınlamak.
- **Hesap ekranında ertesi günün rüşveti (UI):** `PoliceBribeDue`'yu defterde göstermek.
- **Baskında günü durdurmak (DayCycle):** `VenueRaided` gelince gün sayacını durdurmak; şimdilik ekran üstte kalır, oyuncu ana menüye döner.
- Ağ bağlaması (`SnapshotReady` → FishNet) ve HUD prefab'ının sahneye konması: oturum bağlama görevi.
