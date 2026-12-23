# 24 · Otomatik test ve build (CI)

> **Durum:** Karar (Claude, 2026-12-13). Kurulum için Ferhat'ın bir kez yapacağı adımlar aşağıda. Branch koruması ve PR akışı [18-ekip-is-akisi.md](18-ekip-is-akisi.md) içinde; bu dosya yalnızca CI'ı anlatır.

Ajanların yaptığı her PR, insan bakmadan önce otomatik kontrol edilir: proje derleniyor mu, testler geçiyor mu.

## Araç

- **GitHub Actions + [GameCI](https://game.ci)** (`game-ci/unity-test-runner@v4`, `game-ci/unity-builder@v4`). Ücretsiz, Unity Personal lisansıyla çalışır.
- Repo herkese açık olduğu için GitHub'ın standart Linux makineleri **ücretsiz ve dakika sınırsız**.
- Workflow: [.github/workflows/unity-ci.yml](../.github/workflows/unity-ci.yml). Unity projesi henüz yoksa (issue #2) iş kendini atlar.

## Ne çalışır

| Ne zaman | İş | Süre (tahmini) |
|---|---|---|
| Her PR ve `main`'e her push | **EditMode testleri** (tüm sistemler) | 5-10 dk (önbellekle) |
| Yalnızca `main`'e push ve elle (Actions > Run workflow) | **Derleme kontrolü**: Windows 64-bit build | 10-20 dk |
| İleride | PlayMode testleri, 2 istemcili ağ testi | — |

- PR'da build çalışmaz; PR birleştirmek için EditMode testlerinin yeşil olması yeter (karar, Ferhat 2026-12-17: build'ler işi yavaşlatıyordu). Bir PR'ın build'i lazımsa Actions'ta o branch için workflow elle çalıştırılır.
- Build çıktısı (zip) çalıştığı işin "Artifacts" kısmından **3 gün** indirilebilir: ekip ajanın yaptığı işi Unity açmadan deneyebilir.

> **Öneri (#153):** Saklama süresi 7 günden 3 güne indi. Her build yaklaşık 40 MB; 7 günde biriken 109 build (yaklaşık 4,4 GB) ücretsiz plandaki artifact kotasını doldurdu ve bütün PR'lar "EditMode testleri" kırmızı göründü (testler geçiyordu, yükleme adımı düşüyordu). Artık yükleme adımları `continue-on-error`: kota dolarsa artifact yüklenmez ama iş yeşil kalır. Eski build'leri silmek kotayı hemen boşaltır (Actions > ilgili run > Artifacts).
- CI, exe'nin yanına `steam_appid.txt` koyar (AppID `SteamConfig.asset`'ten). Böylece indirilen build Steam açıkken lobiyi kurabilir ([23-steam.md](23-steam.md)).
- Test sonuçları PR'a "Checks" olarak düşer. Kırmızıysa PR birleştirilmez.

## Önbellek ve LFS (önemli)

- Unity `Library/` klasörü önbelleklenir; yoksa her iş 20+ dk sürer.
- **Git LFS bant genişliği ayda 10 GiB** (ücretsiz plan, bkz. [14-git-ve-unity.md](14-git-ve-unity.md)). Her CI işi LFS dosyalarını indirirse bu hızla biter. Bu yüzden LFS dosyaları da önbelleklenir: yalnızca değişen dosyalar indirilir. Bu önbelleği kapatma.

## Lisans

- Unity Personal lisansı CI'da kullanılabilir. CI için **ayrı, ücretsiz bir Unity hesabı** açılır (ör. ekip ortak e-postası). Kişisel hesap kullanılırsa onun lisans koltuğunu CI işgal eder.
- Bu hesabın bilgileri yalnızca GitHub **Secrets**'ta durur, repoya ya da dokümana yazılmaz.

## Ferhat'ın bir kez yapacakları

1. CI için bir Unity hesabı aç (ücretsiz).
2. O hesapla Unity Hub'a gir → Preferences → Licenses → Add → "Get a free personal license".
3. Lisans dosyasını bul: Windows'ta `C:\ProgramData\Unity\Unity_lic.ulf`.
4. GitHub'da repo → Settings → Secrets and variables → Actions → "New repository secret", üç tane:
   - `UNITY_LICENSE`: `.ulf` dosyasının içeriği
   - `UNITY_EMAIL`: CI hesabının e-postası
   - `UNITY_PASSWORD`: CI hesabının şifresi
5. Unity Hub'dan çıkış yap (koltuğu boşaltır).

Kaynak: [GameCI: Activation](https://game.ci/docs/github/activation).

## Ajanlar için kurallar

- PR açmadan önce testleri **yerelde** çalıştır (Unity MCP ile). CI son kontroldür, deneme tahtası değil.
- CI kırmızıysa önce log'u oku, sonra düzelt. Testi kapatmak, atlamak ya da silmek **yasak**.
- `.github/workflows/` dosyalarını yalnızca görev açıkça istiyorsa değiştir.
- Fork'tan gelen PR'larda secret yoktur, CI çalışmaz. Ekip üyeleri repoya doğrudan branch açar.
