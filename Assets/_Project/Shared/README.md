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

Olay sistemi ve `RunSeed`: #3 (henüz yok).

## Testler

Unity > Window > General > Test Runner > EditMode, ya da Unity MCP ile `MrWashee.Shared.Tests` çalıştırılır.
