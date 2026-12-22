# Player

Birinci şahıs oyuncu: ağ senkronlu hareket, bakış, etkileşim (E) ve ekrandaki iki yumruk. Assembly: `MrWashee.Player`. Tasarım: [docs/21](../../../../docs/21-kontroller-ve-arayuz.md) (tuşlar), [docs/13](../../../../docs/13-kavga-fizik.md) (yumruk hissi, ağ), [docs/09](../../../../docs/09-ag.md) (FishNet tahmini).

> **Durum (#6, son adım):** Kod, EditMode testleri, `Prefabs/Player.prefab`, `Data/PlayerConfig.asset`, tut/fırlat altyapısı (`PlayerGrabber`, `GrabbableBody`), deneme prefab'ları (`TestInteractableCube`, `GrabbableCube`), `Testing/PlayerSandbox` deneme sahnesi ve oyuncu doğurma (`Spawning/PlayerSpawner`, `Venue` sahnesinde) var; `Venue`'de artık `PreviewWalker` yerine gerçek oyuncu doğuyor. **Henüz yok:** sersem NPC tutma (`Combat` #16).

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Input/MrWasheeControls.inputactions` | Tek Input Actions dosyası (docs/21). Map'ler: `Player`, `Device` (CCTV/kasa), `Menu`. Klavye + fare; action'lar gamepad eklenebilecek şekilde. |
| `Input/PlayerActions.cs` | Map ve action adları. Kodda tuş adı yazılmaz, bu sabitler kullanılır. |
| `Input/PlayerInputReader.cs` | Yerel oyuncunun girdisi. Fare kilitli değilken girdi sıfır. `Blocked` açıkken (oyuncu yerde, #16/#17) tüm girdi sıfır; sağ tık itme (`PushPressedThisFrame`). Geçici: Esc fareyi bırakır, sol tık geri kilitler (duraklat menüsü `UI` sistemine gelene kadar). |
| `Logic/PlayerMotor.cs` | Yürü/koş/eğil/zıpla/düş kuralları. Düz C#; aynı girdi + durum = aynı sonuç (tahmin için şart). |
| `Logic/LookMath.cs` | Fare → yaw/pitch, bakış yönü. |
| `Logic/InteractionReach.cs` | Host'un etkileşim mesafesi doğrulaması (cömert tolerans, docs/13). |
| `Logic/GrabRules.cs` | Tutma kuralları: tutulabilir mi (kütle, başkası tutuyor mu), el noktası, takılınca düşme, sahipliğin host'a dönüşü. |
| `Logic/ThrowMath.cs` | Fırlatma hızı (ağır eşya yavaş) ve host'un hız doğrulaması. |
| `Logic/FistMotion.cs` | Yumrukların görsel hareketi: bas = geri çekil (dolum), bırak = öne atıl; sırayla sağ/sol. |
| `Logic/FistGuard.cs` | Eller boşta aşağıda; vurunca/itince gard alır, birkaç saniye sonra iner. E'ye basınca sağ el uzanır. Süreler `PlayerConfig`'te. |
| `Data/PlayerConfig.cs` | Tüm ayarlanabilir sayılar (ScriptableObject). |
| `Network/PlayerMovement.cs` | FishNet `[Replicate]`/`[Reconcile]` ile tahminli hareket (`TickNetworkBehaviour`). Girdi: hareket, koş, eğil, zıpla, yaw, pitch. Durum: konum, dikey hız, eğilme. |
| `Network/PlayerInteractor.cs` | Bakılan `IInteractable`'ı bulur (`FocusChanged` olayı, UI ipucu için); E → `ServerRpc` → host mesafeyi ve `CanInteract`'ı doğrular → `Interact`. |
| `Network/PlayerAvatar.cs` | Oyuncunun `PlayerId`'si (host atar) ve "yerel oyuncu mu" ayarı: kamera/ses/yumruklar yalnızca yerelde, kendi gövdesi yerelde yalnızca gölge. |
| `Network/PlayerGrabber.cs` | Tut/fırlat (docs/13): E = tut, tutarken E = bırak, tutarken sol tık = fırlat. Tutarken E etkileşime, sol tık yumruğa gitmez. |
| `Network/GrabbableBody.cs` | Tutulabilir fizik eşyası (ya da ragdoll pelvisi; `GrabEnabled` / `PhysicsEnabled` kapıları, `IsMeleeWeapon`) (`NetworkObject` + `Rigidbody` + istemci yetkili `NetworkTransform`). Kim tutuyor (host yazar), fiziği kim simüle eder, sahipliğin dönüşü. |
| `Network/PlayerRaycast.cs` | Bakış ışını; oyuncunun kendi kapsülünü atlar (göz kapsülün içinde). |
| `View/FistsView.cs` | Ekrandaki iki el (model: yumruk, eşya tutarken kavrama; yürürken sallanır). `Characters` kurulumu bağlar. Yalnızca görsel; `PunchReleased(charge)` olayını `Combat` (#16) dinler. |
| `View/HandItemView.cs` | Elde görünen küçük eşya (barmenin bardağı, #168): kendi ekranında sağ elde, başkalarında karakterin elinde. `HandItems`'ı okur; modelleri `Kurulum/Bar görünüşü` bağlar. |
| `Testing/TestInteractableCube.cs` | Deneme küpü: E → host rengini değiştirir, herkes aynı rengi görür. Oyunun parçası değil. |
| `Testing/GrabbableCube.prefab` | Tutulup fırlatılabilen greybox deneme küpü (5 kg). |
| `Spawning/PlayerSpawner.cs` | `Venue` sahnesinde. Yalnızca host'ta: bir bağlantı mekanı yükleyince (FishNet `OnClientPresenceChangeEnd`) `Player` prefab'ını o bağlantıya doğurur, `PlayerAvatar.AssignPlayerId` ile oturum kimliğini verir, çamaşırhanedeki `PlayerSpawn_1..5` noktasına koyar. Ayrılan oyuncunun karakterini FishNet kaldırır; dönen yeniden doğar. |
| `Spawning/LocalPlaySession.cs` | `Venue` ağ oturumu olmadan açıldıysa ("Mekanı gez", editörde doğrudan Play) `Networking/Prefabs/LocalNetworkRoot` (Tugboat) ile yerel host kurar; aynı `PlayerSpawner` oyuncuyu doğurur. İlk ESC fareyi bırakır, fare serbestken ESC ana menüye döner. Lobiden gelindiyse bir şey yapmaz. |
| `Logic/SpawnSlots.cs` | Doğma noktası seçimi (düz C#): oyuncu sırası kendi noktasını alır, doluysa ilk boş nokta. |
| `Testing/PlayerSandbox.unity` + `PlayerSandboxBootstrap.cs` | Deneme sahnesi: Play'e basınca host açılır (Steam yerine Tugboat), oyuncu ve deneme eşyaları doğar. Multiplayer Play Mode'da ana Editor host olur, sanal oyuncular 127.0.0.1'e istemci olarak katılır (`Networking` `LocalMultiplayerTest`); her oyuncu yan yana doğar, eşyalar yalnızca host'ta bir kez doğar. Oyunun parçası değil. |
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
- `PlayerId` ataması: `PlayerSpawner` host'ta kimliği sahnedeki `ISessionDirectoryProvider`'dan (Networking'in `LobbyController`'ı) alır ve `PlayerAvatar.AssignPlayerId(...)` ile verir. Rehber yoksa (ağsız "Mekanı gez") FishNet bağlantı numarası kullanılır.
- > **Öneri (doğurma, docs'ta yok):** Oyuncu mekan yüklenince doğar, lobide karakter yoktur. Doğma noktası = oyuncu sırası (`PlayerId`, host 0 → `PlayerSpawn_1`); dolu ise ilk boş nokta. Karakter `Venue` sahnesine taşınıp öyle doğurulur.
- > **Öneri (ağsız gezinti):** "Mekanı gez" tek kişilik yerel host'tur (Tugboat, Steam yok); oturum ve rol servisi kurulmaz. Önceki lobiden kalmış durmuş `NetworkManager` varsa kaldırılır, yerel yönetici `DontDestroyOnLoad` değildir (ana menüye dönünce kendiliğinden gider).

## Tut / fırlat

> **Öneri (ağ):** docs/13 "tutulan eşya tutanın elinde (tahminli), fırlatılan eşya host fiziği" der; ilk sürüm şu yolu izler, oyun testinde gözden geçirilir:

- İstemci E'ye basınca eşyayı **hemen** eline alır (kinematik, gözün önündeki noktayı izler) ve host'a istek yollar.
- Host mesafeyi (`InteractionReach`, cömert tolerans), kütleyi ve başkasının tutmadığını doğrular, eşyanın **sahipliğini** tutana verir. Reddederse istemci eşyayı bırakır.
- Fiziği her an tek taraf simüle eder: eşyanın sahibi varsa sahibi, yoksa host. Diğerlerinde gövde kinematiktir, konumu `NetworkTransform` taşır.
- Fırlatmada sahip hızı yerelde uygular, host'a bildirir. Host hız çok yüksekse sahipliği hemen geri alır. Eşya durunca ya da süre dolunca sahiplik host'a döner.
- Sahiplik henüz gelmediyse (istekten hemen sonra) sol tık yok sayılır; bırakmak (E) her an olur.
- **Eşyanın üstüne çıkma yok:** tutulurken eşya ile **tüm oyuncuların** collider'ları (tutan ve diğerleri, CharacterController dahil) birbirine çarpmaz (`Physics.IgnoreCollision`, her makinede; katman ayarı değişmedi). Yoksa oyuncu tutulan eşyanın üstüne çıkar, eşya el noktasına döndükçe onu havaya taşır. Tutulan eşya oyuncuların içinden geçer. Bırakınca/fırlatınca her oyuncuyla çarpışma ayrı açılır (fırlatılan eşya uzaktaki oyuncuya çarpar): eşya o oyuncudan 0,15 m açılınca ya da 1,5 sn sonra çarpışma geri açılır (`GrabRules.ShouldRestoreHolderCollision`, sayılar `PlayerConfig`'te).
> **Öneri:** "Oyuncu tuttuğu eşyanın üstünde duruyorsa eşyayı bırak" yerine çarpışmayı kapatmayı seçtim: daha basit, ağda her makinede aynı sonuç, oyuncu eşyayı elinden düşürmeden aşağı bakabilir. Eşya tutulmaya başladıktan sonra oyuna giren oyuncu o tutuşta hariç tutulmaz (bir sonraki tutuşta tutulur).
- Tutan oyuncu çıkarsa eşya despawn olmaz (`NetworkObject` "Prevent Despawn On Disconnect"), host'a kalır.
- Sayılar (`PlayerConfig` > Tut / fırlat): tutma mesafesi 2,2 m, el uzaklığı 1,2 m, kopma 1,5 m, en ağır 40 kg, fırlatma 12 m/sn (5 kg'a kadar tam hız, ağır eşya orantılı yavaş, en az %35), host toleransı %25, sahiplik dönüşü 0,5-4 sn. Hepsi **öneri**.
- Henüz yok: sersem NPC'yi tutmak (`Combat` #16), elde eşyayla vurmak, tutarken taşıma hızı.

## Prefab kurulumu

`Prefabs/Player.prefab`:

- Kök: `NetworkObject` (Prediction açık, Prediction Type **Other**, Graphical Object = `Graphics`, Owner Smoothed Properties = **yalnızca Position**: bakış gecikmesin), `CharacterController` (yarıçap 0,3, boy 1,8), `PlayerMovement`, `PlayerInteractor`, `PlayerAvatar`, `PlayerInputReader` (`MrWasheeControls` atanır).
- `Graphics` (çocuk): greybox kapsül gövde (`_hiddenForOwner`), `Head` (`PlayerMovement._head`) → `Camera` + `AudioListener` (`_ownerOnlyComponents`) → `Fists` (`_ownerOnlyObjects`, `FistsView`, iki büyük küre/küp yumruk).
- `Data/PlayerConfig.asset`: `Assets > Create > MrWashee > Player > Player Config`.
- FishNet `DefaultPrefabObjects`'e Player prefab'ı eklenir.
- `Venue` sahnesinden `PreviewWalker` kalkar (Venue README'si de güncellenir). *(henüz yapılmadı)*
- Kökte ayrıca `PlayerGrabber` (Movement, InputReader, Camera bağlı); `PlayerInteractor._grabber` ve `FistsView._grabber` ona bağlı.
- Tutulabilir eşya: kökte `NetworkObject` (Prevent Despawn On Disconnect açık), `Rigidbody` (Interpolate), `NetworkTransform` (Client Authoritative, Component Configuration = Disabled), `GrabbableBody` (`PlayerConfig` bağlı). `DefaultPrefabObjects`'e eklenir.

## Veri (ScriptableObject)

- `PlayerConfig`: hız (yürü 3,5 / koş 6 / eğil 1,8 m/sn), zıplama, yerçekimi, boy ve göz yüksekliği, fare hassasiyeti, bakış sınırı, etkileşim mesafesi (2,2 m) ve host toleransı, yumrukların görsel hareketi. Hepsi **öneri**; son ayar oyun testinde. Yumruk gücü/bekleme/rol farkları `CombatConfig`'te (#16).

## Yayınladığı / dinlediği olaylar

`EventBus` olayı yok. Yerel C# olayları: `PlayerInteractor.FocusChanged` (UI ipucu), `FistsView.PunchReleased` (Combat), `PlayerGrabber.HeldChanged` (UI/Combat: elde ne var).

## Testler

`Tests/` (EditMode): doğma noktası seçimi (`SpawnSlotsTests`), bakış sınırı ve yaw sarması, hareket (çapraz hız, koş, eğil, zıpla, düşüş sınırı, tavan altında kalkamama, aynı girdi = aynı sonuç), host mesafe doğrulaması, yumruk hareketi, `PlayerConfig` varsayılanları, tutma kuralları (kütle, başkası tutuyor, el noktası, kopma, sahiplik dönüşü), fırlatma hızı ve host doğrulaması, Input Actions dosyasının action adları ve docs/21 tuşları.
