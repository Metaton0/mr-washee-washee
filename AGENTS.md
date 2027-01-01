# AGENTS.md: AI ajanları için rehber

Bu repo **Mr Washee Washee** oyununun tasarım ve (ileride) kod deposudur. Ekip, birden fazla AI kodlama ajanıyla birlikte çalışır. Bu dosya her ajanın aynı bağlamdan başlaması içindir.

## Önce oku

1. [README.md](README.md): oyunun tek paragraflık özeti
2. `docs/` klasörü, numara sırasıyla. Oyunun kuralları ve onaylanmış kararlar orada.
3. [docs/07-acik-sorular.md](docs/07-acik-sorular.md): neyin **henüz kararlaştırılmadığını** buradan öğren.
4. [docs/17-gelistirme-ortami.md](docs/17-gelistirme-ortami.md): ortak araçlar, sürümler, MCP'ler ve skill'ler. Oturum başında ortam doğrulanmadıysa `ortam-dogrula` skill'ini çalıştır.

## Kurallar

- **Tasarım kaynağı `docs/`'tur.** Koddaki davranış ile `docs/` çelişirse, `docs/` doğrudur; çelişkiyi bildir.
- **Rol kilidi yok (karar, Ferhat 2026-12-19).** Hiçbir eylemi tek role kilitleme; her oyuncu her şeyi yapabilir. Rolün farkı yalnızca çarpandır (daha hızlı/güçlü), sayısı ScriptableObject'te. Bkz. [docs/02](docs/02-roller.md).
- **Sade tut (karar, Ferhat 2027-01-01).** Oyuncunun öğreneceği iş sayısını artırma; akış çok basitçe anlaşılsın. Yeni mekanikten önce [sadelik ilkesini](docs/01-vizyon.md#sadelik-ilkesi) oku.
- **Mekanik uydurma.** Dokümanda olmayan bir oyun kuralı gerekiyorsa, onu kendin karara bağlama. `docs/07-acik-sorular.md`'ye soru olarak ekle ya da açıkça **"Öneri:"** diye işaretle.
- **Onaylanmış fikirleri kaybetme.** Bir tasarımı değiştirirken yalnızca isteneni değiştir; geri kalan onaylı fikirler olduğu gibi kalır.
- **Teknik kararlar:** [docs/08-teknik-mimari.md](docs/08-teknik-mimari.md) ve [docs/09-ag.md](docs/09-ag.md). "Öneri" diye işaretli olanları kesin karar gibi varsayma.
- **Görsel stil henüz seçilmedi.** Greybox ile çalış; asset satın alma, AI ile üretilmiş asset ekleme, stil kararı verme. Her dış asset [ASSETS.md](ASSETS.md)'ye lisansıyla yazılır. Bkz. [docs/12-gorsel-ve-assetler.md](docs/12-gorsel-ve-assetler.md).
- Dokümanlar Türkçe. Terimler için [docs/01-vizyon.md](docs/01-vizyon.md) içindeki sözlüğü kullan (ör. "haraç", "gazino", "kavgacı", "kasiyer").
- **Ekrana düz metin yazma.** Her metin yerelleştirme tablosundan gelir (Türkçe + İngilizce). Büyük/küçük harf için `ToUpperInvariant()`. Bkz. [docs/20-dil.md](docs/20-dil.md).
- **Kayıt şekline dikkat.** Kayıtta liste sırası ya da asset GUID'i değil sabit metin id durur; format değişirse `saveVersion` + migration + fixture. Bkz. [docs/19-kayit.md](docs/19-kayit.md).
- **CI kırmızıysa testi kapatma/silme**, düzelt. Bkz. [docs/24-test-ve-build.md](docs/24-test-ve-build.md).

## Geliştirme ortamı kuralları

- Kullanılan MCP'ler yalnızca `UnityMCP` ve `blender`. Unity'ye ek araç ya da paket kurma (ör. bir skill'in önerdiği ayrı Unity CLI aracı ya da `com.unity.pipeline`).
- **Unity işini kurulum scriptiyle yap (karar, Ferhat 2026-12-17).** Prefab, sahne nesnesi, ayar asset'i ve bağlantıları adım adım MCP çağrılarıyla değil, sistemin `Editor/` klasöründeki tekrar çalıştırılabilir bir kurulum metoduyla kur; sonra tek seferde çalıştır: Unity açıksa tek bir MCP çağrısı (menü), kapalıysa Unity'nin kendi komut satırı (`-batchmode -executeMethod`, testler için `-runTests`). Unity MCP Console okuma, test ve küçük düzeltmeler için kalır. Ayrıntı: [docs/17](docs/17-gelistirme-ortami.md#kurulum-scriptleri).
- Araç/sürüm ekleme ya da yükseltme yapma: `tools/agent-env/versions.json` ekip kararıdır. Gerekiyorsa kullanıcıya öner.
- `.agents/skills/` altındaki dış paket klasörlerini düzenleme. `.claude/skills/` elle düzenlenmez, `setup` ile kopyalanır.
- Skill önerisi `docs/` ya da bu dosyayla çelişirse repo kazanır.
- Gizli anahtar yalnızca `.env`'e girer; config, doküman ve commit'e asla.

## Doküman yazım kuralları

- Her bilgi tek yerde durur; başka dosyada lazımsa link ver, kopyalama.
- Onaylanmış karar ile öneri ayrı tutulur. Öneriler `> **Öneri:**` bloğu ile yazılır.

## Unity MCP ile çalışma kuralları

Ekip işleri Unity MCP üzerinden AI ajanlarına yaptırır. Aşağıdaki kurallar birden fazla ajanın aynı projede birbirini bozmadan çalışması içindir.

### Göreve başlamadan

Görevler **GitHub Issues**'ta: her issue tek bir sistem, `sistem:<Ad>` etiketi, "Bitti sayılır" listesi ve bağımlılıklar içerir. Demo görevleri "Demo (1-5. gün)" milestone'unda. Bağımlılıkları kapanmamış bir göreve başlama. `oneri-onayi` etiketli görevde Ferhat'ın onayını bekleyen bir öneri vardır; PR'da bunu belirt. İstisna: Efe'nin (`EfeTalhaDolgun`) görevlerinde bu onay beklenmez, bkz. [docs/18](docs/18-ekip-is-akisi.md#pr).

**Görev alma (claim) zorunlu.** Ayrıntı: [docs/18-ekip-is-akisi.md](docs/18-ekip-is-akisi.md).

- **Issue'da senin kullanıcın dışında bir assignee varsa o göreve başlama**, kullanıcı ısrar etse bile. Kullanıcıya kimin baktığını söyle, issue'ya yorumla sormasını öner.
- Başlamadan: kullanıcıyı ata (`gh issue edit <no> --add-assignee @me`), tekrar kontrol et (başka biri de atandıysa kendini çıkar, dur), issue'ya "Başladım" yorumu yaz.
- Branch adı `gorev/<issue-no>-<kisa-ad>`. İlk commit'i hemen push'la.
- PR açıklaması `.github/pull_request_template.md`'den, ilk satır `Closes #<no>`.
- `durum:*` etiketlerini elle değiştirme; Action yapar. Yalnızca takıldıysan `durum:takildi` ekle.

1. Görevin hangi **sisteme** ait olduğunu bul ([docs/08-teknik-mimari.md](docs/08-teknik-mimari.md#sistem-listesi-öneri)).
2. O sistemin klasöründeki `README.md`'yi ve tasarım kaynağındaki dokümanı oku.
3. Görevin "bitti sayılır" kriterlerini oku. Kriter yoksa sor, kendin uydurma.

### Çalışırken

- **Yalnızca görevin sistem klasörüne dokun.** Başka bir sistemde değişiklik gerekiyorsa yapma; görev notuna yaz.
- `Shared/` altındaki arayüz ve olayları değiştirmek başka sistemleri etkiler. Ekleme yapabilirsin, var olanı değiştirme/silme.
- **Sayıları koda gömme.** Ayarlanabilir her değer ilgili ScriptableObject'te olsun.
- **Yeni mekanik ya da obje = önce envantere satır.** Oyuna elle tutulan bir şey ekliyorsan (çip, şişe, zarf, ekran…) önce [docs/25-obje-envanteri.json](docs/25-obje-envanteri.json)'a ekle; `ObjectInventoryTests` listede olmayan prefab'ı ve yerleşmemiş `hazir` objeyi kırmızı yapar. Bkz. [docs/25](docs/25-obje-envanteri.md).
- **Sahneye doğrudan iş yapma.** Prefab oluştur/düzenle; sahneye yalnızca görev açıkça istiyorsa ve yalnızca belirtilen sahnede dokun.
- `.meta` dosyalarını asla silme ya da elle yeniden oluşturma; asset taşırken Unity içinden (MCP ile) taşı.
- Mantığı düz C# sınıfında yaz, `MonoBehaviour`/`NetworkBehaviour` yalnızca bağlasın.
- Oyun durumunu (para, şüphe, gün) yalnızca host değiştirir.
- Kod isimleri İngilizce, namespace `MrWashee.<Sistem>`.

### Bitirmeden önce

- Unity **Console**'da hata ve yeni uyarı kalmasın (MCP ile kontrol et).
- Sistemin **EditMode testleri** geçsin; yeni mantık eklediysen testini de ekle.
- Sistem klasöründeki `README.md`'yi güncelle (yeni olay, yeni veri dosyası vb.).
- Değişikliği küçük bir PR olarak gönder; PR açıklamasına `Closes #<issue>` yaz.

## Git kuralları (Unity)

Ayrıntı: [docs/14-git-ve-unity.md](docs/14-git-ve-unity.md). Özet:

- Klonladıktan sonra bir kez `tools/git-setup.ps1` (ya da `.sh`) çalıştırılmış olmalı. Çalışmadıysa sahne/prefab birleştirmesi yapma, kullanıcıya söyle.
- Görev branch'i `main`'den açılır; işe başlamadan `main` çekilir.
- **Sahneye yalnızca görevde adı geçen sahnede dokun.** Aynı sahneyi değiştiren başka açık görev/PR varsa başlama, bildir.
- Yeni ikili dosya türü (görsel, model, ses) eklerken `.gitattributes`'ta LFS satırı olduğundan emin ol; yoksa önce onu ekle.
- 50 MB'tan büyük ya da ham kaynak dosyayı (`.psd`, `.blend` kaynak, video) commit'leme; kullanıcıya sor.
- `ProjectSettings/` ve `Packages/manifest.json`'a yalnızca görev açıkça istiyorsa dokun; PR'da belirt.
- Çakışmada sahneyi elle birleştirme ve `.meta` GUID'lerini elle değiştirme; durup sor.

## Code Review Rules

Her PR'ı bir AI inceler (Codex otomatik review ve/veya Claude, bkz. [docs/18-ekip-is-akisi.md](docs/18-ekip-is-akisi.md#ai-review)). İnceleyen ajan şunlara bakar; bulduğunu PR'a yorum olarak yazar, kendisi commit atmaz:

- PR açıklamasında `Closes #<no>` var mı; değişiklik o issue'nun "Bitti sayılır" listesini karşılıyor mu.
- Yalnızca issue'nun sistem klasörüne mi dokunulmuş. `Shared/` içinde var olan bir olay/arayüz değiştirilmiş ya da silinmişse, başka sahnede ya da `ProjectSettings/`, `Packages/manifest.json` içinde gerekçesiz değişiklik varsa işaretle.
- Koda gömülü oyun sayısı (para, şüphe, süre) varsa işaretle; ScriptableObject'te olmalı.
- Oyun durumunu (para, şüphe, gün) client değiştiriyorsa işaretle; yalnızca host değiştirir.
- Asset'i olmayan `.meta`, `.meta`'sı olmayan asset, LFS dışında kalan ikili dosya, 50 MB üstü dosya varsa işaretle.
- `docs/` ile çelişen davranış ya da dokümanda olmayan yeni oyun kuralı (`Öneri:` diye işaretlenmemişse) varsa işaretle.
- Yeni mantık için EditMode testi yoksa işaretle.
- Yeni oynanış prefab'ı ya da dokümanda geçen yeni obje [docs/25-obje-envanteri.json](docs/25-obje-envanteri.json)'da yoksa işaretle.
- Yorumları Türkçe yaz. Stil tercihleri için yorum yapma; yalnızca hata, kural ihlali ve risk.
