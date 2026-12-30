# Save

Kayıt: JSON format, sürüm yükseltme, dosya yeri, kaydın istemcilere dağıtımı. Assembly: `MrWashee.Save`. Tasarım: [docs/19](../../../../docs/19-kayit.md) (format, karar), [docs/16](../../../../docs/16-baglanti-kopmasi.md#kayıt-zamanı) (kayıt zamanı ve dağıtımı).

> **Durum (#25):** Kayıt çekirdeği, ana menünün yeni oyun/devam seçimi (`SaveRuntime`) ve otomatik kayıt (`AutoSaver`) var. Economy kayda katılıyor (`TreasurySaveable`). Oyun oturumu (gün sahnesi) kurulunca oturum bu parçaları bağlar; aşağıdaki "Oturum bağlaması" bölümüne bakın.

## İçerik

| Dosya | Ne işe yarar |
|---|---|
| `SaveService.cs` | Kayda katılan sistemleri (`Shared.ISaveable`) toplar: `Capture(meta)` → `SaveFile`, `Restore(file)`. Sistemlerin içini bilmez. |
| `SaveFile.cs`, `SaveMeta.cs` | Kayıt içeriği (docs/19 kök alanları) ve sistem dışı kök bilgiler (`runId`, seed, gün, sürüm). |
| `SaveSerializer.cs` | JSON yaz/oku: checksum → `saveVersion` → migration → kök alanlar. Sonuç `SaveReadResult` (`SaveReadStatus`). |
| `SaveFormat.cs` | `CurrentVersion` (şu an 8) ve `runId` biçim denetimi. |
| `ISaveMigration.cs`, `SaveMigrator.cs` | Sürüm yükseltme zinciri (v1 → v2 → …). Üretimdeki liste `SaveMigrator.ProductionMigrations`. |
| `SaveV1ToV2.cs` | v1 → v2 (#143): `state.venue` (açılan odalar, build modu yerleşimleri, yerleşmemiş eşyalar) eklendi; eski kayda boş mekan yazılır. Sahibi Upgrades (`VenueSaveable`). Fixture: `Tests/Fixtures/save_v2.json` (genişletme açık, bir tabure yerleşmiş, biri envanterde). |
| `SaveV2ToV3.cs` | v2 → v3 (#144): `state.debt` (büyük mafya vadesi) eklendi; eski kayda varsayılan yazılır (haber verilmedi, ilk vade sırada, ödenemeyen yok). Sahibi Economy (`DebtSaveable`). Fixture: `Tests/Fixtures/save_v3.json` (11. gün, bir vade ödenememiş, makineye el konulmuş). |
| `SaveV3ToV4.cs` | v3 → v4 (#155): mekan küçük başlar (gazinonun arka bölümü `room.casino_back` build modunda açılır). Eski kayıtta gazino büyüktü: oda `state.venue.rooms`'a açık yazılır. Fixture: `Tests/Fixtures/save_v4.json` (3. gün, arka bölüm kapalı). |
| `SaveV4ToV5.cs` | v4 → v5 (#156): eşya seviyeleri (`state.venue.tiers`, `tierDefault`). Eski kayıtta mekan Cozy'ydi: seviye 3 yazılır. Fixture: `Tests/Fixtures/save_v5.json` (4. gün, köhne mekan, iki eşya yenilenmiş). |
| `SaveV5ToV6.cs` | v5 → v6 (#155): çamaşırhanenin sol bölümü (`room.laundromat_left`) da kapalı başlar. Eski kayıtta orası açıktı: oda `state.venue.rooms`'a açık yazılır. Fixture: `Tests/Fixtures/save_v6.json` (4. gün, sol bölüm kapalı). |
| `SaveV6ToV7.cs` | v6 → v7. Eski kayıtta sipariş stoku boş başlar. Gece düşüşünün uygulandığı gün bilinmediği için ilk yüklemede eski davranış korunur. Örnek dosya `Tests/Fixtures/save_v7.json`. |
| `SaveV7ToV8.cs` | v7 → v8. Sarf malzemesinin yarım paketi (`state.orders.open`) eklendi; eski kayıtta boş başlar, `stock` aynen kalır. Örnek dosya `Tests/Fixtures/save_v8.json`. |
| `SaveStorage.cs` | `<kök>/Saves/<runId>/day_<N>.json`: `.tmp` + yerine koyma, son 3 gün, en yeni kayıt, "Devam et" listesi (`ListRuns`). |
| `ISaveFileSystem.cs`, `DiskSaveFileSystem.cs` | Dosya işlemleri soyutlaması ve gerçek disk uygulaması. |
| `SaveSync.cs` | `Shared.ISaveBlobSource` (host: son kaydın baytları) + `ISaveBlobStore` (istemci: gelen kaydı doğrula ve sakla). |
| `SaveBuild.cs` | `demo` / `full`; tam sürüm ikisini de açar, demo yalnızca demoyu. |
| `SaveRuntime.cs` | Oyun boyunca yaşayan kayıt servisi: depo + `SaveService` + `SaveSync` + menüde seçilen oyun (`StartNew`, `TryContinue`, `ListContinuable`, `RestoreSelected`, `CreateAutoSaver`). Düz C#. |
| `SaveRuntimeHost.cs` | Unity tarafı: `BootLoader` açılışta `EnsureCreated(saveConfig)` çağırır (`Application.persistentDataPath`, `Application.version`). |
| `RunSelection.cs` | Seçilen oyun: `Run` (runId, seed, başlanacak gün), `LoadedFile` (devamda), `LastCompletedDay`. |
| `AutoSaver.cs` | Otomatik kayıt: `DayStarted(N)` → `day_N`, `DayReportConfirmed(N)` (hesap ekranında host "Devam") → `day_N+1` (ertesi günün başı). Yalnızca host. `Saved` / `Failed` olayları. |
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
- Gün sonu kaydı hesap ekranının onayıyla (`DayReportConfirmed`, #10) alınır; gün bitince (`DayEnded`) kayıt alınmaz (docs/16).

## Kullanım (alt düzey, host)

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

## Oturum bağlaması (oyun oturumu kurulunca)

Oyun oturumu (gün sahnesi) henüz yok. Kurulduğunda oturum şu sırayla bağlar:

```csharp
var save = SaveRuntimeHost.Current;                    // BootLoader kurdu
var run = save.Selected;                               // ana menüde seçildi (yeni ya da devam)
var seed = new RunSeed(run.Run.Seed);
save.Service.Register(new TreasurySaveable(treasury)); // her sistem kendi ISaveable'ını
if (isHost) save.RestoreSelected();                    // devamda kayıttaki durum
var transfer = lobby.AttachSave(save.Sync, save.Sync); // Networking: host → istemci baytlar
var saver = save.CreateAutoSaver(bus, isHost);
saver.Saved += _ => transfer.PublishLatest();          // her kayıttan sonra istemcilere
var days = new DayCycleController(bus, isHost, hostPlayer, run.LastCompletedDay);
// oturum bitince: saver.Dispose(); save.Service.Unregister(...)
```

- Gün bilgisi kök `day` alanındadır; DayCycle için ayrı `ISaveable` yok (#25'teki karar). Devamda `lastCompletedDay = kayıttaki gün - 1`.
- Devam edilen kaydı tam sürüm açtıysa sonraki kayıtları tam sürüm yazar (`build: full`); demo onu artık açmaz.
- Otomatik kayıt oturum olmadan testlerle kanıtlanır: `AutoSaverTests`, `SaveRuntimeTests` ("kaydet → çık → devam et", "host düşünce istemcinin kopyasıyla devam").

## Kayıt klasörünün adı (#59)

Kayıtlar `Application.persistentDataPath` altına yazılır; Windows'ta `%USERPROFILE%/AppData/LocalLow/Altmosfer/MrWasheeWashee/Saves/`. Yol `ProjectSettings` içindeki iki addan gelir.

- **Karar (Efe, 2026-12-18):** `companyName: Altmosfer`, `productName: MrWasheeWashee`.
- Demo ve tam sürümde aynı kalır (docs/19). Yayından sonra değişirse oyuncu kayıtları bulunamaz; değiştirmek gerekirse eski klasörden taşıyan kod da yazılmalı.
- Mağazada ve ekranda görünen ad ("Mr Washee Washee") ayrıdır; `productName` boşluksuz kalır.

## Henüz yapılmayanlar

- Yukarıdaki oturum bağlaması (gün sahnesi / oturum görevi). `Save`, `Networking` koduna bağımlı değildir; yalnızca `Shared` arayüzlerini uygular.
- Demo 5. gün sonunda `flags.demoCompleted` (docs/19) ve şüphe, geliştirme, öde/kavga seçimleri: o sistemler kendi `ISaveable`'larını eklediğinde.
- v5 (#156): `SaveV4ToV5` eski kayda `state.venue.tierDefault = 3` yazar (mekan Cozy kalır). Fixture `save_v5.json`.
