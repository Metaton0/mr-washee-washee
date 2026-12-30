# Props (Kırılabilir eşyalar)

Fırlayan beden, fırlatılan eşya ya da oyuncunun yumruğu ve sopası çarptığı şeyi kırar, etraf dağılır. Kırılanlar gün sonunda tamir bedeli olarak çıkar.

- Assembly: `MrWashee.Props`
- Tasarım: [docs/13](../../../../docs/13-kavga-fizik.md#kırılabilir-eşyalar)
- Görev: #35

## Akış

1. **Çarpma algılama.** Bir eşya bir şeye çarptığında çarpma hızına bakılır.
   - Fiziği host simüle ediyorsa (eşya kimsenin elinde değilse) host doğrudan sayar.
   - Eşyayı bir istemci fırlattıysa fizik o istemcide simüle edilir (Player, `GrabbableBody`). O istemci çarpma hızını host'a bildirir (`ServerRpc`). Host bildirimi yalnızca şu durumda kabul eder: bildiren bağlantı çarpan cismin (ya da eşyanın kendisinin) sahibi ve cisim host'un gördüğü konumda eşyaya en çok `maxReportDistance` (3 m) uzakta. Kabul edilen hız `maxReportedImpactSpeed` (20 m/sn) ile sınırlanır (`ImpactReportRules`).
   - Oyuncu vurduysa hızı `Combat` verir (`IHittable.ServerHit`, sayılar `CombatConfig`'te).
2. **Kırılma kararı (host).** Kararı `PropDamage` verir:
   - Hız `minImpactSpeed`'in üstündeyse sert vuruş sayılır.
   - `hitsToBreak` kadar sert vuruş birikince eşya kırılır.
   - 0,25 sn içindeki ikinci çarpma (sekme ya da çift bildirim) sayılmaz.
3. **Kırılma (host).**
   - `_broken` SyncVar'ı açılır.
   - Sağlam model ve çarpıştırıcılar kapanır.
   - `PropBroken(id, tür, bedel, yer)` yayınlanır.
4. **Enkaz (her makinede yerel, ağda senkron yok).**
   - Her makine önceden parçalanmış kopyayı açar ve parçaları çarpma yönünde fırlatır (`Shatter`, `ObserversRpc`).
   - Görünüşü seviyeyle değişen eşyada (gazino masası ve sandalyesi: köhne, düzgün, Cozy) o an görünen modelin kırık kopyası açılır (`BreakableProp.Variants`, `ChooseDebris`). Böylece köhne plastik masadan Cozy masanın parçaları düşmez.
   - Parçalar 6 sn sonra küçülüp kaybolur.
   - Aynı anda en fazla 40 parça olur; yenisi gelince en eskisi silinir (`DebrisQueue`).
   - Sonradan katılan oyuncu enkazı görmez, kırık eşyayı kırık görür.
5. **Tamir hesabı (host).**
   - `RepairBill` o gün kırılanların bedelini türe göre toplar.
   - Gün sonunda `RepairBillReady(gün, toplam, adet)` yayınlanır; Economy'deki `RepairPayment` bunu kasadan düşer, hesap ekranındaki "Tamir" satırı bundan gelir.
   - Yeni gün başında hesap sıfırlanır. `PropsController` bütün kırık eşyaları tamir edip ilk yerlerine koyar.

## Eşyalar (`Data/Props/`)

| Eşya                | `typeId`       | Kırılma           | Tamir |
| ------------------- | -------------- | ----------------- | ----- |
| Şişe                | `bottle`       | 1 vuruş, ≥ 3 m/sn | 5 ₺   |
| Sandalye            | `chair`        | 2 vuruş, ≥ 4 m/sn | 30 ₺  |
| Ahşap gazino masası | `casino_table` | 1 vuruş, ≥ 7 m/sn | 120 ₺ |
| Vitrin camı         | `shop_window`  | 1 vuruş, ≥ 5 m/sn | 150 ₺ |

Vuruş sayıları ve tamir bedelleri docs/13'ten alındı. Hız eşikleri ise öneridir (aşağıya bakın).

Yeni eşya eklemek için kod gerekmez:

1. `Create > MrWashee > Props > Breakable Prop` ile yeni bir tanım oluştur.
2. Bir prefab hazırla. Kökte şunlar olur: `NetworkObject`, `Rigidbody` (sabit eşyada kinematik), `BreakableProp`. Altında `Intact` bulunur (görünüm ve çarpıştırıcılar).
3. Parçalanmış kopyayı hazırla: her parçada `Rigidbody` olur, `NetworkObject` olmaz.

Şişe ve sandalye tutulup fırlatılabilir (Player'ın `GrabbableBody` + `NetworkTransform` düzeni). Masa ve cam yerinde durur.

## Mekana yerleşim (kurulum scripti)

`Editor/VenuePropsSetup.cs`, menü `MrWashee/Kurulum/Props (mekan eşyaları)` (ya da `-executeMethod MrWashee.Props.Editor.VenuePropsSetup.Run`). Tekrar çalıştırılabilir; `Venue.unity`'de `VenueProps` altına kurar:

- Her `TableSlot_N`'e kırılabilir masa (NavMesh engeli; müşteriler etrafından yürür) ve koltuk yerlerine (`CustomerFlowConfig` koltuk yerleri) masaya dönük 4 sandalye. Masada koltuk başına bir fiş yığını (`Prefabs/Decor/ChipStack.prefab`, Ø 4 cm) ve ortada bir deste (`Prefabs/Decor/CardDeck.prefab`, 6,4 × 8,9 cm); ikisi de ayrı prefab, script yoksa üretir; süs, masa kırılınca kaybolur. `BackRoom.prefab`'taki eski kutu masalar kapatılır.
- Barın rafı önüne raf tahtası ve 6 kırılabilir şişe.
- Çamaşırhane ön duvarlarına 2 × 1,5 m kırılabilir vitrin; `Laundromat.prefab`'taki düz ön duvarlar pencere boşluklu parçalara bölünür.

Müşteri gerçek sandalyeye oturunca greybox tabure çıkmaz (Customers `CustomerSeatPose`).

### Seviye enkazı

`Editor/TierDebrisSetup.cs`, menü `MrWashee/Kurulum/Props (seviye enkazı)` (ya da `-executeMethod MrWashee.Props.Editor.TierDebrisSetup.Run`). Tekrar çalıştırılabilir. Sıra: Props (mekan eşyaları), Venue seviyeleri (`VenueTierSetup`), sonra bu.

- Kırık modeller Blender'da oyundaki pişmiş modelin kendisinden kesilir (aynı UV, aynı `Kit_B_*` malzemesi; masa ya da sandalye modeli değişince yeniden çalıştır): `Venue/Art/Kit/~Source/kit_fracture.py` → `Venue/Art/Kit/Models/Fractured/*_Fractured.fbx` (LFS).
- Script parçalara kit malzemelerini bağlar, `Prefabs/Fractured/Tier/*_Fractured.prefab` kurar (parça başına kutu çarpıştırıcı ve `Rigidbody`, kütle hacme göre), `Venue.unity`'deki 15 masa ve sandalyeye seviye başına bir kırık kopya yazar.
- Testler: `Tests/TierDebrisTests.cs`.
- Gözle kontrol: `MrWashee/Kurulum/Props (seviye enkazı önizleme)` her modelin sağlam ve dağıtılmış halini PNG olarak yazar.

> **Öneri:** Vitrin her ön duvarın ortasında, yerden 50 cm yukarıda. Şişeler barın arka rafında. 3. masa geliştirme alınmadan da görünür (masa sayısı Tables'ta).

`PropsController` `Venue.unity`'de durur (`MrWashee/Kurulum/Props (kırılma hesabı)`); o olmadan kırılan eşya ne tamir olur ne para keser. `PropSizeTests.VenueScene_CountsBrokenProps` bunu denetler.

## Öneriler (tasarımda yok, onay bekliyor)

> **Öneri:** Hız eşikleri: şişe 3, sandalye 4, cam 5, masa 7 m/sn. Fırlatma hızı 17 m/sn olduğu için fırlatılan sandalye şişeyi ve camı kırar. Masa ancak çok sert çarpmayla kırılır (fırlayan beden). Kütle hesaba katılmıyor, yalnızca hıza bakılıyor.

> **Öneri:** Çarpmayı eşyayı simüle eden makine görür; fırlatan istemci host'a bildirir. Host sahiplik ve mesafe (3 m) doğrular, hızı sınırlar, bağlantı başına bütçe uygular (1 sn'de en çok 6 bildirim, `ImpactReportBudget`). **Kalan risk:** host temasın gerçekten olduğunu doğrulamaz (fırlatılan cismin fiziği istemcide). Değiştirilmiş bir istemci, sahibi olduğu cismin 3 m yakınındaki eşyayı temassız kırdırabilir; co-op'ta kabul edildi (docs/13 "cömert tolerans").

> **Öneri:** Enkaz kozmetiktir: parçalar eşya kırmaz. Tamirde eşya bir istemcide simüle ediliyorsa sahiplik host'a geri alınır, konum güncellemesi tamiri ezmez.

> **Öneri:** Kırık eşyalar yeni gün başında tamir edilir ve ilk yerlerine döner. Gün içinde kırık kalırlar: çarpıştırıcıları kapalıdır, tutulamazlar.

> **Öneri:** Tamir parasının kirli mi temiz mi düşüleceği docs/13 ve docs/10'da açık bırakılmış. Props yalnızca toplamı yayınlar; parayı düşmek Economy'nin işi.

## Dosyalar

| Dosya                                                    | Ne işe yarar                                                                                                                        |
| -------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------- |
| `PropDamageRules.cs`, `PropDamage.cs`                    | Kırılma kuralı ve tek eşyanın hasarı (düz C#).                                                                                      |
| `RepairBill.cs`                                          | Günün tamir hesabı (düz C#, host).                                                                                                  |
| `ImpactReportRules.cs`, `ImpactReportBudget.cs` | İstemcinin çarpma bildirimini kabul kuralı ve bağlantı başına bütçe (düz C#). |
| `DebrisQueue.cs`                                         | Enkaz sınırı (düz C#).                                                                                                              |
| `Data/BreakablePropDefinition.cs` + `Data/Props/*.asset` | Eşya türleri.                                                                                                                       |
| `Data/PropsConfig.cs` + `.asset`                         | Enkaz ömrü (6 sn), en fazla parça (40), saçılma hızı, bildirilen en yüksek hız.                                                     |
| `Runtime/BreakableProp.cs`                               | Eşya prefab'ının davranışı: çarpma, kırılma, enkaz, tamir.                                                                          |
| `Runtime/DebrisField.cs`, `Runtime/DebrisPiece.cs`       | Yerel enkaz.                                                                                                                        |
| `Runtime/PropsController.cs`                             | Olay yolu bağlayıcısı (`Bind(bus, isHost)`): `PropBroken`, `RepairBill`, yeni günde tamir.                                          |
| `Prefabs/*.prefab`, `Prefabs/Fractured/*.prefab`         | Greybox eşyalar ve parçalanmış kopyaları. FishNet ağ prefab'larını `DefaultPrefabObjects`'e ekledi.                                 |
| `Testing/PropsSandbox.unity`                             | Deneme sahnesi. Player'ın `PlayerSandbox` sahnesinin kopyasıdır; eşyalar ve bir `PropsController` eklendi. Oyunun parçası değildir. |

## Olaylar (`Shared/Events/PropEvents.cs`)

Bu olayları yalnızca host yayınlar:

- `PropBroken(propId, typeId, repairCost, position)`
- `RepairBillReady(dayNumber, total, brokenCount)`

Dinlediği olaylar: `DayStarted` (hesabı sıfırlar, tamir eder), `DayEnded` (hesabı yayınlar).

## Nasıl denenir

1. `Testing/PropsSandbox.unity` sahnesini aç ve Play'e bas. Host açılır, oyuncu ve eşyalar doğar.
2. Sandalyeyi **E** ile tut, şişeye ya da cama sol tıkla fırlat.
3. İki oyunculu denemek için Multiplayer Play Mode kullan (Player README).

Doğrulama (host, Play Mode, 2026-12-16):

- Sandalye 12 m/sn ile fırlatıldı. Şişeyi ve camı kırdı; iki sert çarpmayla kendisi de kırıldı.
- Hesap: 5 + 150 + 30 = 185 ₺.
- 17 enkaz parçası çıktı ve 6 sn sonra kayboldu.
- `DayStarted` gelince hepsi tamir edilip ilk yerlerine döndü.

## Henüz yapılmayanlar (başka görevler)

- **Perde:** "Yırtılır" (40 ₺) durumu Venue'deki perdeye bağlı; bu görevde yok.
- **Saçılan eşyalar:** Kağıt, kart, fiş, çamaşır (kırılmaz, saçılır) bu görevde yok.
- **Fırlayan beden:** Ragdoll NPC'nin (Combat, #16) çarpması aynı yoldan sayılır. Ragdoll host'ta simüle edildiği için host doğrudan görür.

## Kıranı bilinen kırılma (#140)

Gün sonu gazetesi (docs/27) için kırılmanın sorumlusu bulunursa `PropBroken`'a ek olarak `PropBrokenBy(PropId, Player, RepairCost)` yayınlanır. Sorumlu: çarpan cismin (`IPlayerAttributable`: fırlatılan eşya, savrulan NPC) son tutan/fırlatan/vuran oyuncusu; yoksa eşyanın kendisininki; istemci bildirdiyse bildiren. Pencere `PropsConfig.AttributionWindowSeconds` (4 sn). NPC'nin tek başına kırdığı eşya kimseye yazılmaz.

## Sandalye (#159)

`Runtime/Chair.cs` (`ISeatFurniture`, Shared): host, oturan müşterinin altına en yakın boş sandalyeyi çeker. Yanından geçen NPC sandalyeyi iter ama devirmez; vurulan ve fırlatılan devrilir (#191). Kurulum: `MrWashee/Kurulum/Sandalye`.
