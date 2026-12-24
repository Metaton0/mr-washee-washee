# Animasyon envanteri (#191)

"Görüldü" sütunu Unity'de Play sırasında bakılan karakterleri yazar. Bakılmayan karakter ya da durum açıkça belirtilir.

## Klipler

13 karakterin her birinde aynı 8 klip var (`CH_<id>.fbx`, Quaternius CC0). Boy ve gövde oranına göre her karaktere ayrı aktarılır.

| Klip | Süre | Döngü | Kullanım | Görüldü | Sonuç |
| --- | --- | --- | --- | --- | --- |
| Idle | 1,7 sn | evet | Bekleme; üstüne nefes, bakış ve alışkanlık hareketi biner | 13 karakter | İyi |
| Walk | 1,3 sn | evet | Yürüme; hız konumdan ölçülür, ayak kaymaz | Deneme sırası, müşteriler, yayalar | İyi |
| Run | 0,8 sn | evet | Kaçış, hızlı yaya | 13 karakter, sokak yayaları | İyi |
| Wave | 1,7 sn | hayır | Selam | 13 karakter | İyi |
| PunchL, PunchR | 0,8 sn | hayır | Yumruk; el hedefe uzanır | 13 karakter, ayrıca gerçek kavga | İyi |
| Hit | 0,5 sn | hayır | Darbe tepkisi | 13 karakter, ayrıca gerçek kavga | İyi |
| Interact | 1,2 sn | hayır | Eşyaya uzanma | 13 karakter | İyi |

Kedi (`animal_cat.fbx`): `idle`, `walk`, `sleep`, `sit`, `jump`, `attack`, `eat`, `call`, `run`, `hit`, `idle_alt`, `death`. Bu işte değişmedi.

## Kodla yapılan hareketler

| Hareket | Kaynak | Görüldü | Sonuç |
| --- | --- | --- | --- |
| Kupayı alma, kaldırma, içme, bırakma | `SeatMoves.Sip`, `GlassGrip` | 7 farklı boy ve gövde | **Düzeltildi:** kulp dışa bakar, el kupayı yandan sarar, bilekten geçmez |
| Kart tutma | `SeatMoves.Cards` | 7 karakter | **Düzeltildi:** her boyda yüzün altında ve önünde |
| Fiş itme, düşünme, kazanma, kaybetme | `SeatMoves`, `CardTable` | Gazino masası | İyi |
| Börek yeme | `CustomerSeatPose` | Obur misafir | İyi; börek ayrı nesne |
| Alışkanlık: kravat, gözlük, önlük, saç, çanta askısı, avuç açma | `LifeMoves` | Emekli amca, memur, ev hanımı, üniversiteli, çete lideri | İyi |
| Etrafa ve oyuncuya bakma, göz kırpma, ağırlık değiştirme | `CharacterLife` | Bekleyen 8 karakter | İyi; aynı anda aynı hareketi yapmıyorlar |
| Oturma ve gerçek sandalyeye yerleşme | `CustomerAgent`, `Chair` | 5 günlük oyun | İyi |
| Makinede çalışma | `CustomerHands` | Memur | İyi |
| Gard, yumruk, düşme, tutulma, fırlatılma, kalkma | `Gang`, `Combat` | Çete adamı | İyi |
| Telefona bakma, sohbet, banka oturma | `StreetPedestrian` | Sokak yayaları | İyi |
| Kaldırımdan yola inme | `StreetGround` | Sokak yayaları | **Düzeltildi:** yaya asfaltın 14 cm üstünde yürüyordu |

## Birinci şahıs eller

| Poz | Sonuç |
| --- | --- |
| Yumruk (boş el) | İyi |
| Tutuş (eşya, itme, uzanma) | İyi |
| Bardak | **Yeni:** parmaklar bir yandan, başparmak öteki yandan sarar |
