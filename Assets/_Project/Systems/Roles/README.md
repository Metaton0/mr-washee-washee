# Roles

Lobide rol seçimi ve "kim hangi rolde" sorgusu. Assembly: `MrWashee.Roles`. Tasarım: [docs/02](../../../../docs/02-roller.md) (5 rol), [docs/10](../../../../docs/10-denge.md#oyuncu-sayısına-göre-ölçek) (az oyuncuda ölçek), [docs/16](../../../../docs/16-baglanti-kopmasi.md) (ayrılan/dönen oyuncu).

> **Durum (#7, son adım):** Kurallar, ağ servisi, EditMode testleri, `Data/PlayerScalingConfig.asset`, 5 `RoleDefinition` (`Data/Roles/`), `roles.*` metinleri UI tablosunda (TR + EN), `Prefabs/RoleService.prefab` (host oturumu açınca Networking'in `SessionServicesConfig`'i ile global doğar) ve `Lobby` sahnesinin lobi panelinde `RolePickerView` (5 rol düğmesi) var. Rolün oyundaki işleri ilgili sistemlerde `CanActAs` ile bağlı: kapı ve tamir (Entry, Machines), dövüş sayıları (Combat `CombatConfig.For(role)`), hileci yakalama ve CCTV (Tables, Cctv), kasa ve aklama (Laundering), içki (Bar). Barmen vekilliğinin ×1,5 yavaşlığı aklamada (Laundering `StandInSlowdown`) ve tamirde (Machines `StandInRepairScale`, #133) uygulanır. Hileci yakalama anlık olduğu için orada süre çarpanı yok.

## Kurallar

- 5 rol, her rol bir oyuncuya; bir oyuncu tek role. Aynı rolü ikinci oyuncu isterse reddedilir.
- 5'ten az oyuncuda boş roller **boş kalır** (karar, Ferhat 2026-12-13); kimse otomatik atanmaz.
- Oyuncu rol değiştirebilir; eski rolü boşalır.
- Oyuncu ayrılırsa rolü boşalır; aynı oyuncu dönerse eski rolü hâlâ boşsa ona döner (docs/16).
- Kayıt yüklenince roller boş başlar (docs/16): `ClearAll()`. Rol kayda yazılmaz.
- Barmen, boş kalan bir rolün işini yapabilir (docs/02, onaylı): `CanActAs`. Yavaşlık çarpanı (`BartenderStandInTimeMultiplier`, öneri ×1,5) o işi yapan sistemin uygulamasıdır.

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Logic/RoleAssignments.cs` | Kuralların kendisi (düz C#, `IRoleService`). Host'ta çalışır, `Changed` olayı verir. |
| `Logic/ClaimResult.cs` | İsteğin sonucu: `Granted`, `Taken`, `UnknownRole`. |
| `Logic/PlayerScaling.cs` | Bir oyuncu sayısının çarpanları: müşteri akışı, hileci/polis/ısrarcı sıklığı, haraç/rüşvet tabanı, çeteci sayısı. |
| `Data/PlayerScalingConfig.cs` | docs/10 tablosu (1-5 oyuncu) + barmenin vekil çarpanı. Öneri değerler. |
| `Data/RoleDefinition.cs` | Rolün kimliği ve metin anahtarları (`roles.name.<id>`, `roles.desc.<id>`). |
| `Network/RoleNetworkService.cs` | FishNet: istemci `RequestRole`/`ReleaseRole` → `ServerRpc` → host karar verir → `SyncDictionary` ile herkese. `IRoleService` her makinede aynı cevabı verir. Reddedilen istemciye `ClaimRejected`. |
| `Prefabs/RoleService.prefab` | `NetworkObject` + `RoleNetworkService`. `Networking/Data/SessionServicesConfig` listesinde; host oturumu açınca global doğar, lobide ve mekanda yaşar. FishNet `DefaultPrefabObjects`'te. |
| `UI/RolePickerView.cs` | Lobi panelinde 5 rol düğmesi (uGUI, TMP). Boş rol seçilir; dolu rolün düğmesi kapalı ve sahibi yazar ("Oyuncu N"); kendi rolün kırmızı zeminde açık yazıyla ve altında "Sen" ile vurgulu, basınca bırakılır; bağlantı hazır olmadan düğmeler kapalı; reddedilince kısa uyarı (`roles.status.taken`). Servisi sahnede kendisi bulur. |
| `Logic/RoleSlotView.cs` | Düğme durumu (`Free`/`Mine`/`Taken`), tıklanabilirlik, sahip numarası. Düz C#. |
| `Tests/` | EditMode testleri. |

Shared'de: `RoleId` (sabit sayılar, ağda bu gider), `RoleIds` (sabit metin id'leri: `laundromat`, `brawler`, `cheat_spotter`, `cashier`, `bartender`), `IRoleService`, `RoleChanged` olayı.

## Diğer sistemler nasıl kullanır

```csharp
IRoleService roles = ...; // sahnedeki RoleNetworkService
if (roles.CanActAs(player, RoleId.Cashier)) { /* aklama yapabilir */ }
var scaling = playerScalingConfig.For(oyuncuSayısı); // müşteri akışı vb.
```

- `PlayerId` eşlemesi: `PlayerIdResolver` atanmadıysa servis kimliği sahnedeki `ISessionDirectoryProvider`'dan (Networking'in `LobbyController`'ı) alır; o da bilmiyorsa FishNet bağlantı numarası. Bağlantı → kimlik eşlemesi de `SyncDictionary` ile istemcilere gider; istemci kendi kimliğini `TryGetLocalPlayer` ile bilir (kendi rolünü vurgulamak için).
- > **Öneri:** Katılma/ayrılma servis içinde FishNet olaylarından bağlanır: host'ta bağlantı başlangıç sahnelerini yükleyince `PlayerJoined` (eski rolü boşsa geri döner), bağlantı kopunca `PlayerLeft` (rolü boşalır). `HandlePlayerJoined`/`HandlePlayerLeft` dışarıdan çağrılmak için duruyor.
- > **Öneri:** Lobide sahip adı yerine "Oyuncu N" (N = `PlayerId` + 1, host 1) yazar; Steam adları lobi ekranına bağlanınca değişir.
- > **Öneri:** Oyuncu sayısı = oturumdaki bağlı oyuncu sayısı (rol seçmemiş olanlar dahil). Çarpanı hangi anda okuyacağı (gün başında) kullanan sistemin işidir.

## Yayınladığı olaylar

`RoleChanged { Player, PreviousRole, NewRole }` (yalnızca host). `RoleNetworkService.ChangedOnServer` olayını host `EventBus`'a yayınlar.

## Veri (ScriptableObject)

- `PlayerScalingConfig`: `Assets > Create > MrWashee > Roles > Player Scaling Config`.
- `RoleDefinition`: `Assets > Create > MrWashee > Roles > Role Definition`, 5 tane (`Data/Roles/`).

## Testler

`Tests/` (EditMode): rol düğmesi durumu (`RoleSlotViewTests`), rol asset'leri (5 tanım, her rol bir kez, metinleri UI tablosunda TR ve EN dolu), 5 oyuncu 5 rol, aynı rol iki kişiye verilmez, rol değiştirme, boş roller boş kalır, ayrılan/dönen oyuncu, barmen vekilliği, temizleme, docs/10 çarpanları ve az oyuncuda hiç zorlaşmama.
