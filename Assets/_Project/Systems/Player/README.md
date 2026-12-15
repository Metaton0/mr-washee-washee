# Player

Birinci şahıs oyuncu: ağ senkronlu hareket, bakış, etkileşim (E) ve ekrandaki iki yumruk. Assembly: `MrWashee.Player`. Tasarım: [docs/21](../../../../docs/21-kontroller-ve-arayuz.md) (tuşlar), [docs/13](../../../../docs/13-kavga-fizik.md) (yumruk hissi, ağ), [docs/09](../../../../docs/09-ag.md) (FishNet tahmini).

> **Durum (#6, ara adım 1):** Kod ve EditMode testleri var. **Henüz yok:** oyuncu prefab'ı, `PlayerConfig.asset`, oyuncu doğurma, `Venue` sahnesinde `PreviewWalker` yerine gerçek oyuncu, tut/fırlat (E ile eşya tutma, sol tıkla fırlatma). Bunlar Unity Editor (Unity MCP) ile sonraki ara adımda gelir; aşağıdaki "Prefab kurulumu" o adımın tarifidir.

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Input/MrWasheeControls.inputactions` | Tek Input Actions dosyası (docs/21). Map'ler: `Player`, `Device` (CCTV/kasa), `Menu`. Klavye + fare; action'lar gamepad eklenebilecek şekilde. |
| `Input/PlayerActions.cs` | Map ve action adları. Kodda tuş adı yazılmaz, bu sabitler kullanılır. |
| `Input/PlayerInputReader.cs` | Yerel oyuncunun girdisi. Fare kilitli değilken girdi sıfır. Geçici: Esc fareyi bırakır, sol tık geri kilitler (duraklat menüsü `UI` sistemine gelene kadar). |
| `Logic/PlayerMotor.cs` | Yürü/koş/eğil/zıpla/düş kuralları. Düz C#; aynı girdi + durum = aynı sonuç (tahmin için şart). |
| `Logic/LookMath.cs` | Fare → yaw/pitch, bakış yönü. |
| `Logic/InteractionReach.cs` | Host'un etkileşim mesafesi doğrulaması (cömert tolerans, docs/13). |
| `Logic/FistMotion.cs` | Yumrukların görsel hareketi: bas = geri çekil (dolum), bırak = öne atıl; sırayla sağ/sol. |
| `Data/PlayerConfig.cs` | Tüm ayarlanabilir sayılar (ScriptableObject). |
| `Network/PlayerMovement.cs` | FishNet `[Replicate]`/`[Reconcile]` ile tahminli hareket (`TickNetworkBehaviour`). Girdi: hareket, koş, eğil, zıpla, yaw, pitch. Durum: konum, dikey hız, eğilme. |
| `Network/PlayerInteractor.cs` | Bakılan `IInteractable`'ı bulur (`FocusChanged` olayı, UI ipucu için); E → `ServerRpc` → host mesafeyi ve `CanInteract`'ı doğrular → `Interact`. |
| `Network/PlayerAvatar.cs` | Oyuncunun `PlayerId`'si (host atar) ve "yerel oyuncu mu" ayarı: kamera/ses/yumruklar yalnızca yerelde, kendi gövdesi yerelde yalnızca gölge. |
| `View/FistsView.cs` | Ekrandaki iki yumruk. Yalnızca görsel; `PunchReleased(charge)` olayını `Combat` (#16) dinler. |
| `Testing/TestInteractableCube.cs` | Deneme küpü: E → host rengini değiştirir, herkes aynı rengi görür. Oyunun parçası değil. |
| `Tests/` | EditMode testleri (`MrWashee.Player.Tests`). |

## IInteractable (Shared)

`Shared/Interaction/IInteractable.cs`: `PromptKey`, `CanInteract(PlayerId)`, `Interact(PlayerId)`.

- Uygulayan bileşen, FishNet `NetworkObject`'in **kendi GameObject'inde** durur (ışın çocuk collider'a çarpabilir; ağ nesnesi üstte aranır).
- `Interact` yalnızca host'ta çağrılır; sonucu herkese nesnenin kendi ağ kodu (SyncVar vb.) taşır.
- `PromptKey`, `UI` tablosunda bir anahtardır (ör. `player.prompt.use` → "E · Kullan"). İpucunu `UI` sistemi `PlayerInteractor.FocusChanged` ile gösterir. > **Öneri:** `player.prompt.use` ve `player.prompt.grab` anahtarları `UI` tablosuna, ipucu görevinde eklenir.
- Nesneyi kullanıp kameranın yaklaştığı cihazlar (CCTV, kasa) için `IUsableDevice` (docs/21) ayrı, sonraki bir ekleme.

## Ağ

- Hareket: FishNet client-side prediction. Sahip olan oyuncu girdisini hemen uygular, host aynı girdiyle simüle edip düzeltir. Başka oyuncuların karakteri, girdisi gecikirse son girdiyi 1 tick sürdürür (FishNet örneğindeki yöntem).
- Bakış (yaw/pitch) her karede yerelde uygulanır, girdiyle host'a gider. Host etkileşim mesafesini buradan ölçer; diğer oyuncular başın yukarı/aşağı dönüşünü görür.
- Etkileşim: istemci yalnızca istek yollar; oyun durumunu host değiştirir (docs/08).
- > **Öneri:** `PlayerId` ataması: oyuncuyu doğuran taraf (Networking) host'ta `PlayerAvatar.AssignPlayerId(...)` ile `SessionCoordinator`'ın kimliğini vermeli. Atanmadıysa geçici olarak FishNet bağlantı numarası kullanılır. Doğurma işi #6'nın sonraki adımında `Networking` ile konuşularak bağlanır.

## Prefab kurulumu (sonraki adım, Unity MCP ile)

`Prefabs/Player.prefab`:

- Kök: `NetworkObject` (Prediction açık, Prediction Type **Other**, Graphical Object = `Graphics`, Owner Smoothed Properties = **yalnızca Position**: bakış gecikmesin), `CharacterController` (yarıçap 0,3, boy 1,8), `PlayerMovement`, `PlayerInteractor`, `PlayerAvatar`, `PlayerInputReader` (`MrWasheeControls` atanır).
- `Graphics` (çocuk): greybox kapsül gövde (`_hiddenForOwner`), `Head` (`PlayerMovement._head`) → `Camera` + `AudioListener` (`_ownerOnlyComponents`) → `Fists` (`_ownerOnlyObjects`, `FistsView`, iki büyük küre/küp yumruk).
- `Data/PlayerConfig.asset`: `Assets > Create > MrWashee > Player > Player Config`.
- FishNet `DefaultPrefabObjects`'e Player prefab'ı eklenir.
- `Venue` sahnesinden `PreviewWalker` kalkar (Venue README'si de güncellenir).

## Veri (ScriptableObject)

- `PlayerConfig`: hız (yürü 3,5 / koş 6 / eğil 1,8 m/sn), zıplama, yerçekimi, boy ve göz yüksekliği, fare hassasiyeti, bakış sınırı, etkileşim mesafesi (2,2 m) ve host toleransı, yumrukların görsel hareketi. Hepsi **öneri**; son ayar oyun testinde. Yumruk gücü/bekleme/rol farkları `CombatConfig`'te (#16).

## Yayınladığı / dinlediği olaylar

`EventBus` olayı yok. Yerel C# olayları: `PlayerInteractor.FocusChanged` (UI ipucu), `FistsView.PunchReleased` (Combat).

## Testler

`Tests/` (EditMode): bakış sınırı ve yaw sarması, hareket (çapraz hız, koş, eğil, zıpla, düşüş sınırı, tavan altında kalkamama, aynı girdi = aynı sonuç), host mesafe doğrulaması, yumruk hareketi, `PlayerConfig` varsayılanları, Input Actions dosyasının action adları ve docs/21 tuşları.
