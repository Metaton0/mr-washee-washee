# Gang (Çete ve haraç)

3. gün mahallenin çetesi gelir, haraç ister: **öde** ya da **kavga et**. Assembly: `MrWashee.Gang`. Görev: #17.

Tasarım kaynağı: [docs/04](../../../../docs/04-sistemler.md#çete-ve-haraç), sayılar [docs/10](../../../../docs/10-denge.md#çete-gangconfig),
davranış [docs/11](../../../../docs/11-npc.md#çete), kavga [docs/13](../../../../docs/13-kavga-fizik.md#3-gün-çete-kavgası).

## Akış (host)

1. `DayEventTriggered(3, "gang_arrives")` gelince `GangArrived` yayınlanır. `GangController` lideri ve para zarfını tezgaha, çetecileri kapıya doğurur. Lider balonda haracı söyler (`gang.leader.demand`).
2. Tezgahta iki etkileşim (`GangChoiceTarget`): zarf **"Öde"** (`gang.prompt.pay`), lider **"Defol"** (`gang.prompt.refuse`). Lider `decisionSeconds` (30 sn) bekler; süre dolarsa ödeme reddedilmiş sayılır.
3. **Öde:** haraç kasadan alınır (`Treasury.Extract`, kalem `gang_protection`, gün sonu hesabında görünür). Para yetmezse ne varsa alınır. `GangResolved(Paid)`, lider "Haftaya görüşürüz" der.
4. **Kavga:** `GangFightStarted` + `BrawlHappened(Laundromat, 3, "gang")` (Suspicion 4. gün polisi buna bağlar). Çeteciler önce kavgacıya, sonra en yakın oyuncuya gider (`GangTargeting`), vurur; `hitsToKnockDownPlayer` vuruşta oyuncu yere düşer (`PlayerKnockedDown`, 3 sn, ölüm yok), sonra `PlayerGotUp`.
   - **Kazanma:** her çeteci dışarı atılır (`ThrownOut`, tip `gang`, `Combat` yayınlar). `GangResolved(FightWon)`, para gitmez.
   - **Kaybetme:** `fightTimeLimitSeconds` (90 sn) dolar ya da savaşan oyuncuların hepsi aynı anda yerde. Çete `fightLossTake` (900) alır, `GangResolved(FightLost)`.
5. Sonuç kayda yazılır; aynı karşılaşma bir daha gelmez. Çete `leaveSeconds` içinde çıkışa yürüyüp kaldırılır.

Haraç ve kayıp tutarı `PlayerScalingConfig.ExtortionBase` ile, çeteci sayısı `GangMembers` ile oyuncu sayısına göre ölçeklenir (5 oyuncu: 600/900, 3 çeteci).

## Kayıt

Anahtar `gang`: `{ "outcomes": { "day3_harac": "paid" | "fight_won" | "fight_lost" } }`. Kaynağı `GangController.Saveable`. İleriki günlerin dallanması bu sonuçtan okunur.

## Öneriler (tasarımda yok, onay bekliyor)

> **Öneri:** Oyuncu 2 çeteci vuruşunda yere düşer (`hitsToKnockDownPlayer`). Çeteci 1,4 m'den vurur, 1,2 sn arayla, vuruş 5 m/sn geri iter.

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
| `GangSaveable.cs` | Kayıt (`ISaveable`) ve sonuç id'leri (`GangOutcomeIds`). |
| `Data/GangConfig.cs` + `.asset` | Bütün sayılar (docs/10) ve `PlayerScalingConfig` bağı. |
| `Runtime/GangController.cs` | Sahne bağlayıcısı: `Bind(bus, treasury, roles, isHost)`; doğurur, balon cümleleri, kaldırır. |
| `Runtime/GangChoiceTarget.cs` | Tezgahtaki "Öde" / "Defol" nesnesi (`IInteractable`) ve liderin balonu. |
| `Runtime/GangMember.cs` | Çeteci: NavMesh ile kovalar, vurur; `INpcIdentity` (tip `gang`). |
| `Tests/` | EditMode testleri: üç sonuç, süre, düşürme, ölçek, kayıt, metinler. |

## Olaylar

Yayınlar (`Shared/Events/GangEvents.cs`): `GangArrived`, `GangFightStarted`, `GangResolved`, `PlayerKnockedDown`, `PlayerGotUp`; ayrıca `BrawlHappened` (büyüklük 3).
Dinler: `DayEventTriggered`, `DayEnded`, `ThrownOut`, `PlayerJoined`, `PlayerLeft`.

## Unity'de bağlama (yapıldı)

- `Prefabs/GangLeader` (koyu kırmızı kapsül + `GangChoiceTarget` Refuse + TMP balon), `GangPayEnvelope` (zarf + `GangChoiceTarget` Pay), `GangMember` (Customer prefab'ından: `CombatBody`/`Ragdoll`/pelvis `GrabbableBody`, `CustomerAgent` yerine `GangMember`; `NavMeshAgent` prefab'da kapalı, host `Setup`'ta açar). Üçü `DefaultPrefabObjects`'te.
- `DayCycle/Data/Day3.asset`: `gang_arrives`, açılıştan 240 sn sonra.
- `Venue`: `GangController` + `LeaderSpot` (tezgah önü), `PaySpot` (tezgah üstü), `MemberSpot_1..3` (kapı içi), `ExitSpot` (kapı dışı).
- Bağlama: oturum bağlayıcısı `Bind` çağırırsa o geçerli. Çağırmazsa (henüz yok; "Mekanı gez") host kendisi bağlanır: olay yolu `CustomerDirector.Bus`, kasa `_economy` (`EconomyConfig`) ile kurulur.
- Combat uyumu: `ThrownOut` kimliği `gang_<id>` (`BrawlAreas.NpcKey`), kavga `BrawlHappened(BrawlScale.Major, "laundromat")`. Dışarı atılan çeteci kalkınca kavgaya dönmez, `ExitSpot`'a yürür. Sendelerken/yerdeyken yürümez.
- Dene (host): `GangController.Director.Arrive()` → zarfa E (öde) ya da lidere E (defol) → güçlü yumrukla hepsini kapıdan at / herkes yere düşerse kayıp.

## Henüz yapılmayanlar

- **Machines:** "Makineleri devirebilirler" (docs/11) henüz yok.
- **Oturum bağlayıcısı:** tek `Treasury`'yi tüm sistemlere veren ortak `Bind` henüz yok (şimdilik her sistem kendi kasasını kurar).
