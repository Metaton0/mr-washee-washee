# 11 · NPC'ler: tipler ve davranışlar

> **Durum:** Ferhat NPC yapay zekasını tasarıma bıraktı (2026-12-13). Bu dosyadaki davranışlar, işaretler ve yöntemler **öneri**dir; onaylı kurallar [04-sistemler.md](04-sistemler.md)'de, sayılar [10-denge.md](10-denge.md)'de. Her NPC tipi bir `CustomerTypeDefinition`, her hile yöntemi bir `CheatMethodDefinition`, her polis kılığı bir `CopDisguiseDefinition` dosyasıdır.

## Tasarım ilkesi: işaret (tell)

Oyuncunun okuduğu her şey **görülebilir ya da duyulabilir bir işarettir**: bir hareket, bir eşya, bir cümle. Kural metin olarak ekrana yazılmaz; oyuncu bakarak öğrenir. Bu, yayın izleyicisinin de "aa polis o!" diye bağırabilmesini sağlar.

- Her işaret ayrı bir veridir (`TellDefinition`: animasyon / eşya / ses / replik).
- Hangi işaretlerin bu oyunda geçerli olduğu **seed'le** seçilir (onaylı: polis kılıkları ve hile yöntemleri her oyunda değişir).
- **Gürültü:** Masum NPC'ler de ara sıra tek bir işaret gösterir (%15). Tek işaret şüphelidir, **iki işaret** neredeyse kesindir.

## Ortak NPC davranışı (durum makinesi)

`Gel → Tezgaha yürü → Sırada bekle → Konuş (cümle/şifre) → Yönlendirilmeyi bekle → Hedef (makine / gazino / dışarı) → Çık`

- Yapay zeka yalnızca host'ta çalışır, istemciler görüntüyü senkron alır.
- Her NPC'nin bir **sabrı** (bekleme mutluluğu, bkz. [10-denge.md](10-denge.md#masalar-ve-müşteri-mutluluğu-tableconfig-customertypedefinition)) var. Sabrı biten çıkar.
- Gün içi geliş sırası `DayDefinition` + seed ile üretilir; senaryolu NPC'ler belli saatlerde gelir.

## Müşteri tipleri

| Tip | Tezgahta ne yapar | Doğru davranış | Yanlış davranışın bedeli |
|---|---|---|---|
| **Çamaşır müşterisi** | Torbayı bırakır, "Bir yıkama lütfen" | Boş makineye yönlendir | Gazinoya yollarsan: +3 şüphe, şaşırır ama dükkanı terk etmez, bakıp tezgaha döner (öneri: bazen oynamaya kalır) |
| **Eski müşteri** | Selamın içinde şifreyi söyler | Gazinoya yönlendir | Çamaşıra yollarsan: kırılır, o gün gelir kaybı |
| **Israrcı / meraklı** | "Arkada ne var?", şifreyi yanlış ya da yarım söyler | Reddet; ısrar ederse kavgacı dışarı atar | İçeri alırsan +3 şüphe |
| **Hileci** | Eski müşteri gibi gelir (şifreyi bilir) | Kapıda ayırt edilemez; masada yakalanır | Bkz. [Hileciler](#hileciler) |
| **Sivil polis** | Çamaşır müşterisi kılığında | Normal müşteri gibi ağırla | Bkz. [Sivil polis](#sivil-polis) |
| **Sepetli** | Büyük sepeti tezgaha bırakır | Bkz. [Sepetli NPC](#sepetli-npc) | — |
| **Çete** | Senaryolu, 3. gün | Bkz. [Çete](#çete) | — |
| **Yaşlı adam** | Senaryolu | Bkz. [04-sistemler.md](04-sistemler.md#yaşlı-adam) | — |

> **Öneri (#159, fikir Efe):** **Obur misafir** (`glutton`). Eski müşteri gibi şifreyi bilir ama gazinoya yemek için gelir: elinde börek, masada durmadan yer, on elde bir oynar.
> - Koltuğu kaplar ama masaya az para bırakır (oyun payı düşük).
> - Asıl geliri bardan: barmen ikram getirdikçe öder ve keyfi yerine gelir; sıradan müşteri 2 ikramla doyarken o çok daha fazlasını ister.
> - Masada aç kaldıkça keyfi düşer, ikram gelmezse söylenip kalkar.
> - Günde bir tane gelir. Kapıda şifreyi yemekle karıştırarak söyler. Sayılar: [10-denge.md](10-denge.md#masalar-ve-müşteri-mutluluğu-tableconfig-customertypedefinition).

> **Karar (oyun testi, Efe 2026-12-27): müşteriler boş boş durmaz.** "Öneri" yazan ayrıntılar ve sayılar henüz karar değil ([07](07-acik-sorular.md#oyun-testi-değişiklikleri-efe-2026-12-27)).
>
> - **Çamaşır müşterisi** makineye çamaşırını koyar, ödemesini başta yapar. Sonra ortadaki minderli adaya oturur, makinesinin önünde yere çöker ya da ayakta bekler; bitince çamaşırını alıp çıkar.
> - Öneri: **boş makine yoksa** "otursun, beklesin" denebilir. Makine boşalınca kendisi geçer. Çok beklerse kalkıp gider.
> - **Yanlışlıkla perdeden geçirilen çamaşır müşterisi** dükkanı terk etmez: içeri bakar, şaşırır, tezgaha geri döner. Öneri: bazen masaya oturup oynamaya karar verir. Şüphe kuralı aynıdır.
> - **Kimse tek başına oynamaz.** Eski müşteri önce oynayan birinin yanına oturur. Masada 12 sn yalnız kalırsa barda bekler ve daha az para bırakır (10 sn'de 2 ₺). Başka müşteri gelince ya da bir oyuncu masanın başına geçince oyuna döner.
> - **Kırık ya da çekilmiş sandalyeye oturulmaz.** Sandalyesi giden başka koltuğa, yer yoksa bara geçer.
>
> Sayılar `CustomerFlowConfig` (Alışkanlıklar) ve müşteri tiplerinde.

**Israrcı:** Reddedilince %50 gider, %50 bir kez daha ısrar eder, sonra tezgahta oyalanır ve perdeye doğru yürümeye çalışır. Kavgacı dışarı atar (+2 şüphe). 2. gün ilk ısrarcı senaryoludur (onaylı).

**Şifre varyasyonları (öneri):** Eski müşteri şifreyi her seferinde düz söylemez, cümlenin içine koyar ("Bugün tavşan gibi koştum"). Israrcı ise benzer ama yanlış kelime kullanır ("Kedi…", "Tavuk…"). Çamaşırhaneci dinleyerek ayırır.

> **Öneri (#191): laf atma.** Sıradaki ve bekleyen müşteriye E ile laf atılır; oyuncuya döner ve balonla cevap verir. Her müşterinin keyfi ilk konuşmada bir kez +8 artar (`SmallTalkConfig`). Sözler yalnızca herkesin gördüğü duruma bakar, tipini ele vermez: polis de ısrarcı da aynı sözleri söyler. Masada oturana E yine hile suçlamasıdır; tezgahtaki müşterinin sözü kapı sistemindedir. Sokaktaki yayaya E ile selam verilir; yalnızca süstür, etkisi yoktur.

> **Öneri (#191, [30](30-rastgele-olaylar.md)): olay misafirleri.** **Düğünden gelen** (`wedding`) ve **ünlü konuk** (`celebrity`) yalnızca rastgele olayla gelir; ikisi de şifreyi bilir.
>
> **Öneri (#191): kalabalık birbirine benzemez.** 15 sıradan yüz var, her birinin 3 kıyafet/saç/ten rengi: 45 farklı kişi. Herkes gelmeden kimse ikinci kez gelmez; sıra her oyunda başka. Polis bu kalabalığın içinden seçilir, rengi onu ele vermez.

## Sivil polis

Onaylı: şüphe yükseldikçe çamaşırhane müşterisi kılığında gelir, çamaşırhaneci onları okuyabilmeli.

### Kılıklar (seed'le her oyunda 3'ü seçilir)

Emekli amca · Üniversiteli · Ev hanımı · Kurye · Takım elbiseli memur · Spor kıyafetli genç

Kılık yalnızca görünüştür; polisi ele veren işaretlerdir.

### İşaretler (havuz; her oyunda 5'i geçerli, her polis bunlardan 2'sini gösterir)

| İşaret | Tür | Nasıl görünür |
|---|---|---|
| Boş torba | Eşya | Torbada tek bir gömlek var, torba sarkık |
| Temiz çamaşır | Eşya | Getirdiği çamaşır zaten ütülü ve katlı |
| Uymayan ayakkabı | Eşya | Kılık ne olursa olsun siyah polis botu |
| Telsiz cızırtısı | Ses | Yakınına gelince kısa bir cızırtı |
| Perdeye bakış | Hareket | Makineye değil, perdeye / arka kapıya bakar |
| Fazla soru | Replik | "Geç saate kadar mı açıksınız?", "Arkada ne var?" |
| Fiyatı bilmemek | Replik | "Her hafta gelirim" der ama fiyatı sorar |
| Tezgah altını kollamak | Hareket | Eğilip tezgahın altına bakmaya çalışır (şifre!) |

### Polisle ne olur

| Çamaşırhanecinin hamlesi | Sonuç |
|---|---|
| Normal müşteri gibi çamaşırını yıkar | Polis tatmin olup çıkar, **−3 şüphe** |
| Gazinoya yönlendirir | Polis içeriyi görür, **+20 şüphe** |
| Kaba reddeder / kavgacı dışarı atar | **+8 şüphe** |
| Polis çamaşırhanedeyken bir makinede aklama var | Yük başına **+5 şüphe** (kasiyerle iletişim önemli) |

> **Öneri (#164):** Bazı polisler tezgahta "Arkada ne var? Bir bakacağım." der. Artık yönlendirilemez; ekip gizli zille gazinoyu saklar, polis sırayla paraya, masalara ve bara bakar. Kural ve sayılar: [04 · Alarm](04-sistemler.md#alarm). Kovulursa kaba reddetme sayılır (+8).
>
> **Müşterilerin alarm tepkisi:** masadakilerden biri elleri havada donar, biri masanın altına girer, biri tişört katlıyormuş gibi yapar. Hangisini yapacağı müşteriye göre değişir; alarm bitince oyuna dönerler.

- Polis tezgahta 60-90 sn oyalanır, makinesinin başında bekler, sonra çıkar.
- **Şüphe ≥ 80:** Polisler şifreyi de bilebilir (%50). Artık şifre yetmez, çamaşırhaneci işaretlere bakmak zorunda.
- **4. gün ilk ziyaret (senaryolu):** Tek polis, **3 işaretli** (öğretici), şifreyi bilmez. Sebebi dünkü kavgadır (onaylı). **Karar (Ferhat, 2026-12-13):** Çeteye ödendiyse (kavga yoksa) polis yine gelir; sebep "mahalle dedikodusu", bar daha düşük başlar (kavga şüphesi yok).

## Hileciler

Onaylı: hile yöntemleri her oyunda rastgele değişir, hile tespitçisi yakalar, yakalanmayanlar gün sonu ceza.

### Sıklık

- 2. gün: 1 hileci (senaryolu, öğretici; işareti sık gösterir).
- 3. günden itibaren: eski müşterilerin **%10'u** hileci (oyuncu sayısı ölçeğiyle, bkz. [10-denge.md](10-denge.md#oyuncu-sayısına-göre-ölçek)).

### Yöntemler (havuz; her oyunda 3'ü seçilir)

| Yöntem | İşaret | Not |
|---|---|---|
| Yen içi kart | Her elden sonra el yene gider | Tek kişi |
| İşaretli kart | İçeride koyu gözlük, kartların arkasına uzun uzun bakar | Tek kişi |
| Ortaklı işaret | Masadaki iki kişi aynı anda kulağına / burnuna dokunur | **İkisi de** yakalanmalı, biri kaçarsa ceza yine yazılır |
| Fiş çalma | Kimse bakmazken eli ortadaki fişlere uzanır | Masada oyuncu varken daha az yapar |
| Masa altı telefon | Masanın altından ekran ışığı | CCTV'de çok net görünür |

### Yakalama kuralı

- Hileci işaretini aralıklarla gösterir: her **8-15 sn**'de bir, **1,5 sn** boyunca.
- Hile tespitçisi işaretli kişiye **6 m** içinden bakarken işareti görür. Gördükten sonraki **4 sn** içinde etkileşime basarsa yakalar → `CheaterCaught`, +50 ₺ el konan para, kavgacı (ya da kendisi) dışarı çıkarır.
- **Karar (Ferhat, 2027-01-01):** İşareti görünce hilecinin etrafında "Yakala!" seçeneği çıkar; hile tespitçisi onu daha uzun görür. **Öneri:** tespitçi **6 sn**, ötekiler 4 sn (`CheatingConfig`). Görünüşü: [21](21-kontroller-ve-arayuz.md#npc-seçenekleri).
- **Öneri (oyun testi):** Yakalanan hileci söylenip kendisi de kalkar gider; kavgacı isterse yine dışarı atar. Suçlanan her müşteri balonla cevap verir (inkar, küsme, itiraf), sonuç anlaşılır.
- **Hileci ama işaret görülmeden suçlandıysa:** İnkar eder, bir şey olmaz; ama dikkatlenir (işaret aralığı iki katına çıkar).
- **Masumsa:** Haksız suçlama: müşteri kırılıp çıkar, aynı masadakiler −10 mutluluk, +2 şüphe.
- Bu kural "herkesi suçla" taktiğini cezalandırır ve "dekor yaparken gözün kayar" gerilimini (onaylı) korur.

## CCTV

Onaylı: ilk büyük geliştirme, masaları kameradan izleme.

- Monitör: **3 kamera** (masalar + kapı), aralarında geçiş.
- Kamerada işaret görülebilir ama görüntü daha bulanık; masa altı telefon ise kamerada daha net.
- Kameradan işaret görülürse **6 sn** içinde kişi **işaretlenir**. İşaretli kişi 20 sn boyunca herkese parlak görünür; o sürede masadaki herhangi bir oyuncu yakalayabilir.
- **Kapı kamerası:** Çamaşırhanecinin göremediği anları (polisin tezgah altına eğilmesi) gösterir; hile tespitçisi telsizle uyarabilir. Ekip içi konuşmayı artırır.

## Sepetli NPC

Onaylı: sepetten ya para dolu çıkar ya sadece çamaşır; ilk sepet 5. gün.

- Sepetli tezgaha büyük bir sepet bırakır, bir cümle söyler ("Bunu dikkatli yıkayın"), çıkar; gün sonunda gelip alır.
- Sepet **tezgahta açılır**: açılış animasyonu yavaş, herkes görebilsin diye çamaşırhanede yapılır (yayın anı).

| İçerik | Demo olasılığı | 6. günden sonra | Sonuç |
|---|---|---|---|
| Sadece çamaşır | %55 | %50 | Normal yıkama, ücret 30 ₺ temiz |
| Para dolu | %45 | %40 | 250-600 ₺ **kirli**; aklanması gerekir |
| Tuzak (işaretli para) | — | %10 | Para gibi görünür; banknotlarda damga var. Kasiyer inceleyip ayırırsa sorun yok; aklanırsa +10 şüphe |

- **5. gün ilk sepet:** Garanti **para dolu** (iyi sürpriz), miktar seed'le.
- 5. günde ilk sepetten sonra %30 ihtimalle bir sepetli daha gelir.

## Çete

Onaylı: 3. gün haraç ister, öde ya da kavga et; kaybedersen fazladan alıp giderler.

- **Gelir:** Lider + adamları (sayı oyuncu sayısına göre, [10-denge.md](10-denge.md#oyuncu-sayısına-göre-ölçek)). Çamaşırhaneye girer, lider tezgaha yaslanır, çamaşırhaneciyle konuşur.
- **Seçim:** Tezgahta iki etkileşim: "Öde" / "Defol". Karar ekipçe verilsin diye lider 30 sn bekler ("Düşünün bakalım"); süre dolarsa ödemeyi reddetmiş sayılır.
  > **Öneri (#187):** 30 sn, lider tezgaha varıp sözünü söyleyince başlar; zarf da o zaman tezgaha konur. Ödenince lider zarfı eliyle alıp çıkar.
- **Kavga:** Adamlar önce kavgacıya, sonra en yakın oyuncuya gider. Makineleri devirebilirler (her devrilen makine bozuk olur → çamaşırhaneci işi).
- **Ödediyse:** Lider parayı sayar, "Haftaya görüşürüz" der (demo sonrası dallanma için kayda yazılır).
- Dövüş fiziği: [13-kavga-fizik.md](13-kavga-fizik.md).
