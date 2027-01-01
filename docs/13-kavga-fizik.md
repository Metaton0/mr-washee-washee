# 13 · Kavga ve fizik

> **Durum:** Hissin hedefi **karar** (Ferhat'ın referans videosu, 2026-12-13). Aşağıdaki eylemler, sayılar ve ağ yöntemi **öneri**; değişirse burada güncellenir. Dost teması: **yalnızca itme**, karar (Ferhat, 2026-12-13).

## Referans

Ferhat'ın verdiği fizik referansı (görseli değil, **fiziği** örnek alınır): [YouTube Shorts: PmvfXZOOgZg](https://youtube.com/shorts/PmvfXZOOgZg). Birinci şahıs, iki yumruk, eve musallat olan bir hayaleti dövmek. 27 saniye, kare kare izlendi:

| An | Ne oluyor | Bizim için anlamı |
|---|---|---|
| 0:02 | Yaklaşan hayalete tek yumruk, hayalet anında ekrandan uçuyor | Küçük yumruk, devasa savrulma |
| 0:04 | Oyuncu kırmızı bir koltuğu kucaklayıp hayalete fırlatıyor | Büyük eşyalar tutulup fırlatılır |
| 0:06 | Hayalet bir masanın üstüne katlanıyor | Ragdoll mobilyaya çarpıp şekil alır |
| 0:08 | Rafta "Bira: hasarı artırır" yazan eşya | İçki = güç (bizde barmen) |
| 0:09 | Vuruşta parçacık patlaması | Her vuruş görünür bir "pof" bırakır |
| 0:12 | Hız çizgileri, tahta çit kıymık saçarak kırılıyor | Fırlayan beden eşyayı kırar |
| 0:15-0:17 | Şişe ve eşya fırlatma, uzakta mobilyaya çarpma | Atılan her şey fizikli |
| 0:18 | Ragdoll yerde, etrafa kağıt ve kitap saçılmış | Çarpma etrafı dağıtır |
| 0:20, 0:23 | Elde sopa, elde şişe | Yakın dövüş eşyaları |
| 0:26 | Vurulan sendeliyor, düşmeden toparlanıyor; düşman tekrar tekrar geri geliyor | Sendeleme ile yere düşme ayrı; ölüm yok, kalkıp tekrar gelir |

**Hissin sırrı:** güç orantısızlığı. Sade bir yumruk, saçma derecede büyük bir sonuç doğurur. Kimse ölmez, herkes sendeleyip kalkar, etraf dağılır. Kan yok, şiddet "tatlı" ve komik.

## Eylemler (öneri)

Her oyuncu dövüşebilir; **kavgacı** rolü bunda belirgin şekilde daha iyidir (bkz. [02-roller.md](02-roller.md#2-kavgacı-güvenlik)).

| Eylem | Tuş (öneri) | Ne yapar |
|---|---|---|
| Yumruk | Sol tık | Kısa vuruş. Hedefi iter ve **sendeletir**. |
| Güçlü yumruk | Sol tık basılı tut, bırak | Doluma göre güç. Tam dolunca hedef **ragdoll olup fırlar**. |
| İtme (omuz) | Sağ tık | Hasarsız itme. Kalabalıkta yol açar, hedefi geri savurur. |
| Tut | E | Eşya (sandalye, şişe, çamaşır sepeti, tabure) ya da **sersem** bir NPC'yi yakasından tutar. |
| Fırlat | Tutarken sol tık | Tutulanı bakılan yöne fırlatır. Kapıdan dışarı fırlatılan NPC **dışarı atılmış** sayılır. |
| Eşyayla vur | Elde sopa/şişe varken sol tık | Yumruktan güçlü. Şişe ilk vuruşta kırılır. |

> **Öneri (elde duruş, #186):** Eller tuttuğu, vurduğu ve bastığı şeye değer; öteki oyuncular da öyle görür. Büyük eşya iki elle yanlarından, ince eşya (şişe, sopa) sağ elle sapından, sersem kişi iki elle yakasından tutulur. Fırlatılan şey nişan alınan yere gider, fırlatılan kişi bütün bedeniyle uçar. Yere serilen oyuncu sırtüstü yatar ve elindeki öne savrulur. Sayılar `PlayerConfig` ve `CharacterSet`'te.

> **Karar (daha güçlü fırlatma, oyun testi, Efe 2026-12-27; sayılar öneri):** Fırlatma hızı 12 yerine 17 m/sn; ağır eşya da en az hızın %55'iyle gider (eskiden %35). İki işi olan eşyada (paket) E'ye kısa basınca açılır, basılı tutunca ele alınır. Sayılar `PlayerConfig`'te.

> **Karar (boşta el görünmez, Ferhat 2027-01-01):** Oyuncunun kendi ekranında, işi olmayan el görünmez. Vururken ve iterken iki el gelir ve kısa süre gardda kalır; eşyayı yalnızca tutan el, E'yi yalnızca uzanan sağ el gösterir. Öteki oyuncuların gördüğü karakter değişmez.

### Durumlar

```
Ayakta → (vuruş) → Sendeliyor → (vuruş sayısı doldu ya da güçlü yumruk) → Yerde (ragdoll, sersem) → Kalkıyor → Ayakta
                                                                         ↘ (tutulup kapıdan atıldı) → Dışarıda
```

- **Sendeliyor:** kısa bir geri itme ve animasyon, kontrol kısa süre kaybolur. Video 0:26.
- **Yerde (sersem):** tam ragdoll, sonra birkaç saniye baş dönmesi. Bu sırada **tutulabilir**.
- **Sersemliğin görünüşü (karar, Ferhat 2027-01-01):** NPC'nin başının etrafında plastik ördekler ve belli belirsiz sarı bir çizgi döner (klasik çizgi film bayılması).
- **Kalkıyor:** ragdoll'dan kalkış animasyonuna yumuşak geçiş. Kalkan NPC tekrar saldırabilir (video: hayalet hep geri geliyor).
- Ölüm yok, kan yok. Kavganın sonu "dışarı atmak"tır.

### Başlangıç sayıları (öneri, `CombatConfig` SO'ya yazılır)

| Değer | Kavgacı | Diğer roller |
|---|---|---|
| Sersemletmek için yumruk | 2 | 4 |
| Güçlü yumruk dolum süresi | 0,4 sn | 0,8 sn |
| Güçlü yumruk savurma çarpanı | ×2 | ×1 |
| Sersem NPC'yi tek başına taşıma | Evet, normal hız | Evet, yavaş (%50) |
| Yumruk bekleme süresi (öneri, #191; eskiden 0,35 / 0,45) | 0,25 sn | 0,3 sn |
| Yerde kalma (NPC) | 3 sn | |
| Yerde kalma (oyuncu, çeteci vurursa) | 3 sn, sonra kalkar | |
| Çeteci sersemletmek için | Normal NPC'nin 2 katı vuruş | |

Sayılar bir hissi tarif eder, son ayar oyun testinde yapılır. Denge dokümanı ([10-denge.md](10-denge.md#çete-gangconfig)) çete kavgasının sonuç kurallarını (90 sn, kazanma/kaybetme) tutar; vuruş sayıları burada.

## Dışarı atma

- Hedef sersemken **tutulur** (E), kapıya taşınır ya da kapıya doğru **fırlatılır**.
- Kapının dışındaki bölgeye (trigger) düşen NPC dışarı atılmış sayılır, `ThrownOut` olayı yayılır, NPC sahneden yürüyerek çıkar.
- Kapıdan karşıya fırlatılan bir sorunlu müşteri, bu oyunun "klip anı"dır. Kapı eşiği geniş tutulur ki fırlatma kolay tutsun.

## Kırılabilir eşyalar

Video 0:12 ve 0:18'deki gibi: fırlayan beden ya da fırlatılan eşya çarptığı şeyi kırar ve etrafı dağıtır.

| Eşya | Kırılır mı | Tamir (gün sonu, öneri) |
|---|---|---|
| Şişe, bardak | Evet, tek vuruşta | 5 ₺ |
| Sandalye, tabure | Evet, 2 sert çarpmada | 30 ₺ |
| Ahşap gazino masası | Evet, güçlü yumrukla fırlayan beden çarparsa | 120 ₺ |
| Perde (çamaşırhane ↔ gazino) | Yırtılır | 40 ₺ |
| Çamaşırhane vitrin camı | Evet | 150 ₺ |
| Çamaşır makinesi | Hayır, ama **bozulur** (bkz. `Machines`) | Bakım |
| Kağıt, kartlar, fiş, çamaşır | Kırılmaz, **saçılır** | — |

> **Öneri (eşyaya vuruş, #191, Efe'nin isteği 2026-12-24):** Yumruk, itme ve eldeki sopa/şişe eşyaya da değer. Serbest eşya bakılan yöne savrulur, itme hasar vermez. Sade yumruk şişeyi ve (iki vuruşta) sandalyeyi, sopa bunlara ek olarak vitrin camını, tam dolu güçlü yumruk masayı da kırar. Nişangahın altındaki hedef önce gelir; sandalyede oturana vurunca vuruş sandalyeye değil kişiye gider. Tamir bedeli ve şüphe kuralları aynıdır. Sayılar `CombatConfig`'te ("Eşyaya vuruş").

- **Masası ya da sandalyesi kırılan müşteri** kalkıp başka yere geçer (oyun testi, Efe 2026-12-27, [11](11-npc.md#müşteri-tipleri)).
- Kırılan eşyalar gün sonu hesabında **"Tamir"** satırı olarak çıkar (kirli ya da temiz paradan, bkz. [10-denge.md](10-denge.md)).
- Teknik yol: her kırılabilir eşyanın **önceden parçalanmış** (pre-fractured) bir versiyonu olur. Sağlam model kırılınca kapanır, parçalar açılır ve fırlar. Gerçek zamanlı parçalama yok.
- Enkaz **6 sn** sonra küçülüp kaybolur. Aynı anda en fazla ~40 enkaz parçası.

## Şüpheye etkisi

Kavganın **nerede** olduğu önemli: gazino gizli, çamaşırhane sokaktan görünür.

| Olay | Şüphe (öneri) |
|---|---|
| Büyük arbede (çete kavgası) | +25 ([10-denge](10-denge.md) ile aynı) |
| Biri dışarı atıldı (sokakta olay) | +2 ([10-denge](10-denge.md) ile aynı) |
| Kavga **çamaşırhane tarafında** oldu | Her olay ×2 |
| Çamaşırhane vitrin camı kırıldı | +5 |
| İçeride **sivil polis** varken kavga | +10 ek |

Kavga sistemi şüpheyi doğrudan değiştirmez: `BrawlHappened { yer, büyüklük }`, `PropBroken { eşya, yer }`, `ThrownOut { npc }` olaylarını yayar, `Suspicion` dinler (bkz. [08-teknik-mimari.md](08-teknik-mimari.md#temel-ilkeler-öneri)).

## 3. gün: çete kavgası

- Oyuncular "kavga et" derse çeteciler (oyuncu sayısına göre 1-3 kişi) saldırır. Çeteciler normal NPC'den dayanıklıdır ve **oyuncuları da yere düşürür** (3 sn).
- Mekandaki her şey silahtır: sandalyeler, şişeler, sepetler. Video 0:04'teki koltuk fırlatma anı burada olur.
- Kazanma: tüm çeteciler sersemletilip **dışarı atılır**. Kaybetme ve süre kuralları: [10-denge.md](10-denge.md#çete-gangconfig).
- Kavga bitince kırılanların hepsi gün sonu tamir satırına yazılır. Kavga etmek bedava değildir; haraç ödemekle kavga arasındaki seçim bu yüzden gerçek bir seçim olur.

## Bira ve rakı (öneri, barmenle bağ)

Video 0:08'deki "bira hasarı artırır" fikrinin bizdeki karşılığı:

- Barmen bir oyuncuya içki verebilir. İçen oyuncunun güçlü yumruğu **×1,5** olur, 60 sn sürer.
- Bedeli: kamera hafifçe sallanır, yürüme hafif sapar. Yayın için komik, göz yormayacak kadar hafif.
- Çete gelmeden kavgacıya bira hazırlamak, barmen için küçük bir takım oyunu anı olur.

## Dost teması

**Karar (Ferhat, 2026-12-13): yalnızca itme.** Arkadaşını itip sandalyeye düşürebilirsin, ama yumruk takım arkadaşına hasar vermez ve onu sersemletmez. Böylece yayında şaka anı olur, çete kavgasında kazara takım çökmez.

## His ayarları

- **Vuruş anı donması** (hit-stop): 50-70 ms. Vuruşun ağırlığını verir.
- **Kamera sarsıntısı:** küçük ve kısa. Tam ekran flaş yok, göz yorulmaz.
- **Yumruklar ekranda büyük** (video 0:01), vuruşta öne atılır.
- **Ragdoll:** savrulan bedenler biraz "hafif" ayarlanır (ör. düşük kütle, yüksek savurma kuvveti) ki uzağa ve komik uçsun.
- **Vuruş efekti:** küçük bir toz ya da çamaşırhaneye özel **sabun köpüğü** patlaması (öneri; görsel stil kararına bağlı, bkz. [12-gorsel-ve-assetler.md](12-gorsel-ve-assetler.md)).
- **Ses:** tok "pof" vuruşlar, tahta çatırtısı, cam şıngırtısı (CC0).

## Ağ (öneri)

Ağ kütüphanesi **FishNet** (bkz. [09-ag.md](09-ag.md)). Host otoritedir; istemci vuruşu hemen hisseder, sonucu host belirler.

| Şey | Kim simüle eder | Ağda ne gider |
|---|---|---|
| Oyuncu hareketi | Her oyuncu kendi karakterini **tahminle** (FishNet client-side prediction), host düzeltir | Girdi + durum |
| Yumruk / itme | İstemci animasyonu, sesi, hit-stop'u **hemen** oynatır; host vuruşu doğrular (mesafe, açı, biraz gecikme toleransı) ve kuvveti uygular | "Vurdum: hedef, yön, güç" isteği |
| NPC sendeleme / ragdoll | **Host** | Ragdoll sırasında yalnızca **pelvis** konumu/dönüşü (~20 Hz); kol ve bacakları her istemci yerelde simüle eder |
| Tutulan eşya / NPC | Tutan oyuncunun elinde (tahminli) | Tutma/bırakma olayı |
| Fırlatılan eşya | Host'un fiziği, FishNet **rigidbody tahmini** ile istemci de anında görür | Rigidbody durumu |
| Kırılma | Host karar verir | `PropBroken` olayı (eşya kimliği, çarpma yönü) |
| Enkaz, saçılan kağıtlar | **Her istemci yerelde**, kozmetik | Hiçbir şey |

- Enkaz istemciler arasında birebir aynı olmak zorunda değil; oyunu etkilemez. Bu ağ yükünü çok azaltır.
- Sınırlar (performans, öneri): aynı anda en fazla ~12 ragdoll, ~30 ağda senkron fizik eşyası, ~40 enkaz parçası.
- Lag telafisi (lag compensation) FishNet'te ücretli bir özellik. Co-op'ta gerek yok; host vuruş doğrularken cömert tolerans kullanır.

## Görevler

- #6 Birinci şahıs oyuncu: tahminli hareket, ekranda yumruklar, tutma/fırlatma
- #16 Dövüş ve dışarı atma (`Combat`)
- Kırılabilir eşyalar ve tamir (`Props`), yeni görev
- #17 / #28 Çete kavgası
- #4 FishNet + FishySteamworks lobisi
