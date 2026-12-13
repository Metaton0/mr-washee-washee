# 14 · Git ve Unity düzeni

> **Durum:** Bu dosyadaki kurallar **karar** (Ferhat, 2026-12-13). Amaç: 5 kişinin AI ajanları (Unity MCP) aynı projede birbirinin işini bozmadan çalışsın.

## İlk kurulum (her ekip üyesi, bir kez)

1. [Git LFS](https://git-lfs.com) kur.
2. Unity 6 LTS'i Unity Hub ile kur.
3. Repoyu klonla, kökünde çalıştır:
   - Windows: `powershell -ExecutionPolicy Bypass -File tools/git-setup.ps1`
   - macOS/Linux/Git Bash: `bash tools/git-setup.sh`

   Bu script LFS'i açar ve Unity'nin **Smart Merge** aracını (UnityYAMLMerge) git'e birleştirme sürücüsü olarak tanıtır. Script çalışmadan sahne ve prefab birleştirmeleri bozuk çıkabilir.
4. Unity'de projeyi açınca kontrol et (Unity projesi oluşturulurken bir kez ayarlanır, sonra repoda durur):
   - Project Settings → Editor → **Asset Serialization: Force Text**
   - Project Settings → Editor → **Version Control: Visible Meta Files**

## Dosyalar

| Dosya | Ne yapar |
|---|---|
| [`.gitignore`](../.gitignore) | `Library/`, `Temp/`, `Logs/`, `UserSettings/`, build ve IDE dosyalarını dışarıda tutar. Unity projesi **repo kökünde** durur. |
| [`.gitattributes`](../.gitattributes) | Unity YAML dosyaları (`.unity`, `.prefab`, `.asset`, `.mat`, `.meta`…) metin kalır ve Smart Merge ile birleşir. Görsel, model, ses, video, font, `.dll` **Git LFS**'e gider. |
| [`tools/git-setup.*`](../tools/) | Yukarıdaki tek seferlik kurulum. |

Yeni bir ikili dosya türü eklenirse (ör. yeni bir model formatı) önce `.gitattributes`'a LFS satırı eklenir, sonra dosya commit'lenir.

## LFS kotası

GitHub ücretsiz hesapta **10 GiB depolama + ayda 10 GiB indirme** var. Kota dolarsa ödeme yöntemi yoksa o ay LFS durur (yeni dosya itilemez). Bu yüzden:

- Ham kaynak dosyalar (büyük `.psd`, `.blend`, kayıt videoları) repoya değil ortak bir klasöre (Drive vb.) gider; repoya oyunda kullanılan dışa aktarılmış hali girer.
- Dokular makul boyutta (çoğu 1024-2048 px).
- Kota %70'i geçince Ferhat'a haber verilir. Seçenekler o zaman konuşulur (ek paket satın almak harcama olduğu için Ferhat'ın onayı gerekir).

## Çakışma önleme kuralları

Unity sahne ve prefab dosyaları metindir ama iki kişinin aynı sahneyi aynı anda değiştirmesi yine de karmaşık çakışma çıkarır. Kurallar:

1. **İş prefab içinde yapılır.** Her sistem kendi nesnelerini kendi `Prefabs/` klasöründe tutar. Sahneye yalnızca prefab örneği konur.
2. **Her sahnenin bir sahibi var.** Sahne sahibi o sahneyi değiştirmeye yetkili tek görevdir. Sahneye dokunması gereken görev, issue'da hangi sahneyi değiştireceğini yazar; aynı sahneyi değiştiren iki açık görev aynı anda yürümez.
3. **Ana mekan sahnesi parçalı.** `Venue` sahnesi küçük alt sahnelere bölünür ve additive yüklenir: `Venue_Laundromat`, `Venue_BackRoom`, `Venue_Bar`, `Venue_Lighting`. Böylece çamaşırhaneyle uğraşan biri gazino tarafını kilitlemez.
4. **Ortak veri dosyaları** (`EconomyConfig` gibi ScriptableObject'ler) sahibi olan sistemin klasöründe durur; başka sistem onu okur ama değiştirmez.
5. **`ProjectSettings/` ve `Packages/manifest.json`** yalnızca bunu açıkça isteyen görevde değişir. Paket eklemek tüm ekibi etkiler; PR açıklamasında belirtilir.
6. **`.meta` dosyası asset'iyle birlikte commit'lenir.** Asset taşıma/yeniden adlandırma Unity içinden (MCP ile) yapılır, dosya gezgininden değil.
7. **Küçük ve sık PR.** Her görev kendi branch'inde, `main`'den başlar. Uzun süre açık kalan branch çakışma demektir; günde en az bir kez `main` çekilir.

### Sahne kilidi (gerekirse)

Kurallar yetmezse sahnelere Git LFS kilidi eklenir (`.gitattributes`'ta `*.unity lockable`, ajan işe başlarken `git lfs lock`). Şimdilik **kullanılmıyor**; çakışma sık yaşanırsa açılır.

## Çakışma olursa

- Önce Smart Merge'in çözmesini bekle (`git merge` sırasında otomatik çalışır).
- Çözemezse sahneyi elle birleştirmeye çalışma: kendi değişikliğini prefab'a taşı, sahneyi `main`'deki haliyle al, prefab'ı yeniden yerleştir.
- `.meta` dosyalarında GUID çakışması varsa durup ekibe sor; GUID'i elle değiştirmek referansları kırar.

## Kaynaklar

- [Unity: Smart Merge](https://docs.unity3d.com/Manual/SmartMerge.html)
- [GitHub: Git LFS kotası](https://docs.github.com/en/billing/concepts/product-billing/git-lfs)
