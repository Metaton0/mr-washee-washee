# Venue

Mekanın greybox yerleşimi: önde çamaşırhane, arkasında depo, deponun perdesinin arkasında gazino odası, odanın köşesinde bar. Görsel değil, yerleşim ve ölçek. Assembly: `MrWashee.Venue`. Tasarım: [docs/05](../../../../docs/05-demo-gunler.md#1-gün-anahtarlar), sahne düzeni [docs/14](../../../../docs/14-git-ve-unity.md#çakışma-önleme-kuralları).

> **Durum (#141):** Mekan Faz 2 ölçüsünde ([docs/26](../../../../docs/26-mekan-ve-siparis.md)): genişlik 12 m; çamaşırhane z 0-10, depo z 10-14, gazino z 14-25. Çamaşırhane ile gazino arasında depo var. Kurulum: `Editor/VenueLayoutSetup.cs` (bkz. aşağıda).
>
> **Durum (#5, #6):** Greybox yerleşim ve yer işaretleri var. `Venue` sahnesinde geçici yürüyücü yerine Player sisteminin `PlayerSpawner`'ı duruyor: lobiden "Oyunu başlat" ile gelinince her oyuncuya karakter doğar; ana menüdeki "Mekanı gez" (#62) ağsız açar, yerel host kurulur ve aynı yoldan tek oyuncu doğar.

## Sahneler ve prefab'lar

`Venue` sahnesi açılınca `VenueRoot` içindeki `VenueSceneLoader`, `VenueConfig`'teki alt sahneleri additive yükler. Her alt sahnede yalnızca bir prefab örneği var; prefab'lar dünya koordinatında yerleşik, sahnede (0, 0, 0)'da durur.

| Sahne | Prefab | İçerik |
| ----- | ------ | ------ |
| `Venue` | `VenueRoot`, `PlayerSpawner` (Player sistemi, prefab değil), `CustomerDirector` (Customers sistemi, prefab değil), `Audio_CurtainMuffle` (Audio prefab'ı) | Alt sahne yükleyici; oyuncu doğurucu (`PlayerSpawner` + `LocalPlaySession`, bkz. Player README); müşteri akışı ve çalışma anında NavMesh (bkz. Customers README); müzik boğukluğu. |
| `Venue_Laundromat` | `Laundromat` | 12 × 10 m çamaşırhane, sokak, giriş kapısı (1,4 × 2,3 m) ve iki vitrin, tezgah, bekleme bankı, arka duvarda depo kapısı (x 3, 1,4 m). `Depot` çocuğu: 12 × 4 m depo, raflar, çamaşır torbaları, kargo paketleri; arka duvarında perdeli gazino geçidi (x 3, 1,6 m). |
| `Venue_BackRoom` | `BackRoom` | 12 × 11 m gazino odası, 3 tahta masa + tabureler. |
| `Venue_Bar` | `Bar` | Gazinonun sol arka köşesinde bar tezgahı ve raf (arka ve sol duvara yaslı). |
| `Venue_Lighting` | `VenueLights` | Güneş + odalara nokta ışıklar (çamaşırhane soğuk beyaz, arka oda sıcak). Gerçek zamanlı, bake yok. Depoda loş sıcak `Light_Depot`. |

Ölçek: tavan 3,2 m; oyuncu kapsülü 1,8 m boy, 0,3 m yarıçap kabul edildi. Test, bu kapsülün sokaktan kapıdan girip depo kapısından depoya, perdeden gazinoya geçebildiğini kontrol eder (sokak → depo → perde → gazino).

### Yaylı giriş kapısı (#199)

- `Runtime/SpringDoor.cs` (`NetworkBehaviour`): çamaşırhane girişinde menteşeli kanat (`HingeJoint` + yay). Yalnızca kanada değen (merkezi kanat düzlemine 0,5 m) karakter iter, kapı onun önünden öbür yana açılır, kapı ağzı boşalınca yay geri getirir ve kapı sönerek sallanır. Kimin hangi yöne ittiği düz C#'ta: `Layout/SpringDoorLogic.cs`.
- Fizik yalnızca host'ta; açı `SyncVar` ile gider, istemcide kanat kinematiktir ve açıyı yumuşatarak izler.
- Oyuncu, müşteri ve ragdoll kanada takılmaz, kapıyı yaklaşınca iter: müşteri yolu ve kapıdan atılan NPC'nin "dışarı atıldı" sayılması ([docs/13](../../../../docs/13-kavga-fizik.md)) değişmez. Fırlatılan eşya kanada gerçekten çarpar.
- Sahne: `Venue` içinde `Door_Entrance` (ağ nesnesi, NavMesh saymaz). Kasa `Laundromat` prefab'ında `Ext_DoorFrame`. Modeller `Art/Kit/~Source/kit_door.py` ile `Ext_Door`'dan ayrıldı.
- Ayarlar: `Data/SpringDoorConfig.asset` (yay, sönüm, en büyük açı, itme mesafesi, ağ adımı).
- Kurulum: `Editor/SpringDoorSetup.cs`, menü `MrWashee/Kurulum/Yaylı Kapılar`. Tekrar çalıştırılabilir.
- Testler: `Tests/SpringDoorTests.cs` (itme kuralı, menteşe fiziği, sahne bağlantıları).

> **Öneri (#199):** docs'ta kapının davranışı yazmıyor; iki yöne açılma, kimsenin kanada takılmaması ve sayılar öneridir. Depo girişinde kadife perde (`CurtainDoor`) kalır; `SpringDoorSetup.Doors`'a satır eklenerek ikinci kapı kurulabilir.

### Depo görünüşü (#170)

`Editor/DepotLookSetup.cs`, menü `MrWashee/Kurulum/Depo görünüşü` (kapalıyken `-executeMethod MrWashee.Venue.Editor.DepotLookSetup.Run`). `Laundromat.prefab` içindeki düz raf ve koli kutularının yalnızca çizimini kapatır, çarpıştırıcıları kalır; `Depot/DepotLook` altına dolu rafları, kolileri, kazanı, kayıp çoraplar panosunu ve lambaları kurar. `Venue Buyut` yeniden çalıştırılırsa ardından bu da çalıştırılır. Modeller: `Art/Kit/~Source/kit_build.py` (`depot_*`).

### Depo ve gazino girişi (#141, #203)

- Gazino girişinde (3, 0, 14) çamaşırhanenin iç kapısındaki perdenin **kapalı** hali durur (karar Ferhat, 2026-12-30, #203, #209): `CurtainFrame` (çerçeve, boru, halkalar) ve `CurtainCloth` (iki kanat kumaş). Yerleri `CozyKitConfig` `depot` satırlarında, çarpıştırıcı yok.
- `CurtainPassage` yer işareti perdenin yerindedir. Müzik boğukluğu yalnızca derinliğe göre değişir.
- Kumaş: `Runtime/ClothCurtain.cs` yakındaki `Rigidbody` ve `CharacterController`'ları bulur, `Layout/CurtainSim.cs` (Verlet noktaları + uzaklık kısıtları, Jakobsen) gövde kumaşa **değince** kumaşı öne iter ve kanatları yana kaydırır (yaklaşınca açılmaz, karar Ferhat, 2026-12-31), `Layout/CurtainSkin.cs` modeli ızgaraya bindirir. Ayarlar `Data/CurtainConfig.asset`. Her makinede kendi başına çalışır, ağa bir şey yazmaz; kimse yokken hesap durur.
- Unity'nin `Cloth` bileşeni kullanılmadı: yalnızca elle atanan küre ve kapsüllere tepki verir, gelen geçen müşteri ve eşya için listeyi sürekli değiştirmek gerekir; geçen kişi kumaşın yanlış tarafında kalınca perde takılır. Bizimki kumaşı hep yana iter, takılmaz.
- Model ve doku `Art/Kit/~Source/perde_kapali.py` ile `CurtainDoor`'dan üretilir. Işık probundan aydınlanır.
- Eski dönen dolabın kodu (`SecretCabinet`, `CabinetLogic`) sahnede kullanılmıyor.

> **Öneri:** Depo yeni alt sahne değil, `Laundromat` prefab'ının `Depot` çocuğu: build ayarlarına dokunmamak için.

### Kurulum (`Editor/VenueLayoutSetup.cs`)

Unity açıkken `MrWashee/Kurulum/Venue Buyut`, kapalıyken `-batchmode -executeMethod MrWashee.Venue.Editor.VenueLayoutSetup.Run`. Tekrar çalıştırılabilir: kabukları (duvar, zemin, tavan) `VenueLayoutConfig` ölçüleriyle baştan kurar, depo ışığını yeniler. **Bir kerelik taşıma:** eski düzendeki yer işaretleri, yer tutucular, bar, ışıklar ve `Venue` sahnesindeki eşyalar `VenueLayout.LegacyDelta` ile yeni yerine kayar (yan duvardakiler duvarla, gazinodakiler +6 m, bar köşesi arka-sol duvara); `VenueLayoutConfig.LegacyMigrated` işaretlenir. `CustomerDirector._navigationBounds` yeni mekanı kapsayacak şekilde büyütülür.

### Gazino görünüşü (#174)

`Editor/CasinoLookSetup.cs`, menü `MrWashee/Kurulum/Gazino görünüşü`. `BackRoom.prefab` altında `CasinoLook`: iki tek kollu makine (sol duvar) ve ördek yarışı panosu (ön duvar). Yıkılabilir duvarlara bir şey asılmaz. Yalnızca dekor.

### Gazino genişletme: yıkılabilir duvar (#143)

- Gazinonun sağ duvarı üç parçadır: `Wall_Right_Front`, yıkılabilir `Wall_Breakable_casino_ext` (gazino başından 2 m sonra, 5,2 m boy) ve `Wall_Right_Back`.
- Arkadaki 6 × 11 m oda `Room_casino_ext` olarak `BackRoom` prefab'ında baştan kapalı durur; zemini, tavanı, duvarları ve ışığı vardır.
- Duvarı build modu yıkar (Upgrades `BuildController`): duvarı kapatır, odayı açar.
- Adlar ve oda id'si (`room.casino_ext`): `Layout/VenueRooms.cs`.
- Ölçüler `VenueLayoutConfig`'te: `ExtensionWidth`, `BreakableStart`, `BreakableLength`. Alanları Upgrades'e `CasinoArea()`, `ExtensionArea()` ve `BreakableRange()` verir.
- Yalnızca bu kısmı yeniden kurmak için: `MrWashee/Kurulum/Venue Genisletme Odasi`, ya da `-executeMethod MrWashee.Venue.Editor.VenueLayoutSetup.RunExtension`. BackRoom kabuğunu ve müşteri NavMesh sınırını yeniler; diğer prefab'lara dokunmaz.

### Küçük başlangıç: kapalı başlayan iki bölüm (#155)

Mekan küçük başlar (karar Efe, docs/26 §1). İki bölüm L biçimli ara duvarla kapalıdır. Duvar `Wall_Breakable_<oda>` (`_Across` ve `_Along` iki parça), oda kökü `Room_<oda>` (boş, kapalı).

| Oda id'si | Neresi | Baştan açık kalan | Ölçü (`VenueLayoutConfig`) |
| --------- | ------ | ----------------- | -------------------------- |
| `room.casino_back` | Gazinonun arka-sağı: 3. masa ve CCTV yeri | Ön bölüm (masa 1 ve 2, yazar kasa, gazino girişi) ve bara giden sol koridor | `_casinoBackStart` 5,4 m, `_casinoBackCorridor` 3,6 m; `CasinoBackArea()`, `CasinoOpenAreas()` |
| `room.laundromat_left` | Çamaşırhanenin sol arkası: bekleme köşesi (sandalyeler, su sebili, şişe rafı) | Tezgahın arkası (iki ucundan girilir), makineler, bekleme adası | `_laundromatLeftStart` 4,85 m, `_laundromatLeftWidth` 3,4 m; `LaundromatLeftArea()` |

- Odayı build modu (Upgrades) açar; sırası ve fiyatı `BuildConfig`'te. Açık odalar her makinede `Layout/VenueRoomState.cs`'te durur; oyun yokken hepsi kapalıdır.
- Kapalı bölüme kullanılan bir şey (yer işareti, ağ nesnesi) konmaz: `VenueSmallStartTests` denetler. Oyuncunun geçtiği aralıklar da orada gerçek kapsül ölçüsüyle denenir.
- **Kurulum:** `Editor/SmallStartSetup.cs`, menü `MrWashee/Kurulum/Venue Kucuk Baslangic` (kapalıyken `-executeMethod MrWashee.Venue.Editor.SmallStartSetup.Run`). Çamaşırhanenin duvarını kurar, öbür duvarlar gibi kaplar (`CozyKitSetup.DressWall`), eşyaları `CozyKitConfig`'teki yerlerine alır. Işık pişirmez: duvar ışığını tek bir probdan alır (`Cozy_ProbeAnchor`).
- Tam kurulum (`Venue Buyut`, sonra `Cozy Stil`) iki duvarı da kurar ve pişirir. Ardından bu menü en son bir kez daha çalıştırılır: çamaşırhanenin duvarını yeniden problu yapar (`VenueSmallStartTests` öyle bekler).

## Yer işaretleri (diğer sistemler için)

Her prefab'ta `Anchors` altında boş `Transform`'lar. Adlar `VenueAnchors.cs`'te sabit; kodda bu sabitleri kullan.

| Prefab | Yer işareti | Kullanacak sistem |
| ------ | ----------- | ----------------- |
| `Laundromat` | `EntranceDoor`, `CounterWorker`, `CounterCustomer`, `PasswordNote` (tezgah altı), `CurtainPassage` (gazino girişi, z 14) | Entry, Customers, Combat, Audio |
| `Laundromat` | `MachineSlot_1..6` (sağ duvar, ön yüz -X) | Machines, Laundering |
| `Laundromat` | `PlayerSpawn_1..5` | Player, Networking |
| `Laundromat` | `WaitingChair_1..5` (ortadaki minderli ada) | Customers |
| `BackRoom` | `TableSlot_1..3` | Tables |
| `Bar` | `BartenderSpot`, `BarServePoint` | Bar |
| `Bar` | `BarStool_1..3` | Customers |

`Placeholders` altındaki kutular (makineler, masalar) yalnızca görünsün diye var. İlgili sistem kendi prefab'ını yer işaretine koyduğunda bu kutuları **Venue görevi üzerinden** (ya da bu README'yi güncelleyerek) kaldırır.

## Önizleme yürüyücüsü (GEÇİCİ)

`Preview/VenuePreviewWalker.cs` + `Prefabs/PreviewWalker.prefab`: ağsız, tek kişilik birinci şahıs gezinti. **#6'da `Venue` sahnesinden kalktı**; gerçek oyuncu (Player sistemi) doğuyor. Dosyalar silinmedi, kaldırılması ayrı bir karar.

## Deneme küpleri (GEÇİCİ)

`Venue` sahnesinde `TestProps` altında Player sisteminin deneme prefab'ları: 2 `GrabbableCube` (tut/fırlat). Tezgahın arkasında, ara duvarın önünde (x −5,6 ve −5; z 4,4): oyuncu doğma noktalarına yakın, müşteri yolunun dışında, baştan açık bölümde. Sahne `NetworkObject`'leri olarak hem lobiden "Oyunu başlat" ile hem "Mekanı gez"de ağda doğar.

> **Öneri:** Geçicidir; gerçek etkileşimli eşyalar ve kırılabilen mobilyalar (#16/#35) gelince `TestProps` kaldırılır.

## Veri (ScriptableObject)

- `Data/VenueLayoutConfig.asset` (#141): oda ölçüleri, kapı/dolap genişliği, dolabın açısı ve hızı, müşteri açma yarıçapı ve kapanma gecikmesi, eski düzen değerleri (taşıma için). Kod: `Layout/VenueLayout.cs` (düz C#).
- `Data/VenueConfig.asset`: alt sahne listesi, ESC ile dönülen sahne, yürüyücünün hız/fare/yerçekimi değerleri. Yeni: `Assets > Create > MrWashee > Venue > Venue Config`.

## Malzemeler

`Materials/Greybox_*.mat`: URP Lit, düz renk. Yalnızca bölgeleri ayırt etmek için (zemin, duvar, ahşap, perde, makine, sokak). Cozy stil kurulumu sahnelerde ve prefab'larda bunları `Materials/Cozy/` ile değiştirir; dosyalar silinmez.

## Cozy stil (#145, öneri: Ferhat'ın onayını bekler)

> **Öneri:** Mekanın görünüşü "cozy": çamaşırhane krem duvar, mint zemin ve makine, sarı tezgah, sıcak beyaz ışık; gazino koyu kırmızı duvar, yeşil çuha masa, kadife sandalye, turuncu loş ışık. Stil kararı [docs/12](../../../../docs/12-gorsel-ve-assetler.md) gereği Ferhat'ındır; geri almak için Greybox malzemeleri yerinde durur.

- **Ayar:** `Data/CozyStyleConfig.asset` (palet, Greybox→Cozy eşleşmeleri, prefab parça kuralları, ışık rengi/şiddeti, ortam ışığı, post-process, lightmap ve ışık probu ayarları). Sayı koda gömülü değil.
- **Kurulum:** `Editor/CozyStyleSetup.cs`. Menü `MrWashee/Kurulum/Cozy Stil` (pişirir, ~1-2 dk) ya da `Cozy Stil (pisirmeden)`. Kapalıyken `-batchmode -executeMethod MrWashee.Venue.Editor.CozyStyleSetup.Run -quit` (**`-nographics` olmadan**, pişirme GPU ister). Tekrar çalıştırılabilir.
- **Ne kurar:** `Materials/Cozy/Cozy_*.mat`; Laundromat/BackRoom/Bar prefab'larında ve Props (masa, sandalye, kırık halleri), Baskets (sepet) prefab'larında malzeme; mimari parçalar (duvar, zemin, tavan) statik + lightmap; ışıklar Mixed ve yumuşak gölgeli; `Venue_Lighting` sahnesinde `Cozy_Volume` (global Volume + `Data/CozyVolumeProfile.asset` + `VenueCameraStyle`), `Cozy_LightProbes` (hareketli eşya ve oyuncular için), `Cozy_Reflections` (oda başına kutu yansıma probu); `Data/CozyLighting.lighting` ve pişmiş `Scenes/Venue/` (lightmap ~1,7 MB, LFS).
- **Sıra:** oda ölçüsü değişirse önce `VenueLayoutSetup` (ya da `Venue Tavan Kenarlari`), sonra `Cozy Stil`. Pişmiş ışık eski kalırsa duvar ışığı yanlış görünür.
- `Runtime/VenueCameraStyle.cs`: oyuncu kamerasında (Player prefab'ına dokunmadan) post-process ve SMAA'yı açar.
- Tavanlar duvar üstünü örter (`VenueLayoutSetup.CeilingWidth`): köşedeki ışık sızıntısı çizgisi bunun için.

### Cozy denemesindeki 12 bilinen sorunun durumu (docs/12)

| # | Durum |
|---|---|
| 1 | Çözüldü: mimari statik ve pişmiş, eşyalar ışık probundan aydınlanıyor |
| 2 | Zaten var: Props'ta `*_Fractured` prefab'ları; Cozy malzemesi onlara da uygulandı |
| 3 | Lightmap küçük tutuldu (~1,7 MB); oda değişince kurulum yeniden çalışır |
| 6 | Çözüldü: duvar/tavan köşesindeki ışık sızıntısı (tavan genişletildi, gölge bias ayarlı) |
| 11 | Mekan kedisi eklendi (aşağıda) |
| 12 | Game kamerasından (göz hizası 1,65 m) ekran görüntüsüyle kontrol edildi |
| 4, 5, 7, 8, 9, 10 | Dioramanın eşyaları modüler set olarak yeniden yapıldı ve gerçek mekana yerleşti (aşağıda "Cozy dekor") |

### Cozy dekor (#145, öneri)

Onaylanan stil denemesindeki (stil4) çamaşırhanenin gerçek mekandaki hali: pembe-krem dama zemin, mint fayans lambri ve beyaz korkuluk, krem sıva, karo tavan; üst üste pastel çamaşır ve kurutma makineleri, ahşap panelli tezgah, katlama masası, tel araba, bekleme sandalyeleri, saksılar, şişe rafı, vantilatör, saat, bayrak süsü, mantar pano, kadife perdeli depo kapısı; gazinoda duvar kâğıdı, halı, koyu ahşap lambri, masa lambaları, aplikler, tablolar.

- **Modeller:** `Art/Kit/Models/*.fbx` (62 parça) Blender'da kodla üretilir: `Art/Kit/~Source/kit_build.py` (+ `mwlib.py`, `realism.py`). Yeniden üretmek: `blender -b --factory-startup -P Art/Kit/~Source/kit_build.py`; tek parça için sonuna `-- chandelier` gibi fonksiyon adı (saniyeler sürer). Malzeme listesi `Art/Kit/kit_materials.json`'a yazılır. Kurallar: ön yüz +Z, orijin zemin teması (duvar eşyasında arka yüz, tavan eşyasında tavan), 1 UV birimi = 2 m. Dış asset yok.
- **Ayar:** `Data/CozyKitConfig.asset`: oda çapaları (id, prefab, üst nesne, oda başlangıcı), eşya yerleşimleri (model, oda id, odaya göre konum, yön, collider), görüntüsü kapanan greybox parçalar, yüzey dokuları (desen, iki renk, metre), lambri (oda, duvar malzemesi, yükseklik, malzeme, korkuluk).
- **Kurulum:** `Editor/CozyKitSetup.cs` (`CozyStyleSetup` pişirmeden önce çağırır; tek başına menü `MrWashee/Kurulum/Cozy Dekor (pisirmeden)`; yalnızca eşyaların yerini ve yönünü ayardan yazmak için `MrWashee/Kurulum/Cozy Kit Yerleri`). Kurduğu: `Art/Kit/Materials/Kit_*.mat`, `Art/Kit/Textures/*.png` (`Editor/CozyTextures.cs`, kodla üretilen döşenebilir desenler), dokulu yüzeylerde küplerin yerine dünya-uzayı UV'li kutular `Art/Kit/Meshes/KitBox_*.asset` (desen parçalar arasında kesintisiz), duvarların çocuğu `Cozy_Wainscot`/`Cozy_Rail`, eşyalar oda nesnesinin altında `CozyKit_<oda id>` içinde (her çalıştırmada yeniden kurulur).
- **Oyun mantığı değişmez:** makine, tezgah, bank, çamaşır torbası greybox parçalarının yalnızca renderer'ı kapanır; collider, etkileşim ve oyun düğmeleri yerinde kalır. Zemindeki eşyalarda kutu collider var; müşteri yolu (kapı → depo kapısı → makineler) açık.
- **Odaya bağlı (mekan büyümesi, docs/26 §1):** eşyalar oda nesnesinin (ör. `Shell`, `Depot`) çocuğu ve konumları oda başlangıcına göre. Oda taşınırsa ya da kapanırsa dekor da gider/gizlenir. Büyüme sistemi yeni oda eklediğinde config'e bir çapa satırı (`id`, prefab, `Room_*` yolu, başlangıç) ve o odanın eşya satırları eklenir; koordinat gömülü değil.
- **Kalite:** her desen için kodla üretilen normal (`*_N.png`) ve parlaklık (`*_M.png`, derz ve ek yerleri mat) haritaları; Blender'da bütün kutu ve silindirlerde ince pah (bevel, sertleştirilmiş normal); büyük eşyalar (en büyük ölçüsü `LightmapMinSize` üstü: makine, tezgah, masa, sandalye) lightmap'e pişer ve zemine temas gölgesi alır, küçükler ışık probundan aydınlanır. Ekran SSAO'su URP renderer'ında zaten açık.
- **Yüzey fotoğrafı:** `Art/Kit/PolyHaven~` (CC0, bkz. `ASSETS.md`) + `Editor/CozyPhotoDetail.cs`: renk ve desen bizden, damar/iplik/pütür fotoğraftan. Malzeme başına güç `CozyKitConfig` > `_detail`; Kit ahşabı `_kitWood`. Girdisi değişmeyen doku yeniden üretilmez (damga: içe aktarıcının `userData`'sı); üreten kod değişirse `TextureVersion`'ı artır.
- **Lamba ışığı:** `CozyKitConfig` > `_modelLights` (gölgesiz; masa abajuru, aplik, avize, neon, çıplak ampul).
- **Depo-gazino duvarı** `Laundromat` prefab'ında; gazinoya bakan yüzü `Cozy_Facing` + lambri ile kaplanır, çamaşırhane fayansı depoya taşmaz (`_oneSidedPath`). `Cozy_SunCap`: tavan kenarından güneş sızmasın diye yalnızca gölge veren kutu.
- **Pişmiş eşyalar (#194):** yenilenen modellerin rengi, kuytu gölgesi, kenar aşınması ve kabartması Blender'da tek atlasa pişer (`~Source/pisir.py`; biçimler `~Source/kit_yeni.py` ve `kit_e*.py`). Çıktı `Textures/Bake/` ve `kit_bake.json`; Unity tarafı `Editor/KitBakeSetup.cs`, menü `MrWashee/Kurulum/Pişmiş Kit Dokuları` (doku ayarı, `Kit_B_<ad>` malzemesi, model eşlemesi; tekrar çalıştırılabilir). Cam, ışıyan ve kodun boyadığı yuvalar (`Kit_Glass`, `Kit_Emit*`, `Kit_DeviceRed`) ayrı kalır. Yalnızca fonksiyon adıyla çalıştır: `blender -b --factory-startup -P kit_build.py -- dryer_old`. `Washer_*` hazır modeldir, üretilmez. Model değişince Cozy ışığı yeniden pişirilir (`Cozy Stil`). Test: `KitBakeSetupTests`.
- **Süs eşyaları (#194):** `Editor/OrnamentSetup.cs`, menü `MrWashee/Kurulum/Süs Eşyaları`: oturan kedi, defterler, gazete, kilim, ayaklı lamba, ördek portresi. Oda prefab'ında `Ornaments` altında durur; hareketsizdir, ışık ve etkileşim yoktur (gezen maskot kedi ayrıdır, aşağıda). Test: `OrnamentTests`.
- **Sıra:** `kit_build.py` → `Cozy Stil` (dekor + pişirme).

## Cihaz modelleri (#159)

- Oyuncunun kullandığı şeyler artık kutu değil: sipariş bilgisayarı, yazar kasa, kamera masası, kapı düğmeleri, gün düğmesi, sepet (para çıkınca desteler), koli, zarf, şişe, kart, fiş, sopa.
- Modeller `kit_build.py` "Cihazlar" bölümünde (`Dev_*`), bağlama `Editor/DeviceSetup.cs`, menü `MrWashee/Kurulum/Cihaz Modelleri`. Işık pişirmez.
- Yalnızca görünüş değişir: kutunun çizicisi kapanır, `Model` çocuğu eklenir; collider ve ağ bileşenleri aynı kalır.
- Siparis, Laundering ya da Cctv kurulumu yeniden çalıştırılırsa bu menü de bir kez daha çalıştırılır.

## Sokak ve ön cephe (#159)

- Dükkanın ön cephesi: kapı, vitrin çerçevesi, tabela, üst katlar. `Editor/StreetSetup.cs`, menü `MrWashee/Kurulum/Sokak ve Cephe`.
- Mahalle, trafik ve yayalar (#191) ayrı sistemdedir: [Street](../Street/README.md), menü `MrWashee/Kurulum/Canlı Sokak`. `Sokak ve Cephe` yeniden çalışırsa ardından `Canlı Sokak` ve `Cihaz Modelleri` çalıştırılır.
- `Laundromat.prefab` altında `Street_Scenery` (yalnızca görünüş) ve `Street_Limits` (sokağın uçlarında görünmez duvar; oyuncu boşluğa düşmez). `VenueLayoutSetup` yeniden çalışırsa bu menü de çalıştırılır.
- `ShopWindow` camlarını duvardaki boşluğa oturtur (yerleşim #141'de değişmiş, camlar 0,5 m kayık kalmıştı).

### Çamaşırhanenin ortası (#182)

`Editor/LaundromatCenterSetup.cs`, menü `MrWashee/Kurulum/Çamaşırhane ortası` (kapalıyken `-executeMethod MrWashee.Venue.Editor.LaundromatCenterSetup.Run`). `Laundromat.prefab` altında `CenterLook`: yuvarlak bekleme adası (minder ve tambur çarpıştırıcılı) ve tavana asılı iki çamaşır askısı (başların üstünde, çarpıştırıcısız). Çamaşırını bekleyen müşteriler adaya oturur (`WaitingChair_N`, `Customers/Editor/HabitsSetup`). Script adayı `CatConfig` engel listesinin ilk satırına da yazar, kedi çevresinden dolaşır. Ada taşınırsa yalnızca scriptteki konum değişir. Modeller: `laundromat_island`, `ceiling_airer`.

## Mekan kedisi (#145)

> **Öneri:** Çamaşırhanenin kedisi. Gezer, makine üstünde uyur, raftan eşya iter, polis içerideyken gazino perdesinin önüne oturup "nöbet tutar". E ile sevilir (mırlar). Oyun durumunu değiştirmez; ödül ekranına ("kedi sever") bağlamak açık iş.

- **Mantık:** `Cat/CatBrain.cs` (düz C#, durum makinesi: Idle, Walking, Sleeping, Knocking, Guarding, Purring), `Cat/CatSpot.cs`, `Cat/CatRules.cs`.
- **Beden (#187):** `Cat/CatBody.cs` (düz C#): zeminde yürür, engelin çevresinden dolaşır, öbür odaya `Cat/CatDoor.cs` geçidinden gider. Yüksekteki durağa dibinden (`CatSpot` ayak noktası) çömelip zıplar, inerken önce dibine atlar. Dönmeden yan ya da geri yürümez. İstemci aynı hesabı kendi yapar, host'a yetişir.
- **Ayar:** `Data/CatConfig.asset`: duraklar (zemin, uyku, raf, nöbet; dibi, bakacağı yön ve varsa odası: duvarı yıkılmamış odadaki durağa gitmez, #155), engeller, geçit, hız, zıplama, süreler, ağırlıklar, itme yarıçapı/kuvveti, model ölçeği, ağ senkron aralığı.
- **Bağlantı:** `Runtime/CatController.cs` (NetworkBehaviour, `IInteractable`). Akıl yalnızca host'ta çalışır; durum ve konum `ObserversRpc(BufferLast)` ile gider. `VenueSession` bağlar.
- **Kurulum:** `Editor/CatSetup.cs`, menü `MrWashee/Kurulum/Mekan Kedisi`: `Venue` sahnesinde `Venue_Cat` (NetworkObject, tetik collider, `Art/Cat` modeli ve `Cat.controller`: her `CatState` bir animasyon, #159), `Cozy_CatFur` malzemesi, UI metni `venue.cat.pet`.

## Elektrik kesintisi (#191, docs/30, öneri)

`Power/`: `PowerGrid` (düz C#, host: olayla kesilir, sigorta / süre / gün sonu ile gelir, `PowerChanged` yayınlar), `PowerController` (sigorta kutusu, E; durum `SyncVar`), `PowerConfig`. Karanlık, kapalı alanı kaplayan bir Volume'dur (`PowerOutProfile`): ışık ayarına ve pişmiş ışığa dokunmaz, sokak aydınlık kalır. Kutu deponun sağ duvarında, kesintide lambası yanıp söner. Kurulum `MrWashee/Kurulum/Elektrik` (`Prefabs/Power.prefab`, `Venue` sahnesi).

## Yayınladığı / dinlediği olaylar

Elektrik: yayınlar `PowerChanged`; dinler `DayEventTriggered`, `DayEnded`.

Kedi: yayınlar `CatPetted`, `CatKnockedItem` (`Shared/Events/CatEvents.cs`); dinler `CustomerArrived/Left` (polis), `DayStarted`. `Shared/Interaction/IPassageState` arayüzünü `SecretCabinet` uygular (#141).

## Testler

`Tests/` (EditMode): yer işaretleri var ve boş, sahnelerde doğru prefab örneği var, `Venue`'de `PlayerSpawner` var ve `PreviewWalker` yok, eksik script yok, alt sahneler build'de, kapı, depo kapısı ve dolaptan geçilebiliyor, yürüyücü hesapları. `CatBrainTests`: kedi aklı (yürüme, uyku, eşya itme, polis nöbeti, sevme bekleme süresi, tohum belirliliği). `CatBodyTests`: zeminde yürüme, zıplama yayı, kapıdan geçme, engelden dolaşma, geç kalan istemci. `CatSpotsTests`: gerçek mekanda her durak bir şeyin üstünde, dibi boş, hiçbir yol eşyanın içinden geçmiyor (ara duvar dururken de, yıkılınca da). `VenueSmallStartTests`: iki kapalı bölüm ve duvarları kurulu, kullanılan hiçbir şey kapalı kalmıyor, oyuncu tezgahın ve adanın çevresinden geçiyor, duvarın köşesi kaplı. `VenueRoomStateTests`: açık oda listesi. `LaundromatCenterTests`: orta dekor kurulu, duraklar ve ana yollar boş, askılar baş üstünde. `CozyKitSetupTests`: her yerleşimin modeli ve tanımlı odası var, oda çapasında doğru sayıda eşya, oda taşınınca dekor da gidiyor, gizlenen parçalar collider'ını koruyor, tezgah yüzeyi oyun tezgahı yüksekliğinde, Kit malzemeleri Blender listesine uyuyor, dokular tekrarlı ve normal/parlaklık haritalı, derz mat ve çukur, lambri var, desenler belirli ve kenarları uyuyor. `CozyStyleSetupTests`: palet/kural tutarlılığı, prefab'larda Greybox kalmadı, ışık sahnesi kurulu, tavan genişliği, sahnede bağlı kedi. `VenueGeometryTests`: oda sınırları, eski düzen taşıması, dolap mantığı, kurulan depo ve sahnedeki ağlı dolap.

## Eşya seviyeleri (#156, docs/26 §6)

- `Layout/VenueTierState.cs`: seviye durumu (1 köhne, 2 düzgün, 3 Cozy) ve grup id'leri (`item.machine_N`, `item.table_N`, `item.counter`, `room.<oda>.surface`, `room.<oda>.light`). Oyun yokken her şey 3.
- `Runtime/TierOnly.cs`: grubun belirli seviyelerinde çizici, ışık ve Volume açar. Makine gibi eşyalarda çarpışma kalır; süslerde (`_colliders`) o da kapanır.
- `Editor/VenueTierSetup.cs` (menü `MrWashee/Kurulum/Venue Esya Seviyeleri`, Cozy Stil de çağırır): makine/tezgah/masa/sandalyeye köhne ve düzgün modeller, seviye 1'de kir lekeleri, dökülen duvar (`Tier_Peel`), ağarmış halı (`Tier_Worn`), gazinoda çıplak ampul ve kova, 1-2'de oda ışık hacmi. Köhne/düzgün parçalar pişirmeye girmez.
- Oda görüntüsü seviyeye göre (`CozyStyleConfig._tierLooks`: pozlama, kontrast, doygunluk, renk) → `Art/Tiers/Tier_Light{1,2}[_casino].asset`. Çıplak ampul gölge verir (`CozyKitConfig._modelLights`).
- Modeller: `Art/Kit/~Source/kit_build.py` (`Washer_Old`, `Washer_Plain`, `CasinoTable_Cozy`, `Chair_Cozy` …).
