# Shared

Tüm sistemlerin kullandığı ortak arayüzler, olaylar ve yardımcılar. Assembly: `MrWashee.Shared`.

## Kurallar

- Burada var olan bir arayüz ya da olayı değiştirme/silme; yalnızca ekleme yap ([AGENTS.md](../../../AGENTS.md)).
- Yeni olay/arayüz ayrı, küçük bir PR'dır.
- Mantık düz C# sınıfında durur, `MonoBehaviour`'a bağımlı olmaz.

## İçerik

| Dosya                                | Ne işe yarar                                                           |
| ------------------------------------ | ---------------------------------------------------------------------- |
| `MrWashee.Shared.asmdef`             | Ortak assembly (`MrWashee.Shared`). Tüm sistemler buna referans verir. |
| `SharedAssembly.cs`                  | Assembly'nin var olduğunu doğrulayan işaretçi sınıf.                   |
| `Tests/MrWashee.Shared.Tests.asmdef` | EditMode test assembly'si.                                             |
| `Tests/SharedAssemblyTests.cs`       | Assembly iskeletinin EditMode testi.                                   |
| `Events/IGameEvent.cs`               | Olayların işaretçi arayüzü.                                            |
| `Events/EventBus.cs`                 | Tip güvenli olay yayınla/dinle mekanizması.                            |
| `Random/RunSeed.cs`                  | Oyun tohumu ve sistemlere alt-tohumlu `System.Random` veren servis.    |
| `Tests/EventBusTests.cs`             | `EventBus` EditMode testleri.                                          |
| `Tests/RunSeedTests.cs`              | `RunSeed` EditMode testleri.                                           |

## Olay sistemi

Sistemler birbirini doğrudan çağırmaz; olay yayınlar ve dinler ([docs/08](../../../docs/08-teknik-mimari.md)).

```csharp
public readonly struct BrawlHappened : IGameEvent { /* yalnızca veri */ }

var subscription = bus.Subscribe<BrawlHappened>(e => /* tepki ver */);
bus.Publish(new BrawlHappened());
subscription.Dispose(); // dinlemeyi bırak
```

- Olay adları geçmiş zamandır (`DayEnded`, `BrawlHappened`) ve küçük `readonly struct`'tır.
- `EventBus` statik değildir; oyun kendi örneğini sistemlere verir (test için de ayrı örnek kullanılır).
- Dinleyiciler kayıt sırasıyla çağrılır. Dağıtım sırasındaki abonelik değişiklikleri o yayını etkilemez.
- Dinleyicideki hata yutulmaz, yayıncıya ulaşır.
- Oyun durumunu (para, şüphe, gün) değiştiren olayları yalnızca host yayınlar. Ağ üzerinden taşıma bu sınıfın işi değildir ([docs/09](../../../docs/09-ag.md)).
- Somut oyun olayları (`DayEnded` vb.) bu görevde eklenmedi; her biri ilgili sistemin görevinde ayrı, küçük bir ekleme olarak gelir.

## RunSeed (tohumlu rastgelelik)

Her oyunun bir tohumu vardır; aynı tohum aynı oyunu üretir ([docs/08](../../../docs/08-teknik-mimari.md)).

```csharp
var seed = RunSeed.CreateNew();            // yeni oyun
var seed = new RunSeed(savedValue);        // kayıttan (docs/19: "seed": <int>)
System.Random random = seed.CreateRandom("Tables"); // sistemin kendi dizisi
```

- Her sistem sabit bir **metin id** ile (`"Tables"`, `"Gang"` gibi; liste sırası ya da GUID değil) kendi alt-tohumunu alır. Sistemler birbirinin dizisini bozmaz.
- Alt-tohum FNV-1a ile hesaplanır. `string.GetHashCode` oturumlar arası değiştiği için kullanılmaz.
- Aynı `systemId` ile her `CreateRandom` çağrısı diziyi baştan başlatır; sistem tek örnek tutup onu tüketmelidir.
- Alt-tohum algoritması `RunSeedTests`'te sabit değerlerle sabitlenmiştir; değiştirmek eski tohumlarla üretilen oyunları bozar.
- Dizinin kendisi `System.Random`'a bağlıdır; Unity/Mono sürümü değişirse aynı tohumun ürettiği dizi değişebilir (bu testlerle sabitlenmedi).

## Testler

Unity > Window > General > Test Runner > EditMode, ya da Unity MCP ile `MrWashee.Shared.Tests` çalıştırılır.
