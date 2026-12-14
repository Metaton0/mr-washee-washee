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
| `Players/PlayerId.cs`                | Oturum içi oyuncu kimliği (değeri `Networking` verir).                 |
| `Events/NetworkEvents.cs`            | `PlayerJoined`, `PlayerLeft`, `HostDisconnected` olayları.             |
| `Saving/ISaveBlobSource.cs`          | Host: `Save`'in `Networking`'e verdiği son kayıt baytları.             |
| `Saving/ISaveBlobStore.cs`           | İstemci: ağdan gelen kaydı saklayan arayüz (`Save` uygular).           |
| `Tests/NetworkEventsTests.cs`        | Ağ olayları ve `PlayerId` EditMode testleri.                           |
| `Economy/MoneyKind.cs`               | Para türü: `Clean` (temiz) ve `Dirty` (kirli). Sayıları sabit.         |
| `Events/EconomyEvents.cs`            | `MoneyChanged`: bakiye değişti (tür, fark, kalem kimliği, yeni bakiyeler). |
| `Tests/EconomyEventsTests.cs`        | `MoneyChanged` ve `MoneyKind` EditMode testleri.                       |
| `Events/DayEvents.cs`                | `DayStarted`, `DayEnded`, `DayEventTriggered`: gün döngüsü olayları.   |
| `Tests/DayEventsTests.cs`            | Gün olayları EditMode testleri.                                        |
| `Localization/`                      | Yerelleştirme: `Loc.Get`, dil seçimi, tablolar, font. Bkz. `Localization/README.md`. |
| `Tests/LocalizationTests.cs`         | Dil seçimi, anahtar biçimi ve Türkçe kültür EditMode testleri.         |

## Ağ olayları ve kayıt taşıma (#4)

`Networking` bu olayları yayınlar, diğer sistemler dinler ([docs/16](../../../docs/16-baglanti-kopmasi.md)):

| Olay               | Ne zaman                                                          | Taşıdığı veri |
| ------------------ | ----------------------------------------------------------------- | ------------- |
| `PlayerJoined`     | Oyuncu katıldı ya da düştükten sonra yeniden katıldı              | `PlayerId`    |
| `PlayerLeft`       | Host olmayan oyuncu ayrıldı/düştü; oyun sürer, rolü boş kalır     | `PlayerId`    |
| `HostDisconnected` | İstemcide host bağlantısı koptu; oturum biter, ana menüye dönülür | yok           |

- `ISaveBlobSource` (host tarafı) ve `ISaveBlobStore` (istemci tarafı): `Networking` kaydı yalnızca bayt dizisi olarak taşır, formatı `Save` bilir. Kayda yalnızca host yazar. `Save` bu arayüzleri #25'te uygular.
- > **Öneri:** İki arayüzün biçimi (tek `byte[]`) docs/16 "Ajanlar için kurallar"dan türetildi; `Save` görevinde (#25) değişmesi gerekirse o görevde güncellenir.

## Ekonomi olayı (#8)

`Economy` yayınlar, diğer sistemler (gün sonu ekranı, UI) dinler:

| Olay           | Ne zaman                                   | Taşıdığı veri                                              |
| -------------- | ------------------------------------------ | ---------------------------------------------------------- |
| `MoneyChanged` | Kasadaki temiz ya da kirli bakiye değişti  | `MoneyKind`, `Delta` (gelir +, gider −), `Category`, iki yeni bakiye |

- Tutarlar tam sayı ₺'dir. > **Öneri:** Yarım tutarlar (ör. %50 bonus) `Economy`/`Tables` tarafında yuvarlanır; kural #14'te netleşir.
- `Category` gün sonu hesabının kalem kimliğidir (sabit metin id, kayıtta bu durur); kimlik listesi `Economy` README'sindedir.

## Gün olayları (#9)

`DayCycle` (yalnızca host) yayınlar; hesap ekranı, müşteri/hileci/çete sistemleri dinler:

| Olay                | Ne zaman                          | Taşıdığı veri                        |
| ------------------- | --------------------------------- | ------------------------------------ |
| `DayStarted`        | Oyuncular günü başlattı           | `DayNumber` (1'den başlar)           |
| `DayEnded`          | "Günü bitir" host onayıyla bitti  | `DayNumber`                          |
| `DayEventTriggered` | Güne özel olay zamanı geldi       | `DayNumber`, `EventId`               |

- > **Öneri:** `EventId` sabit metin id'dir (ör. `cheater_arrives`). `DayCycle` anlamını bilmez; kimlik listesi ilgili sistemlerin görevlerinde netleşir.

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
