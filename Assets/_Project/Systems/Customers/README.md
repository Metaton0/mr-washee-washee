# Customers

Müşteri NPC'leri: gün boyu kapıdan gelir, tezgah önünde sıraya girer, yönlendirilir (çamaşır → makine, şifreli eski müşteri → perdeden gazino masası), hedefte bekler ve çıkar. Assembly: `MrWashee.Customers`. Tasarım: [docs/11](../../../../docs/11-npc.md) (durum makinesi, tipler), [docs/10](../../../../docs/10-denge.md) (mutluluk, demo akışı, oyuncu ölçeği, boş rolün işi).

> **Durum (#11):** Temel akış var: iki tip (çamaşır müşterisi, eski müşteri), tohumlu geliş planı, sıra, mutluluk/sabır, kapı kendi işler (self servis), host'ta yürüme ve ağ senkronu. Ücret, gelir, şüphe, ısrarcı/hileci/polis, konuşma/şifre **bu görevde yok**; ilgili sistemler buradaki olayları dinler.

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Logic/CustomerFlow.cs` | Akışın kendisi (düz C#, yalnızca host): plana göre geliş, sıra, `ICustomerDesk` (yönlendirme), hedefte bekleme, çıkış, gün sonu. Olayları yayınlar. |
| `Logic/ArrivalPlanner.cs` | Gün içi geliş planı: adet × oyuncu sayısı çarpanı, zamanlar pencereye tohumlu rastgele dağılır, zamana göre sıralı. |
| `Runtime/CustomerSeatPose.cs` | Masada oturan müşterinin görünüşü: sandalyeye oturur, masaya sokulur, kart alır, düşünür, fiş sürer, kazanır/kaybeder. `CustomerAgent` kendisi ekler; oturma ve masa bilgisi host'tan `SyncVar`. Yalnızca görünüş. |
| `Logic/CardTable.cs`, `Logic/SeatMoves.cs` | Masadaki görsel el: dağıt → sırayla düşün ve bahis → aç → sevin/üzül → dinlen (`CardTable`); her anın el ve gövde pozu (`SeatMoves`). |
| `Logic/SeatSips.cs` | İçki alan müşterinin yudumları (#168): önündeki bardak yudum yudum azalır, yeni içki doldurur. İçki sayısı host'tan (`CustomerAgent.SetDrinks`), hareket `SeatMoves.Sip`. Yalnızca görünüş. |
| `Logic/CustomerState.cs` | Durumlar (`InQueue`, `ToDestination`, `AtDestination`, `Leaving`, `Gone`) ve hedef (`QueueSlot`, `Machine`, `Seat`, `Exit`). |
| `Logic/CustomerTypeSpec.cs` | Mantığın kullandığı tip değerleri. |
| `Runtime/CustomerTalk.cs` (içki isteği) | `DrinkWished` / `DrinkWishEnded` (Bar) gelince masadaki müşterinin etrafında "İçki istiyor" görünür; barmen ve elinde içki olan görür. |
| `Logic/SmallTalk.cs`, `Runtime/CustomerTalk.cs`, `Data/SmallTalkConfig` | Laf atma (öneri, #191): sıradaki ve bekleyen müşteriye E. Konu yalnızca görünen duruma bakar, tipi ele vermez; ilk konuşmada keyif bir kez artar. Host karar verir. Kurulum: menü `MrWashee/Kurulum/Konuşma`. |
| `Logic/SlotPool.cs` | Makine / koltuk doluluğu. |
| `Logic/CustomerSpots.cs` | Hedeflerin dünya konumu (Venue yer işaretlerinden): sıra (`queueRow` kişide bir geri kıvrılır), makine önü ve makinenin ön yüzü, koltuklar, masanın kenarında oturulacak yer, tezgahın üstü. |
| `Logic/StandMoves.cs`, `Runtime/CustomerHands.cs` | Ayaktaki müşterinin elleri ve eşyası (#187): makinenin kapağında ve düğmesinde çalışır, sepeti tezgaha koyar, polisin çamaşırı, torbası ve botları üstündedir. `StandMoves` pozu hesaplar (düz C#), `CustomerHands` her makinede oynatır; ne yaptığı host'tan `SyncVar`. Yalnızca görünüş. |
| `Editor/CustomerItemsSetup.cs` | Kurulum: menü `MrWashee/Kurulum/Müşteri Eşyaları`. Sepet, çamaşır, torba ve bot modellerini `Customer.prefab`'a bağlar; ayarlanmış sayılara dokunmaz. |
| `Data/CustomerTypeDefinition.cs` + `LaundryCustomer.asset`, `RegularCustomer.asset` | Tip: sabit metin id, doğru hedef, mutluluk, bekleme kaybı, hizmet süresi, yürüme hızı, greybox rengi. |
| `Data/CustomerArrivalConfig.cs` + `.asset` | Gün başına tip adetleri (docs/10 tablosu, 1-5. gün), ilk geliş zamanı, son geliş oranı. |
| `Data/CustomerFlowConfig.cs` + `.asset` | Sıra aralığı, self servis bekleme, makine/masa sayısı, koltuk yerleri, prefab, `PlayerScalingConfig` (Roles), `DayDefinition` (DayCycle, açık süre), deneme ayarları. |
| `Runtime/CustomerDirector.cs` | `Venue` sahnesinde. Host'ta akışı kurar, gün başlayınca planı üretir, müşteriyi kapı dışında doğurur, yürütür, çıkışta kaldırır. `Desk` (kapı sistemi için), `Bus`, `Bind(bus, seed)`. |
| `Runtime/CustomerAgent.cs` | Müşteri prefab'ının davranışı: `NavMeshAgent` yalnızca host'ta açık; istemci konumu `NetworkTransform`'dan, rengi `SyncVar`'dan alır. |
| `Runtime/RuntimeNavMesh.cs` | NavMesh'i host'ta çalışma anında kurar (fizik çarpıştırıcılarından, ağ nesneleri hariç). Mekan değişince (duvar yıkıldı, build modunda eşya yerleşti, #143) `CustomerDirector.RebuildNavigation()` (Shared `INavigationRebuild`) aynı sınırla yeniden kurar. |
| `Prefabs/Customer.prefab` | Greybox kapsül (1,8 m) + `NetworkObject` + `NetworkTransform` + `NavMeshAgent` + `CustomerAgent`. `DefaultPrefabObjects`'e FishNet ekledi. |
| `Tests/` | EditMode testleri: plan, durum makinesi, sıra, mutluluk, self servis, konumlar, asset'ler, `Venue`'de director. |

Israrcı müşteri (`PersistentCustomer.asset`, tip `persistent`, #16): şifresi yok, dışarı yönlendirilince `InsistChance` ile ısrar eder; ikinci retten sonra perde önünde dolanır (`Lingering`). Kavgacı onu yere serip kapıdan atar (`ThrowOut`, `CustomerLeaveReason.ThrownOut`). Dövülen sıradan müşteri kalkınca küsüp çıkar (`Assaulted`).

Sepetli NPC (#22, [docs/11](../../../../docs/11-npc.md#sepetli-npc)), `Logic/BasketCarriers.cs`: gün olayı `basket_carrier` gelince kapı dışında doğar (müşteri numarası 100000'den başlar), sıraya girmeden tezgahın kapıya yakın yanına (`CarrierSideOffset`, −1,1 m) yürür, sepeti iki eliyle taşır ve tezgaha koyar (`CarrierBasketReach`), başının üstünde cümlesini söyler (`basket.carrier.line1`, `Customers` tablosu), `BasketCarrierArrived` yayınlar (sepeti Baskets bırakır), `CarrierWaitSeconds` bekleyip çıkar. Ayarlar `CustomerFlowConfig`'te. Konuşma balonu `CustomerAgent.Say(lineKey)`: anahtar `SyncVar`'la gider, her oyuncu kendi dilinde görür.

> **Öneri:** Sepetli sıraya girmez, yönlendirilmez; tezgahın yanına bırakıp çıkar. Gün sonunda sepeti alması görsel değil, Baskets'te hesap olarak olur.

Sivil polis (#29, [docs/11](../../../../docs/11-npc.md#sivil-polis)), `Logic/CopVisits.cs` + `Runtime/CopSigns.cs`: günün polis planı `CustomerDirector.PlanCops(gün, ziyaretler)` ile gelir (kılık id'si, işaret id'leri). Polisler `cop` tipinde (`Data/CopCustomer.asset`, doğru yeri makine) açık sürenin `CopArrivalWindow` aralığına eşit dağılır; tezgaha çamaşır müşterisi gibi gelir (Entry'de `cop` cümleleri çamaşırcınınkiyle aynı). Rengi kılıktan (`CustomerFlowConfig` kılık listesi). İşaretler: `police_boots` siyah bot (ayağında), `empty_bag` sarkık torba (sol elinden sarkar), `clean_laundry` katlı yığın (iki elinde; tezgahta tezgaha koyar), `radio_static` yakındaki oyuncunun duyduğu kısa cızırtı (kodla üretilir), `curtain_glance` beklerken ara ara perdeye bakar, sonra işine döner, `counter_peek` tezgahta ara ara öne eğilir, `too_many_questions` / `unknown_price` tezgaha varınca başının üstünde cümle (`cop.sign.questions`, `cop.sign.price`). Şüpheye etkisi `SuspicionIncident` ile (miktarlar Suspicion'da): makinede yıkatıp çıkarsa `CopServedAsCustomer`, gazinoya yollanırsa `CopLedIntoCasino`, reddedilir, atılır ya da dövülürse `CopThrownOut` (ziyaret başına bir kez).

- **Bağlanacak:** Suspicion'ın polis planı (PR 98, `CopVisitsPlanned`) birleşince `VenueSession` o olayı `PlanCops`'a verir. O zamana kadar editörde `TestCopDay` (4) günü plan gelmezse bir deneme polisi gelir (`TestCopDisguise`, `TestCopSigns`).
- Şifreyi bilen polis (`KnowsPassword`, şüphe ≥ 80, #131): tezgahta eski müşteri gibi şifreyi söyler (`CopVisits.SpeakAs` → `CustomerFlow.SpeakAs`, Shared `ICustomerSpeakAs`). Olaylarda tipi yine `cop`; gazinoya yollanırsa yine `CopLedIntoCasino`. Çamaşırhaneci işaretlere bakmak zorunda.
- Polis yakınındaki aklama (`LaunderingNearCop`) Laundering'in işi.

> **Öneri:** Polis sıradan müşteri gibi sırada sabırlıdır (bekleme kaybı 2/10 sn), kılık yalnızca renk. Replik işareti tezgaha varınca bir kez, 6 sn görünür.

Yeni müşteri tipi: kod değil, yeni bir `CustomerTypeDefinition` (`Assets > Create > MrWashee > Customers > Customer Type`) ve `CustomerArrivalConfig`'te adet satırı.

## Akış (docs/11)

`Gel → Tezgaha yürü → Sırada bekle → (Konuş: #12) → Yönlendirilmeyi bekle → Hedef → Çık`

1. `DayStarted` gelince plan üretilir. Müşteri kapı dışında (sokak) doğar, sıranın sonuna yürür.
2. Sırada ve tezgahta beklerken mutluluk her 10 sn'de `waitMoodLossPer10s` (5) düşer; 0 olunca çıkar (`Impatient`). Önündeki çıkınca/yönlendirilince bir yer öne geçer.
3. Sıranın başı tezgaha varınca yönlendirilmeyi bekler (`ICustomerDesk.TryGetWaitingCustomer`).
4. Tezgahta oyuncu müşteriye E ile seçenek verir (`CustomerTalk`, `ITimedChoices`; süre role göre `CustomerFlowConfig`'te, dolunca `CustomerFlow.Annoy`); seçim `UseRouting` ile Entry'ye gider. Makine için yalnızca kurulu ve boş yer seçilir. `table_3` alındığında veya kayıttan yüklendiğinde üçüncü masanın koltukları açılır. Doğru hedefte yer ayrılır (makine önü / masa koltuğu), oraya yürür, hizmet süresi kadar bekler, çıkar (`Served`).
5. `DayEnded` gelince içerideki herkes çıkar ve kaldırılır (`DayEnded`).

## Olaylar (Shared)

Yayınlar (yalnızca host): `CustomerArrived`, `CustomerRouted`, `CustomerLeft` ([Shared README](../../Shared/README.md#müşteri-olayları-ve-tezgah-11)). Dinler: `DayStarted`, `DayEnded`, `DrinkServed` (Bar, #21: `CustomerFlow.ApplyDrink` mutluluğu artırır ve oynama süresini hizmet süresinin verilen oranı kadar uzatır; oturmadan alınan içki oturunca eklenir).

Baz mutluluk artışı (#134): `CustomerDirector.UseMoodBonus(IVenueMoodBonus)` (Upgrades, yerleşmiş dekor) → `CustomerFlow.BaseMoodBonus`; yeni gelen müşterinin mutluluğuna eklenir, 100'ü geçmez.

`CustomerRouted.SlotIndex`: makineye giden için makine sırası (`MachineSlot_1..`, 0'dan), gazinoya giden için koltuk sırası, masa masa (`TableSlot_1..` sırasıyla, masa başına `CustomerFlowConfig` koltuk sayısı: `masa * koltukSayısı + koltuk`). Tables (#14) koltuğu buradan alır, kendi seçmez.

Tip id'leri (kayıt ve olaylarda bu durur): `laundry` (çamaşır müşterisi), `regular` (şifreli eski müşteri), `persistent` (ısrarcı), `glutton` (obur misafir, öneri #159), `wedding` ve `celebrity` (rastgele olay misafirleri, öneri #191).

> **Öneri (#191, docs/30): rastgele olaylar.** `CustomerFlowConfig._eventGuests`: gün olayı gelince kapıya kim, kaç kişi, kaç saniyede gelir. `PowerChanged` ile ışık gidince ayaktakiler söylenir (`_darkLines`), herkesin keyfi yavaşça düşer. Gün sürerken gelen ikinci `CopVisitsPlanned` plana eklenir, bekleyen polisi silmez. Kurulum: `MrWashee/Kurulum/Olay Misafirleri`.

## Öneriler (tasarımda yok, onay bekliyor)

> **Öneri:** Kapı (#12) yokken ya da çamaşırhaneci rolü boşken **kapı kendi işler** (docs/10 "Boş rolün işi"): tezgaha varan müşteri 3 sn sonra doğru yere geçer (`selfServeDelaySeconds`), `CustomerRouted.SelfService = true`. Kapı sistemi `Desk.ExternalRouting = true` yapınca, çamaşırhaneci varken müşteri `Route` bekler. Self serviste çamaşır gelirinin yarıya düşmesi Economy'nin işidir (olaydaki `SelfService`'e bakar).

> **Öneri:** Yanlış yere yönlendirilen eski müşteri (makineye) çıkar (`Misrouted`); şüphe/gelir bedelini ilgili sistem öder. `Outside` = reddedildi (`Refused`). Perdeden geçirilen çamaşır müşterisi çıkmaz: içeri bakar, tezgaha döner ya da oynamaya kalır (`CustomerTypeDefinition` > `ComesBack`, `CasinoCuriosity`).

> **Öneri:** Boş koltuk yoksa müşteri tezgahta beklemeye devam eder (mutluluğu düşer). Boş makine yoksa oturup beklemesi söylenebilir; makine boşalınca kendisi geçer, sabrı biterse çıkar.

> **Öneri:** Sabır ayrı bir sayı değil, mutluluktur: 50 mutluluk, 10 sn'de −5 → en çok 100 sn bekler.

> **Öneri:** Ölçekli adet en yakın tam sayıya yuvarlanır, tabloda 0'dan büyükse en az 1. Oyuncu sayısı oturum rehberinden (`ISessionDirectory.PlayerCount`), yoksa bağlı istemci sayısından.

`CustomerDirector.HoldArrivalsWhile(koşul)` (oturum bağlar): koşul doğruyken geliş saati durur; 1. gün yaşlı adam gidince plan baştan işler, bekleyenler birden gelmez.

> **Öneri:** Gelişler gün başından 10 sn sonra başlar, son geliş açık sürenin %85'inde (son müşteri kapanıştan önce işini bitirsin). Tablo dışındaki günler son satırı tekrarlar.

> **Öneri:** Hizmet süreleri: çamaşır müşterisi makine başında 60-80 sn (yıkama 60 sn, docs/10), eski müşteri masada 120-180 sn (docs/10). Makine sayısı 3 (docs/10 başlangıç), masa 2 (3. masa 1. gün sonunda alınır); Machines/Tables sistemleri gelince bu sayılar onlardan gelir. Masa başına 4 koltuk, masa merkezinden 1,3 m.

> **Öneri:** Gün sonunda içerideki müşteriler hemen kaldırılır. docs/10 "kapanıştan sonra içerideki müşteriler oyununu bitirip çıkar" kuralı açık süre dolunca geçerli: son gelişten sonra yeni müşteri gelmez, içeridekiler süresini bitirip çıkar.

> **Öneri:** NavMesh çalışma anında host'ta, mekanın fizik çarpıştırıcılarından kurulur; Venue prefab'larına dokunulmadı. Oyuncular ve müşteriler (ağ nesneleri) engel sayılmaz; müşteriler oyunculardan `NavMeshAgent` kaçınmasıyla değil, çarpıştırıcıyla ayrılır.

> **Öneri:** Rastgelelik `RunSeed`'in `"Customers/dayN"` ve `"Customers/service"` alt dizilerinden. `Venue`'de oturum bağlayıcısı (`Session/VenueSession`, #101) host'ta `CustomerDirector.Bind(bus, seed)` çağırır: ortak olay yolu ve oyunun tohumu; günü gün düğmesi başlatır. Director'ın kendi `EventBus`'ı ve editör test günü yalnızca bağlayıcının olmadığı sahnelerde (sistemin kendi denemesi) çalışır.

> **Öneri (oyun testi, 2026-12-27): alışkanlıklar.** Kurallar `Logic/CustomerFlow.cs` ve `Logic/CustomerFlowCasino.cs`'te, sayılar `CustomerFlowConfig` > `Alışkanlıklar` (`Logic/CustomerHabits.cs`).
> - **Yıkarken:** çamaşırı koyar, sonra ortadaki minderli adaya oturur (`WaitingChair_N`), makinenin önünde yere çöker (`_floorSitBack` kadar geriye, ayağı makineye girmesin) ya da ayakta kalır; bitmeden kalkıp çamaşırını alır.
> - **Tezgahta:** yakındaki oyuncuya döner (`_facePlayerDistance`); perdeye bakan ya da eğilen polis o an dönmez.
> - **Gazinoda:** oynayan birinin yanına oturur. Yalnız kalırsa barda bekler (`BarStool_N`); müşteri ya da masanın başına geçen oyuncu bulununca masaya döner. Yer değişince `CustomerPlaceChanged` yayınlanır; Tables, Bar, Laundering ve Suspicion bunu dinler.
> - **Kırık / çekilmiş sandalye:** `LoseSeat` başka koltuğa, yoksa bara geçirir. Sandalyesi olmayan koltuğa oturma pozu verilmez.
> - **Anlar:** `CustomerMoment` (makine çıktı, şaşırdı, yalnız kaldı, inkar etti, yakalandı…) için balon cümleleri `CustomerFlowConfig` > `_momentLines`.
> - **Hile suçlaması:** `CheatAccused` dinlenir. Masum kırılıp çıkar (`Accused`) ve aynı masadakiler −10 mutluluk; yakalanan kalkıp gider (`CaughtCheating`).
> - Kurulum: `MrWashee/Kurulum/Müşteri Alışkanlıkları` (metinler, sayılar, oturma yerleri).

## Nasıl denenir

**Deneme günü (öneri, yalnızca Editor):** Gün başlatan bir sistem henüz sahnede yok. `CustomerFlowConfig > Start Test Day In Editor` açıkken director, mekan hazır olduktan `testDayDelaySeconds` (2 sn) sonra `DayStarted(testDay)` yayınlar. Build'de bu yol kapalı (`Bind` ile gün gelir).

1. Ana menüde "Mekanı gez" ya da `Venue` sahnesinde Play. Console: `[CustomerDirector] 1. gün: N müşteri planlandı`.
2. Müşteriler sokaktan kapıdan girer (mavi: çamaşır, turuncu: eski müşteri), tezgah önünde sıraya girer, 3 sn sonra kendiliğinden geçer: mavi sağ duvardaki makine önüne, turuncu perdeden gazino masasına. Süresi dolunca kapıdan çıkar.
3. Hızlandırmak için `Test Time Scale` (yalnızca müşteri mantığı) ya da deneme sırasında `Time.timeScale`.
4. İki oyuncu: Multiplayer Play Mode ile (Networking README). Müşteriler yalnızca host'ta yürür; istemci `NetworkTransform` ile görür.

Makineler (#26): `CustomerDirector.UseMachines(ILaundryMachines)` bağlanınca (oturum bağlayıcısı yapar) `CustomerFlow.MachineAvailable` bozuk ya da tamirdeki makinenin yerini vermez; çalışan boş makine yoksa çamaşır müşterisi sırada bekler (sabrı azalır). Makine yeri 4 (`CustomerFlowConfig._machineSlots`); henüz kurulmamış makinenin yeri (yeni makine geliştirmesi alınmadan 4. yer, #126) verilmez.

## Henüz yapılmayanlar (başka görevler)

- Konuşma/şifre ve çamaşırhanecinin yönlendirmesi: Entry (#12), `ICustomerDesk` ile.
- Ücret, masa geliri, bahşiş: Economy / Tables (olayları dinler).
- Israrcı, hileci, sivil polis, sepetli, çete: ayrı tipler ve görevler (yeni `CustomerTypeDefinition` + kendi davranışları).
- Masa doluluğunun Tables ile karşılaştırılması.

## Obur misafir (öneri, #159)

- Kurulum: `Editor/GluttonSetup.cs`, menü `MrWashee/Kurulum/Obur Misafir`. Tipi, geliş planını, cümleleri, masa payını ve bar iştahını kurar; var olan sayıların üstüne yazmaz.
- `CustomerTypeDefinition` yeni alanları: `_lookId` (sabit görünüş), `_tableMoodLossPer10s` (masada aç kaldıkça düşen keyif; 0'da `Impatient` ile kalkar), `_tableLineKeys` ve süreleri (masada söylediği cümleler).
- Kural: [docs/11](../../../../docs/11-npc.md#müşteri-tipleri), sayılar: [docs/10](../../../../docs/10-denge.md).

## Görünüş (Characters)

`CustomerAgent` görünüşü `SyncVar` ile herkese gönderir (`SetLook`). Tipin `_lookId`'si varsa o, sivil polis ise kılığının id'si, değilse müşteri numarasına göre sıradan bir görünüş. Kıyafet rengi de numaraya göredir (`CharacterSet` > `_everydayTints`): tipin rengi kimin şifreli olduğunu ele vermesin (öneri, #159). Polis kılığının rengi değişmedi. Eski greybox parçaları görünmez ama fizik ve poz için durur.

Akış kurulurken polis repliği (`CopVisits.SpeakAs`) ve yeni müşterinin dekor bonusu (`UseMoodBonus`) makine bağlantısından bağımsız bağlanır.

`PropBroken` ile masa veya oturduğu sandalye kırıldığında müşteri ayağa kalkar. Bu görünüş değişikliği masa gelirini ya da çıkış nedenini değiştirmez. Gün başında tamirle sıfırlanır.

Müşteri masaya oturunca host, yakındaki en yakın boş sandalyeyi (`ISeatFurniture`, Props > `Chair`) altına çeker; yürürken itilen sandalye yüzünden havada oturmaz (#159).

## Masada oyun (görünüş)

Koltuğuna varan eski müşteri (`AtDestination`, hedef `Seat`) host'ta `CustomerAgent.SetSeated(true, masa, koltuk)` alır: masaya döner, `SyncVar` ile herkeste oturur ve oynar (`CustomerSeatPose`). Kalkınca (çıkış, kavga) ayağa kalkar; vurulunca önce kalkar, sonra ragdoll olur.

Oturan müşteri sandalyesiyle masanın kendi yanındaki kenarına sokulur; herkes kenardan aynı uzaklıkta oturur (`CustomerAgent._sitGap`, `_tableHalfSize`, host). Kart turu her makinede ayrı hesaplanır: **parayı, kazananı ya da şüpheyi etkilemez**, gerçek sonuç `Tables` sistemindedir.

> **Öneri:** Kart, fiş ve oburun tabağı modeldir (`Venue/Editor/DeviceSetup` bağlar); altına konan tabure, sandalye yoksa çıkan greybox kutudur. Koltuklar masa merkezinden 1,3 m (`CustomerFlowConfig`), sahnedeki tabureler ise 0,85 m'de; bu yüzden müşteri kendi greybox taburesine oturur.

## Alarm: arkaya bakan polis ve tepkiler (öneri, #164)

- `Logic/InspectionTour.cs`: polisin turu (tezgahta sorma, bekleme, duraklar, çıkış). Durakları `IInspectionSite` verir (`Alarm` uygular), `CustomerDirector.UseInspection` bağlar.
- `Logic/PanicMoves.cs`: masadakilerin duruşları (donan, masanın altına giren, tişört katlayan). Hangisi olacağı müşteri numarasından çıkar, `CustomerAgent` ağdan yayınlar.
- `CustomerFlow.CasinoPaused`: alarm sürerken masada geçen süre sayılmaz. `LowerCasinoMood`: boşuna basılan zilin bedeli.
