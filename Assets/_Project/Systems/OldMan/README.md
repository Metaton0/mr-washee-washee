# OldMan (Yaşlı adam)

Yaşlı adam anahtarları veren, ara ara ipucu ve görev getiren karakterdir. Assembly: `MrWashee.OldMan`.

Tasarım kaynağı:

- [docs/04](../../../../docs/04-sistemler.md#yaşlı-adam)
- [docs/05](../../../../docs/05-demo-gunler.md)
- [docs/21](../../../../docs/21-kontroller-ve-arayuz.md) (defterin "Notlar" sayfası)

Görev: #24.

## Akış (host)

1. Ziyaret iki yoldan biriyle gelir:
   - Gününün başında (`DayStarted`).
   - Gün olayıyla (`DayEventTriggered`, olay kimliği ziyaret tanımında yazılır).
2. Ziyaret gelince `OldManArrived` ve ilk cümle (`OldManSpoke`) yayınlanır. `OldManController` yaşlı adamı kapının dışında, sokakta doğurur (ağ nesnesi); kapıdan girip `_standSpot`'a yürür, ilk cümlesi varınca görünür (Ferhat, 2026-12-30).
3. Cümle başının üstündeki altyazı balonunda görünür. Metin `OldMan` tablosundan gelir ve her oyuncu kendi dilinde okur.
4. Bir oyuncu ona bakıp **E**'ye bastığında bir sonraki cümleye geçilir.
5. Son cümleden sonra **E**'ye basılınca ziyaret biter. Sırasıyla şunlar olur:
   - Ziyaret anahtar veriyorsa `KeysHandedOver(oyuncu)` yayınlanır. Yaşlı adam o oyuncuya döner, sağ elini uzatır (`OldManNpc.HandOver`), elini indirince yürür (#218).
   - Ziyaretin notu varsa deftere yazılır (`OldManNoteAdded`).
   - `OldManLeft` yayınlanır; yaşlı adam kapıdan çıkar, sokakta kaldırılır.
6. Biten ziyaret bir daha gelmez. Bu bilgi kayıtta tutulur.
7. Aynı anda yalnızca tek ziyaret olur. Bir ziyaret sürerken gelen öteki sıraya girer ve ilki bitince başlar.

**1. gün:** `Data/Visits/Day1Keys.asset` (`day1_keys`) gün başında gelir, 3 cümle söyler, anahtarları verir ve deftere `oldman.note.day1` notunu yazar.

Anahtar veren ziyaret günü bekletir (`HoldsOpening`): yaşlı adam kapıdan çıkana kadar gün saati işlemez, müşteri gelmez (docs/05). Yaşlı adam sahnede doğamadıysa bekletme olmaz.

**2-5. gün (#161):** her sabah bir ziyaret ve deftere bir ipucu. 4. gün sözü çetenin kayıtlı sonucuna göre dallanır: `Day4Paid`, `Day4Won`, `Day4Lost`, `Day4Quiet`. Koşul, tanımdaki `_requiredFact`'tir (`StoryFacts`); cevabı `Session/StoryFactReader` verir. Kurulum: `MrWashee/Kurulum/Yasli Adam Ziyaretleri`.

**Yürüme:** yalnızca host, NavMesh ile (müşterilerle aynı yüzey); kapının yerini oturum verir (`UseDoor`). Hız, sokak uzaklığı ve vazgeçme süresi `OldManConfig`'te (öneri). Yol kapalıysa takılmaz: girerken yerine geçer, çıkarken kaybolur.

## Yeni ipucu/görev eklemek (kod gerekmez)

1. `OldMan` tablosuna (`Shared/Localization/Data/Tables`) cümleleri ve notu ekle. Türkçe ve İngilizce aynı PR'da olmalı. Anahtar biçimi `oldman.<ziyaret>.<cümle>`.
2. `Create > MrWashee > OldMan > Visit` ile yeni bir ziyaret tanımı oluştur ve şu alanları doldur:
   - Sabit `visitId`. Kayıtta bu id durur; sonradan değiştirme.
   - Gün ya da gün olayı.
   - Cümle anahtarları.
   - Not anahtarı.
3. Tanımı `Data/OldManConfig.asset` içindeki listeye ekle.
4. Gün olayıyla gelecekse olayı o günün `DayDefinition`'ına yaz (DayCycle).

Testler (`OldManAssetsTests`) her ziyaretin metninin iki dilde de olduğunu denetler.

## Kayıt

- Kayıt anahtarı `oldman`.
- Tutulan alanlar: `completedVisits` (biten ziyaret id'leri) ve `notes` (defterdeki not anahtarları, geliş sırasıyla).
- Kaynağı `OldManController.Saveable`'dır; Save sistemine verilir.

## Öneriler (tasarımda yok, onay bekliyor)

> **Öneri:** Konuşma, oyuncunun **E** ile cümleleri ilerletmesiyle yürür. Rol fark etmez, herkes konuşabilir. Anahtarı konuşmayı bitiren oyuncu alır. Bir cümle en az `minLineSeconds` (0,5 sn, `OldManConfig`) ekranda kalmadan sonrakine geçilmez; iki oyuncu aynı anda basarsa cümle atlanmaz.

> **Öneri:** Gün konuşma bitmeden kapanırsa yaşlı adam yine de anahtarı ve notu bırakıp gider (`KeysHandedOver.FromConversation = false`). Böylece hikaye kaybolmaz.

> **Öneri:** 1. gün cümleleri ve notu, docs/05'teki 1. gün bilgilerinden yazıldı: bozuk makineler, perdenin arkasındaki masalar, tezgah altındaki şifre. Şifrenin kendisi deftere yazılmaz (docs/21).

> **Öneri:** 2-5. gün ziyaretlerinin günleri ve cümleleri (#161). İpuçları docs/05 ve docs/04'ten; "neden size verdim" gibi cümleler yalnızca merak uyandırır, gizli hikaye (docs/07) hâlâ açık.

## Dosyalar

| Dosya                             | Ne işe yarar                                                                                                   |
| --------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| `OldManVisitSpec.cs`              | Bir ziyaretin değerleri (düz C#) ve doğrulaması.                                                               |
| `OldManDirector.cs`               | Ziyaret mantığı (düz C#, yalnızca host): geliş, cümleler, anahtar, not, sıra, gün sonu.                        |
| `OldManSaveable.cs`               | Kayıt (`ISaveable`).                                                                                           |
| `Data/OldManVisitDefinition.cs`   | Ziyaret tanımı (ScriptableObject).                                                                             |
| `Data/OldManConfig.cs` + `.asset` | Bütün ziyaretlerin listesi.                                                                                    |
| `Data/Visits/Day1Keys.asset`      | 1. gün anahtar ziyareti.                                                                                       |
| `Runtime/OldManController.cs`     | Sahnedeki bağlayıcı. `Bind(bus, isHost)` çağrılır; yaşlı adamı doğurur ve kaldırır.                            |
| `Runtime/OldManNpc.cs`            | Prefab davranışı: `IInteractable` (**E** ile konuşma) ve altyazı balonu. Cümle `SyncVar` ile gelir.            |
| `Prefabs/OldMan.prefab`           | Greybox kapsül, `NetworkObject` ve TMP balon (Noto Sans). FishNet bu prefab'ı `DefaultPrefabObjects`'e ekledi. |

## Olaylar (`Shared/Events/OldManEvents.cs`)

Bu olayları yalnızca host yayınlar:

- `OldManArrived(visitId)`
- `OldManSpoke(visitId, lineIndex, lineKey)`
- `OldManNoteAdded(visitId, noteKey)`
- `KeysHandedOver(visitId, receiver, fromConversation)`
- `OldManLeft(visitId)`

Dinlediği olaylar: `DayStarted`, `DayEventTriggered`, `DayEnded`.

## Sahnede (#26)

`Venue`'de `OldMan` nesnesi: `OldManController` + `StandSpot` (tezgâhın önünde, oyuncuların doğduğu yerin karşısında). Oturum bağlayıcısı (`Session/VenueSession`) `Bind` eder, `OldManSaveable` kayda katılır. Etkileşim ipucu `oldman.prompt.talk` ("E · Konuş").

## Henüz yapılmayanlar (başka görevler)

- **Defter (UI):** "Notlar" sayfası `Director.Notes` / `OldManNoteAdded` verisini gösterir. Notların istemcilere taşınması da bu kapsamda.
- **Anahtarın etkisi:** `KeysHandedOver` alındığında dükkanın açılması ya da öğretici adımı ilgili sistemin işi (Entry / Tutorial).
