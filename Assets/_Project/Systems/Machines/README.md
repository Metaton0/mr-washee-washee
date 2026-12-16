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

- **Customers entegrasyonu:** Customers şu an makine doluluğunu kendi `SlotPool`'unda tutuyor ve bozuk makineyi bilmiyor. Makineye yönlendirilip boş/çalışan makine bulamayan müşteri yıkanmaz (gelir yok). Customers `ILaundryMachines.FreeWorkingCount`'a bakarak yönlendirirse tutarlı olur (Customers sahibi).
- **Şüphe:** "Normal çamaşır müşterisi hizmet aldı −0,5" için `LaundryWashed` sonrası `SuspicionIncident` yayını, #18 (`SuspicionEvents`) `main`'e girince eklenecek.
- **Sahne:** `MachinesController` ve `LaundryMachineInteractable`'ın Venue makinelerine konması. `PlayerInteractor` etkileşimi çarpıştırıcının üstündeki `NetworkObject`'te aradığı için `LaundryMachineInteractable` makinenin `NetworkObject`'iyle **aynı nesnede** olmalı; ağ senkronu (`SnapshotReady` → FishNet).
- **Aklama** (#20) makineyi `ILaundryMachines` üzerinden ayırır.
