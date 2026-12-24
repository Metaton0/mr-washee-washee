# Hata takibi (#191)

Durumlar: **Test** = regresyon testi var ve geçiyor. **Oyunda** = Play'de de görüldü. Yalnızca "Test" yazan madde oyunda ayrıca denenmedi.

## Kod denetiminden çıkanlar

| No | Öncelik | Sorun | Çözüm | Doğrulama |
| --- | --- | --- | --- | --- |
| A1 | Yüksek | Yanlış yönlendirilen kumarcı çamaşır geliri üretiyordu | Makine ayrılmayan müşteri yıkamaz, para bırakmaz | Test |
| A2 | Yüksek | Müşteri para aklayan makineye yollanıyordu | Seçimde makinenin boş olmasına bakılır | Test |
| A3 | Yüksek | İki kişi içki taşıyınca bar kilitleniyordu | Taşıyanlar küme olarak eşitlenir | Test |
| A4 | Yüksek | İçki taşırken oyundan düşen oyuncu barı kilitliyordu | Oyuncu ayrılınca içkisi silinir | Test |
| A5 | Orta | Sandalyesi ya da masası kırılan müşteri havada oturuyordu | Müşteri ayağa kalkar | Test |
| A6 | Yüksek | Üçüncü masa müşteri kapasitesini artırmıyordu | Satın alınca ve kayıttan yüklenince kapasite artar | Test |
| A7 | Orta | Şifreyi bilen polis sıradan replikleri kullanamıyordu | Replikler akış kurulurken bağlanır | Test |
| A8 | Orta | Makineyi kendi kullanan müşteri tam ücret ödüyordu ([docs/10](../10-denge.md) yarısı der) | `MachineConfig` içinde %50 | Test |
| A9 | Orta | Dekorun keyif bonusu müşteriye yansımıyordu | Bonus akışa bağlandı | Test |
| A10 | Düşük | Her karede geçici dizi üretimi | Dört yerde tekrar kullanılan liste; `BasketCounter` aynı kaldı | Test |
| B1 | Kritik | Sipariş ekranını ya da kamerayı kapatan ESC oturumu da kapatıyordu | ESC önce açık pencerenindir; sonra duraklat menüsünü açar | Test + Oyunda (sipariş ekranı) |
| B2 | Yüksek | Ödenemeyen rüşvet borcu kayıtta kayboluyordu | Borç yalnızca ödenince silinir | Test |
| B3 | Yüksek | Gece şüphe düşüşü her yüklemede tekrarlanıyordu | Günde bir kez uygulanır | Test |
| B4 | Yüksek | Sonradan katılan oyuncu son kaydı almıyordu | Katılınca son kayıt gönderilir | Test |
| B5 | Yüksek | Sipariş stoku kaydedilmiyordu | Kayıt sürümü 7, geçiş ve örnek kayıt | Test + Oyunda (kaydet, çık, devam et) |
| B6 | Orta | Onaylanmış gün raporu sonradan katılanda yeniden açılıyordu | Onaylanan rapor açılmaz | Test |
| B7 | Orta | `DebtSettled` durum güncellenmeden yayınlanıyordu | Önce durum, sonra olay | Test |
| B8 | Orta | Çete kavgası sürerken gün bitince manşet yanlıştı | Manşet sonuç kesinleşince seçilir | Test |
| B9 | Orta | Bekleyen yerleştirme sayısı azalmıyordu | Yerleştirince azalır | Test |
| B10 | Orta | Çıkışa yol bulamayan hırsız takılıyordu | Öteki çıkışları dener | Test |

## Görsel ve animasyon

| No | Öncelik | Sorun | Çözüm | Doğrulama |
| --- | --- | --- | --- | --- |
| G1 | Yüksek | Fincan bileğin ve elin içinden geçiyordu ([00-hata](referans/00-hata.png)) | Kupa kulbu dışa döndü, el kupayı yandan kavrar | Test + Oyunda (7 karakter) |
| G2 | Orta | Kısa boylu müşterinin kart tutan eli yüzüne giriyordu | Kartlar her boyda yüzün altında ve önünde | Test + Oyunda |
| G3 | Orta | Koltuk altında delik gibi görünen kumaş | Altta kalan kumaş silinir, kumaş iki yüzlü çizilir | Oyunda |
| G4 | Yüksek | Dışarıda gölgede duran kişiler simsiyahtı | Kapıdan çıkınca iç mekan ışık verisi bırakılır (`OutdoorLit`) | Test + Oyunda |
| G5 | Yüksek | Birinci şahısta kupa avucun içinden geçiyordu | Kupa için ayrı el modeli: parmaklar bir yandan, başparmak öteki yandan | Oyunda |
| G6 | Orta | Yanından geçen müşteri sandalyeyi deviriyor, sandalye öyle kalıyordu | NPC'nin değdiği sandalye kayar ama devrilmez | Test + Oyunda (5 gün, devrilen yok) |
| G7 | Yüksek | Yolun karşısına geçen yaya asfaltın 14 cm üstünde yürüyordu | Ayak yüksekliği zemin kutularından bulunur | Test + Oyunda (15.456 ölçüm, en çok 5 cm, bordürde) |
| G8 | Düşük | Yaşlı adamın saç kıvrımlarının arasından deri görünüyordu | Altına dolgu saç kütlesi | Oyunda |
| G9 | Düşük | Kaçan hırsızın elindeki koli ondan 1 sn önce yok oluyordu | Hırsız koliyle birlikte gider | Oyunda |
| S1 | Orta | Araçların motor sesi yoktu | Kodla sentezlenen ses, hıza göre incelir | Test + Oyunda (çalıyor) |

## Arayüz

| No | Öncelik | Sorun | Çözüm | Doğrulama |
| --- | --- | --- | --- | --- |
| U1 | Yüksek | Duraklat menüsü ve ayar ekranı yoktu; iki kez ESC oturumu soru sormadan kapatıyordu | Duraklat menüsü, ayarlar ([docs/21](../21-kontroller-ve-arayuz.md)) | Test + Oyunda |
| U2 | Yüksek | Gün sonu defteri ve gazetesi açılınca fare kilitli kalıyordu, düğmelere basılamıyordu | Ekran açıkken fare serbest, kapanınca eski hali | Test + Oyunda |
| U3 | Yüksek | "Mekanı gez" ile girince `EventSystem` yoktu, hiçbir düğme tıklanamıyordu | Duraklat menüsü eksikse kendisininkini açar | Oyunda |
| U4 | Orta | Ana menüde deneme metni ("ğüşıİöçĞÜŞÖÇ") yazıyordu | Oyunun adı ve alt başlık | Oyunda |
| U5 | Orta | Tab defteri yoktu (tuş vardı, bir şey yapmıyordu) | Üç sayfalı defter: Bugün, Notlar, Dün | Test + Oyunda |
| U6 | Düşük | Gazetenin düğmeleri uzayıp kareye dönüyordu | Satır yüksekliği sabit | Oyunda |
| U7 | Orta | Sipariş ekranından ya da kameradan kalkınca ekran bir an yeniden açılıyordu (uzaktaki oyuncuda gecikme kadar) | `DeskSeat`: host onaylayana kadar ekran kapalı kalır | Test + Oyunda |
| U8 | Yüksek | Mikrofon sürücüsü yanıt vermeyince oyun, oyuncu doğduğu anda tümüyle donuyordu; tek kişilik oyunda bile mikrofon açılıyordu | `PartyMicInput`: mikrofon ancak ikinci oyuncu gelince açılır | Test + Build (sürücü takılıyken tek oyuncu açılıyor) |

## Steam lobisi

| No | Öncelik | Sorun | Çözüm | Doğrulama |
| --- | --- | --- | --- | --- |
| L1 | Kritik | Lobiyi kuran oyuncu bağlandığı anda kendi oturumundan atılıyordu: rol düğmeleri çalışmıyor, oyun siyah ekranda açılıyordu | Host'un kendi istemcisi numarasından tanınır (`HostClientRules`) | Test + Oyunda (Steam, 4 lobi) |
| L2 | Kritik | Ana menüye dönüp yeniden lobi kurunca hata çıkıyor, lobi açılmıyordu | Lobi sahnesi kapanınca eski ağ yöneticisi silinir | Oyunda (arka arkaya 4 lobi) |
| L3 | Yüksek | Host'un bağlantısı koparsa siyah ekranda kalınıyordu | Oturum kapanır, açıklama ve dönüş düğmesi çıkar; "Mekanı gez" ana menüye döner | Test + Oyunda (lobide, oyunda, "Mekanı gez"de) |
| L4 | Orta | Seçilen rol öteki düğmelerden zor ayırt ediliyordu | Kırmızı zemin, açık yazı, "Sen"; bağlantı hazır olmadan düğmeler kapalı | Oyunda |

## Vuruş

| No | Öncelik | Sorun | Çözüm | Doğrulama |
| --- | --- | --- | --- | --- |
| V1 | Yüksek | Yumruk, itme ve sopa eşyaya hiç işlemiyordu; eşya yalnızca fırlatılan şeyle kırılıyordu | Eşya da hedef: savrulur, vuruş sertse kırılır (`IHittable`, `HitTargeting`) | Test + Oyunda (sandalye, vitrin, masa) |
| V2 | Yüksek | Yumruk kenardaki duvara, sütuna ya da tezgaha sürtününce arkasındaki hedefe vurulmuyordu | Yalnızca gözle hedef arasına giren engel keser; nişan alınan hedef önce gelir | Test + Oyunda (ayakta ve oturan müşteri) |
| V3 | Orta | Kırılan sandalyenin görünmez gövdesi zeminin altına düşüyordu | Kırıkken gövde donmuş kalır | Oyunda |

## Gün sonu hesabı

| No | Öncelik | Sorun | Çözüm | Doğrulama |
| --- | --- | --- | --- | --- |
| H1 | Yüksek | Kırılan eşyanın tamir bedeli hiç alınmıyordu, hesapta "Tamir" satırı yoktu | `RepairPayment` oturumda kurulur | Test + Oyunda |
| H2 | Yüksek | 2. günden sonra hesap önceki günleri de topluyordu | Defter her hesap onayında sıfırlanır | Test + Oyunda |
| H3 | Yüksek | Hızlı tıklanan yumruklar yutuluyordu; önceki yumruk havadayken basılan tık kayboluyordu | Bir tık sırada bekler; bekleme süreleri kısaldı ([docs/13](../13-kavga-fizik.md)) | Test + Oyunda |
| H4 | Yüksek | E geç algılanıyordu: yalnızca o karede hedefe bakılıyorsa sayılıyor, host da ağ adımını bekliyordu | E 0,2 sn geçerli kalır, nişan payı var, host beklemeden uygular (müşteri yönlendirme 90 → 40 ms) | Test + Oyunda |
| H5 | Yüksek | Makineler doluyken "makineye" düğmesi basılınca sessiz kalıyordu; tuş çalışmıyor sanılıyordu | İpucu "Boş makine yok" / "Boş koltuk yok" olur | Test + Oyunda (makine) |
| H6 | Düşük | Yakından konuşan kişinin balonu ekranın üstünden taşıyordu | Balon küçüldükçe başın üstüne iner | Test + Oyunda |

## Açık

| Öncelik | Konu |
| --- | --- |
| Orta | Mikrofon sürücüsü takılıyken ikinci oyuncu katılırsa oyun yine donar: Unity mikrofonu yalnızca ana iş parçacığında açar. Windows yeniden başlatılınca sürücü düzelir |
| Düşük | `BasketCounter` her karede küçük bir dizi üretir |
