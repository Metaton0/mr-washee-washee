# 10 · Denge ve sayılar

> **Durum:** Bu dosyadaki tüm sayılar **başlangıç değeri (öneri)**. Ferhat sayıları ve dengeyi tasarıma bıraktı (2026-12-13); oyun test edildikçe değişecekler. Değerler koda gömülmez, sütundaki ScriptableObject alanına yazılır (bkz. [08-teknik-mimari.md](08-teknik-mimari.md#veri-dosyaları-scriptableobject-öneri)). Bir sayı değişince burası da güncellenir.
>
> Kesin kararlar `**Karar:**` diye işaretli. Geri kalan her şey öneridir.

Para birimi: **₺** (oyun içi). Süreler gerçek saniye.

## Gün süresi

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Bir günün açık kalma süresi | 12 dk (oyun saati 20:00 → 02:00) | `DayDefinition.openDurationSeconds = 720` |
| Kapanıştan sonra | Yeni müşteri gelmez; içerideki müşteriler oyununu bitirip çıkar | — |

**Karar (onaylı):** Gün, oyuncular "Günü bitir"e basınca biter. Saat yalnızca müşteri akışını keser; oyuncular istedikleri an (kapanıştan önce de) günü bitirebilir.

## Para

### Kirli ve temiz

- Gazinodan gelen her şey (masa, içki, bahşiş, sepet parası) **kirli**.
- Çamaşırhane geliri **temiz**.
- **Karar (Ferhat, 2026-12-13):** Geliştirmeler yalnızca **temiz** parayla alınır (dükkan, faturalı alışveriş). **Öneri:** Haraç ve rüşvet nakit istenir: önce kirliden, yetmezse temizden düşer. Aklamayı anlamlı yapan kural bu.

### Başlangıç ve gelirler (`EconomyConfig`)

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Başlangıç sermayesi | 250 ₺ temiz (öneri, oyun testi 2026-12-27; önce 1.500, sonra 300) | `startingCleanMoney` |
| Çamaşır yıkatma ücreti | 8 ₺ temiz / müşteri, makineye gönderilirken alınır (öneri, oyun testi 2026-12-27; önce 20, sonra 12) | `laundryFee` |
| Masa geliri (oturan müşteri başına) | 4 ₺ kirli / 10 sn (= 24 ₺/dk; öneri, oyun testi 2026-12-27; önce 5, sonra 3) | `tableIncomePerSeatPer10s` |
| Barda bekleyen (oynayacak kimse yok) | 2 ₺ kirli / 10 sn (öneri, oyun testi) | `BarConfig._barWaitIncome` |
| Masa başında oyuncu bonusu | +%50 (oyuncu masaya 2 m içinde ve masaya bakıyor) | `attendedTableBonus = 0.5` |
| Bir masadaki koltuk | 4 | `TableDefinition.seats` |
| İçki | 15 ₺ kirli / içki | `drinkPrice` |
| Bahşiş | 10-25 ₺ kirli, müşteri çıkarken mutluluk ≥ 70 ise | `tipMin`, `tipMax`, `tipMoodThreshold` |
| Yakalanan hilecinin el konan parası | +50 ₺ kirli | `caughtCheaterBounty` |

### Kesintiler

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Yakalanmayan hileci (gün sonu) | −250 ₺ / hileci (eskiden 150) | `uncaughtCheaterPenalty` |
| Çete haracı (3. gün) | 800 ₺ (5 oyuncu; eskiden 600) | `GangConfig._harac` |
| Kavga kaybedilirse | 1.200 ₺ (haracın %150'si; eskiden 900) | `GangConfig._fightLossTake` |
| Para yetmezse | Çete ne varsa alır, kasa 0'a iner (borç yok) | — |
| Polis rüşveti | Bkz. [Rüşvet](#rüşvet-ve-baskın) | `SuspicionConfig` |

## Masalar ve müşteri mutluluğu (`TableConfig`, `CustomerTypeDefinition`)

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Masada oynama süresi | 120-180 sn | `playDurationMin/Max` |
| Mutluluk (başlangıç) | 50 / 100 | `baseMood` |
| İçki alınca | Mutluluk +30, oynama süresi +%30 (en fazla 2 içki etkili) | `drinkMoodGain`, `drinkPlayTimeBonus` |
| Sırada / tezgahta bekleme | Her 10 sn −5 mutluluk | `waitMoodLossPer10s` |
| Tezgahta seçim süresi dolunca (öneri) | 8 sn, çamaşırhaneci 12 sn; her dolduğunda −3 mutluluk | `CustomerFlowConfig` `_greetSeconds*`, `_greetMissMoodLoss` |
| Masada yakalanmamış hileci varken | Aynı masadakiler −10 | `cheaterTableMoodLoss` |
| Mutluluk 0'a inerse | Müşteri oyunu bırakıp çıkar | — |

> **Öneri:** Barmen içkiyi tek tek taşır; masaya bırakılan içkiyi o masada en az içki almış müşteri alır. 3. içki satılır ama etkisi yoktur. İçki sayıları `BarConfig`'te (Bar sistemi), etkiyi Customers uygular.

> **Öneri (#220):** İçki isteği. Masada biri varken her 25-45 sn'de bir, etkili içki hakkı kalan bir müşteri içki ister ve 20 sn bekler. Yetişilen içki +15 ₺ kirli fazladan kazandırır (15 yerine 30 ₺); kaçırılırsa ceza yok. Masaya bırakılan içki önce isteyene gider. `BarConfig` > `_wish*`. Denge simülasyonuna henüz girmedi.

> **Öneri (#159):** Obur misafir ([11-npc.md](11-npc.md#müşteri-tipleri)). İkram başına 12 ₺, keyif +15, süre +%5, ilk 10 ikram etkili (`BarConfig` > `_appetites`). Masa gelirindeki payı 0,1 (`TableConfig` > `_playShares`). Başlangıç keyfi 60, masada her 10 sn −4, kalış 150-200 sn, günde 1 kişi (`GluttonCustomer.asset`, `CustomerArrivalConfig`). Denge simülasyonuna henüz girmedi.

Ortalama eski müşteri ≈ 45-60 ₺ kirli bırakır (içki, bahşiş ve bakılan masayla ≈ 100-130 ₺).

## Çamaşır makineleri ve aklama (`MachineConfig`, `LaunderingConfig`)

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Başlangıç makinesi | 3 (1. gün 2'si bozuk) | `DayDefinition` |
| Yıkama süresi | 60 sn | `washCycleSeconds` |
| Her yıkamada bozulma şansı | %8 | `breakChancePerCycle` |
| Tamir süresi (çamaşırhaneci basılı tutar) | 8 sn | `repairSeconds` |
| Bir aklama yükü | En fazla 150 ₺ kirli → 150 ₺ temiz, 60 sn | `maxLoadAmount` |
| Güvenli aklama | Aynı anda en fazla 2 makinede aklama | `safeConcurrentLoads = 2` |
| Eşik üstü | Eşik üstündeki her yeni yük: şüphe +4 | `overLimitSuspicion` |
| **Öneri:** Para çuvalını doldurma | Kasiyer 0,8 sn, başkası ×1,5 | `sackFillSeconds`, `standInSlowdown` |
| **Öneri:** Çuvalın makineye girmesi | Elden çıkınca 2 sn içinde, boş makineye en fazla 1,2 m | `sackThrowSeconds`, `sackIntakeDistance` |
| Polisin çuvalı görmesi | 4 m, arada duvar yoksa | `copSeeDistance` |
| Aklama yapan makine | O sırada çamaşır müşterisine verilemez | — |

> **Öneri:** Kasa (nakite çevirme): gazinodan memnun çıkan müşterinin fişi kasada 30 sn bekler (`cashOutTicketSeconds`); kasiyer nakite çevirince fiş başına 10 ₺ kirli komisyon (`cashOutCommission`). Süre dolarsa müşteri kendi çıkar. Gün bittiğinde dönen aklama yükleri o an biter.

Gerilim: makine aklamaya ayrıldıkça çamaşır müşterisi bekler (mutluluk düşer, temiz gelir kaçar); hızlı aklama şüphe getirir.

## Şüphe (`SuspicionConfig`)

Şüphe 0-100 arası. 1-3. günlerde arkada sayılır ama görünmez; **4. gün bar açılır** (onaylı).

### Artıranlar

| Olay | Şüphe |
|---|---|
| Büyük arbede (çete kavgası) | +25 |
| Sivil polis gazinoya yönlendirildi (içeriyi gördü) | +20 |
| Sivil polis kaba şekilde kovuldu / dışarı atıldı | +8 |
| Polis 4 m içindeyken aklama yükü olan makine çalışıyor | +5 (polis başına yük başına bir kez) |
| Eşik üstü aklama yükü | +4 |
| Şifresiz biri yanlışlıkla gazinoya alındı | +3 |
| Biri dışarı atıldı (sokakta olay) | +2 |
| Haksız hile suçlaması (masum müşteri) | +2 |
| Tuzak sepetteki işaretli para aklandı | +10 |
| **Öneri (#164):** arkaya bakan polis açıkta bir şey gördü | +4 (her şey için ayrı) |

### Azaltanlar

| Olay | Şüphe |
|---|---|
| Her gece (gün başında) | −5 |
| Sivil polis normal müşteri gibi ağırlanıp çamaşırı yıkandı | −3 |
| Normal çamaşır müşterisi hizmet aldı | −0,5 (günde en fazla −6) |
| **Öneri (#164):** arkaya bakan polis hiçbir şey bulamadı ([Alarm](04-sistemler.md#alarm)) | −8 |

Çamaşırhaneyi düzgün işletmek paravanı güçlendirir; çamaşırhaneci rolü buradan değer kazanır.

### Eşikler ve sivil polis sıklığı

| Şüphe | Durum | Günlük sivil polis (5 oyuncu) |
|---|---|---|
| 0-19 | Sakin | 0 |
| 20-49 | Göz var | 1 |
| 50-79 | Takip | 2 |
| 80-99 | Sıcak | 3; polisler şifreyi de bilebilir (%50) |
| 100 | **Dolu** → rüşvet dönemi | 3 + rüşvet |

4. günden önce sivil polis gelmez. 4. günün ilk polis ziyareti senaryoludur (bkz. [11-npc.md](11-npc.md#sivil-polis)).

### Rüşvet ve baskın

- Onaylı: şüphe dolunca polise rüşvet ödenir, şüphe artmaya devam ettikçe rüşvet büyür, ödenemezse baskın.
- **Öneri:** Şüphe 100'e ulaştığında bar dolu kalır, sonraki artışlar **"fazla"** olarak birikir (gece düşüşü önce fazladan düşer).
- Her gün başında rüşvet: **250 ₺ + 5 ₺ × fazla** (`bribeBase`, `bribePerExcess`). Ertesi günün rüşveti gün sonu hesap ekranında önceden gösterilir.
- Fazla 0'a inerse ve şüphe 80'in altına düşerse rüşvet dönemi biter.
- Gün başında rüşvet ödenemezse → **baskın**, mekan kapanır (onaylı kaybetme durumu).

## Çete (`GangConfig`)

| Değer | Başlangıç |
|---|---|
| Gelme zamanı | 3. gün, açılıştan ~4 dk sonra |
| Kişi sayısı | Bkz. [Oyuncu sayısına göre ölçek](#oyuncu-sayısına-göre-ölçek) (5 oyuncuda 3) |
| Haraç | 800 ₺ (5 oyuncu) |
| Kazanma | Tüm çeteciler sersemletilip dışarı atılır (90 sn içinde) |
| Kaybetme | 90 sn dolar ya da tüm savaşan oyuncular yere düşer → 1.200 ₺ alıp giderler |

> **Öneri (#172):** Tüm savaşan oyuncular aynı anda yere düşerse kavga ilk iki seferde bitmez, 3 sn sonra kalkıp sürdürürler; üçüncüde kaybedilir. Dışarı atılan çeteci bir kez geri döner, ikinci atılışta pes eder.

Dövüşün kendisi (vuruş, sersemletme, savurma): [13-kavga-fizik.md](13-kavga-fizik.md). Burada yalnızca sonuç kuralları var.

## Geliştirmeler (`UpgradeDefinition`)

Temiz parayla, gün sonu hesap ekranından sonra.

| Geliştirme | Fiyat | Açılış | Etki |
|---|---|---|---|
| 3. masa | 400 ₺ | 1. gün sonu | +4 koltuk |
| Yeni çamaşır makinesi | 350 ₺ | 2. gün sonu | +1 makine (çamaşır + aklama) |
| Dekor parçası (lamba, halı, tablo…) | 50-150 ₺ | 1. gün sonu | Her biri baz mutluluk +2 (toplam en fazla +20); hile tespitçisi yerleştirir |
| **CCTV** | 900 ₺ | 4. gün sonu (5. gün kullanılır, karar) | 3 kamera: masalar + kapı. Bkz. [11-npc.md](11-npc.md#cctv) |

Onaylı: ilk büyük geliştirme CCTV, 5. gün. **Karar (Ferhat, 2026-12-13):** 4. gün sonu ekranında satışa çıkar, 5. gün oynanırken kullanılır.

## Simülasyon

Sayılar **2026-12-17'de** demo simülasyonuyla ayarlandı (`Assets/_Project/Systems/Balance`, ayrıntı [README](../Assets/_Project/Systems/Balance/README.md)). Simülasyon 5 günü host kurallarıyla, gerçek config sayılarıyla oynatır; her senaryo 200 farklı tohumla (aşağıdaki tablo 2026-12-27, 100 tohum). Kural ya da sayı değişince `DemoBalanceTests` hedefleri yeniden kontrol eder; Unity'siz denemek için `dotnet run --project tools/balance-sim -- 200`.

### Hedefler (testte)

| Hedef | Ölçü |
|---|---|
| İyi oynayan ekip 4. gün sonu CCTV'yi alabilsin (5. gün kullanır) | 1-5 oyuncu, haraç ödenirse; 2-5 oyuncu kavga edilirse: koşuların ≥ %80'i |
| Kimse demo içinde baskın yemesin; baskın yalnızca çok dikkatsiz oyunda | Her senaryoda baskın ≤ %5 |
| Kötü oynayan zorlansın | 4. gün sonu temiz parası iyi ekibin ≤ %80'i; 1-3 oyuncu kötü + kavga ekip CCTV'yi 4. gün çoğu zaman alamaz (≤ %75) |
| Tek oyuncu da bitirebilsin | Tek oyunculu her senaryo baskınsız biter |

### Oyuncu profilleri (varsayım, `PlayStyle`)

| | İyi | Orta | Kötü |
|---|---|---|---|
| Tezgahta müşteri başına | 5 sn | 8 sn | 12 sn |
| Israrcıyı doğru reddetme / polisi tanıma | %95 / %85 | %80 / %60 | %55 / %30 |
| Hileciyi yakalama | %90 | %65 | %35 |
| Masa başında durma (bonus payı) | %90 | %60 | %30 |
| İçki götürme | %85 | %60 | %30 |
| Aklamada eşiği aşma (deneme başına) | hiç | %25 | %70 |
| Çete kavgasını kazanma | %80 | %50 | %25 |
| Günlük haksız suçlama | 0,2 | 0,6 | 1,2 |

Oyuncular rolleri [02-roller.md](02-roller.md) sırasıyla doldurur (1: çamaşırhaneci, 2: + kavgacı, 3: + tespitçi, 4: + kasiyer, 5: + barmen). Tek oyuncu çamaşırhaneci ya da barmen olarak denenir.

### Sonuç (son sayılarla)

Gün sütunları: gün sonu toplam kasa, parantezde temiz (geliştirmeler alındıktan sonra; CCTV 4. gün sonu alınır). "Şüphe": 5. gün sonu ortalaması / tüm koşulardaki en yüksek (fazla dahil).

| Senaryo | Baskın | CCTV 4. gün | 3. masa | Rüşvet | 1. gün | 2. gün | 3. gün | 4. gün | 5. gün | En düşük kasa | Şüphe (5. gün / tepe) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1p iyi öde (çamaşırhaneci) | 0% | 99% | 1% | 0% | 551 (551) | 839 (839) | 918 (918) | 548 (548) | 1360 (1360) | 574 | 1 / 6 |
| 2p iyi öde | 0% | 100% | 1% | 0% | 597 (597) | 1031 (1031) | 1097 (1097) | 801 (801) | 1711 (1711) | 837 | 1 / 6 |
| 3p iyi öde | 0% | 100% | 5% | 0% | 666 (666) | 1254 (1254) | 1322 (1322) | 1180 (1180) | 2211 (2211) | 1373 | 1 / 7 |
| 4p iyi öde | 0% | 100% | 6% | 0% | 890 (885) | 1777 (1771) | 2040 (2035) | 2223 (2216) | 3697 (3679) | 2965 | 1 / 24 |
| 5p iyi öde | 0% | 100% | 30% | 0% | 1340 (1316) | 2821 (2797) | 3669 (3628) | 4532 (4465) | 6729 (6558) | 5683 | 1 / 12 |
| 1p iyi öde (barmen) | 0% | 32% | 0% | 0% | 558 (541) | 736 (726) | 590 (575) | 516 (500) | 500 (482) | 25 | 2 / 22 |
| 1p iyi dövüş (çamaşırhaneci) | 0% | 94% | 1% | 0% | 551 (551) | 839 (839) | 890 (890) | 563 (563) | 1345 (1345) | 253 | 3 / 39 |
| 2p iyi dövüş | 0% | 100% | 2% | 0% | 597 (597) | 1031 (1031) | 1351 (1351) | 1035 (1035) | 1925 (1925) | 724 | 5 / 30 |
| 3p iyi dövüş | 0% | 100% | 4% | 0% | 666 (666) | 1254 (1254) | 1632 (1632) | 1494 (1494) | 2544 (2544) | 786 | 5 / 36 |
| 4p iyi dövüş | 0% | 100% | 2% | 0% | 890 (885) | 1777 (1771) | 2445 (2444) | 2639 (2632) | 4098 (4087) | 2706 | 6 / 38 |
| 5p iyi dövüş | 0% | 100% | 27% | 0% | 1340 (1316) | 2821 (2797) | 4003 (3992) | 4878 (4820) | 7084 (6940) | 5355 | 7 / 39 |
| 1p iyi dövüş (barmen) | 0% | 38% | 0% | 0% | 558 (541) | 736 (726) | 554 (554) | 445 (430) | 548 (535) | 4 | 17 / 38 |
| 1p orta öde (çamaşırhaneci) | 0% | 100% | 3% | 0% | 555 (555) | 808 (808) | 908 (908) | 544 (544) | 1399 (1399) | 793 | 1 / 23 |
| 2p orta öde | 0% | 99% | 3% | 0% | 585 (585) | 958 (958) | 1014 (1014) | 690 (690) | 1601 (1601) | 909 | 2 / 24 |
| 3p orta öde | 0% | 100% | 2% | 0% | 633 (633) | 1146 (1146) | 1129 (1129) | 928 (928) | 1921 (1921) | 1160 | 2 / 25 |
| 4p orta öde | 0% | 100% | 13% | 0% | 830 (826) | 1584 (1581) | 1703 (1698) | 1751 (1749) | 3056 (3030) | 1756 | 4 / 24 |
| 5p orta öde | 0% | 100% | 31% | 0% | 1106 (1094) | 2304 (2294) | 2745 (2728) | 3321 (3289) | 5150 (5109) | 3662 | 13 / 61 |
| 1p orta öde (barmen) | 0% | 0% | 0% | 0% | 323 (320) | 308 (305) | 63 (61) | 106 (105) | 222 (216) | 0 | 5 / 27 |
| 1p orta dövüş (çamaşırhaneci) | 0% | 79% | 3% | 0% | 555 (555) | 808 (808) | 589 (589) | 420 (420) | 1083 (1083) | 75 | 7 / 49 |
| 2p orta dövüş | 0% | 91% | 2% | 0% | 585 (585) | 958 (958) | 941 (941) | 699 (699) | 1554 (1554) | 419 | 12 / 55 |
| 3p orta dövüş | 0% | 93% | 2% | 0% | 633 (633) | 1146 (1146) | 1009 (1009) | 845 (845) | 1761 (1761) | 497 | 12 / 42 |
| 4p orta dövüş | 0% | 100% | 15% | 0% | 830 (826) | 1584 (1581) | 1527 (1527) | 1552 (1551) | 2885 (2877) | 1524 | 16 / 50 |
| 5p orta dövüş | 0% | 100% | 29% | 0% | 1106 (1094) | 2304 (2294) | 2772 (2772) | 3297 (3269) | 5165 (5068) | 3635 | 31 / 69 |
| 1p orta dövüş (barmen) | 0% | 0% | 0% | 0% | 323 (320) | 308 (305) | 56 (56) | 95 (95) | 222 (218) | 0 | 22 / 53 |
| 1p kötü öde (çamaşırhaneci) | 0% | 100% | 6% | 0% | 566 (566) | 831 (831) | 953 (953) | 616 (616) | 1464 (1464) | 576 | 4 / 26 |
| 2p kötü öde | 0% | 100% | 1% | 0% | 590 (590) | 954 (954) | 1022 (1022) | 717 (717) | 1563 (1563) | 657 | 6 / 47 |
| 3p kötü öde | 0% | 99% | 3% | 0% | 614 (614) | 1069 (1069) | 986 (986) | 702 (702) | 1620 (1620) | 721 | 6 / 29 |
| 4p kötü öde | 0% | 100% | 15% | 0% | 784 (780) | 1431 (1428) | 1427 (1425) | 1321 (1313) | 2524 (2505) | 909 | 15 / 46 |
| 5p kötü öde | 0% | 100% | 22% | 0% | 919 (910) | 1781 (1778) | 1875 (1869) | 2034 (2024) | 3483 (3451) | 1511 | 26 / 94 |
| 1p kötü öde (barmen) | 0% | 0% | 0% | 0% | 272 (272) | 221 (221) | 9 (8) | 38 (38) | 106 (105) | 0 | 8 / 27 |
| 1p kötü dövüş (çamaşırhaneci) | 0% | 63% | 2% | 0% | 566 (566) | 831 (831) | 450 (450) | 458 (458) | 1010 (1010) | 124 | 17 / 48 |
| 2p kötü dövüş | 0% | 64% | 2% | 0% | 590 (590) | 954 (954) | 503 (503) | 522 (522) | 1037 (1037) | 75 | 22 / 64 |
| 3p kötü dövüş | 0% | 63% | 3% | 0% | 614 (614) | 1069 (1069) | 563 (563) | 621 (621) | 1240 (1240) | 129 | 23 / 65 |
| 4p kötü dövüş | 0% | 94% | 10% | 0% | 784 (780) | 1431 (1428) | 985 (985) | 951 (947) | 2158 (2139) | 575 | 39 / 78 |
| 5p kötü dövüş | 0% | 100% | 19% | 0% | 919 (910) | 1781 (1778) | 1379 (1379) | 1487 (1471) | 2951 (2913) | 1307 | 56 / 108 |
| 1p kötü dövüş (barmen) | 0% | 0% | 0% | 0% | 272 (272) | 221 (221) | 1 (1) | 27 (27) | 78 (76) | 0 | 30 / 73 |

### Bulgular

- **Çamaşırhane ve gazino (oyun testi, 2026-12-27):** "Çamaşırhane gazinodan çok kazandırıyor" hissinin asıl nedeni gün sonu defteriydi: aklanan gazino parası çamaşırhane geliri diye toplanıyordu. Aklama artık ayrı bölüm. Ayrıca masa geliri arttı, yıkama ücreti azaldı: tek oyuncu 1. günde gazinodan ~250 ₺, çamaşırdan ~90 ₺; 5 kişilik ekip ~970'e karşı ~110 ₺ kazanır.
- **Eski sayılarla oyun çok kolaydı:** 1.500 ₺ başlangıç sermayesi tek başına 3. masa + CCTV'ye yetiyordu; her senaryo, kötü oyun bile, CCTV'yi 4. gün alıyordu ve kimse sıkışmıyordu. Ana düzeltme başlangıç sermayesi (o gün 300, şimdi 250).
- **5 kişilik ekip hâlâ rahat:** 5 oyuncuda müşteri iki kat, üstüne içki, bahşiş, bakılan masa ve kasa bonusları geliyor; 4. gün sonu ~5.000 ₺ temiz. Kötü 5 kişilik ekip de CCTV'yi alıyor (ama iyi ekibin yarısı kadar parayla). Geliştirme fiyatları oyuncu sayısıyla ölçeklenmediği sürece büyük ekipte para baskısı düşük kalır; bkz. [07-acik-sorular.md](07-acik-sorular.md).
- **Tek oyuncu çamaşırhaneci olmalı:** tek oyunculu barmen beş işi birden yapmaya çalışınca tezgah tıkanıyor, müşteri kaçıyor (orta oyunda 4. gün CCTV %0). Çamaşırhaneci olarak iyi oyunda CCTV %99; iyi oynayan tek barmende %32.
- **Rüşvet ve baskın demo içinde neredeyse hiç olmuyor:** en kötü senaryoda (5 kişi, kötü, kavga) bile şüphe 5. gün ~50, tepe ~160 tek tük; rüşvet dönemi ≤ %1. Rüşvet sayıları ([#19](https://github.com/Metaton0/mr-washee-washee/issues/19)) değiştirilmedi.
- **3. masa demo içinde nadiren gerekiyor:** 8 koltuk yalnızca 5 kişilik ekipte, o da günlerin ~%25'inde doluyor (simülasyonda 3. masa yalnızca koltuklar dolunca alınıyor).
- **Oyunda eksik bulunanlar (giderildi):** 2. günün senaryolu hilecisi `Day2` gün tanımında (`cheater_arrives`), geliyor. Masa başındaki oyuncuyu gören algılama sahnede yoktu, bakılan masa kazancı oyunda hiç işlemiyordu; eklendi (2026-12-27, `MrWashee/Kurulum/Masa başı algılama`). Tanımlı ama yayınlanmayan üç şüphe olayı (normal çamaşır müşterisi −0,5, şifresiz biri gazinoya +3, polis yakınında aklama +5) artık Suspicion'daki `IncidentWatch` ile bağlı.

## Oyuncu sayısına göre ölçek

**Karar (Ferhat, 2026-12-13):** 5'ten az oyuncuda boş roller **doldurulmaz** (NPC yok). Oyun kolaylaşır ve az kişiyle devam eder.

**Öneri: nasıl kolaylaşır** (`PlayerScalingConfig`):

| Oyuncu | Müşteri akışı | Hileci / polis / ısrarcı sıklığı | Haraç, rüşvet tabanı | Çeteci |
|---|---|---|---|---|
| 5 | ×1,0 | ×1,0 | ×1,0 | 3 |
| 4 | ×1,0 | ×0,8 | ×0,9 | 3 |
| 3 | ×0,9 | ×0,6 | ×0,8 | 2 |
| 2 | ×0,85 | ×0,45 | ×0,65 | 2 |
| 1 | ×0,8 | ×0,3 | ×0,5 | 1 |

Müşteri akışı 2026-12-17'de simülasyonla yükseltildi (eskiden 0,5 / 0,65 / 0,8 / 0,9): az kişide boş rollerin bonusları da (içki, bakılan masa, kasa) eksik olduğu için gelir iki kat düşüyordu.

> **Öneri (#191): daha kalabalık dükkan.** Müşteri akışı 1-4 kişide yükseldi (eskiden 0,6 / 0,75 / 0,85 / 0,95). Çamaşır müşterisi 1-5. gün 14 / 16 / 16 / 18 / 18 (eskiden 10 / 12 / 12 / 14 / 14; `CustomerArrivalConfig`); eski müşteri ve ısrarcı sayısı aynı. Tek kişi 1. günde ~12 yerine ~18 müşteri görür. Gelir aynı kalsın diye yıkatma ücreti 20 ₺ yerine 12 ₺. Ücret oyun testinden sonra 8 ₺'ye indi; yukarıdaki sonuç tablosu son sayılarladır.

Geliştirme fiyatları değişmez (az kişiyle büyüme biraz daha yavaş, ama baskı çok daha az). Senaryolu olaylar (2. gün ilk hileci, 3. gün çete, 4. gün polis, 5. gün sepet) her oyuncu sayısında olur.

**Boş rolün işi ne olur** (öneri; barmenin boş rolü doldurabilmesi onaylı):

| Boş rol | Ne olur |
|---|---|
| Çamaşırhaneci | Kapı kendi işler: şifreli müşteri gazinoya geçer, ısrarcı bir süre sonra gider (+2 şüphe). Sivil polis gazinoya girmez ama çamaşır geliri yarıya düşer (self servis). Makine bozulursa bozuk kalır. |
| Kavgacı | Israrcılar bir süre sonra kendileri gider. Çete kavgasında herkes dövüşebilir ama daha zayıf vurur. |
| Hile tespitçisi | Hileci sıklığı ayrıca ×0,5. Herhangi bir oyuncu hileciyi yakalayabilir. Dekoru herkes yerleştirebilir. |
| Kasiyer | Müşteriler kendi çıkar, kasiyer komisyonu yok. Gün sonunda kalan kirli paranın %85'i kendiliğinden temize geçer (aklama şüphesi yok, %15 kayıp; eskiden %70). Barmen varsa o aklar, kayıp yok. |
| Barmen | İçki ve bahşiş yok. Başka etkisi yok. |

Rol kilidi yok ([docs/02](02-roller.md), karar Ferhat 2026-12-19): her oyuncu her rolün eylemini yapabilir. Uzman olmayan daha yavaştır: tamir ve aklama süreleri ×1,5 (`PlayerScalingConfig` / `LaunderingConfig` vekil çarpanları). Yönlendirme, kanat/dolap, içki, hile yakalama, CCTV ve dekorda henüz uzman çarpanı yok (açık soru: [07](07-acik-sorular.md)).

## Faz 2 öneri sayıları

> **Öneri** (Efe'nin Faz 2 kapsamı, [#139](https://github.com/Metaton0/mr-washee-washee/issues/139)). Kurallar: [26](26-mekan-ve-siparis.md), [27](27-gun-sonu-odul-ekrani.md), [28](28-borc-ve-mafya.md). Simülasyonla henüz denenmedi.

### Mekan ve build modu (`VenueExpansionConfig`, `BuildConfig`)

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Grid hücresi | 0,5 m | `BuildConfig.cellSize` |
| Satışta geri gelen | alış fiyatının %50'si (temiz) | `BuildConfig.sellRefundRatio` |
| Gazinonun arka bölümü (küçük başlangıçtan büyüme, [26](26-mekan-ve-siparis.md#1-mekan-ölçüsü)) | 600 ₺ temiz, 2. gün sonu açılır | `BuildConfig` oda: `price`, `unlockDay` |
| Çamaşırhanenin sol bölümü (küçük başlangıçtan büyüme, [26](26-mekan-ve-siparis.md#1-mekan-ölçüsü)) | 900 ₺ temiz, 4. gün sonu açılır | aynı |
| Gazino genişletme (duvar yıkma) | 1.500 ₺ temiz, 6. gün sonu açılır | `RoomDefinition.price`, `unlockDay` |
| VIP oda | 3.000 ₺ temiz, 10. gün sonu | aynı |
| İkinci depo | 800 ₺ temiz, 8. gün sonu | aynı |
| Yıkım günü şüphesi | +10 | `RoomDefinition.suspicionOnBuild` |

### Sipariş ve hırsız (`OrdersConfig`)

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Teslimat süresi | 120-240 sn | `deliveryMinSeconds`, `deliveryMaxSeconds` |
| Paket alınmazsa hırsız bekleme | 45 sn | `unattendedSeconds` |
| Hırsız gelme olasılığı (bekleme dolunca) | %40 | `thiefChance` |
| Sigorta | fiyatın %15'i | `insuranceRatio` |
| Hırsızı dövmek | +2 şüphe (sokak olayı, mevcut) | `SuspicionConfig` |
| İçki kasası (120 ₺ temiz) | 12 içki, her biri +20 ₺ kirli (toplam 240 ₺) | `uses`, `BarConfig._crateDrinkBonus` |
| Deterjan (60 ₺ temiz) | 15 yıkama, her biri +8 ₺ temiz (toplam 120 ₺) | `uses`, `MachineConfig._detergentBonus` |
| Çip takımı (150 ₺ temiz) | 150 el, her biri +2 ₺ kirli (toplam 300 ₺) | `uses`, `TableConfig._chipSetBonus` |

> **Öneri:** Üç malzeme de sonuna kadar kullanılınca fiyatının iki katını getirir; kazanç zamana yayılır ve paket hırsıza kaptırılabilir. Denge simülasyonuna henüz girmedi.

### Gün sonu ödülleri (`AwardsConfig`)

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Ekranda en fazla ödül | 6 (MVP her zaman) | `maxAwards` |
| MVP puanı | hileci ×3, dışarı atılan ×2, yere serilen ×1, tamir ×1 | `mvp*Weight` |
| Manşet eşikleri | 3 eşya kırıldıysa "eşyalar kırıldı", 3 arbedede "arbede" | `smashedHeadlineMinProps`, `brawlHeadlineMinBrawls` |
| Ekran süresi | 25 sn (atlanabilir) | `DayReportConfig.awardsShowSeconds` |
| Kim yaptı penceresi | eşya kırma 4 sn, dışarı atma 10 sn | `PropsConfig` / `CombatConfig` `attributionWindowSeconds` |

### Mafya vadesi (`DebtConfig`)

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Vade aralığı | 5 gün (ilk vade 10. gün sonu; 5. gün sonu yalnızca haber) | `intervalDays`, `firstDueDay` |
| İlk vade | 3.000 ₺ temiz (5 oyuncu), sonra her vadede ×1,5 | `firstAmount`, `growth` |
| Ödenemeyen kalan | sonraki vadeye ×2 | `unpaidMultiplier` |
| Yaptırım süresi | 5 gün | `penaltyDays` |
| Oyun biter | 2. ödenemeyen vade | `strikesToLose` |
| Oyuncu sayısı | "Haraç, rüşvet tabanı" çarpanı | `PlayerScalingConfig` |

### Eşya seviyeleri (`ItemTierConfig`)

> **Öneri** ([26 §6](26-mekan-ve-siparis.md#6-eşya-seviyeleri-köhneden-cozyye)). Simülasyonla henüz denenmedi. Fiyatlar temiz para.

| Değer | 1 → 2 | 2 → 3 | SO alanı |
|---|---|---|---|
| Çamaşır makinesi / kurutucu (tanesi) | 250 ₺ | 600 ₺ | `ItemTierConfig` (`priceTo2` / `priceTo3`) |
| Gazino masası (sandalyeleriyle) | 300 ₺ | 800 ₺ | aynı |
| Tezgah | 200 ₺ | 500 ₺ | aynı |
| Duvar ve zemin (oda başına) | 400 ₺ | 900 ₺ | `ItemTierConfig` (`priceTo2` / `priceTo3`) |
| Işık (oda başına) | 150 ₺ | 400 ₺ | aynı |
| Köhne makinenin bozulma şansı (seviye 1 / 2 / 3) | ×2 / ×1,3 / ×1 (bugünkü bakım kuralına çarpan) | | `ItemTierConfig.breakdownMultiplier` |
| Müşteri harcaması (mekanın ortalama seviyesi 1 / 2 / 3) | ×1 / ×1,08 / ×1,15 | | `ItemTierConfig.spendMultiplier` |

Etki satırları yalnızca [07](07-acik-sorular.md#oyun-tasarımı)'deki açık soru "oynanışı etkilesin" diye kapanırsa kullanılır.
