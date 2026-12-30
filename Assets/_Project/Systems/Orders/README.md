# Orders

Gün içi online sipariş: tezgahtaki eski bilgisayardan katalog, teslimat süresi, kurye, depoya bırakılan paket, alınmayan pakete hırsız, sigorta. Assembly: `MrWashee.Orders`. Tasarım: [docs/26 §4](../../../../docs/26-mekan-ve-siparis.md#4-online-sipariş); sayılar: [docs/10 "Sipariş ve hırsız"](../../../../docs/10-denge.md#faz-2-öneri-sayıları).

> **Durum (#142):** Faz 2 önerisi; Ferhat onayı bekliyor (`oneri-onayi`). Mekandaki depo #141'den gelir.

## İçerik

| Dosya                                                 | Ne işe yarar                                                                                                                                                                                                            |
| ----------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Logic/OrderBook.cs`                                  | Sipariş defteri (düz C#, **yalnızca host**). Şunları yapar: katalogdan temiz parayla sipariş, teslimat zamanlayıcı, teslim, bekleme sonunda bir kez hırsız zarı, kapma/geri alma/kaçma, açma (stok), gün sonu kapanışı. |
| `Logic/OrderRules.cs`, `Logic/OrderCatalogItem.cs`    | Sayılar ve katalog satırı. `OrdersConfig` üretir.                                                                                                                                                                       |
| `Logic/OrdersSnapshot.cs`                             | Host'tan herkese giden özet (ekran için): satırlar, stok, yerleştirilecek eşya sayısı.                                                                                                                                  |
| `Logic/BoxMoves.cs`                                   | Koliyi iki elle taşıma, yere bırakma, yerden kaldırma, elden düşme (düz C#, #187). Sayılar kurye ve hırsız prefab'ında.                                                                                                 |
| `Logic/DropSpots.cs`                                  | Teslim noktasında paket varsa yenisinin konacağı boş yer: yanı (düz C#, #187).                                                                                                                                          |
| `Data/OrdersConfig.cs` + `.asset`                     | Katalog, teslimat 120-240 sn, bekleme 45 sn, hırsız %40, sigorta %15, en fazla 3 açık sipariş, NPC hızları.                                                                                                             |
| `Runtime/OrdersController.cs`                         | Oturuma bağlar (`Bind(bus, treasury, isHost, seed)`, `Session` çağırır). Host kuryeyi, paketi ve hırsızı doğurur; özeti `ObserversRpc` ile yollar.                                                                      |
| `Runtime/OrderTerminal.cs`                            | Tezgah bilgisayarı (`IInteractable`). E: oturur (bir kişi, `SyncVar`), E/Esc: kalkar. Esc oturumu kapatmaz. Tıklanan sipariş `ServerRpc` ile host'a gider, sonuç `TargetRpc` ile döner.                                                       |
| `Runtime/OrderTerminalView.cs`, `OrderTerminalRow.cs` | Ekran (greybox, ekran üstü). Katalog satırları, sigorta düğmesi, açık siparişler (geri sayım), depodaki stok.                                                                                                           |
| `Runtime/OrderNpc.cs`                                 | Kurye ve hırsız (`INpcIdentity`). Yalnızca host'ta NavMesh ile yürür; ne yaptığı ve kolinin yerdeki yeri `SyncVar` ile herkese gider.                                                                                   |
| `Runtime/OrderHands.cs`                               | Kuryenin ve hırsızın elleri ve taşınan koli (yalnızca görünüş, her makinede oynar): `BoxMoves` duruşunu `CharacterView`'a verir.                                                                                        |
| `Runtime/OrderPackage.cs`                             | Kargo paketi: `GrabbableBody` ile tutulur ve fırlatılır, E ile açılır. Hırsız kapınca kinematik olur, onun iki elinin arasında taşınır.                                                                                 |
| `Prefabs/`                                            | `OrderCourier`, `OrderThief`: GangMember gövdesi (ragdoll + `CombatBody`) ve `OrderNpc`. `OrderPackage`: GrabbableCube gövdesi ve `OrderPackage`. Greybox malzemeler.                                                   |
| `Editor/OrdersSetup.cs`                               | Kurulum scripti (bkz. aşağıda).                                                                                                                                                                                         |
| `Tests/`                                              | EditMode: `OrderBookTests` (akışın tamamı: yakalandı, kaçtı, sigortalı, gün sonu), `OrdersSetupTests` (asset, prefab, sahne), `BoxMovesTests` (eller hep kolinin yanında, koli sıçramaz), `DropSpotsTests`.             |

## Akış

1. Bir oyuncu tezgah bilgisayarına E ile oturur ve bir satırı tıklar.
   - Fiyat temiz paradan düşer (kalem `order`).
   - Sigorta açıksa ayrıca fiyatın %15'i (yukarı yuvarlanır) düşer (kalem `order_insurance`).
   - Kirli para kullanılmaz (docs/10: geliştirmeler temiz parayla).
2. 120-240 sn sonra kurye sokakta doğar, koliyi iki eliyle depoya taşır. `DropPoint`'in önünde durur, eğilip bırakır (`OrderDelivered`), sonra sokağa döner. Orada paket varsa yanına bırakır (`dropSpacing` 0,9 m). Bırakınca iki laf eder (`OrdersConfig` > `_courierLines`).
   - Yolda yere serilirse koli düştüğü yerde kalır; kalkınca gidip alır, yoluna devam eder.
3. Paket 45 sn içinde **elle tutulmazsa** bir kez zar atılır. %40 olasılıkla hırsız gelir: sokaktan pakete yürür.
   - Paketi tutan oyuncu hırsızı vazgeçirir: hırsız boş elle döner.
4. Hırsız eğilip paketi kaldırır (elleri değince `OrderStolen`) ve sokağın bir ucuna koşar. Koşusu oyuncunun koşusundan biraz yavaştır.
   - **Yakalanırsa:** kavga sistemiyle yere serilince paket düşer (`OrderRecovered`); hırsız kalkınca elleri boş kaçar. Sokakta dövmenin şüphesi Combat/Suspicion'ın mevcut kuralıdır.
   - **Kaçarsa:** paket kayıp (`OrderLost`). Sigortalıysa fiyatı temiz para olarak geri gelir (kalem `order_refund`, gün sonu defterinde "Sigorta ödemesi").
5. Pakete bakıp E'ye kısa bas: açılır (`OrderOpened`), basılı tut: ele alınır (`ICarryByHold`). Açılınca üstünde ne çıktığı ve nereye gittiği yazar (`OrderBubble`). İçerik iki yere gider:
   - **Sarf** (içki kasası, deterjan, çip takımı): `Stock`'a girer. Host adetleri `state.orders.stock` (el değmemiş) ve `state.orders.open` (yarım paketin kalan kullanımı) içinde sabit katalog id’siyle saklar.
     - `OrderBook`, `Shared.ISupplies`'ı uygular: `Use(id, adet)` kullanım harcar, harcadığı kadarını döner. `VenueSession` bunu Bar'a, Machines'e ve Tables'a verir.
     - Bir pakette kaç kullanım olduğu `OrdersConfig` > katalog > `uses`; kullanım başına ek kazanç `BarConfig`, `MachineConfig` ve `TableConfig`'te. Kurallar: [docs/26](../../../../docs/26-mekan-ve-siparis.md#sarf-malzemeleri).
     - Yeni sarf malzemesi: `SupplyIds`'e id, kataloğa satır, UI tablosuna `orders.item/gives/left/effect.<id>`.
   - **Eşya** (tabure): `PendingPlacements`'a girer. Yerleştirme başarılı olunca bir adet düşer. Devamda liste mekan envanterinden yüklenir. Eşya build modunu ([#143](https://github.com/Metaton0/mr-washee-washee/issues/143)) bekler.

## Olaylar (Shared, `OrderEvents.cs`)

`OrderPlaced`, `OrderDelivered`, `OrderStolen`, `OrderRecovered`, `OrderLost` (iade tutarıyla), `OrderOpened` (eşya mı, sarf mı). Yalnızca host yayınlar.

## Kurulum (`Editor/OrdersSetup.cs`)

Unity açıkken `MrWashee/Kurulum/Siparis`, kapalıyken `-batchmode -executeMethod MrWashee.Orders.Editor.OrdersSetup.Run`. Tekrar çalıştırılabilir. Şunları yapar:

- `OrdersConfig.asset`'i ve dört prefab'ı kurar.
- UI metinlerini (`orders.*`, TR + EN) ve defter kalemlerini (`category.order*`) ekler.
- `Venue` sahnesine `Orders_Terminal`'i kurar. Bu nesne `Counter_Top` üstünde durur (`NetworkObject` + `OrdersController` + `OrderTerminal` + ekran). Noktaları da kurar:
  - `StreetSpawn`: sokak, sağ
  - `DropPoint`: depo, kapının yanı
  - `EscapeLeft` / `EscapeRight`: sokağın uçları

  Bilgisayarın modeli `Venue/Editor/DeviceSetup`'tan gelir: bu kurulumdan sonra `MrWashee/Kurulum/Cihaz Modelleri` çalıştırılır.

  Ölçüler Venue'nun `VenueLayoutConfig`'inden okunur.

Yalnızca kurye ve hırsızın ellerini bağlamak için: `MrWashee/Kurulum/Siparis Elleri`.

Doğan üç prefab `Assets/DefaultPrefabObjects.asset`'e (FishNet ağ prefab listesi) eklidir.

## Öneriler (tasarımda yok, onay bekliyor)

> **Öneri:**
>
> - **Katalog fiyatları:** içki kasası 120 ₺, deterjan 60 ₺, çip takımı 150 ₺, tabure 80 ₺ (temiz). docs/26'da yalnızca türler var.
> - **Aynı anda en fazla 3 açık sipariş.**
> - **Hırsız zarı:** bir paket için yalnızca bir kez atılır.
> - **Gün sonu:** yoldaki ya da depoda bekleyen paketler kapanışta içeri alınmış sayılır ve açılır; kaçmakta olan hırsızın paketi kaybolur (sigortalıysa iade edilir). Böylece para boşa gitmez, ertesi güne yarım iş kalmaz.
> - **Kurye yolu bulamazsa:** 40 sn sonra paketi olduğu yere bırakır. Düşürdüğü koliye ulaşamazsa paket düştüğü yerde kalır (teslim edilmiş sayılır).
> - **Tezgah bilgisayarını herkes kullanabilir** (rol kısıtı yok).

## Henüz yapılmayanlar

- **Paketin kırılması** (içindeki şişeler, docs/26 §5): Props görevinde.
- **"Hırsıza kaçıran" ödülü** (docs/27): `OrderLost` hazır; ödül ekranına bağlanmadı.
- **Ağ üzerinden iki oyuncuyla denenmedi.** Yalnızca EditMode testleri var.

Koli taşıyan hırsız `NpcGiveUpSeconds` içinde hedefe ulaşamazsa diğer sokak ucunu, ardından sokağa girdiği noktayı dener. Sürenin dolması tek başına paketi kaybettirmez.
