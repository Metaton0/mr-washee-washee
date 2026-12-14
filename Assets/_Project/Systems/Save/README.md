# Save

Kayıt: JSON format, sürüm yükseltme, dosya yeri, kaydın istemcilere dağıtımı. Assembly: `MrWashee.Save`. Tasarım: [docs/19](../../../../docs/19-kayit.md) (format, karar), [docs/16](../../../../docs/16-baglanti-kopmasi.md#kayıt-zamanı) (kayıt zamanı ve dağıtımı).

> **Durum (#25, 2/4):** Kayıt çekirdeği burada. Sonraki PR'lar: Economy ve DayCycle'ın `ISaveable` uygulamaları (kendi klasörlerinde), sonra ana menü (devam et / baştan başla) ve otomatik kayıt bağlaması.

## İçerik

| Dosya | Ne işe yarar |
|---|---|
| `SaveService.cs` | Kayda katılan sistemleri (`Shared.ISaveable`) toplar: `Capture(meta)` → `SaveFile`, `Restore(file)`. Sistemlerin içini bilmez. |
| `SaveFile.cs`, `SaveMeta.cs` | Kayıt içeriği (docs/19 kök alanları) ve sistem dışı kök bilgiler (`runId`, seed, gün, sürüm). |
| `SaveSerializer.cs` | JSON yaz/oku: checksum → `saveVersion` → migration → kök alanlar. Sonuç `SaveReadResult` (`SaveReadStatus`). |
| `SaveFormat.cs` | `CurrentVersion` (şu an 1) ve `runId` biçim denetimi. |
| `ISaveMigration.cs`, `SaveMigrator.cs` | Sürüm yükseltme zinciri (v1 → v2 → …). Üretimdeki liste `SaveMigrator.ProductionMigrations`. |
| `SaveStorage.cs` | `<kök>/Saves/<runId>/day_<N>.json`: `.tmp` + yerine koyma, son 3 gün, en yeni kayıt, "Devam et" listesi (`ListRuns`). |
| `ISaveFileSystem.cs`, `DiskSaveFileSystem.cs` | Dosya işlemleri soyutlaması ve gerçek disk uygulaması. |
| `SaveSync.cs` | `Shared.ISaveBlobSource` (host: son kaydın baytları) + `ISaveBlobStore` (istemci: gelen kaydı doğrula ve sakla). |
| `SaveBuild.cs` | `demo` / `full`; tam sürüm ikisini de açar, demo yalnızca demoyu. |
| `Data/SaveConfig.cs` + `.asset` | Build türü, saklanan gün sayısı (3), ağdan kabul edilen en büyük kayıt (262144 bayt). |
| `Tests/` | EditMode testleri; `Tests/Fixtures/save_v<N>.json` örnek kayıtları (**silinmez**). |

## Kurallar

- **Kayda yalnızca host yazar** (`SaveService` + `SaveSync.SaveAsHost`). İstemci kaydı değiştirmez; host'tan geleni `StoreReceived` ile saklar.
- **Ağdan gelen kayıt güvenilmez.** `StoreReceived` boyutu, UTF-8'i, checksum'ı, `saveVersion`'ı, `runId`'yi (klasör adı olur; `../` ve sondaki satır sonu engellenir) ve günü (`1..SaveFormat.MaxDay`; yazma, okuma ve budama aynı sınırı kullanır) doğrular; geçmeyen yazılmaz, `Rejected` olayı çalışır. Disk yazma hatası da istisna değil `Rejected(WriteFailed)` olur.
- **Format değişirse** (`state` şekli dahil): `SaveFormat.CurrentVersion` +1, `ISaveMigration` (N → N+1) `ProductionMigrations`'a, yeni `Tests/Fixtures/save_v<N+1>.json`. Eski migration ve fixture'lar silinmez; `Fixtures_EveryVersion_LoadsAndMigratesToCurrent` hepsini dener. PR açıklamasında belirtilir (docs/19).
- **Fixture üretimi:** elle yazma (checksum tutmaz); `SaveSerializer.Serialize` ile üret.
- **Bilinmeyen alana takılma:** tanınmayan kök alanı ya da `state` anahtarı yok sayılır; kayıtta olmayan sisteme `Restore(null)` gider.
- > **Öneri:** `checksum` = `checksum` alanı çıkarılmış kökün boşluksuz JSON'unun SHA-256'sı (küçük harf hex). Tutmazsa kayıt bozuk sayılır, yüklenmez ve listede görünmez. Hile koruması değil, bozulma kontrolüdür.
- > **Öneri:** `runId` küçük harf, tiresiz GUID'dir (`Guid.NewGuid().ToString("N")`, 32 hex).
- > **Öneri:** Gün üst sınırı `SaveFormat.MaxDay = 99999` (oyunda ulaşılamaz; dosya adı ve budama sınırı).
- > **Öneri:** Gün sonu hesap ekranı (#10) gelene kadar "hesap onayında kayıt" `DayEnded` ile alınır; ekran gelince onun onayına bağlanır (bağlama PR'ı).

## Kullanım (host)

```csharp
var storage = saveConfig.CreateStorage(Application.persistentDataPath);
var sync = new SaveSync(storage, saveConfig.MaxSaveBytes);   // Networking'e ISaveBlobSource/Store olarak verilir
var service = new SaveService();
service.Register(treasurySaveable);                         // her sistem kendi ISaveable'ını
sync.SaveAsHost(service.Capture(new SaveMeta(runId, seed, day, Application.version, saveConfig.Build)));

// Devam et:
var latest = storage.LoadLatest(runId);
if (latest.Status == SaveReadStatus.Ok) service.Restore(latest.File);
```

## Henüz yapılmayanlar

- Economy (`economy`) ve DayCycle (gün) `ISaveable` uygulamaları: ayrı PR'lar, kendi klasörlerinde (`Refs #25`).
- Ana menü "Devam et / Baştan başla", otomatik kayıt (`DayStarted` ve gün sonu), `Application.persistentDataPath` bağlaması: ayrı PR (`Closes #25`).
- Ağ bağlaması: `SaveSync`'in `Networking`'e verilmesi #51 (kayıt baytı taşıma) merge edilince. `Save`, `Networking` koduna bağımlı değildir; yalnızca `Shared` arayüzlerini uygular.
- `companyName`/`productName` kalıcı adları: #59 (kayıt klasörü bunlara bağlı).
