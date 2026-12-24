# Devir teslim (#191)

Depoyu ilk kez açan birinin projeyi çalıştırması ve sürdürmesi için.

## İlk kurulum

1. Git LFS kurulu olsun, depoyu klonla, `tools/git-setup.ps1` (ya da `.sh`) dosyasını bir kez çalıştır.
2. Unity **6000.3.30f1** ile aç. Sürümlerin listesi: [`tools/agent-env/versions.json`](../../tools/agent-env/versions.json), adımlar: [docs/17](../17-gelistirme-ortami.md).
3. `Assets/_Project/Scenes/Boot.unity` sahnesini aç, Play'e bas. Ana menü gelir.
4. Yeni oyun → rol seç → başlat. Tezgâhtaki düğme günü açar ve kapatır.

İki oyunculu deneme: Unity'nin Multiplayer Play Mode penceresinden ikinci oyuncu açılır; Steam gerekmez.

## Nerede ne var

| Konu | Dosya |
| --- | --- |
| Oyun kuralları (tek kaynak) | [docs/](../) |
| Bu işin özeti | [CHANGELOG.md](../../CHANGELOG.md), [PROGRESS.md](PROGRESS.md) |
| Düzeltilen ve açık hatalar | [BUG_TRACKER.md](BUG_TRACKER.md) |
| Test sonuçları, performans | [QA_REPORT.md](QA_REPORT.md) |
| Kalan işler | [TASKS.md](TASKS.md) |
| Model üretimi | [ASSET_PRODUCTION_GUIDE.md](ASSET_PRODUCTION_GUIDE.md) |
| Stil kuralları | [ART_STYLE_GUIDE.md](ART_STYLE_GUIDE.md) |
| Araçlar ve skill'ler | [TOOLS_AND_SKILLS.md](TOOLS_AND_SKILLS.md) |
| Model ve animasyon listeleri | [ASSET_INVENTORY.md](ASSET_INVENTORY.md), [ANIMATION_INVENTORY.md](ANIMATION_INVENTORY.md) |
| Referans görseller | [referans/](referans/) |

Her sistemin kendi `README.md`'si `Assets/_Project/Systems/<Ad>/` içindedir.

## Kurulum menüleri

Prefab ve sahneler elle değil, Unity'deki `MrWashee/Kurulum/...` menüleriyle kurulur; hepsi tekrar çalıştırılabilir. Sıra önemlidir:

| Değişen | Çalıştırılacak menüler (sırayla) |
| --- | --- |
| Karakter modeli | `Karakterler` → `Bar görünüşü` → `Cihaz Modelleri` |
| Sokak modeli ya da yerleşimi | `Sokak ve Cephe` → `Canlı Sokak` → `Cihaz Modelleri` |
| Menü, ayar, gün sonu ekranı | İlgili sistemin kurulumu → `Menü ve Ayarlar` |
| Oyuncu prefab'ının mikrofonu | `Sesli Sohbet` |

Play açıkken kurulum çalıştırma ve sahne kaydetme.

## Test

Unity'de `Window > General > Test Runner > EditMode > Run All` (yaklaşık 3 dakika). Unity kapalıyken:

```
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults sonuc.xml
```

## Bilinmesi gerekenler

- Oyun durumunu (para, şüphe, gün, seviye) yalnızca host değiştirir; istemci görür.
- Kayıt biçimi 7. sürümdedir. Alan eklemek için `saveVersion` artar, `SaveV…` dönüşümü ve örnek kayıt eklenir ([docs/19](../19-kayit.md)).
- Seviyeli eşyanın üç modeli aynı ölçüde kalmalıdır; prefab, çarpışma ve kayıt bu ölçüye bağlıdır.
- Kapıdan gelen gün ışığı `OutdoorLit` ile karakterlere elle verilir, çünkü ışık haritası yalnızca içeriyi kapsar.
- `08-misafir` referansındaki yüz gerçek bir kişiye benzediği için kullanılmadı; yalnızca kıyafet ve duruş alındı. Depo herkese açık olduğu için bu görsel yüklenmedi; Efe'dedir.
- Müzikler geçicidir (`Music_Temp_*`).
