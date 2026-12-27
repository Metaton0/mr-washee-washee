# Balance

Demo dengesi için simülasyon aracı. Oyunun parçası değil (yalnızca Editor/test); hiçbir sisteme bağımlı değil. Assembly: `MrWashee.Balance` (düz C#, `noEngineReferences`). Hedefler ve son sonuç tablosu: [docs/10](../../../../docs/10-denge.md#simülasyon).

## Ne yapar

`DemoSimulator` demonun 5 gününü host kurallarıyla saniye saniye oynatır: müşteri varışları, tezgah, makineler (bozulma, tamir), aklama (eşik, polis yakını), masalar (gelir, bakılan masa bonusu), içki ve bahşiş, kasa komisyonu, hileciler (yakalama, gün sonu cezası), çete (öde / dövüş), sivil polis (şüpheye göre sayı), sepet, gün sonu hesabı, geliştirmeler (3. masa, CCTV), rüşvet ve baskın (#19 kuralı). Gerçek sistemleri çalıştırmaz; aynı sayılarla aynı kuralları taklit eder. Para tahmini değil, **aralık** gösterir.

Girdi:

- `BalanceParams`: oyun sayıları. Testte gerçek config asset'lerinden okunur (`Tests/BalanceParamsLoader`, alan adıyla `SerializedObject`). Burada sayı yazılmaz.
- `SimScenario`: oyuncu sayısı (1-5, roller docs/02 sırasıyla dolar; tek oyuncunun rolü seçilir), `PlayStyle` (iyi / orta / kötü), çeteye öde ya da dövüş.
- `PlayStyle`: oyuncu davranışı varsayımları (tezgah hızı, polisi tanıma, yakalama oranı, aklama disiplini, kavga kazanma…). Oyun sayısı değil; profiller docs/10'da açıklı.

Çıktı: `RunResult` (gün gün kasa, şüphe, gelir/gider kalemleri), `BalanceReport.Summarize` (çok tohumlu özet: baskın oranı, 4. gün CCTV alınabilirliği, gün sonu kasası), `BalanceReport.ToMarkdown` (docs/10 tablosu).

## Testler

`Tests/DemoBalanceTests` (EditMode) docs/10'daki hedefleri kontrol eder: iyi ekip 4. gün sonu CCTV alabilir, hiçbir tarz demo içinde baskın yemez (≤%5), kötü ekip iyi ekibin belirgin gerisinde kalır, küçük kötü ekip CCTV'yi çoğu zaman 4. gün alamaz. Bir config sayısı değişip hedef bozulursa kırmızı olur. `PrintReport` (Explicit) tabloyu Console'a yazar.

## Unity'siz çalıştırma

`tools/balance-sim/` aynı kaynak dosyaları dotnet ile derleyip asset'leri doğrudan okur (bulutta Unity yokken denge denemek için):

```
dotnet run --project tools/balance-sim -- 200            # tablo
dotnet run --project tools/balance-sim -- 100 check      # test hedefleri
dotnet run --project tools/balance-sim -- 150 pct CctvPrice=1200   # bir sayıyı geçici değiştirip dene
```

## Bilinen sınırlar

- Müşteri oynayan birinin yanına oturur, tek kalan 10 sn'de bir başka masaya geçer ya da barda bekler sayılır; yürüme ve 12 sn'lik bekleme yok.
- Oyuncu davranışı kaba bir modeldir (dikkat payı, olasılıklar). Sonuçlar oyun testiyle doğrulanmalı.
- Barmenin boş rollere vekilliği: dikkat boş rol sayısına bölünür ve ×`StandInSlowdown` yavaşlar (varsayım).
- "Polis 4 m içinde" oyunda da simülasyonda da "polis çamaşırhanede" diye sayılır (Suspicion `IncidentWatch`).
