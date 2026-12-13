# 12 · Görsel stil ve asset üretimi

Bu dosya oyunun nasıl görüneceğini ve asset'lerin (model, doku, animasyon, UI, ses) nereden geleceğini anlatır.

> **Durum (2026-12-13):** Görsel stil **henüz seçilmedi, tartışmaya açık.** Aşağıdaki asset hattı **Öneri**dir, onaylanmadı. Ajanlar bu dosyadaki hiçbir stili kesin karar gibi uygulamasın.

## Ajanlar için şimdilik kurallar (karar verilene kadar)

- **Greybox ile çalış.** Sistemleri gri kutu, basit primitive ve Unity'nin varsayılan materyalleriyle kur. "Son görsel" üretmeye çalışma.
- Görsel stil, renk paleti, post-process, ışık havası için **kendi kararını verme.** Gerekirse [07-acik-sorular.md](07-acik-sorular.md)'ye soru yaz.
- **Asset satın alma, paralı servis ya da kredi harcama yok.** Önce Ferhat'a sor.
- **AI ile üretilmiş 3D model, doku, müzik oyuna girmez** (konsept/blockout denemesi hariç, o da repoya girmez). Sebep aşağıda.
- Repoya giren **her dış asset** [ASSETS.md](../ASSETS.md) tablosuna kaynağı ve lisansıyla yazılır. Lisansı belli olmayan asset eklenmez.
- Karar bekleyen konular: stil, palet, karakter tasarımı, UI dili. (Müzik kaynağı karar verildi: [22-muzik-ve-ses.md](22-muzik-ve-ses.md). UI yerleşimi: [21-kontroller-ve-arayuz.md](21-kontroller-ve-arayuz.md).)

## Stil adayları (karar bekliyor)

| # | Stil | Kısa tarif | Pinterest arama terimleri |
|---|---|---|---|
| 1 | **Retro lo-fi low-poly** (Claude'un önerisi) | Low-poly modeller, düşük çözünürlüklü doku, hafif grain/pikselleşme, 90'lar Türkiye gazinosu paleti. Farklı kaynaklardan gelen asset'ler tek post-process ile birleşir. | "PSX aesthetic interior", "lofi low poly 3d", "90s turkish gazino", "retro laundromat night" |
| 2 | **Temiz stilize low-poly** | Düz renkli, keskin, parlak low-poly. Hazır paketlerle en hızlı yol; "asset flip" gibi görünme riski var. | "low poly stylized interior", "flat shaded 3d room" |
| 3 | **Stilize el boyaması** | Elle boyanmış dokular, karikatür oranlar. En karakterli, ama doku çizecek biri lazım, en yavaş yol. | "stylized hand painted 3d environment" |

### Referans oyunlar (Ferhat'ın beğendikleri)

Görünüşü için referans; mantığını alırız, birebir kopyalamayız.

- **Scam Line** (Steam 2794590): "basit görseller, güçlü atmosfer"; birinci şahıs, karanlık, pixel graphics etiketli. 1. adaya yakın.
- **Scam With Your Friends** (Steam 4954910): basit, çizgi film gibi 3D, komik karakterler. 2. adaya yakın.

Ortak ders: yayıncı oyunlarında görsel pahalı olmak zorunda değil; fikir, komik ve okunaklı karakterler ve atmosfer yetiyor.

## Asset hattı

> **Öneri:** Aşağıdaki hat üç stil için de aynıdır. Onaylanmadı.

### 3D model

- **Önce hazır, bedava kütüphaneler:**
  - [Kenney](https://kenney.nl/assets) (CC0)
  - [Quaternius](https://quaternius.com) (CC0, model + karakter)
  - [Poly Haven](https://polyhaven.com) (CC0, doku, HDRI, model)
  - [Poly Pizza](https://poly.pizza) (low-poly; **her modelin lisansı ayrı**, CC-BY olanlar için atıf gerekir)
- **Paralı paketler** (ör. Synty POLYGON): yalnızca Ferhat onaylarsa.
- **Bize özel proplar** (çamaşır makinesi, masa, perde, kasa, çamaşır sepeti): **Blender** ile. Ajanlar **Blender MCP** ile basit, kutusal modelleri sıfırdan yapabilir; son rötuşu insan yapar. Blender MCP, Blender içinde sandbox'sız Python çalıştırır: önemli `.blend` dosyalarının kopyasıyla çalış.
- **Doku boyama yerine tek palet dokusu** (renk atlası): modeller UV'yi palet dokusundaki renk karelerine eşler. UV boyama gerekmez, ajan için kolaydır, tüm asset'ler aynı renk ailesinde kalır.

### AI ile 3D üretimi neden yok (şimdilik)

- **Hunyuan3D** (Tencent): RTX 4050 6 GB'de çalışan küçük sürümü var, ama lisansı **AB, İngiltere ve Güney Kore'de geçerli değil**; çıktıların bu bölgeler dışında kullanılması şartı var. Steam'de bu bölgelere satış yapacağımız için riskli.
- **TRELLIS.2** (Microsoft): MIT lisanslı, ama en az 24 GB VRAM istiyor.
- Bulut servisleri (Meshy, Tripo vb.) kredi ister ve her birinin şartları ayrı. Önce Ferhat'a sorulur.

### Animasyon ve kavga

- [Mixamo](https://www.mixamo.com) (Adobe; ücretsiz, oyunlarda telifsiz kullanım serbest; yalnızca insansı karakterler).
- [Quaternius Universal Animation Library](https://quaternius.com) (CC0 kısmı).
- Kavga (yumruk, sersemletme, dışarı atma) **fizik/ragdoll** ile. Ferhat fizik referansı için video gönderecek; karar o zaman. Bkz. [02-roller.md](02-roller.md).

### UI

- **Oyun içinde duran (diegetic) UI:** defter, CCTV monitörü, yazar kasa, kapıdaki şifre kağıdı. Kutu kutu kart arayüzü, sahte parlama/cam efekti yok.
- Fontlar: [Google Fonts](https://fonts.google.com) (OFL lisansı).

### Ses ve müzik

- Efektler: **Sonniss GDC Game Audio Bundle** (her yıl bedava, telifsiz, ticari kullanım serbest) ve [Freesound](https://freesound.org) (**yalnızca CC0** filtresiyle).
- Müzik: gerçek, akustik tını tercih edilir. **Eski gazino şarkıları telifli**, kullanılmaz. **Karar (Ferhat, 2026-12-13):** demoya kadar CC0, tam sürümde bir müzisyen bizim için çalar. Ayrıntı: [22-muzik-ve-ses.md](22-muzik-ve-ses.md).

## Ajan dostu teknik kurallar

> **Öneri.**

- Klasörler: `Assets/_Project/Art/<Kategori>/` (ör. `Props`, `Characters`, `Environment`, `Materials`), `Assets/_Project/Audio/<Sfx|Music>/`, `Assets/_Project/UI/`. Bkz. [08-teknik-mimari.md](08-teknik-mimari.md#klasör-yapısı-öneri).
- Ölçek: **1 Unity birimi = 1 metre.** Pivot modelin altında, ortada. Ön yüz +Z.
- Dosya adı: `PascalCase`, kategori önekiyle (ör. `Prop_WashingMachine`, `Sfx_CoinDrop`).
- Dış format: model `.fbx` ya da `.glb`; ses `.wav` (kaynak), Unity sıkıştırır.
- Büyük dosyalar Git LFS ile (bkz. [08-teknik-mimari.md](08-teknik-mimari.md)).
- Her dış asset için [ASSETS.md](../ASSETS.md)'ye bir satır: dosya/klasör, kaynak linki, lisans, atıf gerekiyor mu.
