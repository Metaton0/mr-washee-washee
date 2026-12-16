# Tables

Gazino masaları: eski müşteri oturur, masa kirli para üretir, başında oyuncu varsa bonus. Assembly: `MrWashee.Tables`. Tasarım: [docs/02](../../../../docs/02-roller.md#masaya-bakmak-herkes), sayılar: [docs/10](../../../../docs/10-denge.md#para).

> **Durum (#14):** Masa mantığı, ayar dosyası, bağlayıcı ve oyuncu algılayıcı var. Sahneye yerleştirme ve ağ senkronu aşağıda.

## İçerik

| Dosya                            | Ne işe yarar                                                                                                                                   |
| -------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------- |
| `CasinoTables.cs`                | Masalar (düz C#): koltuklar, oyuncu var/yok, 10 sn'lik gelir ödemesi, masa ekleme. `Shared.ICasinoTables`'ı uygular. Yalnızca host değiştirir. |
| `TableRules.cs`                  | Kurallar (düz C#). `TableConfig.CreateRules(EconomyConfig)` üretir.                                                                            |
| `Data/TableConfig.cs`+`.asset`   | Masa düzeni: başlangıç 2, en fazla 3, masa başına 4 koltuk, 10 sn aralık, oyuncu algılama kutusu.                                              |
| `Runtime/TablesController.cs`    | Oturuma bağlar (`Bind(bus, treasury, isHost)`), host'ta `Tick`.                                                                                |
| `Runtime/TableAttendanceZone.cs` | Masanın üstüne konur; host'ta kutuda `CharacterController` (oyuncu) arar, `SetAttended` bildirir.                                              |
| `Tests/`                         | EditMode testleri.                                                                                                                             |

## Kurallar

- Gelir sayıları `EconomyConfig`'te: oturan müşteri başına **10 sn'de 5 ₺ kirli**, oyuncu masadayken **+%50** (docs/10).
- Her aralıkta açık masaların toplam geliri tek kalemde kasaya yazılır: **kirli**, `table_income` ("gazino" kalemi).
- **Bonus yalnızca masa başında oyuncu varken.** Boş masada oyuncu durmak gelir getirmez.
- Perdeye yönlendirilen müşteri (`CustomerRouted`, `Casino`) açık masalardaki ilk boş koltuğa oturur, `CustomerLeft` ile kalkar. Masalar doluysa oturmaz.
- `TryAddTable()` geliştirmeyle (Upgrades) bir masa açar; sınır `TableConfig` en fazla masa.
- > **Öneri:** Koltuk sırası Customers'ınkiyle aynı (masa masa, ilk boş koltuk). Customers koltuk numarasını olayda taşıyınca ona geçilir.
- > **Öneri:** Oyuncu algılama `CharacterController` ile; müşteriler `NavMeshAgent` kullandığı için sayılmaz.

## Henüz yapılmayanlar (başka görevler)

- **Sahne:** `TablesController` ve her `TableSlot_N`'e `TableAttendanceZone` konması (Venue / oturum bağlama).
- **Ağ:** masa durumu istemciye gerekmiyor (gelir kasadan senkron gelir); oyuncu algılama yalnızca host'ta.
- Hileciler (#15), bar/içki (#21), masa ekleme düğmesi (Upgrades, #23).
