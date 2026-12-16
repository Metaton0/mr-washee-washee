# Machines

Paravan çamaşırhanenin çamaşır makineleri: çalışma / bozulma / tamir ve çamaşırhane geliri. Assembly: `MrWashee.Machines`. Tasarım: [docs/02](../../../../docs/02-roller.md#1-çamaşırhaneci-kapı), sayılar: [docs/10](../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig).

> **Durum (#13):** Makine mantığı, ayar dosyası, bağlayıcı ve etkileşim bileşeni var. Sahneye/Venue prefab'ına yerleştirme, ağ senkronu ve Customers entegrasyonu aşağıda.

## İçerik

| Dosya                                   | Ne işe yarar                                                                                                                  |
| --------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| `LaundromatMachines.cs`                 | Makineler (düz C#): durum, yıkama, bozulma zarı, tamir, ücret. `Shared.ILaundryMachines`'i uygular. Yalnızca host değiştirir. |
| `MachineStatus.cs`                      | `Idle`, `Washing`, `Broken`, `Repairing`.                                                                                     |
| `MachineRules.cs`                       | Kurallar (düz C#). `MachineConfig.CreateRules(EconomyConfig)` üretir.                                                         |
| `Data/MachineConfig.cs`+`.asset`        | Sayılar (docs/10): 3 makine, 1. gün 2'si bozuk, yıkama 60 sn, bozulma %8, tamir 8 sn. Ücret `EconomyConfig.LaundryFee`.       |
| `Runtime/MachinesController.cs`         | Oturuma bağlar (`Bind(bus, treasury, isHost, seed, roles)`), host'ta `Tick`.                                                  |
| `Runtime/LaundryMachineInteractable.cs` | Makinedeki `IInteractable` (`NetworkBehaviour`): bozuk makineye E → tamir (yalnızca çamaşırhaneci ya da yerine geçebilen). "Tamir edilebilir" durumu host'tan `SyncVar` ile gelir; istemci ipucunu buna göre gösterir. |
| `Tests/`                                | EditMode testleri.                                                                                                            |

## Sahnede (#26)

- `Venue`'de `Machines` (`MachinesController`) ve `LaundryMachine_1..3` (`Prefabs/LaundryMachine.prefab`, çamaşırhanedeki ilk üç makinenin üstünde). Prefab: `NetworkObject` + `LaundryMachineInteractable` + makineden biraz büyük çarpıştırıcı (bakınca önce bu vurulur) + bozukken yanan kırmızı levha (`BrokenSign`). İpucu `machines.prompt.repair` ("E · Tamir et").
- Oturum bağlayıcısı `Bind` eder ve makineleri Customers'a verir (`CustomerDirector.UseMachines`): bozuk ya da tamirdeki makineye müşteri gönderilmez, çalışan makine yoksa çamaşır müşterisi sırada bekler. Yıkama müşterinin gönderildiği makinede başlar (`CustomerRouted.SlotIndex`).

## Olaylar

Dinlenen (host): `DayStarted` (1. gün: ilk 2 makine bozuk), `CustomerRouted` (`Destination == Machine` → boş ve çalışan ilk makinede yıkama başlar).

Yayınlanan (`Shared/Events/MachineEvents.cs`): `LaundryWashed { MachineIndex, CustomerId }`, `MachineBroke { MachineIndex }`, `MachineRepaired { MachineIndex, RepairedBy }`.

## Kurallar

- **Bozuk makine yıkama almaz, gelir üretmez.** Yıkama bitince ücret kasaya **temiz** girer (`laundry_fee`), sonra bozulma zarı atılır (bozulsa da o yıkamanın ücreti alınır).
- Bozulma zarı `RunSeed.Derive("Machines")`; aynı tohum aynı bozulmaları üretir.
- Makine sırası 0'dan: Venue'daki `MachineSlot_N` için `N-1`.
- > **Öneri:** docs/10 makine sayısını ve 1. gün bozukları `DayDefinition`'a yazıyor; DayCycle'a dokunmamak için şimdilik `MachineConfig`'te.
- > **Öneri:** docs/10 "çamaşırhaneci basılı tutar" diyor; oyuncu sistemi tek basış taşıdığı için E tamiri başlatır, 8 sn sonra makine çalışır.

## Henüz yapılmayanlar (başka görevler)

- **Şüphe:** "Normal çamaşır müşterisi hizmet aldı −0,5" için `LaundryWashed` sonrası `SuspicionIncident` yayını, #18 (`SuspicionEvents`) `main`'e girince eklenecek.
- **Makine durumunun istemciye taşınması:** istemci yalnızca "tamir edilebilir" bilgisini (`SyncVar`) alır; yıkıyor/boş durumu (`SnapshotReady`) henüz gitmiyor (istemcide gösteren bir şey yok).
- **Aklama** (#20) makineyi `ILaundryMachines` üzerinden ayırır.
