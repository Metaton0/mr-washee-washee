# 07 · Açık sorular

Henüz karar verilmemiş konular. Bir karar alındığında ilgili dokümana taşınır ve buradan silinir.

## Oyun tasarımı

- Tek oyunculu mod olacak mı? (Ölçek tablosu 1 oyuncuyu da kapsıyor: [10-denge.md](10-denge.md#oyuncu-sayısına-göre-ölçek).)
- 6. günden sonraki günler ve olaylar (demo sonrası).
- Öde / kavga et seçiminin sonraki günlerde tam olarak neyi dallandırdığı.
- Geliştirme ağacının demo sonrası kısmı.
- NPC çalışan işe alma ne zaman açılır, maliyeti nedir?
- Yaşlı adamın gizli hikayesi.
- Kaybetme durumu (baskın) sonrasında ne olur: kayıt silinir mi, geri dönülebilir mi? (Öneri: son 3 günün kaydından "Geri dön"; bkz. [28-borc-ve-mafya.md](28-borc-ve-mafya.md#kaybetme-durumları-ve-sonrası).)
- Gün sonu tamir bedeli kirli mi temiz mi paradan düşer? (Öneri: haraç gibi önce kirli, yetmezse temiz; Economy `RepairPayment` böyle yapıyor. Bkz. [13-kavga-fizik.md](13-kavga-fizik.md).)
- ~~Dövüş sistemi~~ → referans videoya göre tasarlandı. Bkz. [13-kavga-fizik.md](13-kavga-fizik.md)
- 5 kişilik ekipte para baskısı düşük: simülasyonda kötü oynayan 5 kişilik ekip bile CCTV'yi 4. gün alabiliyor ([10-denge.md](10-denge.md#bulgular)). Geliştirme fiyatları (ya da haraç) oyuncu sayısıyla ölçeklensin mi? (Şu an fiyatlar sabit, öneri. Faz 2 önerisi: fiyatlar sabit kalır, mafya vadesi oyuncu sayısıyla ölçeklenir; bkz. [28](28-borc-ve-mafya.md#oyuncu-sayısına-göre).)
- Tek oyuncuya hangi rol önerilsin? Simülasyonda tek başına barmen çok zorlanıyor, çamaşırhaneci rahat bitiriyor ([10-denge.md](10-denge.md#bulgular)).
- Görsel stil ve asset üretim yolu: tartışmaya açık (müzik kaynağı karar: [22-muzik-ve-ses.md](22-muzik-ve-ses.md)). Adaylar ve öneri: [12-gorsel-ve-assetler.md](12-gorsel-ve-assetler.md). Efe + Claude önerisi (2026-12-21): 4. aday Cozy pastel stilize.

### Oyun testi değişiklikleri (Efe, 2026-12-27)

Efe'nin görevi, karar da Efe'de ([18](18-ekip-is-akisi.md#pr)). Efe'nin notlarında istediği şeyler karardır, ilgili dokümanda yazar. Aşağıdakiler notlarda yoktu, uygulanırken dolduruldu; Efe karar verince buradan silinir.

- Yakalanan hileci kendisi kalkıp gitsin mi, yoksa kavgacı atana kadar otursun mu? (Yapılan: kendisi gider.)
- Gazino girişine perde gelince (karar Ferhat, 2026-12-30) kapalı dolabın odayı saklaması kalktı. Perde artık kapalı duruyor, ama polis yine içinden geçip bakıyor; baskında yalnızca örtüler saklasın mı? (Yapılan: evet; bkz. [04 · Alarm](04-sistemler.md#alarm).)
- Perdeden geçirilen çamaşır müşterisi bazen kalıp oynasın mı? (Yapılan: evet.)
- Boş makine yokken müşteri oturup sıra beklesin mi? (Yapılan: evet, makine boşalınca kendisi geçer.)
- Sayılar: yıkama 8 ₺, masa 4 ₺ ve bar 2 ₺ (kişi başı 10 sn'de), başlangıç parası 250 ₺, fırlatma 17 m/sn. Bkz. [10](10-denge.md), [13](13-kavga-fizik.md).
- Siparişle gelen içki kasası, deterjan ve çip takımı ne kadar kazandırsın? (Yapılan: malzeme varken içki, yıkama ve masa daha çok kazandırır; yokken iş eskisi gibi yürür. Bkz. [26](26-mekan-ve-siparis.md#sarf-malzemeleri), [10](10-denge.md#sipariş-ve-hırsız-ordersconfig).)

### Faz 2 (Efe'nin kapsamı, öneri; Ferhat'ın onayı bekleniyor)

Ayrıntı ve issue sırası: [29-faz2-issue-taslaklari.md](29-faz2-issue-taslaklari.md).

- Mekan ~1,5 kat, depo, build modu, duvar yıkma ([26](26-mekan-ve-siparis.md)).
- Gün içinde online sipariş, kurye, hırsız ve sigorta ([26](26-mekan-ve-siparis.md#4-online-sipariş)).
- Her gün sonunda tüm oyunculara gazete biçiminde ödül ekranı ([27](27-gun-sonu-odul-ekrani.md)); hesap defterinden önce mi sonra mı? (Öneri: önce.)
- Gün sonu olay kartları (2-3 seçenek) ([27](27-gun-sonu-odul-ekrani.md#gün-sonu-olay-kartı)).
- Büyük mafya ve 5 günlük temiz para vadesi; ikinci ödenemeyen vadede oyun biter ([28](28-borc-ve-mafya.md)). Demo 5. gün sonunda yalnızca "haber" sahnesi mi olsun?
- Gün geçtikçe artan gerilim çarpanları ([28](28-borc-ve-mafya.md#gerilim-eğrisi)).
- Rastgele günlük olaylar (elektrik kesintisi, müfettiş, düğün kafilesi, bakkalın ihbarı, ünlü müşteri) ve mekanın kişiliği (kedi, müdavimler, müzisyen) ([30](30-rastgele-olaylar-ve-mekan-kisiligi.md)).

**Öneri olarak cevaplandı, Ferhat'ın onayı bekleniyor:** sayılar ve denge, şüphe artıran/azaltan etkenler, rüşvet artışı, aklama eşiği, demo geliştirmeleri → [10-denge.md](10-denge.md); müşteri tipleri, polis işaretleri, hile yöntemleri, sepet ve çete davranışı → [11-npc.md](11-npc.md).

**Karar verildi (Ferhat, 2026-12-13):** Geliştirmeler yalnızca temiz parayla; çeteye ödense de 4. gün polis gelir (mahalle dedikodusu); CCTV 4. gün sonu satışa çıkar. Bkz. [10-denge.md](10-denge.md), [11-npc.md](11-npc.md#sivil-polis).

**Karar verildi:** 5'ten az oyuncuda boş roller doldurulmaz, oyun kolaylaşır (Ferhat, 2026-12-13). Bkz. [02-roller.md](02-roller.md#5ten-az-oyuncu).

- Eşya seviyeleri ([26 §6](26-mekan-ve-siparis.md#6-eşya-seviyeleri-köhneden-cozyye)) oynanışı etkilesin mi, yoksa yalnızca görünüş mü?
  > **Öneri:** Küçük bir etki olsun: köhne makine daha sık bozulur (bugünkü bakım kuralı, [#132](https://github.com/Metaton0/mr-washee-washee/issues/132)), mekanın ortalama seviyesi müşteri harcamasını biraz artırır. Şüpheye etkisi olmasın. Sayılar [10](10-denge.md#eşya-seviyeleri-itemtierconfig)'da.

- Çamaşırhanenin sol bölümü 900 ₺'ye açılınca ([26 §1](26-mekan-ve-siparis.md#1-mekan-ölçüsü), [#155](https://github.com/Metaton0/mr-washee-washee/issues/155)) oyuncuya ne kazandırsın? Bugün yalnızca yer ve görünüş: bekleme köşesi, mekan kedisi de oraya gider. Gazinonun arka bölümü 3. masayı ve CCTV'yi getiriyor, burada böyle bir karşılık yok.
  > **Öneri:** Kasadaki müşteri sırası uzayınca arkadakiler sandalyelere otursun ve sabırları daha yavaş azalsın.

- Rol kilidi kalktı (karar Ferhat 2026-12-19, [02](02-roller.md)). Uzmanın üstünlüğü henüz olmayan işler: yönlendirme, kanat/dolap, içki servisi, hile yakalama, CCTV, dekor, fiş bozma. Bunlarda uzman çarpanı ne olsun? Barmenin "boş rolü doldurur" özelliği ayrıca bir üstünlük olarak kalsın mı?
  > **Öneri:** Tamir ve aklamadaki kalıp: uzman olmayan ×1,5 sürede yapar. Barmen boş kalan rolün işini cezasız (×1,0) yapar.

## Teknik

Teknik öneriler: [08-teknik-mimari.md](08-teknik-mimari.md), [09-ag.md](09-ag.md).

**Karar verildi:** 1-5 oyuncu, internet üzerinden P2P (Steam). Bkz. [01-vizyon.md](01-vizyon.md).

- ~~Oyun motoru~~ → **Unity** (karar verildi; ekip Unity MCP ile AI ajanlarıyla geliştirecek)
- ~~Kamera~~ → **birinci şahıs 3D** (karar).
- Görsel stil → **tartışmaya açık** (3 aday + asset hattı önerisi). Bkz. [12-gorsel-ve-assetler.md](12-gorsel-ve-assetler.md)
- ~~Ağ kütüphanesi~~ → **FishNet + FishySteamworks** (karar, fizik ağırlıklı oyun). Bkz. [09-ag.md](09-ag.md)
- ~~Oyuncular birbirine vurabilir mi?~~ → **yalnızca itme** (karar). Bkz. [13-kavga-fizik.md](13-kavga-fizik.md#dost-teması)
- Hedef platform(lar) (Steam dışında)
- ~~Kayıt sistemi ve demo → tam sürüm taşıma~~ → **karar**. Bkz. [19-kayit.md](19-kayit.md)
- ~~Dil~~ → **Türkçe + İngilizce, demodan itibaren** (Ferhat, 2026-12-13). Bkz. [20-dil.md](20-dil.md)
- ~~Kontroller ve oyun içi arayüz~~ → **karar**. Bkz. [21-kontroller-ve-arayuz.md](21-kontroller-ve-arayuz.md)
- ~~Demo ne zaman?~~ → **hazır olunca, festivale bağlı değil** (Ferhat, 2026-12-13). Bkz. [23-steam.md](23-steam.md)
- ~~Otomatik test ve build~~ → **GitHub Actions + GameCI**. Bkz. [24-test-ve-build.md](24-test-ve-build.md)
- Steamworks kaydı kimin adına (birey/şirket) ve ne zaman ödenecek? (100 $, Ferhat)
- Müzisyen kim, ne zaman? (Müzik kaynağı karar: önce CC0, sonra müzisyen. Bkz. [22-muzik-ve-ses.md](22-muzik-ve-ses.md))
- Polis içerideyken müziği kısmak bir mekanik olsun mu?
- Yayıncı entegrasyonları (ör. izleyici etkileşimi) olacak mı?
- ~~Unity ile Git düzeni~~ → **karar**. Bkz. [14-git-ve-unity.md](14-git-ve-unity.md)
- ~~Host düşerse~~ → **oturum biter, kayıt herkeste** (karar). Bkz. [16-baglanti-kopmasi.md](16-baglanti-kopmasi.md)
- ~~Sesli sohbet aracı~~ → **MetaVoiceChat** (karar). Bkz. [15-sesli-sohbet.md](15-sesli-sohbet.md)
- NPC'ler oyuncu sesini duysun mu? (ör. polis yanındayken konuşmak şüphe artırır)
