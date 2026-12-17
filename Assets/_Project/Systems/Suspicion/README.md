# Suspicion

Şüphe barı: polisin şüphesi. Assembly: `MrWashee.Suspicion`. Tasarım: [docs/04](../../../../docs/04-sistemler.md#şüphe-barı-ve-polis), sayılar: [docs/10](../../../../docs/10-denge.md#şüphe-suspicionconfig).

> **Durum (#18):** Şüphe mantığı, ayar dosyası, kayıt ve HUD bar view'ı var. Sivil polis, rüşvet ve baskın #19'da; ağ ve oturum bağlaması (Economy'deki gibi) ayrı görevde.

## İçerik

| Dosya                              | Ne işe yarar                                                                       |
| ---------------------------------- | ---------------------------------------------------------------------------------- |
| `SuspicionMeter.cs`                | Şüphe barı (düz C#): 0-100 değer, fazla, gün/görünürlük. Yalnızca host değiştirir. |
| `IncidentWatch.cs`                 | Host'ta meter kurar: müşteri/aklama olaylarından üç şüphe olayını yayınlar (çamaşır müşterisi hizmet aldı, şifre söylemeyen gazinoya alındı, polis çamaşırhanedeyken aklama yükü; polis başına yük başına bir kez). Öneri: "4 m" yerine "polis çamaşırhanede". |
| `SuspicionRules.cs`                | Kurallar (düz C#): miktarlar ve eşikler. `SuspicionConfig.CreateRules()` üretir.   |
| `SuspicionLevel.cs`                | Eşik durumları: Sakin, Göz var, Takip, Sıcak, Dolu.                                |
| `SuspicionSnapshot.cs`             | Değişmez kopya; host'tan istemcilere gider.                                        |
| `SuspicionSaveable.cs`             | Kayda katılım (`Shared.ISaveable`, anahtar `suspicion`): `value`, `excess`.        |
| `Data/SuspicionConfig.cs`+`.asset` | Tüm sayılar (docs/10 başlangıç değerleri). Kodda sayı yok.                         |
| `UI/SuspicionBarView.cs`           | HUD bar (greybox): 4. günden önce gizli, `Image.fillAmount` ile doluluk.           |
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

## Kurallar

- **Yalnızca host değiştirir.** İstemci (`isAuthority: false`) olayları dinlemez; `ApplySnapshot` ile host'un durumunu uygular. Host'ta her değişimde `SnapshotReady` tetiklenir.
- Bar **4. günden önce gizli** (`IsRevealed == false`), ama şüphe arkada sayılır (docs/10, onaylı).
- Normal çamaşır müşterisi düşüşü günde en fazla 6 (−0,5 × 12).
- "Polis 4 m içindeyken aklama…" satırı polis başına yük başına bir kez sayılır; tekrarı **yayıncı sistem** önler, bu sistem her olayı uygular.
- > **Öneri (docs/10):** Şüphe 100'e ulaşınca bar dolu kalır, sonraki artışlar `Excess` (fazla) olarak birikir; düşüşler önce fazladan düşer. Rüşvet (#19) bu fazladan hesaplanır.

## Kayıt

`SuspicionSaveable` (`SaveKey = "suspicion"`, docs/19 `state.suspicion`): `{ "value": …, "excess": … }`.

- Yükleme yalnızca host'ta. Kayıtta `suspicion` yoksa değer değişmez; eksik/geçersiz alan 0, değer 0-100'e sıkıştırılır, bar dolu değilse fazla 0 olur.
- Alan adları ve anahtar yayına çıktıktan sonra değişmez.

## Kullanım

```csharp
var meter = config.CreateMeter(bus, isAuthority: isHost);
meter.SnapshotReady += snapshot => /* ağ katmanı istemcilere yollar */;
saveService.Register(new SuspicionSaveable(meter));
barView.Bind(bus, meter);
```

## Açık sorular / sonraki görevler

- Küçük kavga (`BrawlScale.Small`) docs/10 tablosunda yok, şüphe değiştirmiyor. Gerekirse docs/07'ye soru.
- Rüşvet, sivil polis sıklığı, baskın: #19 (`SuspicionLevel` ve `Excess` hazır).
- Ağ bağlaması (`SnapshotReady` → FishNet) ve HUD prefab'ının sahneye konması: oturum bağlama görevi.
