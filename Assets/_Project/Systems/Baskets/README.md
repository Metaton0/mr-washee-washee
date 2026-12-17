# Baskets (Sepetli NPC'ler)

Bu sistem tezgaha bırakılan sepetleri yönetir: içinden para mı çamaşır mı çıkacağı bu sürprizin konusu.

- Tasarım kaynağı: [docs/04-sistemler.md#sepetli-npcler](../../../../docs/04-sistemler.md#sepetli-npcler)
- Sayılar: [docs/11-npc.md#sepetli-npc](../../../../docs/11-npc.md#sepetli-npc)
- Görev: #22

## Akış (host)

1. Sepetli NPC tezgaha varınca `BasketCarrierArrived` gelir (Customers, gün olayı `basket_carrier`), ya da gün olayı `basket_arrives` doğrudan gelir (`DayEventTriggered`). İkisinde de tezgaha bir sepet bırakılır ve `BasketDelivered` yayınlanır.
2. Sepetin içeriği bırakıldığı anda belirlenir ama gizli kalır. Kaynak, oyunun tohumundan türetilen `Baskets/day<N>` dizisidir.
   - Oyunun ilk sepeti her zaman para doludur.
   - Demo günlerinde (1-5): %55 sadece çamaşır, %45 para dolu.
   - 6. günden itibaren: %50 çamaşır, %10 tuzak (işaretli para), %40 para dolu.
   - Para tutarı 250-600 ₺ arasındadır.
3. Bir oyuncu sepete **E** ile basar. 3 sn süren açılış başlar ve `BasketOpeningStarted` yayınlanır; açılış yavaş olsun ki herkes görsün.
4. Açılış bitince içerik ortaya çıkar ve `BasketOpened(id, içerik, tutar)` yayınlanır.
   - **Para dolu:** tutar kasaya kirli girer (`basket_money`).
   - **Tuzak:** para dolu gibi kasaya kirli girer. Tutar ayrıca `MarkedMoneyToday`'e eklenir; kasiyer (#20) bunu ayırmalıdır.
   - **Sadece çamaşır:** bu anda para girmez.
5. 5. günde ilk sepet açıldıktan sonra %30 ihtimalle 90 sn sonra bir sepet daha gelir. Bu zar günde bir kez atılır.
6. `DayEnded` gelince sepet sahipleri sepetlerini alır.
   - Açılmış her çamaşır sepeti 30 ₺ temiz öder (`laundry_fee`).
   - Tezgah boşalır.

Bütün sayılar `Data/BasketConfig.asset` içindedir, kodda sayı yoktur.

## Öneriler

Aşağıdakiler dokümanda net değil, bu yüzden öneri olarak uygulandı.

> **Öneri:** Çamaşır ücreti, sahibi sepeti almaya geldiğinde (gün sonu) ödenir. Yalnızca açılmış, yani yıkanmış sayılan sepet için ödenir.

> **Öneri:** Açılmamış sepet gün sonunda olduğu gibi gider. İçindeki para da onunla gider.

> **Öneri:** Sepeti rol fark etmeksizin her oyuncu açabilir.

> **Öneri:** Tuzak sepet, para dolu sepetle aynı görünür.

> **Öneri:** Ek sepet, ilk sepet **açıldıktan** 90 sn sonra gelir.

## Dosyalar

| Dosya                             | İş                                                                                                                                          |
| --------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------- |
| `BasketRules.cs`                  | Sayılar, düz C#; doğrulamayı da yapar.                                                                                                      |
| `BasketCounter.cs`                | Tezgah mantığı, düz C#, yalnızca host'ta çalışır.                                                                                           |
| `BasketEventIds.cs`               | Gün olayı kimliği: `basket_arrives`.                                                                                                        |
| `Data/BasketConfig.cs` + `.asset` | Ayarlar (ScriptableObject).                                                                                                                 |
| `Runtime/BasketsController.cs` | MonoBehaviour. `Bind(bus, treasury, isHost, seed, before)` çağrılır; mantık ve doğurma yalnızca host'ta. Gelen sepet için `_counterSpot`'ta `Basket` prefab'ını ağ nesnesi olarak doğurur, gün sonunda kaldırır. |
| `Runtime/BasketInteractable.cs` | `NetworkBehaviour` + `IInteractable`; **E** ile açar. Durum ve görünen içerik tek `SyncVar`'da (kapalı / açılıyor / çamaşır / para) host'tan gelir; işaretli para istemciye "para" diye gider, tuzak bilgisi host'ta kalır; açılırken nabız gibi atar, sonra içeriğin rengini alır. `PlayerInteractor` etkileşimi `NetworkObject` üzerinde aradığı için ikisi aynı nesnede. |
| `Prefabs/Basket.prefab` | Greybox sepet: `NetworkObject` + `BasketInteractable` + çarpıştırıcı. FishNet `DefaultPrefabObjects`'e ekledi. |

## Olaylar (`Shared/Events/BasketEvents.cs`)

| Olay                                              | Ne zaman                      |
| ------------------------------------------------- | ----------------------------- |
| `BasketDelivered(basketId, dayNumber)`            | Sepet tezgaha bırakıldığında. |
| `BasketCarrierArrived(dayNumber)` (dinler)        | Sepetli NPC tezgaha vardı (Customers). |
| `BasketOpeningStarted(basketId, durationSeconds)` | Açılış başladığında.          |
| `BasketOpened(basketId, content, amount)`         | İçerik ortaya çıktığında.     |

`BasketContent` değerleri: `Laundry`, `Money`, `MarkedMoney`.

## Bağlanacak yerler (bu görevin dışında)

- **Gün planı:** 5. günün `DayDefinition`'ına `basket_carrier` olayı eklenmeli (DayCycle, #30). Sepeti NPC getirir.
- **Sepetli NPC:** Customers'ta hazır (kapıdan girer, tezgahın yanına gelir, cümlesini söyler, `BasketCarrierArrived` yayınlar, çıkar). Ek sepet (5. gün, %30) NPC'siz doğrudan tezgaha gelir.
- **Kasiyer (#20):** `MarkedMoneyToday` ve `BasketContent.MarkedMoney` tuzak paranın ayrılması için kullanılmalı. Aklanırsa +10 şüphe eklenir (Suspicion, #18).
- **Kayıt:** `DeliveredCount` kayıtta tutulmalı ve controller'a `before` olarak verilmeli. Böylece kayıttan yüklenen oyunda "ilk sepet para" kuralı ikinci kez işlemez.
- **Ağ:** Sepet ağ nesnesi; açılış durumu ve içerik istemcilere gider. Kasa ve sepet sayısı host'ta (Economy / Save senkronu ayrı).

## Testler

`Tests/BasketCounterTests.cs` şunları kontrol eder:

- Gün olayı sepet bırakır.
- İlk sepet paradır ve kirli girer.
- Çamaşır ücreti gün sonunda ödenir.
- Açılmamış sepet para vermez.
- Açılış süresi doğru işler.
- Sepet iki kez açılamaz.
- İki içerik de çıkar.
- Demo günlerinde tuzak çıkmaz, sonraki günlerde çıkar.
- Aynı tohum aynı sonucu verir.
- Ek sepet zamanlaması doğrudur.
- Kurallar geçersiz değerleri reddeder.
- Config varsayılanları dokümandaki değerlerle aynıdır.
- `BasketConfig.asset` mevcuttur.
