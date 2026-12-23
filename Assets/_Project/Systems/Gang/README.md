# Gang (Çete ve haraç)

3. gün mahallenin çetesi gelir, haraç ister: **öde** ya da **kavga et**. Assembly: `MrWashee.Gang`. Görev: #17.

Tasarım kaynağı: [docs/04](../../../../docs/04-sistemler.md#çete-ve-haraç), sayılar [docs/10](../../../../docs/10-denge.md#çete-gangconfig),
davranış [docs/11](../../../../docs/11-npc.md#çete), kavga [docs/13](../../../../docs/13-kavga-fizik.md#3-gün-çete-kavgası).

## Akış (host)

1. `DayEventTriggered(3, "gang_arrives")` gelince `GangArrived` yayınlanır. `GangController` lideri ve çetecileri sokakta doğurur; kapıdan yürüyüp girerler. Lider (`GangLeader`) tezgahın kapıya yakın boş ucuna yürür, sol elini tezgaha dayar; o zaman balonda haracı söyler (`gang.leader.demand`) ve para zarfı tezgaha konur. Çeteciler kapının içinde bekler.
2. Tezgahta iki etkileşim (`GangChoiceTarget`): zarf **"Öde"** (`gang.prompt.pay`), lider **"Defol"** (`gang.prompt.refuse`). Lider `decisionSeconds` (30 sn) bekler (süre sözünü söyleyince başlar); süre dolarsa ödeme reddedilmiş sayılır.
3. **Öde:** haraç kasadan alınır (`Treasury.Extract`, kalem `gang_protection`, gün sonu hesabında görünür). Para yetmezse ne varsa alınır. `GangResolved(Paid)`, lider "Haftaya görüşürüz" der, zarfı sağ eliyle alıp çıkar.
4. **Kavga:** `GangFightStarted` + `BrawlHappened(Laundromat, 3, "gang")` (Suspicion 4. gün polisi buna bağlar). Çeteciler önce kavgacıya, sonra en yakın oyuncuya gider (`GangTargeting`), vurur; `hitsToKnockDownPlayer` vuruşta oyuncu yere düşer (`PlayerKnockedDown`, 3 sn, ölüm yok), sonra `PlayerGotUp`.
   - **Kazanma:** her çeteci pes edene kadar (`throwOutsToBeat`) dışarı atılır (`ThrownOut`, tip `gang`, `Combat` yayınlar). `GangResolved(FightWon)`, para gitmez.
   - **Kaybetme:** `fightTimeLimitSeconds` (90 sn) dolar ya da savaşan oyuncuların hepsi aynı anda yerde ve kalkma hakkı (`standUpChances`) bitmiş. Çete `fightLossTake` (900) alır, `GangResolved(FightLost)`.
5. Sonuç kayda yazılır; aynı karşılaşma bir daha gelmez. Çete `leaveSeconds` içinde çıkışa yürüyüp kaldırılır.

Haraç ve kayıp tutarı `PlayerScalingConfig.ExtortionBase` ile, çeteci sayısı `GangMembers` ile oyuncu sayısına göre ölçeklenir (5 oyuncu: 600/900, 3 çeteci).

## Kayıt

Anahtar `gang`: `{ "outcomes": { "day3_harac": "paid" | "fight_won" | "fight_lost" } }`. Kaynağı `GangController.Saveable`. İleriki günlerin dallanması bu sonuçtan okunur.

## Öneriler (tasarımda yok, onay bekliyor)

> **Öneri:** Oyuncu 3 çeteci vuruşunda yere düşer (`hitsToKnockDownPlayer`). Çeteci 1,4 m'den vurur, 1,2 sn arayla, vuruş 5 m/sn geri iter. Yumruk başladıktan 0,45 sn sonra iner (`windupSeconds`); bu arada geri çekilen oyuncu kurtulur, çeteciye vuran yumruğu keser. Yumruk inerken eli oyuncunun göğsündedir (`punchPoint`).

> **Öneri (#187):** Lider tezgaha `leaderWalkSeconds` (10 sn) içinde varamazsa (yolu kapalı) sözünü olduğu yerden söyler; oyun takılmaz.

> **Öneri (#172):** Savaşanların hepsi aynı anda yere düşünce kavga iki kez bitmez, oyuncular 3 sn sonra kalkıp sürdürür (`standUpChances`); üçüncüde kaybedilir. Tek oyuncu ilk düşüşte kaybetmesin diye.

> **Öneri (#172):** Dışarı atılan çeteci bir kez hırslanıp daha hızlı geri döner, ikinci atılışta pes eder (`throwOutsToBeat`, `comebackSpeedMultiplier`). Her atılış docs/10'daki "dışarı atıldı" şüphesini ayrıca ekler.

> **Öneri:** Gün karar verilmeden biterse haraç ödenmiş, kavga sürerken biterse kavga kaybedilmiş sayılır.

> **Öneri:** "Öde" tezgaha konan para zarfıyla, "Defol" liderle konuşarak seçilir; ikisini de herkes seçebilir (rol fark etmez). Lider kavgaya girmez, tezgahta bekler; çeteci sayısı docs/10 tablosundaki sayıdır.

> **Öneri:** Kavga sırasında katılan oyuncu kavgaya girer; ayrılan oyuncu sayılmaz (kalanların hepsi yerdeyse kavga kaybedilir).

> **Öneri:** Kayıp tutarı da haraç gibi oyuncu sayısıyla ölçeklenir.

## Dosyalar

| Dosya | Ne işe yarar |
|---|---|
| `GangSettings.cs` | Sayılar (düz C#) ve `GangScale` (oyuncu sayısı ölçeği). |
| `GangPhase.cs` | `Idle` / `Deciding` / `Fighting` / `Done`. |
| `GangDirector.cs` | Mantık (düz C#, yalnızca host): geliş, öde, kavga, kazanma/kaybetme, oyuncu düşürme, gün sonu. |
| `GangTargeting.cs` | Çetecinin hedefi: önce kavgacı, sonra en yakın, yerdekine vurmaz. |
| `GangSwing.cs` | Yumruğun zamanı (el, vuruşun indiği anda hedeftedir) ve değdiği yer: oyuncunun göğsü, makinenin ön yüzü; makinenin önünde durulacak yer (düz C#, #187). |
| `GangSaveable.cs` | Kayıt (`ISaveable`) ve sonuç id'leri (`GangOutcomeIds`). |
| `Data/GangConfig.cs` + `.asset` | Bütün sayılar (docs/10) ve `PlayerScalingConfig` bağı. |
| `Runtime/GangController.cs` | Sahne bağlayıcısı: `Bind(bus, treasury, roles, isHost)`; doğurur, balon cümleleri, kaldırır. |
| `Runtime/GangChoiceTarget.cs` | Tezgahtaki "Öde" / "Defol" nesnesi (`IInteractable`) ve liderin balonu. |
| `Runtime/GangLeader.cs` | Lider: tezgaha yürür, elini dayar, ödenince zarfı alır, çıkar. Yürüten host, eller her makinede. |
| `Runtime/GangMember.cs` | Çeteci: kapıdan girer, yerinde bekler, NavMesh ile kovalar, vurur; `INpcIdentity` (tip `gang`). |
| `Editor/GangSetup.cs` | Kurulum: menü `MrWashee/Kurulum/Cete`. Lider prefab'ının yürüyüşü, tezgahtaki `LeaderSpot` ve `PaySpot`. |
| `Tests/` | EditMode testleri: üç sonuç, süre, düşürme, ölçek, kayıt, metinler; yumruğun zamanı ve yeri (`GangSwingTests`), sahnede liderin ve zarfın yeri (`GangSpotsTests`), makine yerlerinin bulunması (`GangMachineSlotsTests`). |

## Olaylar

Yayınlar (`Shared/Events/GangEvents.cs`): `GangArrived`, `GangFightStarted`, `GangResolved`, `PlayerKnockedDown`, `PlayerGotUp`; ayrıca `BrawlHappened` (büyüklük 3).
Dinler: `DayEventTriggered`, `DayEnded`, `ThrownOut`, `PlayerJoined`, `PlayerLeft`.

## Unity'de bağlama (yapıldı)

- `Prefabs/GangLeader` (`GangLeader` + `NavMeshAgent` + `GangChoiceTarget` Refuse + TMP balon), `GangPayEnvelope` (zarf + `GangChoiceTarget` Pay), `GangMember` (Customer prefab'ından: `CombatBody`/`Ragdoll`/pelvis `GrabbableBody`, `CustomerAgent` yerine `GangMember`; `NavMeshAgent` prefab'da kapalı, host `Setup`'ta açar). Üçü `DefaultPrefabObjects`'te.
- `DayCycle/Data/Day3.asset`: `gang_arrives`, açılıştan 240 sn sonra.
- `Venue`: `GangController` + `LeaderSpot` (tezgahın kapıya yakın ucu; sıranın başındaki müşteriye değmez), `PaySpot` (tezgah üstünün boş yeri), `MemberSpot_1..3` (kapı içi), `ExitSpot` (kapı dışı; çete buradan gelir, buradan gider). İlk ikisini `MrWashee/Kurulum/Cete` koyar.
- Bağlama: oturum bağlayıcısı (`Session/VenueSession`, #101) `Bind(bus, treasury, roles, isHost)` çağırır; kasa oturumun tek kasasıdır, `GangSaveable` kayda oradan katılır. Kendi kendine bağlanma yok.
- Combat uyumu: `ThrownOut` kimliği `gang_<id>` (`BrawlAreas.NpcKey`), kavga `BrawlHappened(BrawlScale.Major, "laundromat")`. Dışarı atılan çeteci kalkınca kavgaya dönmez, `ExitSpot`'a yürür. Sendelerken/yerdeyken yürümez.
- Dene (host): `GangController.Director.Arrive()` → zarfa E (öde) ya da lidere E (defol) → güçlü yumrukla hepsini kapıdan at / herkes yere düşerse kayıp.

## Makine devirme (#132)

docs/11: kavgada adamlar makineleri devirebilir, her devrilen makine bozuk olur (çamaşırhanecinin işi). `GangWrecking` (düz C#, host) kavga başlayınca `firstKnockDelaySeconds` (12) sonra bir "devirme görevi" açar; ilk isteyen çeteci (`GangMember`) görevi alır, hedef makinenin (`MachineSlot_N`, makine sırası N-1; açık sahnelerin hepsinde aranır) önünde `machineStand` (0,95 m) uzağa yürür, durur ve yumruklar; yumruk makineye değdiği an makine devrilir (Machines `IKnockableMachines.TryKnockOver`). Önünde müşteri duruyorsa `machineSide` (0,6 m) yanından vurur. Yolu kapanırsa en fazla `knockRange` (1,25 m) uzaktan uzanır. Sonraki görev `knockIntervalSeconds` (25) sonra; bir kavgada en fazla `maxKnocksPerFight` (2). Çeteci `knockJobTimeoutSeconds` (15) içinde varamazsa (dövülüyor, yol kapalı) ya da dışarı atılırsa görev bırakılır. Kavga bitince devirme durur. Bağlama: oturum (`VenueSession`) `GangController.UseMachines(makineler)` çağırır.

> **Öneri:** Sayılar yukarıdaki gibi (GangConfig "Makine devirme"). Boştaki makine yıkayana tercih edilir, sonra sıra numarası küçük olan. Görevdeki çeteci oyunculara vurmaz; makine tek yumrukta devrilir.
