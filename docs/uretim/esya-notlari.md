# Eşya notları (#191)

Mekan eşyalarının model yenilemesi. Kaynak: `Assets/_Project/Systems/Venue/Art/Kit/~Source/kit_build.py` ve `mwlib.py`; çıktı `../Models/<Dosya>.fbx`. Referans panoları `docs/uretim/referans/` altındadır; yalnız geometri, profil ve malzeme ayrıntısı için kullanıldı.

Dosya adı, nesne adı ve pivot değişmedi. Ölçüler otomatik karşılaştırıldı: kutu farkı en çok %2 (küçük eşyada 2 mm). Tek istisna `Bar_Drink`.

| Dosya | Sorun | Karar | Sonuç | Üçgen (önce > sonra) |
| --- | --- | --- | --- | --- |
| `Dev_Chips` | Düz silindir, kaba lekeler | Yenile | Yuvarlak kenar, 8 krem kenar lekesi, iç halka oluğu; renk, istif ve üst yükseklik aynı | 7748 > 3994 |
| `Bar_Glass` | Saydam boru, köşeli kulp | Yenile | Kalın cidarlı, opak seramik kulplu kupa; dış ölçü, pivot ve kulp yönü aynı | 1312 > 1380 |
| `Bar_Drink` | Bilye bilye köpük | Yenile | Kupanın iç cidarına oturan içki ve kabarık köpük. Yarıçap 47 mm'den 40,8 mm'ye indi (opak kupadan taşmasın diye), yükseklik aynı | 1352 > 1156 |
| `Dev_Card` | Tek baklava, sivri köşe | Yenile | Yuvarlak köşe, çerçeveli kafes sırt deseni, sayı yüzü altta | 1128 > 576 |
| `Dev_CardDeck` | Tek blok | Yenile | Hafif kaymış kart katları, kafes sırt, yanında kupa işaretli açık kart | 940 > 1022 |
| `Dev_Plate` | Yamuk simit, kalın mavi kenar | Yenile | Bilezikli taş tabak, örgülü susamlı simit, ince belli çay bardağı, katlı peçete | 4112 > 2878 |
| `Dev_Money` | Düz yeşil blok | Yenile | Kat kat banknot, çerçeve ve madalyon baskısı, kâğıt kuşak (yazı yok) | 2632 > 1932 |
| `Dev_Carton` | Çok pürüzlü yüzey, düz kutu | Yenile | Ayrı kapak kanatları, yırtık uçlu bant, tutma deliği, etiket; sakin karton malzemesi | 940 > 1000 |
| `Dev_Package` | Aynı pürüz, düz kutu | Yenile | Karton gövde, sicim ve fiyonk, damga, etiket | 1880 > 1444 |
| `Washer_Old` | Ezik ve pas yalnız renk | Yenile | Gerçek ezikler, sarkmış kapak, kenardan yayılan pas, bantlı cam, takoz, boş kâğıt | 4080 > 6674 |
| `Dryer_Old` | Aynı | Yenile | Aynı dil; çekmece yok, altta ızgara var | 3544 > 6498 |
| `Washer_Plain` | Sade kutu, okunmayan çekmece | Yenile | Temiz köşeli gövde, deterjan çekmecesi, iki düğme, metal kapak halkası | 3876 > 3590 |
| `Dryer_Plain` | Aynı | Yenile | Altta geniş ızgara, tambur delikleri görünür | 3376 > 3618 |
| `Washer_Mint`, `Washer_Sky`, `Washer_Butter`, `Washer_Pink` | Düz pahlı kutu | Yenile | İri yuvarlak gövde, renkli pano, çekmece, kabarık kapak halkası, krom çerçeve | 3876 > 3892 |
| `Dryer_Mint`, `Dryer_Sky`, `Dryer_Butter`, `Dryer_Pink` | Aynı | Yenile | Aynı dil; çekmece yerine altta ızgara | 3376 > 3920 |
| `Counter_Old` | Tek kutu, renk farkı | Yenile | Kabarmış laminat, sağ ön köşede iki basamaklı kırık ve yonga çekirdek, bant, bardak izi, teneke kupa | 900 > 6450 |
| `Counter_Plain` | Kaba çizgili tabla | Yenile | Sakin damarlı masif tabla, köşesi aşınmış mavi gövde, üç kapak derzi, zil | 1208 > 3812 |
| `Counter` | Kaba damar, düz cephe | Yenile | Cephede altı pervazlı pano, köşe dikmeleri, yuvarlak kenarlı laminat tabla, mercan süpürgelik; zil, kupa, para kavanozu, defter | 3328 > 4484 |
| `CasinoTable_Plastic` | Düz levha, çubuk ayak | Yenile | Yuvarlak köşeli şişirme tabla, çatlak ve leke, çaprazlı boru ayak, lastik pabuç | 1064 > 1164 |
| `CasinoTable_Wood` | Kaba çizgili ahşap | Yenile | Gönyeli meşe çerçeve, gömme keçe, incelen kare ayak, kavela | 1140 > 576 |
| `CasinoTable_Cozy` | Sivri köşe, düz çubuk ayak | Yenile | Yuvarlak köşeli profilli ceviz kenar, pirinç fitil, torna ayak, pirinç pabuç | 3696 > 4512 |
| `CasinoTableRim` | Dikdörtgen çıta | Yenile | Yuvarlak köşeli, damla profilli kenar | 752 > 576 |
| `Chair_Folding` | Dört ayaklı gri iskelet | Yenile | X makaslı boru iskelet, bombeli oturak, kavisli sırtlık, çatlak | 808 > 1204 |
| `Chair_Wood` | Kaba çizgili ahşap | Yenile | Meşe; oyuk oturak, kaykık dikme, üç çıta, H kayıt | 1692 > 1152 |
| `Chair_Cozy` | Düz sırt, çubuk ayak | Yenile | Kamburlu ceviz çerçeve, kabarık kadife, fitil, torna ön ayak, pirinç pabuç | 2984 > 3736 |
| `PendantLamp` | Basık küre | Yenile | Kubbe abajur, beyaz iç yüz, boyun, görünen ampul | 1052 > 1438 |
| `CasinoLamp` | Düz kasnak | Yenile | Basık yeşil kubbe, pirinç başlık ve kenar | 1188 > 1890 |
| `BareBulb` | Küre ampul | Yenile | Burulmuş kablo, bantlı ek, basamaklı duy, armut ampul | 1280 > 1254 |
| `FluorescentLight` | Düz kutu | Yenile | Trapez reflektör, uç kapakları, duylar, çekme zinciri | 468 > 500 |
| `Chandelier` | Yumurta kristal, kırık kollar | Yenile | Torna gövde, S kollar, mum çanakları, boncuk dizisi, kesme kristaller | 9224 > 6238 |
| `WallSconce` | Plaka ve silindir | Yenile | Oval madalyon, S kol, konik kadife abajur, pirinç bantlar | 1004 > 1290 |
| `Painting` | Dikey şeritler | Yenile | Oymalı çerçeve, paspartu, gün batımında kıyı şehri (geometriyle) | 200 > 437 |
| `WallClock` | İki çubuk ibre | Yenile | Bombeli kasa, dakika çizgileri, sivri ibreler (rakam yok) | 976 > 868 |
| `Corkboard` | Düz notlar, 7 malzeme | Yenile | Meşe çerçeve, köşesi kıvrık notlar, raptiyeler | 2312 > 1436 |
| `PosterSun` | Daire ve iki dikdörtgen | Yenile | Işınlı güneş, bulut, tepeler, ipte çamaşır (yazı yok) | 256 > 729 |
| `Bunting` | Düz ip, tek yüzlü üçgenler | Yenile | İki sarkımlı ip, dikişli iki yüzlü flamalar | 88 > 1386 |
| `PottedPlant` | Elips küre yapraklar | Yenile | Bilezikli saksı, yaylanan sap, orta damarlı kalp yapraklar | 10000 > 2598 |
| `HangingPlant` | Sosis biçimli sarkıklar | Yenile | Üç ipli askı, sarmaşık, küçük kalp yapraklar | 3856 > 3590 |
| `PalmPlant` | Elips küre dallar | Yenile | Boğumlu gövde, yaprakçıklı dallar | 3800 > 3878 |
| `VelvetRope` | Üst üste silindir | Yenile | Tek parça torna dikme, kanca, uç yüksükleri | 3848 > 3628 |
| `DrinkCart` | Köşeli raf, düz şişe | Yenile | Yuvarlak köşeli tepsi, küpeşte, omuzlu şişe, kulplu buz kovası, tekerlek çatalı | 10120 > 9182 |
| `LeakBucket` | Halka yığını, yuvarlak leke | Yenile | Boğumlu tek gövde, kıvrık ağız, tel sap, düzensiz su birikintisi | 3612 > 2534 |
| `Bar_Stool` | Düz minder | Yenile | Kademeli taban, perçinli çember, fitilli minder; hafif yamukluğu korundu | 4268 > 3414 |
| `Bar_Pendant` | Kapalı kubbe | Yenile | Işıyan delikleri olan makine tamburu, krom iç yüz | 1780 > 1984 |
| `TrashBin` | Silindir ve disk | Yenile | Konik gövde, bombeli kapak, kauçuk taban, pedal, menteşe | 852 > 1376 |
| `Laundromat_Island` | Kaba damarlı kaide, iç içe geçen bezler | Yenile | Panolu meşe kaide, fitilli minder, bilezikli tambur, üst üste oturan bezler, yeni ördek gövdesi | 37278 > 33940 |

## Yeni malzemeler

`Kit_GrainHoney`, `Kit_GrainOak` (sakin ahşap damarı), `Kit_EnamelOld`, `Kit_PlasticAged` (köhne yüzeyler), `Kit_Stoneware` (kupa, tabak), `Kit_Carton` (koli). Var olan malzemelerin ayarı değişmedi.

## Açık kalanlar

- Malzeme sayısı 5 hedefini aşanlar: `Laundromat_Island` 12 (önce 16), `Counter` 6 (önce 9).
- Küçük dekor için 4k üçgen hedefini aşanlar: `DrinkCart` 9182, `Chandelier` 6238; ikisi de eskisinden hafif. `Laundromat_Island` 33940, çoğu kumaş.
- `Counter_Old` 900 üçgenden 6450 üçgene çıktı (büyük eşya sınırı 12k).
- `Kit_Crystal` opak olduğu için içki arabasındaki bardaklar ve avize kristalleri saydam görünmez.
- Kupa opak olduğu için içkinin azalması yandan görünmez, yalnız üstten görünür.
- Unity içinde bakıldı: 14 grubun üç seviyesi, oda başına dokuz yüzey ve ışık bileşimi, farklı seviyelerin yan yana durması. Ayrıntı: [QA_REPORT.md](QA_REPORT.md).

## Yenileme turu (#194)

Her eşya kendi fotoğrafına bakılarak yeniden yapıldı: `docs/uretim/referans/yenileme/esyalar/`. Fotoğraf doku olarak kullanılmadı. Biçim `kit_yeni.py` ve `kit_e*.py`'de; renk, kuytu gölgesi, kenar aşınması ve kabartma `pisir.py` ile tek atlasa pişer (`Textures/Bake/<Ad>.png`, `_M`, `_N`), Unity'de tek `Kit_B_<Ad>` malzemesi olur. Kurulum: `MrWashee/Kurulum/Pişmiş Kit Dokuları`. Ölçüler `olcu.py` ile karşılaştırıldı, sınır %2. Çamaşır makineleri hazır paketten geldi, `kit_build.py` onları üretmez.

| No | Dosya | Sonuç | Üçgen (önce > sonra) |
| --- | --- | --- | --- |
| 1 | `Dryer_Old`, `Dryer_Plain`, `Dryer_Mint`, `Dryer_Sky`, `Dryer_Butter`, `Dryer_Pink` | Menteşeli geniş kapak, delikli tambur, krom kol, altta geniş ızgara; köhnede pas, ezik ve yamuk lamel, Cozy'de tek parça yuvarlak gövde | 6498 > 5677, 3618 > 4135, 3920 > 4172, 3920 > 4172, 3920 > 4172, 3920 > 4172 |
| 2 | `Counter_Old`, `Counter_Plain`, `Counter` | Köhne: levha gövde, sıyrılmış laminat, metal bant, kopuk köşe; düzgün: mavi üç kapaklı dolap, masif tabla; Cozy: torna sütunlu meşe panolar, krem tabla, mercan süpürgelik. Çiçek ve sepet eklenmedi (tezgah ortası düğmelere ayrılı) | 6450 > 4417, 3812 > 4256, 4484 > 6153 |
| 3 | `WaitingChairs` | Kıvrık dudaklı tek parça kabuk, sarı/pembe/nane, mavi kiriş, ters V krom ayak; dört koltuk ve sırt yönü aynı | 7656 > 9577 |
| 4 | `RetroTV` | Ahşap kasa, krem ön panel, üç metal düğme, kubbeli V anten, mavi duvar konsolu; ekran ayrı yuva | 1128 > 3166 |
| 5 | `WaterCooler` | Boğumlu mavi damacana, içerlek musluk gözü, kırmızı/mavi musluk, ızgaralı tepsi, yan bardaklık, pirinç ayak | 2552 > 6034 |
| 6 | `Audio_Radio` | Krem gövde, bordo alt kuşak, örgü hoparlör, ışıklı kadran, dikişli deri kulp, anten | 3724 > 3133 |
| 7 | `Dev_Terminal` | Tombul krem monitör, mandallı klavye, spiral kablo; oyun ekranı aynı yerde, fare eklenmedi (kutu sınırı) | 8648 > 4780 |
| 8 | `Dev_RouteButton`, `Dev_DayButton` | Pirinç yuvalı rota düğmesi ve otel zili; renk yuvası ve basma noktası aynı | 2148 > 1635, 2900 > 2820 |
| 9 | `FoldingTable`, `ClothBundle` | Yuvarlak kenarlı ahşap tabla, alt raf, havlular; düğümlü pötikare bohça | 11172 > 5201, 17768 > 2043 |
| 10 | `LaundryBasket_Butter`, `LaundryBasket_Mint`, `Dev_Basket`, `Dev_Money` | Yarıklı plastik sepet, kıvrık ağız, sarkan havlu; para tomarları banda sarılı, üstünde uydurma banknot | 26284 > 3841, 26284 > 3789, 5356 > 4386, 1932 > 646 |
| 11 | `LaundrySacks`, `LostBox`, `BoxStack` | Büzgülü çuvallar, kayıp eşya kutusunda ayı, şemsiye, çorap, eldiven; boş renkli etiketli koliler | 1500 > 4949, 3936 > 3081, 600 > 1174 |
| 12 | `WireCart` | Krom boru çerçeve, tel sepet, pirinç kancalar, siyah tekerlekler | 41364 > 6761 |
| 13 | `SoapDispenser`, `ShelfBottles` | Mercan panelli krem otomat; bez etiketli bidonlar, kutular, havlular, pirinç destekler | 676 > 2120, 5868 > 7940 |
| 14 | `TrashBin`, `WetFloorSign`, `LeakBucket`, `Doormat` | Pedallı nane kova, sarı uyarı levhası, damlalı çinko kova, ördekli lif paspas | 1376 > 1963, 388 > 1052, 2534 > 3571, 188 > 540 |
| 15 | `PriceBoard`, `Corkboard`, `PosterSun`, `OpenSign` | Yeşil çerçeveli fiyat panosu, mantar pano, bantlı afiş, pirinç koldan sarkan tabela; hiçbirinde yazı yok | 424 > 332, 1436 > 1578, 729 > 338, 1344 > 1628 |
| 16 | `HookRail`, `Clothesline`, `Bunting` | Pirinç kancalı ray, çiçekli önlük, kot kasket, anahtarlar; mandallı çamaşır ipi; dikişli flamalar | 1148 > 6452, 54828 > 4687, 1386 > 2420 |
| 17 | `CeilingAirer` | Pirinç makaralar, altı çıtalı ızgara, dantelli havlu, pötikare, gömlek | 6860 > 7371 |
| 18 | `CeilingFan` | Yarıklı pirinç motor, yuvarlak uçlu ahşap kanat, çekme zinciri; dönme ekseni aynı | 2076 > 4577 |
| 19 | `PendantLamp`, `FluorescentLight` | Sarı emaye abajur, burgulu kordon; krem davlumbazlı çift tüp; ışık noktaları aynı. Tavana yaslı lambaya askı kolu eklenmedi (kutu sınırı) | 1438 > 4114, 500 > 1525 |
| 20 | `PottedPlant`, `HangingPlant`, `PalmPlant` | Kalp yapraklı saksı, çiçekli saksıda sarmaşık, pirinç küpte palmiye | 2598 > 7064, 3590 > 5099, 3878 > 7577 |
| 21 | `CasinoTable_Plastic`, `CasinoTable_Wood`, `CasinoTable_Cozy`, `CasinoTableRim` | Köhne plastik, düzgün ahşap, Cozy tornalı ayaklı çuha masa; tabla yüksekliği aynı | 1164 > 2764, 576 > 1705, 4512 > 6828, 576 > 1224 |
| 22 | `Chair_Folding`, `Chair_Wood`, `Chair_Cozy` | Katlanır metal, ahşap, dilimli bordo kadife; oturak yüksekliği aynı | 1204 > 2677, 1152 > 1979, 3736 > 7129 |
| 23 | `Casino_Slot` | Yuvarlak camlı üç tambur (ördek, çorap, köpük), krom kol, ampullü taç | 12656 > 10811 |
| 24 | `Dev_CashRegister` | Pirinç tuşlu eski kasa, açılır çekmece; yazı yok | 15344 > 9869 |
| 25 | `Dev_CctvDesk` | Tüplü ekranlar, düğme sırası, telsiz; ekran yeri aynı | 7780 > 10161 |
| 26 | `Bar_Front` | Kapitone bordo deri, meşe panel, pirinç ayaklık | 16972 > 10901 |
| 27 | `Bar_Stool` | Dikişli yuvarlak minder, tornalı gövde, pirinç halka | 3414 > 5018 |
| 28 | `Bar_Pendant` | Yeşil emaye abajur, pirinç başlık; ışık noktası aynı | 1984 > 5138 |
| 29 | `Bar_NeonDuck` | Cam boru, ayaklar, ahşap pano; ışık yuvaları aynı | 5668 > 4839 |
| 30 | `CasinoLamp`, `WallSconce`, `BareBulb` | Yeşil masa lambası, pirinç aplik, çıplak ampul; ışık noktaları aynı | 1890 > 3992, 1290 > 2488, 1254 > 2530 |
| 31 | `CurtainDoor` | Ahşap çerçeve, bordo kadife, püskül; iki yana açık. Kumaş yere değsin diye alt sınır 5 cm indi | 13876 > 10721 |
| 32 | `Painting`, `Painting_Duck` | Yaldızlı çerçevede Boğaz manzarası; yeni fesli ördek portresi gazinonun ön duvarında | 437 > 3651, yeni > 2971 |
| 33 | `Bar_Glass`, `Bar_Drink`, `Dev_Bottle` | Lale desenli kupa, köpüklü içki, mantarlı şişe | 1380 > 1641, 1156 > 989, 1404 > 1622 |
| 34 | `Dev_Plate`, `Dev_Borek`, `Dev_BorekPaper` | Desenli tabak, kat kat börek, buruşuk kağıt | 2878 > 3296, 540 > 3970, 250 > 797 |
| 35 | `Dev_Cabinet` | Yeşil dolap, dolu raflar, kavanozlar; menteşe ve geçiş aynı | 17144 > 9164 |
| 36 | `Depot_Boiler` | Döküm gövde, göz ve ağız gibi duran kapaklar, borular | 8696 > 10324 |
| 37 | `Power_FuseBox`, `Power_FuseLever` | Açık kapaklı kutu, porselen sigortalar, kol. Açık kapak kutuyu solda 14 cm aşar, oynanış kutusu değişmedi | 5304 > 6115, 612 > 646 |
| 38 | `Depot_Parcels`, `Dev_Package`, `Dev_Carton`, `Dev_Crate` | Bantlı koliler, ipli paket, tahta kasa; yazı yok | 836 > 2102, 1444 > 2024, 1000 > 406, 5640 > 3832 |
| 39 | `Alarm_Money`, `Alarm_LaundryHeap` | Bantlı uydurma banknot tomarları; üstünü tümüyle örten çamaşır yığını | 8836 > 5453, 26704 > 6767 |
| 40 | `Alarm_TableCover`, `Alarm_BarSheet`, `Alarm_Shirt` | Kıvrımlı masa örtüsü, bar çarşafı, gömlek. Fişleri tam örtmesi için masa örtüsü 5 cm aşağıdan başlar | 17288 > 3651, 9252 > 5718, 700 > 808 |
| 41 | `Alarm_Beacon`, `Alarm_Marker` | Kafesli kırmızı lamba, sayaç yuvası aynı | 4152 > 3970, 192 > 16 |
| 42 | `Cop_Bag`, `Cop_Laundry`, `Cop_Boot`, `Cop_BootShaft` | Deri çanta, katlı çamaşır, bot | 1480 > 1949, 1236 > 1529, 1224 > 1537, 1272 > 1254 |
| 43 | `Dev_Envelope`, `Dev_Bat` | Şişkin zarf, bant sarılı sopa; tutma noktası aynı | 1316 > 555, 6476 > 1555 |
| 49 | `Shop_Cat` | Turuncu tekir, çan tasmalı; vitrinin altında hareketsiz süs | yeni > 9635 |
| 50 | `Decor_Rug` | Saçaklı kilim, 1 cm kalın, çarpışması yok | yeni > 10946 |
| 51 | `Decor_Lamp` | Püsküllü pileli abajur; yalnızca abajur parlar, ışık kaynağı yok | yeni > 8975 |
| 52 | `Ledger_Open`, `Ledger_Closed`, `Notebook`, `Newspaper` | Açık ve kapalı muhasebe defteri, kalemli not defteri, gazete; okunur yazı yok | yeni > 605, yeni > 767, yeni > 830, yeni > 933 |
