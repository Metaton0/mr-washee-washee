# 16 · Bağlantı kopması ve kayıt dağıtımı

> **Durum:** Host düşerse ne olacağı **karar** (Ferhat, 2026-12-13): oturum biter, kayıt her oyuncuda. Ayrıntılar (oyuncu düşmesi, zamanlama) **öneri**.

Steam P2P'de oyunu host taşır (bkz. [09-ag.md](09-ag.md)). Host çıkarsa oyun durumu da gider.

## Host düşerse (karar)

1. Oturum biter. Diğer oyunculara "Host bağlantısı koptu" ekranı çıkar, ana menüye dönülür.
2. Oyun **her günün başında** otomatik kaydedilir. Host düşerse o günün başına dönülür; gün içindeki ilerleme kaybolur.
3. Host her otomatik kaydı **tüm oyunculara da gönderir.** Böylece kayıt herkesin bilgisayarında durur.
4. Ekipten **herhangi biri** o kaydı yükleyip host olabilir; diğerleri ona katılır. Orijinal host'u beklemek gerekmez.

**Gerçek host göçü yok.** Oyun kesilmeden başka oyuncunun host olması FishNet'te hazır değil ve fizikli sahnede (uçan sandalyeler, ragdoll) çok zor. Gerekirse tam sürümden sonra yeniden konuşulur.

## Ayrıntılar (öneri)

### Kayıt zamanı

- Otomatik kayıt: gün başında, oyuncular "günü başlat"a basınca. Gün sonu hesap ekranı onaylanınca da bir kayıt alınır (ertesi günün başlangıcı ile aynı durum).
- Gün ortasında kayıt yok. Gün 10-15 dakika sürdüğü için kayıp en fazla bir gün.

### Kayıt dağıtımı

- Kayıt küçük bir JSON (bkz. [08-teknik-mimari.md](08-teknik-mimari.md#kayıt-öneri)); host onu güvenilir kanaldan istemcilere yollar.
- Her kayıtta bir **oturum kimliği** (`runId`), gün numarası ve zaman damgası olur. Aynı `runId`'li kayıtlardan en yenisi geçerlidir. Menüde "Devam et" listesi `runId`'ye göre gruplanır.
- İstemcinin elindeki kayıt host'unkiyle aynıdır; istemci kaydı değiştirmez, yalnızca saklar.
- Yeni host kaydı yüklediğinde roller boş başlar, oyuncular lobide rol seçer.

### Bir oyuncu (host değil) düşerse

- Oyun devam eder. O oyuncunun rolü boş kalır; [02-roller.md](02-roller.md#5ten-az-oyuncu)'deki "boş rol" kuralı geçerli olur.
- Oyuncu Steam'den tekrar katılabilir, eski rolü boşsa ona döner.
- Düşen oyuncunun elindeki eşya (ör. para çantası) yere düşer.

### Baskın (oyun kaybı) ile ilişkisi

Baskın sonrası kaydın ne olacağı hâlâ açık soru ([07-acik-sorular.md](07-acik-sorular.md)). Bağlantı kopması baskın sayılmaz; kayıt silinmez.

## Ajanlar için kurallar

- Bağlantı ve oturum işleri `Networking` sisteminde, kayıt okuma/yazma `Save` sisteminde. `Save` ağ kodunu bilmez; `Networking` kaydı bir bayt dizisi olarak taşır.
- Kayda yalnızca host yazar. İstemci kayıt dosyasını yalnızca saklar.
- Kayıt formatı `saveVersion` taşır; format değişirse eski sürümden yükseltme kodu da yazılır (demo kayıtları tam sürüme taşınacak).
