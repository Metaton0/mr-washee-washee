# 15 · Sesli sohbet

> **Durum:** Yakınlık bazlı ses **karar** (yayın anlarının yarısı bundan çıkar). Araç: **MetaVoiceChat**, **karar** (Ferhat, 2026-12-13). İlk seçim UniVoice idi; Ferhat MetaVoiceChat'e geçirdi.

## Ne istiyoruz

- **Yakınlık:** Yanındaki oyuncuyu duyarsın, uzaktakini duymazsın. Ses 3D: soldan konuşan soldan gelir.
- Arka oda ile çamaşırhane arasındaki duvar/perde sesi kısar (öneri: kapı kapalıyken ses azalır). Polis çamaşırhanedeyken arkadaki kavganın sesi önden duyulmaz, ama oyuncular birbirine bağırmaya çalışır: komik an.
- Açık mikrofon varsayılan, bas-konuş seçeneği ayarlarda.
- Steam P2P, ayrı sunucu yok, ek maliyet yok.

## Seçilen: MetaVoiceChat

- **Ücretsiz, MIT lisans**, açık kaynak.
- **FishNet desteği paketin içinde** (`FishNetNetProvider`). Ses bizim FishNet bağlantımızdan, yani Steam P2P'den geçer; ayrı sunucu yok.
- **Yakınlık için yapıldı:** oyuncunun ağzına konan 3D `AudioSource` (`Spatial Blend = 1`) ile çalışır.
- Opus kodek, ortalama ~200 ms gecikme, isteğe bağlı gürültü bastırma (RNNoise), konuşuyor/sustur/sağırlaştır olayları hazır, çalışırken çöp bellek üretmez.
- Yayında olan Steam oyunlarında kullanılıyor; referansımız **Scam Line** de bunlardan biri.

### Diğer adaylar (neden seçilmedi)

| | Fiyat | Not |
|---|---|---|
| **UniVoice** | Ücretsiz, MIT | FishNet desteği var ama yakınlık odaklı değil, bilinen yayınlanmış oyun örneği az. İlk seçimdi. |
| **Dissonance** | $120, Asset Store lisansı **kişi başı** (5 kişi ~$600) | En oturmuş ücretli çözüm. MetaVoiceChat sorun çıkarırsa yedek (harcama Ferhat'ın onayıyla). |
| **Vivox** | 5.000 eşzamanlı kullanıcıya kadar ücretsiz | Ses Unity sunucularından geçer, Unity hesabına bağımlılık. |
| **Steam Voice + kendi kodumuz** | Ücretsiz | Steam yalnızca kayıt ve sıkıştırma yapar; gönderme ve yakınlığı biz yazarız. |

## Ajanlar için kurallar (öneri)

- Ses sohbeti `Voice` sisteminde yaşar (`Assets/_Project/Systems/Voice/`). Başka sistem MetaVoiceChat'i doğrudan çağırmaz; `Shared/` altındaki küçük bir arayüzü kullanır (ör. `IVoiceService`: sustur, ses seviyesi, konuşuyor mu). Araç değişirse yalnızca `Voice` klasörü değişir.
- Ses ayarları (duyma mesafesi, duvar kısması, varsayılan seviye) `VoiceConfig` ScriptableObject'inde.
- "Konuşuyor" göstergesi (oyuncunun üstünde küçük işaret) `UI` sisteminde, `Voice`'tan olay dinleyerek.
- NPC'ler oyuncu sesini **duymaz** (şimdilik). İleride "polis yanındayken gazino lafı edersen şüphe artar" gibi bir mekanik konuşulabilir; uydurma, [07-acik-sorular.md](07-acik-sorular.md)'ye bak.

## Kaynaklar

- [MetaVoiceChat (GitHub)](https://github.com/Metater/MetaVoiceChat)
- [UniVoice (GitHub)](https://github.com/adrenak/univoice)
- [Dissonance (Asset Store)](https://assetstore.unity.com/packages/tools/audio/dissonance-voice-chat-70078), [desteklenen ağlar](https://dissonance.readthedocs.io/en/latest/Basics/Choosing-A-Network.html)
- [Vivox fiyatları](https://unity.com/products/gaming-services/pricing)
- [Steam Voice API](https://partner.steamgames.com/doc/features/voice)
- [FishNet: asset entegrasyonları](https://fish-networking.gitbook.io/docs/overview/asset-integrations)
