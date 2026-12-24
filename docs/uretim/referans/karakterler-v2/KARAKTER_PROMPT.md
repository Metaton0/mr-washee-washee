# Karakterleri yeni yüz ve vücutlarla yenile

> `../yenileme/PROMPT.md` ile birlikte çalışılıyorsa oradaki sıra ve "durmadan yap" kuralı geçerlidir.

22 karakterin yüzü ve gövdesi birbirine çok benziyor. Bu klasördeki referanslara göre her birini uzaktan, yalnızca siluetinden tanınır hale getir. Oynanış, animasyon, id ve prefab yapısı aynı kalsın.

## Referansları nasıl oku

- `<id>-yuz.jpg`: **yüz, kafa biçimi, saç, şapka ve ifade** için tek kaynak.
- `<id>-govde.jpg`: **yalnızca vücut oranı, duruş ve kıyafet biçimi** (ön, yan, arka, çapraz). Buradaki küçük yüzleri kullanma, eski sürüm.
- `yuz` resminin alt kenarındaki kıyafetleri kullanma. Kıyafet mevcut oyundaki gibi kalsın, `govde` resmine yaklaştır. Büyük kıyafet değişikliği gerekiyorsa önce sor.
- Işık ve arka plan referans değildir. Resimleri oyuna doku olarak koyma, üstünden doku çıkarma. Modeli mevcut Blender koduyla sen üret.
- Karakterler uydurmadır, gerçek bir kişiye benzetme.

## Önce oku

`AGENTS.md`, `docs/12-gorsel-ve-assetler.md`, `docs/18-ekip-is-akisi.md`, `docs/uretim/ART_STYLE_GUIDE.md`, `docs/uretim/ASSET_PRODUCTION_GUIDE.md`, `Assets/_Project/Systems/Characters/README.md`.
Issue, branch ve PR kuralları oradaki gibi. Uygun issue yoksa açmadan önce bana sor.

## Nerede çalışacaksın

`Assets/_Project/Systems/Characters/Art/Source~/`

- `people.py` ve `cast.py`: `FACES` (yüz ölçüleri), `BODY` (vücut), saç ve aksesuar.
- `heads.py`: `head()` ve ortak yüz ölçüleri.
- `bodies.py`, `wardrobe.py`: gövde ve kıyafet.
- `character_sculpt.py`: üretim. `headtest.py`: hızlı yüz denemesi.

Yalnızca sayıları biraz oynatmak yetmez: bütün kafalar aynı elipslerden kuruluyor, benzerliğin sebebi bu. `head()` içine gereken yeni ölçüleri ekle, örneğin kafa yüksekliği, alın genişliği, çenenin köşeliliği, yanakların taşması, burun uzunluğu ve kulak memesi. Varsayılan değerler eski sonucu versin, böylece henüz yenilenmeyen karakter bozulmaz.

## Tarz

- Elle yapılmış kil figür: iri ve sade biçimler, hafif asimetri, mat yüzey.
- Resimlerdeki gözenek, çukur, leke ve derin kırışıkları **azalt**. Uzaktan okunan biçim önemli, ince cilt dokusu değil.
- Saç az sayıda iri tutamdan oluşsun, tel tel olmasın.
- Göz, burun, çene, saç ve ifade hiçbir iki karakterde aynı olmasın.

## Bozulmaması gerekenler

- `CH_<id>` dosya adları, id'ler, `.meta` dosyaları, iskelet, kemik adları, klipler, LOD'lar ve `_2` / `_3` renk çeşitleri.
- `Eye`, `Lid`, `Jaw`, `Mouth` kemikleri yeni yüze göre doğru yere gelsin: göz kırpma, konuşma, yeme ve içme çalışmalı.
- Üçgen ve doku bütçesi bugünkü modelle aynı kalsın.
- Yüz nötr hale yakın modellensin. Kocaman gülüş ya da açık ağız heykele sabitlenmesin, konuşurken bozulur. `mechanic`, `curly_woman`, `jogger`, `tourist` ağzı açık çizilmiş: ağzı kapalı ya da çok az aralık yap, kimliği göz ve kaşla ver.
- Başı eğik çizilenler (`aunt`, `housewife`) düz modellensin.
- Boy ve omuz değişince masaya oturma, kapıdan geçme, kolun masaya ve bardağa uzanması yine doğru olmalı. Boyu bugünkünden en fazla %8 değiştir.

## Karakterler

### 1. tur: deneme (yalnızca bu 4 karakter, sonra DUR)

| id | Mutlaka okunmalı | Düzelt |
| --- | --- | --- |
| `retired_uncle` | Uzun dikdörtgen kafa, uzun kemerli burun, ağzı örten gür bıyık, sarkık iri kulak memesi | Kulak memesini biraz küçült |
| `gang_member` | Dev gövdede minicik küp kafa, boyun yok, kırık burun, yara izli kaş | Oyundaki yelekli kıyafeti kalsın, deri ceket yapma |
| `neighbour` | Uzun ince yüz, yüksek elmacık, sivri çene, kısık meraklı göz, iri dalgalı saç, sarı fular | |
| `aunt` | Yusyuvarlak düz yüz, hilal göz, küçük burun, puantiyeli başörtüsü, yumurta gövde | Saç gri, örtünün önünde az görünsün |

### 2. tur

| id | Mutlaka okunmalı | Düzelt |
| --- | --- | --- |
| `gang_leader` | Buldog kafa, sarkık gıdı, iri burun, ince bıyık, altın diş, bordo fötr | Cilt çukurlarını kaldır |
| `tracksuit_youth` | Kısa kare kafa, basık burun, kalın kaş, kısacık saç, havlu bant | Burundaki kızarıklığı azalt |
| `glutton` | Armut kafa, taşan yanak, kısık göz, kat kat gıdı, dev göbek | Cilt lekelerini kaldır |
| `courier` | Kare kafa, tek kaş, yorgun göz, kirli sakal, turuncu şapka | Ağzı düzelt, sakal daha koyu olsun |
| `thief` | Uzun ince kafa, pörtlek kaçamak göz, ağzı burnu örten bandana, bere | |
| `mechanic` | Kel yumurta kafa, göğse inen gür sakal, ayı gibi gövde | Gözler açık modellensin |
| `rocker` | Çok uzun at yüzü, çökük yanak, uzun çene, kırmızı bandana | Saç rasta değil, düz ve uzun |
| `office_woman` | Üçgen kafa, küt geometrik saç, iri bordo gözlük | |
| `hipster` | Silindir kafa, kazınmış yanlar, minik topuz, köşeli sakal | |
| `tourist` | Uzun dar kafa, koca çene, kepçe kulak, turuncu pos bıyık, hasır şapka | Burundaki soyulmayı kaldır |
| `curly_woman` | Küçük yuvarlak yüz, omuzdan geniş bukle bulutu, ayrık ön diş, halka küpe | Bukle sayısını üçgen bütçesine göre azalt |

### 3. tur: referansı biraz düzeltilecekler

| id | Mutlaka okunmalı | Düzelt |
| --- | --- | --- |
| `employee` | Yumuşak kare çene, dağınık bukle, yan gülüş, nane şapka | Çil ve sakal noktalarını çok azalt. Oyuncunun karakteri, daha sevimli olsun |
| `student` | Yumurta kafa, uzun sivri burun, uykulu göz, tek göze düşen düz saç | Çenedeki kılları kaldır |
| `housewife` | Geniş kalp yüz, elma yanak, minik kalkık burun, çiçekli bant | Şaşı bakışı düzelt, kızgın değil telaşlı olsun |
| `suit_clerk` | Ters üçgen kafa, dev alın, endişeli kaş, ince dudak | Gözlük ince metal dikdörtgen, saç kısa ve düz olsun |
| `old_man` | Kaplumbağa kafa, uzun sarkık burun, gür beyaz kaş, ince boyun | Kırışığı yarıya indir, daha sevimli olsun |
| `jogger` | Elmas yüz, belirgin elmacık, yüksek at kuyruğu, krem bant | Kaşı yumuşat, kızgın durmasın |
| `diva` | Uzun heykelsi yüz, güçlü burun, kule gibi saç, iri gözlük | Çeneyi incelt. Yeşil pullu elbise kalsın, kürk ekleme |

## Çalışma sırası

1. İşe başlamadan 1. turdaki 4 karakterin bugünkü halini `--on-izleme` ile çek, sakla.
2. Her karakter için önce `headtest.py` ya da `--hizli` ile dene. Resmi `<id>-yuz.jpg` ile yan yana aç, kafa biçimi, burun, göz, çene, saç ve ifade için farkları yaz, düzelt. En az iki kez karşılaştır.
3. Tam üretimi yap, dosyaları rehberdeki gibi `Models/` içine koy, Unity kurulum menülerini rehberdeki sırayla çalıştır.
4. 1. tur bitince **dur** ve bana göster: her karakter için referans, eski hali ve yeni hali yan yana; 4 kafanın düz siyah siluetleri; oyun içinden bir ekran görüntüsü. Ben onaylamadan 2. tura geçme.

## Bitti sayılır

- [ ] Siyah silüetlerde her karakter ayırt ediliyor.
- [ ] Önden, yandan ve arkadan bakıldığında delik, kıyafetten çıkan deri ya da havada duran saç yok.
- [ ] Yürüme, oturma, konuşma, göz kırpma, yeme, içme ve yere serilme Play'de denendi.
- [ ] Renk çeşitleri doğru.
- [ ] Characters testleri geçiyor, Console'da yeni hata ya da uyarı yok.
- [ ] Denenmeyen ya da olmayan şey varsa raporda açıkça yazıyor.
