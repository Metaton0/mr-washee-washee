# Sokak notları (#191)

Dükkanın dışındaki mahalle. Model kaynağı: `Assets/_Project/Systems/Venue/Art/Kit/~Source/street_build.py` (çıktı `../Models/Str_*.fbx`, malzeme listesi `Art/Kit/street_materials.json`). Yerleşim: `Assets/_Project/Systems/Street/Data/street_layout.json`. Kod ve kurulum: [Street README](../../Assets/_Project/Systems/Street/README.md).

> **Öneri (#191):** Canlı sokak ve genişleyen gezinti alanı tasarım dokümanlarında yok, onay bekliyor.

Dışarıdan asset ve AI üretimi yok. Asfalt dokusu repodaki Poly Haven `asphalt_02` fotoğrafından (ASSETS.md'de kayıtlı kaynak klasörü `Art/Kit/PolyHaven~`).

## Yerleşim

- Yakın kaldırım z -0,2 ile -5,2; yol -5,2 ile -13,8 (son 2,2 m park yeri); karşı kaldırım -17,2'ye kadar. Asfalt kaldırımdan 12 cm aşağıda.
- Dükkanın önünde yaya geçidi. Doğuda ışıklı T kavşak ve yan sokak, batıda park, yakın sırada ara sokak.
- Yolun iki ucu dükkan sırasının arkasına kıvrılır, yan sokak arka caddeye çıkar: araçlar binaların ardında doğar ve biter.
- Oyuncu alanı x ±22; karşıda batıda -26,6'ya kadar. Sınırlar bina, bariyer, pano, çit. Asfaltın iki ucunda görünmez duvar kaldı: araç geçtiği için oraya engel konamadı.
- Müşteri, çete ve kurye noktaları boş bırakıldı (testi var).

## Modeller

| Grup | Dosya | Üçgen | Not |
| --- | --- | --- | --- |
| Araçlar | `Str_CarTaxi`, `CarSedan`, `CarHatch`, `CarVan`, `CarMinibus` | 4848 / 4834 / 4440 / 5092 / 5144 | Gövde profili, çamurluk, cam, ayna, far, stop, boş plaka. Boya `Kit_StrCarPaint` yuvası; renk paylaşılan `Kit_StrPaint*` malzemeleriyle değişir |
| Teker | `Str_Wheel` | 638 | Tek model, araçta 4 kopya; X ekseninde döner |
| Dükkanlar | `Str_ShopBakery`, `ShopBarber`, `ShopGreengrocer`, `ShopGrocer` | 11791 / 6700 / 10162 / 11930 | Yazısız simge tabela, dolu vitrin, boncuk perdeli kapı (yaya buradan girer) |
| Evler | `Str_HouseA`, `HouseB` | 10484 / 10170 | Boncuk perdeli apartman kapısı, balkon, pencere |
| Zemin | `Str_Ground`, `ParkGround` | 1463 / 1305 | Yol, çizgiler, kavşak, bordür, köşe çıkıntıları; park 31 cm yüksekte, iki basamak |
| Zemin ayrıntısı | `Str_CurbRamp`, `Manhole`, `Drain`, `TreeGrate`, `DirtPile` | 580 / 990 / 152 / 458 / 860 | Rögar artık döküm kapak |
| Sokak eşyası | `Str_Bench`, `TrashCan`, `Dumpster`, `PostBox`, `Hydrant`, `ElectricBox`, `Billboard`, `CafeTable` | 604 / 840 / 810 / 739 / 572 / 407 / 1781 / 1276 | Pano yazısız: tişört ve köpük |
| Trafik | `Str_TrafficLight`, `SignCrossing`, `SignNoWalk`, `SignMinibus`, `Bollard`, `Cone`, `RoadBarrier` | 1276 / 317 / 670 / 508 / 428 / 156 / 636 | Bariyerler kaldırımın ucunda doğal sınır |
| Bitki | `Str_TreePlane`, `TreeRound`, `Cypress`, `Hedge`, `Bush`, `FlowerBed` | 2784 / 2064 / 808 / 480 / 320 / 680 | Yaprak kümeleri; tepe göz hizasının üstünde |
| Park ve ara sokak | `Str_IronFence`, `Swing`, `Fountain`, `AlleyGate`, `LaundryLine`, `CableSpan` | 732 / 436 / 1306 / 2342 / 570 / 300 |  |
| Ufuk | `Str_FarBlock`, `SkylineA`, `SkylineB` | 60 / 1466 / 866 | Düşük poligon; yolun uçlarını ve arka sırayı kapatır |
| Telefon | `Str_Phone` | 56 | Yayanın elinde |

Bir araç dört tekeriyle en çok 7696 üçgen (sınır 9000).

## Bütçe

| Parça | Üçgen |
| --- | --- |
| Durgun mahalle (172 parça, 6 park etmiş araç, 3 trafik ışığı) | 289.899 |
| Bunun eski `Ext_*` bina ve lambaları (sokakta zaten vardı) | yaklaşık 87.000 |
| 6 hareketli araç (varsayılan) | en çok 46.176 |
| Yeni içerik, 8 araçla | yaklaşık 264.500 (sınır 350.000) |

Yayalar mevcut karakter modelleridir, sayıya girmez.

## Yenileme turu (#194)

Dükkan cephesi, araçlar ve sokak eşyaları `docs/uretim/referans/yenileme/esyalar/` fotoğraflarına bakılarak yeniden yapıldı. Yukarıdaki tabloların bu modellere ait sayıları eskidir, güncel sayı burada. Bir araç dört tekeriyle en çok 7834 üçgen (sınır 9000).

| No | Dosya | Sonuç | Üçgen (önce > sonra) |
| --- | --- | --- | --- |
| 44 | `Str_Phone` | Kapaklı telefon, ışıklı ekran yuvası | 56 > 1196 |
| 45 | `Ext_ShopFacade`, `Ext_Door`, `Ext_WindowFrame` | Nane çubuklu tente, yeşil doğrama, çiçeklik, kiremit saçak, yazısız simgeli pano; adın yazdığı tabela aynı. Tente ve doğrama eskisinden taşkın | 1452 > 11883, 1232 > 1817, 520 > 3094 |
| 46 | `Str_CarTaxi`, `Str_Wheel` | Sarı köşeli sedan, damalı kuşak, ışıklı tepe levhası; boya yuvası aynı | 4848 > 5102, 638 > 572 |
| 47 | `Str_CarSedan`, `Str_CarHatch`, `Str_CarVan`, `Str_CarMinibus` | Kareli burun, krom tampon, iki renk minibüs ve kamyonet. Minibüsün eski bagajı fotoğrafta yok, 24 cm alçaldı; kamyonet rafı 11 cm yükseldi | 4834 > 4826, 4440 > 4806, 5092 > 5250, 5144 > 5546 |
| 48 | `Str_Bench`, `Str_TrashCan`, `Str_PostBox`, `Str_Hydrant`, `Str_Bollard`, `Str_CafeTable`, `Str_Dumpster` | Yeşil bank, ahşap çıtalı kova, sarı posta kutusu, kırmızı musluk, baba, çay masası, konteyner | 604 > 1108, 840 > 1261, 739 > 1553, 572 > 2618, 428 > 797, 1276 > 2245, 810 > 1967 |
