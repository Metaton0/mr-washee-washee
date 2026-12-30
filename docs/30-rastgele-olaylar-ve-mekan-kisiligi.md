# 30 · Rastgele olaylar ve mekanın kişiliği

> **Öneri:** Bu dosyanın tamamı öneridir (Efe'nin notları, Faz 2, [#139](https://github.com/Metaton0/mr-washee-washee/issues/139)). Uygulama Faz 2'nin A–F aşamalarından **sonra** gelir ([29](29-faz2-issue-taslaklari.md)). Demo 1-5. günün senaryolu olayları ([05](05-demo-gunler.md)) değişmez.

## Neden

Her gün aynı akışta geçerse yayında sıkıcı görünür. Olay tohumdan seçilir ([08](08-teknik-mimari.md#temel-ilkeler-öneri) ilke 6), aynı tohum aynı olayları üretir.

> **Öneri (Efe, 2026-12-24, [#191](https://github.com/Metaton0/mr-washee-washee/issues/191); uygulandı):** Hiçbir olay belli bir güne bağlı değildir. **2. günden** itibaren her gün **0-2 olay** çekilir: ilki %85, ilki çıktıysa ikincisi %40. Hangisi, hangi gün ve günün hangi anında geleceği her yeni oyunda başkadır. Senaryolu olaylar ([05](05-demo-gunler.md)) yerinde kalır, rastgele olay onlara 70 sn'den fazla yaklaşmaz. Dünkü olay bugün tekrar etmez. Sayılar `RandomEventPool` asset'inde.

## Olay havuzu

| Id                 | Olay               | Ne olur                                                                                                                                              | Etkileşen rol                  |
| ------------------ | ------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------ |
| `event.power_cut`  | Elektrik kesintisi | 60 sn ışıklar söner, makineler durur, CCTV kapanır. Hileciler bu anı kullanır (sıklık ×2). Sigorta kutusu E ile açılır.                              | Çamaşırhaneci, hile tespitçisi |
| `event.inspector`  | Belediye müfettişi | Çamaşırhaneyi denetler: makineler çalışıyor mu, depo dağınık mı. Gazinoya yaklaşırsa sivil polis gibi davranır. Kötü not → +10 şüphe; iyi not → −10. | Çamaşırhaneci                  |
| `event.wedding`    | Düğün kafilesi     | Kapıya 6-8 kişilik neşeli grup gelir: çok içki, çok bahşiş, çok kavga riski.                                                                         | Barmen, kavgacı                |
| `event.grocer_tip` | Bakkalın ihbarı    | Mahalle bakkalı şüphelenir: o gün sivil polis sıklığı ×2. Bakkala çamaşır indirimi (−50 ₺) verilirse ihbar geri çekilir.                             | Çamaşırhaneci, kasiyer         |
| `event.celebrity`  | Ünlü müşteri       | Ünlü bir şarkıcı gazinoya gelir: masası ×3 gelir, ama hayranlar kapıda kalabalık yapar (+şüphe).                                                     | Herkes                         |

### Oyundaki hali (#191, öneri)

| Id                   | En erken gün | Şu an ne yapıyor                                                                                                                                                                       | Tablodan eksik kalan                                  |
| -------------------- | ------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------- |
| `event.power_cut`    | 2            | İçerisi kararır, yıkama ve CCTV durur, masadaki herkes için hile zarı bir kez daha atılır, müşteriler söylenir ve keyifleri yavaşça düşer. Depodaki sigorta kutusu E ile, yoksa 60 sn sonra kendiliğinden. | — |
| `event.wedding`      | 2            | Korna sesi, ardından 5 oyuncuda 6 kişi; şifreyi bilir, gazinoya oynamaya gelir.                                                                                                          | Fazla bahşiş ve kavga riski                           |
| `event.machine_leak` | 2            | Yıkayan bir makine (yoksa boştaki) su kaçırıp bozulur. Tek çalışan makineye dokunmaz.                                                                                                    | Yeni olay, tabloda yoktu                              |
| `event.celebrity`    | 2            | Ünlü konuk şifreyle gelir, masası ×3 gelir getirir; peşinden 4 çamaşır müşterisi (hayran) kuyruğu doldurur.                                                                              | Hayranların şüphesi                                   |
| `cheater_arrives`    | 3            | Var olan hileci olayı ([11](11-npc.md#hileciler)).                                                                                                                                       | —                                                     |
| `event.inspector`    | 4            | Arkaya da bakan bir denetçi habersiz gelir ([10](10-denge.md), alarm).                                                                                                                   | Makine ve depo düzeni notu                            |
| `event.grocer_tip`   | 4            | Plan dışı bir sivil polis daha gelir.                                                                                                                                                    | Bakkala −50 ₺ indirimle ihbarı geri çektirme          |
| `basket_carrier`     | 6            | Var olan sepetli ([11](11-npc.md#sepetli-npc)).                                                                                                                                          | —                                                     |

- Olay havuzu veriyle tanımlı (`RandomEventPool`: id, hangi günden sonra, ağırlık). Yeni olay = havuza bir satır + onu dinleyen sistemde etkisi.
- **Henüz yok:** Gün başında hesap defterinde bir "gazete köşesi" olayı önceden ima eder ("Bugün mahallede düğün var"), böylece ekip hazırlanır.

## Mekanın kişiliği

İnsanlar mekana bağlanır, yayıncılar kendi mekanlarından söz eder.

- **Mekan kedisi (maskot):** çamaşırhanede gezen, makinenin üstünde uyuyan, bazen raftan eşya düşüren bir kedi. E ile sevilir (gün sonu "Kedi sever" ödülü, [27](27-gun-sonu-odul-ekrani.md)). Polis içerideyken kedi gazino perdesinin önüne oturur (küçük bir ipucu). Kedi kırılabilir eşya düşürebilir ama dövülemez.
- **Sabit müdavimler:** her oyunda tohumdan seçilen 3 isimli eski müşteri (ör. "Kemal Abi"). Her gün gelirler, kendi masaları ve huyları vardır; iyi bakılırlarsa sadık kalırlar, kötü bakılırlarsa başka gazinoya giderler.
- **Mekanın müzisyeni:** tam sürümde müzisyen kararıyla ([22](22-muzik-ve-ses.md)) bağlantılı; gazinoda sahnede çalan bir NPC. Polis gelince müzik değişir (açık soru [07](07-acik-sorular.md)).
- **Mekan adı:** yeni oyunda ekip mekana ad verir; gazete manşetlerinde bu ad geçer.

## Sistemler

| İş                 | Sistem                                                                    |
| ------------------ | ------------------------------------------------------------------------- |
| Olay havuzu, seçim | `DayCycle`                                                                |
| Olayların etkileri | İlgili sistem (`Machines`, `Customers`, `Suspicion`, `Cctv`) olayı dinler |
| Kedi               | `Venue` (F aşamasında maskot)                                             |
| Müdavimler         | `Customers`                                                               |
