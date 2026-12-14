# Networking

Ağ, Steam lobisi ve bağlantı kopması. Assembly: `MrWashee.Networking`. Tasarım: [docs/09](../../../../docs/09-ag.md), [docs/16](../../../../docs/16-baglanti-kopmasi.md), [docs/23](../../../../docs/23-steam.md).

> **Durum (#4, 1/3 → 2/3):** Bu klasörde şimdilik paketler ve Unity'den bağımsız mantık var. Lobi sahnesi ve FishNet bağlantısı sonraki PR'da, kayıt baytı taşıma son PR'da gelir.

## Paketler (sürümler ekip kararıdır)

| Paket           | Sürüm      | Nerede                                                                                 |
| --------------- | ---------- | -------------------------------------------------------------------------------------- |
| FishNet         | 4.7.4      | `Packages/manifest.json`, [`versions.json`](../../../../tools/agent-env/versions.json) |
| FishySteamworks | 4.1.1      | aynı                                                                                   |
| Steamworks.NET  | 2025.165.0 | aynı                                                                                   |

Sürüm değişikliği: `versions.json` + [docs/17](../../../../docs/17-gelistirme-ortami.md) tablosu + [ASSETS.md](../../../../ASSETS.md) aynı PR'da.

## İçerik

| Dosya                        | Ne işe yarar                                                                             |
| ---------------------------- | ---------------------------------------------------------------------------------------- |
| `MrWashee.Networking.asmdef` | Sistem assembly'si. Yalnızca `MrWashee.Shared`'a referans verir.                         |
| `SessionRules.cs`            | Kabul kuralı: oturum dolu mu (varsayılan 5 oyuncu, 6. katılamaz). Düz C#.                |
| `LobbyFilter.cs`             | Steam lobi aramasında yalnızca bizim lobilerimizi (`game` + `buildId`) seçer. Düz C#.    |
| `INetworkBackend.cs`         | Taşıma katmanı soyutlaması (istemci bağlandı/ayrıldı, host koptu, reddet). FishNet uygulaması sonraki PR. |
| `SessionCoordinator.cs`      | Oyuncu listesi: `PlayerId` verir, dolu oturumu reddeder, aynı Steam kimliği dönünce eski `PlayerId`, host kopunca `HostDisconnected`. Düz C#. |
| `SessionState.cs`            | `Idle`, `Hosting`, `Client`, `Ended`. |
| `Data/SteamConfig.cs`        | `ScriptableObject`: AppID (480 = Spacewar), `game` anahtarı, `buildId`, en fazla oyuncu. |
| `Tests/`                     | EditMode testleri (`MrWashee.Networking.Tests`).                                         |

## Veri (ScriptableObject)

- `SteamConfig`: AppID, lobi anahtarı, `buildId`, en fazla oyuncu. Sayılar kodda değil burada. Kök dizindeki `steam_appid.txt` ile **aynı AppID**'yi taşımalı (docs/23). `steam_appid.txt` `.gitignore`'da olduğu için git'e girmez; herkes kendi makinesinde `480` yazan bir dosya oluşturur.
- `SteamConfig.asset` örneği Unity içinde oluşturulur (`Assets > Create > MrWashee > Networking > Steam Config`), `Data/` klasörüne konur.

## Yayınladığı / dinlediği olaylar

Bu PR'da yok. Sonraki PR: `PlayerJoined`, `PlayerLeft`, `HostDisconnected` yayınlanır ([Shared README](../Shared/README.md)).

## Kurallar

- Ağ kodu FishNet API'siyle yazılır; her zaman `using FishNet...` (NGO eklenmez) ([docs/09](../../../../docs/09-ag.md)).
- Oyun durumunu yalnızca host değiştirir. Gerçek host göçü yok: host düşerse oturum biter ([docs/16](../../../../docs/16-baglanti-kopmasi.md)).
- `Save` ağ kodunu bilmez; `Networking` kaydı bayt dizisi olarak taşır.
