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

| #   | Stil                                               | Kısa tarif                                                                                                                                                                                                                                          | Pinterest arama terimleri                                                                    |
| --- | -------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------- |
| 1   | **Retro lo-fi low-poly** (Claude'un önerisi)       | Low-poly modeller, düşük çözünürlüklü doku, hafif grain/pikselleşme, 90'lar Türkiye gazinosu paleti. Farklı kaynaklardan gelen asset'ler tek post-process ile birleşir.                                                                             | "PSX aesthetic interior", "lofi low poly 3d", "90s turkish gazino", "retro laundromat night" |
| 2   | **Temiz stilize low-poly**                         | Düz renkli, keskin, parlak low-poly. Hazır paketlerle en hızlı yol; "asset flip" gibi görünme riski var.                                                                                                                                            | "low poly stylized interior", "flat shaded 3d room"                                          |
| 3   | **Stilize el boyaması**                            | Elle boyanmış dokular, karikatür oranlar. En karakterli, ama doku çizecek biri lazım, en yavaş yol.                                                                                                                                                 | "stylized hand painted 3d environment"                                                       |
| 4   | **Cozy pastel stilize** (Efe + Claude, 2026-12-21) | Yumuşak, yuvarlak hatlı stilize modeller; pastel çamaşırhane (krem, nane, pudra, tereyağı sarısı), sıcak gün ışığı, pişirilmiş ışık + AO. Perdenin/dolabın arkası zıt: loş, kırmızı, sıcak gazino. Blender'da prosedürel üretilir (AI üretimi yok). | "cozy pastel laundromat", "stylized cozy interior 3d", "pastel retro diner interior"         |

> **Öneri (Efe + Claude, 2026-12-21):** Ana stil olarak **4. aday (Cozy pastel stilize)**. Ferhat onaylayana kadar karar değildir; onaya kadar asıl oyun greybox kalır, stil işi draft PR'da bekler ([29](29-faz2-issue-taslaklari.md), F aşaması).
>
> - **Neden:** Çamaşırhane paravanını sevimli ve "zararsız" gösterir; gazinoya geçiş (aydınlık pastel → loş kırmızı) oyunun ana fikrini görsel olarak anlatır. Yayında okunaklı, low-poly'den zengin ama AAA değil, küçük ekip ve ajanlarla üretilebilir.
> - **Deneme:** yerel deneme branch'i `deneme/stil-karsilastirma`, `Assets/_StyleTest/` (Cozy sahnesi: Blender'da kurulan, Unity'de lightmap ile pişirilen çamaşırhane köşesi, birinci şahıs gezilebilir). Repoya girmedi; F aşamasında prefab'lara bölünerek girer.
> - **Gazete / siyah kontur dili yalnızca gün sonu ödül ekranında** ([27](27-gun-sonu-odul-ekrani.md)); 3D dünyada outline yok.

### Cozy denemesinde bilinen sorunlar

F aşamasında Game kamerasında (birinci şahıs FOV) tek tek kontrol edilir; gerçekten olanlar düzeltilir, olmayanlar tablodan çıkarılır.

| #   | Sorun                                                                                                                                   | Çözüm yolu                                                                                                                     |
| --- | --------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| 1   | Bütün oda tek FBX + pişirilmiş ışık: makine, masa, sepet, kutu, kova ayrı prefab değil; hareket edince/kırılınca gölgesi yerinde kalır. | Sabit mimari (duvar, zemin, tavan, pencere) pişirilir; etkileşimli her obje ayrı prefab, ışığı light probe'dan alır.           |
| 2   | Kırılabilirlerin önceden parçalanmış varyantı yok ([13](13-kavga-fizik.md#kırılabilir-eşyalar)).                                        | Blender'da cell-fracture ile `*_Broken` prefab.                                                                                |
| 3   | `.exr` lightmap'ler Git LFS'te yer kaplar; oda eklenince yeniden pişirme gerekir.                                                       | Lightmap çözünürlüğü düşük, odalara göre ayrı; oda eklenince kurulum scripti yeniden pişirir.                                  |
| 4   | Perde bordosu pastel paletten kopuk, doku bulanık, kıvrım düşük poligon, kameraya yakınken kesiliyor.                                   | Perde depo dolabına dönüşüyor ([26](26-mekan-ve-siparis.md#2-depo-ve-gizli-geçit)); kalırsa palet içi renk ve daha sık kıvrım. |
| 5   | Çarşaf/çamaşırın "gerçekçi" gürültülü dokusu stilize ortama uymuyor.                                                                    | Düz palet rengi + hafif çizgi deseni.                                                                                          |
| 6   | Pencere dışı beyaz patlıyor (çevre/gökyüzü yok), pervazda ışık sızıntısı.                                                               | Pencere dışına basit sokak/gökyüzü kartı, pervaz kalınlığı.                                                                    |
| 7   | Makine kapı halkası düşük segmentli.                                                                                                    | Segment sayısı ↑ (32+).                                                                                                        |
| 8   | Paspas/kova yere gömülü ya da pervazla kesişiyor.                                                                                       | Yerleşim düzeltmesi, prefab pivotu zeminde.                                                                                    |
| 9   | Tezgah üstünde havada ince siyah çizgi (anten/kablo).                                                                                   | Radyo antenini kısalt/kaldır.                                                                                                  |
| 10  | Duvar/zemin dokusu tekrar ediyor, lekeli.                                                                                               | Tekrarı kıran ikinci doku katmanı, leke yoğunluğu ↓.                                                                           |
| 11  | Tek kedi, tek poz.                                                                                                                      | Mekan maskotu kedi: dinamik, gezer, eşya düşürebilir (F).                                                                      |
| 12  | Yalnızca Scene görünümünde ve sabit kamerada denendi.                                                                                   | Game kamerasında, birinci şahıs FOV'unda kontrol.                                                                              |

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
