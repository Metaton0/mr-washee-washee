# 02 · Roller

Oyun **5 rol** üzerine kurulu, her rol bir oyuncuya. Her rolün kendi "anı" var ve roller birbirine ihtiyaç duyar; co-op'un tadı buradan geliyor.

**Karar (Ferhat, 2026-12-19): rol kilidi yok.** Hiçbir eylem tek role kilitli değildir; her oyuncu her şeyi yapabilir (yönlendirme, tamir, aklama, fiş bozma, içki, hile yakalama, CCTV, dekor...). Roller yalnızca bazı işleri **çok daha iyi** yapar: uzmanlık bir çarpandır (ör. kavgacının itmesi, uzman olmayanın tamir/aklama süresi ×1,5; sayılar [10-denge.md](10-denge.md)). Aşağıdaki listeler "kim kilitli" değil, "kim en iyi yapar" demektir.

## 1. Çamaşırhaneci (kapı)

- **Giriş kontrolü:** Gelen müşteriyi okur. Sıradan çamaşır müşterisi mi, şifreli eski müşteri mi, kılık değiştirmiş polis mi?
- Şifreyi söyleyeni gazinoya yönlendirir (bkz. [04-sistemler.md](04-sistemler.md#şifre-ve-kapı)).
- **Polisi ve çeteyi ilk karşılayan** odur.
- Çamaşır makinelerinin **bakımını** yapar (1. günde makineler bozuk).
- İleride bu rol, işe alınan bir **NPC çalışanla** değiştirilebilir.

## 2. Kavgacı (güvenlik)

- Dövüşte güçlü: **hilecileri** ve **çeteyi** dövme konusunda uzman.
- Sorun çıkaranları ve şifresiz ısrar edenleri dışarı atar.
- Haraç isteyen çeteyle **kavgaya** girer.
- Dövüş ayrıntıları (yumruk, güçlü yumruk, tutup fırlatma): [13-kavga-fizik.md](13-kavga-fizik.md).

## 3. Hile tespitçisi + dekorcu

- Masalarda **hile yapanları** fark eder ve yakalar; ilerleyen günlerde **CCTV** ile kameradan izler.
- Yakalanmayan hileciler gün sonunda para cezası olarak yansır.
- Aynı zamanda **gazinonun dekorasyonunu** yapar.
- **Kasıtlı gerilim:** Dekor yaparken kameradan gözü kayar, hileci kaçabilir. Bu bilinçli bir tasarım kararı.

## 4. Kasiyer (aklayıcı)

- Gazinodan çıkan müşterinin kazancını / fişini **nakite çevirir**.
- Kirli parayı **çamaşırhane makinelerinde "yıkayıp"** temiz paraya çevirir.
- **Aynı anda çok fazla para yıkanırsa şüphe artar.** Kasiyer hem çamaşırhaneciyle (aynı makineler) hem de şüphe sistemiyle bağlı. Ayrıntı: [04-sistemler.md](04-sistemler.md#para-aklama-yıkama).

## 5. Barmen / garson

- Masalara **içki taşır**.
- **Karar (Ferhat, 2027-01-01):** İstediği an servis yapıp kazanabilir; içki isteyen müşteriye **süresinde yetişirse daha çok** kazanır. Sayılar: [10](10-denge.md#masalar-ve-müşteri-mutluluğu-tableconfig-customertypedefinition).
- İçki alan, mutlu müşteri **daha çok oynar** ve **bahşiş** bırakır.
- Gerektiğinde **boş kalan bir rolün yerine** geçebilir. (Rol kilidi kalktığı için artık herkes geçebilir; barmene özel bir üstünlük kalıp kalmayacağı açık soru: [07](07-acik-sorular.md).)

## Masaya bakmak (herkes)

- Masalar **otomatik** para kazandırır.
- Bir oyuncu bir masanın başında durup ilgilenirse **bonus gelir** gelir.

## 5'ten az oyuncu

**Karar (Ferhat, 2026-12-13):** Boş kalan roller **doldurulmaz**; oyun kolaylaşır ve az kişiyle devam eder. Nasıl kolaylaştığı ve boş rolün işine ne olduğu: [10-denge.md](10-denge.md#oyuncu-sayısına-göre-ölçek).
