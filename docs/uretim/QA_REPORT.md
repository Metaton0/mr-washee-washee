# Test raporu (#191)

Son güncelleme: 2026-12-24. Test bilgisayarı: i7-13700HX, RTX 4080 Laptop (12 GB), 32 GB RAM, Windows 11.

## Otomatik testler

Bütün EditMode testleri: 1.846 testten 1.845'i geçti, hata yok. Kalan 1 tanesi elle çalıştırılan denge tablosu (`PrintReport`).

## Oyunda yapılan testler

| Test | Adımlar | Beklenen | Görülen |
| --- | --- | --- | --- |
| Baştan sona oyun | 5 gün, 8 kat hız, üç tur (haraç ödenen iki, ödenmeyen bir) | Günler biter, para işler, hata yok | Geçti, Console'da hata yok |
| Steam lobisi | Lobi kur, beş rolü sırayla seç, oyunu başlat, menüye dön, yeniden kur (tek hesap) | Rol görünür, oyun açılır | Geçti; build'de arka arkaya 2, editörde 4 lobi |
| Vuruş | Yumruk, güçlü yumruk ve itme: sandalye, vitrin, masa, ayaktaki ve oturan müşteri | Eşya savrulur ya da kırılır, müşteri sendeler ve düşer | Geçti; build'de ve "Mekanı gez"de |
| Kayıt ve devam | Gün bitir, seviye al, gün başlat, menüye dön, "Devam et" | Para, gün ve seviyeler aynı | Geçti; 8 grup kontrol edildi |
| Eşya seviyeleri | 14 grup × 3 seviye, karma yerleşim, oda başına 9 yüzey ve ışık birleşimi | Tek doğru görünüş açık | 8.988 kontrol, hata yok |
| İki oyuncu | Lobi, rol, gün, sipariş ekranı, defter, menü, seviye alma, çıkış | İkinci oyuncu host ile aynı şeyi görür | Geçti; ayrılınca host'un oyunu sürdü |
| Çete kavgası | Haraç ödenmez, iki oyuncu dövüşür | Gard, darbe, düşme, sonuç | Geçti |
| Alarm ve polis | Zil; iki durak açık bırakılır, sonra hepsi örtülür | Önce yakalanma, sonra temiz | Geçti |
| Kurye ve hırsız | Sigortasız sipariş, hırsız koliyi kapar | Kaçar, koli kaybolur | Geçti |
| Arayüz | Ana menü, lobi, ayarlar, duraklat, defter, gün sonu, geliştirme, build | Okunur, tıklanır, fare doğru anda serbest | Geçti; 4:3, 16:9 ve 21:9 |
| Dil | Türkçe ve İngilizce arasında geçiş | Metinler değişir | Geçti |
| Yayaların ayağı | 15.456 ölçüm | Ayak zeminde | En çok 5 cm, yalnızca bordürde |
| Animasyon | Bütün klipler 13 karakterde; içme ve kart pozları 7 karakterde | Kesişme ve kayma yok | Geçti ([ANIMATION_INVENTORY.md](ANIMATION_INVENTORY.md)) |

## Önce ve sonra

Aynı kamera, aynı grafik ayarı. Her çiftte sol önce, sağ sonra. Eşya görselinde ikişer satır sırayla Köhne, Düzgün ve Cozy.

- [Dükkan, gazino ve sokak (build)](karsilastirma/oyun.jpg)
- [13 karakter](karsilastirma/karakterler.jpg)
- [Eşya seviyeleri](karsilastirma/seviyeler.jpg)

## Performans

Aynı kamera yolu, Windows build, 1920×1080, PC kalite ayarı, gün başlamış. Dört rota, 15'er saniye, sürüm başına iki tur; tablo iki turun ortalaması.

| Rota | FPS önce | FPS sonra | Çizim iş parçacığı (ms) önce → sonra | GPU (ms) önce → sonra |
| --- | --- | --- | --- | --- |
| Dükkan | 60 | 60 | 3,06 → 3,01 | 5,37 → 5,02 |
| Gazino | 60 | 60 | 2,55 → 2,32 | 4,81 → 4,28 |
| Sokak | 60 | 60 | 1,41 → 1,51 | 3,89 → 3,31 |
| Uzun sokak | 60 | 60 | 2,01 → 1,89 | 4,41 → 4,35 |

- Bellek: 186 MB → 200 MB. Build boyutu: 248 MB → 408 MB; farkın 148 MB'ı karakter ve el dokuları.
- Oyunun kendi kare sınırı ve VSync kapalıyken de iki sürüm 60'ta kaldı. Sınırı büyük olasılıkla ekran kartı sürücüsü koyuyor; nedeni kesinleşmedi. Bu yüzden 60'ın üstü ölçülemedi.
- GPU, 16,7 ms'lik kare bütçesinin yaklaşık üçte birini kullanıyor. Ana iş parçacığının süresi bu sınır altında geçerli ölçülemedi, tabloya konmadı.
- 15 saniyede en çok bir kez 37-39 ms süren kare görüldü; eski sürümde de var.
- Daha zayıf bir bilgisayarda ölçülmedi.

## Build

- Önbelleksiz (clean) Windows build: 4 dk 12 sn, 408 MB, 0 hata, 5 uyarı. Uyarıların dördü Effekseer paketinin shader'ından, biri `CustomerDirector` içindeki yalnızca editörde kullanılan alandan; ikisi de bu işten önce vardı.
- Temiz build açıldı: ana menü 25 saniye boyunca yanıt verdi, günlüğünde hata yok.
- Oyun içi rota (oturum, gün, dükkan, gazino, sokak) aynı koddan alınan ölçüm build'inde denendi. O build'de fazladan yalnızca ölçüm bileşeni vardı.

## Rastgele olaylar ve kalabalık (2026-12-24)

Windows build'inde, 1. günde olaylar elle çağrılarak denendi:

- **Düğün ve ünlü konuk:** 5 düğün misafiri (tek oyuncuyla), 1 ünlü ve hayranları geldi. 11 kişinin 11'i farklı yüzdü.
- **Elektrik kesintisi:** İçerisi karardı. Depodaki sigorta E ile açıldı; dokunulmayınca 59-60 sn'de kendiliğinden geldi.
- **Gün içinde gelen polis:** Plana eklenen iki polis de dükkana girdi.
- **Makine arızası:** Olay hatasız çalıştı; hangi makinenin bozulduğu EditMode testiyle denetlendi, oyunda gözle bakılmadı.

Denenmedi: olayların ikinci bilgisayardaki görünüşü ve 2-5. günlerin baştan sona elle oynanması.

## Bilinen

- Oyun penceresi oturum açıkken kapatılırsa günlüğe Steam eklentisinden "Steamworks is not initialized" düşer. Kapanış sırasında olur, oyunu etkilemez. Aynı anda "SelectedLocale is null" satırları da düşebilir: dil sistemi ekranlardan önce kapanıyor.
- Elle alınan build'in yanına `steam_appid.txt` konmazsa Steam lobisi açılmaz ([24-test-ve-build.md](../24-test-ve-build.md)); CI bunu kendisi ekler.

## Denenmeyenler

- İki ayrı bilgisayar ve Steam hesabıyla bağlantı. İki oyunculu testler aynı bilgisayarda yapıldı.
- Üç ve daha fazla oyuncu.
- Kamera ekranından ESC ile çıkma (test edilen günlerde kamera açılmamıştı; sipariş ekranıyla aynı kod, testi var).
- Yarıda kesilen yudum ve fiş iterken parmağın fişe değmesi yakından incelenmedi.
- Mikrofonun ikinci oyuncu gelince açılması: test bilgisayarının mikrofon sürücüsü takılı kaldı.
- Oyunun ses dengesini kulakla dinleme. Seslerin çaldığı ve doğru ayara bağlı olduğu kontrol edildi.
