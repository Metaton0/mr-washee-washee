# 07 · Açık sorular

Henüz karar verilmemiş konular. Bir karar alındığında ilgili dokümana taşınır ve buradan silinir.

## Oyun tasarımı

- Tek oyunculu mod olacak mı? (Ölçek tablosu 1 oyuncuyu da kapsıyor: [10-denge.md](10-denge.md#oyuncu-sayısına-göre-ölçek).)
- 6. günden sonraki günler ve olaylar (demo sonrası).
- Öde / kavga et seçiminin sonraki günlerde tam olarak neyi dallandırdığı.
- Geliştirme ağacının demo sonrası kısmı.
- NPC çalışan işe alma ne zaman açılır, maliyeti nedir?
- Yaşlı adamın gizli hikayesi.
- Kaybetme durumu (baskın) sonrasında ne olur: kayıt silinir mi, geri dönülebilir mi?
- Gün sonu tamir bedeli kirli mi temiz mi paradan düşer? (Öneri: haraç gibi önce kirli, yetmezse temiz; Economy `RepairPayment` böyle yapıyor. Bkz. [13-kavga-fizik.md](13-kavga-fizik.md).)
- ~~Dövüş sistemi~~ → referans videoya göre tasarlandı. Bkz. [13-kavga-fizik.md](13-kavga-fizik.md)
- 5 kişilik ekipte para baskısı düşük: simülasyonda kötü oynayan 5 kişilik ekip bile CCTV'yi 4. gün alabiliyor ([10-denge.md](10-denge.md#bulgular)). Geliştirme fiyatları (ya da haraç) oyuncu sayısıyla ölçeklensin mi? (Şu an fiyatlar sabit, öneri.)
- Tek oyuncuya hangi rol önerilsin? Simülasyonda tek başına barmen çok zorlanıyor, çamaşırhaneci rahat bitiriyor ([10-denge.md](10-denge.md#bulgular)).
- Görsel stil ve asset üretim yolu: tartışmaya açık (müzik kaynağı karar: [22-muzik-ve-ses.md](22-muzik-ve-ses.md)). Adaylar ve öneri: [12-gorsel-ve-assetler.md](12-gorsel-ve-assetler.md).

**Öneri olarak cevaplandı, Ferhat'ın onayı bekleniyor:** sayılar ve denge, şüphe artıran/azaltan etkenler, rüşvet artışı, aklama eşiği, demo geliştirmeleri → [10-denge.md](10-denge.md); müşteri tipleri, polis işaretleri, hile yöntemleri, sepet ve çete davranışı → [11-npc.md](11-npc.md).

**Karar verildi (Ferhat, 2026-12-13):** Geliştirmeler yalnızca temiz parayla; çeteye ödense de 4. gün polis gelir (mahalle dedikodusu); CCTV 4. gün sonu satışa çıkar. Bkz. [10-denge.md](10-denge.md), [11-npc.md](11-npc.md#sivil-polis).

**Karar verildi:** 5'ten az oyuncuda boş roller doldurulmaz, oyun kolaylaşır (Ferhat, 2026-12-13). Bkz. [02-roller.md](02-roller.md#5ten-az-oyuncu).

## Teknik

Teknik öneriler: [08-teknik-mimari.md](08-teknik-mimari.md), [09-ag.md](09-ag.md).

**Karar verildi:** 1-5 oyuncu, internet üzerinden P2P (Steam). Bkz. [01-vizyon.md](01-vizyon.md).

- ~~Oyun motoru~~ → **Unity** (karar verildi; ekip Unity MCP ile AI ajanlarıyla geliştirecek)
- ~~Kamera~~ → **birinci şahıs 3D** (karar).
- Görsel stil → **tartışmaya açık** (3 aday + asset hattı önerisi). Bkz. [12-gorsel-ve-assetler.md](12-gorsel-ve-assetler.md)
- ~~Ağ kütüphanesi~~ → **FishNet + FishySteamworks** (karar, fizik ağırlıklı oyun). Bkz. [09-ag.md](09-ag.md)
- ~~Oyuncular birbirine vurabilir mi?~~ → **yalnızca itme** (karar). Bkz. [13-kavga-fizik.md](13-kavga-fizik.md#dost-teması)
- Hedef platform(lar) (Steam dışında)
- ~~Kayıt sistemi ve demo → tam sürüm taşıma~~ → **karar**. Bkz. [19-kayit.md](19-kayit.md)
- ~~Dil~~ → **Türkçe + İngilizce, demodan itibaren** (Ferhat, 2026-12-13). Bkz. [20-dil.md](20-dil.md)
- ~~Kontroller ve oyun içi arayüz~~ → **karar**. Bkz. [21-kontroller-ve-arayuz.md](21-kontroller-ve-arayuz.md)
- ~~Demo ne zaman?~~ → **hazır olunca, festivale bağlı değil** (Ferhat, 2026-12-13). Bkz. [23-steam.md](23-steam.md)
- ~~Otomatik test ve build~~ → **GitHub Actions + GameCI**. Bkz. [24-test-ve-build.md](24-test-ve-build.md)
- Steamworks kaydı kimin adına (birey/şirket) ve ne zaman ödenecek? (100 $, Ferhat)
- Müzisyen kim, ne zaman? (Müzik kaynağı karar: önce CC0, sonra müzisyen. Bkz. [22-muzik-ve-ses.md](22-muzik-ve-ses.md))
- Polis içerideyken müziği kısmak bir mekanik olsun mu?
- Yayıncı entegrasyonları (ör. izleyici etkileşimi) olacak mı?
- ~~Unity ile Git düzeni~~ → **karar**. Bkz. [14-git-ve-unity.md](14-git-ve-unity.md)
- ~~Host düşerse~~ → **oturum biter, kayıt herkeste** (karar). Bkz. [16-baglanti-kopmasi.md](16-baglanti-kopmasi.md)
- ~~Sesli sohbet aracı~~ → **MetaVoiceChat** (karar). Bkz. [15-sesli-sohbet.md](15-sesli-sohbet.md)
- NPC'ler oyuncu sesini duysun mu? (ör. polis yanındayken konuşmak şüphe artırır)
