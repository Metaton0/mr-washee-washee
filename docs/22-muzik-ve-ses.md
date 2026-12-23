# 22 · Müzik ve ses atmosferi

> **Durum:** Kaynak kararı (Ferhat, 2026-12-13): **demoya kadar CC0 / telifsiz müzik, tam sürümde bir müzisyen bize özel çalar.** Atmosfer yönü öneri (Claude); görsel stil gibi tartışmaya açık.

Asset kaynakları ve lisans kuralları: [12-gorsel-ve-assetler.md](12-gorsel-ve-assetler.md#ses-ve-müzik). Her ses dosyası [ASSETS.md](../ASSETS.md)'ye yazılır.

## Kurallar (karar)

- **Yayıncı güvenli:** Oyundaki hiçbir müzik Twitch/YouTube'da telif uyarısı almamalı. Bu yüzden:
  - Eski gazino şarkılarının kayıtları kullanılmaz (telifli).
  - **Content ID'ye kayıtlı olabilecek kütüphaneler kullanılmaz** (ör. Pixabay müzikleri, "royalty-free" YouTube kanalları). Yalnızca **CC0** (Freesound CC0 filtresi, OpenGameArt CC0) ya da bize özel kayıt.
  - Anonim türküler ve eski halk ezgileri **beste olarak** serbesttir; ama kaydı ya bizim olmalı ya CC0. Müzisyen bunları bizim için yeniden çalabilir.
- Müzisyenle anlaşmada kayıtların **oyunda, fragmanda ve yayında serbest kullanımı** yazılı olur. Ücret konuşulmadan söz verilmez (Ferhat'a sor).
- Demo müziği **geçici** sayılır: dosya adları `Music_Temp_*`, ASSETS.md'de "geçici" işaretli.

## Atmosfer yönü (öneri)

İki dünya, iki ses: **ön taraf sessiz ve sıkıcı, arka taraf canlı.** Perdeyi aralamak oyunun "sır" anı; ses bunu taşır.

| Yer | Ses |
|---|---|
| Çamaşırhane | Makine uğultusu, su, kapı zili, tezgahta küçük bir **radyo** (hafif, cızırtılı, haber/eski hafif müzik). Gece sokak sesi. |
| Perde | Arkadaki müzik perdenin önünde **boğuk** (low-pass), perde açılınca birden net. |
| Gazino | Canlı fasıl havası: **ud, kanun, darbuka, klarnet**, hafif arabesk. Kalabalık uğultusu, zar, kart, kadeh, kahkaha. |
| Kavga | Müzik durmaz; çalgıcı (ya da plak) bir an aksar, sonra devam eder. Komik ton. |
| Polis içerideyken | Gazino müziği kısılır (oyuncular bunu duyarak da anlar). |

- **Müzik dünyada çalar (diegetic):** gazinodaki pikap/plak ya da ileride sahnedeki çalgıcılardan 3D ses olarak gelir. Arka plan "film müziği" yok; yalnızca ana menüde.
- Geliştirmeler sesi de büyütür: ilk gün tek bir pikap, büyüdükçe daha dolu bir orkestra (tam sürüm fikri).

> **Öneri (#166):** Karakterler gerçek sözle değil **uydurma heceyle** konuşur; anlam balondaki yazıdadır (TR + EN aynı sesi kullanır). Her karakterin perdesi kendine özgüdür, soru sonda yükselir. Sesli sohbetle karışmasın diye kısa ve yakında duyulur.
>
> Demo efektleri dış kaynaktan değil, `sfx_build.py` ile **sıfırdan üretilir**; istenen ses beğenilmezse CC0 bir kayıtla tek tek değiştirilebilir (`SfxBank`).

## Teknik

- Unity **AudioMixer**, gruplar: `Music`, `Sfx`, `Ambience`, `Voice`, `Ui`. Ayarlardaki ses sürgüleri bu gruplara bağlı.
- Sesli sohbet konuşurken müzik hafifçe kısılır (ducking), ayarlardan kapatılabilir.
- Perde boğukluğu: perdeye bağlı bir low-pass, kapı/perde açıklığına göre.
- Kaynak dosya `.wav`, Unity içinde sıkıştırılır. Müzik "Streaming", kısa efektler "Decompress On Load".
- Ses işleri `Audio` klasörü altında (`Assets/_Project/Audio/<Music|Sfx|Ambience>/`); mixer `Assets/_Project/Audio/MrWasheeMixer.mixer`.

## Açık

- Müzisyen kim olacak, ne zaman? (Ferhat)
- Polis içerideyken müziği kısmak bir **mekanik** olsun mu (oyuncu pikabı kısarsa şüphe azalır)? → [07-acik-sorular.md](07-acik-sorular.md)
