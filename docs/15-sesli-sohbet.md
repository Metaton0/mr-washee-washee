# 15 · Sesli sohbet

> **Durum:** Yakınlık bazlı ses **karar** (yayın anlarının yarısı bundan çıkar). Araç: **UniVoice**, **karar** (Ferhat, 2026-12-13).

## Ne istiyoruz

- **Yakınlık:** Yanındaki oyuncuyu duyarsın, uzaktakini duymazsın. Ses 3D: soldan konuşan soldan gelir.
- Arka oda ile çamaşırhane arasındaki duvar/perde sesi kısar (öneri: kapı kapalıyken ses azalır). Polis çamaşırhanedeyken arkadaki kavganın sesi önden duyulmaz, ama oyuncular birbirine bağırmaya çalışır: komik an.
- Açık mikrofon varsayılan, bas-konuş seçeneği ayarlarda.
- Steam P2P, ayrı sunucu yok, ek maliyet yok.

## Seçenekler

| | **UniVoice** (seçilen) | **Dissonance** | **Vivox** | **Steam Voice + kendi kodumuz** |
|---|---|---|---|---|
| Fiyat | Ücretsiz, MIT lisans | $120, Asset Store lisansı **kişi başı** (5 kişi ~$600) | 5.000 eşzamanlı kullanıcıya kadar ücretsiz | Ücretsiz |
| FishNet | Hazır destek | Topluluk entegrasyonu | Ağdan bağımsız (kendi sunucusu) | Biz yazarız |
| Ses nereden geçer | FishNet bağlantımızdan (Steam P2P) | Bizim ağımızdan | Unity sunucularından | Steam P2P |
| Yakınlık | 3D `AudioSource` ile biz kurarız | Hazır | Hazır (konumsal kanal) | Biz yazarız |
| Kodek | Opus | Opus | Kendi | Steam'in kendi kodeki |
| Risk | Küçük proje, kalite/bakım bizim | En oturmuş; birçok co-op oyunda kullanıldı | Unity hesabına ve internet servisine bağımlılık | En çok iş |

**Neden UniVoice:** ücretsiz, FishNet desteği hazır, sesi zaten açık olan Steam bağlantımızdan taşır. Yakınlık için her oyuncunun kafasına bir 3D `AudioSource` koymak yeterli; mesafe sönümü ve duvar etkisi Unity'nin kendi ses ayarlarıyla yapılır. Kalite ya da gecikme sorun çıkarırsa **Dissonance**'a geçilir (harcama, Ferhat'ın onayıyla).

## Ajanlar için kurallar (öneri)

- Ses sohbeti `Voice` sisteminde yaşar (`Assets/_Project/Systems/Voice/`). Başka sistem UniVoice'u doğrudan çağırmaz; `Shared/` altındaki küçük bir arayüzü kullanır (ör. `IVoiceService`: sustur, ses seviyesi, konuşuyor mu). Araç değişirse yalnızca `Voice` klasörü değişir.
- Ses ayarları (duyma mesafesi, duvar kısması, varsayılan seviye) `VoiceConfig` ScriptableObject'inde.
- "Konuşuyor" göstergesi (oyuncunun üstünde küçük işaret) `UI` sisteminde, `Voice`'tan olay dinleyerek.
- NPC'ler oyuncu sesini **duymaz** (şimdilik). İleride "polis yanındayken gazino lafı edersen şüphe artar" gibi bir mekanik konuşulabilir; uydurma, [07-acik-sorular.md](07-acik-sorular.md)'ye bak.

## Kaynaklar

- [UniVoice (GitHub)](https://github.com/adrenak/univoice)
- [Dissonance (Asset Store)](https://assetstore.unity.com/packages/tools/audio/dissonance-voice-chat-70078), [desteklenen ağlar](https://dissonance.readthedocs.io/en/latest/Basics/Choosing-A-Network.html)
- [Vivox fiyatları](https://unity.com/products/gaming-services/pricing)
- [Steam Voice API](https://partner.steamgames.com/doc/features/voice)
- [FishNet: asset entegrasyonları](https://fish-networking.gitbook.io/docs/overview/asset-integrations)
