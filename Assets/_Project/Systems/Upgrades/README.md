# Upgrades

Gün sonu geliştirme ekranı: temiz parayla mekanı büyütmek. Assembly: `MrWashee.Upgrades`. Tasarım: [docs/03](../../../../docs/03-gun-dongusu.md#geliştirmeler), [docs/04](../../../../docs/04-sistemler.md#büyüme), [docs/21](../../../../docs/21-kontroller-ve-arayuz.md), sayılar [docs/10](../../../../docs/10-denge.md#geliştirmeler-upgradedefinition).

> **Durum (#23, #126):** Mantık, katalog, kayıt, ağ, greybox ekran ve Unity kurulum scripti var. Satışta: 3. masa, yeni çamaşır makinesi ve CCTV. Dekor sonra (aşağıda).

## Akış

1. Gün biter, hesap defteri açılır (UI). Host "Devam"a basar → `DayReportConfirmed(N)`.
2. `UpgradeShop` açılır (`UpgradeShopChanged(N)`): açılış günü `≤ N` olan ve alınmamış geliştirmeler satışta.
3. Host "Satın al"a basar: fiyat **temiz paradan** düşer (`upgrade` kalemi, defterde Kesintiler), etki uygulanır, `UpgradePurchased` yayınlanır. Kirli para sayılmaz (docs/07 karar).
4. "Bitti" ekranı yalnızca o oyuncuda kapatır. Satış yeni gün başlayınca (`DayStarted`) kapanır.

> **Öneri:** Satın almayı host yapar (hesap defterindeki "Devam" gibi); istemcide satırlar görünür, "Host seçiyor…" yazar. Tasarımda kimin alacağı yazmıyor.

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `UpgradeOffer.cs` | Satıştaki geliştirme (düz C#): id, ad anahtarı, fiyat, açılış günü, etki (`UpgradeEffect`). |
| `UpgradeShop.cs` | Ekranın mantığı (düz C#): açık/kapalı, satıştakiler, satın alma, kayıttan geri yükleme. |
| `UpgradesSaveable.cs` | Kayıt: `state.upgrades.owned` = alınanların id listesi (docs/19). Fiyat yazılmaz. Katalogda olmayan id korunur. |
| `Data/UpgradeDefinition.cs` + `Data/Upgrade_*.asset` | Bir geliştirme: `table_3` (400 ₺, 1. gün sonu), `laundry_machine` (350 ₺, 2. gün sonu), `cctv` (900 ₺, 4. gün sonu). |
| `Data/UpgradeCatalog.cs` + `.asset` | Satıştakiler, ekran sırasıyla. |
| `Runtime/UpgradesController.cs` | Oturuma bağlar (`Bind(bus, treasury, isHost, tables)`), etkiyi uygular, durumu `SyncVar` ile herkese yollar. `Shared.IUpgradeState`'i uygular. |
| `Runtime/UpgradeScreenView.cs` | Greybox ekran üstü panel. Açıkken fare serbest. Sahnede EventSystem yoksa kurar. |
| `Editor/UpgradesSetup.cs` | Unity kurulumu (aşağıda). |
| `Tests/` | EditMode: dükkan akışı, temiz para, kilit, etki uygulanamazsa para alınmaz, kayıt gidiş-dönüş, katalog fiyatları. |

## Etkiler

- `CasinoTable`: `ICasinoTables.TryAddTable()` (Tables). Sınırdaysa para alınmaz (`CannotApply`). Kayıttan devamda tekrar açılır.
- `LaundryMachine`: `IExpandableMachines.TryAddMachine()` (Machines, #126). Sınırdaysa para alınmaz. Makineleri oturum bağlayıcısı `UseMachines` ile verir (makineler bağlandıktan sonra, kayıt yüklenmeden önce); kayıttan devamda makine yeniden eklenir.
- `Cctv`: yalnızca "alındı" olarak durur; `Cctv` sistemi `IUpgradeState.Owns("cctv")` ile sorar.

Kayıt şekli değişmedi: `state.upgrades` docs/19'da zaten vardı; eski kayıtta yoksa boş liste sayılır, `saveVersion` artmadı.

## Unity'de kurulum

Unity açıkken menü `MrWashee/Kurulum/Upgrades`. Kapalıyken:

```
Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Upgrades.Editor.UpgradesSetup.Run -quit
```

`Venue` sahnesine `Upgrades_Logic` (NetworkObject + `UpgradesController` + katalog) ve altında `Upgrades_Screen` kurar. Tekrar çalıştırmak güvenli. Bağlamayı `Session/VenueSession` yapar.

Dene: Venue'de günü başlat, bitir, defterde "Devam" → ekran açılır, "3. masa" alınca temiz para 400 düşer ve 3. masaya müşteri oturur. CCTV'yi hemen denemek için 4. gün sonunu beklemeden host'ta `Bus.Publish(new DayReportConfirmed(4))`.

## Metinler

`UI` tablosu: `upgrades.title` (`{0}` gün), `upgrades.balance`, `upgrades.row` (`{0}` ad, `{1}` fiyat), `upgrades.empty`, `upgrades.buy`, `upgrades.done`, `upgrades.waiting`, `upgrades.status.*`, `upgrades.item.<id>` (`table_3`, `laundry_machine`, `cctv`).

## Olaylar

- Yayınlar: `UpgradeShopChanged`, `UpgradePurchased` (host).
- Dinler: `DayReportConfirmed`, `DayStarted`, `MoneyChanged` (ekranı yeniler).

## Henüz yok

- **Dekor** (50-150 ₺, +2 baz mutluluk, hile tespitçisi yerleştirir): yerleştirme ve mutluluk etkisi Customers'a bağlı; docs/07'de açık.
