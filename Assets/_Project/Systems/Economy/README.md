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

## Kullanım

```csharp
var treasury = config.CreateTreasury(bus, isAuthority: isHost);
treasury.SnapshotReady += snapshot => /* ağ katmanı istemcilere yollar */;
treasury.Earn(MoneyKind.Dirty, 30, MoneyCategories.TableIncome);
```

## Henüz yapılmayanlar (başka görevler)

- **Ağ bağlaması:** `SnapshotReady` → FishNet yayını, istemcide `ApplySnapshot`. Kayıt baytı taşıma gibi `Networking` tarafı (#4 sonrası); bu PR'da yalnızca `Treasury` tarafı hazır.
- **Kayıt:** kasa durumunun kayda yazılması [docs/19](../../../../docs/19-kayit.md) ile birlikte (sabit metin id: `MoneyCategories`).
- **Aklama** (kirli → temiz) kasiyer görevinde (#9); `Treasury`'ye ekleme olarak gelir.
