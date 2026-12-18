# Upgrades

Gün sonu geliştirme ekranı: temiz parayla mekanı büyütmek. Assembly: `MrWashee.Upgrades`. Tasarım: [docs/03](../../../../docs/03-gun-dongusu.md#geliştirmeler), [docs/04](../../../../docs/04-sistemler.md#büyüme), [docs/21](../../../../docs/21-kontroller-ve-arayuz.md), sayılar [docs/10](../../../../docs/10-denge.md#geliştirmeler-upgradedefinition).

> **Durum (#23, #126):** Mantık, katalog, kayıt, ağ, greybox ekran ve Unity kurulum scripti var. Satışta: 3. masa, yeni çamaşır makinesi, CCTV ve 3 dekor parçası (#134).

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
| `DecorPlacement.cs` | Dekor (düz C#): alınan parçanın yerleştirilmesi (süreli), yerleşenlerin baz mutluluk artışı (`MoodBonus`, parça başına +2, en fazla +20). |
| `DecorRoles.cs` | Dekoru kim yerleştirir: hile tespitçisi ya da onun yerine geçen barmen; tespitçi boşsa herkes (docs/10). |
| `Data/DecorConfig.cs` + `.asset` | Dekor sayıları: +2 / parça, en fazla +20, yerleştirme 5 sn (öneri). |
| `Runtime/DecorSpot.cs` | Gazinodaki dekor yeri (`IInteractable`): alınmadıysa görünmez, alınınca soluk hayalet + "E · Yerleştir", yerleşince gerçek parça. |
| `UpgradesSaveable.cs` | Kayıt: `state.upgrades.owned` = alınanların id listesi (docs/19). Fiyat yazılmaz. Katalogda olmayan id korunur. |
| `Data/UpgradeDefinition.cs` + `Data/Upgrade_*.asset` | Bir geliştirme: `table_3` (400 ₺, 1. gün sonu), `laundry_machine` (350 ₺, 2. gün sonu), `cctv` (900 ₺, 4. gün sonu), `decor_lamp` (50 ₺), `decor_rug` (100 ₺), `decor_painting` (150 ₺) (dekorlar 1. gün sonu). |
| `Data/UpgradeCatalog.cs` + `.asset` | Satıştakiler, ekran sırasıyla. |
| `Runtime/UpgradesController.cs` | Oturuma bağlar (`Bind(bus, treasury, isHost, tables)`), etkiyi uygular, durumu `SyncVar` ile herkese yollar. `Shared.IUpgradeState`'i uygular. |
| `Runtime/UpgradeScreenView.cs` | Greybox ekran üstü panel. Açıkken fare serbest. Sahnede EventSystem yoksa kurar. |
| `Editor/UpgradesSetup.cs` | Unity kurulumu (aşağıda). |
| `Tests/` | EditMode: dükkan akışı, temiz para, kilit, etki uygulanamazsa para alınmaz, kayıt gidiş-dönüş, katalog fiyatları. |

## Etkiler

- `CasinoTable`: `ICasinoTables.TryAddTable()` (Tables). Sınırdaysa para alınmaz (`CannotApply`). Kayıttan devamda tekrar açılır.
- `LaundryMachine`: `IExpandableMachines.TryAddMachine()` (Machines, #126). Sınırdaysa para alınmaz. Makineleri oturum bağlayıcısı `UseMachines` ile verir (makineler bağlandıktan sonra, kayıt yüklenmeden önce); kayıttan devamda makine yeniden eklenir.
- `Cctv`: yalnızca "alındı" olarak durur; `Cctv` sistemi `IUpgradeState.Owns("cctv")` ile sorar.
- `Decor` (#134, docs/10): alınan parça gazinodaki yerinde (`Upgrades_Decor/Decor_<id>`) soluk görünür. Hile tespitçisi (boşsa herkes) bakıp E'ye basar, 5 sn sonra parça yerleşir. Yerleşen her parça yeni gelen müşterinin baz mutluluğuna +2 ekler (en fazla +20): `UpgradesController` Shared `IVenueMoodBonus`'u uygular, Customers (`CustomerDirector.UseMoodBonus`) müşteri gelirken ekler. Yerleşmemiş parça mutluluk vermez.

Kayıt şekli değişmedi: `state.upgrades` docs/19'da zaten vardı; eski kayıtta yoksa boş liste sayılır, `saveVersion` artmadı.

## Unity'de kurulum

Unity açıkken menü `MrWashee/Kurulum/Upgrades`. Kapalıyken:

```
Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Upgrades.Editor.UpgradesSetup.Run -quit
```

`Venue` sahnesine `Upgrades_Logic` (NetworkObject + `UpgradesController` + katalog + `DecorConfig`), altında `Upgrades_Screen` ve gazinoya 3 dekor yeri `Upgrades_Decor` kurar. Tekrar çalıştırmak güvenli. Bağlamayı `Session/VenueSession` yapar.

Dene: Venue'de günü başlat, bitir, defterde "Devam" → ekran açılır, "3. masa" alınca temiz para 400 düşer ve 3. masaya müşteri oturur. CCTV'yi hemen denemek için 4. gün sonunu beklemeden host'ta `Bus.Publish(new DayReportConfirmed(4))`.

## Metinler

`UI` tablosu: `upgrades.title` (`{0}` gün), `upgrades.balance`, `upgrades.row` (`{0}` ad, `{1}` fiyat), `upgrades.empty`, `upgrades.buy`, `upgrades.done`, `upgrades.waiting`, `upgrades.status.*`, `upgrades.item.<id>` (`table_3`, `laundry_machine`, `cctv`, `decor_lamp`, `decor_rug`, `decor_painting`), `upgrades.decor.place`, `upgrades.decor.placing`.

## Olaylar

- Yayınlar: `UpgradeShopChanged`, `UpgradePurchased` (host).
- Dinler: `DayReportConfirmed`, `DayStarted`, `MoneyChanged` (ekranı yeniler).

## Dekor önerileri (tasarımda yok)

> **Öneri:** Demoda 3 parça: lamba 50 ₺, halı 100 ₺, tablo 150 ₺; her biri bir kez alınır (docs/10 "50-150 ₺" aralığı). Yerleri gazinoda sabit: lamba sol arka köşe, halı sol arka, tablo arka duvar.

> **Öneri:** Yerleştirme tek E ile başlar ve 5 sn sürer (`DecorConfig.placeSeconds`); tespitçi o sırada masalara bakmıyorsa hileci kaçabilir (docs/02 "dekor yaparken gözü kayar"). Barmen ancak tespitçi boşken yerleştirebildiği ve o durumda herkes yerleştirebildiği için vekil yavaşlığı yok.

> **Öneri:** Kayıt yalnızca "alındı"yı tutar (`state.upgrades.owned`, şekil değişmedi); kayıttan devam edince alınmış dekor yerleşmiş sayılır.
