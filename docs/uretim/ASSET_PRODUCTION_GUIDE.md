# Model üretim rehberi (#191)

Bütün modeller repodaki Blender scriptlerinden üretilir. Aşağıdaki komutlarda `blender`, kurulu Blender 5.3'ün komutudur; proje kökünden çalıştırılır.

## Karakterler

Kaynak: `Assets/_Project/Systems/Characters/Art/Source~/` (Unity bu klasörü görmez).

| Dosya | İçerik |
| --- | --- |
| `sculpt.py` | SDF heykel çekirdeği: şekil birleştirme, kesme, yüzey çıkarma |
| `cast.py` | Kalabalığın 8 yüzü daha, ünlü konuk ve herkesin renk çeşitleri (`VARIANTS`) |
| `heads.py`, `people.py` | Yüz anatomisi ve ilk 13 kişinin yüz, saç, aksesuar tarifi |
| `bodies.py`, `wardrobe.py` | Gövde, el ve kıyafetler |
| `character_sculpt.py` | Birleştirme, sadeleştirme, UV, doku pişirme, iskelet ağırlığı, FBX |
| `character_build.py` | İskelet, hareket klipleri ve FBX çıktısının ortak parçaları |
| `headtest.py` | Yalnızca yüz önizlemesi (hızlı deneme) |

```
blender -b --factory-startup -P "Assets/_Project/Systems/Characters/Art/Source~/character_sculpt.py" -- <id> <çıktı klasörü> --on-izleme <önizleme klasörü>
```

`<id>`: `employee`, `retired_uncle`, `student`, `housewife`, `suit_clerk`, `tracksuit_youth`, `neighbour`, `glutton`, `courier`, `thief`, `gang_leader`, `gang_member`, `old_man`, `aunt`, `mechanic`, `jogger`, `rocker`, `office_woman`, `hipster`, `tourist`, `curly_woman`, `diva` ya da `hands` (birinci şahıs eller: yumruk, tutuş, bardak).

1. Çıkan `CH_<id>.fbx`, `CH_<id>.png` `CH_<id>_N.png` ve varsa `CH_<id>_2.png`, `CH_<id>_3.png` (renk çeşitleri) dosyalarını `Characters/Art/Models/` içine kopyala. `.meta` dosyalarına dokunma.
2. Unity'de sırayla: `MrWashee/Kurulum/Karakterler` → `Bar görünüşü` → `Cihaz Modelleri`.
3. Play'de yürürken, otururken ve içerken bak.

Kurallar: kıyafet T pozunda modellenir. Üst üste binen kıyafette altta kalan yüzeyi `drop_buried` siler; yoksa kol inince alttaki kumaş dışarı çıkar.

## Mekan eşyaları

Kaynak: `Assets/_Project/Systems/Venue/Art/Kit/~Source/kit_build.py` (`mwlib.py` ortak araçlar). Tek model üretmek için `--` sonrasına **fonksiyon adını** yaz; dosya adı yazılırsa hepsi üretilir.

- Dosya adı, nesne adı, pivot ve dış ölçü değişmez; prefab ve kayıt bunlara bağlıdır.
- Seviyeli eşyada üç modelin üst yüzeyi aynı yükseklikte olmalı.
- Notlar ve üçgen sayıları: [esya-notlari.md](esya-notlari.md).

## Sokak

Kaynak: `street_build.py` (aynı klasör), yerleşim `Assets/_Project/Systems/Street/Data/street_layout.json`. Unity'de `Sokak ve Cephe` → `Canlı Sokak` → `Cihaz Modelleri`. Notlar: [sokak-notlari.md](sokak-notlari.md).

## Yeni eşya eklerken

1. Önce [docs/25-obje-envanteri.json](../25-obje-envanteri.json) içine satır.
2. Dışarıdan alınan her şey lisansıyla [ASSETS.md](../../ASSETS.md) içine.
3. Prefab ve sahne bağlantısı elle değil, sistemin `Editor/` klasöründeki kurulum scriptiyle.
4. Unity içinde en az üç açıdan bak; Blender önizlemesi yeterli değildir.

## Bütçe

| Tür | Üçgen |
| --- | --- |
| Karakter | en çok 35 bin köşe (LOD'lu) |
| Büyük eşya | 12 bin |
| Küçük eşya | 4 bin |
| Araç (tekerleriyle) | 9 bin |
