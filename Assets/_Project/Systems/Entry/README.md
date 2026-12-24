# Entry (Kapı ve şifre)

Eski müşteriler gazinoya şifreyle girer. Kapı oyunun şifresini tutar, tezgaha varan müşteriye cümlesini söyletir ve çamaşırhanecinin seçimini (makine / gazino / dışarı) tezgaha iletir. Assembly: `MrWashee.Entry`. Görev: #12.

- Tasarım: [docs/04 Şifre ve kapı](../../../../docs/04-sistemler.md#şifre-ve-kapı), [docs/11 Müşteri tipleri](../../../../docs/11-npc.md#müşteri-tipleri), [docs/21 Diğer nesneler](../../../../docs/21-kontroller-ve-arayuz.md#diğer-nesneler) (şifre kağıdı), [docs/02](../../../../docs/02-roller.md) (çamaşırhaneci).
- Müşteri akışı, sıra ve yönlendirmenin sonucu: [Customers README](../Customers/README.md). Kapı ona `ICustomerDesk` üzerinden bağlanır.

## Akış (host)

1. Kapı kurulunca tezgahı devralır (`ICustomerDesk.ExternalRouting = true`). Çamaşırhaneci rolü doluyken müşteri artık kendiliğinden geçmez, yönlendirilmeyi bekler. Rol boşsa Customers'ın "kapı kendi işler" kuralı geçerli (docs/10).
2. **Şifre** oyunun tohumundan seçilir (`RunSeed` alt dizisi `Entry/password`): aynı tohum aynı şifre. Tohum kayıtta durduğu için şifre ayrıca kaydedilmez.
3. Şifre **tezgahın altındaki kağıtta** yazar (`PasswordNote`). Deftere yazılmaz (docs/21); görmek için tezgahın arkasına geçip eğilmek ya da sesli sormak gerekir.
4. Sıranın başındaki müşteri tezgaha varınca **cümlesini söyler** (`CounterSpeech` balonu, `CustomerSpoke` olayı). Cümle tipine göre seçilir (`Entry/lines` alt dizisi):
   - `laundry` (çamaşır müşterisi): kelimesiz ("Bir yıkama lütfen.").
   - `regular` (eski müşteri): şifre cümlenin içinde ("Selam usta, bugün **tavşan** gibi koştum.").
   - `insistent` (ısrarcı, #27 için hazır): benzer ama yanlış kelime ("Arkada ne var? **Kedi**... değil mi?"). Yanlış kelime, şifre olmayan diğer şifre adayları ve benzer kelimelerden seçilir.
   - Tezgah müşterinin başka bir tipin cümlesini söylediğini bildirirse (`ICustomerSpeakAs`, #131) cümle o tipten seçilir; olaydaki tip değişmez. Şifreyi bilen sivil polis böylece `regular` gibi şifreyi söyler.
5. Çamaşırhaneci tezgahtaki üç noktadan birine bakıp **E**'ye basar (`RouteButton`): **makineye gönder**, **perdeden içeri al**, **reddet**. Çetenin "Öde / Defol" tezgah etkileşimiyle aynı kalıp (docs/11).
6. Seçim `ICustomerDesk.Route` ile Customers'a gider; o `CustomerRouted` yayınlar. Yanlış yere giden müşteri çıkar (`Misrouted`), reddedilen çıkar (`Refused`). Bedeli (şüphe, gelir) Suspicion / Economy olaylardan öder.

## Dosyalar

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Logic/EntryDesk.cs` | Kapının mantığı (düz C#, host): şifre, cümle seçimi, yetki, yönlendirme. |
| `Logic/PasswordPicker.cs` | Tohumdan şifre. |
| `Logic/EntrySpec.cs`, `CustomerLineSet.cs`, `CustomerLine.cs`, `WordSource.cs` | Mantığın kullandığı düz veri. |
| `Data/EntryConfig.cs` + `.asset` | Şifre adayları, benzer kelimeler, tip başına cümleler (hepsi metin anahtarı). |
| `Runtime/EntryController.cs` | `Venue` sahnesinde, `CustomerDirector`'ın yanında. Host'ta kapıyı kurar ve her karede işletir; `Bind(seed, roles)`. |
| `Runtime/CounterSpeech.cs` | Tezgah üstündeki altyazı balonu (TMP); cümle host'tan `SyncVar`. |
| `Runtime/PasswordNote.cs` | Tezgah altındaki kağıt (TMP); şifre host'tan `SyncVar`. |
| `Runtime/RouteButton.cs` | Tezgahtaki yönlendirme noktası: `NetworkObject` + `IInteractable`, hedef ve ipucu anahtarı alanda. Boş makine ya da koltuk yoksa ipucu bunu söyler (#191; host bilir, `SyncVar` ile yayılır). |
| `Runtime/EntryText.cs` | Cümleyi ve kağıdı tablodan kurar (`{0}` = kelime). |
| `Tests/` | EditMode: aynı tohum aynı şifre, cümle türleri, doğru/yanlış yönlendirme (gerçek `CustomerFlow` ile), yetki, asset ve tablo kontrolü. |

Metinler: cümleler ve kelimeler `Customers` tablosunda (`entry.word.*`, `entry.laundry.*`, `entry.regular.*`, `entry.insistent.*`), kağıt ve ipuçları `UI` tablosunda (`entry.note.text`, `entry.prompt.machine|casino|refuse`). Yeni cümle: tabloya TR + EN ekle, `EntryConfig`'e yaz.

## Olaylar

Yayınlar (host): `CustomerSpoke` ([Shared README](../../Shared/README.md#kapı-olayı-12)). Yönlendirme sonucu Customers'ın `CustomerRouted` / `CustomerLeft` olaylarıdır.

## Öneriler (tasarımda yok, onay bekliyor)

> **Öneri:** Yönlendirme tezgahtaki üç ayrı noktayla yapılır (makine / perde / reddet). Renkler greybox: mavi makine, turuncu perde, kırmızı reddet (Customers'ın müşteri renkleriyle aynı).

Yönlendirmeyi herkes yapabilir: rol kilidi yok (docs/02, karar Ferhat 2026-12-19). Çamaşırhaneci için bir uzman çarpanı henüz yok (docs/07).

> **Öneri:** Şifre kağıdı etkileşimsiz okunur (docs/21 "bakınca okunur"); issue'daki "etkileşimle okunur" yerine doküman esas alındı.

> **Öneri:** Şifre bütün oyun (run) boyunca aynı kalır; günlük değişmez.

> **Öneri:** Cümlesi tanımlı olmayan tip (çete, yaşlı adam gibi senaryolu NPC) tezgahta konuşmaz ama yönlendirilebilir.

> **Öneri:** Tohum ve olay yolu: oturum bağlaması gelene kadar kapı Customers'ın olay yolunu (`CustomerDirector.Bus`) ve kendi tohumunu kullanır. Ortak tohum gelince `EntryController.Bind(seed, roles)` çağrılır.

## Henüz yapılmayanlar (başka görevler)

- Israrcı müşteri tipi ve davranışı (reddedilince %50 tekrar ısrar, perdeye yürüme), kavgacının dışarı atması: #27 / #16. Cümleleri burada hazır (`insistent`).
- Yanlış yönlendirmenin şüphe/gelir bedeli: Suspicion / Economy (`CustomerRouted`, `CustomerLeft` dinler).
- Etkileşim ipucunun ekranda gösterimi (HUD): UI.

## Unity'de bağlama (prefab + sahne)

Yapıldı (#12):

- `Prefabs/EntryDesk.prefab`: kök `NetworkObject` + `EntryController` (`Data/EntryConfig.asset`). Çocuklar:
  - `Speech`: `CounterSpeech` + TMP balon (Noto Sans SDF), tezgahın ~2 m üstünde, kameraya döner.
  - `PasswordNote`: `PasswordNote` + kağıt + küçük TMP metin, tezgahın çalışan tarafında, tezgah üstünün altında (eğilince görünür).
  - `RouteMachine` (mavi), `RouteCasino` (turuncu), `RouteRefuse` (kırmızı): tezgah üstünde küçük kutular; her biri kendi `NetworkObject` + `RouteButton` + `BoxCollider`, `_controller` = kök.
- `Venue` sahnesi: `EntryDesk` tezgahta (`Laundromat` > `Counter`, çalışan tarafına bakar); `EntryController._customers` = sahnedeki `CustomerDirector`.
- `Tests/EntryAssetsTests.DeskPrefab_IsWired`: prefab bağlantılarını denetler.

Dene: `Venue` Play → müşteri tezgaha varınca balonda cümlesi; tezgahın altındaki kağıtta "Şifre: …"; çamaşırhaneci rolüyle kutulara bakıp E. Yanlış yer = müşteri çıkar.
