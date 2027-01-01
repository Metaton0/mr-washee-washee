# Laundering

Kasiyerin işi: gazinodan çıkan müşterinin fişini nakite çevirmek ve kirli parayı çamaşır makinelerinde "yıkayıp" temiz paraya çevirmek. Assembly: `MrWashee.Laundering`. Tasarım: [docs/02](../../../../docs/02-roller.md#4-kasiyer-aklayıcı), [docs/04](../../../../docs/04-sistemler.md#para-aklama-yıkama); sayılar: [docs/10](../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig); kasa: [docs/21](../../../../docs/21-kontroller-ve-arayuz.md#yazar-kasa).

## İçerik

| Dosya | Ne işe yarar |
| --- | --- |
| `MoneyLaundering.cs` | Aklama (düz C#, `Shared.ILaunderAction`): yük başlatma, eşik üstü şüphe, yük bitince temiz para, gün sonu, kasiyer yokken kendiliğinden aklama, işaretli para. |
| `MoneySacks.cs` | Para çuvalları (düz C#, host): doldurma, makineye atma, polisin görmesi, gün sonu. Para makineye girene kadar kasada sayılır. |
| `CashRegister.cs` | Yazar kasa (düz C#): gazinodan memnun çıkan müşterinin fişi bekler, kasiyer nakite çevirince komisyon (kirli) kasaya girer. |
| `LaunderingRules.cs` | Kurallar (düz C#). `LaunderingConfig.CreateRules()` üretir. |
| `LaunderingRoles.cs` | Kasiyer işini kim yapar (kasiyer; yoksa barmen, daha yavaş). |
| `Data/LaunderingConfig.cs` + `.asset` | Sayılar: yük en fazla 150 ₺, güvenli 2 yük, barmen ×1,5, kasiyersiz gün sonu %85, komisyon 10 ₺ (öneri), fiş 30 sn (öneri). |
| `Runtime/LaunderingController.cs` | Oturuma bağlar (`Bind(bus, treasury, isHost, roles, machines, setLaunderAction)`), host'ta kasanın fiş süresini ilerletir. |
| `Runtime/MoneySack.cs` | Çuval (`Prefabs/MoneySack.prefab`): dolunca isteyenin eline gelir, `GrabbableBody` ile taşınır ve fırlatılır, boş makinenin yanında elden çıkınca içine girer. |
| `Runtime/MoneySpin.cs` | Makinenin camında dönen banknot ve köpük, bitince saçılan banknotlar, çuval taşırken yer gösteren banknot. Çalışırken kurulur, sahnede nesnesi yok. |
| `Runtime/CashRegisterInteractable.cs` | Yazar kasadaki `IInteractable` (`NetworkBehaviour`): E fişleri nakite çevirir ve para çuvalı doldurur. Bekleyen fiş sayısı `SyncVar` ile herkese gider. |
| `Editor/LaunderingSetup.cs` | Kurulum scripti (docs/17): `MrWashee/Kurulum/Laundering` ya da `-executeMethod MrWashee.Laundering.Editor.LaunderingSetup.Run`. Venue'ye `Laundering_Logic` ve perde geçidinin gazino tarafına greybox yazar kasa kurar. |
| `Runtime/MachineDoor.cs` | Çamaşır makinesi modelini oyun başlayınca gövde + menteşeli kapağa çevirir. Modeller `LaunderingConfig`'te; kapak modelleri `Venue/Art/Kit/~Source/kit_washer_door.py` ile ayrılır, makine modeli değişince yeniden çalıştırılır. |
| `Editor/MoneySackSetup.cs` | Çuval prefab'ı, ayar bağlantısı ve ağ prefab listesi: `MrWashee/Kurulum/Para Cuvali`. Sahneye dokunmaz. |
| `Tests/` | EditMode testleri. |

## Akış

- **Aklama:** kasada E bir çuval doldurur; çuval boş ve çalışan bir makinenin önünde bırakılır (E) ya da içine fırlatılır. Kasadaki kirli paradan en fazla 150 ₺ alınır (`laundering` gideri, kirli), makine yükü yıkama süresi kadar döndürür, bitince aynı tutar temiz olarak kasaya girer (`laundering` geliri, temiz). Makine yük dönerken çamaşır müşterisi almaz.
- **Eşik:** yük başlarken zaten `SafeConcurrentLoads` (2) yük dönüyorsa `SuspicionIncident(LaunderingOverThreshold)` yayınlanır (miktar `SuspicionConfig`'te, docs/10: +4).
- **Barmen:** kasiyer yokken barmen aklayabilir; yük ×1,5 sürer (docs/10).
- **Kasiyer yoksa** (ne kasiyer ne barmen): gün sonunda kalan kirli paranın %85'i kendiliğinden temize geçer, gerisi kaybolur, şüphe yok (docs/10). Fiş de oluşmaz, müşteriler kendi çıkar.
- **Yazar kasa:** gazinoya yönlendirilip oyununu bitirerek (`CustomerLeft`, `Served`) çıkan müşteri kasaya fiş bırakır. Kasada E'ye basınca ("E · Para çuvalını doldur") bekleyen tüm fişlerin komisyonu kasaya girer (`cash_out`, kirli).

> **Öneri:** Fişin komisyonu (10 ₺) ve bekleme süresi (30 sn) docs/10'da yok; `LaunderingConfig`'te ayarlanır. Süre dolan fişin müşterisi kendi çıkar, komisyon yok.
> **Öneri:** Gün bittiğinde hâlâ dönen yükler o an biter, temiz para kasaya girer (gece makineler çalışır).
> **Öneri:** Sepetten çıkan işaretli para kirli paranın üstünde durur; bir yük önce onu alır ve içinde işaretli para varsa `SuspicionIncident(MarkedMoneyLaundered)` (docs/11: +10). Kasiyerin işaretli parayı inceleyip ayırması 5. gün sepet işinde (#30).

## Olaylar

Dinlenen (host): `LaunderLoadFinished` (Machines), `DayStarted`, `DayEnded`, `BasketOpened` (işaretli para), `CustomerRouted`, `CustomerLeft`.

Yayınlanan (`Shared/Events/LaunderingEvents.cs`): `LaunderLoadStarted { MachineIndex, Amount, OverThreshold, SackId }`, `MoneyLaundered { MachineIndex, CleanAmount }`, `CashOutQueueChanged { PendingTickets }`; `MoneySackSeen { SackId, CopId }` (`MoneySackEvents.cs`); ayrıca `SuspicionIncident` (eşik üstü, işaretli para).

Kasa kalemleri (`Economy.MoneyCategories`): `laundering`, `cash_out`. Gün sonu defterinde `laundering` kendi bölümünde ("Aklama"), `cash_out` gazino bölümünde.

## Sahnede

Venue'de bir kez `MrWashee/Kurulum/Laundering` çalıştır (tekrar çalıştırmak güvenli): `Laundering_Logic` (`LaunderingController` + config) ve perdenin gazino tarafında `Laundering_CashRegister` (fiş beklerken üstünde yeşil ekran). Oturum bağlayıcısı (`VenueSession`) makinelerden sonra bağlar ve aklama eylemini makinelere verir.

> **Öneri:** Kasanın yeri tasarımda yok; gazinodan çıkan müşterinin geçtiği perdenin gazino tarafında.
