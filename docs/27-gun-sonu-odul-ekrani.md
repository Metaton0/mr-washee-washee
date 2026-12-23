# 27 · Gün sonu ödül ekranı ("Günün Manşeti")

> **Durum (2026-12-21):** **Öneri** (Efe'nin Faz 2 kapsamı, [#139](https://github.com/Metaton0/mr-washee-washee/issues/139)). Referans: **Scam With Your Friends**'in gün sonu ekranı ([12](12-gorsel-ve-assetler.md#referans-oyunlar-ferhatın-beğendikleri)); mantığını alırız, birebir kopyalamayız. Sayılar [10](10-denge.md#faz-2-öneri-sayıları)'da.

## Amaç

Her gün sonunda **tüm oyunculara** günün komik özetini göstermek. Yayıncı için en çok paylaşılan ekran budur: "en çok müşteri döven: Ahmet". Hesap defterinin ([03](03-gun-dongusu.md#gün-sonu-hesap-ekranı)) yerini almaz, ondan **önce** gelir.

## Sıra

1. Oyuncular "Günü bitir"e basar → `DayEnded`.
2. **Ödül ekranı (gazete)** açılır. Herkes görür. ~20-30 sn, atlanabilir (her oyuncu kendi ekranında; host atlayınca herkes için kapanır).
3. Hesap defteri açılır (bugünkü akış, [UI README](../Assets/_Project/Systems/UI/README.md)).
4. Gün sonu **olay kartı** (bkz. aşağıda) varsa defterden sonra gelir.
5. Geliştirme / build modu ([26](26-mekan-ve-siparis.md#3-build-modu-ve-duvar-yıkma)).

## Görünüş

- **Gazete baskı animasyonu:** Ekrana dönen bir gazete gelir, durur. Mürekkep, siyah kontur (outline), kâğıt dokusu. Bu dil **yalnızca bu ekrana** aittir; oyunun 3D stili ([12](12-gorsel-ve-assetler.md)) ayrıdır.
- **Dinamik manşet:** Günün en büyük olayından üretilir. Şablonlar dil tablosunda (`Ledger` tablosu, anahtar `ledger.headline.*`), oyuncu ve mekan adı yer tutucuyla girer:
  - Çete kavgası kazanıldı → "Mahallede arbede: çamaşırcılar çeteyi kovdu"
  - Hırsız kaçtı → "Kargo paketi yine kayıp!"
  - Hiç olay yok → "Sakin bir gün: çamaşırlar tertemiz"
  - Öncelik sırası veriyle tanımlı (`HeadlineRule` listesi, ScriptableObject).
- **Ödül kutuları:** Her ödül bir sütun: karikatür çizim (greybox'ta düz ikon), oyuncunun adı, sayı, **damga** ("ŞAMPİYON", "REZİL") ve kısa bir sahne animasyonu (damga basılır, kâğıt sallanır).
- **Paylaşılabilir ekran görüntüsü:** "Fotoğrafını çek" tuşu (F12 dışında, oyun içi): gazete tek görüntü olarak `persistentDataPath/Screenshots/`'a kaydedilir. Steam ekran görüntüsü ayrıca çalışır.

## Ödüller

Bir ödül, değeri sıfır olan oyuncuya verilmez. Eşitlikte önce sayısı aynı olan oyunculardan oyuncu sırası küçük olan (tohumlu değil, deterministik).

| Id                   | Ad (TR)              | Ölçü                                                                    | Veri kaynağı                                              |
| -------------------- | -------------------- | ----------------------------------------------------------------------- | --------------------------------------------------------- |
| `award.breaker`      | En çok eşya kıran    | Kırdığı eşya sayısı                                                     | Props (yeni `PropBrokenBy`)                               |
| `award.brawler`      | En çok müşteri döven | Yere serdiği NPC                                                        | Combat (yeni `NpcKnockedDownBy`)                          |
| `award.cheat_hunter` | Hileci avcısı        | Yakaladığı hileci                                                       | Tables `CheaterCaught.CaughtBy` (var)                     |
| `award.thief_lost`   | Hırsıza kaçıran      | Kaçan hırsız varken paketi alması gereken / en yakın oyuncu             | Orders (yeni)                                             |
| `award.big_loser`    | En çok kaybettiren   | Kırdığı eşyaların tamir bedeli + yanlış suçlama                         | Props + Tables `CheatAccused`                             |
| `award.zen`          | Sakin kalan          | Hiç yumruk atmayan, en az eşya kıran                                    | Combat + Props                                            |
| `award.mvp`          | Günün yıldızı        | Puan: hileci ×3 + dışarı atılan ×2 + aklanan para / 100 + yapılan tamir | Hepsi                                                     |
| `award.reckless`     | Sorumsuz             | Takım arkadaşını itme + polis varken kavga                              | Combat                                                    |
| `award.bouncer`      | Kapı kulesi          | Kapıdan fırlatarak dışarı attığı NPC                                    | Combat `ThrownOut` (+ yeni oyuncu alanı)                  |
| `award.bartender`    | Rakı ustası          | Servis ettiği içki                                                      | Bar                                                       |
| `award.cat_friend`   | Kedi sever           | Mekan kedisini sevme (E) sayısı                                         | Venue maskotu ([12](12-gorsel-ve-assetler.md), F aşaması) |

- Ekranda en fazla **6** ödül: MVP her zaman, kalanlar o gün değeri en yüksek olanlardan. Böylece her gün farklı ödüller çıkar.
- Tek oyuncuda: ödüller "rekor" olarak gösterilir (dünkünden iyi mi).

> **Öneri (#140'ta uygulanan hali):** MVP'den sonraki ödüller sabit bir öncelik sırasıyla seçilir (`AwardsConfig`: hileci avcısı, kabadayı, kapı görevlisi, fil dükkanda, pahalı dost, usta eller, zen), kazananı olmayan atlanır; "o gün değeri en yüksek" farklı birimleri (₺, adet) karşılaştırmayı gerektirdiği için ertelendi. Tek oyuncuda "rekor" gösterimi yok (önceki günün sayaçları kaydedilmiyor); tek oyuncu da ödül alır, yalnızca `award.zen` çıkmaz. Eklenen: `award.fixer` (Usta eller, en çok makine tamir eden). `award.big_loser` şimdilik yalnızca tamir bedelini sayar: yanlış suçlamalar sayılıyor ama ₺ karşılığı kararlaştırılmadı. Henüz yok: `award.thief_lost` (#142), `award.reckless`, `award.bartender`, `award.cat_friend` (olayları yayınlanmıyor).

## Veri toplama (teknik)

- **Host hesaplar.** `DayStats` (düz C#) gün boyunca olayları dinler, oyuncu kimliğine (`PlayerId`) göre sayar. Gün sonunda `AwardCalculator` (düz C#, test edilir) ödülleri seçer.
- Sonuç tek RPC ile tüm istemcilere gider: `DayAwards { day, headlineId, args[], awards[{id, playerId, value}] }`. İstemci yalnızca gösterir.
- Bugün olaylarda oyuncu kimliği yok (`PropBroken`, `ThrownOut`, `BrawlHappened`). Var olanlar **değiştirilmez** ([AGENTS](../AGENTS.md)); `Shared`'a yeni olaylar **eklenir**: `PropBrokenBy { propId, playerId }`, `NpcKnockedDownBy { npcKey, playerId }`, `NpcThrownOutBy { npcKey, playerId }`. Kimliği bilinmeyen kırılma (NPC kırdı) sayılmaz.
- `state.stats` ([19](19-kayit.md#kaydedilenler-demo)) zaten var: oyunun toplam rekorları (ör. toplam kırılan eşya) buraya eklenir; günlük sayaçlar kaydedilmez.

## Gün sonu olay kartı

> **Öneri** (Efe'nin notu: "2-3 seçenekli kısa olay kartları; hikaye ve dallanma ucuza elde edilir").

- Hesap defterinden sonra, bazı günler **bir kart** çıkar. Kart: kısa metin + 2-3 seçenek. Seçimi host yapar (defterdeki "Devam" gibi), oyuncular sesli tartışır.
- Örnek: "Polis şefinin yeğeni iş istiyor." → **İşe al** (günlük 30 ₺, şüphe artışı −%20, 5 gün) / **Reddet** (+5 şüphe).
- Kartlar veriyle tanımlı (`EventCardDefinition`: id, metin anahtarı, seçenekler, her seçeneğin etkisi, hangi günlerden sonra çıkabilir, tekrar edebilir mi). Seçim kayıtta id olarak durur (`state.flags`), dallanma bayraklarla yapılır ([06](06-tekrar-oynanabilirlik.md#dallanan-seçimler)).
- Demo 1-5. gün: kart yok (akış değişmez), ya da yalnızca 3. gün çete seçimi kart görünümüne taşınabilir (görsel değişiklik, kural aynı).

## Sistemler

| İş                              | Sistem                                            |
| ------------------------------- | ------------------------------------------------- |
| Sayaç, ödül seçimi, manşet, RPC | `DayCycle` (mantık) + `Session` (bağlama)         |
| Gazete ekranı, ekran görüntüsü  | `UI`                                              |
| Oyuncu kimlikli yeni olaylar    | `Shared` (ekleme) + `Props`, `Combat` (yayınlama) |
| Olay kartları                   | `DayCycle` (sonraki faz)                          |
