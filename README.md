# Mr Washee Washee

> Önde bir çamaşırhane. Perdenin arkasında gizli bir gazino.

**Mr Washee Washee**, 1-5 kişilik **co-op** bir mekan yönetimi oyunu. Oyuncular bir çamaşırhaneyi işletir gibi görünür; asıl iş, perdenin arkasındaki gizli odada büyüyen gazinodur. Polis şüphelenmesin, haraççılar köşeyi kapmasın, masalarda hile yapan kalmasın.

Yayıncı dostu (streamer-friendly) tasarlanıyor; hedef kitle öncelikle Türkiye'deki co-op oyun trendi.

## Durum

**Demo oynanabiliyor.** 1-5. günler baştan sona, tek oyuncuyla ya da birlikte oynanır. Motor Unity 6 (URP), ağ kütüphanesi FishNet; Steam P2P bağlantısı (1-5 oyuncu) planlanan yol ([docs/09](docs/09-ag.md)).

- Değişiklikler: [CHANGELOG.md](CHANGELOG.md)
- Projeyi devralmak, çalıştırmak, model üretmek: [docs/uretim/HANDOVER.md](docs/uretim/HANDOVER.md)
- Test ve performans sonuçları: [docs/uretim/QA_REPORT.md](docs/uretim/QA_REPORT.md)

## Dokümanlar

| Dosya | İçerik |
|---|---|
| [docs/01-vizyon.md](docs/01-vizyon.md) | Oyunun özü, ton, hedef kitle |
| [docs/02-roller.md](docs/02-roller.md) | 5 oyuncu rolü: çamaşırhaneci, kavgacı, hile tespitçisi, kasiyer, barmen |
| [docs/03-gun-dongusu.md](docs/03-gun-dongusu.md) | Gün başı, gün içi, gün sonu, ekonomi |
| [docs/04-sistemler.md](docs/04-sistemler.md) | Şüphe, polis, haraç, hileciler, CCTV, şifre, sepetler, büyüme |
| [docs/05-demo-gunler.md](docs/05-demo-gunler.md) | Demo: 1-5. günler adım adım |
| [docs/06-tekrar-oynanabilirlik.md](docs/06-tekrar-oynanabilirlik.md) | Rastgelelik, kayıtlar, dallanma, yaşlı adamın hikayesi |
| [docs/07-acik-sorular.md](docs/07-acik-sorular.md) | Henüz karar verilmemiş konular |
| [docs/08-teknik-mimari.md](docs/08-teknik-mimari.md) | Unity proje yapısı, sistemler, veri, isimlendirme |
| [docs/09-ag.md](docs/09-ag.md) | Steam P2P ve ağ kütüphanesi (FishNet) |
| [docs/10-denge.md](docs/10-denge.md) | Sayılar: para, şüphe, rüşvet, haraç, geliştirmeler, oyuncu sayısına göre ölçek |
| [docs/11-npc.md](docs/11-npc.md) | NPC'ler: müşteri tipleri, polis işaretleri, hile yöntemleri, CCTV, sepet, çete |
| [docs/12-gorsel-ve-assetler.md](docs/12-gorsel-ve-assetler.md) | Görsel stil adayları (karar açık), asset hattı, lisans kuralları |
| [docs/13-kavga-fizik.md](docs/13-kavga-fizik.md) | Kavga, ragdoll, kırılan eşyalar, fizik senkronu |
| [docs/14-git-ve-unity.md](docs/14-git-ve-unity.md) | Git LFS, Smart Merge, sahne/prefab çakışma kuralları |
| [docs/15-sesli-sohbet.md](docs/15-sesli-sohbet.md) | Yakınlık bazlı sesli sohbet (MetaVoiceChat) |
| [docs/16-baglanti-kopmasi.md](docs/16-baglanti-kopmasi.md) | Host/oyuncu düşmesi, kayıt dağıtımı |
| [docs/17-gelistirme-ortami.md](docs/17-gelistirme-ortami.md) | Ekip geliştirme ortamı: sabit sürümler, MCP'ler, skill'ler, ajan kurulumu |
| [docs/18-ekip-is-akisi.md](docs/18-ekip-is-akisi.md) | Ekip iş akışı: görev alma, durum etiketleri, branch, PR, alanlar |
| [docs/19-kayit.md](docs/19-kayit.md) | Kayıt formatı, demo → tam sürüm taşıma |
| [docs/20-dil.md](docs/20-dil.md) | Türkçe + İngilizce, yerelleştirme kuralları |
| [docs/21-kontroller-ve-arayuz.md](docs/21-kontroller-ve-arayuz.md) | Tuş haritası, defter, CCTV monitörü, kasa, HUD |
| [docs/22-muzik-ve-ses.md](docs/22-muzik-ve-ses.md) | Müzik kaynağı, gazino ses atmosferi, mixer |
| [docs/23-steam.md](docs/23-steam.md) | Test AppID 480, Steamworks, demo yolu, mağaza sayfası |
| [docs/24-test-ve-build.md](docs/24-test-ve-build.md) | GitHub Actions + GameCI: otomatik test ve build |
| [docs/25-obje-envanteri.md](docs/25-obje-envanteri.md) | Demodaki her objenin listesi (ölçü, oda, kırılır mı) ve onu denetleyen test |
| [docs/26-mekan-ve-siparis.md](docs/26-mekan-ve-siparis.md) | Faz 2 (öneri): mekan büyütme, depo + gizli dolap, build modu, duvar yıkma, online sipariş ve hırsız |
| [docs/27-gun-sonu-odul-ekrani.md](docs/27-gun-sonu-odul-ekrani.md) | Faz 2 (öneri): gün sonu gazete ödül ekranı, olay kartları |
| [docs/28-borc-ve-mafya.md](docs/28-borc-ve-mafya.md) | Faz 2 (öneri): büyük mafya vadesi, gerilim eğrisi, kaybetme sonrası |
| [docs/29-faz2-issue-taslaklari.md](docs/29-faz2-issue-taslaklari.md) | Faz 2 issue listesi ve sırası |
| [docs/30-rastgele-olaylar-ve-mekan-kisiligi.md](docs/30-rastgele-olaylar-ve-mekan-kisiligi.md) | Öneri: rastgele günlük olaylar, mekan kedisi, müdavimler |

AI ajanları (Claude Code, Codex, Antigravity vb.) için: önce [AGENTS.md](AGENTS.md).
