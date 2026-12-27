# 03 · Gün döngüsü ve ekonomi

Oyun günlere bölünür. Her gün kendi olaylarını getirir (demo günleri için bkz. [05-demo-gunler.md](05-demo-gunler.md)).

## Akış

1. **Gün başı:** Oyuncular günü kendileri başlatır.
2. **Gün içi:** Müşteriler gelir; roller kendi işini yapar; o günün olayları yaşanır.
3. **Gün sonu:** Oyuncular **"Günü bitir"** düğmesine basınca gün biter.
4. **Hesap ekranı:** Günün kazancı gösterilir.
5. **Geliştirmeler:** Kazanılan parayla mekan geliştirilir. Sonra yeni gün.

## Ekonomi

Sayılar (sermaye, gelirler, cezalar, fiyatlar): [10-denge.md](10-denge.md).

- Oyun bir **başlangıç sermayesi** ile başlar.
- Gelir kaynakları:
  - **Çamaşırhane** (paravan işten gelen gelir)
  - **Gazino** masaları (otomatik gelir + başında oyuncu varsa bonus)
  - **Bahşişler** (barmenin içki servisiyle mutlu olan müşteriler)
- Gazinodan gelen para **kirli**dir; kasiyer makinelerde yıkayarak temize çevirir (bkz. [04-sistemler.md](04-sistemler.md#para-aklama-yıkama)).
- Gider / kesintiler:
  - **Yakalanmayan hileciler** → para cezası
  - **Haraç** (çeteye ya da polise)
  - Geliştirme harcamaları

## Gün sonu hesap ekranı

Hesap defteri gibi okunur, şu kalemleri gösterir:

- Çamaşırhane geliri
- Gazino geliri
- Aklanan para ayrı bölümde, "Aklama (kirliden temize)"; gelir sayılmaz (oyun testi, Efe 2026-12-27)
- Yakalanmayan hilecilerin cezası
- Ödenen haraç
- Şüphe durumu

## Geliştirmeler

Mekan kademe kademe büyür: dekor, yeni masalar, yeni makineler, yerleşim (layout). İlk büyük geliştirme demo içinde **CCTV**'dir (5. gün). Ayrıntı: [04-sistemler.md](04-sistemler.md#büyüme).

> **Öneri (#191):** Gün sonu geliştirme ekranı ilerlemeyi gösterir: sıradaki hedef (parası yetmeyenlerin en ucuzu) ve dolan çubuğu, mekanın yüzde kaçının yenilendiği. Geliştirmeler, yıkılacak duvarlar ve eşya yenileme tek listededir; önce alınabilenler, en altta kilitliler. Kilitli olan neyi beklediğini, pahalı olan kaç ₺ eksik olduğunu yazar. Para her şeye yetiyorsa hedef, günü gelmemişlerin en ucuzudur. HUD'a para ya da hedef eklenmez.
