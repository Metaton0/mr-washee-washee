# Street

Dükkanın dışındaki mahalle (#191): yol trafiği, yayalar, karşı dükkanlar, park. **Yalnızca görünüş**; para, şüphe, gün gibi duruma dokunmaz, ağa ve kayda bir şey yazmaz. Her makinede kendi başına çalışır: iki oyuncu aynı anda farklı araç ve yaya görür. Modeller ve kararlar: [docs/uretim/sokak-notlari.md](../../../../docs/uretim/sokak-notlari.md).

> **Öneri (#191):** Canlı sokak tasarım dokümanlarında yok. Trafik, yayalar ve genişleyen gezinti alanı (iki kaldırım, park, yan ve ara sokak) onay bekleyen öneridir. Yayalar müşteri değildir ve vurulmaz. E ile selam verilir (`StreetPedestrian`, `PersonAim`): durup cevap verir, yalnızca bu makinede görünür, etkisi yoktur. Aynı anda 14 yaya vardır.

## İçerik

- `Data/street_layout.json`: **tek yerleşim kaynağı**. Parçalar, park etmiş araçlar, ışıklar, şeritler, geçitler, kaldırım ağı, banklar, durma yerleri, zemin ve sınır kutuları, görüşü kesen binalar.
- `Data/StreetLifeConfig`: bütün sayılar (araç/yaya sayısı, hız, mesafe, süre, far ve fren parlaklığı, el duruşları). `Data/StreetMap`: JSON'dan üretilir, elle değiştirilmez.
- `Logic/` düz C#:
  - `StreetPath`, `LaneNetwork`: şerit çizgisi, dönüş, birbirini kesen yollar. `CarFollowing`: öndekine göre hız (IDM). `SignalPlan`: ışık.
  - `TrafficSim`: doğma/bitme (görünmeyen yerde), ışık, yol verme, insanın ve yaya geçidinin önünde durma.
  - `WalkGraph`, `PedestrianSim`: yol bulma, koridorda kaçınma, vitrin/telefon/sohbet/bank/kapı, takılınca kurtulma, irkilme ve kaçma.
  - `StreetSim`: ikisini birlikte yürütür. `SightBlockers`: bir nokta binaların ardında mı.
- `Runtime/`: `StreetDirector` (döngü, havuz, olay dinleme), `StreetPeople` (sokaktaki oyuncu ve NPC'ler), `StreetVehicle`, `StreetPedestrian`, `TrafficLightView`.

## Dinlediği olaylar

`BrawlHappened` (gazino hariç) ve `GangFightStarted`, `CustomerDirector.Bus` üzerinden; bu yol yalnızca host'tadır. İstemcide yayalar yerde yatan karakteri (`CharacterView.IsDown`) görünce tepki verir. Olay yayınlamaz.

## Kurallar

- Araç kimseyi itmez: insanın önünde durur. Collider'ı yalnızca dururken ve yalnızca host/tek kişilik oyunda açılır; istemcide duran aracın içinden geçilebilir (araçların yeri host'takinden farklı, katı olsa oyuncu geri sekerdi).
- Yayanın collider'ı yoktur; oyuncu üstüne yürürse yaya kenara çekilir.
- Sahne ışığı eklenmez: far, fren ve trafik ışığı `MaterialPropertyBlock` ile emissive.
- Kamera mekanın derinindeyken (`SleepDepth`) hareketliler kapanır.
- Motor sesi: `Art/Audio/Street_Engine.wav`, dış kayıt değil, `Art/Source~/engine_sound.py` ile sentezlenir. Hıza göre incelir ve yükselir (`StreetLifeConfig`), 26 m ötede duyulmaz; `Ambience` ses ayarına bağlıdır.
- Sokak ambiyansı: `Art/Audio/Street_Ambience.wav` (uzak şehir, rüzgâr, seyrek serçe), `Art/Source~/ambience_sound.py` ile sentezlenir. Üç noktada birden çalar, dükkanda kapıya yakınken duyulur, gazinoya ulaşmaz.

## Kurulum

1. `MrWashee/Kurulum/Sokak ve Cephe` (Venue): cephe ve bitişik iki komşu; eski yolu ve karşı sırayı kaldırır.
2. `MrWashee/Kurulum/Canlı Sokak`: malzemeler, prefab'lar, `StreetLife.prefab`, Laundromat'a yerleştirme. Eski `Street_Limits` kapanır.

Yerleşimi değiştirmek için JSON'u düzenle, 2'yi yeniden çalıştır. `StreetLifeConfig`'te elle değişen sayılar korunur. Modeli değiştirmek için `Venue/Art/Kit/~Source/street_build.py`.

## Testler

`Tests/`: şerit takibi, güvenli mesafe, insanın ve geçidin önünde durma, ışık ve kavşak sırası, görünmeden doğma, yayanın koridorda kalması, takılma, aynı yere hemen dönmeme, oyuncunun mahalleden çıkamaması, zeminin sınırdan 5 m taşması, NPC noktalarının boş kalması, kurulumun çıktısı.
