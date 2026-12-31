# Audio

Ses kanalları (mixer) ve mekanın ses atmosferi. Assembly: `MrWashee.Audio` (`Scripts/`). Tasarım: [docs/22](../../../docs/22-muzik-ve-ses.md), kaynak kuralları: [docs/12](../../../docs/12-gorsel-ve-assetler.md#ses-ve-müzik).

> **Durum (#42):** Mixer, gruplar, ses sürgüsü bağlaması, perde boğukluğu ve prefab'lar hazır. Geçici CC0 sesler (Freesound) prefab'lara atandı, [ASSETS.md](../../../ASSETS.md)'de "geçici" işaretli.

## İçerik

| Dosya                                  | Ne işe yarar                                                                                                                             |
| -------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------- |
| `MrWasheeMixer.mixer`                  | Gruplar: `Master` → `Music`, `Sfx`, `Ambience`, `Voice`, `Ui`. Dışa açık parametreler: `<Grup>Volume` (dB) ve `MusicLowpassCutoff` (Hz). |
| `Scripts/MixerGroup.cs`                | Grup listesi ve dışa açık parametre adları (sabit metin; mixer ile birlikte değişir).                                                    |
| `Scripts/VolumeMath.cs`                | Sürgü (0-1) ↔ dB dönüşümü.                                                                                                               |
| `Scripts/CurtainMuffle.cs`             | Perde boğukluğu hesabı: derinlik → açıklık → kesim frekansı (logaritmik).                                                                |
| `Scripts/MixerVolumeController.cs`     | Grubun sesini 0-1 değerle ayarlar / okur.                                                                                                |
| `Scripts/MixerVolumeSlider.cs`         | UI `Slider`'ı bir gruba bağlar (ayar ekranı bunu kullanır).                                                                              |
| `Scripts/SfxPlayer.cs`                 | Kısa efekt çalar: sabit sayıda kaynağı sırayla kullanır. Kim ne zaman çalacak: `Systems/Feedback`.                                        |
| `Scripts/CurtainMuffleDriver.cs`       | Dinleyicinin perdeye göre konumundan `MusicLowpassCutoff`'u yumuşak geçişle ayarlar.                                                     |
| `Scripts/Data/AudioConfig.cs`+`.asset` | Sayılar (öneri): sessiz dB, perde kesim frekansları, geçiş genişliği, yumuşatma.                                                         |
| `Prefabs/Audio_Turntable`              | Gazinodaki pikap: 3D `AudioSource` → `Music`. Klip: `Music/Music_Temp_KanunDuduk` (geçici CC0, döngü).                                       |
| `Prefabs/Audio_LaundromatHum`          | Makine uğultusu: 3D, döngü → `Ambience`. Klip: `Ambience/Amb_LaundromatDryers` (geçici CC0).                                                                                       |
| `Prefabs/Audio_CounterRadio`           | Tezgah radyosu: 3D, kısa menzil → `Ambience`. Klip: `Music/Music_Temp_OldPiano` (geçici CC0).                                                                                  |
| `Prefabs/Audio_CurtainMuffle`          | `CurtainMuffleDriver`, mixer ve ayar atanmış; sahnede perdenin `_curtain` alanı bağlanır.                                                |
| `Sfx/`                                 | Kendi ürettiğimiz kısa efektler. Kaynak: `Sfx/~Source/sfx_build.py`, dış ses yok (#164, #166). `SfxBank.asset`: ad → klipler, seviye, perde payı, uzaklık.              |
| `Tests/AudioMixerTest.unity`           | Test sahnesi: 5 grup için ses sürgüsü (ayar ekranı yokken deneme).                                                                       |
| `Scripts/Tests/`                       | EditMode testleri.                                                                                                                       |

## Kurallar

- Perde boğukluğu yalnızca **`Music`** grubunda. Gazino müziği dünyada çalar (pikap, diegetic); radyo ve makine sesi `Ambience`'ta olduğu için boğulmaz.
- > **Öneri:** Perde şu an açılıp kapanan bir nesne değil, bir geçiş (`CurtainPassage`). "Açıklık", dinleyicinin perdeye göre derinliğinden hesaplanır: önünde boğuk (800 Hz), arkasında net (22 kHz), 1,5 m'lik yumuşak geçiş. Perdenin `+Z` yönü gazinoyu göstermeli, göstermiyorsa `_invert`.
- `CurtainMuffleDriver` `_curtain` boşsa `CurtainPassage` yer işaretini kendisi bulur. Gazino girişinde `IPassageState` olmayan bir perde var (#203, #209), boğukluk yalnızca derinliğe göre değişir. Sahnede açılıp kapanan bir geçit (`IPassageState`) olursa açıkken açıklık en az `AudioConfig.OpenPassageAudibility` (0,6) olur. Prefab `Venue` sahnesine Venue kurulumuyla konur.
- Sürgü 0 → `SilenceDb` (−80 dB). Ses ayarlarının kaydı ayar ekranı görevinde.
- Ses dosyaları `.wav` (LFS), yalnızca **CC0**. Geçici Freesound sesleri giriş gerektirmeyen önizleme olduğu için `.mp3` (LFS); kalıcı seslerde `.wav` kaynak (docs/22: Pixabay/YouTube "royalty-free" yok). Müzik "Streaming", kısa efekt "Decompress On Load".

## Henüz yapılmayanlar

- **Sahneye yerleştirme:** `Audio_CurtainMuffle` #141'de `Venue` sahnesine kondu. `Audio_Turntable` gazino barında, `Alarm` prefab'ının içinde (#164). Uğultu ve radyo `Feedback` prefab'ının içinde (#166).
- Sesli sohbet ducking ve polis içerideyken müziğin kısılması: ilgili görevlerde.
