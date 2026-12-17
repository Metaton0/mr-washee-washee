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
| Başlangıç sermayesi | 1.500 ₺ temiz | `startingCleanMoney` |
| Çamaşır yıkatma ücreti | 20 ₺ temiz / müşteri | `laundryFee` |
| Masa geliri (oturan müşteri başına) | 5 ₺ kirli / 10 sn (= 30 ₺/dk) | `tableIncomePerSeatPer10s` |
| Masa başında oyuncu bonusu | +%50 (oyuncu masaya 2 m içinde ve masaya bakıyor) | `attendedTableBonus = 0.5` |
| Bir masadaki koltuk | 4 | `TableDefinition.seats` |
| İçki | 15 ₺ kirli / içki | `drinkPrice` |
| Bahşiş | 10-25 ₺ kirli, müşteri çıkarken mutluluk ≥ 70 ise | `tipMin`, `tipMax`, `tipMoodThreshold` |
| Yakalanan hilecinin el konan parası | +50 ₺ kirli | `caughtCheaterBounty` |

### Kesintiler

| Değer | Başlangıç | SO alanı |
|---|---|---|
| Yakalanmayan hileci (gün sonu) | −150 ₺ / hileci | `uncaughtCheaterPenalty` |
| Çete haracı (3. gün) | 600 ₺ | `GangConfig.haracAmount` |
| Kavga kaybedilirse | Haracın %150'si (900 ₺) | `GangConfig.lossMultiplier = 1.5` |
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

Ortalama eski müşteri ≈ 75-100 ₺ kirli bırakır (içkiyle ≈ 130 ₺).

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

### Azaltanlar

| Olay | Şüphe |
|---|---|
| Her gece (gün başında) | −5 |
| Sivil polis normal müşteri gibi ağırlanıp çamaşırı yıkandı | −3 |
| Normal çamaşır müşterisi hizmet aldı | −0,5 (günde en fazla −6) |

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
| Haraç | 600 ₺ |
| Kazanma | Tüm çeteciler sersemletilip dışarı atılır (90 sn içinde) |
| Kaybetme | 90 sn dolar ya da tüm savaşan oyuncular yere düşer → 900 ₺ alıp giderler |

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

## Demo akışı: beklenen para (5 oyuncu, iyi oyun)

Kontrol tablosu: oyun bu aralıkların çok dışına düşerse sayılar gözden geçirilir.

| Gün | Çamaşır müşterisi | Eski müşteri | Beklenen gelir | Büyük gider |
|---|---|---|---|---|
| 1 | 10 | 6 | ~750 ₺ | 3. masa (400) |
| 2 | 12 | 9 (1 hileci) | ~1.100 ₺ | — |
| 3 | 12 | 10 | ~1.250 ₺ | Haraç 600 (ya da kavga) |
| 4 | 14 | 11 | ~1.400 ₺ | Polis ilk ziyaret |
| 5 | 14 | 12 + sepet | ~1.500 ₺ + sepet | CCTV (900, 4. gün sonu) |

Hedef: iyi oynayan ekip 4. gün sonu CCTV'yi alabilsin; dağınık oynayan ekip (yakalanmayan hileci, kaybedilen kavga) zorlansın ama kaybetmesin. Demo içinde baskın yalnızca çok dikkatsiz oyunda olmalı.

## Oyuncu sayısına göre ölçek

**Karar (Ferhat, 2026-12-13):** 5'ten az oyuncuda boş roller **doldurulmaz** (NPC yok). Oyun kolaylaşır ve az kişiyle devam eder.

**Öneri: nasıl kolaylaşır** (`PlayerScalingConfig`):

| Oyuncu | Müşteri akışı | Hileci / polis / ısrarcı sıklığı | Haraç, rüşvet tabanı | Çeteci |
|---|---|---|---|---|
| 5 | ×1,0 | ×1,0 | ×1,0 | 3 |
| 4 | ×0,9 | ×0,8 | ×0,9 | 3 |
| 3 | ×0,8 | ×0,6 | ×0,8 | 2 |
| 2 | ×0,65 | ×0,45 | ×0,65 | 2 |
| 1 | ×0,5 | ×0,3 | ×0,5 | 1 |

Geliştirme fiyatları değişmez (az kişiyle büyüme biraz daha yavaş, ama baskı çok daha az). Senaryolu olaylar (2. gün ilk hileci, 3. gün çete, 4. gün polis, 5. gün sepet) her oyuncu sayısında olur.

**Boş rolün işi ne olur** (öneri; barmenin boş rolü doldurabilmesi onaylı):

| Boş rol | Ne olur |
|---|---|
| Çamaşırhaneci | Kapı kendi işler: şifreli müşteri gazinoya geçer, ısrarcı bir süre sonra gider (+2 şüphe). Sivil polis gazinoya girmez ama çamaşır geliri yarıya düşer (self servis). Makine bozulursa bozuk kalır. |
| Kavgacı | Israrcılar bir süre sonra kendileri gider. Çete kavgasında herkes dövüşebilir ama daha zayıf vurur. |
| Hile tespitçisi | Hileci sıklığı ayrıca ×0,5. Herhangi bir oyuncu hileciyi yakalayabilir. Dekoru herkes yerleştirebilir. |
| Kasiyer | Müşteriler kendi çıkar, kasiyer komisyonu yok. Gün sonunda kalan kirli paranın %70'i kendiliğinden temize geçer (aklama şüphesi yok, %30 kayıp). |
| Barmen | İçki ve bahşiş yok. Başka etkisi yok. |

Barmen varsa ve bir rol boşsa, barmen o rolün eylemlerini yapabilir (daha yavaş: tamir, yakalama, aklama süreleri ×1,5).
