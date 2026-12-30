# 26 · Mekan büyütme, depo, build modu ve online sipariş

> **Durum (2026-12-21):** Bu dosyanın tamamı **Öneri**dir (Efe'nin Faz 2 kapsamı, issue [#139](https://github.com/Metaton0/mr-washee-washee/issues/139)). Ferhat onaylayana kadar onaylı kararlarla karıştırılmaz. Demo 1-5. gün akışı ([05](05-demo-gunler.md)) değişmez; buradaki her şey demo akışının üstüne eklenir. Sayılar [10-denge.md](10-denge.md#faz-2-öneri-sayıları)'da.

## Neden

- Demo mekânı küçük: 5 oyuncu çamaşırhanede ve gazinoda birbirinin ayağına basıyor.
- "Dev bir mekana büyüme" onaylı hedef ([04](04-sistemler.md#büyüme)), ama bugün yalnızca 3. masa, makine ve dekor alınabiliyor.
- Yayıncı anı ister: kapıda paketi kapıp kaçan hırsızı sokakta kovalamak, duvarı yıkıp gazinoyu büyütmek.

## 1. Mekan ölçüsü

> **Öneri:** Odalar alan olarak ~1,5 katına çıkar.

| Oda               | Bugün ([Venue README](../Assets/_Project/Systems/Venue/README.md)) | Faz 2                                     |
| ----------------- | ------------------------------------------------------------------ | ----------------------------------------- |
| Çamaşırhane       | 10 × 8 m                                                           | 12 × 10 m                                 |
| Depo (yeni)       | —                                                                  | 12 × 4 m, çamaşırhane ile gazino arasında |
| Gazino (arka oda) | 10 × 9 m                                                           | 12 × 11 m                                 |
| Bar               | arka odanın köşesi                                                 | gazinonun köşesi (aynı)                   |

- Tavan 3,2 m, oyuncu kapsülü ve kapı genişlikleri değişmez.

**Karar (Efe, 2026-12-21):** Mekan **küçük başlar**, para kazandıkça büyür ([04](04-sistemler.md#büyüme): "başlangıç 2-3 tahta masa, hedef dev bir mekan"). Yukarıdaki tablo binanın **arsası**dır (en büyük hali); oyun bunun küçük bir parçasıyla başlar.

> **Öneri (küçük başlangıç ve büyüme sırası):**
>
> | Adım | Ne açılır | Nasıl |
> |---|---|---|
> | Gün 1 | Çamaşırhane (sol arka bölümü hariç), depo, gazinonun ön bölümü (masa 1 ve 2, yazar kasa) ve bara giden sol koridor | — |
> | 1. büyütme (2. gün sonundan) | Gazinonun arka-sağ bölümü (`room.casino_back`): 3. masa ve CCTV yeri | L biçimli ara duvar yıkılır |
> | 2. büyütme (4. gün sonundan) | Çamaşırhanenin sol arka bölümü (`room.laundromat_left`): bekleme köşesi | L biçimli ara duvar yıkılır |
> | 3. büyütme (6. gün sonundan) | Gazino genişletme (`room.casino_ext`, +6 × 11 m) | sağ duvar yıkılır |
> | Sonra | İkinci depo, VIP oda | aynı |
>
> - Her adım build modunda (gün sonu) temiz parayla alınır; duvar yıkma kuralı (§3) aynen geçerlidir. Fiyatlar [10](10-denge.md#mekan-ve-build-modu-venueexpansionconfig-buildconfig)'da.
> - Kapalı kısımlar arsada hazır durur, yalnızca duvarla ayrılır; açılınca kayıtta oda id'si tutulur.
> - 3. masa ve CCTV geliştirmeleri arka bölümde durduğu için o bölüm açılmadan satın alınamaz.
> - Bar baştan açıktır (barmen ve içki servisi ilk günden çalışır).
> - Gazino küçükken bile dolap → gazino geçidi aynı yerde kalır.
>
> **Uygulanan hali (#155):** gazinoda ara duvar gazino başından 5,4 m sonra, bar koridoru 3,6 m. Çamaşırhanede ara duvar ön duvardan 4,85 m sonra, kapalı bölüm 3,4 m genişliğinde; tezgahın arkasına iki ucundan da girilir (`VenueLayoutConfig`). Eski kayıtlarda iki bölüm de açık sayılır (`saveVersion` 4 ve 6).
- Yer işaretleri (`VenueAnchors`) adlarını korur; yalnızca konumları değişir. Diğer sistemler etkilenmez.

## 2. Depo ve gizli geçit

> **Öneri:** Perde yerine **depo** gelir. "Gizli gazino" fikri korunur, daha da gizli olur.

- Çamaşırhanenin arka duvarında sıradan bir **depo kapısı** açılır. Depo: deterjan rafları, çamaşır torbaları, kargo paketleri.
- Deponun arka duvarında **raf/dolap kapısı** vardır. Dolap E ile döner ve gazinoya açılır (gizli geçit).
- Dolap kapalıyken çamaşırhaneden gazino görünmez ve duyulmaz. Açıkken ses geçer; ses kısması [15](15-sesli-sohbet.md) ve `Audio` `CurtainMuffle` ile aynı kurala bağlanır (perde yerine dolap kapısı).
- **Şüphe:** Sivil polis depoya girerse ve dolap açıksa gazinoyu görür. Kural mevcut "şifresiz biri gazinoya" olayıyla aynıdır (+3, [10](10-denge.md#artıranlar)).
- Perdenin kırılabilir eşya satırı ([13](13-kavga-fizik.md#kırılabilir-eşyalar)) dolap kapısına geçer: kırılınca açık kalır, tamir 60 ₺.
- Depo ayrıca **teslim noktası**dır (bkz. 4. bölüm).

> **Öneri (uygulanan hali, #141 / PR #148):**
> - Ölçüler: genişlik 12 m; çamaşırhane z 0-10, depo z 10-14, gazino z 14-25. Depo kapısı ve dolap x = 3'te.
> - Depo ayrı alt sahne değil, `Laundromat` prefab'ının `Depot` çocuğu: build ayarlarına dokunmamak için.
> - Müşteriler dolaba yaklaşınca dolap kendiliğinden açılır, yakında kimse kalmayınca kapanır (oyuncunun açtığı açık kalır). Yoksa müşteri gazinoya ulaşamaz.
> - Ses: dolap açıkken çamaşırhaneden müzik en az %60 açıklıkla duyulur (`AudioConfig.OpenPassageAudibility`); kapalıyken eski derinlik kuralı.
> - Arkaya bakan polis kapalı dolabı raf sanır, açık dolaptan gazinoyu bulur ([04 · Alarm](04-sistemler.md#alarm)).
> - Yapılmadı: kırılabilir dolap (60 ₺). Props görevine kaldı.
>
> **Öneri (#199):** Çamaşırhanenin giriş kapısı menteşeli ve yaylıdır: üstüne yürüyünce öbür yana açılır, bırakınca sallanarak kapanır. Karakterler kanada takılmaz, fırlatılan eşya savurur. Fizik host'ta. Depo girişinde perde kalır.

## 3. Build modu ve duvar yıkma

### Build modu

> **Öneri.**

- Gün sonunda (hesap defteri onaylandıktan sonra, geliştirme ekranıyla aynı zamanda) ve gün başlamadan önce açılır. Gün içinde kapalıdır.
- **Yalnızca host** kalıcı değişiklik yapar; istemciler hayalet önizleme görür ve "Host yerleştiriyor…" yazar. Bu, geliştirme ekranının bugünkü kuralıyla aynıdır ([Upgrades README](../Assets/_Project/Systems/Upgrades/README.md)).
- İşlemler: **yerleştir**, **taşı**, **sat**.
  - Yerleştir: satın alınmış ama yerleşmemiş bir eşyayı seç, hayalet önizleme, E ile koy.
  - Taşı: yerleşmiş eşyayı al, yeni yere koy. Bedava.
  - Sat: alış fiyatının **%50**'si temiz para olarak geri gelir.
- **Grid:** 0,5 m kare, 90° döndürme (R). Eşyanın kapladığı hücreler doluysa ya da kapı/yol önünü kesiyorsa yerleşmez (kırmızı hayalet).
- Yürüme yolu: yerleştirmeden sonra NavMesh yeniden pişirilir; müşteri kapıdan masalara ve makinelere ulaşamıyorsa yerleştirme reddedilir.
- Taşınabilir eşyalar: masalar, makineler, dekor, bar tabureleri. Sabit: kapı, tezgah, bar tezgahı, depo dolabı, gün düğmesi.

### Duvar yıkma ve oda ekleme

> **Öneri.**

- Belirli duvarlar **yıkılabilir duvar**dır (bina sınırı değil, iç ve arka duvarlar). Yıkınca arkasındaki boş arsa yeni bir oda olur.
- Oda paketleri (sırayla açılır): gazino genişletme (+6 × 11 m), VIP oda, ikinci depo.
- **Maliyet:** temiz para (dükkân/faturalı iş, [10](10-denge.md#kirli-ve-temiz) kararıyla tutarlı). Rakamlar [10](10-denge.md#faz-2-öneri-sayıları)'da.
- **Şüphe:** Tadilat dikkat çeker: yıkım günü +10 şüphe (inşaat gürültüsü).
- **Kalıcı:** Yıkılan duvar geri örülmez. Kayıtta oda id'si durur (`room.casino_ext`), duvarın konumu değil.
- **Host yetkisi:** Yalnızca host yıkar, tüm istemcilere `ObserversRpc` + tamponlu (geç katılan da görür).
- **Kayıt etkisi:** `state.venue = { rooms: [id…], placements: [{item, cell, rot}…] }` eklenir. `saveVersion` artar, migration eski kayda varsayılan yerleşimi yazar, fixture eklenir ([19](19-kayit.md#taşınabilirlik-kuralları-önemli)).

> **Öneri (uygulanan hali, #143 / PR #150):**
> - Build modu hesap defteri onayıyla açılır, yeni gün başlarken kapanır. Host B ile paneli açar; R döndürür, E koyar, Esc vazgeçer.
> - Bugün yalnızca build moduyla gelen eşya (siparişten gelen bar taburesi) taşınır ve satılır. Masalar, makineler ve dekor kendi sistemlerine bağlı olduğu için henüz taşınmıyor.
> - "Müşteri kapıdan masalara ulaşamıyorsa reddet" kuralı yerine şu iki denetim kullanılır:
>   - sabit "boş kalacak yol" alanları (dolabın önü, yıkılan duvarın iki yanı)
>   - fiziksel çarpışma denetimi (masa, makine, tezgah)
>
>   Değişiklikten sonra müşteri NavMesh'i yeniden kurulur.
> - Yıkılabilir duvar, gazinonun sağ duvarının 5,2 m'lik orta parçasıdır. Yazar kasa ve CCTV masası duvarın uçlarına yaslı kalır.
> - Yapılan tek oda gazino genişletme. VIP oda ve ikinci depo yapılmadı, çünkü Venue'de duvar ve oda geometrisi gerekir.
> - Kayıtta yerleşim `{item, x, z, rot}` olarak durur (`cell` yerine hücre x/z). Ayrıca yerleşmemiş eşyalar için `inventory` alanı var. `saveVersion` 2.

## 4. Online sipariş

> **Öneri.** Mevcut gün sonu geliştirme ekranına ek olarak, **gün içinde** sipariş verilebilir.

- **Katalog:** Tezgahtaki eski bilgisayar (diegetic UI, [21](21-kontroller-ve-arayuz.md)). Satır: eşya, fiyat (temiz para), teslimat süresi.
  - Sarf: içki kasası (barmenin stoğu), deterjan (çamaşır geliri için), çip takımı.
  - Eşya: dekor, tabure, masa (masa yalnız gün sonu kurulur).
- **Teslimat süresi:** oyun içi 2-4 dk (gerçek saniye). Uzun bekleme yok, gün içinde gelir.
- **Kurye:** NPC olarak sokaktan gelir, paketi **depo kapısına** bırakır, gider.
- **Teslim noktası = depo kapısı.** Paket fiziksel bir kutudur (`GrabbableBody`): taşınır, fırlatılır, kırılabilir (içindeki şişeler).
- Paket açılınca (E) içerik envantere/stoğa geçer; eşya ise build modunda yerleştirilmeyi bekler.

### Hırsız

- Kurye paketi bıraktıktan sonra, paket **N saniye** içinde alınmazsa bir **hırsız** NPC gelebilir (olasılık [10](10-denge.md#faz-2-öneri-sayıları)'da).
- Hırsız paketi kapıp sokağa kaçar. Oyuncular kovalar:
  - **Yakalanırsa:** kavga sistemiyle ([13](13-kavga-fizik.md)) dövülür, sersemleyince paket düşer ve geri alınır. Dövmek mevcut sokak olayı gibi +2 şüphe.
  - **Kaçarsa** (sokağın ucuna ulaşırsa): paket kayıp.
- **Sigorta:** sipariş verirken seçenek. Fiyatın %15'i; paket kaybolursa bedeli temiz para olarak geri gelir (gün sonu defterinde satır).
- Hırsızlık gün sonu ödül ekranına veri verir ("Hırsıza kaçıran", [27](27-gun-sonu-odul-ekrani.md)).

> **Öneri (uygulanan hali, #142 / PR #149):**
> - Katalog: içki kasası 120 ₺, deterjan 60 ₺, çip takımı 150 ₺, tabure 80 ₺ (yerleşebilir). Aynı anda en fazla 3 açık sipariş.
> - Kurye paketi depo kapısının önüne bırakır. 40 sn içinde yolu bulamazsa paketi olduğu yere bırakır.
> - Orada bekleyen paket varsa yenisini yanına bırakır (#187).
> - Kurye dövülüp yere serilirse koli düştüğü yerde kalır; kalkınca gidip alır ve teslimata devam eder. Koliye ulaşamazsa paket orada kalır (#187).
> - Hırsız zarı paket başına bir kez atılır (45 sn sonra, %40).
> - Gün sonunda bekleyen paketler açılmış sayılır. Kaçmakta olan hırsızın paketi kaybolur.
> - Tezgah bilgisayarını herkes kullanabilir.
> - Kurye paketi bırakınca iki laf eder; açılan paketin üstünde ne çıktığı ve nereye gittiği yazar (oyun testi, 2026-12-27).
> - Yapılmadı:
>   - paketin kırılması
>   - "Hırsıza kaçıran" ödülü

### Sarf malzemeleri

> **Öneri (uygulanan hali, 2026-12-30; Ferhat boşluğun kapatılmasını istedi, etkiyi ve sayıları Claude seçti):**
>
> | Malzeme | Ne yapar | Ne zaman harcanır |
> |---|---|---|
> | İçki kasası | Masaya verilen içki daha pahalıya satılır (kirli) | Verilen her içkide 1 |
> | Deterjan | Müşterinin yıkaması daha çok kazandırır (temiz) | Başlayan her müşteri yıkamasında 1; aklama yükü harcamaz |
> | Çip takımı | Masadaki her el daha çok kazandırır (kirli) | Her ödeme aralığında oynayan müşteri başına 1; boş masada eskimez |
>
> - Malzeme **ek kazançtır, şart değildir**: bitince bar, makineler ve masalar eski fiyatla çalışır. Sipariş vermeyen ekip kilitlenmez.
> - Paketi açmak yeter; malzeme ilgili işte kendiliğinden harcanır. Rol şartı yok.
> - Tezgah bilgisayarı satın almadan önce kaç kullanım geldiğini, sonra depoda kaç kullanım kaldığını gösterir. Açılan paketin üstünde ne işe yaradığı yazar.
> - Kalan malzeme ertesi güne geçer ve kayda girer (`state.orders.stock` el değmemiş, `state.orders.open` yarım paket; `saveVersion` 8).
> - Sayılar: [10](10-denge.md#sipariş-ve-hırsız-ordersconfig).

## 5. Hasar

> **Öneri.** Bugünkü "Tamir" satırı ([13](13-kavga-fizik.md#kırılabilir-eşyalar), Economy `RepairPayment`) genişler:

- Yeni kırılabilirler: depo dolabı (60 ₺), kargo paketi (içeriği kadar), raf (40 ₺).
- Çete makineyi devirirse ([#132](https://github.com/Metaton0/mr-washee-washee/issues/132)) bugünkü bakım kuralı aynen kalır.
- Gün sonu defterinde tamir satırı **kim kırdı** bilgisini de taşır (`PropBroken` olayına oyuncu kimliği eklenir; ödül ekranı bunu kullanır).
- Ödeme kuralı değişmez: önce kirli, yetmezse temiz ([07](07-acik-sorular.md) öneri).

## 6. Eşya seviyeleri: köhneden Cozy'ye

**Karar (Efe, 2026-12-21):** Mekan **köhne eşyalarla ve köhne bir ortamla** başlar. Oyuncu para kazandıkça eşyaları ve ortamı yeniler; mekan gün gün güzelleşir. Bugünkü Cozy görünüm ([12](12-gorsel-ve-assetler.md), [#145](https://github.com/Metaton0/mr-washee-washee/issues/145)) mekanın **son hali**dir. Bu, [04](04-sistemler.md#büyüme)'teki "kademeli geliştirmeler: dekor, masalar, makineler" maddesinin görsel karşılığıdır ve [§1](#1-mekan-ölçüsü)'deki küçük başlangıçla birlikte çalışır: mekan hem büyür hem güzelleşir.

> **Öneri (seviyeler ve görünüş):**
>
> | Ne | 1 · Köhne (başlangıç) | 2 · Düzgün | 3 · Cozy (son hal) |
> |---|---|---|---|
> | Çamaşır makinesi, kurutucu | Paslı, ezik, bantlı; biri "ARIZALI" kağıtlı | Düz beyaz, eski model | Pastel, yuvarlak, parlak |
> | Gazino masası ve sandalyesi | Plastik masa, katlanır sandalye | Tahta masa, ucuz yeşil keçe | Keçe masa, kadife sandalye |
> | Tezgah | Sunta, kenarı kırık | Boyalı tahta | Lambri ve laminat (bugünkü) |
> | Duvar ve zemin (oda başına) | Dökülen sıva, rutubet lekesi, çatlak muşamba | Boyalı duvar, düz fayans | Mint fayans, damalı zemin |
> | Işık (oda başına) | Titreyen soğuk floresan, çıplak ampul, loş | Düz beyaz ışık | Sıcak Cozy ışık, sarkıt lambalar |
> | Dekor | Yok ya da kırık (yırtık poster) | Birkaç parça | Bayrak süs, bitki, tablo, kedi köşesi |
>
> - Seviye eşya **tipine** değil **tek tek eşyaya** bağlıdır: 4 makineden 2'si Cozy, 2'si köhne olabilir. Duvar, zemin ve ışık **oda** başına yükselir.
> - Satın alma gün sonu geliştirme ekranında ya da build modunda ([§3](#3-build-modu-ve-duvar-yıkma)) temiz parayla olur; seviye atlanmaz (1 → 2 → 3). Fiyatlar [10](10-denge.md#eşya-seviyeleri-itemtierconfig)'da.
> - Yeni açılan oda ([§1](#1-mekan-ölçüsü)) seviye 1 ile açılır.
> - Görsel kaynak: her eşyanın üç seviyesi aynı Blender modelinden türetilir (`Venue/Art/Kit/~Source`), köhne hal için ezik, pas ve leke eklenir. Işık her seviye bileşimi için ayrı pişirilmez; oda başına 3 ışık ayarı (`Venue_Lighting`) yeterlidir.
> - Kayıt: `state.venue.tiers = { "<eşya ya da oda id>": 1..3 }`. `saveVersion` artar; migration eski kayda **seviye 3** yazar (oyuncunun gördüğü mekan bozulmasın), fixture eklenir ([19](19-kayit.md)).
> - Host yetkisi: seviyeyi yalnızca host değiştirir, istemciler `ObserversRpc` + tamponlu olayla görünüşü günceller.
>
> **Oynanışa etkisi henüz karar değil:** [07](07-acik-sorular.md#oyun-tasarımı)'de açık soru. Öneri: küçük bir etki olsun ki para harcamanın sebebi yalnızca görüntü olmasın (köhne makine daha sık bozulur, mekan seviyesi müşteri harcamasını biraz artırır). Sayılar [10](10-denge.md#eşya-seviyeleri-itemtierconfig)'da.

## Sistemler

| İş                                         | Sistem                        | Not                                                              |
| ------------------------------------------ | ----------------------------- | ---------------------------------------------------------------- |
| Ölçü, depo, gizli dolap, yıkılabilir duvar | `Venue`                       | Prefab + kurulum scripti                                         |
| Build modu (grid, yerleştir/taşı/sat)      | `Upgrades`                    | Dekor yerleştirme (`DecorPlacement`) genişler                    |
| Sipariş, kurye, paket, hırsız              | `Orders` (yeni)               | [08](08-teknik-mimari.md#sistem-listesi-öneri) listesine eklenir |
| Hasar kimliği                              | `Props` + `Shared` olay alanı | Mevcut olaya **ekleme**; var olanı değiştirmez                   |
| Eşya seviyeleri (görünüş, satın alma, kayıt) | `Venue` + `Upgrades` | Seviye görünüşü `Venue`'de, satın alma `Upgrades`'te |

Issue sırası: [29-faz2-issue-taslaklari.md](29-faz2-issue-taslaklari.md).
