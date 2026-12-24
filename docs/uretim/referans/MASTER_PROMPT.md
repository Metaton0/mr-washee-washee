# MASTER PROMPT — Full Game Overhaul & Production Polish

Bu projede Lead Game Developer, Technical Artist, 3D Artist, Animator, Level Designer, Gameplay Programmer ve QA Engineer sorumluluklarını üstlenmeni istiyorum.

Amacın mevcut oyunu baştan sona inceleyerek görsel, teknik ve oynanış açısından profesyonel, tutarlı, tamamlanmış ve yayınlanabilir bir indie oyun seviyesine getirmek.

Mevcut oyunun kimliğini, temel oynanış mekaniklerini ve sanat tarzını koru. Kalitesiz, eksik veya hatalı olan her şeyi gerektiğinde sıfırdan üret.

Analizden sonra düzeltmeleri uygula, test et ve doğrula.

## Görsel referanslar ve öncelikler

Mevcut grafikleri ve atmosferi koru. Önceliğin eşya modelleri, ardından karakterler ve animasyonlar. Beş genel referansı, beş seviye panosunu ve 13 karakter panosunu açıp incele. Konseptlerdeki ışık, renk düzeni ve kadrajı oyuna aktarma. Görselleri 3D modelleme rehberi olarak kullan.

### 00 · Mevcut oyundaki temas hatası
![Orijinal oyun ekranı](00-hata.png)

Fincan bileğe geçmiş gibi görünüyor. Bu kareyi hatayı yeniden üretmek ve mevcut grafik tarzını karşılaştırmak için kullan.

### 01 · Masa sahnesi
![Masa ve karakter yerleşimi](01-sahne.png)

Masa kenarını, fişlerin okunabilirliğini, fincanın bağımsız duruşunu ve parmak temasını örnek al. Önce bu etkileşimleri gerçek oyun kamerasında doğrula, ardından aynı işçilik standardını diğer assetlere uygula.

### 02 · Karakter
![Karakterin ön, yan ve arka görünüşleri](02-karakter.png)

Yüz, saç, kıyafet ve ellerin formunu incele. Karakter kimliğini koru. NPC’lerin siluetlerini ve duruşlarını çeşitlendir.

### 03 · Masaüstü eşyaları
![Fincan, tabak ve fiş detayları](03-masaustu.png)

Kulp açıklığı, seramik kalınlığı, tabak profili, fiş kenarları ve istif düzenini örnek al. Fişlerin mevcut değer ve renk eşleşmelerini koru.

### 04 · Mobilyalar ve dekor
![Masa, sandalye, tabure, lamba ve tablo](04-mobilyalar.png)

Ahşap birleşimlerini, köşe yuvarlatmalarını, döşeme kalınlığını ve metal bağlantıları incele. Mobilya ölçülerini karakterin oturma ve uzanma mesafeleriyle birlikte doğrula.

## Eşya seviyeleri ve oda yenilemeleri

Beş panoyu soldan sağa oku. Solda 1 · Köhne, ortada 2 · Düzgün, sağda 3 · Cozy var. Üçü de bitmiş, özenli modeller olmalı. Köhne görünümü kasıtlı ezik, yama ve aşınmayla anlat. Düzgün seviyesinde tamir edilmiş, sade ve işlevsel bir form kullan. Cozy seviyesinde işçilik, kenar profili ve malzeme farkı uzaktan seçilsin. Aynı modeli üç renge boyamakla yetinme.

Seviyeli modeller için bu bölüm 01 ve 04 numaralı genel çizimlerden önceliklidir. Oyunun mevcut ölçekleri, bağlantıları ve seviye kuralları çizimlerden önce gelir. Görseller konsepttir. Unity projesine referans PNG’lerini oyun asseti olarak aktarma.

### S01 · Çamaşır makinesi ve kurutucu

![Üst sırada yıkama, alt sırada kurutma](seviyeler/makineler.png)

Panodaki satırlar karşılaştırma içindir. Oyunda çamaşır makinesi altta, kurutucu üsttedir. Her gövde yaklaşık 64 × 64 × 90 cm. Yıkama makinesinin deterjan çekmecesiyle kurutucunun alt ızgarasını her seviyede ayırt edilir tut.

- Köhne · Washer_Old ve Dryer_Old. Sararmış sac, ezikler, pas, çapraz bant ve ayak takozu. Arıza kâğıdı görselini gerçek çalışma durumuyla karıştırma. Metin gerekiyorsa yerelleştirme sistemini kullan.
- Düzgün · Washer_Plain ve Dryer_Plain. Temiz beyaz kasa, çelik çerçeve ve sade düğmeler.
- Cozy · Washer ve Dryer ailelerinin Mint, Sky, Butter ve Pink sürümlerini koru. Yuvarlatılmış gövde, pastel kapak halkası ve uyumlu kontrol paneli kullan. Çizimde iki renk örneklenmiştir.

### S02 · Çamaşırhane tezgâhı

![Tezgâh gövdeleri ve tabla kenarlarının yakın planları](seviyeler/tezgah.png)

Counter_Old için kırık sunta, bant, eski kupa ve defter kullan. Counter_Plain için mavi boyalı gövde, ahşap tabla ve zil kullan. Counter için altı ahşap paneli kaynak modeldeki gibi yan yana diz, laminat tabla ve mercan rengi süpürgeliği koru. Zil, kupa ve para kavanozu uçlarda kalsın. Gövde 2,60 × 0,70 × 1,06 m. Ortadaki etkileşim alanını boş bırak.

### S03 · Gazino masası ve sandalyeleri

![Aynı sütundaki masa ile sandalye birlikte yükselir](seviyeler/gazino-takimi.png)

- Köhne · CasinoTable_Plastic ve Chair_Folding. Çizilmiş plastik tabla, ince boru ayaklar ve katlanır sandalye.
- Düzgün · CasinoTable_Wood ve Chair_Wood. Sade ahşap iskelet, ince yeşil keçe ve mindersiz sandalye.
- Cozy · CasinoTable_Cozy ve Chair_Cozy. Koyu ceviz, yeşil çuha, pirinç detaylar ve kırmızı kadife döşeme.

Her sürümde gerçek tabla ve oturak yüksekliğini kontrol et. Fiş, kart, fincan ve el hedeflerini yüzeye hizala. Farklı tabla kalınlıklarında nesneler havada kalmasın. Masa ve sandalye kırılma davranışını koru.

### S04 · Çamaşırhane yüzeyleri ve armatürleri

![Çamaşırhanenin üç yenileme aşaması](seviyeler/camasirhane.png)

Dökülen sıva, rutubet ve yıpranmış muşambadan temiz boya ve sade fayansa, ardından mint duvar karoları ve damalı zemine geç. Saat ve pano ikinci seviyeden, bayrak süsleri, bitkiler ve güneş posteri üçüncü seviyeden itibaren kullanılabilir.

### S05 · Gazino yüzeyleri ve armatürleri

![Gazino duvarı, halısı, aydınlatması ve dekorları](seviyeler/gazino.png)

Köhne gazinoda soyulmuş duvar kâğıdı, ağarmış halı, sızıntı kovası ve çıplak ampulü koru. Düzgün seviyesinde onarılmış duvar, lambri ve masa lambası öne çıksın. Cozy seviyesinde desenli bordo duvar, zengin halı, tablo, avize, kadife şerit ve servis arabası kullan.

### Mevcut sisteme bağlama ve doğrulama

ItemTierConfig.asset içindeki 14 grubu koru. Altı makine yuvası (item.machine_1–6), üç masa takımı (item.table_1–3), tezgâh (item.counter) ve iki odanın ayrı yüzey ve ışık grupları (room.laundromat.surface, room.laundromat.light, room.casino.surface, room.casino.light). Bir yuvadaki yıkama ve kurutma birlikte, her masa kendi sandalyeleriyle yükselir. Aynı tipteki diğer grupların seviyesini değiştirme.

Oda çizimleri yüzeyle ışığın aynı seviyede olduğu örneklerdir. İkisini birbirine bağlama. Mevcut ışık profillerini ve grafik ayarlarını değiştirme. Dekorun görünme eşiklerini VenueTierSetup içinden doğrula. Fincan ve fiş gibi ayrı seviyesi bulunmayan eşyalara yeni satın alma kuralı ekleme.

Kaynaklar için docs/26-mekan-ve-siparis.md §6 ile Assets/_Project/Systems altındaki Upgrades/Data/ItemTierConfig.asset, Venue/Layout/VenueTierState.cs, Venue/Editor/VenueTierSetup.cs, Venue/Runtime/TierOnly.cs ve Venue/Art/Kit/~Source/kit_build.py dosyalarını incele. Mevcut FBX varyantlarını değerlendir, eksikleri aynı kaynak ailesinde tamamla. Prefab bağlantılarını, pivotları, collider ve etkileşim noktalarını koru.

Yeni oyunda Köhne başlangıcını, gün sonu 1 → 2 → 3 geçişlerini ve kayıt yüklemeyi test et. Editör önizlemesi varsayılan olarak Cozy gösterebilir. Aynı odada farklı seviyelerde iki makine yuvası ve iki masa kur. Bir grubun yükselmesinin diğerlerini etkilemediğini, önceki modelin görünmediğini ve yalnızca görünür süslerin çarpışma ürettiğini doğrula. Her odada yüzey ve ışığın dokuz bileşimini kontrol et. Sonuçları grup ve seviye bazında kaydet.

## Karakter kadrosu ve animasyon kontrolleri

Bu 13 rolü ayrı ayrı doğrula. Genel karakter örneği 02 yalnızca modelleme tekniğini gösterir. Kadroda bu bölümdeki rol, kıyafet ve aksesuar tariflerini esas al. Çizimlerdeki diğer renkler, jestler ve aksesuarlar öneridir. Örneğin yaşlı adamın elindeki fotoğraf yeni bir görev gerektirmez. Mevcut grafik ayarlarını koru.

Her karakter için ön, yan ve arka görünüşü birlikte incele. Panoların kadrajları farklı olduğundan boyları oyunda aynı zemin üzerinde karşılaştır. Model, rig, prefab ve animasyon testlerinin sonuçlarını karakter koduyla envantere işle.

### K01 · Çalışan — Oyuncular

![Çalışan modelleme referansı](karakterler/01-calisan.png)

Beyaz tişört ve kot sabit. Önlük ile şapka oyuncunun rengini paylaşır.

Tezgâha uzanırken önlük bacaklara girmesin. İki oyuncuda renklerin bağımsız kaldığını ve yeniden yüklemede korunduğunu doğrula.

### K02 · Emekli amca — Müşteri

![Emekli amca modelleme referansı](karakterler/02-emekli.png)

Kasket, belirgin bıyık, gözlük, ceket ve kravat. Dik duruşlu.

Oturmadan önce kravatını düzeltsin. Sandalyeye yerleşirken elleri ve ceket eteğini kontrol et.

### K03 · Üniversiteli — Müşteri

![Üniversiteli modelleme referansı](karakterler/03-universiteli.png)

Gözlük, kiremit rengi sırt çantası ve kot.

Yürürken çanta askısını kavrasın. Otururken çanta sandalye sırtlığından geçmesin.

### K04 · Ev hanımı — Müşteri

![Ev hanımı modelleme referansı](karakterler/04-ev-hanimi.png)

Beyaz önlük, saç bandı ve kızıl kahve saç.

Beklerken önlüğünü düzeltsin. Oturma sırasında önlük ile dizlerin temasını kontrol et.

### K05 · Takım elbiseli memur — Müşteri

![Takım elbiseli memur modelleme referansı](karakterler/05-memur.png)

Gözlük, takım elbise ve kırmızı kravat.

Gözlüğünü tek parmakla düzeltsin. El yüzü kesmesin, eğildiğinde kravat gövdeye girmesin.

### K06 · Eşofmanlı genç — Müşteri

![Eşofmanlı genç modelleme referansı](karakterler/06-esofmanli.png)

Çizgili kapüşonlu üst, ter bandı ve beyaz spor ayakkabı.

Hızlı yürüyüşten beklemeye geçerken ağırlığını bir ayağına versin. Ayak kaymasını ve kapüşonun boyunla temasını kontrol et.

### K07 · Komşu kadın — Müşteri

![Komşu kadın modelleme referansı](karakterler/07-komsu.png)

Sarı fular ve açık kumral saç.

Selam verirken bakışı el hareketinden önce yönelsin. Başını çevirdiğinde saç ile fuların kesişmesini kontrol et.

### K08 · Obur misafir — Yemek için gelen müşteri

![Obur misafir modelleme referansı](karakterler/08-misafir.png)

Büyük göbek, dolgun yanaklar, bej ceket ve elinde börek.

Böreği ayrı nesne olarak kavrasın. Isırma anında el, börek ve ağız hizasını, oturduğunda gövde ile masa arasındaki boşluğu kontrol et.

### K09 · Kurye — Koli getirir

![Kurye modelleme referansı](karakterler/09-kurye.png)

Turuncu şapka, koyu yelek ve kirli sakal.

Koliyi iki elle taşısın. Teslim sırasında alıcı kavrayınca bıraksın. İptal ve tekrar denemede koli çoğalmasın.

### K10 · Hırsız — Koli çalar

![Hırsız modelleme referansı](karakterler/10-hirsiz.png)

Siyah bere, yüzü örten bandana ve koyu kapüşonlu üst.

Koliyi kavradıktan sonra taşıma pozuna geçsin. Çalma kesilirse kolinin doğru yerde ve tek kopya kaldığını doğrula.

### K11 · Çete lideri — Haraç ister

![Çete lideri modelleme referansı](karakterler/11-lider.png)

Bordo takım, fötr şapka, güneş gözlüğü, bıyık, altın zincir ve beyaz ayakkabı.

Talepte bulunurken kısa bir avuç açma hareketi kullansın. Diyalog bitince poza takılmasın. Zincir yakaya girmesin.

### K12 · Çete adamı — Kavga eder

![Çete adamı modelleme referansı](karakterler/12-cete-adami.png)

Yelek, koyu kırmızı gömlek, güneş gözlüğü, zincir ve kirli sakal.

Gard, hamle, tepki ve toparlanma geçişlerini kontrol et. Temas ve oyun içi vuruş zamanları eşleşsin.

### K13 · Yaşlı adam — Hikâye karakteri

![Yaşlı adam modelleme referansı](karakterler/13-yasli.png)

Kısa boy, beyaz saç, kasket, gözlük ve eski kahverengi ceket. Emekli amcadan ayrı bir siluet.

Konuşurken başını hafifçe kaldırsın ve duraksasın. Kısa boyuna göre bakış hedefini ve sandalye temasını ayarla.

## 1. Kapsamlı proje analizi


Herhangi bir değişiklik yapmadan önce bütün projeyi incele.

- Oyun mimarisi ve kod kalitesi
- Bütün sahneler ve mekanikler
- Karakterler ve animasyonlar
- 3D modeller ve materyaller
- Harita ve çevre tasarımı
- NPC ve yapay zekâ sistemleri
- UI/UX
- Sesler ve efektler
- Performans ve optimizasyon
- Eksik ve çalışmayan özellikler
- Kullanılmayan veya yarım bırakılmış sistemler

Bütün sorunları öncelik seviyelerine göre sınıflandır. Bir görev listesi oluştur ve çalışma boyunca güncel tut. Analiz bittikten sonra doğrudan uygulamaya geç.

## 2. Bütün animasyonların yeniden ele alınması


Oyundaki istisnasız bütün animasyonları tek tek incele. Her animasyonu oyun içerisinde farklı kamera açılarından ve farklı hızlarda test et.

00-hata.png örneğini yeniden üret. Fincanı alma, tutma, içme, bırakma ve eylemi yarıda kesme aşamalarını izle. El bağlantısını, pivotu ve nesne ölçeğini kontrol et. Fincan bileğe girmemeli, bırakılınca ele bağlı kalmamalı. Fişi iterken fiş parmak temasıyla hareket etmeli. Farklı boydaki NPC’lerle tekrarla. Her klip ve geçişin sonucunu ANIMATION_INVENTORY.md dosyasına kaydet.

Şunları kontrol et ve düzelt.

- El ve parmakların nesnelerin içinden geçmesi
- Nesnelerin elde yanlış konumlanması
- Bardak, kart, fiş ve diğer nesnelerin kavranması
- Karakterlerin masa ve sandalyelerle etkileşimi
- Ayakların zeminde kayması ve havada kalması
- Vücut parçalarının birbirinin içinden geçmesi
- Kıyafetlerin vücudun içine girmesi
- Doğal olmayan eklem açıları
- Robotik ve mekanik hareketler
- Animasyonlar arasındaki ani geçişler
- Tekrarlayan ve senkronize NPC hareketleri

Gerektiğinde aşağıdaki teknikleri kullan.

- Inverse Kinematics (IK)
- Animation Blending
- Procedural Animation
- Hand IK ve Foot IK
- Head Tracking ve Look At
- Animation Retargeting
- Root Motion
- Additive Animation
- Animation Layers
- Object Attachment Points
- Doğal ağırlık aktarımı

Karakterlere göz kırpma, nefes alma, etrafına bakma, pozisyon değiştirme ve küçük el hareketleri gibi doğal davranışlar ekle.

Her karakter aynı hareketi aynı anda yapmasın. Animasyonlarda kontrollü çeşitlilik oluştur.

Hareketler doğal, akıcı ve karaktere özgü olmalı. Ağırlık aktarımını ve duruşu gerçek oyun hızında değerlendir.

## 3. Bütün 3D assetlerin kalite revizyonu


Her asset için dosya yolunu, kullanıldığı prefab ve sahneleri, sorunu, koruma veya yeniden üretme kararını ve test sonucunu kaydet. Önce etkileşimli eşyaları ele al. Karakterlerde rig, skin weight ve eklem deformasyonlarını incele. Prefab bağlantılarını, kayıt uyumluluğunu ve animasyon eventlerini koru.

Kalite standardını karşılamayan modelleri Blender veya uygun başka araçlarla sıfırdan üret. Gerektiğinde önce 2D konsept tasarımı hazırla, ardından 3D modelle.

Özellikle şu kategorileri ele al.

- Karakterler ve yüz modelleri
- Saçlar ve kıyafetler
- Eller ve parmaklar
- Masalar ve sandalyeler
- Kartlar ve poker fişleri
- Bardaklar ve içecekler
- Dekorasyon ürünleri
- Duvarlar, zeminler ve tavanlar
- Kapılar ve pencereler
- Aydınlatma elemanları
- Binalar ve dükkânlar
- Arabalar
- Sokak eşyaları
- Bitkiler ve çevre detayları

Her model için aşağıdaki kalite standartlarını uygula.

- Tutarlı sanat tarzı
- Doğru ölçek ve oranlar
- Temiz topology
- Kaliteli UV mapping
- Uygun bevel ve kenar detayları
- Kaliteli texture ve materyaller
- Uygun normal ve roughness detayları
- Doğru pivot noktaları
- Uygun collider yapısı
- Gerektiğinde LOD seviyeleri
- Performansa uygun polygon sayısı

Basit primitive objeleri nihai model olarak bırakma. Placeholder görünümündeki bütün içerikleri değiştir.

Mevcut stylized 3D sanat tarzını koruyarak daha detaylı, karakteristik ve profesyonel bir görsel kimlik oluştur.

Ürettiğin modellerin düzenlenebilir kaynak dosyalarını da sakla.

## 4. Harita ve dış dünyanın geliştirilmesi


Mevcut harita fazla düz, küçük ve cansız hissettiriyor. Oyuncu dükkândan çıktığında yaşayan bir dünyanın parçası olduğunu hissetmeli.

Haritayı mevcut yapıya uygun şekilde genişlet.

- Yeni sokaklar ve ara sokaklar
- Farklı bina cepheleri
- Komşu dükkânlar
- Kaldırımlar ve yol detayları
- Park alanları
- Sokak lambaları
- Trafik levhaları
- Banklar ve çöp kutuları
- Ağaçlar ve bitkiler
- Reklam panoları ve tabelalar
- Rögar kapakları ve yol çizgileri
- Küçük yükseklik farklılıkları
- Çevresel hikâye anlatımı sağlayan detaylar

Haritanın her yerini objelerle doldurmak zorunda değilsin. Doğal boşluklar bırak ancak oyuncunun karşılaştığı manzaralar özenle tasarlanmış olsun.

Harita sınırlarını doğal çevre unsurlarıyla gizle. Dünyanın oyuncunun erişebildiği alanın ötesinde de devam ettiği hissini oluştur.

## 5. Yaşayan NPC sistemi


Dış dünyaya aktif ve bağımsız NPC'ler ekle.

NPC'ler aşağıdaki davranışları sergileyebilsin.

- Sokaklarda yürümek
- Dükkânların önünden geçmek
- Durup etrafa bakmak
- Birbirleriyle sohbet etmek
- Telefonla ilgilenmek
- Banklarda oturmak
- Dükkânlara girip çıkmak
- Yolun karşısına geçmek
- Oyuncuya ve çevredeki olaylara tepki vermek

NPC'ler için uygun bir navigasyon sistemi oluştur.

- Engel algılama
- Birbirinden kaçınma
- Takılma durumundan kurtulma
- Rastgele fakat mantıklı rota seçimi
- Farklı yürüyüş hızları
- Farklı görünüşler ve kıyafetler
- Kamera dışında kontrollü spawn ve despawn
- Performansa uygun NPC yönetimi

NPC'lerin duvarların içinden geçmesini, birbirlerinin üzerine binmesini veya anlamsız şekilde aynı rotada dönmesini engelle.

## 6. Dinamik trafik sistemi


Sabit araçlardan oluşan bir çevre istemiyorum.

Çalışan bir trafik sistemi oluştur.

- Hareket eden araçlar
- Farklı araç modelleri ve renkleri
- Yol takip sistemi
- Kavşak ve dönüş davranışları
- Hızlanma ve yavaşlama
- Araçlar arasında güvenli mesafe
- Yaya ve engel algılama
- Park etmiş araçlar
- Dönen tekerlekler
- Far ve fren lambalarının durumunu mevcut materyal sistemiyle göster. Sahne ışıklarını değiştirme.
- Mesafeye bağlı motor sesleri

Araçların birbirinin içinden geçmesini, aniden kaybolmasını ve oyuncunun önünde belirmesini engelle.

## 7. Mevcut grafiklerin korunması


Render pipeline, shader sistemi, ışıklandırma, GI, gölgeler, yansımalar, AO, anti-aliasing, post-processing, color grading, efekt stili, kamera perspektifi ve kalite ayarlarını değiştirme. Projenin renk paletini koru.

Eşya ve karakterlerin görünümünü geometri, siluet, UV, doku ve mevcut shader ile uyumlu modele özel materyaller üzerinden geliştir. Ortak materyallerde ilgisiz nesneleri etkileyecek değişiklik yapma. Model hatalarını filtre, kamera veya ışık değişikliğiyle gizleme.

Aynı sahne, kamera, çözünürlük ve ışık koşullarında önce ve sonra görüntüleri al. Grafik ayarlarının korunduğunu proje farklarından ve görüntülerden doğrula.

## 8. Gameplay ve game feel


Mevcut bütün oynanış mekaniklerini gerçek bir oyuncu gibi deneyimle.

- Karakter hareketleri
- Kamera kontrolleri
- Nesnelerle etkileşim
- Ekonomi sistemi
- Müşteri davranışları
- Satın alma ve satış işlemleri
- İlerleme sistemi
- Görevler
- Kayıt ve yükleme sistemi
- Menü ve ayarlar
- Oyunun başlangıç ve bitiş akışı

Her etkileşime uygun görsel ve işitsel geri bildirim ekle.

Oyuncunun yaptığı işlemlerin anlaşılır, tatmin edici ve akıcı olmasını sağla.

Eksik, yarım bırakılmış veya çalışmayan mekanikleri tamamla. Mevcut oyun tasarımıyla bağlantısı olmayan gereksiz özellikler ekleme.

## 9. UI/UX ve ses tasarımı


Mevcut arayüz stilini koruyarak okunabilirlik ve kullanım sorunlarını düzelt.

- Tutarlı font ve renk paleti
- Okunabilir metinler
- Responsive arayüz
- Hover ve click animasyonları
- Menü geçişleri
- Tooltip sistemi
- Bildirimler
- Kullanıcı dostu ayarlar
- Farklı çözünürlüklerde doğru görünüm

Ses tarafında çevresel ambiyans, ayak sesleri, araç sesleri, NPC sesleri, nesne etkileşimleri ve arayüz seslerini kontrol et.

Eksik sesleri tamamla. Tekrarlayan seslere doğal varyasyonlar ekle.

## 10. Bug fixing ve kapsamlı QA


Bütün oyunu sistematik olarak test et.

- Runtime hataları
- Null reference hataları
- Fizik ve collision problemleri
- Animasyon hataları
- Görsel clipping sorunları
- Kamera problemleri
- NPC ve pathfinding hataları
- Ekonomi ve envanter hataları
- Save/load problemleri
- Softlock ve hardlock durumları
- Sahne geçişleri
- Eksik referanslar
- Çalışmayan butonlar
- Hatalı oyun durumları
- Memory leak ve performans problemleri

Yeni kod için test yaz. Düzeltilen hatalar için mümkün olduğunda regression testi ekle. Manuel testlerde tekrar adımlarını, beklenen ve gözlenen sonucu kaydet.

Bir hatayı düzeltirken başka bir sistemi bozmadığını doğrula.

## 11. Performans ve optimizasyon


Görsel kaliteyi artırırken performansı koru.

- Object Pooling
- LOD
- Occlusion Culling
- GPU Instancing
- Texture Compression
- Mesh optimizasyonu
- Draw Call optimizasyonu
- Physics optimizasyonu
- NPC güncelleme sıklığı
- Gereksiz bellek kullanımının azaltılması

Aynı donanım, rota ve grafik ayarlarında önce ve sonra ölçüm yap. Yoğun trafikte ve dükkân içinde FPS, kare süresi ve bellek kullanımını karşılaştır. Hedef donanımda 1080p ve stabil 60 FPS hedefle. Donanım bilinmiyorsa test sistemini belirt.

Ölçmediğin performans değerlerini raporlama.

## 12. Zorunlu görsel doğrulama


Bu bölüm kritik önem taşıyor.

Kodun derlenmesi veya modelin oluşturulması bir görevin tamamlandığı anlamına gelmez.

Her önemli görsel değişiklikten sonra aşağıdaki adımları uygula.

- Oyunu çalıştır.
- İlgili sahneyi aç.
- Farklı açılardan ekran görüntüleri al.
- Görüntüleri gerçekten incele.
- Animasyonları hareket halinde ve kare kare kontrol et.
- Önceki sürümle karşılaştır.
- Görsel hataları düzelt.
- Kalite yeterli olana kadar tekrar test et.

Blender'da oluşturduğun modelleri oyuna aktardıktan sonra oyun motoru içerisinde de doğrula.

Görmediğin, çalıştırmadığın veya test etmediğin hiçbir şeyi doğrulanmış olarak işaretleme.

## 13. Otonom çalışma düzeni


- Rutin teknik ve sanatsal kararları kendin ver.
- Kod değişikliğinden önce kısa plan sun. Büyük değişikliklerde proje kurallarındaki onay şartını uygula. Rutin kararlar için tekrar onay isteme.
- Bir sorunla karşılaştığında alternatif çözümler dene.
- Mevcut araçları, MCP bağlantılarını ve uygun skill'leri kullan.
- Bağımsız görevler için uzman alt ajanları paralel çalıştır.
- Her aşamadan sonra sonuçları kontrol et.
- Sadece plan hazırlayıp çalışmayı bırakma.
- Geçici çözümleri nihai çözüm olarak bırakma.
- Mevcut çalışan özellikleri koru.
- Projeyi gereksiz yere baştan yazma.
- Lisanssız veya kullanım hakkı belirsiz asset kullanma.
- Geri döndürülemez işlemler ve ücretli hizmetler dışında rutin kararları kendin yönet.

Proje içerisinde aşağıdaki takip dosyalarını oluştur.

- MASTER_PLAN.md
- TASKS.md
- BUG_TRACKER.md
- ASSET_INVENTORY.md
- ANIMATION_INVENTORY.md
- QA_REPORT.md
- PROGRESS.md

Context sınırına yaklaşırken ilerlemeyi bu dosyalara kaydet. Sonraki oturumun kaldığı yerden devam edebilmesini sağla.

## 14. Tamamlanma kriterleri — Definition of Done


Aşağıdaki koşullar sağlanmadan projeyi tamamlanmış kabul etme.
- [ ] K01–K13 için rol, görünüş ve animasyon kontrolleri gerçek oyun kamerasında tamamlandı.
- [ ] Bütün animasyonlar tek tek incelendi.
- [ ] Belirgin clipping ve temas hataları giderildi.
- [ ] 14 grubun seviye geçişleri, karma yerleşimler, oda kombinasyonları ve kayıt sonrası görünümleri doğrulandı.
- [ ] Bütün assetler kalite değerlendirmesinden geçti.
- [ ] Kalitesiz assetler yeniden üretildi.
- [ ] Harita genişletildi ve detaylandırıldı.
- [ ] Dış dünyada aktif NPC'ler bulunuyor.
- [ ] Dinamik trafik sistemi çalışıyor.
- [ ] Eşya ve karakter kalitesi yükseltildi. Mevcut grafik ayarları ve atmosfer korundu.
- [ ] Bütün temel mekanikler çalışıyor.
- [ ] UI/UX kontrolleri tamamlandı.
- [ ] Ses ve efekt eksikleri giderildi.
- [ ] Bilinen kritik ve yüksek öncelikli hatalar giderildi.
- [ ] Save/load sistemi doğrulandı.
- [ ] Performans testleri gerçekleştirildi.
- [ ] Regression testleri geçti.
- [ ] Oyun baştan sona oynanabiliyor.
- [ ] Temiz bir production build alınabiliyor.
- [ ] Production build ayrıca çalıştırılıp test edildi.
- [ ] Öncesi ve sonrası görsel karşılaştırmaları hazırlandı.

## 15. GitHub ve teslimat


Projenin commit ve yayınlama kurallarına uy. Commit yasaksa commit veya push yapma, değişiklikleri teslimata hazır bırak. Gerekli izinler varsa testler geçtikten sonra yalnızca görev kapsamındaki değişiklikleri mevcut GitHub deposuna ayrı bir geliştirme dalı üzerinden yükle.

- Uygun .gitignore yapılandırmasını kontrol et.
- Büyük dosyalar için gerektiğinde Git LFS kullan.
- API key, token ve gizli bilgileri yükleme.
- Cache ve gereksiz build dosyalarını yükleme.
- Mevcut kullanıcı değişikliklerini koru.
- Force push yapma.
- README ve CHANGELOG dosyalarını güncelle.
- Push yapıldıysa uzak dal ile yerel commit kimliğinin eşleştiğini doğrula.

Son raporda değişen dosyaları, yeniden üretilen assetleri, düzeltilen hataları, test sonuçlarını, performans ölçümlerini, kalan sınırlamaları ve varsa doğrulanmış GitHub bağlantısını paylaş.


