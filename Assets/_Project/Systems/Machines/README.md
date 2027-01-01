# Machines

Paravan çamaşırhanenin çamaşır makineleri: çalışma / bozulma / tamir ve çamaşırhane geliri. Assembly: `MrWashee.Machines`. Tasarım: [docs/02](../../../../docs/02-roller.md#1-çamaşırhaneci-kapı), sayılar: [docs/10](../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig).

> **Durum (#13):** Makine mantığı, ayar dosyası, bağlayıcı ve etkileşim bileşeni var. Sahneye/Venue prefab'ına yerleştirme, ağ senkronu ve Customers entegrasyonu aşağıda.

## İçerik

| Dosya                                   | Ne işe yarar                                                                                                                  |
| --------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| `LaundromatMachines.cs`                 | Makineler (düz C#): durum, yıkama, bozulma zarı, tamir, ücret. `Shared.ILaunderingMachines`'i (aklama yükü dahil) uygular. Yalnızca host değiştirir. |
| `MachineRoles.cs`                      | Tamir süresi çarpanı: çamaşırhaneci ×1, yerine geçen barmen `StandInRepairScale` (#133). |
| `MachineStatus.cs`                      | `Idle`, `Washing`, `Broken`, `Repairing`.                                                                                     |
| `MachineRules.cs`                       | Kurallar (düz C#). `MachineConfig.CreateRules(EconomyConfig)` üretir.                                                         |
| `Data/MachineConfig.cs`+`.asset`        | Sayılar (docs/10): 3 makine (geliştirmeyle en fazla 4), 1. gün 2'si bozuk, yıkama 60 sn, bozulma %8, tamir 8 sn (çamaşırhanecinin yerine barmen tamir ederse ×1,5 = 12 sn, `StandInRepairScale`, docs/10). Ücret `EconomyConfig.LaundryFee`. |
| `Runtime/MachinesController.cs`         | Oturuma bağlar (`Bind(bus, treasury, isHost, seed, roles)`), host'ta `Tick`.                                                  |
| `Runtime/LaundryMachineInteractable.cs` | Makinedeki `IInteractable` (`NetworkBehaviour`): bozuk makineye E → tamir (herkes; çamaşırhaneci olmayan ×1,5 sürede, rol kilidi yok: docs/02); boş makineye herkes E → aklama yükü (`MachinesController.LaunderAction`, #20). "Tamir edilebilir" ve "boş" durumları host'tan `SyncVar` ile gelir; istemci ipucunu buna göre gösterir. |
| ↳ tamir görünüşü (#218)                 | Tamir edeni host `SyncVar` ile herkese yazar; makine, tamir sürerken onu ve cıvatanın yerini `HandWork`'e (Shared) bildirir. Anahtarı `Player` gösterir. |
| `Runtime/LaundrySpin.cs`, `DrumTumble.cs` | Yıkayan makinenin camında dönen çamaşır ve köpük (#218): `LaundromatMachines.GetLaundry` → `SyncVar`. Elektrik gidince durur, aklama yükünde görünmez (dönen parayı `Laundering` gösterir). Makine kıpırdamaz (karar, Ferhat 2027-01-01). Yalnızca görünüş; sayılar `MachineConfig` > `Tumble`. |
| `Art/Laundry_Tumble.fbx`                | Çamaşır ve köpük parçaları; `Art/~Source/donen_camasir.py` ile üretildi. |
| `Tests/`                                | EditMode testleri.                                                                                                            |

## Sahnede (#26)

- `Venue`'de `Machines` (`MachinesController`) ve `LaundryMachine_1..3` (`Prefabs/LaundryMachine.prefab`, çamaşırhanedeki ilk üç makinenin üstünde). Prefab: `NetworkObject` + `LaundryMachineInteractable` + makineden biraz büyük çarpıştırıcı (bakınca önce bu vurulur) + bozukken yanan kırmızı levha (`BrokenSign`). İpucu `machines.prompt.repair` ("E · Tamir et").
- Oturum bağlayıcısı `Bind` eder ve makineleri Customers'a verir (`CustomerDirector.UseMachines`): dolu, bozuk ya da tamirdeki makineye müşteri gönderilmez, çalışan makine yoksa çamaşır müşterisi sırada bekler. Yıkama müşterinin gönderildiği makinede başlar (`CustomerRouted.SlotIndex`).

## Yeni çamaşır makinesi (#126)

docs/10: "Yeni çamaşır makinesi, 350 ₺, 2. gün sonu, +1 makine (çamaşır + aklama)". `LaundromatMachines` `Shared.IExpandableMachines`'i uygular: host'ta `TryAddMachine()` bir makine ekler (boşta başlar, sırası eski `Count`), `MaxMachines`'e (`MachineConfig._maxMachines`, 4) ulaşınca `false`. Satın almayı Upgrades yapar (`UpgradeEffect.LaundryMachine`); kayıttan devamda Upgrades makineyi yeniden ekler, Machines'in kendi kaydı yok. İstemcide `ApplySnapshot` host'un makine sayısına büyür.

- `Venue`'de `LaundryMachine_4` (`MachineSlot_4`, `_machineIndex` 3) hep durur; makine kurulmadan `Count` 3 olduğu için etkileşime kapalıdır, müşteri de gönderilmez (Customers `MachineAvailable`).
- > **Öneri:** Alınmadan önce 4. yerdeki greybox makine (`Venue_Laundromat/Placeholders/Machine_4`) yine görünür; "kurulmadı" görüntüsü (gizleme, örtü) tasarımda yok, Venue işi.

## Olaylar

Dinlenen (host): `DayStarted` (1. gün: ilk 2 makine bozuk), `CustomerRouted` (`Destination == Machine` → yalnızca ayrılan boş makinede yıkama başlar, yeri olmayan müşteri gelir getirmez. Self serviste `MachineConfig` ücret payı uygulanır (docs/10)).

> **Öneri (docs/30, #191):** `PowerChanged`: elektrik yokken yıkama durur, kalan süresi korunur; tamir sürer. `event.machine_leak`: yıkayan bir makine (yoksa boştaki) bozulur; tek çalışan makineye dokunmaz.

Yayınlanan (`Shared/Events/MachineEvents.cs`): `LaundryWashed { MachineIndex, CustomerId }`, `MachineBroke { MachineIndex }`, `MachineRepaired { MachineIndex, RepairedBy }`, `LaunderLoadFinished { MachineIndex, LoadId }`.

## Aklama yükü (#20)

`Laundering` boş ve çalışan makineye `TryStartLaunderLoad(index, loadId, durationScale)` ile yük koyar. Yük dönerken makine `Washing` durumundadır ve çamaşır müşterisine verilmez; süre yıkama süresi × `durationScale` (barmen yerine geçince ×1,5). Bitince ücret alınmaz, `LaundryWashed` yerine `LaunderLoadFinished` yayınlanır; bozulma zarı yine atılır. `EndLaunderLoad` yükü olaysız bitirir (gün sonu). Para makineye çuvalla girer (`Laundering`); eli boş bakana ipucu `machines.launder.info` ("Önce kasadan para çuvalı al"). `IsFree` / `IsLaundering` her makinede okunur.

**Devirme (#132, docs/11 "Çete"):** `TryKnockOver(index)` (Shared `IKnockableMachines`) çalışan makineyi bozar, `MachineBroke` yayınlar; çamaşırhaneci normal tamir eder. Bozuk ya da tamirdeki makine devrilmez. Çete kavgasında Gang çağırır.

> **Öneri:** Makine yıkarken devrilirse yıkama hemen biter (çamaşır ücreti ya da aklama yükü kaybolmaz), sonra bozulur. Bedeli tamirdir; müşteri ya da kasiyer tarafında yarım iş kalmaz.

## Kurallar

- **Bozuk makine yıkama almaz, gelir üretmez.** Ücret yıkama **başlarken** kasaya **temiz** girer (`laundry_fee`; oyun testi, Efe 2026-12-27: müşteri makineye gönderilirken öder). Yıkama bitince bozulma zarı atılır.
- Bozulma zarı `RunSeed.Derive("Machines")`; aynı tohum aynı bozulmaları üretir.
- Makine sırası 0'dan: Venue'daki `MachineSlot_N` için `N-1`.
- > **Öneri:** docs/10 makine sayısını ve 1. gün bozukları `DayDefinition`'a yazıyor; DayCycle'a dokunmamak için şimdilik `MachineConfig`'te.
- > **Öneri:** Siparişle gelen deterjan varken müşteri yıkaması `MachineConfig` > `_detergentBonus` kadar fazla kazandırır (`UseSupplies`, [docs/26](../../../../docs/26-mekan-ve-siparis.md#sarf-malzemeleri)). Aklama yükü deterjan harcamaz.
- > **Öneri:** docs/10 "çamaşırhaneci basılı tutar" diyor; oyuncu sistemi tek basış taşıdığı için E tamiri başlatır, 8 sn sonra makine çalışır.

## Henüz yapılmayanlar (başka görevler)

- **Şüphe:** "Normal çamaşır müşterisi hizmet aldı −0,5" Machines'te değil, Suspicion'da: `IncidentWatch` normal çamaşır müşterisi hizmet alıp çıkınca `SuspicionIncident(LaundryCustomerServed)` yayınlar. Bkz. [Suspicion README](../Suspicion/README.md).
- **Makine durumunun istemciye taşınması:** istemci yalnızca "tamir edilebilir" bilgisini (`SyncVar`) alır; yıkıyor/boş durumu (`SnapshotReady`) henüz gitmiyor (istemcide gösteren bir şey yok).
