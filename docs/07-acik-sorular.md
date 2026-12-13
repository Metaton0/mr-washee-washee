# 07 · Açık sorular

Henüz karar verilmemiş konular. Bir karar alındığında ilgili dokümana taşınır ve buradan silinir.

## Oyun tasarımı

- 5'ten az oyuncuyla roller nasıl dağılır? Barmen boş rolü doldurabiliyor; peki 1-3 oyuncuda ne olur, boş roller NPC'ye mi geçer?
- Tek oyunculu mod olacak mı?
- 6. günden sonraki günler ve olaylar (demo sonrası).
- 3. gün çeteye ödeme yapıldıysa (kavga olmadıysa) 4. gün polis yine gelir mi?
- Öde / kavga et seçiminin sonraki günlerde tam olarak neyi dallandırdığı.
- Şüphe barını başka neler artırır, neler düşürür? (Kavga ve aşırı aklama dışında.)
- Rüşvetin artış hızı ve "ödeyemezsen baskın" eşiği.
- Başlangıç sermayesi, masa gelirleri, ceza miktarları gibi sayılar.
- Geliştirme ağacının tamamı (CCTV dışındaki geliştirmeler ve sırası).
- Tek seferde ne kadar para yıkamak şüpheyi artırır?
- NPC çalışan işe alma ne zaman açılır, maliyeti nedir?
- Yaşlı adamın gizli hikayesi.
- Kaybetme durumu (baskın) sonrasında ne olur: kayıt silinir mi, geri dönülebilir mi?

## Teknik

Teknik öneriler: [08-teknik-mimari.md](08-teknik-mimari.md), [09-ag.md](09-ag.md).

**Karar verildi:** 1-5 oyuncu, internet üzerinden P2P (Steam). Bkz. [01-vizyon.md](01-vizyon.md).

- ~~Oyun motoru~~ → **Unity** (karar verildi; ekip Unity MCP ile AI ajanlarıyla geliştirecek)
- ~~Kamera~~ → **birinci şahıs 3D** (karar).
- Görsel stil → **tartışmaya açık** (3 aday + asset hattı önerisi). Bkz. [12-gorsel-ve-assetler.md](12-gorsel-ve-assetler.md)
- Ağ kütüphanesi → şimdilik **NGO**, tartışmaya açık (FishNet alternatif). Bkz. [09-ag.md](09-ag.md)
- NGO için hangi Steam transport'u kullanılacak? (#4 görevinde seçilecek)
- Hedef platform(lar) (Steam dışında)
- Kayıt sistemi ve demo → tam sürüm kayıt taşıma (öneri: [08-teknik-mimari.md](08-teknik-mimari.md#kayıt-öneri))
- Yayıncı entegrasyonları (ör. izleyici etkileşimi) olacak mı?
