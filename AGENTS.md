# AGENTS.md: AI ajanları için rehber

Bu repo **Mr Washee Washee** oyununun tasarım ve (ileride) kod deposudur. Ekip, birden fazla AI kodlama ajanıyla birlikte çalışır. Bu dosya her ajanın aynı bağlamdan başlaması içindir.

## Önce oku

1. [README.md](README.md): oyunun tek paragraflık özeti
2. `docs/` klasörü, numara sırasıyla. Oyunun kuralları ve onaylanmış kararlar orada.
3. [docs/07-acik-sorular.md](docs/07-acik-sorular.md): neyin **henüz kararlaştırılmadığını** buradan öğren.

## Kurallar

- **Tasarım kaynağı `docs/`'tur.** Koddaki davranış ile `docs/` çelişirse, `docs/` doğrudur; çelişkiyi bildir.
- **Mekanik uydurma.** Dokümanda olmayan bir oyun kuralı gerekiyorsa, onu kendin karara bağlama. `docs/07-acik-sorular.md`'ye soru olarak ekle ya da açıkça **"Öneri:"** diye işaretle.
- **Onaylanmış fikirleri kaybetme.** Bir tasarımı değiştirirken yalnızca isteneni değiştir; geri kalan onaylı fikirler olduğu gibi kalır.
- **Teknik kararlar henüz alınmadı.** Motor, ağ altyapısı, platform, dil seçilmedi. Bunları varsayma; seçildiğinde bu dosya güncellenecek.
- Dokümanlar Türkçe. Terimler için [docs/01-vizyon.md](docs/01-vizyon.md) içindeki sözlüğü kullan (ör. "haraç", "gazino", "kavgacı", "kasiyer").

## Doküman yazım kuralları

- Her bilgi tek yerde durur; başka dosyada lazımsa link ver, kopyalama.
- Onaylanmış karar ile öneri ayrı tutulur. Öneriler `> **Öneri:**` bloğu ile yazılır.
