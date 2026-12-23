# 29 · Faz 2 issue listesi ve sırası

> **Durum (2026-12-21):** Efe'nin Faz 2 kapsamı. Demo issue'ları bittiği için ek kapsamdır; tasarımın tamamı **Öneri**dir ve Ferhat'ın onayını bekler (`oneri-onayi`). PR'lar draft açılır, merge edilmez.

| Sıra | Issue                                                           | İş                                 | Sistem                | Tasarım                                                                        | Bağımlılık |
| ---- | --------------------------------------------------------------- | ---------------------------------- | --------------------- | ------------------------------------------------------------------------------ | ---------- |
| 0    | [#139](https://github.com/Metaton0/mr-washee-washee/issues/139) | Tasarım belgeleri (bu dosyalar)    | docs                  | 26-30                                                                          | —          |
| A    | [#140](https://github.com/Metaton0/mr-washee-washee/issues/140) | Gün sonu ödül ekranı               | DayCycle, UI, Session | [27](27-gun-sonu-odul-ekrani.md)                                               | #139       |
| B    | [#141](https://github.com/Metaton0/mr-washee-washee/issues/141) | Mekan büyütme + depo + gizli dolap | Venue                 | [26 §1-2](26-mekan-ve-siparis.md)                                              | #139       |
| C    | [#142](https://github.com/Metaton0/mr-washee-washee/issues/142) | Online sipariş + kurye + hırsız    | Orders (yeni)         | [26 §4](26-mekan-ve-siparis.md#4-online-sipariş)                               | #139, #141 |
| D    | [#143](https://github.com/Metaton0/mr-washee-washee/issues/143) | Build modu + duvar yıkma           | Upgrades, Venue       | [26 §3](26-mekan-ve-siparis.md#3-build-modu-ve-duvar-yıkma)                    | #139, #141 |
| E    | [#144](https://github.com/Metaton0/mr-washee-washee/issues/144) | Borç / büyük mafya vadesi          | Economy               | [28](28-borc-ve-mafya.md)                                                      | #139       |
| F    | [#145](https://github.com/Metaton0/mr-washee-washee/issues/145) | Cozy pastel stil + mekan kedisi    | Venue                 | [12](12-gorsel-ve-assetler.md), [30](30-rastgele-olaylar-ve-mekan-kisiligi.md) | #139, #141 |

## Sıra neden böyle

- **A önce:** Mevcut sistemlerin üstüne kurulur, mekan değişikliğine bağlı değil; yayıncı için en görünür kazanç.
- **B, C ve D'den önce:** Depo teslim noktasıdır; build modu yeni ölçüye göre çalışır.
- **E bağımsız:** Economy içinde; A ile aynı anda gidebilir.
- **F en son:** Mekanın son ölçüsü ve oda düzeni (B, D) belli olunca modellenir; yoksa iki kez yapılır.

## Faz 2'den sonra (issue açılmadı)

- Rastgele günlük olaylar ve mekanın kişiliği (müdavimler, müzisyen): [30](30-rastgele-olaylar-ve-mekan-kisiligi.md).
- Gün sonu olay kartları: [27](27-gun-sonu-odul-ekrani.md#gün-sonu-olay-kartı).
- Gerilim eğrisi (6+. gün çarpanları): [28](28-borc-ve-mafya.md#gerilim-eğrisi).

## Varsayımlar

- "~1,5 kat" alan olarak alındı (kenarlar ~1,2 kat), tavan ve kapılar değişmedi.
- Ödül ekranı hesap defterinden **önce** gelir.
- Build modunda kalıcı değişikliği yalnızca host yapar (geliştirme ekranıyla aynı kural).
- Mafya vadesi yalnızca temiz para ile ödenir; demo içinde ödeme istenmez.
- Cozy stil, onaya kadar yalnızca draft PR'da durur; asıl oyun greybox kalır.
