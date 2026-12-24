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
| Başlangıç sermayesi | 300 ₺ temiz (simülasyonla ayarlandı, 2026-12-17; eskiden 1.500) | `startingCleanMoney` |
| Çamaşır yıkatma ücreti | 12 ₺ temiz / müşteri (öneri, #191; eskiden 20) | `laundryFee` |
| Masa geliri (oturan müşteri başına) | 3 ₺ kirli / 10 sn (= 18 ₺/dk; eskiden 5) | `tableIncomePerSeatPer10s` |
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
| Masada yakalanmamış hileci varken | Aynı masadakiler −10 | `cheaterTableMoodLoss` |
| Mutluluk 0'a inerse | Müşteri oyunu bırakıp çıkar | — |

> **Öneri:** Barmen içkiyi tek tek taşır; masaya bırakılan içkiyi o masada en az içki almış müşteri alır. 3. içki satılır ama etkisi yoktur. İçki sayıları `BarConfig`'te (Bar sistemi), etkiyi Customers uygular.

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

Sayılar **2026-12-17'de** demo simülasyonuyla ayarlandı (`Assets/_Project/Systems/Balance`, ayrıntı [README](../Assets/_Project/Systems/Balance/README.md)). Simülasyon 5 günü host kurallarıyla, gerçek config sayılarıyla oynatır; her senaryo 200 farklı tohumla. Kural ya da sayı değişince `DemoBalanceTests` hedefleri yeniden kontrol eder; Unity'siz denemek için `dotnet run --project tools/balance-sim -- 200`.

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
| 1p iyi öde (çamaşırhaneci) | 0% | 92% | 0% | 0% | 574 (574) | 773 (773) | 749 (749) | 353 (353) | 918 (918) | 367 | 1 / 24 |
| 2p iyi öde | 0% | 100% | 0% | 0% | 679 (679) | 1040 (1040) | 1049 (1049) | 715 (715) | 1552 (1552) | 773 | 0 / 22 |
| 3p iyi öde | 0% | 100% | 1% | 0% | 746 (746) | 1344 (1344) | 1371 (1371) | 1178 (1178) | 2148 (2148) | 1494 | 1 / 7 |
| 4p iyi öde | 0% | 100% | 2% | 0% | 944 (939) | 1786 (1780) | 1980 (1975) | 2053 (2049) | 3380 (3375) | 2593 | 1 / 23 |
| 5p iyi öde | 0% | 100% | 25% | 0% | 1320 (1301) | 2710 (2691) | 3408 (3385) | 4167 (4147) | 6183 (6152) | 5001 | 1 / 23 |
| 1p iyi öde (barmen) | 0% | 100% | 0% | 0% | 704 (679) | 1057 (1045) | 1129 (1106) | 660 (636) | 1299 (1278) | 348 | 3 / 27 |
| 1p iyi dövüş (çamaşırhaneci) | 0% | 69% | 0% | 0% | 574 (574) | 773 (773) | 709 (709) | 523 (523) | 909 (909) | 41 | 8 / 42 |
| 2p iyi dövüş | 0% | 99% | 2% | 0% | 679 (679) | 1040 (1040) | 1283 (1283) | 956 (956) | 1762 (1762) | 541 | 5 / 43 |
| 3p iyi dövüş | 0% | 100% | 2% | 0% | 746 (746) | 1344 (1344) | 1630 (1630) | 1437 (1437) | 2449 (2449) | 1109 | 6 / 31 |
| 4p iyi dövüş | 0% | 100% | 3% | 0% | 944 (939) | 1786 (1780) | 2368 (2368) | 2441 (2438) | 3738 (3732) | 2189 | 6 / 38 |
| 5p iyi dövüş | 0% | 100% | 24% | 0% | 1320 (1301) | 2710 (2691) | 3861 (3861) | 4639 (4618) | 6681 (6656) | 4811 | 7 / 31 |
| 1p iyi dövüş (barmen) | 0% | 89% | 0% | 0% | 704 (679) | 1057 (1045) | 1021 (1020) | 644 (624) | 1150 (1130) | 75 | 17 / 42 |
| 1p orta öde (çamaşırhaneci) | 0% | 95% | 0% | 0% | 579 (579) | 757 (757) | 732 (732) | 324 (324) | 939 (939) | 148 | 2 / 24 |
| 2p orta öde | 0% | 100% | 1% | 0% | 674 (674) | 995 (995) | 985 (985) | 627 (627) | 1441 (1441) | 438 | 1 / 26 |
| 3p orta öde | 0% | 100% | 2% | 0% | 721 (721) | 1236 (1236) | 1197 (1197) | 937 (937) | 1843 (1843) | 781 | 2 / 27 |
| 4p orta öde | 0% | 100% | 7% | 0% | 902 (900) | 1622 (1620) | 1686 (1683) | 1656 (1655) | 2888 (2886) | 1515 | 3 / 26 |
| 5p orta öde | 0% | 100% | 24% | 0% | 1163 (1151) | 2258 (2250) | 2661 (2650) | 3110 (3101) | 4843 (4834) | 3394 | 9 / 44 |
| 1p orta öde (barmen) | 0% | 0% | 0% | 0% | 465 (455) | 518 (512) | 281 (276) | 402 (398) | 493 (475) | 1 | 5 / 28 |
| 1p orta dövüş (çamaşırhaneci) | 0% | 45% | 1% | 0% | 579 (579) | 757 (757) | 491 (491) | 533 (533) | 764 (764) | 34 | 13 / 46 |
| 2p orta dövüş | 0% | 86% | 0% | 0% | 674 (674) | 995 (995) | 834 (834) | 606 (606) | 1298 (1298) | 276 | 11 / 51 |
| 3p orta dövüş | 0% | 97% | 3% | 0% | 721 (721) | 1236 (1236) | 1118 (1118) | 875 (875) | 1754 (1754) | 575 | 12 / 48 |
| 4p orta dövüş | 0% | 100% | 7% | 0% | 902 (900) | 1622 (1620) | 1619 (1619) | 1592 (1590) | 2790 (2788) | 1350 | 16 / 59 |
| 5p orta dövüş | 0% | 100% | 31% | 0% | 1163 (1151) | 2258 (2250) | 2579 (2579) | 3034 (3026) | 4747 (4735) | 2833 | 26 / 75 |
| 1p orta dövüş (barmen) | 0% | 2% | 0% | 0% | 465 (455) | 518 (512) | 149 (149) | 251 (248) | 395 (382) | 6 | 22 / 61 |
| 1p kötü öde (çamaşırhaneci) | 0% | 92% | 0% | 0% | 591 (591) | 741 (741) | 724 (724) | 344 (344) | 949 (949) | 232 | 7 / 29 |
| 2p kötü öde | 0% | 99% | 1% | 0% | 674 (674) | 978 (978) | 960 (960) | 603 (603) | 1434 (1434) | 357 | 5 / 28 |
| 3p kötü öde | 0% | 99% | 8% | 0% | 706 (706) | 1125 (1125) | 1048 (1048) | 736 (736) | 1593 (1593) | 537 | 5 / 34 |
| 4p kötü öde | 0% | 100% | 6% | 0% | 849 (846) | 1437 (1437) | 1398 (1396) | 1250 (1249) | 2344 (2341) | 1326 | 12 / 53 |
| 5p kötü öde | 0% | 100% | 28% | 0% | 981 (973) | 1762 (1759) | 1822 (1817) | 1876 (1874) | 3227 (3222) | 1690 | 22 / 80 |
| 1p kötü öde (barmen) | 0% | 0% | 0% | 0% | 367 (365) | 313 (312) | 55 (54) | 112 (111) | 240 (237) | 0 | 9 / 52 |
| 1p kötü dövüş (çamaşırhaneci) | 0% | 24% | 0% | 0% | 591 (591) | 741 (741) | 249 (249) | 486 (486) | 547 (547) | 1 | 22 / 65 |
| 2p kötü dövüş | 0% | 53% | 2% | 0% | 674 (674) | 978 (978) | 464 (464) | 509 (509) | 925 (925) | 36 | 20 / 65 |
| 3p kötü dövüş | 0% | 61% | 6% | 0% | 706 (706) | 1125 (1125) | 543 (543) | 577 (577) | 1123 (1123) | 35 | 23 / 67 |
| 4p kötü dövüş | 0% | 94% | 6% | 0% | 849 (846) | 1437 (1437) | 917 (917) | 815 (814) | 1878 (1874) | 69 | 35 / 90 |
| 5p kötü dövüş | 0% | 100% | 29% | 0% | 981 (973) | 1762 (1759) | 1329 (1329) | 1404 (1401) | 2818 (2813) | 958 | 49 / 160 |
| 1p kötü dövüş (barmen) | 0% | 0% | 0% | 0% | 367 (365) | 313 (312) | 12 (12) | 66 (66) | 174 (170) | 12 | 31 / 73 |

### Bulgular

- **Eski sayılarla oyun çok kolaydı:** 1.500 ₺ başlangıç sermayesi tek başına 3. masa + CCTV'ye yetiyordu; her senaryo, kötü oyun bile, CCTV'yi 4. gün alıyordu ve kimse sıkışmıyordu. Ana düzeltme başlangıç sermayesi (300).
- **5 kişilik ekip hâlâ rahat:** 5 oyuncuda müşteri iki kat, üstüne içki, bahşiş, bakılan masa ve kasa bonusları geliyor; 4. gün sonu ~5.000 ₺ temiz. Kötü 5 kişilik ekip de CCTV'yi alıyor (ama iyi ekibin yarısı kadar parayla). Geliştirme fiyatları oyuncu sayısıyla ölçeklenmediği sürece büyük ekipte para baskısı düşük kalır; bkz. [07-acik-sorular.md](07-acik-sorular.md).
- **Tek oyuncu çamaşırhaneci olmalı:** tek oyunculu barmen beş işi birden yapmaya çalışınca tezgah tıkanıyor, müşteri kaçıyor (orta oyunda 4. gün CCTV %0). Çamaşırhaneci olarak iyi oyunda CCTV %92.
- **Rüşvet ve baskın demo içinde neredeyse hiç olmuyor:** en kötü senaryoda (5 kişi, kötü, kavga) bile şüphe 5. gün ~50, tepe ~160 tek tük; rüşvet dönemi ≤ %1. Rüşvet sayıları ([#19](https://github.com/Metaton0/mr-washee-washee/issues/19)) değiştirilmedi.
- **3. masa demo içinde nadiren gerekiyor:** 8 koltuk yalnızca 5 kişilik ekipte, o da günlerin ~%25'inde doluyor (simülasyonda 3. masa yalnızca koltuklar dolunca alınıyor).
- **Oyunda eksik bulunanlar:** 2. günün senaryolu hilecisi için `Day2` gün tanımı repoda yok (`cheater_arrives` hiçbir günde planlanmamış; Ferhat'ın yerelindeki 2. ve 3. gün tanımlarıyla gelecek). Tanımlı ama yayınlanmayan üç şüphe olayı (normal çamaşır müşterisi −0,5, şifresiz biri gazinoya +3, polis yakınında aklama +5) artık Suspicion'daki `IncidentWatch` ile bağlı.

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

> **Öneri (#191): daha kalabalık dükkan.** Müşteri akışı 1-4 kişide yükseldi (eskiden 0,6 / 0,75 / 0,85 / 0,95). Çamaşır müşterisi 1-5. gün 14 / 16 / 16 / 18 / 18 (eskiden 10 / 12 / 12 / 14 / 14; `CustomerArrivalConfig`); eski müşteri ve ısrarcı sayısı aynı. Tek kişi 1. günde ~12 yerine ~18 müşteri görür. Gelir aynı kalsın diye yıkatma ücreti 20 ₺ yerine 12 ₺. Simülasyonun bütün denge hedefleri tutuyor (100 koşu). Yukarıdaki sonuç tabloları bu değişiklikten önceye aittir.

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
| Depo dolabı tamiri | 60 ₺ | `BreakablePropDefinition` |

### Sipariş ve hırsız (`OrdersConfig`)

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Teslimat süresi | 120-240 sn | `deliveryMinSeconds`, `deliveryMaxSeconds` |
| Paket alınmazsa hırsız bekleme | 45 sn | `unattendedSeconds` |
| Hırsız gelme olasılığı (bekleme dolunca) | %40 | `thiefChance` |
| Sigorta | fiyatın %15'i | `insuranceRatio` |
| Hırsızı dövmek | +2 şüphe (sokak olayı, mevcut) | `SuspicionConfig` |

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
