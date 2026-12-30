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
| `UpgradeBoard.cs` | Gün sonu ekranının hesabı (düz C#): satırın durumu (alınır / para yetmez / kilitli) ve sırası, sıradaki hedef, yenilenme yüzdesi. |
| `Runtime/UpgradeScreenView.cs` | Ekran üstü panel: sıradaki hedef ve çubuğu, altında geliştirmeler + duvarlar + eşya yenileme (öneri, #191; son ikisi `BuildController`'dan, build modunda da durur). Açıkken fare serbest. Sahnede EventSystem yoksa kurar. |
| `Editor/UpgradesSetup.cs` | Unity kurulumu (aşağıda). Yalnızca ekran: `MrWashee/Kurulum/Upgrades (yalnızca ekran)`, ardından renkler için `Menüler (yalnızca mekan ekranları)`. |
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

Yalnızca dekor yerleri: menü `MrWashee/Kurulum/Upgrades (yalnızca dekor)` ya da `-executeMethod MrWashee.Upgrades.Editor.UpgradesSetup.RunDecor`. Gün sonu ekranını yeniden kurmaz (renkleri Menüler kurulumundan gelir). Oda ölçüsü değişince yeniden çalıştır. Test: `Tests/DecorSpotsTests.cs`.

Dene: Venue'de günü başlat, bitir, defterde "Devam" → ekran açılır, "3. masa" alınca temiz para 400 düşer ve 3. masaya müşteri oturur. CCTV'yi hemen denemek için 4. gün sonunu beklemeden host'ta `Bus.Publish(new DayReportConfirmed(4))`.

## Metinler

`UI` tablosu: `upgrades.title` (`{0}` gün), `upgrades.balance`, `upgrades.row` (`{0}` ad, `{1}` fiyat), `upgrades.empty`, `upgrades.buy`, `upgrades.done`, `upgrades.waiting`, `upgrades.status.*`, `upgrades.item.<id>` (`table_3`, `laundry_machine`, `cctv`, `decor_lamp`, `decor_rug`, `decor_painting`), `upgrades.decor.place`, `upgrades.decor.placing`.

## Olaylar

- Yayınlar: `UpgradeShopChanged`, `UpgradePurchased` (host).
- Dinler: `DayReportConfirmed`, `DayStarted`, `MoneyChanged` (ekranı yeniler).

## Build modu ve duvar yıkma (#143)

Tasarım: [docs/26 §3](../../../../docs/26-mekan-ve-siparis.md), sayılar [docs/10](../../../../docs/10-denge.md#faz-2-öneri-sayıları).

- **Ne zaman:** geliştirme ekranıyla aynı anda açılır (hesap defteri onayı, `DayReportConfirmed`), yeni gün başlarken (`DayStarted`) kapanır. Gün içinde kapalı.
- **Kim:** yalnızca host kalıcı değişiklik yapar. Host'ta ekranın altında "B · Build modu" yazar, B paneli açar. İstemcide "Host yerleştiriyor…" yazar ve host'un hayaletini görür.
- **Panel:** Tadilat (duvar yık), Yerleşmemiş eşyalar (Yerleştir), Yerleşenler (Taşı / Sat).
- **Hayalet:** Yerleştir/Taşı'ya basınca panel kapanır, hayalet bakılan zemine 0,5 m gridle oturur. R döndürür (90°), E koyar, Esc vazgeçer. Konamayacak yerde kırmızıdır, altta nedeni yazar.
- **Kurallar** (`Build/VenueBuild.cs`, düz C#):
  - Eşya tek bir alanın içinde kalır: gazino ya da açılmış oda.
  - Boş kalacak yolları kesmez: dolabın önü, yıkılan duvarın iki yanı.
  - Başka eşyanın hücresine girmez.
  - Fiziksel engele çarpmaz: masa, makine, tezgah gibi şeylere `PhysicsBuildObstacles` bakar. Oyuncu, NPC ve hareketli cisim engel sayılmaz.
  - Taşımak bedavadır. Satış alış fiyatının %50'sini temiz para olarak geri verir (`build_sell` kalemi).
- **Eşyalar:** açılan sipariş paketindeki yerleşebilir eşya (`OrderOpened.Placeable`, #142) envantere girer. Bugün yalnızca bar taburesi var (80 ₺, 1 hücre).
- **Duvar yıkma:** gazinonun sağ duvarının ortası (Venue'nun `Wall_Breakable_casino_ext`'i) yıkılınca arkadaki 6 × 11 m oda (`Room_casino_ext`) açılır.
  - Bedeli 1.500 ₺ temiz para (`renovation` kalemi); 6. gün sonundan itibaren açılabilir, böylece demo 1-5. günler etkilenmez.
  - +10 şüphe: `SuspicionIncident(Renovation)`.
  - Kalıcıdır; kayıtta oda id'si (`room.casino_ext`) durur.
  - Odalar sırayla açılır (`PreviousRoomFirst`): önce gazinonun arka bölümü (`room.casino_back`, 600 ₺, 2. gün sonu), sonra çamaşırhanenin sol bölümü (`room.laundromat_left`, 900 ₺, 4. gün sonu; ikisi de küçük başlangıç #155), en son gazino genişletme (`room.casino_ext`).
  - Eşya yalnızca gazinoya konur; çamaşırhanenin sol bölümünün yerleşim alanı boştur.
  - Hangi odanın açık olduğu her makinede `VenueRoomState`'e (Venue) yazılır; mekandakiler (ör. kedi) oradan okur.
  - Arka bölüm kapalıyken yerleşim alanı gazinonun yalnızca açık kısmıdır (ön bölüm + bar koridoru, `BuildConfig.CreateBaseAreas`).
  - 3. masa ve CCTV geliştirmeleri arka bölümde durur: `UpgradeDefinition._requiresRoom = room.casino_back`; oda açılmadan `UpgradeBuyResult.RoomRequired` döner, para alınmaz. Kayıttan devamda oda sorulmaz.
- **Yürüme yüzeyi:** oda açılınca ve yerleşim değişince host müşteri NavMesh'ini yeniden kurar (`Shared.INavigationRebuild`, Customers uygular). Yerleşen eşyanın kutusu engel olur.
- **Kayıt** (`Build/VenueSaveable.cs`, saveVersion 2): `state.venue = { rooms: [id…], placements: [{item, x, z, rot}…], inventory: [id…] }`. Konum hücre olarak durur (0,5 m grid), sahne nesnesi durmaz. Eski kayda Save'in `SaveV1ToV2` migration'ı boş mekan yazar.

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Build/CellRect.cs`, `Build/BuildSpecs.cs` | Grid dikdörtgeni, eşya/oda tanımı, yerleşim, kurallar, sonuç kodları (`BuildResult`, `RoomResult`). |
| `Build/VenueBuild.cs` | Build mantığı (yalnızca host). |
| `Build/VenueSaveable.cs` | `state.venue` kaydı. |
| `Data/BuildConfig.cs` + `.asset` | Grid 0,5 m, satış %50, eşyalar (tabure 80 ₺), odalar (sırasıyla 600 ₺ / 2. gün, 900 ₺ / 4. gün, 1.500 ₺ / 6. gün), boş kalacak yollar, hayalet renkleri. Alan ölçüsü Venue'nun `VenueLayoutConfig`'inden. |
| `Data/BuildGhost.mat`, `Data/BuildStool.mat` | Saydam hayalet, tabure (greybox). |
| `Runtime/BuildController.cs` | Oturum bağı (`Bind(bus, treasury, isHost, navigation)`). Durumu herkese tamponlu `ObserversRpc` ile yollar; yerleşimleri ve açılan odayı sahnede kurar; hayaleti yayar. |
| `Runtime/BuildItemVisual.cs` | Yerleşmiş eşyanın kutusu. |
| `Runtime/BuildModeView.cs`, `Runtime/BuildModeRow.cs` | Greybox panel, ipucu ve hayalet girdisi. |
| `Editor/BuildSetup.cs` | Kurulum: `MrWashee/Kurulum/Build Modu` ya da `-executeMethod MrWashee.Upgrades.Editor.BuildSetup.Run`. Ayar, malzemeler, Venue'ye `Upgrades_Build` (NetworkObject + `BuildController` + `Build_Screen`), UI ve Ledger metinleri. Önce Venue'nun `Venue Genisletme Odasi` kurulumu çalışmış olmalı. |
| `Tests/VenueBuildTests.cs`, `Tests/BuildSetupTests.cs` | Grid, yerleştir/taşı/sat, duvar yıkma, kayıt gidiş-dönüş; ayar sayıları, sipariş fiyatıyla eşitlik, sahne bağlantısı. |

Metinler: `UI` tablosunda `build.*` anahtarları; `Ledger` tablosunda `category.build_sell` ve `category.renovation`.

Olaylar (Shared `BuildEvents.cs`): `BuildModeChanged`, `RoomOpened`, `BuildItemChanged`. Dinlediği olaylar: `DayReportConfirmed`, `DayStarted`, `OrderOpened`, `MoneyChanged`.

> **Öneri** (docs/26 §3 üstüne, tasarımda yok):
> - Gazino genişletme sağ duvarın 5,2 m'lik orta parçasıdır; yazar kasa ve CCTV masası duvarın uçlarına yaslı kalır.
> - Bugün yalnızca build moduyla gelen eşyalar (tabure) taşınır ve satılır. Masalar, makineler ve dekor kendi sistemlerine bağlı olduğu için henüz taşınmıyor.
> - "Müşteri kapıdan masalara ulaşamıyorsa reddet" kuralı yerine sabit "boş kalacak yol" dikdörtgenleri ve fizik denetimi kullanıldı.
> - B tuşu yalnızca build modu açıkken ve yalnızca host'ta çalışır. Panel hesap defteri ve geliştirme ekranıyla aynı anda açık olabilir.

**Yapılmadı:**
- VIP oda ve ikinci depo (yalnızca ayara satır eklemek yetmez; Venue'de duvar ve oda geometrisi gerekir).
- Masa, makine ve dekoru taşımak.
- NavMesh ile ulaşılabilirlik denetimi.
- Ağ üzerinden iki oyuncuyla deneme.

## Dekor önerileri (tasarımda yok)

> **Öneri:** Demoda 3 parça: lamba 50 ₺, halı 100 ₺, tablo 150 ₺; her biri bir kez alınır (docs/10 "50-150 ₺" aralığı). Yerleri gazinonun baştan açık ön bölümünde sabit (#198): lamba ön duvarda neon panonun yanında, halı dolap girişinin önünde, tablo girişin sağındaki boş ön duvarda. Yerler `VenueLayoutConfig` ölçülerinden hesaplanır (`UpgradesSetup.DecorPose`); arka bölüm ya da yan oda açılınca değişmez. Görünüş kit modelleridir (`Decor_Lamp`, `Decor_Rug`, `Painting`); alınmış ama yerleşmemiş parça aynı modelin soluk hali.

> **Öneri:** Yerleştirme tek E ile başlar ve 5 sn sürer (`DecorConfig.placeSeconds`); tespitçi o sırada masalara bakmıyorsa hileci kaçabilir (docs/02 "dekor yaparken gözü kayar"). Barmen ancak tespitçi boşken yerleştirebildiği ve o durumda herkes yerleştirebildiği için vekil yavaşlığı yok.

> **Öneri:** Kayıt yalnızca "alındı"yı tutar (`state.upgrades.owned`, şekil değişmedi); kayıttan devam edince alınmış dekor yerleşmiş sayılır.

## Eşya seviyeleri (#156)

- `Build/VenueTiers.cs`: gün sonu build modunda temiz parayla bir seviye yenileme (host). Kayıt: `state.venue.tiers` + `tierDefault`.
- `Data/ItemTierConfig.asset`: fiyatlar ve açılış günü (docs/10). `requiresUpgrade`: eşya bir geliştirmeyle geliyorsa (3. masa → `table_3`) alınmadan yenilenemez (`TierResult.NotOwned`). Build ekranında "Yenileme" bölümü; istemcilere tamponlu `RpcTiers`.
- Oynanış etkisi yok (docs/07 açık soru).
