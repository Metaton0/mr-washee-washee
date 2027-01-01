# 04 · Sistemler

Sayılar: [10-denge.md](10-denge.md). NPC tipleri, polis işaretleri, hile yöntemleri: [11-npc.md](11-npc.md).

## Şifre ve kapı

- "Eski müşteriler" gazinoya basit bir **şifreyle** girer (ör. "tavşan").
- Şifre **çamaşırhane tezgahının altında** yazılıdır.
- Çamaşırhaneci şifreyi söyleyeni içeri yönlendirir.
- Şifreyi bilmeyen biri ısrar ederse **kavgacı** onu dışarı atar.

> **Karar (oyun testi, Efe 2026-12-27):**
>
> - **Şifre her gün değişir**; dünkü kelime üst üste gelmez. Aynı oyunun aynı günü hep aynı kelimeyi verir.
> - **Müşteriyle yüz yüze konuşulur.** Tezgahtaki düğmeler kalktı. Müşteriye E'ye basınca üç seçenek çıkar: makineye gönder, perdeden içeri al, reddet. Seçenek kapalıysa nedeni yazar (boş makine yok, boş koltuk yok).
> - Müşteri isteğini tezgahın yanında biri varken söyler. Kimse yoksa bir süre bekler, sonra "Kimse yok mu?" diye seslenir.

## Şüphe barı ve polis

- Şüpheyi artıran bilinen etkenler: kavgalar (bkz. demo 4. gün) ve aşırı para aklama.

- **Şüphe barı** 4. günde açılır (o güne kadar gizli).
- Şüphe yükseldikçe **sivil polisler**, çamaşırhane müşterisi kılığında mekana gelir. Çamaşırhanecinin onları okuyabilmesi gerekir.
- **Şüphe dolarsa:** Polise de haraç (rüşvet) ödemeye başlarsın.
- Şüphe yükselmeye devam ettikçe **rüşvet büyür**.
- **Ödeyemezsen → baskın.** Mekan kapanır. Bu kaybetme durumudur.

### Alarm

> **Öneri (#164, Efe'nin isteği):** Tezgahın altında gizli bir zil var (vidalanmış plastik ördek). Basınca gazinoda kırmızı ışık yanar, müzik kesilir ve **15 saniyelik** geri sayım başlar. Ekip gazinoyu çamaşır katlama odası gibi gösterir:
>
> - **Masalar:** üstüne çarşaf örtülür.
> - **Bar:** önüne çamaşır asılır.
> - **Ortadaki kirli para:** üstüne çamaşır yığılır.
>
> **Karar (Ferhat, 2026-12-30, #203):** Gazino girişindeki dönen dolap (kitaplık) kalktı, yerinde çamaşırhanenin iç kapısındaki perdenin aynısı var. Perde **kapalı** durur (#209): geçen kişi kumaşı aralar, perde arkasından yeniden kapanır ([26](26-mekan-ve-siparis.md#2-depo-ve-gizli-geçit)).
>
> **Öneri (bunun sonucu):** Kapalı perde kuralda odayı saklamaz. Polis arkaya geçince gazinoyu görür; zilden sonra masaları, barı ve parayı örtmek şarttır. Eskiden zil çalmış ve dolap kapalıysa polis raf görüp dönüyordu.
>
> Her iş tek tuş ve kısa bir animasyon. Süre dolduktan sonra da polis o köşeye bakana kadar örtülebilir. Eksik her oyuncu için süre 6 sn uzar (3 oyuncu 15 sn, 2 oyuncu 21 sn, tek oyuncu 27 sn), tek kişi de yetişir.
>
> - Polis bakarken **açıkta olan her şey +4 şüphe**. Hiçbir şey bulamazsa utanıp gider, **−8 şüphe**.
> - Zil çalmazsa polis 9 sn bekleyip arkaya yürür.
> - **Boşuna basılan zil:** polis yokken alarm biterse masadakilerin keyfi 12 düşer. Alarm sürerken oyun durur, masalar para kazandırmaz.
> - Örtüler polis gazinodan çıkınca kendiliğinden açılır.
> - 4. günün ilk polisi hep arkaya bakmak ister ve zili öğretir. Sonraki günlerde günün ilk polisi şüphe durumuna göre ister (Göz var %35, Takip %60, Sıcak %80, Dolu %100).
>
> Sayılar `AlarmConfig` ve `SuspicionConfig`'te.

## Para aklama (yıkama)

- Gazinodan gelen **kirli para**, kasiyer tarafından çamaşırhane makinelerinde "yıkanıp" **temiz paraya** çevrilir. Oyunun adı buradan.
- **Aynı anda çok fazla para yıkanırsa şüphe artar.** Kasiyer acele etmekle dikkat çekmemek arasında denge kurar.
- Makineler hem paravan çamaşırhanenin hem aklamanın aracı olduğu için kasiyer, çamaşırhaneci ile aynı makineleri paylaşır.

### Para çuvalı

**Karar (Ferhat, 2027-01-01):** Kirli para elle taşınan bir **çuvaldır**. Oyuncu çuvalı gazinodaki kasadan alır, perdeden geçirip makineye atar. Para camın arkasında köpükle döner. Polis çuvalı görürse şüphe artar. Oyuncunun öğreneceği adım artmaz ([sadelik ilkesi](01-vizyon.md#sadelik-ilkesi)).

Kod: `Systems/Laundering`. Elde çuval yokken boş makineye E basmak artık para yıkatmaz.

> **Öneri (akışın ayrıntısı):** Oyuncunun bilmesi gereken tek cümle: **"Çuvalı makineye at."**
>
> 1. **Al:** Kasada E. Kısa bir doldurma hareketinden sonra çuval iki elde durur. Aynı E bekleyen fişleri de bozar, kasada ikinci bir iş yoktur. Kasiyer çuvalı daha hızlı doldurur.
> 2. **At:** Çuval eldeyken boş makineye E. Çuval elden bırakılabilir ve arkadaşa atılabilir; bu zaten olan tut / fırlattır.
> 3. **Gerisi kendiliğinden:** Banknotlar camda döner, bitince "ding" sesiyle kapak açılır, birkaç temiz banknot saçılır ve temiz para **kendiliğinden** kasaya geçer. Temiz desteyi elle toplama adımı, öğrenilecek iş artmasın diye çıkarıldı.
>
> - **Anlatım:** Çuval eldeyken boş makinelerin önünde içeri uçan bir banknot yeri gösterir, yaklaşınca makinenin kapağı kendiliğinden açılır. Elinde çuval yokken makineye bakana ipucu "önce kasadan çuval al" der.
> - **Polis:** Tek kural "polis varken para ortada olmasın". Bugünkü "polis yakındayken aklama" cezası eldeki ve yerdeki çuval için de geçerli olur. Aynı çuval aynı polisten bir kez ceza alır, makineye girince ikinci kez yazılmaz.
> - **Unutulan çuval:** Gün bitince içindeki para kirli olarak kasada kalır, kaybolmaz. Para makineye girene kadar zaten kasada sayılır; çete ya da polis o sırada kirli parayı alırsa çuval boşalır.
> - Yük tutarı, yıkama süresi ve güvenli yük sayısı değişmez ([10](10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).

## Çete ve haraç

- Mahallenin çetesi **koruma parası (haraç)** ister.
- İki seçenek:
  - **Öde:** Para gider, sorun çıkmaz.
  - **Kavga et:** Büyük bir arbede. Kavgacı çeteyle dövüşür.
- **Kavgayı kaybedersen:** Çete fazladan para alıp gider.
- Kavga, ertesi gün polisin dikkatini çeker (demo 4. gün).
- Öde / kavga et seçimi ilerideki günleri **dallandırır** (bkz. [06-tekrar-oynanabilirlik.md](06-tekrar-oynanabilirlik.md)).

## Hileciler ve CCTV

- Bazı oyuncular masalarda **hile** yapar.
- Hile tespitçisi onları fark edip yakalar.
- **Yakalanmayan hileciler** gün sonunda para cezası olarak yansır.
- **CCTV** (5. gün ilk büyük geliştirme): masaları kameradan izleme imkanı.
- Hile yöntemleri her oyunda rastgele değişir.

## Sepetli NPC'ler

- Bazı NPC'ler çamaşır sepetiyle gelir.
- Sepetten ya **para dolu** çıkar ya da **sadece çamaşır**. Heyecan ve sürpriz unsuru.
- İlk sepet sürprizi demo 5. günde.

## Yaşlı adam

- 1. gün anahtarları verir.
- Ara ara geri gelip **ipucu ve görev** getirir: hem rehber, hem gizem.
- Gizli hikaye katmanı tam sürümde açılır.

## Büyüme

- Başlangıç: çamaşırhanenin arkasında perdeyle ayrılmış **2-3 tahta masa**.
- Hedef: **dev bir mekan**.
- Kademeli geliştirmeler: dekor, masalar, makineler, yerleşim, CCTV.
- İleride çamaşırhaneci yerine NPC işe alınabilir.
