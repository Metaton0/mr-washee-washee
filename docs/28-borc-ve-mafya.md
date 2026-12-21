# 28 · Borç, büyük mafya ve gerilim eğrisi

> **Öneri:** Bu dosyanın tamamı öneridir (Efe'nin Faz 2 kapsamı, [#139](https://github.com/Metaton0/mr-washee-washee/issues/139)). Ferhat onaylamadan karar değildir. Sayılar [10](10-denge.md#faz-2-öneri-sayıları)'da.

## Sorun

Mekan yönetimi oyunları bir süre sonra "sadece iş yapmaya" döner. Bugün:

- Rüşvet ve baskın demo içinde neredeyse hiç olmuyor ([10](10-denge.md#bulgular)).
- 5 kişilik ekipte para baskısı düşük ([07](07-acik-sorular.md)).
- Kaybetme durumu tek: baskın. Sonrasında ne olduğu açık soru ([07](07-acik-sorular.md)).

## Büyük mafya ve vade

- Mekanın asıl sahibi (yaşlı adamın da borçlu olduğu) **büyük mafya**dır. Mekan ona borçludur.
- **Vade:** her **5 günde bir**, gün sonunda bir miktar **temiz** para ödenir. Temiz para şartı aklamayı daha da önemli kılar.
- Vade tutarı ve kalan gün hesap defterinde her gün görünür ("Vadeye 2 gün: 3.000 ₺").

### Çete ile farkı

|             | Çete                                    | Mafya                                          |
| ----------- | --------------------------------------- | ---------------------------------------------- |
| Sıklık      | Günlük küçük haraç (3. günden itibaren) | Her 5 günde büyük vade                         |
| Para        | Önce kirli, yetmezse temiz              | Yalnızca temiz                                 |
| Karşı koyma | Kavga edilebilir                        | Kavga edilemez (gelenler silahlı, sahne olayı) |
| Kaybetme    | Fazladan para alır                      | Ceza, ikinci kez oyun biter                    |

### Ödeyemezsen

1. **İlk kez:** Ödenen kadarı alınır, kalan bir sonraki vadeye **iki katıyla** eklenir. Ayrıca bir yaptırım (seed'le biri):
   - Mekanın bir odası **kilitlenir** (5 gün; o odadaki masalar çalışmaz), ya da
   - Bir çamaşır makinesine **el konur** (5 gün).
2. **İkinci kez:** Oyun biter ("Mekan mafyaya geçti"). Kaybetme ekranı (baskınla aynı akış).

### Oyuncu sayısına göre

Vade tutarı `PlayerScalingConfig`'teki "Haraç, rüşvet tabanı" çarpanıyla ölçeklenir ([10](10-denge.md#oyuncu-sayısına-göre-ölçek)). Bu, [07](07-acik-sorular.md)'deki "5 kişide para baskısı düşük" sorusuna önerilen cevaptır: geliştirme fiyatları sabit kalır, büyük ekip daha büyük vade öder.

## Gerilim eğrisi

> **Öneri** (Efe'nin notu: "Gün geçtikçe baskı artmalı: polis daha sık gelmeli, haraç büyümeli, hileciler akıllanmalı").

Demo sonrası her gün (6+) için çarpanlar gün numarasıyla büyür, `DayDefinition` verisinde durur:

| Ölçü                 | 6. gün  | Her 5 günde                            |
| -------------------- | ------- | -------------------------------------- |
| Sivil polis sıklığı  | ×1,0    | +%15                                   |
| Çete haracı          | 800 ₺   | +%20                                   |
| Hileci sıklığı       | ×1,0    | +%10                                   |
| Hileci "akıllanması" | —       | İşaret süresi −%10 (daha kısa görünür) |
| Mafya vadesi         | 3.000 ₺ | ×1,5                                   |

## Kaybetme durumları ve sonrası

[07](07-acik-sorular.md)'deki "baskından sonra ne olur?" sorusuna öneri:

| Durum                                 | Ne olur                                                                                                                                                              |
| ------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Baskın** (rüşvet ödenemedi, onaylı) | Oyun biter. Kayıt silinmez: **son 3 günün kayıtları** ([19](19-kayit.md#dosya-yeri)) "Geri dön" olarak açılabilir. Böylece ekip bir gün öncesine dönüp farklı oynar. |
| **Mafya** (ikinci vade ödenemedi)     | Oyun biter, aynı "Geri dön" kuralı.                                                                                                                                  |
| **Biri tutuklanır**                   | Kaybetme değil: şüphe 100'deyken polis içerideyse ve gazinodaysa, rastgele bir oyuncu 1 gün "nezarette" kalır (izleyici modu). Ertesi gün döner.                     |

## Demo

- 1-5. gün **kota yok**. Demo akışı ([05](05-demo-gunler.md)) değişmez.
- **Seçenek (dramatik final):** 5. gün sonunda mafyanın adamları ilk kez gelir, ilk vadeyi **haber verir** (ödeme 10. gün). Demo bu sahneyle ve "Tam sürümde devam" ekranıyla biter. Efe'nin notu: "Demo bile olsa 5. gün dramatik bitmeli; insanlar bunun klibini paylaşır." Ödeme istenmez, demo kaybedilemez.

## Sistemler

| İş                            | Sistem                       |
| ----------------------------- | ---------------------------- |
| Vade, borç, yaptırım, kayıt   | `Economy` (mafya hesabı)     |
| Vade günü, gerilim çarpanları | `DayCycle` (`DayDefinition`) |
| Oyun sonu, "Geri dön"         | `Session` + `Save` + `UI`    |
| Polis sıklığı çarpanı         | `Suspicion`                  |

> **Öneri (uygulanan hali, #144 / PR #151):** Vade mantığı `Economy/Debt/MafiaDebt` (host, `DayEnded`), sayılar `DebtConfig`. 5. gün sonu yalnızca haber; vade günü ödeme temiz paradan, kirli para sayılmaz. Eksik ödemede kasada olan kadarı alınır, kalan ×2 sonraki vadeye eklenir. Yaptırım türü seed'le eşit olasılıklı seçilir. İkinci ödenemeyen vade "Mekan mafyaya geçti" bildirimiyle biter, ana menüye döner (baskın ekranı gibi). Hesap defterinde "Mafya vadesine N gün: X ₺" satırı. Kayıt `state.debt`, saveVersion 3. Henüz yapılmadı: yaptırımın Tables/Machines'teki etkisi (olaylar yayınlanıyor), gerilim eğrisi çarpanları (DayCycle, Suspicion) ve "Geri dön".
