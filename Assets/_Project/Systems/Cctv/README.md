# Cctv

CCTV monitörü: hile tespitçisi masaları kameradan izler, hileciyi işaretler. Assembly: `MrWashee.Cctv`. Tasarım: [docs/11 "CCTV"](../../../../docs/11-npc.md#cctv), [docs/21 "CCTV monitörü"](../../../../docs/21-kontroller-ve-arayuz.md#cctv-monitörü). Geliştirme olarak alınır (Upgrades, `cctv`).

> **Durum (#23):** Monitör, 3 kamera, işaretleme, ağ ve Unity kurulum scripti var.

## Nasıl çalışır

- CCTV alınınca (`IUpgradeState.Owns("cctv")`) monitörün ekranı yeşil yanar.
- Hile tespitçisi (rol boşsa herkes) monitöre **E** ile oturur; o oyuncunun ekranı kameraya geçer. Bir seferde bir kişi.
- **1 / 2 / 3** ya da **A / D**: kamera. **Sol tık**: tıklanan kişiyi işaretle. **E / Esc**: kalk. Esc aynı karede oturumdan çıkarmaz. Beden yerinde kalır.
- Host, açık kameranın gördüğü işaretleri tarar (`CheatingController.ScanCamera`). İşaret son **6 sn** içinde kameradan görüldüyse işaretleme tutar: kişi **20 sn** başının üstünde parlar ve o sürede **masadaki herhangi bir oyuncu** E ile yakalayabilir (Tables, `TableCheating.TryMark`). Masuma ya da görülmemiş işarete bir şey olmaz.
- Oturan oyuncu oyundan çıkarsa monitör boşalır. Elektrik kesikken (docs/30, öneri) ekran kapalıdır, oturan kalkar.

> **Öneri:** Kameranın işareti görme mesafesi 9 m, yarı açısı 35° (docs/11'de yok). `CctvConfig`'te.
> **Öneri:** Kamerada bulanık görüntü ve masa altı telefonun daha net görünmesi (docs/11) görsel stil seçilince.
> **Öneri:** Monitör arka odada sağ duvar dibinde (docs/21 "arka ofis" diyor, mekanda ofis yok). Kameralar: masa 1-2, masa 3, çamaşırhane tezgahı (kapı).

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `CctvDesk.cs` | Monitör başı (düz C#, host): kim oturuyor, hangi kamera, izin. |
| `Data/CctvConfig.cs` + `.asset` | İşaretleme penceresi (6 sn), işaret süresi (20 sn), kamera görüşü, tarama sıklığı. |
| `Runtime/CctvMonitor.cs` | Etkileşim (`IInteractable`), oturan/kamera `SyncVar`, girdi, `ServerRpc`'ler, host taraması. |
| `Runtime/CctvScreenView.cs` | Monitördeyken ekran yazıları (kamera adı, tuşlar, sonuç). |
| `Editor/CctvSetup.cs` | Unity kurulumu (aşağıda). |
| `Tests/` | EditMode: oturma, izin, kamera seçimi. İşaretleme kuralının testleri `Tables/Tests/CctvMarkTests`. |

## Unity'de kurulum

Önce `MrWashee/Kurulum/Upgrades`, sonra `MrWashee/Kurulum/Cctv`. Kapalıyken:

```
Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Cctv.Editor.CctvSetup.Run -quit
```

`Venue`'ye `Cctv_Monitor`, `Cctv_Cameras` (3 kamera, kapalı) ve `Cctv_Screen` kurar; her çalıştırmada baştan kurar.

## Metinler

`UI` tablosu: `cctv.prompt.sit`, `cctv.hint`, `cctv.camera`, `cctv.camera_label`, `cctv.camera.*`, `cctv.status.*`.
