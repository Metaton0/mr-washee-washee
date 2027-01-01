# 21 · Kontroller ve arayüz

> **Durum:** Karar (Claude, 2026-12-13). Görünüş (font, renk, çizim) görsel stile bağlı ve **açık** (bkz. [12-gorsel-ve-assetler.md](12-gorsel-ve-assetler.md)); bu dosya yalnızca **ne nerede, hangi tuşla** sorusunu cevaplar. Ajanlar greybox ile kurar.

## Tuş haritası (klavye + fare)

| Eylem | Tuş | Not |
|---|---|---|
| Yürü | W A S D | |
| Koş | Sol Shift (basılı) | |
| Zıpla | Space | Fizik komedisi için var; kavgada abartılı değil |
| Eğil | Sol Ctrl (basılı) | Tezgah altı, masa altı bakmak |
| Bak | Fare | |
| Etkileşim / tut | E | Bakılan nesne. Tutarken tekrar E = bırak. Karar (oyun testi, Efe 2026-12-27): pakette kısa bas = aç, basılı tut = ele al; elindeki içkiyi boşluğa bakıp E ile bırakırsın |
| Seçenek çarkı | 1 / 2 / 3, fare tekerleği + E | Karar (oyun testi, Efe 2026-12-27): müşteriye E → seçenekler; başka yere bakınca kapanır. Görünüşü: [NPC seçenekleri](#npc-seçenekleri) |
| Yumruk / fırlat | Sol tık | Basılı tut = güçlü yumruk (bkz. [13-kavga-fizik.md](13-kavga-fizik.md#eylemler-öneri)) |
| İtme | Sağ tık | |
| Defter | Tab | Eline defteri alır, tekrar Tab kapatır |
| Bas-konuş | V | Yalnızca ayarlarda bas-konuş seçiliyse (varsayılan açık mikrofon, bkz. [15](15-sesli-sohbet.md)) |
| Menü | Esc | Oyun durmaz (co-op) |

- **Unity Input System** paketi. Tek bir Input Actions dosyası: `Assets/_Project/Systems/Player/Input/MrWasheeControls.inputactions`. Action map'ler: `Player`, `Device` (monitör/kasa kullanırken), `Menu`.
- Kodda tuş adı yazılmaz; her zaman action adı (`Interact`, `Punch`). Ekrandaki tuş ipucu da action'dan okunur.
- Tüm tuşlar **ayarlardan değiştirilebilir** (Input System rebinding), kayıt `PlayerPrefs`'te.
- **Gamepad:** demoda yok, ama action'lar gamepad eklenebilecek şekilde tanımlanır (yön için `Vector2`, buton isimleri genel). Steam Deck tam sürümde düşünülür.

## NPC seçenekleri

**Karar (Ferhat, 2027-01-01):** Seçenekler masadaki düğmelerde ya da düz listede değil, NPC'nin arkasında duran 3 boyutlu ahşap bir **rulet çarkında** çıkar (Persona 5 gibi kişinin etrafında). Cepler gerçek rulet gibi **kırmızı siyah**; **top seçili cepte** durur. Altın halka kalan süredir.

- Çarkı yalnızca o oyuncu görür, ortası açıktır: kişinin yüzü, elindeki ve arkasındakiler kapanmaz.
- Tuşlar değişmez, öğrenecek yeni bir şey yoktur.
- Uzmanı seçeneği **daha uzun görür**: çamaşırhaneci karşılamada, hile tespitçisi hilede. Herkes yapabilir (rol kilidi yok, [02](02-roller.md)).

> **Öneri:** Süreler. Karşılama 8 sn, çamaşırhaneci 12 sn; dolunca müşteri gitmez, keyfi biraz kaçar, çark baştan döner ([10](10-denge.md#masalar-ve-müşteri-mutluluğu-tableconfig-customertypedefinition)). Hilecide "Yakala!" yalnızca işareti görenin ekranında kendiliğinden belirir ([11](11-npc.md#yakalama-kuralı)). İçki isteyen müşterinin çarkını barmen ve elinde içki olan görür. Kendiliğinden beliren çarkta top, ancak yaklaşıp kişiye bakınca (E işe yarayacakken) cebe düşer.

## Oyun içinde duran arayüz (diegetic)

Onaylı yön: kutu kutu kart arayüzü yok, bilgi oyunun dünyasındaki nesnelerde durur ([12](12-gorsel-ve-assetler.md#ui)). Bir nesneyi kullanmak için ona bakıp **E**'ye basılır; kamera nesneye yaklaşır, çıkmak için **E** ya da **Esc**.

### Defter (her oyuncuda)

- Tab ile ekranın alt yarısına kalkan, elde tutulan küçük defter. Oyuncu defter açıkken yürüyebilir ama yumruk atamaz.
- Sayfalar (A/D ya da fare tekerleği ile çevrilir):
  1. **Bugün:** günün hedefleri ve rolünün kısa ipuçları (öğretici günlerde detaylı).
  2. **Notlar:** yaşlı adamın ipuçları ve görevleri ([04](04-sistemler.md#yaşlı-adam)).
  3. **Dün:** önceki günün hesabı.
- Şifre **deftere yazılmaz.** Şifre çamaşırhane tezgahının altındaki kağıtta (onaylı); bilmek için oraya gitmek ya da sesli sormak gerekir. Bu, ekip konuşmasını artırır.

### Gün sonu hesabı

- Gün bitince gazinodaki masanın üstünde **büyük hesap defteri** açılır; herkes aynı defteri okur ([03](03-gun-dongusu.md#gün-sonu-hesap-ekranı)). Kamera defterin üstüne iner, tüm oyuncular aynı görüntüyü görür. Host "Devam"a basınca geliştirme ekranına geçilir.

### CCTV monitörü

- Arka ofiste masa üstünde bir monitör. E ile oturulur, ekran monitörün çerçevesi içinden tam görüntüye geçer.
- **1 / 2 / 3** ya da **A / D**: kamera değiştir. **Sol tık**: kişiyi işaretle ([11-npc.md](11-npc.md#cctv)). **E / Esc**: kalk.
- Monitördeyken oyuncunun bedeni sandalyede kalır; başkası onu itebilir (komik an).

### Yazar kasa

- Kasiyerin tezgahında. E ile kullanılır; ekranda tutar, tuşlar ve "nakite çevir" düğmesi. Para miktarı **kasanın ekranında** görünür, HUD'da değil.
- Kirli para buradan **çuvalla** alınır (karar, Ferhat 2027-01-01). Akış: [04](04-sistemler.md#para-çuvalı).

### Diğer nesneler

- Tezgah altındaki şifre kağıdı, çamaşır makinelerinin üstündeki durum ışığı (bozuk/çalışıyor), barın üstündeki sipariş fişleri. Hepsi dünyada, bakınca okunur.

## HUD (en az)

Ekranda sürekli duran yalnızca şunlar:

- Ortada küçük nişangah noktası.
- Bakılan nesnenin altında **etkileşim ipucu** ("E · Tut"). Metin yerelleştirme tablosundan ([20-dil.md](20-dil.md)).
- **Şüphe barı**: 4. günden itibaren, ekranın bir kenarında ince bir şerit (onaylı mekanik, görünüşü stile bağlı).
- Konuşan oyuncunun adı ve küçük ses simgesi.
- NPC konuşmaları için altyazı balonu ya da alt yazı.

Para, saat, görev listesi HUD'da **yok**; bunlar defterde ve kasada.

## Menüler (dünya dışı, düz ekran)

Ana menü, lobi (rol seçimi), ayarlar ve duraklat menüsü normal ekran arayüzüdür. Ayarlar: dil, fare hassasiyeti, FOV (60-100), ses seviyeleri (müzik, efekt, ortam, sesli sohbet), mikrofon modu, tuş atama, altyazı boyutu.

Ayarlar, duraklat menüsü ve Tab defteri yapıldı (#191). Esc önce açık pencereyi (kamera, sipariş) kapatır, sonra duraklat menüsünü açar; oyun durmaz.

> **Öneri:** Defterin sayfası yalnızca fare tekerleğiyle döner. A/D yürüme tuşu olduğu için sayfa çevirmez.

**Ana menü ve kayıt (karar, Ferhat, 2026-12-14):**

- Kayıt yoksa ana menüde "Oyna" olur.
- Kayıt varsa ana menüde **"Devam et"** ve **"Yeni oyun"** olur. "Devam et", oyunların `runId`'ye göre listesini açar ([16](16-baglanti-kopmasi.md#kayıt-dağıtımı)). Tam sürümde demo kayıtları "Demodan devam et" olarak görünür ([19](19-kayit.md)).
- İkisi de oyuncuyu host olarak lobiye götürür.
- Katılan oyuncular kayıt görmez. Kaydı host seçer, istemcilere kayıt yalnızca yedek olarak gelir ([16](16-baglanti-kopmasi.md#kayıt-dağıtımı)).

> **Öneri:** Listede en yeni 5 oyun görünür (`MainMenuConfig.MaxContinueEntries`). Her satırda gün ve son kayıt saati yazar.

> **Öneri:** Lobi, menüde seçilen oyunla açılınca kendiliğinden host başlatmalı. Şimdilik oyuncu lobide "Lobi kur"a basar. Bu iş `Networking`'e aittir, kendi görevinde yapılır.

## Erişilebilirlik ve rahatlık

- Tam ekran parlama, sert beyaz flaş yok (Ferhat'ın kuralı).
- Kamera sallantısı (bira etkisi, yumruk) ayarlardan azaltılabilir.
- Altyazı varsayılan açık.

## Ajanlar için kurallar

- Dünya arayüzleri kendi sisteminde: defter ve HUD `UI`, CCTV `Cctv`, kasa `Economy`. Ortak "nesneyi kullan, kamera yaklaşsın" davranışı `Player` sistemindeki `IUsableDevice` arayüzüyle.
- Arayüz hesap yapmaz; değerleri sahibi olan sistemden okur.
