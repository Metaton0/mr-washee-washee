# İlerleme: eşya ve karakter yenileme (#194)

Oturum kesilirse buradan sürdürülür. `[x]` bitti ve commit'lendi, `[~]` yapılamadı (sebebi satırda), `[ ]` sırada.

Sıra: Çamaşır makinesi → E1 → karakter 1. tur → E2 → E3 → karakter 2. ve 3. tur → E4 → E5 → E6.

## Çamaşır makinesi

- [x] Çamaşır makinesi (`Washer_*`): paketin hazır dosyaları, bire bir

## E1 · Çamaşırhanenin ana eşyaları

- [x] 1. Kurutma makinesi, 3 seviye
- [x] 2. Tezgah, 3 seviye
- [x] 3. Bekleme sandalyeleri
- [x] 4. Eski televizyon

## E2 · Çamaşırhane, küçük eşyalar

- [x] 5. Su sebili
- [x] 6. Tezgah radyosu
- [x] 7. Tezgah bilgisayarı
- [x] 8. Tezgah düğmeleri
- [x] 9. Katlama masası ve bohça
- [x] 10. Çamaşır sepetleri
- [x] 11. Torbalar ve kutular
- [x] 12. Tel çamaşır arabası
- [x] 13. Deterjan otomatı ve raf
- [x] 14. Çöp, kova, uyarı tabelası, paspas
- [x] 15. Duvar panoları ve tabelalar
- [x] 16. Askı, ip ve flamalar
- [x] 17. Tavan çamaşır askısı
- [x] 18. Tavan vantilatörü
- [x] 19. Çamaşırhane lambaları
- [x] 20. Bitkiler

## E3 · Gazino

- [x] 21. Oyun masası, 3 seviye
- [x] 22. Sandalye, 3 seviye
- [x] 23. Tek kollu makine
- [x] 24. Yazar kasa
- [x] 25. Kamera masası
- [x] 26. Bar tezgahı
- [x] 27. Bar taburesi
- [x] 28. Bar sarkıtı
- [x] 29. Neon ördek tabelası
- [x] 30. Gazino lambaları
- [x] 31. Perdeli geçit
- [x] 32. Duvar tablosu ve dekor tablosu
- [x] 33. Kupa, içki ve şişe
- [x] 34. Tabak ve börek

## E4 · Depo ve alarm

- [x] 35. Gizli geçit dolabı
- [x] 36. Suratlı kazan
- [x] 37. Sigorta kutusu
- [x] 38. Koliler ve kargo paketi
- [x] 39. Para yığını ve çamaşır
- [x] 40. Alarm örtüleri
- [x] 41. İkaz lambası
- [x] 42. Sivil polis ipuçları
- [x] 43. Haraç zarfı ve sopa
- [x] 44. Yaya telefonu

## E5 · Sokak

- [x] 45. Dükkan cephesi
- [x] 46. Taksi
- [x] 47. Diğer araçlar
- [x] 48. Bank, çöp ve sokak eşyaları

## E6 · Oyunda olmayanlar (yeni eklenecek)

- [x] 49. Mekan kedisi
- [x] 50. Dekor: halı
- [x] 51. Dekor: ayaklı lamba
- [x] 52. Defterler ve gazete

## Karakterler 1. tur

- [x] `retired_uncle`
- [x] `gang_member`
- [x] `neighbour`
- [x] `aunt`

## Karakterler 2. tur

- [x] `gang_leader`
- [x] `tracksuit_youth`
- [x] `glutton`
- [x] `courier`
- [x] `thief`
- [x] `mechanic`
- [x] `rocker`
- [x] `office_woman`
- [x] `hipster`
- [x] `tourist`
- [x] `curly_woman`

## Karakterler 3. tur

- [x] `employee`
- [x] `student`
- [x] `housewife`
- [x] `suit_clerk`
- [x] `old_man`
- [x] `jogger`
- [x] `diva`

## Tur sonu kontrolleri

| Tur | EditMode testleri | Console | Push |
| --- | --- | --- | --- |
| E1, E2 (1-20) | 1952 testten 1951 geçti, 1 elle çalıştırılan test atlandı | temiz | sonda, tek seferde gitti |
| E3-E6 (21-52) | 1957 testten 1956 geçti, 1 atlandı | temiz | sonda, tek seferde gitti |
| Karakterler (22) | 1957 testten 1956 geçti, 1 atlandı | temiz | sonda, tek seferde gitti |
| Son hal | 1958 testten 1957 geçti, 1 atlandı | temiz | gitti |

## Yapılamayanlar ve notlar

Yapılamayan grup ya da karakter yok. Fotoğraftan geride kalan yerler ve bilerek yapılan farklar:

**Fotoğraftan geride kalanlar**
- Karakterler fotoğraftaki yakın plan kaliteye ulaşmıyor: üçgen sınırı (35 bin) ve oyun kaplaması yüzünden saç teli, kumaş ve deri dokusu daha sade. Pantolonlar boru gibi, omuzlar biraz iri.
- Memurun boynu uzun ve ince; yaşlı adamın ağız çizgisi, çete liderinin şapka şeridi pürüzlü; çete üyesinin yakasında koyu leke var; rockçının saçı daha düz; hırsızın bandanası desensiz; divanın gözlük camı renksiz.
- Oturanlarda kol altındaki koyu gölge lekesi sırttan görünüyor; oburun ceketi otururken kenardan açılıyor.
- Yüz ve gövde fotoğraflarında ifade ve kıyafet farklı; yüz `-yuz.jpg`'den, kıyafet `-govde.jpg`'den alındı.

**Bilerek yapılan ölçü farkları (%2'den büyük)**
- Alarm masa örtüsü 5 cm aşağıdan başlar (fişleri örtsün diye). Perde kasası kalın. Dükkan tentesi ve vitrin çiçekliği dışarı taşar. Sigorta kutusunun kapağı açık durur, kutuyu solda 14 cm aşar.
- Minibüs 24 cm alçaldı (eski bagaj fotoğrafta yok), kamyonetin raf payı 11 cm yükseldi, küçük araba 3 cm alçaldı.
- Çarpışma kutuları değişmedi.

**Notlar**
- Gezen maskot kedi (oynanış) listede yoktu, dokunulmadı; fotoğraftaki kedi vitrinin altında duran süstür. Mekanda bu yüzden iki kedi var.
- Satın alınan dekorların yerleri (`Upgrades_Decor`) `Venue` sahnesinde kurulu değil; dekor satın alınca sahnede bir şey görünmüyor. Bu işten önce de böyleydi. Kilim, lamba ve portre süs olarak konuldu.
- Host'ta masa ve sandalyelerin üç seviyesi üst üste görünüyordu; düzeltildi (`TierOnly`).
- Karşılaştırma resimleri: `docs/uretim/karsilastirma/yenileme/`.
