# Combat

Kavga ve dışarı atma (#16): yumruk, güçlü yumruk, itme, elde eşyayla vuruş, NPC'nin sendelemesi, yere düşmesi (ragdoll), kalkması, tutulup kapıdan atılması. Assembly: `MrWashee.Combat`. Tasarım: [docs/13](../../../../docs/13-kavga-fizik.md), kavgacı rolü [docs/02](../../../../docs/02-roller.md).

## Oyunda

| Tuş | Ne yapar |
| --- | -------- |
| Sol tık | Yumruk: NPC'yi iter ve sendeletir. Kavgacı 2, diğer roller 4 yumrukta yere serer. |
| Sol tık basılı tut, bırak | Güçlü yumruk: dolunca NPC ragdoll olup uçar (kavgacıda 2 kat). |
| Sağ tık | İtme: hasarsız iter. Takım arkadaşına yumruk da itme de yalnızca iter. |
| E (yerdeki NPC'ye) | Yakasından tut, taşı. Tutulan NPC kalkmaz. |
| Tutarken sol tık | Fırlat. Kapının dışına düşen NPC dışarı atılmış sayılır, kalkıp gider. |
| Elde sopa/şişe + sol tık | Eşyayla vuruş (yumruktan sert). Şişe ilk vuruşta kırılır. |
| Eşyaya sol / sağ tık | Serbest eşya savrulur. Yumruk ve sopa yeterince sertse kırar (Props), itme kırmaz. |

## İçerik

| Dosya | Ne işe yarar |
| ----- | ------------ |
| `Logic/Combatant.cs` | NPC'nin kavga durumu (düz C#): `Standing → Staggered / Down → GettingUp → Standing`, sersemlik sayacı, vuruş sonucu (`HitResult`). |
| `Logic/CombatSettings.cs` | Ayar değerleri: genel (`CombatSettings`) ve role göre (`RoleCombatSettings`: yere sermek için yumruk, dolum süresi, savurma çarpanı, bekleme). |
| `Logic/CombatRules.cs` | Kapının dışında mı, kavga nerede (çamaşırhane / gazino / sokak), bekleme süresi doğrulaması. |
| `Logic/HitTargeting.cs` | Vuruşun hangi hedefe değeceği (düz C#): nişan alınan önce gelir, eşyanın hemen arkasındaki kişi eşyanın yerine vurulur. |
| `Data/CombatConfig.cs` + `.asset` | Tüm sayılar (ScriptableObject): roller, menzil, savurma hızları, yerde kalma, his (donma, sarsıntı). |
| `Runtime/CombatBody.cs` | NPC kökünde (`NetworkBehaviour`). Kararı host verir; durum `SyncVar`. Sendeleme NavMesh üzerinde kısa itme, yere düşme ragdoll + savrulma. Müşteride `CustomerAgent`, diğer NPC'lerde (çeteci) doğrudan `NavMeshAgent` durur/devam eder; kimlik `INpcIdentity`'den. |
| `Runtime/Ragdoll.cs` | Greybox ragdoll: pelvis + gövde, baş, kollar, bacaklar (`CharacterJoint`). Ayaktayken kinematik; ragdoll'da uzuvlar her makinede yerelde simüle edilir. Yakasından tutulurken göğüs dik durur (`HoldUp`); fırlatılınca bütün parçalar aynı hızla uçar (`LetGo`). |
| `Runtime/DizzyRing.cs`, `Logic/DizzyOrbit.cs` | Yerdeki ve kalkan NPC'nin başında dönen plastik ördekler ve soluk sarı çizgi (#218). Her makinede yerel, ağa bir şey gitmez; sayılar `CombatConfig` > `Dizzy`. |
| `Art/Dizzy_Duck.fbx`, `Art/Dizzy_Line.mat` | Ördek (gizli zilin ördeğinden, `Art/~Source/sersem_ordek.py`) ve çizginin malzemesi. |
| `Runtime/PlayerCombat.cs` | Oyuncu prefab'ında. İstemci vuruşu hemen hisseder, host menzil/bekleme/rolü doğrular ve uygular. Yumruğun ve itmenin değdiği yeri ellere (`FistsView`) ve karaktere (`CharacterView.Strike`) verir, öteki oyunculara yollar. Oyuncu yere düşünce (`PlayerKnockedDown`) girdi kapanır, karakteri sırtüstü yatar, elindeki öne savrulur; `PlayerGotUp` ile kalkar. |
| `Runtime/CombatFeel.cs` | Yalnızca yerel oyuncuda: kısa vuruş donması + küçük kamera sarsıntısı (tam ekran flaş yok); yerdeyken kamera yumuşakça yere iner. |
| `Runtime/MeleeItem.cs` | Elde vurulan eşya; `BreaksOnHit` (şişe). Aynı nesnede `GrabbableBody` "Is Melee Weapon" açık olmalı. |
| `Prefabs/TestBat.prefab`, `TestBottle.prefab` | Greybox deneme sopası ve şişesi (`Venue` > `TestProps`). |
| `Tests/` | EditMode testleri (`MrWashee.Combat.Tests`). |

## Ağ (docs/13)

- Vuruş: istemci hedefi kendi bulur, hissi hemen oynatır, `ServerRpc` ile ister. Host menzili (cömert tolerans), bekleme süresini ve rolü (`IRoleService`) doğrular.
- Dünyadan düşme (#177): parçaların hızı ve ayrılma itmesi sınırlıdır; beden yine de `LostDrop` m aşağı düşerse host onu yere serildiği yere geri getirir, oradan kalkar.
- Ragdoll'da yalnızca pelvis ağda gider (istemci yetkili `NetworkTransform`, sahipsizken host). Uzuvları her makine yerelde simüle eder.
- NPC kökünün `NetworkTransform`'u sunucu yetkili: pelvis tutulurken sahiplik oyuncuya geçse de kökü host yürütür.
- Tutma/fırlatma `Player`'ın `GrabbableBody`'si (pelvisteki), yani eşyalarla aynı kurallar.

- Eşyaya vuruş: hedef `IHittable` (Shared; `BreakableProp` uygular) ya da serbest bir `GrabbableBody`. Hasarı host `IHittable.ServerHit` ile verir, savurmayı `GrabbableBody.ServerPush` yapar. Ses `PlayerCombat.PropHitShown`'dan gelir (her makinede).
- Host istemciye güvenmez: menzil, bekleme süresi, elindeki eşya, hedefin vurulabilir ve görünür olması host'ta yeniden denetlenir. Dolum süresi son vuruştan beri geçen süreyle sınırlanır.
- Hedef seçimi: yumruk kalın bir ışındır; kenardaki duvara ya da tezgaha sürtünmesi vuruşu yutmaz, yalnızca gözle hedef arasına giren engel keser.

## Olaylar

Yalnızca host yayınlar, `CustomerDirector.Bus` üzerinden (tanımlar `Shared/Events/SuspicionEvents.cs`):

- `BrawlHappened(BrawlScale.Small, yer)`: her hasarlı vuruşta. Yer `laundromat` / `casino` / `street`.
- `ThrownOut(npcId)`: kapının dışına düşen NPC. Kimlik `tip_id` (ör. `persistent_12`, `gang_5`).

Müşteri ayrıca akışta `ThrownOut` ya da `Assaulted` (dövülen sıradan müşteri kalkınca küsüp gider) nedeniyle çıkar.

Dinlenenler: `PlayerKnockedDown` / `PlayerGotUp` (#17 çete).

## Unity'de bağlama

- `Customer.prefab`: kökte `CombatBody` + `Ragdoll`; `Pelvis` (Rigidbody + BoxCollider + `GrabbableBody` + `NetworkTransform`) ve altında `Chest`, `Head`, `ArmL/R`, `LegL/R`.
- `Player.prefab`: `PlayerCombat` + `CombatFeel` (kamera, yumruklar, `CombatConfig` atanmış).
- Yeni NPC tipi kavgaya girsin: kökte `CombatBody` + `Ragdoll`, pelviste `GrabbableBody` + `NetworkTransform`; müşteri değilse kökte `INpcIdentity` uygulayan bir bileşen.

> **Öneri:** Ayarlar docs/13'teki hisse göre. Değiştirmek için `Data/CombatConfig.asset`.

## Kim yaptı (#140)

Gün sonu gazetesi (docs/27) için: `PlayerCombat` vuranın oyuncu kimliğini `CombatBody.ServerHit(..., by)`'a verir. Yere serince `NpcKnockedDownBy`, dışarı atılınca `NpcThrownOutBy` yayınlanır (var olan `ThrownOut` aynen). Atan: şu an ya da yakın zamanda tutan/fırlatan, yoksa son vuran; pencere `CombatConfig.AttributionWindowSeconds` (10 sn). `CombatBody` `IPlayerAttributable`'dır: savrulan NPC'nin kırdığı eşya da onu savurana yazılır.

Geri dönen çeteci (#172): `CombatBody.AllowThrowOutAgain()` (host) gövdenin yeniden `ThrownOut` yayınlayabilmesini sağlar; `Gang` çağırır.
