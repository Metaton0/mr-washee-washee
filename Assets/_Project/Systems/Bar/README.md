# Bar

Barmenin işi: bardan içki alıp masadaki müşteriye götürmek; içki alan müşteri daha mutlu olur, daha uzun oynar ve çıkarken bahşiş bırakır. Assembly: `MrWashee.Bar`. Tasarım: [docs/02](../../../../docs/02-roller.md#5-barmen--garson); sayılar: [docs/10](../../../../docs/10-denge.md#masalar-ve-müşteri-mutluluğu-tableconfig-customertypedefinition).

## İçerik

| Dosya | Ne işe yarar |
| --- | --- |
| `BarService.cs` | Bar (düz C#, yalnızca host): içki alma/taşıma, masaya verme, içki geliri, bahşiş. |
| `BarRules.cs` | Kurallar (düz C#). `BarConfig.CreateRules()` üretir. |
| `Data/BarConfig.cs` + `.asset` | Sayılar (docs/10): içki 15 ₺, mutluluk +30, oynama +%30, en fazla 2 içki etkili, bahşiş 10-25 ₺ (mutluluk ≥ 70), masa başına 4 koltuk. |
| `Runtime/BarController.cs` | Oturuma bağlar (`Bind(bus, treasury, isHost, roles, seed)`); mantık yalnızca host'ta. |
| `Runtime/BarCounterInteractable.cs` | Bar tezgahı: barmen E → eline içki ("E · İçki al"). Tüm taşıyıcılar `SyncHashSet` ile herkese gider. `PlayerLeft` yalnızca ayrılan oyuncunun içkisini temizler. |
| `Runtime/DrinkTableSpot.cs` | Masanın üstündeki tetik: elinde içki olan barmen E → içki o masadaki bir müşteriye ("E · İçki ver"). |
| `Editor/BarSetup.cs` | Kurulum scripti (docs/17): `MrWashee/Kurulum/Bar` ya da `-executeMethod MrWashee.Bar.Editor.BarSetup.Run`. Venue'ye `Bar_Logic`, `Bar_Counter_Drinks` (bar tezgahı `Bar_Top` üstü) ve her `TableSlot_N` üstüne `Bar_DrinkSpot_N` kurar. |
| `Editor/BarLookSetup.cs` | Görünüş (#168): `MrWashee/Kurulum/Bar görünüşü`. `Bar.prefab`'daki kaba kutuları gizler, makine kapaklı dolabı, tezgahı, tabureleri, lambaları ve tabelayı kurar; bardağı oyuncuya ve müşteriye bağlar. Modeller: `Venue/Art/Kit/~Source/kit_build.py` (`Bar_*`). |
| `Tests/` | EditMode testleri. |

## Akış

- Barmen bar tezgahına bakıp E'ye basar, eline bir içki alır (tek seferde bir).
- Masaya bakıp E'ye basar: içki o masada oturan ve en az içki almış müşteriye gider (eşitse küçük koltuk sırası). Kasaya 15 ₺ kirli (`drink`) girer, `DrinkServed` yayınlanır.
- Müşteriye bakıp E'ye basınca da içki ona gider (`HandItems.Giver` → `ServeTo`).
- **İçki isteği (öneri, [docs/10](../../../../docs/10-denge.md)):** arada bir masadaki biri içki ister (`DrinkWished`); `_wishSeconds` içinde getiren `_wishBonus` fazla kazanır, biter (`DrinkWishEnded`).
- **Customers** `DrinkServed`'i dinler (`CustomerFlow.ApplyDrink`): mutluluk +30 (en fazla 100), oynama süresi hizmet süresinin %30'u kadar uzar; müşteri henüz oturmadıysa oturunca eklenir. 3. ve sonraki içkiler satılır ama etkisizdir.
- Gazinoda oyununu bitirip (`Served`) mutluluğu ≥ 70 çıkan müşteri 10-25 ₺ kirli bahşiş bırakır (`tip`, `TipLeft`). Başlangıç mutluluğu 50 olduğu için bahşiş pratikte içkiyle gelir.
- Elindeki içkiyi tezgaha E ile geri koyar; boşluğa bakıp E'ye basınca da bırakır (oyun testi, Efe 2026-12-27).
- **Barda bekleyen müşteri** (masada oynayacak kimse yok) kendi içkisini alır: 10 sn'de 2 ₺ kirli (`_barWaitIncome`, `_barWaitSeconds`; oyun testi, Efe 2026-12-27, sayılar öneri). Alarm sürerken durur.
- **Barmen yoksa** içki de bahşiş de yok (docs/10). Gün bitince eldeki içki düşer.

> **Öneri:** İçki tek tek taşınır; masaya bırakılan içkiyi o masada en az içki almış müşteri alır. Bahşiş tutarı `RunSeed` "Bar" ile aralıktan seçilir.
> **Öneri:** docs/10 içki etkilerini `TableConfig`/`CustomerTypeDefinition`'a yazıyor; içki Bar'ın işi olduğu için sayılar `BarConfig`'te, etkiyi Customers uygular.

> **Öneri (#159):** Müşteri tipine göre iştah: `BarConfig` > `_appetites` (`BarAppetite.cs`). Obur misafir ikram başına kendi fiyatını öder ve çok daha fazla ikramdan etkilenir. Masada sıra, doyma oranı en düşük olanındır; listede olmayan tip eski kurala uyar.

> **Öneri:** Siparişle gelen içki kasası varken verilen içki `BarConfig` > `_crateDrinkBonus` kadar pahalı satılır (`UseSupplies`, [docs/26](../../../../docs/26-mekan-ve-siparis.md#sarf-malzemeleri)). Kasa yoksa eski fiyat.

## Bardak (yalnızca görünüş)

Barmen içki alınca bardak elinde herkese görünür: `BarCounterInteractable` taşıyanı `HandItems`'a (Shared) yazar, oyuncudaki `HandItemView` gösterir. Müşteriye verilen içki önüne konur, yudum yudum azalır (`Customers`: `SeatSips`, `SeatMoves.Sip`).

## Olaylar

Dinlenen (host): `CustomerRouted` (gazino koltuğu), `CustomerPlaceChanged` (masa / bar), `CustomerLeft` (bahşiş), `DayStarted`, `DayEnded`.

Yayınlanan (`Shared/Events/BarEvents.cs`): `DrinkServed { CustomerId, DrinkNumber, MoodGain, PlayTimeBonus }`, `TipLeft { CustomerId, Amount }`.

## Sahnede

Venue'de bir kez `MrWashee/Kurulum/Bar` çalıştır (tekrar çalıştırmak güvenli). Oturum bağlayıcısı (`VenueSession`) `BarController`'ı bağlar.
