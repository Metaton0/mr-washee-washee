# Shared

Tüm sistemlerin kullandığı ortak arayüzler, olaylar ve yardımcılar. Assembly: `MrWashee.Shared`.

## Kurallar

- Burada var olan bir arayüz ya da olayı değiştirme/silme; yalnızca ekleme yap ([AGENTS.md](../../../AGENTS.md)).
- Yeni olay/arayüz ayrı, küçük bir PR'dır.
- Mantık düz C# sınıfında durur, `MonoBehaviour`'a bağımlı olmaz.

## İçerik

| Dosya                                | Ne işe yarar                                                           |
| ------------------------------------ | ---------------------------------------------------------------------- |
| `MrWashee.Shared.asmdef`             | Ortak assembly (`MrWashee.Shared`). Tüm sistemler buna referans verir. |
| `SharedAssembly.cs`                  | Assembly'nin var olduğunu doğrulayan işaretçi sınıf.                   |
| `Tests/MrWashee.Shared.Tests.asmdef` | EditMode test assembly'si.                                             |
| `Tests/SharedAssemblyTests.cs`       | Assembly iskeletinin EditMode testi.                                   |
| `Events/IGameEvent.cs`               | Olayların işaretçi arayüzü.                                            |
| `Events/EventBus.cs`                 | Tip güvenli olay yayınla/dinle mekanizması.                            |
| `Random/RunSeed.cs`                  | Oyun tohumu ve sistemlere alt-tohumlu `System.Random` veren servis.    |
| `Tests/EventBusTests.cs`             | `EventBus` EditMode testleri.                                          |
| `Tests/RunSeedTests.cs`              | `RunSeed` EditMode testleri.                                           |
| `Interaction/IHittable.cs`           | Yumrukla ya da eldeki eşyayla vurulabilen nesne (docs/13). Vuranı `Combat` bulur, hasara nesne (`Props`) karar verir. |
| `Players/PlayerId.cs`                | Oturum içi oyuncu kimliği (değeri `Networking` verir).                 |
| `Players/HandItems.cs`               | Oyuncunun elinde görünen küçük eşya, bu makinede (yalnızca görünüş).   |
| `Players/HandWork.cs`                | Oyuncunun elinde aletle yaptığı iş (alet, çalıştığı nokta), bu makinede (yalnızca görünüş, #218). |
| `Players/ISessionDirectory.cs`      | Host: FishNet bağlantı numarası → `PlayerId` (uygulama `Networking`).  |
| `Players/ISessionDirectoryProvider.cs` | Rehberi veren sahne nesnesi (`LobbyController`) ve `SessionDirectoryLookup` (bul; bilinmeyen bağlantıda bağlantı numarasına düş). Player ve Roles kullanır. Test: `Tests/SessionDirectoryLookupTests.cs`. |
| `Events/NetworkEvents.cs`            | `PlayerJoined`, `PlayerLeft`, `HostDisconnected` olayları.             |
| `Saving/ISaveBlobSource.cs`          | Host: `Save`'in `Networking`'e verdiği son kayıt baytları.             |
| `Saving/ISaveBlobStore.cs`           | İstemci: ağdan gelen kaydı saklayan arayüz (`Save` uygular).           |
| `Saving/ISaveable.cs`                | Kayda katılan sistem: `SaveKey`, `Capture()`, `Restore(JToken)` (docs/19). |
| `Tests/SaveableTests.cs`             | `ISaveable` gidiş-dönüş, bilinmeyen/eksik alan EditMode testleri.      |
| `Tests/NetworkEventsTests.cs`        | Ağ olayları ve `PlayerId` EditMode testleri.                           |
| `Economy/MoneyKind.cs`               | Para türü: `Clean` (temiz) ve `Dirty` (kirli). Sayıları sabit.         |
| `Economy/ISupplies.cs` | Depodaki sarf malzemesi (Orders uygular; Bar, Machines, Tables harcar) ve sabit id'leri (`SupplyIds`). |
| `Events/EconomyEvents.cs`            | `MoneyChanged`: bakiye değişti (tür, fark, kalem kimliği, yeni bakiyeler). |
| `Tests/EconomyEventsTests.cs`        | `MoneyChanged` ve `MoneyKind` EditMode testleri.                       |
| `Events/OrderEvents.cs`              | Gün içi sipariş (#142, Orders): `OrderPlaced`, `OrderDelivered`, `OrderStolen`, `OrderRecovered`, `OrderLost`, `OrderOpened`. |
| `Events/BuildEvents.cs`              | Gün sonu build modu (#143, Upgrades): `BuildModeChanged`, `RoomOpened` (oda id'si, ör. `room.casino_ext`), `BuildItemChanged` (yerleşti / taşındı / satıldı). `SuspicionIncidentKind.Renovation` duvar yıkmanın şüphesidir. |
| `Events/DayEvents.cs`                | `DayStarted`, `DayEnded`, `DayEventTriggered`: gün döngüsü olayları. `DayEndAsked`: istemci günü bitirmek istiyor (#176).   |
| `Tests/DayEventsTests.cs`            | Gün olayları EditMode testleri.                                        |
| `Roles/RoleId.cs`                    | `RoleId` (5 rol, sabit sayılar) ve `RoleIds` (sabit metin id'leri). Bkz. Roles README. |
| `Roles/IRoleService.cs`              | Kim hangi rolde; barmenin boş role vekilliği (`CanActAs`).            |
| `Events/RoleEvents.cs`               | `RoleChanged`: oyuncunun rolü değişti (yalnızca host yayınlar).       |
| `Tests/RoleIdsTests.cs`              | Rol kimlikleri ve `RoleChanged` EditMode testleri.                     |
| `Interaction/LocalInteractables.cs`  | Ağda olmayan, yalnızca bu makinede görünen hedefler (yayalar) için kaynak listesi: `ILocalInteractionSource`. |
| `Interaction/ITimedChoices.cs`        | Süresi olan seçenekler: süre oyuncuya göre değişebilir, dolunca host'a haber gider ve tur baştan başlar. |
| `Interaction/NpcMoments.cs`           | NPC'nin etrafında kısa süre kendiliğinden beliren seçenek ("Yakala!", "İçki istiyor"); yalnızca görünüş, UI çizer. |
| `Players/LocalPlayerInfo.cs`          | Bu makinedeki oyuncunun numarası ve sahnedeki rol servisi (yalnızca görünüş için). |
| `Interaction/IInteractable.cs`       | Bakılıp E ile kullanılan nesne: `PromptKey`, `CanInteract`, `Interact` (yalnızca host). Bkz. Player README. |
| `Events/BarEvents.cs`                | `DrinkServed` (Bar → Customers: mutluluk ve oynama süresi), `TipLeft`. #21. |
| `Interaction/IHeldPrompt.cs`         | Eldeki eşya, E'nin ne yapacağını ekrana söyler (para çuvalı). |
| `Events/MoneySackEvents.cs`         | `MoneySackSeen { SackId, CopId }`: polis çuvalı gördü. Yayıncı `Laundering`. |
| `Machines/ILaunderingMachines.cs`   | Aklama yükü alabilen makineler (`Machines` uygular) ve makinedeki aklama eylemi `ILaunderAction` (`Laundering` uygular). #20. |
| `Machines/IKnockableMachines.cs`   | Devrilebilen makineler: `TryKnockOver` (`Machines` uygular, `Gang` kavgada çağırır). #132. |
| `Events/LaunderingEvents.cs`         | `LaunderLoadStarted`, `MoneyLaundered`, `CashOutQueueChanged` (yayıncı `Laundering`). `MachineEvents.cs`'e `LaunderLoadFinished` eklendi. |
| `Tests/InteractableTests.cs`         | `IInteractable` EditMode testleri.                                     |
| `Events/DayReportEvents.cs`          | `DayReportConfirmed`: gün sonu hesap ekranı onaylandı (#10).           |
| `Customers/CustomerDestination.cs`   | `CustomerDestination` (makine / gazino / dışarı) ve `CustomerLeaveReason` (sayılar sabit). |
| `Events/DebtEvents.cs`               | Büyük mafyanın vadesi (#144, Economy): `DebtStatusChanged` (defter satırı), `DebtAnnounced`, `DebtSettled`, `MafiaPenaltyStarted` / `MafiaPenaltyEnded` (`MafiaPenaltyKind`: oda kilidi, makineye el koyma), `MafiaTookOver` (oyun biter). |
| `Events/RandomEventIds.cs`, `Events/PowerEvents.cs` | Rastgele gün olaylarının id'leri (docs/30) ve `PowerChanged`: elektrik gitti / geldi (yayıncı `Venue`, #191). |
| `Events/CatEvents.cs`                | Mekan kedisi (#145, Venue): `CatPetted` (kim sevdi), `CatKnockedItem` (hangi raf, kaç eşya itildi). |
| `Customers/INavigationRebuild.cs`    | Müşteri yürüme yüzeyini (NavMesh) yeniden kurar. `Customers` (`CustomerDirector`) uygular; Upgrades build modu oda açılınca ve yerleşim değişince çağırır (#143). |
| `Customers/ICustomerDesk.cs`         | Tezgah: bekleyen müşteri, `Route`, `ExternalRouting`. `Customers` uygular, kapı (#12) kullanır. |
| `Customers/ICustomerRoom.cs`         | Yollanacak yerde (makine, koltuk) boş yer var mı (#191). `Customers` uygular, kapı kullanır. |
| `Customers/ICustomerSpeakAs.cs`      | Tezgahta başka bir tipin cümlesini söyleyen müşteri (şifreyi bilen polis → `regular`, #131). `Customers` uygular, kapı kullanır. |
| `Customers/CustomerTypeIds.cs`      | Müşteri türlerinin sabit metin id'leri (`laundry`, `regular`, `persistent`, `cop`). |
| `Events/CustomerEvents.cs`           | `CustomerArrived`, `CustomerRouted`, `CustomerLeft` (#11). Test: `Tests/CustomerEventsTests.cs`. |
| `Localization/`                      | Yerelleştirme: `Loc.Get`, dil seçimi, tablolar, font. Bkz. `Localization/README.md`. |
| `Tests/LocalizationTests.cs`         | Dil seçimi, anahtar biçimi ve Türkçe kültür EditMode testleri.         |

## Ağ olayları ve kayıt taşıma (#4)

`Networking` bu olayları yayınlar, diğer sistemler dinler ([docs/16](../../../docs/16-baglanti-kopmasi.md)):

| Olay               | Ne zaman                                                          | Taşıdığı veri |
| ------------------ | ----------------------------------------------------------------- | ------------- |
| `PlayerJoined`     | Oyuncu katıldı ya da düştükten sonra yeniden katıldı              | `PlayerId`    |
| `PlayerLeft`       | Host olmayan oyuncu ayrıldı/düştü; oyun sürer, rolü boş kalır     | `PlayerId`    |
| `HostDisconnected` | İstemcide host bağlantısı koptu; oturum biter, ana menüye dönülür | yok           |

- `ISaveBlobSource` (host tarafı) ve `ISaveBlobStore` (istemci tarafı): `Networking` kaydı yalnızca bayt dizisi olarak taşır, formatı `Save` bilir. Kayda yalnızca host yazar. `Save` bu arayüzleri #25'te uygular.
- > **Öneri:** İki arayüzün biçimi (tek `byte[]`) docs/16 "Ajanlar için kurallar"dan türetildi; `Save` görevinde (#25) değişmesi gerekirse o görevde güncellenir.

## Ekonomi olayı (#8)

`Economy` yayınlar, diğer sistemler (gün sonu ekranı, UI) dinler:

| Olay           | Ne zaman                                   | Taşıdığı veri                                              |
| -------------- | ------------------------------------------ | ---------------------------------------------------------- |
| `MoneyChanged` | Kasadaki temiz ya da kirli bakiye değişti  | `MoneyKind`, `Delta` (gelir +, gider −), `Category`, iki yeni bakiye |

- Tutarlar tam sayı ₺'dir. > **Öneri:** Yarım tutarlar (ör. %50 bonus) `Economy`/`Tables` tarafında yuvarlanır; kural #14'te netleşir.
- `Category` gün sonu hesabının kalem kimliğidir (sabit metin id, kayıtta bu durur); kimlik listesi `Economy` README'sindedir.

## Gün olayları (#9)

`DayCycle` (yalnızca host) yayınlar; hesap ekranı, müşteri/hileci/çete sistemleri dinler:

| Olay                | Ne zaman                          | Taşıdığı veri                        |
| ------------------- | --------------------------------- | ------------------------------------ |
| `DayStarted`        | Oyuncular günü başlattı           | `DayNumber` (1'den başlar)           |
| `DayEnded`          | "Günü bitir" host onayıyla bitti  | `DayNumber`                          |
| `DayEventTriggered` | Güne özel olay zamanı geldi       | `DayNumber`, `EventId`               |

- > **Öneri:** `EventId` sabit metin id'dir (ör. `cheater_arrives`). `DayCycle` anlamını bilmez; kimlik listesi ilgili sistemlerin görevlerinde netleşir.

`DayReportConfirmed` (`DayNumber`, biten gün): gün sonu hesap ekranında host "Devam"a bastı. Yayıncı `UI` (yalnızca host); `Save` gün sonu kaydını bununla alır (docs/16).

## Müşteri olayları ve tezgah (#11)

`Customers` (yalnızca host) yayınlar; ekonomi, şüphe, kapı ve masa sistemleri dinler:

| Olay              | Ne zaman                                  | Taşıdığı veri |
| ----------------- | ----------------------------------------- | ------------- |
| `CustomerArrived` | Müşteri kapıdan girdi                      | `CustomerId`, `TypeId` |
| `CustomerRouted`  | Tezgahta yönlendirildi                     | `CustomerId`, `TypeId`, `Destination`, `SelfService` (kapı kendi işledi), `SlotIndex` (ayrılan makine/koltuk sırası; yoksa `NoSlot` = -1) |
| `CustomerLeft`    | Mekandan çıkmaya başladı                   | `CustomerId`, `TypeId`, `Reason`, `Mood` |

- `TypeId` sabit metin id'dir (`laundry`, `regular`…, Customers README).
- `ICustomerDesk`: kapı sistemi (#12) sıranın başındaki müşteriyi `TryGetWaitingCustomer` ile görür, `Route` ile yönlendirir ve `ExternalRouting = true` yapar.
- > **Öneri:** Yanlış yere yönlendirilen müşteri çıkar (`Misrouted`); şüphe/gelir bedelini ilgili sistem bu olaylardan hesaplar.

`BasketCarrierArrived` (`DayNumber`): sepetli NPC tezgaha vardı. Yayıncı `Customers` (host), dinleyen `Baskets` (tezgaha sepet koyar). Olay `Shared/Events/BasketEvents.cs`'te.

## Kavga olayları (#16)

`Combat` (yalnızca host) yayınlar; `Suspicion` dinler, şüpheyi kavga sistemi değiştirmez (docs/13):

Olaylar `SuspicionEvents.cs`'te (#18): `BrawlHappened(BrawlScale, LocationId)` her vuruşta `Small` ile, `ThrownOut(NpcId)` kapıdan atılınca.
`CombatEvents.cs` yalnızca yardımcıları tutar: `BrawlArea` + `BrawlAreas.ToLocationId` (`laundromat` / `casino` / `street`)
ve `BrawlAreas.NpcKey(typeId, id)` (ör. `gang_5`, `persistent_12`).

- `CustomerLeaveReason`'a eklendi: `ThrownOut` (5), `Assaulted` (6, dövülen sıradan müşteri kalkınca küsüp çıkar).

## Çete olayları (#17)

`Gang` (yalnızca host) yayınlar; UI, Suspicion, Save, Player dinler (`Events/GangEvents.cs`, test `Tests/GangEventsTests.cs`):

| Olay                | Ne zaman                                         | Taşıdığı veri |
| ------------------- | ------------------------------------------------ | ------------- |
| `GangArrived`       | Çete geldi, lider tezgahta haraç istiyor          | `EncounterId`, `MemberCount`, `Demand`, `DecisionSeconds` |
| `GangFightStarted`  | Haraç reddedildi (ya da süre doldu), kavga başladı | `EncounterId`, `MemberCount`, `TimeLimitSeconds` |
| `GangResolved`      | Karşılaşma bitti                                  | `EncounterId`, `Outcome` (`GangOutcome`: `Paid` 0, `FightWon` 1, `FightLost` 2), `AmountTaken` |
| `PlayerKnockedDown` | Çeteci bir oyuncuyu yere düşürdü (ölüm yok)       | `Player`, `Seconds` |
| `PlayerGotUp`       | Yere düşen oyuncu kalktı                          | `Player` |

- `Npc/INpcIdentity.cs`: müşteri olmayan NPC'nin (çeteci) `NpcId` + `TypeId`'si. `Combat` `CustomerAgent`'ı olmayan bedende bunu okur.
- `PlayerKnockedDown`/`PlayerGotUp`: oyuncunun yerde kalma süresini `Gang` sayar; bedeni yere yatırmak ve girdiyi kapatmak `Player`/`Combat`'ın işi.

## Kapı olayı (#12)

`Entry` (yalnızca host) yayınlar:

| Olay            | Ne zaman                                           | Taşıdığı veri |
| --------------- | -------------------------------------------------- | ------------- |
| `CustomerSpoke` | Tezgaha varan müşteri cümlesini söyledi            | `CustomerId`, `TypeId`, `LineKey`, `WordKey` (şifre ya da yanlış kelime; yoksa boş), `SaysPassword` |

- Cümle ve kelime `Customers` tablosunda metin anahtarıdır; ekranda her oyuncu kendi dilinde görür.
- Yönlendirmenin kendisi yine `CustomerRouted` (Customers) olarak gelir.

## Polis olayları (#19)

`Suspicion` (yalnızca host) yayınlar (`Events/PoliceEvents.cs`):

| Olay               | Ne zaman                                         | Taşıdığı veri |
| ------------------ | ------------------------------------------------ | ------------- |
| `PoliceBribeDue`   | Gün sonu: ertesi günün rüşveti (hesap ekranı gösterir) | `DayNumber` (rüşvet günü), `Amount` (0 = yok) |
| `PoliceBribePaid`  | Gün başı: rüşvet kasadan alındı                  | `DayNumber`, `Amount` |
| `VenueRaided`      | Gün başı: rüşvet ödenemedi, baskın (kaybetme)    | `DayNumber`, `Bribe`, `Available` |
| `CopVisitsPlanned` | Gün başı: günün sivil polisleri                  | `DayNumber`, `Visits` (`CopVisit`: `DisguiseId`, `SignIds`, `KnowsPassword`, `Scripted`) |

- Kılık ve işaret id'leri sabit metindir (Suspicion README). Polisleri müşteri olarak doğurmak `Customers`'ın işi.

## Hile olayları (#15)

`Tables` (yalnızca host) yayınlar (`Events/CheatEvents.cs`):

| Olay                      | Ne zaman                                   | Taşıdığı veri |
| ------------------------- | ------------------------------------------ | ------------- |
| `CheaterSignChanged`      | Hileci işaretini gösterdi / bitirdi        | `CustomerId`, `MethodId`, `TableIndex`, `Active` |
| `CheatAccused`            | Biri masadaki müşteriyi suçladı            | `CustomerId`, `TableIndex`, `Accuser`, `Result` (`CheatAccusationResult`), `MethodId` |
| `CheaterCaught`           | Hileci yakalandı                           | `CustomerId`, `MethodId`, `TableIndex`, `CaughtBy` |
| `UncaughtCheatersCounted` | Gün sonu ceza yazıldı                      | `DayNumber`, `Count`, `Paid` |
| `CheaterMarkChanged`      | Hileci CCTV'den işaretlendi / işaret bitti (#23) | `CustomerId`, `TableIndex`, `Marked` |

- Yöntem id'leri sabit metindir (`sleeve_card`, `marked_cards`, `partner_signal`, `chip_theft`, `under_table_phone`; Tables README).
- `CheatAccusationResult` sayı değerleri kayıt/ağ için sabittir; yeni değer sona eklenir.

## Geliştirmeler (#23)

- `Upgrades/IUpgradeState`: `Owns(id)` + `Changed`. `Upgrades` uygular; `Cctv` monitörü sorar.
- `Upgrades/UpgradeIds`: sabit id'ler (`table_3`, `cctv`, `decor_lamp`, `decor_rug`, `decor_painting`), kayıtta durur.
- `Upgrades/IVenueMoodBonus`: yeni müşterinin baz mutluluk artışı (yerleşmiş dekor, docs/10). `Upgrades` uygular, `Customers` ekler. #134.
- `Events/UpgradeEvents.cs`: `UpgradeShopChanged(DayNumber)` (ekran açıldı/kapandı, 0 = kapalı), `UpgradePurchased(UpgradeId, Price)` (host).

## Kayıt arayüzü (#25)

Her sistem kendi durumunu `ISaveable` ile verir; `Save` sistemi `state.<SaveKey>` altına yazar, içini bilmez ([docs/19](../../../docs/19-kayit.md#ajanlar-için-kurallar)).

- `SaveKey` sabit metin id'dir (`economy`, `suspicion`, `upgrades`…), yayına çıktıktan sonra değişmez.
- `Restore` bilinmeyen alanı yok sayar, eksik alanı varsayılanla doldurur; alt nesne hiç yoksa `null` gelir.
- JSON: `com.unity.nuget.newtonsoft-json` 3.2.2 (`Packages/manifest.json`'da sabit). `Shared` assembly'si `Newtonsoft.Json.dll`'yi otomatik görür; testler `precompiledReferences`'a ekler.

## Gün sonu gazetesi olayları (#140)

Tasarım: docs/27. Olaylar `AwardEvents.cs`'te; var olan olaylara dokunulmadı, kim yaptığını bildiren ek olaylar geldi:

- `PropBrokenBy(PropId, Player, RepairCost)`: kıranı bilinen kırılmada `PropBroken`'a ek (Props yayınlar).
- `NpcKnockedDownBy(NpcKey, Player)`: oyuncu NPC'yi yere serdi (Combat).
- `NpcThrownOutBy(NpcKey, Player)`: `ThrownOut`'a ek; son tutan/fırlatan ya da son vuran (Combat).
- `DayAwardsReady(DayNumber, HeadlineKey, Awards)` ve `AwardResult(AwardId, Player, Value)`: host hesaplar (DayCycle), oturum istemcilere yollar.
- `DayAwardsDismissed(DayNumber)`: host gazeteyi geçti, herkeste kapanır.
- `Players/IPlayerAttributable`: "bu cisim kimin işi" (son tutan/vuran, pencere içinde). `PlayerTouch` (düz C#) son dokunanı ve zamanı tutar. Uygulayanlar: `GrabbableBody`, `CombatBody`.

## Olay sistemi

Sistemler birbirini doğrudan çağırmaz; olay yayınlar ve dinler ([docs/08](../../../docs/08-teknik-mimari.md)).

```csharp
public readonly struct BrawlHappened : IGameEvent { /* yalnızca veri */ }

var subscription = bus.Subscribe<BrawlHappened>(e => /* tepki ver */);
bus.Publish(new BrawlHappened());
subscription.Dispose(); // dinlemeyi bırak
```

- Olay adları geçmiş zamandır (`DayEnded`, `BrawlHappened`) ve küçük `readonly struct`'tır.
- `EventBus` statik değildir; oyun kendi örneğini sistemlere verir (test için de ayrı örnek kullanılır).
- Dinleyiciler kayıt sırasıyla çağrılır. Dağıtım sırasındaki abonelik değişiklikleri o yayını etkilemez.
- Dinleyicideki hata yutulmaz, yayıncıya ulaşır.
- Oyun durumunu (para, şüphe, gün) değiştiren olayları yalnızca host yayınlar. Ağ üzerinden taşıma bu sınıfın işi değildir ([docs/09](../../../docs/09-ag.md)).
- Somut oyun olayları (`DayEnded` vb.) bu görevde eklenmedi; her biri ilgili sistemin görevinde ayrı, küçük bir ekleme olarak gelir.

## RunSeed (tohumlu rastgelelik)

Her oyunun bir tohumu vardır; aynı tohum aynı oyunu üretir ([docs/08](../../../docs/08-teknik-mimari.md)).

```csharp
var seed = RunSeed.CreateNew();            // yeni oyun
var seed = new RunSeed(savedValue);        // kayıttan (docs/19: "seed": <int>)
System.Random random = seed.CreateRandom("Tables"); // sistemin kendi dizisi
```

- Her sistem sabit bir **metin id** ile (`"Tables"`, `"Gang"` gibi; liste sırası ya da GUID değil) kendi alt-tohumunu alır. Sistemler birbirinin dizisini bozmaz.
- Alt-tohum FNV-1a ile hesaplanır. `string.GetHashCode` oturumlar arası değiştiği için kullanılmaz.
- Aynı `systemId` ile her `CreateRandom` çağrısı diziyi baştan başlatır; sistem tek örnek tutup onu tüketmelidir.
- Alt-tohum algoritması `RunSeedTests`'te sabit değerlerle sabitlenmiştir; değiştirmek eski tohumlarla üretilen oyunları bozar.
- Dizinin kendisi `System.Random`'a bağlıdır; Unity/Mono sürümü değişirse aynı tohumun ürettiği dizi değişebilir (bu testlerle sabitlenmedi).

## Testler

Unity > Window > General > Test Runner > EditMode, ya da Unity MCP ile `MrWashee.Shared.Tests` çalıştırılır.
| `Voice/IVoiceService.cs`             | Sesli sohbet: sustur, sağır, bas-konuş, ses seviyesi, oyuncu susturma, kim konuşuyor (uygulama `Voice`, docs/15). |
| `Events/VoiceEvents.cs`              | `VoiceSpeakingChanged`: oyuncu konuşmaya başladı/sustu (her makinede yerel, oyun durumu değil). |
