# 23 · Steam yayını

> **Durum:** Karar (Ferhat, 2026-12-13): **demo hazır olunca çıkar, bir festivale (Next Fest) bağlanmaz.** Diğer adımlar öneri. **Para gerektiren her adım için önce Ferhat'a sorulur.**

## Geliştirme sırasında

- Steam test AppID'si **480 (Spacewar)** kullanılır. Gerçek AppID gelene kadar herkes bununla birbirine bağlanır (FishySteamworks).
- 480'deki lobiler herkese açıktır (başka oyunlar da kullanır). Lobi oluştururken `game = "mrwashee"` ve `buildId` anahtarı yazılır; arama yalnızca bu anahtarla filtrelenir.
- AppID tek bir yerde durur: `steam_appid.txt` + `SteamConfig` ScriptableObject. Kodda sayı yazılmaz.

## Steamworks kaydı (henüz yapılmadı)

- **Steam Direct ücreti: oyun başına 100 $** (ilk 1000 $ gelirden sonra geri ödenir). Demo ana oyunun altında ayrı bir uygulama olur, **ek ücret yok.**
- Kimin adına (birey ya da şirket), vergi ve banka bilgisi: Ferhat karar verecek.
- Ücretten sonra ilk yayın için Valve'ın bekleme süresi ve inceleme var; mağaza sayfası "Yakında" olarak yayından **en az 2 hafta önce** açık olmalı. Tarihleri ödeme zamanı geldiğinde Steamworks belgelerinden tekrar kontrol et.

## Demo yolu (öneri)

1. **Oynanabilir demo** (1-5. gün) çalışıyor, görsel stil seçilmiş.
2. Ferhat'ın onayıyla 100 $ ödenir, gerçek AppID alınır.
3. **Steam Playtest** (ücretsiz, kapalı test): arkadaşlar ve birkaç yayıncıyla deneme.
4. Mağaza sayfası "Yakında" açılır, istek listesi (wishlist) toplanır.
5. Demo yayınlanır.

Festivale bağlı değiliz, ama demo yayında olsa bile oyun daha çıkmadığı için **ileride bir Next Fest'e katılmak mümkün kalır** (oyun başına tek sefer). Şubat 2027 Next Fest Valve tarafından iptal edildi; sonraki Haziran 2027 (kayıt 25 Nisan'a kadar). Kaynak: [Steamworks: Next Fest June 2027](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/june_2027).

## Mağaza sayfası için gerekenler

Görsel stil seçilmeden hazırlanamaz:

- Kapsül görselleri (ana, küçük, başlık), ekran görüntüleri (en az 5), kısa fragman (yayıncı anlarıyla: sepet açılışı, kavga, polis).
- Türkçe + İngilizce açıklama ([20-dil.md](20-dil.md)).
- Etiketler: Co-op, Online Co-Op, Management, Simulation, Funny, First-Person, Physics.

## Ajanlar için kurallar

- Steamworks hesabına, ödeme ya da mağaza sayfasına ajanlar dokunmaz.
- Steam API çağrıları yalnızca `Networking` sisteminde (ve tam sürümde başarımlar için ayrı bir sistemde).
