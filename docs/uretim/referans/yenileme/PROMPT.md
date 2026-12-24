# Oyunun eşyalarını ve karakterlerini yenile

Oynanış, kayıt, ağ, prefab yapısı ve etkileşimler aynı kalacak. Yalnızca görünüş yenileniyor.

## Ne değişecek, ne değişmeyecek

**DEĞİŞECEK** (her birinin referans resmi var):

| Ne | Kaç | Referans |
| --- | --- | --- |
| Çamaşır makinesi (`Washer_*`) | 6 model, hazır | `camasir-makinesi.jpg`, **tek geçerli örnek** |
| Eşya grupları | 52 | `esyalar/<ad>.jpg`, liste aşağıda |
| Karakterler | 22 | `../karakterler-v2/<id>-yuz.jpg` ve `<id>-govde.jpg` |

**DEĞİŞMEYECEK:** en alttaki "Dokunma" listesindeki 22 eşya grubu; ışık, kamera, oda düzeni, oynanış, arayüz, kayıt, ağ, sesler. Bu dosyada adı geçmeyen hiçbir şeye dokunma.

## Çamaşır makinesi

- Görünüş yalnızca `camasir-makinesi.jpg` gibi olacak: solda **Köhne** (`Washer_Old`: sararmış, paslı, camı bantlı, takozlu), ortada **Düzgün** (`Washer_Plain`: beyaz, çelik halkalı), sağda **Cozy** (`Washer_Mint/Sky/Butter/Pink`: krem gövde, renkli halka, pano ve taban).
- **Mavi gövdeli makine yanlış.** Üst üste makineli bir resimden yapıldıysa geri al.
- Modeller hazır: `Assets/_Project/Systems/Venue/Art/Kit/` altındaki `Washer_*.fbx`, `Kit_Washer_*.mat` ve `Washer_*` dokuları bu resme göre yapıldı. **Bunları kullan, yeniden modelleme.** Unity'de henüz açılmadılar: içe aktarınca pembe malzeme, yanlış yön, havada durma var mı bak, yalnızca bunları düzelt.
- `kit_build.py` topluca çalışırsa bu dosyaların üstüne yazar. Yalnızca fonksiyon adı vererek çalıştır, `Washer_*` üretimini kapat.

## Önce oku

`AGENTS.md`, `docs/12-gorsel-ve-assetler.md`, `docs/18-ekip-is-akisi.md`, `docs/uretim/ART_STYLE_GUIDE.md`, `docs/uretim/ASSET_PRODUCTION_GUIDE.md`, `docs/uretim/esya-notlari.md`, `docs/uretim/sokak-notlari.md`.

## Sıra ve çalışma şekli

Çamaşır makinesi → E1 → 4 karakter (1. tur) → E2 → E3 → kalan 18 karakter → E4 → E5 → E6.

- Hepsini durmadan yap. Turlar arasında onay bekleme, soru sorma. Karakter dosyasındaki "dur" ve "önce sor" kuralları da bu işte geçerli değil.
- `main`'de çalışma, `main`'e birleştirme. Issue, dal ve PR kuralları `docs/18`'deki gibi.
- Her eşya grubu ve her karakter ayrı commit. Bozulanı geri al, not et, sonrakine geç. Her tur sonunda dalı push et.
- Yapılanları bu klasörde `ILERLEME.md` içine işaretle. Oturum kesilirse oradan sürdür.
- Karar gereken yerde en güvenli olanı seç: yeni mekanik ve yeni ışık ekleme, oyunun adının yazdığı tabela kalsın, kedi hareketsiz süs olsun.

## Resimleri nasıl kullan

- Resim, biçim ve parça rehberidir. Modeli mevcut Blender koduyla (`Assets/_Project/Systems/Venue/Art/Kit/~Source/`) sen üret. Resmi doku olarak kullanma, üstünden doku çıkarma, yapay zeka ile 3D model üretme.
- `stil-gazino.jpg` yalnızca genel hava içindir. Oda düzenini, ışığı ve kadrajı oyuna taşıma.
- Bir resmin arkasında ya da vitrininde çamaşır makinesi görünürse onu örnek alma. Bu klasörde önceki paketten kalmış `stil-camasirhane.jpg` varsa sil, kullanma.
- **Renkler temiz ve canlı kalsın.** Resimler fazla kahverengi ve eskitilmiş. Çamaşırhane: krem, nane, pudra, tereyağı sarısı. Gazino: bordo, ceviz, koyu yeşil, pirinç. Yıpranma yalnızca Köhne seviyede olsun.
- Her köşeye vida ve pirinç köşebent koyma. Eşya başına birkaç iri, okunaklı ayrıntı yeter.
- Yazı ve marka yok. Açılar arasında fark varsa ön görünüş doğrudur.

## Bozulmaması gerekenler

- Dosya adı, nesne adı, alt parça adları, pivot, `.meta` ve dış ölçü. Aşağıdaki ölçüler bugünkü modelin genişlik × derinlik × yüksekliğidir, en çok %2 oynasın. Resimdeki oran farklıysa **ölçü kazanır.**
- Tabla ve oturak yükseklikleri, çarpışma kutuları, etkileşim, ışık, el ve tutma noktaları.
- Üç seviyeli eşyada her seviye ayrı model olsun, renk değişimiyle geçiştirme.
- Üçgen bütçesi: büyük eşya 12 bin, küçük eşya 4 bin, araç tekerleriyle 9 bin.
- Ortak `Kit_*` malzemelerinin ayarı. Yeni görünüş gerekirse yeni malzeme ekle.
- Işık profilleri, kamera, kalite ve proje ayarları.

## Her eşya için sıra

1. Bugünkü modelin resmini çek, sakla. O modeli kullanan kodu ve prefab'ı bul, hareketli parçalarını not et.
2. Blender'da üret, referansla **aynı açıdan** yan yana aç, farkları yaz, düzelt. En az iki kez karşılaştır.
3. Ölçü, pivot, nesne adları ve üçgen sayısını eskisiyle otomatik karşılaştır.
4. Unity'ye al, ilgili kurulum menüsünü çalıştır, en az üç açıdan bak, eşyayı Play'de kullan.
5. `esya-notlari.md` ya da `sokak-notlari.md` tablosuna satırını ekle.

En sonda göster: her eşya için referans, eski ve yeni hali yan yana, bir de oyun içinden ekran görüntüsü. Testler geçmeli, Console'da yeni hata ya da uyarı olmamalı. Yapmadığın ya da deneyemediğin şeyi açıkça yaz.

## Eşya listesi

### E1 · Çamaşırhanenin ana eşyaları

**1. Kurutma makinesi, 3 seviye** · `esyalar/kurutma-makinesi.jpg`

- `Dryer_Old` · 0.64 × 0.71 × 0.90 m · bugün 3695 üçgen · `kit_build.py`
- `Dryer_Plain` · 0.64 × 0.71 × 0.90 m · bugün 1837 üçgen · `kit_build.py`
- `Dryer_Mint` · 0.64 × 0.71 × 0.90 m · bugün 1954 üçgen · `kit_build.py`
- `Dryer_Sky` · 0.64 × 0.71 × 0.90 m · bugün 1954 üçgen · `kit_build.py`
- `Dryer_Butter` · 0.64 × 0.71 × 0.90 m · bugün 1954 üçgen · `kit_build.py`
- `Dryer_Pink` · 0.64 × 0.71 × 0.90 m · bugün 1954 üçgen · `kit_build.py`

Resimde yalnızca kurutma var. Köhne, düzgün ve cozy (nane) örneği; Sky, Butter ve Pink aynı modelin öteki renkleri. Halka, krom ve renk tonu `camasir-makinesi.jpg` ile takım olsun. Çekmece yok, altta geniş ızgara var.

**2. Tezgah, 3 seviye** · `esyalar/tezgah.jpg`

- `Counter_Old` · 2.60 × 0.76 × 1.20 m · bugün 3889 üçgen · `kit_build.py`
- `Counter_Plain` · 2.68 × 0.80 × 1.19 m · bugün 2241 üçgen · `kit_build.py`
- `Counter` · 2.75 × 0.85 × 1.29 m · bugün 2497 üçgen · `kit_build.py`

Üç seviye. Üst yükseklik aynı, ortadaki etkileşim alanı boş. Resimdeki çiçek ve sepeti ekleme, zil ve kupa uçta kalsın.

**3. Bekleme sandalyeleri** · `esyalar/bekleme-sandalyeleri.jpg`

- `WaitingChairs` · 2.06 × 0.53 × 0.88 m · bugün 3796 üçgen · `kit_build.py`

Kabuk biçimli plastik oturak, sarı, pembe ve nane. Bugünkü oturak sayısını, aralığını ve yüksekliğini koru (oturan NPC'ler buna bağlı).

**4. Eski televizyon** · `esyalar/televizyon.jpg`

- `RetroTV` · 0.42 × 0.39 × 0.68 m · bugün 564 üçgen · `kit_build.py`

Ahşap kasa, bombeli cam, düğmeler, V anten. Ekran yüzeyi ayrı kalsın.


### E2 · Çamaşırhane, küçük eşyalar

**5. Su sebili** · `esyalar/su-sebili.jpg`

- `WaterCooler` · 0.32 × 0.35 × 1.44 m · bugün 1148 üçgen · `kit_build.py`

Saydam damacana, iki musluk, damlalık, bardaklık.

**6. Tezgah radyosu** · `esyalar/radyo.jpg`

- `Audio_Radio` · 0.32 × 0.15 × 0.44 m · bugün 1800 üçgen · `kit_build.py`

Deri saplı, kumaş ızgaralı. Dış ölçü bugünküyle aynı.

**7. Tezgah bilgisayarı** · `esyalar/bilgisayar.jpg`

- `Dev_Terminal` · 0.62 × 0.62 × 0.51 m · bugün 4386 üçgen · `kit_build.py`

Bombeli tüplü ekran, kıvırcık kablolu klavye. Oyunun arayüzünün açıldığı ekran yüzeyi aynı yerde ve boyutta kalsın.

**8. Tezgah düğmeleri** · `esyalar/dugmeler.jpg`

- `Dev_RouteButton` · 0.16 × 0.16 × 0.11 m · bugün 1022 üçgen · `kit_build.py`
- `Dev_DayButton` · 0.22 × 0.22 × 0.13 m · bugün 1414 üçgen · `kit_build.py`

Parlak kubbe düğme, metal halka. Basılan parça ayrı nesne olarak ve aynı adla kalsın. Oyundaki renk anlamlarını değiştirme.

**9. Katlama masası ve bohça** · `esyalar/katlama-masasi.jpg`

- `FoldingTable` · 1.40 × 0.75 × 1.08 m · bugün 5558 üçgen · `kit_build.py`
- `ClothBundle` · 0.62 × 0.60 × 0.37 m · bugün 8904 üçgen · `kit_build.py`

Tabla yüksekliği aynı. Çizgili kumaş bohça.

**10. Çamaşır sepetleri** · `esyalar/sepetler.jpg`

- `LaundryBasket_Butter` · 0.55 × 0.41 × 0.40 m · bugün 13162 üçgen · `kit_build.py`
- `LaundryBasket_Mint` · 0.55 × 0.41 × 0.40 m · bugün 13162 üçgen · `kit_build.py`
- `Dev_Basket` · 0.55 × 0.41 × 0.40 m · bugün 2698 üçgen · `kit_build.py`
- `Dev_Money` · 0.39 × 0.27 × 0.08 m · bugün 868 üçgen · `kit_build.py`

Oval delikli kalın plastik sepet. Tutma kulpları el pozuyla aynı yerde. **Para gerçek banknota benzemesin:** uydurma desen, portre ve yazı yok.

**11. Torbalar ve kutular** · `esyalar/torba-kutu.jpg`

- `LaundrySacks` · 0.97 × 0.76 × 0.35 m · bugün 780 üçgen · `kit_build.py`
- `LostBox` · 0.51 × 0.34 × 0.40 m · bugün 1968 üçgen · `kit_build.py`
- `BoxStack` · 0.62 × 0.48 × 1.04 m · bugün 312 üçgen · `kit_build.py`

Büzgü ipli çuvallar, kayıp eşya kutusu, etiketli koliler.

**12. Tel çamaşır arabası** · `esyalar/tel-araba.jpg`

- `WireCart` · 0.69 × 0.46 × 1.34 m · bugün 20540 üçgen · `kit_build.py`

Üst askılı tel araba. İtme kolu aynı yükseklikte.

**13. Deterjan otomatı ve raf** · `esyalar/deterjan.jpg`

- `SoapDispenser` · 0.30 × 0.13 × 0.50 m · bugün 346 üçgen · `kit_build.py`
- `ShelfBottles` · 1.60 × 0.28 × 0.75 m · bugün 2862 üçgen · `kit_build.py`

Kollu deterjan makinesi, kulplu şişeler. Etiketler boş.

**14. Çöp, kova, uyarı tabelası, paspas** · `esyalar/temizlik.jpg`

- `TrashBin` · 0.29 × 0.32 × 0.46 m · bugün 708 üçgen · `kit_build.py`
- `WetFloorSign` · 0.30 × 0.32 × 0.59 m · bugün 202 üçgen · `kit_build.py`
- `LeakBucket` · 0.75 × 0.60 × 0.32 m · bugün 1233 üçgen · `kit_build.py`
- `Doormat` · 1.20 × 0.70 × 0.01 m · bugün 98 üçgen · `kit_build.py`

Pedallı nane çöp kovası, uyarı levhası, kova, ördekli paspas.

**15. Duvar panoları ve tabelalar** · `esyalar/duvar-panolari.jpg`

- `PriceBoard` · 0.50 × 0.02 × 0.60 m · bugün 184 üçgen · `kit_build.py`
- `Corkboard` · 0.76 × 0.04 × 0.56 m · bugün 756 üçgen · `kit_build.py`
- `PosterSun` · 0.60 × 0.02 × 0.83 m · bugün 313 üçgen · `kit_build.py`
- `OpenSign` · 0.60 × 0.04 × 0.30 m · bugün 718 üçgen · `kit_build.py`

Yazı yok, simgeyle anlatım.

**16. Askı, ip ve flamalar** · `esyalar/asilanlar.jpg`

- `HookRail` · 0.80 × 0.12 × 0.83 m · bugün 566 üçgen · `kit_build.py`
- `Clothesline` · 3.03 × 0.06 × 0.48 m · bugün 27452 üçgen · `kit_build.py`
- `Bunting` · 4.00 × 0.01 × 0.22 m · bugün 608 üçgen · `kit_build.py`

Önlük, şapka, anahtar, gömlekler, flamalar.

**17. Tavan çamaşır askısı** · `esyalar/tavan-askisi.jpg`

- `CeilingAirer` · 1.90 × 0.62 × 1.04 m · bugün 3417 üçgen · `kit_build.py`

Makaralı ahşap askı, dantelli havlular.

**18. Tavan vantilatörü** · `esyalar/vantilator.jpg`

- `CeilingFan` · 1.42 × 1.42 × 0.51 m · bugün 1036 üçgen · `kit_build.py`

Pirinç gövde, dört ahşap kanat. Dönen parça ve dönme ekseni aynı.

**19. Çamaşırhane lambaları** · `esyalar/camasirhane-lambalari.jpg`

- `PendantLamp` · 0.34 × 0.34 × 0.87 m · bugün 760 üçgen · `kit_build.py`
- `FluorescentLight` · 1.30 × 0.26 × 0.09 m · bugün 257 üçgen · `kit_build.py`

Emaye abajur ve çift flüoresan. Işık noktasının yeri değişmesin.

**20. Bitkiler** · `esyalar/bitkiler.jpg`

- `PottedPlant` · 0.67 × 0.61 × 1.39 m · bugün 1406 üçgen · `kit_build.py`
- `HangingPlant` · 0.38 × 0.37 × 1.26 m · bugün 2112 üçgen · `kit_build.py`
- `PalmPlant` · 1.36 × 1.34 × 1.49 m · bugün 2340 üçgen · `kit_build.py`

Kalp yapraklı saksı, askılı sarmaşık, palmiye.


### E3 · Gazino

**21. Oyun masası, 3 seviye** · `esyalar/oyun-masasi.jpg`

- `CasinoTable_Plastic` · 1.50 × 0.85 × 0.76 m · bugün 525 üçgen · `kit_build.py`
- `CasinoTable_Wood` · 1.60 × 0.90 × 0.78 m · bugün 272 üçgen · `kit_build.py`
- `CasinoTable_Cozy` · 1.60 × 0.90 × 0.81 m · bugün 2240 üçgen · `kit_build.py`
- `CasinoTableRim` · 1.70 × 1.00 × 0.05 m · bugün 288 üçgen · `kit_build.py`

Üç seviye, **üçünün de üst yüzeyi bugünkü yükseklikte.** Fiş, kart ve bardak havada kalmasın. `CasinoTableRim` yeni kenara uysun.

**22. Sandalye, 3 seviye** · `esyalar/sandalye.jpg`

- `Chair_Folding` · 0.42 × 0.41 × 0.91 m · bugün 586 üçgen · `kit_build.py`
- `Chair_Wood` · 0.44 × 0.42 × 0.95 m · bugün 552 üçgen · `kit_build.py`
- `Chair_Cozy` · 0.46 × 0.44 × 1.01 m · bugün 1860 üçgen · `kit_build.py`

Üç seviye. Oturak yüksekliği aynı. Cozy olan yivli kadife sırtlı.

**23. Tek kollu makine** · `esyalar/kollu-makine.jpg`

- `Casino_Slot` · 0.87 × 0.74 × 1.79 m · bugün 6283 üçgen · `kit_build.py`

Çamaşır makinesi kapağının içinde makaralar. Kol ve çarpışma kutusu aynı yerde.

**24. Yazar kasa** · `esyalar/yazar-kasa.jpg`

- `Dev_CashRegister` · 0.84 × 0.62 × 1.35 m · bugün 7358 üçgen · `kit_build.py`

Pirinç süslü eski kasa. Çekmece ve etkileşim noktası aynı.

**25. Kamera masası** · `esyalar/cctv.jpg`

- `Dev_CctvDesk` · 1.24 × 0.64 × 1.30 m · bugün 3900 üçgen · `kit_build.py`

Tüplü monitör, kumanda, masa kamerası. Ekran yüzeyi ayrı ve aynı boyutta.

**26. Bar tezgahı** · `esyalar/bar-tezgahi.jpg`

- `Bar_Front` · 2.90 × 0.81 × 1.67 m · bugün 8380 üçgen · `kit_build.py`

Kapitone kadife, pirinç ayak borusu. Üstteki raf görüşü ve servisi kapatıyorsa ekleme.

**27. Bar taburesi** · `esyalar/bar-taburesi.jpg`

- `Bar_Stool` · 0.40 × 0.40 × 0.78 m · bugün 1780 üçgen · `kit_build.py`

Bordo kadife, perçinli çember, basamaklı pirinç taban. Oturak yüksekliği aynı.

**28. Bar sarkıtı** · `esyalar/bar-sarkiti.jpg`

- `Bar_Pendant` · 0.32 × 0.32 × 0.89 m · bugün 992 üçgen · `kit_build.py`

Delikli makine tamburu abajur.

**29. Neon ördek tabelası** · `esyalar/neon-ordek.jpg`

- `Bar_NeonDuck` · 0.67 × 0.06 × 0.57 m · bugün 2836 üçgen · `kit_build.py`

Silindir şapkalı neon ördek.

**30. Gazino lambaları** · `esyalar/gazino-lambalari.jpg`

- `CasinoLamp` · 0.61 × 0.61 × 1.08 m · bugün 992 üçgen · `kit_build.py`
- `BareBulb` · 0.10 × 0.10 × 1.14 m · bugün 649 üçgen · `kit_build.py`
- `WallSconce` · 0.16 × 0.25 × 0.25 m · bugün 655 üçgen · `kit_build.py`

Yeşil emaye, çıplak ampul, kadife aplik. Işık noktası değişmesin.

**31. Perdeli geçit** · `esyalar/perde.jpg`

- `CurtainDoor` · 1.63 × 0.11 × 2.27 m · bugün 6974 üçgen · `kit_build.py`

Resimde kapalı çizilmiş. **Oyundaki gibi iki yana açık kalsın, geçiş kapanmasın.** Yalnızca kumaş, ahşap çerçeve ve püskülü al.

**32. Duvar tablosu ve dekor tablosu** · `esyalar/tablo.jpg`

- `Painting` · 0.80 × 0.04 × 0.60 m · bugün 191 üçgen · `kit_build.py`

Boğaz manzarası bugünkü `Painting` olsun. Fesli ördek portresi yeni bir ek tablo, gazinoda boş bir duvara as.

**33. Kupa, içki ve şişe** · `esyalar/bardak-sise.jpg`

- `Bar_Glass` · 0.15 × 0.10 × 0.15 m · bugün 722 üçgen · `kit_build.py`
- `Bar_Drink` · 0.08 × 0.08 × 0.14 m · bugün 664 üçgen · `kit_build.py`
- `Dev_Bottle` · 0.08 × 0.08 × 0.24 m · bugün 666 üçgen · `kit_build.py`

Lale desenli kupa, yeşil şişe. Kulp, el tutuşu ve kırık şişe parçaları bugünkü gibi çalışsın.

**34. Tabak ve börek** · `esyalar/yiyecek.jpg`

- `Dev_Plate` · 0.44 × 0.23 × 0.08 m · bugün 1455 üçgen · `kit_build.py`
- `Dev_Borek` · 0.05 × 0.05 × 0.15 m · bugün 290 üçgen · `kit_build.py`
- `Dev_BorekPaper` · 0.06 × 0.06 × 0.11 m · bugün 225 üçgen · `kit_build.py`

Susamlı simit, ince belli çay, su böreği. El ve ağız hedefleri aynı.


### E4 · Depo ve alarm

**35. Gizli geçit dolabı** · `esyalar/depo-dolabi.jpg`

- `Dev_Cabinet` · 1.64 × 0.51 × 2.35 m · bugün 8814 üçgen · `kit_build.py`

Yeşil boyalı dolap. Gizli geçiş kanadı bu model: menteşe tarafı, açılma yönü ve derinlik aynı.

**36. Suratlı kazan** · `esyalar/kazan.jpg`

- `Depot_Boiler` · 1.11 × 0.82 × 3.20 m · bugün 4120 üçgen · `kit_build.py`

Yüze benzeyen yuvarlak kazan. Baca ve boru uçları duvar ve tavanla aynı noktada.

**37. Sigorta kutusu** · `esyalar/sigorta.jpg`

- `Power_FuseBox` · 0.46 × 0.14 × 1.23 m · bugün 2464 üçgen · `kit_build.py`
- `Power_FuseLever` · 0.13 × 0.19 × 0.04 m · bugün 282 üçgen · `kit_build.py`

Kapağı açık pano, kollu şalter. `Power_FuseLever` ayrı parça ve dönme ekseni aynı.

**38. Koliler ve kargo paketi** · `esyalar/koliler.jpg`

- `Depot_Parcels` · 0.65 × 0.54 × 0.94 m · bugün 434 üçgen · `kit_build.py`
- `Dev_Package` · 0.60 × 0.46 × 0.40 m · bugün 722 üçgen · `kit_build.py`
- `Dev_Carton` · 0.51 × 0.50 × 0.50 m · bugün 484 üçgen · `kit_build.py`
- `Dev_Crate` · 1.00 × 1.00 × 1.00 m · bugün 2940 üçgen · `kit_build.py`

Sicimli paketler, karton kutu, ahşap kasa. Tutma noktaları aynı.

**39. Para yığını ve çamaşır** · `esyalar/para-yigini.jpg`

- `Alarm_Money` · 0.86 × 0.69 × 0.68 m · bugün 4542 üçgen · `kit_build.py`
- `Alarm_LaundryHeap` · 1.44 × 1.49 × 0.81 m · bugün 13349 üçgen · `kit_build.py`

Kirli çamaşır yığını ve para. **Uydurma banknot, portre yok.**

**40. Alarm örtüleri** · `esyalar/alarm-ortuleri.jpg`

- `Alarm_TableCover` · 2.10 × 1.46 × 0.71 m · bugün 8665 üçgen · `kit_build.py`
- `Alarm_BarSheet` · 3.00 × 0.23 × 1.49 m · bugün 4593 üçgen · `kit_build.py`
- `Alarm_Shirt` · 0.49 × 0.03 × 0.36 m · bugün 327 üçgen · `kit_build.py`

Örtünün altındaki masa, bar ve yığını tam gizlemesi şart.

**41. İkaz lambası** · `esyalar/ikaz-lambasi.jpg`

- `Alarm_Beacon` · 0.62 × 0.21 × 0.55 m · bugün 2012 üçgen · `kit_build.py`
- `Alarm_Marker` · 0.21 × 0.05 × 0.25 m · bugün 93 üçgen · `kit_build.py`

Kafesli kırmızı lamba. Ünlem yerine bugünkü ok işareti kalsın.

**42. Sivil polis ipuçları** · `esyalar/polis-isaretleri.jpg`

- `Cop_Bag` · 0.32 × 0.11 × 0.57 m · bugün 724 üçgen · `kit_build.py`
- `Cop_Laundry` · 0.35 × 0.27 × 0.16 m · bugün 624 üçgen · `kit_build.py`
- `Cop_Boot` · 0.14 × 0.30 × 0.15 m · bugün 588 üçgen · `kit_build.py`
- `Cop_BootShaft` · 0.15 × 0.18 × 0.16 m · bugün 636 üçgen · `kit_build.py`

Kanvas çanta, katlı gömlekler, postallar.

**43. Haraç zarfı ve sopa** · `esyalar/zarf-sopa.jpg`

- `Dev_Envelope` · 0.30 × 0.28 × 0.03 m · bugün 686 üçgen · `kit_build.py`
- `Dev_Bat` · 0.07 × 0.80 × 0.07 m · bugün 3242 üçgen · `kit_build.py`

Mühürlü zarf, sargılı sopa. Tutma noktası aynı. Paralar uydurma.

**44. Yaya telefonu** · `esyalar/telefon.jpg`

- `Str_Phone` · 0.07 × 0.01 × 0.14 m · bugün 56 üçgen · `street_build.py`

Ördek süslü tuşlu telefon. Bugünkü model düz siyah kutu.


### E5 · Sokak

**45. Dükkan cephesi** · `esyalar/dukkan-cephesi.jpg`

- `Ext_ShopFacade` · 12.70 × 4.25 × 5.06 m · bugün 858 üçgen · `kit_build.py`
- `Ext_ShopSign` · 5.20 × 0.20 × 0.92 m · bugün 11155 üçgen · `kit_build.py`
- `Ext_Door` · 1.61 × 1.47 × 2.32 m · bugün 620 üçgen · `kit_build.py`
- `Ext_WindowFrame` · 2.16 × 0.37 × 1.57 m · bugün 268 üçgen · `kit_build.py`

Yeşil doğrama, nane tente, simgeli tabela, çiçeklik. **Kapı ve pencere boşlukları iç mekanla aynı yerde**, resimdeki küçük dükkan oranını alma. Oyunun adının yazdığı tabela kalsın.

**46. Taksi** · `esyalar/taksi.jpg`

- `Str_CarTaxi` · 1.99 × 4.36 × 1.51 m · bugün 4848 üçgen · `street_build.py`
- `Str_Wheel` · 0.21 × 0.66 × 0.66 m · bugün 638 üçgen · `street_build.py`

Sarı, damalı. Gövde ve `Str_Wheel` ayrı, tekerlek yerleri aynı. Marka benzerliği ve yazı yok.

**47. Diğer araçlar** · `esyalar/araclar.jpg`

- `Str_CarSedan` · 1.96 × 4.43 × 1.31 m · bugün 4834 üçgen · `street_build.py`
- `Str_CarHatch` · 1.84 × 3.66 × 1.37 m · bugün 4440 üçgen · `street_build.py`
- `Str_CarVan` · 2.11 × 4.56 × 1.88 m · bugün 5092 üçgen · `street_build.py`
- `Str_CarMinibus` · 2.24 × 5.36 × 2.31 m · bugün 5144 üçgen · `street_build.py`

Dört araç, renkli. Renk çeşitleri koddan geliyorsa gövde rengini sabitleme.

**48. Bank, çöp ve sokak eşyaları** · `esyalar/sokak-mobilyasi.jpg`

- `Str_Bench` · 1.66 × 0.57 × 0.89 m · bugün 604 üçgen · `street_build.py`
- `Str_TrashCan` · 0.55 × 0.55 × 1.16 m · bugün 840 üçgen · `street_build.py`
- `Str_PostBox` · 0.45 × 0.45 × 1.28 m · bugün 739 üçgen · `street_build.py`
- `Str_Hydrant` · 0.41 × 0.37 × 0.73 m · bugün 572 üçgen · `street_build.py`
- `Str_Bollard` · 0.20 × 0.20 × 0.88 m · bugün 428 üçgen · `street_build.py`
- `Str_CafeTable` · 1.58 × 0.65 × 0.82 m · bugün 1276 üçgen · `street_build.py`
- `Str_Dumpster` · 3.02 × 1.35 × 1.28 m · bugün 810 üçgen · `street_build.py`

Bank, çöp kovası, posta kutusu, yangın musluğu, çay masası, konteyner.


### E6 · Oyunda olmayanlar (yeni eklenecek)

**49. Mekan kedisi** · `esyalar/kedi.jpg`

- Yeni model

Turuncu tekir. Çamaşırhanede hareketsiz süs, yolu kapatmasın.

**50. Dekor: halı** · `esyalar/hali.jpg`

- Yeni model

Ördek motifli kilim. Oda zeminiyle çakışmasın, takılma yapmasın.

**51. Dekor: ayaklı lamba** · `esyalar/ayakli-lamba.jpg`

- Yeni model

Püsküllü ayaklı lamba. Yeni ışık kaynağı ekleme, yalnızca abajur parlasın.

**52. Defterler ve gazete** · `esyalar/defterler.jpg`

- Yeni model

Muhasebe defteri, not defteri, kalem, gazete. Tezgah ve masa süsü.

## Dokunma: bunların bugünkü modeli kalıyor

Bekleme adası (`Laundromat_Island`), Duvar saati (`WallClock`), Avize (`Chandelier`), Ördek yarışı panosu (`Casino_DuckRace`), Neon kart simgeleri (`NeonSuits`), Kadife şerit (`VelvetRope`), İçki arabası (`DrinkCart`), Fişler ve kartlar (`Dev_Chips`, `Dev_Card`, `Dev_CardDeck`), Bar arkası içki dolabı (`Bar_Back`), Borulu pikap (`Audio_Turntable`), Depo rafları (`Depot_ShelfLong`, `Depot_ShelfShort`), Kayıp çoraplar panosu (`Depot_SockWall`), Gizli zil ördeği (`Alarm_Duck`), Mahalle apartmanları (`Ext_BuildingA`, `Ext_BuildingB`, `Ext_BuildingC`, `Ext_BuildingD`, `Ext_BuildingE`), Eski evler (`Str_HouseA`, `Str_HouseB`), Komşu dükkanlar (`Str_ShopBakery`, `Str_ShopBarber`, `Str_ShopGreengrocer`, `Str_ShopGrocer`), Sokak lambası, trafik ışığı, tabelalar (`Ext_StreetLamp`, `Str_TrafficLight`, `Str_SignCrossing`, `Str_SignMinibus`, `Str_SignNoWalk`, `Str_Billboard`), Yol çalışması ve elektrik (`Str_Cone`, `Str_RoadBarrier`, `Str_DirtPile`, `Str_ElectricBox`, `Str_CableSpan`, `Str_LaundryLine`, `Str_AlleyGate`), Ağaç ve çalılar (`Str_TreePlane`, `Str_TreeRound`, `Str_Cypress`, `Str_Bush`, `Str_Hedge`, `Str_FlowerBed`, `Str_TreeGrate`), Park (`Str_Fountain`, `Str_Swing`, `Str_IronFence`, `Str_ParkGround`), Yol ve zemin parçaları (`Str_Ground`, `Str_CurbRamp`, `Str_Manhole`, `Str_Drain`), Uzak şehir silueti (`Str_FarBlock`, `Str_SkylineA`, `Str_SkylineB`).
