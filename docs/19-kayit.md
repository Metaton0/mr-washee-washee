# 19 · Kayıt sistemi

> **Durum:** Karar (Claude, Ferhat'ın "bariz kararları sen ver" kuralıyla, 2026-12-13). Kayıt zamanı ve dağıtımı: [16-baglanti-kopmasi.md](16-baglanti-kopmasi.md). Değişirse burada güncellenir.

Amaç: demo kaydı **tam sürümde açılsın** ve oyuncu kaldığı yerden devam etsin (onaylı, bkz. [06-tekrar-oynanabilirlik.md](06-tekrar-oynanabilirlik.md)). Bunun için format baştan sabit kurallarla yazılır.

## Format

- **JSON**, UTF-8. Okunabilir olsun diye girintili yazılır (dosya küçük, birkaç KB).
- Kök alanlar her zaman var:

```json
{
  "saveVersion": 1,
  "gameVersion": "0.1.0",
  "build": "demo",
  "runId": "8f1c…",
  "seed": 123456,
  "day": 3,
  "createdAtUtc": "2026-12-13T10:00:00Z",
  "state": { }
}
```

- `saveVersion`: **tam sayı**, kayıt formatının sürümü. Oyunun sürümüyle (`gameVersion`) karıştırılmaz. Format değişince 1 artar.
- `build`: `"demo"` ya da `"full"`. Tam sürüm ikisini de açar; demo yalnızca `"demo"` kaydını açar.
- `runId`: oyun başlarken üretilen GUID. Aynı ekibin aynı oyunu bu kimlikle tanınır.
- `state`: oyun durumu. Her sistem kendi alt nesnesini yazar: `state.economy`, `state.suspicion`, `state.upgrades`, `state.gang`, `state.oldMan`, `state.flags`…

### Kaydedilenler (demo)

| Alan | İçerik |
|---|---|
| `state.economy` | kirli para, temiz para |
| `state.suspicion` | şüphe değeri, rüşvet seviyesi |
| `state.upgrades` | alınan geliştirmelerin **id listesi** |
| `state.gang` | 3. gün seçimi: `"paid"`, `"foughtWon"`, `"foughtLost"` |
| `state.props` | ödenmemiş tamir borcu |
| `state.oldMan` | görülen ipucu / görev id'leri |
| `state.flags` | hikaye bayrakları (`string → bool`), ör. `demoCompleted` |
| `state.stats` | gün sonu ekranı için sayaçlar (yakalanan hileci vb.) |

Kaydedilmeyenler: gün içindeki anlık durum (NPC konumları, uçan sandalyeler). Gün ortasında kayıt yok (bkz. [16](16-baglanti-kopmasi.md#kayıt-zamanı)).

## Taşınabilirlik kuralları (önemli)

1. **Kalıcı id kullan.** Geliştirme, müşteri tipi, görev gibi her şey kayıtta **sabit bir metin id** ile durur (`"upgrade.cctv"`). Liste sırası (index), Unity asset GUID'i ya da ekranda görünen ad kaydedilmez. Bir id bir kez yayına çıktıysa değiştirilmez, silinmez.
2. **Bilinmeyen alana takılma.** Okuyucu tanımadığı alanı görmezden gelir ama hata vermez. Eksik alan varsayılan değerle dolar.
3. **Yükseltme zinciri.** `saveVersion` artınca bir `ISaveMigration` yazılır (`v1 → v2`). Yükleme sırasında kayıt sırayla en yeni sürüme yükseltilir. Eski migration'lar asla silinmez.
4. **Örnek kayıt testleri.** Her `saveVersion` için bir örnek dosya `Systems/Save/Tests/Fixtures/save_v<N>.json` altında saklanır. EditMode testi bu dosyaların hepsini yükleyip en yeni sürüme taşımayı dener. Bu dosyalar silinmez.
5. **Sayı kaydetme, durum kaydet.** Kayıtta "CCTV aldı" yazar, "CCTV fiyatı 900" yazmaz. Denge değişince eski kayıt yeni fiyatlarla devam eder.

## Demo → tam sürüm

- Demo 5. gün sonunda `flags.demoCompleted = true` ile kaydeder ve "Tam sürümde devam" ekranı gösterir.
- Tam sürüm aynı kayıt klasörünü okur (aşağıda). Menüde demo kayıtları "Demodan devam et" olarak listelenir; oyuncu isterse baştan başlar (onaylı).
- Unity'de **Company Name ve Product Name demo ile tam sürümde aynı** kalır; yoksa `persistentDataPath` değişir ve kayıt bulunamaz.
- Demo Steam'de ayrı bir uygulama (AppID) olduğu için Steam Cloud kayıtları ayrıdır. Bu yüzden asıl yol yerel klasördür; tam sürüm ayrıca demo klasörünü de tarar.

## Dosya yeri

```
<Application.persistentDataPath>/Saves/<runId>/day_<N>.json
```

- Her `runId` için son **3 gün** saklanır, eskisi silinir.
- Yazma güvenli yapılır: önce `day_<N>.json.tmp` yazılır, sonra yeniden adlandırılır. Yarım kalan yazma eski kaydı bozmaz.
- Steam Cloud: tam sürümde Steam **Auto-Cloud** ile `Saves/` klasörü senkronlanır (Steamworks ayarı, kod gerekmez).
- Hile koruması yok (co-op oyun). Dosyanın sonuna bozulma kontrolü için yalnızca bir `checksum` alanı eklenir.

## Ajanlar için kurallar

- Kayıt kodu `Save` sisteminde. Diğer sistemler `Shared` içindeki `ISaveable` arayüzünü uygular: `string SaveKey`, `object Capture()`, `void Restore(JToken)`. `Save` sistemi diğerlerinin içini bilmez.
- Kayda yalnızca host yazar (bkz. [16](16-baglanti-kopmasi.md)).
- Kayıt şeklini değiştiren her PR: `saveVersion` artırır, migration ve yeni fixture ekler, PR açıklamasında belirtir.
- JSON için Unity'nin `com.unity.nuget.newtonsoft-json` paketi kullanılır (`JsonUtility` sözlük desteklemez).
