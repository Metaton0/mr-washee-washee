# Audio

Ses kanalları (mixer) ve mekanın ses atmosferi. Assembly: `MrWashee.Audio` (`Scripts/`). Tasarım: [docs/22](../../../docs/22-muzik-ve-ses.md), kaynak kuralları: [docs/12](../../../docs/12-gorsel-ve-assetler.md#ses-ve-müzik).

> **Durum (#42):** Mixer, gruplar, ses sürgüsü bağlaması, perde boğukluğu ve prefab'lar hazır. **Ses dosyaları henüz yok:** geçici CC0 müzik ve ortam sesleri indirilip `Music/` ve `Ambience/` altına eklenecek, [ASSETS.md](../../../ASSETS.md)'ye "geçici" işaretiyle yazılacak.

## İçerik

| Dosya                                  | Ne işe yarar                                                                                                                             |
| -------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------- |
| `MrWasheeMixer.mixer`                  | Gruplar: `Master` → `Music`, `Sfx`, `Ambience`, `Voice`, `Ui`. Dışa açık parametreler: `<Grup>Volume` (dB) ve `MusicLowpassCutoff` (Hz). |
| `Scripts/MixerGroup.cs`                | Grup listesi ve dışa açık parametre adları (sabit metin; mixer ile birlikte değişir).                                                    |
| `Scripts/VolumeMath.cs`                | Sürgü (0-1) ↔ dB dönüşümü.                                                                                                               |
| `Scripts/CurtainMuffle.cs`             | Perde boğukluğu hesabı: derinlik → açıklık → kesim frekansı (logaritmik).                                                                |
| `Scripts/MixerVolumeController.cs`     | Grubun sesini 0-1 değerle ayarlar / okur.                                                                                                |
| `Scripts/MixerVolumeSlider.cs`         | UI `Slider`'ı bir gruba bağlar (ayar ekranı bunu kullanır).                                                                              |
| `Scripts/CurtainMuffleDriver.cs`       | Dinleyicinin perdeye göre konumundan `MusicLowpassCutoff`'u yumuşak geçişle ayarlar.                                                     |
| `Scripts/Data/AudioConfig.cs`+`.asset` | Sayılar (öneri): sessiz dB, perde kesim frekansları, geçiş genişliği, yumuşatma.                                                         |
| `Prefabs/Audio_Turntable`              | Gazinodaki pikap: 3D `AudioSource` → `Music`. Klip boş (geçici CC0 müzik gelecek, `Music_Temp_*`).                                       |
| `Prefabs/Audio_LaundromatHum`          | Makine uğultusu: 3D, döngü → `Ambience`. Klip boş.                                                                                       |
| `Prefabs/Audio_CounterRadio`           | Tezgah radyosu: 3D, kısa menzil → `Ambience`. Klip boş.                                                                                  |
| `Prefabs/Audio_CurtainMuffle`          | `CurtainMuffleDriver`, mixer ve ayar atanmış; sahnede perdenin `_curtain` alanı bağlanır.                                                |
| `Tests/AudioMixerTest.unity`           | Test sahnesi: 5 grup için ses sürgüsü (ayar ekranı yokken deneme).                                                                       |
| `Scripts/Tests/`                       | EditMode testleri.                                                                                                                       |

## Kurallar

- Perde boğukluğu yalnızca **`Music`** grubunda. Gazino müziği dünyada çalar (pikap, diegetic); radyo ve makine sesi `Ambience`'ta olduğu için boğulmaz.
- > **Öneri:** Perde şu an açılıp kapanan bir nesne değil, bir geçiş (`CurtainPassage`). "Açıklık", dinleyicinin perdeye göre derinliğinden hesaplanır: önünde boğuk (800 Hz), arkasında net (22 kHz), 1,5 m'lik yumuşak geçiş. Perdenin `+Z` yönü gazinoyu göstermeli, göstermiyorsa `_invert`.
- Sürgü 0 → `SilenceDb` (−80 dB). Ses ayarlarının kaydı ayar ekranı görevinde.
- Ses dosyaları `.wav` (LFS), yalnızca **CC0** (docs/22: Pixabay/YouTube "royalty-free" yok). Müzik "Streaming", kısa efekt "Decompress On Load".

## Henüz yapılmayanlar

- **Geçici CC0 sesler:** gazino müziği (`Music_Temp_*`), makine uğultusu, radyo. İndirilince prefab'lara atanır ve ASSETS.md'ye yazılır.
- **Sahneye yerleştirme:** prefab'lar Venue sahnesine/prefab'larına konmadı (Venue sistemi ve açık #80 PR'ı aynı sahneye dokunuyor). Yerleştirme ayrı küçük PR'da.
- Sesli sohbet ducking ve polis içerideyken müziğin kısılması: ilgili görevlerde.
