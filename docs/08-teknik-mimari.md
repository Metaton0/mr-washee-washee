# 08 · Teknik mimari

> **Durum:** "Kararlar" bölümü kesinleşti. Başlığında **(öneri)** yazan bölümler (klasör yapısı, sistemler, veri, kayıt, isimlendirme, git) ekibin çalışma önerisidir; değişirse burada güncellenir.

## Kararlar

- **Motor:** Unity.
- **Oyuncu sayısı:** 1-5, internet üzerinden **Steam P2P** (bir oyuncu host olur).
- **Ağ kütüphanesi:** FishNet (fizik ağırlıklı oyun için; Ferhat, 2026-12-13). Bkz. [09-ag.md](09-ag.md).
- **Geliştirme biçimi:** Ekibin tamamı işleri **Unity MCP** üzerinden AI ajanlarına yaptırır. Bu yüzden mimarinin ilk amacı şu: **bir ajan tek bir sistemi, diğerlerini bozmadan, tek başına geliştirebilsin.**
- **Unity sürümü:** Unity 6.3 LTS, tam sürüm `6000.3.30f1` ([17-gelistirme-ortami.md](17-gelistirme-ortami.md)); render pipeline **URP** (Ferhat, 2026-12-13).
- **Kamera:** Birinci şahıs 3D (Ferhat, 2026-12-13).
- **Steam transport:** FishySteamworks.
- **Dil:** Türkçe + İngilizce, Unity Localization (Ferhat, 2026-12-13). Bkz. [20-dil.md](20-dil.md).
- **CI:** GitHub Actions + GameCI. Bkz. [24-test-ve-build.md](24-test-ve-build.md).

## Temel ilkeler (öneri)

1. **Bir sistem = bir klasör = bir assembly.** Her sistem `Assets/_Project/Systems/<SistemAdı>/` altında yaşar ve kendi `.asmdef` dosyası vardır. Ajan bir göreve başladığında yalnızca o klasöre dokunur.
2. **Sistemler birbirinin içini bilmez.** İletişim yalnızca `Shared/` altındaki arayüzler (interface) ve olaylar (event) üzerinden olur. Ör. Kavga sistemi Şüphe sistemini doğrudan çağırmaz; `BrawlHappened` olayını yayar, Şüphe sistemi onu dinler.
3. **Mantık ile Unity ayrı.** Kurallar (para hesabı, şüphe artışı vb.) düz C# sınıflarında durur, `MonoBehaviour`/`NetworkBehaviour` yalnızca bağlar. Böylece mantık Unity açılmadan test edilebilir.
4. **Sayılar kodda değil, veride.** Tüm ayarlanabilir değerler (gelir, ceza, şüphe hızı, rüşvet artışı) **ScriptableObject** dosyalarında durur. Denge ayarı kod değiştirmeden yapılır.
5. **Host otoritedir.** Oyun durumunu (para, şüphe, gün) yalnızca host değiştirir; istemciler istek gönderir.
6. **Rastgelelik tohumludur (seed).** Her oyunun bir seed'i olur; şifre, polis kılıkları, hile yöntemleri ve sepet içerikleri bundan türetilir (bkz. [06-tekrar-oynanabilirlik.md](06-tekrar-oynanabilirlik.md)). Aynı seed aynı oyunu üretir, hata ayıklamak kolaylaşır.

## Klasör yapısı (öneri)

```
Assets/
  _Project/
    Scenes/            Boot, MainMenu, Lobby, Venue
    Shared/            Ortak arayüzler, olaylar, yardımcılar (MrWashee.Shared)
    Systems/
      DayCycle/        Gün başlat/bitir, gün olayları, gün sonu hesap
        Scripts/  Prefabs/  Data/  Tests/  README.md
      Economy/
      ...
    Art/  Audio/  UI/
  Plugins/             Üçüncü parti (ağ kütüphanesi, Steamworks)
```

Her sistem klasöründe kısa bir `README.md` olur: sistem ne yapar, hangi olayları yayar/dinler, hangi ScriptableObject'leri kullanır. Ajan işe oradan başlar.

## Sistem listesi (öneri)

Tasarım dokümanlarındaki her mekanik bir sisteme karşılık gelir.

| Sistem | Klasör | Tasarım kaynağı |
|---|---|---|
| Gün döngüsü + gün sonu hesap | `DayCycle` | [03](03-gun-dongusu.md), [05](05-demo-gunler.md) |
| Ekonomi (kasa, kirli/temiz para) | `Economy` | [03](03-gun-dongusu.md) |
| Roller | `Roles` | [02](02-roller.md) |
| Müşteri NPC'leri (tipler, yürüme, masaya oturma) | `Customers` | [04](04-sistemler.md) |
| Karakter modelleri + animasyon (yalnızca görünüş; öneri, #159) | `Characters` | [12](12-gorsel-ve-assetler.md) |
| Kapı + şifre | `Entry` | [04](04-sistemler.md#şifre-ve-kapı) |
| Masalar + hile | `Tables` | [04](04-sistemler.md#hileciler-ve-cctv) |
| CCTV | `Cctv` | [04](04-sistemler.md#hileciler-ve-cctv) |
| Kavga / dövüş | `Combat` | [13](13-kavga-fizik.md) |
| Kırılabilir eşyalar + tamir | `Props` | [13](13-kavga-fizik.md#kırılabilir-eşyalar) |
| Şüphe + polis + rüşvet + baskın | `Suspicion` | [04](04-sistemler.md#şüphe-barı-ve-polis) |
| Ses ve his: olayların sesi, parçacığı, para yazısı (yalnızca görünüş) | `Feedback` | [22](22-muzik-ve-ses.md), [13](13-kavga-fizik.md) |
| Gizli zil, gazinoyu saklama (öneri, #164) | `Alarm` | [04](04-sistemler.md#alarm) |
| Çete + haraç | `Gang` | [04](04-sistemler.md#çete-ve-haraç) |
| Para aklama (makineler) | `Laundering` | [04](04-sistemler.md#para-aklama-yıkama) |
| Çamaşır makineleri (bozulma/bakım) | `Machines` | [02](02-roller.md) |
| Bar + bahşiş | `Bar` | [02](02-roller.md) |
| Sepetli NPC'ler | `Baskets` | [04](04-sistemler.md#sepetli-npcler) |
| Geliştirmeler + dekor | `Upgrades` | [04](04-sistemler.md#büyüme) |
| Yaşlı adam | `OldMan` | [04](04-sistemler.md#yaşlı-adam) |
| Kayıt | `Save` | [19](19-kayit.md), [06](06-tekrar-oynanabilirlik.md) |
| Ağ + lobi + bağlantı kopması | `Networking` | [09](09-ag.md), [16](16-baglanti-kopmasi.md) |
| Sesli sohbet | `Voice` | [15](15-sesli-sohbet.md) |
| Mekan (graybox yerleşim, prefab) | `Venue` | [05](05-demo-gunler.md) |
| Canlı sokak: trafik, yayalar, mahalle (yalnızca görünüş, her makinede yerel; öneri, #191) | `Street` | [12](12-gorsel-ve-assetler.md) |
| Oyuncu kontrolü (FPS hareket, etkileşim) | `Player` | [21](21-kontroller-ve-arayuz.md) |
| Arayüz (HUD, şüphe barı, hesap ekranı, defter) | `UI` | [21](21-kontroller-ve-arayuz.md), [20](20-dil.md) |
| Online sipariş, kurye, hırsız (Faz 2, öneri) | `Orders` | [26](26-mekan-ve-siparis.md#4-online-sipariş) |
| Denge simülasyonu (yalnızca Editor/test, oyunda yok) | `Balance` | [10](10-denge.md#simülasyon) |

## Veri dosyaları (ScriptableObject, öneri)

- `EconomyConfig`: başlangıç sermayesi, masa geliri, oyuncu bonusu, ceza miktarları
- `SuspicionConfig`: artış/azalış değerleri, eşikler, rüşvet artış hızı, aklama sınırı
- `DayDefinition`: bir günün olay listesi (Day1…Day5 ayrı dosyalar)
- `CustomerTypeDefinition`: sıradan müşteri, eski müşteri, sivil polis, hileci, sepetli…
- `CheatMethodDefinition`, `UpgradeDefinition`, `RoleDefinition`
- `TableConfig`, `MachineConfig`, `LaunderingConfig`, `GangConfig`, `PlayerScalingConfig`
- `TellDefinition`, `CopDisguiseDefinition`
- `CombatConfig` (vuruş, sersemletme, savurma; bkz. [13](13-kavga-fizik.md)), `BreakablePropDefinition` (kırılma eşiği, tamir bedeli)

Başlangıç değerleri: [10-denge.md](10-denge.md). NPC davranışları: [11-npc.md](11-npc.md). Kavga: [13-kavga-fizik.md](13-kavga-fizik.md).

Günler veriyle tanımlanır: yeni bir gün eklemek kod değil, yeni bir `DayDefinition` dosyası demektir.

## Kayıt (karar)

Format, taşınabilirlik kuralları ve dosya yeri: [19-kayit.md](19-kayit.md).

## İsimlendirme (öneri)

- Kod, dosya ve klasör adları **İngilizce**. Dokümanlar Türkçe.
- Namespace: `MrWashee.<Sistem>` (ör. `MrWashee.Suspicion`).
- Sınıflar `PascalCase`, private alanlar `_camelCase`.
- Olaylar geçmiş zaman: `DayEnded`, `CheaterCaught`, `BrawlHappened`, `PropBroken`, `ThrownOut`.

## Git (karar)

Git LFS, `.gitignore`, Smart Merge ve sahne/prefab çakışma kuralları: [14-git-ve-unity.md](14-git-ve-unity.md).

## Ses ve bağlantı

- Müzik ve ses atmosferi: [22-muzik-ve-ses.md](22-muzik-ve-ses.md).
- Steam (AppID, yayın): [23-steam.md](23-steam.md).
- Sesli sohbet: [15-sesli-sohbet.md](15-sesli-sohbet.md).
- Host/oyuncu düşmesi, kayıt dağıtımı: [16-baglanti-kopmasi.md](16-baglanti-kopmasi.md).
