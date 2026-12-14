# DayCycle

Gün döngüsü: günü başlat/bitir, gün süresi, güne özel olaylar. Assembly: `MrWashee.DayCycle`. Tasarım: [docs/03](../../../../docs/03-gun-dongusu.md), [docs/05](../../../../docs/05-demo-gunler.md), [docs/10](../../../../docs/10-denge.md#gün-süresi).

> **Durum (#9):** Gün mantığı, `DayDefinition` ve boş 1. gün var. Ağ senkronu (host → istemci) ve gerçek olay alıcıları (müşteri, hileci, çete) henüz bağlı değil; `SnapshotReady` ağ katmanının, `DayEventTriggered` ilgili sistemlerin bağlanacağı yerdir. Hesap ekranı UI'ı `UI` sistemindedir.

## İçerik

| Dosya                              | Ne işe yarar                                                                                     |
| ---------------------------------- | ------------------------------------------------------------------------------------------------ |
| `DayCycleController.cs`            | Düz C#: `StartDay`, `Tick`, `RequestEndDay`/`ApproveEndDay`/`RejectEndDay`, anlık görüntü. Yalnızca host ilerletir. |
| `DayPlan.cs`                       | Bir günün çalışma zamanı verisi (numara, açık süre, zamana göre sıralı olaylar).                 |
| `DayEventEntry.cs`                 | Gün içi olay: tetiklenme zamanı (sn) + sabit metin `EventId`.                                    |
| `DayPhase.cs`                      | `NotStarted`, `InProgress`, `Ended` (sayılar sabit).                                             |
| `DaySnapshot.cs`                   | Günün değişmez kopyası; host'tan istemcilere gider (gün sayısı, aşama, süre).                    |
| `Data/DayDefinition.cs` + `Day1.asset` | ScriptableObject: gün numarası, açık süre (720 sn), olay listesi. Sayılar burada, kodda yok. |
| `Tests/`                           | EditMode testleri.                                                                               |

Yeni gün eklemek kod değil, yeni bir `DayDefinition` dosyasıdır (`Create > MrWashee > DayCycle > Day Definition`).

## Akış

1. Host `StartDay(plan)`: gün başlar, `DayStarted` yayınlanır. Plan numarası bir sonraki gün olmalı (kayıttan devamda `lastCompletedDay`).
2. Host her karede `Tick(Time.deltaTime)`: süre ilerler, zamanı gelen olaylar sırayla `DayEventTriggered` olarak yayınlanır.
3. `OpenProgress`/`IsOpen`: açık kalma süresi (12 dk) dolunca mekan kapanır, **yeni müşteri gelmez**; gün otomatik **bitmez**, oyuncular istediği an (kapanıştan önce de) "Günü bitir" der (docs/10).
4. `RequestEndDay(oyuncu)`: gün biter, `DayEnded` yayınlanır. Hesap ekranı ve geliştirmeler sonrasında, sonra yeni gün.

## Kurallar

- **Yalnızca host değiştirir.** Host olmayan `DayCycleController`'da `StartDay/Tick/RequestEndDay/Approve/Reject` istisna atar. İstemci `ApplySnapshot` ile host'un durumunu uygular; gün/aşama değişirse `DayStarted`/`DayEnded` yayınlanır, yalnızca süre değişirse yayınlanmaz. Gün olayları (`DayEventTriggered`) yalnızca host'ta yayınlanır, istemciye taşınmaz (olayı işleyen sistemler host mantığıdır).
- **> Öneri: "Günü bitir"** için herhangi bir oyuncu ister, **host onaylar.** Host'un kendi isteği günü hemen bitirir; başkasının isteği `PendingEndRequest` olarak bekler (`EndDayRequested` olayıyla host arayüzüne iletilir), host `ApproveEndDay()` ya da `RejectEndDay()` der. Bekleyen bir istek varken gelen ikinci istek aynı onayı bekler. Tüm oyuncuların oyu gibi ağır bir kural docs/07'de açık soru; Ferhat kararı gelene kadar bu uygulanır.
- **> Öneri: Olay kimliği** (`EventId`) sabit metin id'dir (ör. `cheater_arrives`). `DayCycle` anlamını bilmez, yalnızca zamanında yayınlar; kimlik listesi ilgili sistemlerin görevlerinde netleşir (kayıtta da bu id durur, docs/19).
- Olay zamanı açık süresini aşabilir; gün sürdüğü sürece tetiklenir. Gün bitince kalan olaylar tetiklenmez.

## Kullanım

```csharp
var cycle = new DayCycleController(bus, isAuthority: isHost, hostPlayer: session.HostPlayer);
cycle.SnapshotReady += snapshot => /* ağ katmanı istemcilere yollar */;
cycle.StartDay(day1.ToPlan());
// host, her karede:
cycle.Tick(Time.deltaTime);
```

## Henüz yapılmayanlar (başka görevler)

- **Ağ bağlaması:** `SnapshotReady` → FishNet yayını, istemcide `ApplySnapshot`; istemcinin "Günü bitir" isteğinin host'a taşınması (`Networking`, #4 sonrası).
- **Kayıt:** `DayNumber` ve aşamanın kayda yazılması docs/19 ile ayrı görev; kayıttan devam `lastCompletedDay` ile yapılır.
- **Gün 1-5 `DayDefinition` dosyaları ve olay kimlikleri:** ilgili sistem görevlerinde (docs/05'e göre). Şimdilik yalnızca boş `Day1`.
- **Hesap ekranı:** `Economy.Treasury.GetLedger()` verisini `UI` gösterir.
