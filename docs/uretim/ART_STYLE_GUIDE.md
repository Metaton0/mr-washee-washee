# Görsel stil rehberi (#191)

> **Öneri:** Stil kararı ekipçe onaylanmadı ([docs/12](../12-gorsel-ve-assetler.md)). Bu rehber oyunda şu an duran görünüşü tarif eder; yeni modeller buna uymalı.

Örnekler: [referans/](referans/). Referanslar yalnızca **modelleme kalitesi** içindir; ışığı, renk tonu ve kadrajı oyuna taşınmaz.

## Değişmeyenler

Render pipeline, shader'lar, ışık profilleri, post-processing, kamera açısı ve kalite ayarları bu işte değişmedi. Bir model kötü görünüyorsa modeli düzelt, ışığı ya da kamerayı değil.

## Biçim

- İri, yuvarlak, hafif abartılı siluet. Keskin kenar yok; her kenarda görünür pah.
- Önce uzaktan okunan ana kütle, sonra orta ayrıntı (dikiş, perçin, kulp), en son yüzey izi.
- Primitive (düz küp, silindir, küre) son model olamaz.
- Ekranda okunacak yazı modele yazılmaz (yerelleştirme): tabelalar simgeyle anlatır.

## Karakterler

- 22 karakterin yüzü, gövdesi, saçı ve duruşu ayrı heykeldir. Biri ötekinin renk değişimi değildir. Renk çeşitleri (`_2`, `_3`) aynı kişinin başka günkü hali değil, kalabalıktaki başka biridir: ten, saç ve kıyafet birlikte değişir.
- Baş gövdeye göre iri, eller iri ve beş parmaklı. Kumaşta büyük, sakin kıvrımlar.
- Gerçek bir kişiye benzetilmez. `08-misafir` panosundan yalnızca siluet ve kıyafet alındı, yüz özgündür.
- Oyuncu rengi yalnızca önlük ve şapkadadır; tişört ve kot sabittir.

## Eşya seviyeleri

| Seviye | Dil |
| --- | --- |
| Köhne | Ezik, pas, bant, kırık laminat; **iyi modellenmiş** ama yıpranmış |
| Düzgün | Temiz, sade, işlevsel; az süs |
| Cozy | Yuvarlak, renkli, kabarık döşeme, pirinç ve ceviz |

Üç seviye üç ayrı modeldir, yalnızca renk farkı yetmez. Dış ölçü, pivot ve üst yüzey yüksekliği seviyeler arasında aynı kalır (masadaki fiş, kart ve bardak havada kalmasın).

## Malzeme

Paylaşılan `Kit_*` malzemelerini kullan. Yeni görünüş gerekiyorsa yeni malzeme ekle; ortak malzemenin ayarını değiştirme.
