# Economy

Kasa: kirli ve temiz para, gelir/gider kalemleri. Assembly: `MrWashee.Economy`. Tasarım: [docs/03](../../../../docs/03-gun-dongusu.md#ekonomi), [docs/10](../../../../docs/10-denge.md#para).

> **Durum (#8):** Kasa mantığı ve ayar dosyası var. Ağ senkronu (host → istemci) ve gerçek kaynaklar (masa geliri, çamaşırhane, çete) henüz bağlı değil; bunlar ilgili sistemlerin görevlerinde `Treasury`'yi çağırır.

## İçerik

| Dosya                        | Ne işe yarar                                                                                  |
| ---------------------------- | --------------------------------------------------------------------------------------------- |
| `Treasury.cs`                | Kasa (düz C#): temiz + kirli bakiye, gelir/gider, kalem toplamları. Yalnızca host değiştirir. |
| `TreasurySnapshot.cs`        | Kasanın değişmez kopyası; host'tan istemcilere gider.                                         |
| `LedgerLine.cs`              | Gün sonu hesabı satırı: kalem, para türü, toplam gelir/gider.                                 |
| `MoneyCategories.cs`         | Kalem kimlikleri (sabit metin id; kayıtta bu durur, değiştirilmez).                           |
| `MoneyCategories.cs` (#20 eki) | `laundering` (aklama: kirli gider + temiz gelir) ve `cash_out` (kasa komisyonu, kirli) kalemleri. Bkz. Laundering README. |
| `RepairPayment.cs`           | Gün sonu tamir bedeli (Props `RepairBillReady`) → `Extract`, kalem `repair` (host).            |
| `TreasurySaveable.cs`        | Kasanın kayda katılımı (`Shared.ISaveable`, anahtar `economy`): temiz ve kirli bakiye.         |
| `Data/EconomyConfig.cs`+`.asset` | Tüm sayılar ([docs/10](../../../../docs/10-denge.md#para) öneri değerleri). Kodda sayı yok. |
| `Tests/`                     | EditMode testleri.                                                                            |

## Kurallar

- **Yalnızca host değiştirir.** `Treasury(…, isAuthority: false)` üzerinde `Earn/TrySpendClean/Extract/ResetLedger` istisna atar. İstemci `ApplySnapshot` ile host'un durumunu uygular.
- `Earn(tür, tutar, kalem)`: gelir; tutar pozitif, `int` taşarsa `OverflowException` ve bakiye değişmez.
- `TrySpendClean`: geliştirmeler **yalnızca temiz** parayla (docs/10 kararı). Yetmezse `false`, hiçbir şey değişmez; kirli para devreye girmez.
- `Extract`: haraç, rüşvet, ceza gibi zorunlu kesinti. Para yetmezse ne varsa alınır, borç oluşmaz (docs/10). Gerçekte alınanı döner.
  > **Öneri:** Önce kirli, yetmezse temiz paradan düşer (docs/10'da "öneri" olarak işaretli).
- Her değişim `MoneyChanged` yayınlar (`Shared`); `Extract` iki türden düştüyse iki olay yayınlar.
- Kalem satırları tür bazlıdır: aynı kalem hem kirli hem temizden düşerse iki satır olur. `ResetLedger()` yeni gün başında satırları sıfırlar, bakiyeleri korur.

## Tamir bedeli (#35 devamı)

`RepairPayment(bus, treasury)` yalnızca **host'ta** kurulur. Props gün bitince `RepairBillReady(gün, toplam, adet)` yayınlar; `RepairPayment` toplamı `Extract(toplam, "repair")` ile kasadan alır. Hesap defterindeki "Tamir" satırı (Kesintiler bölümü) bu kayıttan gelir; UI hesap yapmaz. Defter `DayEnded` ile açıldıktan sonra gelen `MoneyChanged` onu yeniler, sıra sorun olmaz.

> **Öneri:** Tamir zorunlu kesinti sayılır: haraç ve ceza gibi önce kirli, yetmezse temiz paradan düşer; para yetmezse ne varsa alınır, borç yok. Kirli/temiz sorusu docs/13'te açık.

## Kayıt (#25)

`TreasurySaveable` (`SaveKey = "economy"`, docs/19 `state.economy`) `Save` sistemine kaydedilir: `{ "clean": …, "dirty": … }`.

- Yalnızca bakiyeler kaydedilir; gün içi kalemler kaydedilmez (kayıt gün başında / gün sonu onayında alınır, docs/16).
- Yükleme (`Restore`) yalnızca host'ta: bakiyeler kayıttaki değere gelir, kalemler sıfırlanır, fark `MoneyChanged` (kalem `save_load`) olarak yayınlanır ve istemcilere anlık görüntü gider.
- Kayıtta `economy` yoksa başlangıç sermayesi kalır; eksik/geçersiz alan 0, negatif değer 0 olur (borç yok, docs/10).
- Alan adları (`clean`, `dirty`) ve `economy` anahtarı yayına çıktıktan sonra değişmez; değişirse `Save`'de `saveVersion` + migration.

## Kullanım

```csharp
var treasury = config.CreateTreasury(bus, isAuthority: isHost);
treasury.SnapshotReady += snapshot => /* ağ katmanı istemcilere yollar */;
treasury.Earn(MoneyKind.Dirty, 30, MoneyCategories.TableIncome);
```

## Henüz yapılmayanlar (başka görevler)

- **Ağ bağlaması:** `SnapshotReady` → FishNet yayını, istemcide `ApplySnapshot`. Kayıt baytı taşıma gibi `Networking` tarafı (#4 sonrası); bu PR'da yalnızca `Treasury` tarafı hazır.
- **Kayıt bağlaması:** `TreasurySaveable`'ın `SaveService`'e kaydedilmesi ve otomatik kayıt, #25'in ana menü/bağlama PR'ında.
- **Aklama** (kirli → temiz) kasiyer görevinde (#9); `Treasury`'ye ekleme olarak gelir.
