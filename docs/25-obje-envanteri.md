# 25. Obje envanteri

Demoda (1-5. gün) gereken her fiziksel obje tek listede durur: [25-obje-envanteri.json](25-obje-envanteri.json). Amaç, çip ya da deste gibi temel bir objenin unutulmaması. Liste bir EditMode testiyle denetlenir: `Assets/_Project/Systems/Venue/Tests/ObjectInventoryTests.cs`.

## Kural

- **Yeni mekanik ya da yeni obje = önce envantere satır.** Bir görev oyuna elle tutulan bir şey ekliyorsa (masa, çip, şişe, zarf, sepet, ekran…), kodu yazmadan önce JSON'a satırını ekle.
- Bir mekanik dokümanı (`docs/04`, `docs/05`, `docs/11`) bir objeden söz ediyorsa, o obje envanterde olmalı.
- Satırın durumu işin gerçek durumunu gösterir; prefab yoksa `hazir` yazma.

## Alanlar

| Alan | Anlamı |
|---|---|
| `id` | Sabit metin id (İngilizce, küçük harf). Kayıtta da bu kullanılır. |
| `ad` | Türkçe kısa ad. |
| `oda` | `camasirhane`, `depo` (Faz 2, [docs/26](26-mekan-ve-siparis.md)), `gazino`, `bar`, `arka_oda` ya da `her_yer`. |
| `olcu` | Gerçek dünya ölçüsü (metre). Greybox bu ölçüde olur. |
| `etkilesim` | Oyuncunun onunla ne yaptığı. |
| `gun` | İlk gerektiği demo günü. |
| `prefab` | `Assets/_Project/` altındaki yol. |
| `yerlesim` | `mekan`: Venue sahnesinde ya da Venue prefab'larında hazır durur. `dogar`: oyun sırasında doğar; bir ayar asset'i (ör. ağ prefab listesi) ona bakar. |
| `sahneAdi` | Kurulum scripti objeyi kendi adıyla yerleştiriyorsa o ad (prefab örneği değilse). |
| `kirilir` | Kavgada kırılıyor mu. |
| `parcaPrefab` | Kırılıyorsa parçalarının ayrı prefab'ı. |
| `durum` | `hazir`, `kurulum-bekliyor` (kurulum scripti yazıldı, Unity'de çalıştırılmadı) ya da `eksik`. |

## Test ne denetler

1. Her satırın alanları dolu ve geçerli.
2. `hazir` her obje için: prefab var, yerleşimi doğru (sahnede ya da bir ayar asset'inde), kırılıyorsa parça prefab'ı var. Biri tutmazsa **test kırmızı**.
3. `kurulum-bekliyor` ve `eksik` objeler test çıktısında uyarı olarak listelenir; CI'ı kırmaz ama görünür.
4. `Systems/` altındaki her oynanış prefab'ı envanterde ya da JSON'daki `haric` listesinde (altyapı prefab'ları) olmalı. Listede olmayan yeni prefab **test kırmızı**.

Kurulum scripti çalıştırılıp obje yerleşince durumu `hazir` yap ve sahne değişikliğiyle aynı commit'e koy.
