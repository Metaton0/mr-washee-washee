# Voice

Yakınlık bazlı sesli sohbet: yanındakini duyarsın, uzaktakini duymazsın, ses yönlü (3D). Araç: **MetaVoiceChat** v4.3 (`Assets/Plugins/MetaVoiceChat/`, MIT). Ses FishNet bağlantısından, yani Steam P2P'den geçer. Assembly: `MrWashee.Voice`. Tasarım: [docs/15](../../../../docs/15-sesli-sohbet.md), tuş: [docs/21](../../../../docs/21-kontroller-ve-arayuz.md) (bas-konuş **V**).

Başka sistemler MetaVoiceChat'i doğrudan çağırmaz; `Shared/Voice/IVoiceService` ve `VoiceSpeakingChanged` olayını kullanır.

## İçerik

| Dosya | Ne işe yarar |
| --- | --- |
| `Logic/VoiceGate.cs` | Mikrofon kapısı (düz C#): açık mikrofonda eşik, bas-konuşta tuş; bırakınca kısa süre açık kalır. |
| `Logic/VoiceRolloff.cs` | Mesafe sönüm eğrisi: yakında tam ses, duyma mesafesinde sıfır. |
| `Logic/VoiceOcclusion.cs` | Kapalı perde/kapının iki yanı: ses çarpanı ve alçak geçiren kesim frekansı. |
| `Logic/VoiceService.cs` | `IVoiceService` uygulaması: sustur, sağır, bas-konuş, ses seviyesi, oyuncu susturma, kim konuşuyor; `VoiceSpeakingChanged` yayınlar. |
| `Data/VoiceConfig.cs` + `.asset` | Sayılar: duyma mesafesi (20 m), tam ses mesafesi (2 m), duvar kısması (0,3 ve 900 Hz), varsayılan seviye, açık mikrofon eşiği (-50 dB), bırakma süresi (0,25 sn). |
| `Logic/MicRules.cs`, `Runtime/PartyMicInput.cs` | Mikrofon ancak oturumda ikinci oyuncu olunca açılır: tek başına oynayan dinlenmez, takılan bir mikrofon sürücüsü oyunu dondurmaz. Kurulum: `MrWashee/Kurulum/Sesli Sohbet`. |
| `Runtime/VoiceGateFilter.cs` | MetaVoiceChat girdi filtresi: kapı kapalıyken kare gönderilmez (oyuncu "konuşmuyor" sayılır). |
| `Runtime/PlayerVoice.cs` | Oyuncu başına: yerelde ayarları ve **V** tuşunu kapıya verir; uzakta ses seviyesini, perde kısmasını, oyuncu susturmayı uygular; konuşmayı servise bildirir. |
| `Runtime/VoiceBoundary.cs` | Sesi kısan sınır (perde/kapı düzlemi). `IsClosed` kapı sistemi için açık. |
| `Runtime/VoiceController.cs` | Sahne nesnesi: servisi taşır, `Bind(bus)` ile olay yoluna bağlar. Yoksa ses varsayılan ayarlarla çalışır, olay yayınlanmaz. |
| `VoiceRig` (Player.prefab'ın alt nesnesi) | `MetaVc` + `PartyMicInput` + `VoiceGateFilter` + `FishNetNetProvider` + `PlayerVoice`; alt nesne `Mouth`: 3D `AudioSource` (çıkış: `MrWasheeMixer` → `Voice`) + `OnAudioFilterReadVcOutput` (v4.3 önerisi) + `AudioLowPassFilter`. |
| `Tests/` | EditMode testleri (mantık + prefab bağlantıları). |

## Kurulum

- `Player.prefab`'ın altında `VoiceRig` alt nesnesi (ağız hizası, kameranın 10 cm altı). Ferhat'ın onayıyla eklendi; oyuncu prefab'ına başka değişiklik yok. Ayrı prefab değil: FishNet ayrı prefab'a kendi `NetworkObject`'ini ekliyor, oyuncunun içinde ikinci ağ nesnesi oluşuyordu. `FishNetNetProvider` oyuncunun `NetworkObject`'ine bağlı.
- `Venue` sahnesinde `Voice` nesnesi: `VoiceController` ve altında perdenin yerinde (`CurtainPassage`, z = 8) `+Z`'si gazinoyu gösteren `CurtainBoundary` (`VoiceBoundary`). Perde yer işareti taşınırsa test uyarır. Konuşma olayının yayınlanması için oturum kurulunca `VoiceController.Bind(bus)` çağrılmalı; oturum kurulumu henüz sistemleri bağlamıyor.
- MetaVoiceChat'in asmdef'i yoktu; Voice'un ona referans verebilmesi için `Assets/Plugins/MetaVoiceChat/MetaVoiceChat.asmdef` eklendi (FishySteamworks'teki gibi). Paketin kendi dosyaları değiştirilmedi.

## Öneriler (onay bekliyor)

> **Öneri:** Perde/kapı şimdilik hep kapalı sayılır (`VoiceBoundary.IsClosed = true`): iki yan birbirini %30 seviyede ve boğuk (900 Hz) duyar. Kapı sistemi (#12) gelince açıklığı o verir.

> **Öneri:** Açık mikrofonda -50 dB altı gönderilmez (fan, klavye sesi gitmesin); konuşma bitince 0,25 sn daha açık kalır.

> **Öneri:** Bas-konuş tuşu (`V`) şimdilik `PlayerVoice` üzerinde tanımlı. Ayar ekranı ve tuş atama gelince `MrWasheeControls`'a taşınır. Bas-konuş/açık mikrofon seçimi ve seviye `IVoiceService` üzerinden; kaydı ayar ekranı görevinde.

## Henüz yapılmayanlar

- "Konuşuyor" göstergesi `UI` sisteminde (`VoiceSpeakingChanged`'i dinler).
- Gürültü bastırma (RNNoise) ayrı paket ister; eklenmedi.
- İki Steam hesabıyla deneme (bitti sayılır listesi) birlikte yapılacak.
