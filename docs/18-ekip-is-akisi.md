# 18 · Ekip iş akışı: görev alma, branch, PR

> **Durum:** Görev alma, durum etiketleri, branch adı ve PR kuralları **karar** (Ferhat, 2026-12-13). [Alanlar](#alanlar-kim-neye-bakar) tablosu **öneri**; alanı herkes kendisi seçer (Ferhat, 2026-12-13).

Amaç: 4 kişi ve her birinin ajanları (Claude Code, Codex, Antigravity) aynı anda çalışsın, iki kişi aynı göreve ya da aynı dosyaya girmesin. Git/Unity tarafındaki çakışma kuralları ayrı: [14-git-ve-unity.md](14-git-ve-unity.md).

## Görevin durumu nerede görünür

Tek kaynak **GitHub issue**'nun kendisidir:

| Ne görürsün | Anlamı |
|---|---|
| Atanan kişi yok, etiket yok | Boşta, alınabilir (bağımlılıkları kapalıysa) |
| **Assignee** + `durum:devam` | Biri ilgileniyor. Başkası **dokunmaz**. |
| `durum:inceleme` | PR açıldı, review bekliyor |
| `durum:takildi` | Başlandı ama bir şeye takıldı; issue'daki son yoruma bak |
| Kapalı | PR merge edildi, bitti |

Issue listesinde sağ sütunda kimin baktığı avatarıyla görünür. Filtreler:

- Boştaki demo görevleri: `is:open no:assignee milestone:"Demo (1-5. gün)"`
- Benim görevlerim: `is:open assignee:@me`
- Kim neyle uğraşıyor: `is:open label:durum:devam`

Etiketler bir GitHub Action ile kendiliğinden değişir ([`.github/workflows/gorev-durumu.yml`](../.github/workflows/gorev-durumu.yml)): issue'ya biri atanınca `durum:devam`, `Closes #N` yazan PR açılınca `durum:inceleme`, PR merge edilmeden kapanırsa tekrar `durum:devam`, kimse atanmamış kalırsa etiket kalkar.

## Görev alma (claim)

Elle ya da ajanla aynı adımlar. Ajan bunu `gorev-al` skill'iyle yapar.

1. `gh issue view <no>`: **assignee varsa ve sen değilsen dur.** Başkasının görevi alınmaz; istiyorsan issue'ya yorum yazıp sor.
2. Bağımlılıklar kapalı mı? Değilse başlama.
3. Kendine ata: `gh issue edit <no> --add-assignee @me`
4. Tekrar bak: `gh issue view <no> --json assignees`. Aynı anda başka biri de atanmışsa kendini çıkar (`--remove-assignee @me`) ve dur.
5. Issue'ya yorum yaz: `Başladım: <isim> (<ajan>). Branch: gorev/<no>-<kisa-ad>`
6. Branch'i aç ve **ilk commit'i hemen push'la** (taslak PR da açılabilir). Böylece başkaları işin gerçekten yürüdüğünü görür.

Kurallar:

- Bir kişide aynı anda **en fazla 2** açık görev.
- Bırakıyorsan: kendini çıkar, issue'ya nerede kaldığını yaz.
- **3 gün** commit ya da yorum yoksa görev "sahipsiz" sayılır: issue'ya sor, 1 gün cevap gelmezse Ferhat görevi boşa çıkarabilir.
- Takıldıysan `durum:takildi` ekle ve neye takıldığını yaz.

## Branch adı

```
gorev/<issue-no>-<kisa-ad>
```

Örnek: `gorev/12-sifre-kontrolu`. Bir branch = bir issue. Küçük kelimeler, Türkçe karakter yok, tire ile. Issue'ya bağlı olmayan iş (doküman düzeltmesi vb.) `duzelt/<kisa-ad>`.

## PR

- PR açıklaması [şablondan](../.github/pull_request_template.md) gelir; ilk satır `Closes #<no>`. Bu satır yoksa issue kapanmaz, etiket değişmez.
- PR'ı açan kişi issue'nun assignee'si olmalı. Action değilse PR'a uyarı yazar ve kontrol kırmızı olur.
- Bir PR tek bir issue'yu kapatır, yalnızca o sistemin dosyalarına dokunur.
- **Review:** PR'ı başka bir ekip üyesi inceler, tercihen değişen sistemin alan sahibi. Ajanla review yaptırmak serbest ama onayı bir insan verir (istisnalar: aşağıdaki iki madde).
- **Claude onaylar ve birleştirir (Ferhat, 2026-12-18):** İnsan onayı beklenmez. CI yeşilse ve AI review'da düzeltilmemiş, gerekçesi de yazılmamış kırmızı bulgu yoksa PR'ı açan ajan (Claude) PR'ı onaylanmış sayar ve kendisi birleştirir. GitHub kendi PR'ını onaylatmadığı için onay ayrıca verilmez, doğrudan merge edilir.
- **Efe kendi kararını verir (Ferhat, 2026-12-16):** `EfeTalhaDolgun` kendi görevlerinde Ferhat'ın onayını beklemez. CI yeşilse kendi PR'ını kendisi birleştirir. Görevindeki açık sorulara ve `Öneri:` maddelerine (`oneri-onayi` dahil) kendisi karar verir ve kararı ilgili README'ye ya da PR'a yazar.
- Merge'den sonra branch silinir.

### AI review

Her PR'ı önce bir AI inceler, sonra birleştirilir. AI'nın neye baktığı tek yerde: [AGENTS.md > Code Review Rules](../AGENTS.md#code-review-rules). Kurallar oraya yazılır, Codex de Claude da oradan okur.

- **Codex (otomatik, önerilen):** Ferhat Codex ayarlarında (Code review) bu repoyu seçip **Automatic review**'u açar. Her PR'a Codex kendi review'unu yazar. Elle tetiklemek için PR'a `@codex review` yorumu.
- **Claude (ikinci göz, isteğe bağlı):** [`.github/workflows/ai-inceleme.yml`](../.github/workflows/ai-inceleme.yml) her PR'da Claude'un `code-review` skill'ini çalıştırır, bulduklarını satır yorumu olarak yazar. Ferhat bir kez `claude setup-token` çalıştırıp çıkan token'ı repo **Settings > Secrets and variables > Actions**'a `CLAUDE_CODE_OAUTH_TOKEN` adıyla ekler. Secret yokken iş sessizce atlanır. Kullanım Ferhat'ın Claude aboneliğinden düşer.
- Kırmızı AI bulguları düzeltilir ya da PR'da neden düzeltilmediği yazılır, sonra PR birleştirilir (onay kuralı: [PR](#pr) bölümü).

`main` dalı koruması (PR zorunlu, onay sayısı) Ferhat'ın kararıyla repo ayarlarında açılır; hangi kuralın açık olduğu [Repo ayarları](#repo-ayarları) bölümünde yazar.

## Alanlar: kim neye bakar

> **Öneri:** Her sistemin bir **alan sahibi** olsun. Sahip o alandaki görevleri önce alır ve o sistemlere dokunan PR'ları inceler. Başka alandan görev almak serbest (kendi alanın bloke ise), yine claim edilir. Alanlar, iki kişinin aynı dosyaya olabildiğince az dokunacağı şekilde ayrıldı: her sistem kendi klasöründe ([08](08-teknik-mimari.md#sistem-listesi-öneri)), yani farklı alandaki iki kişi neredeyse hiç aynı dosyayı değiştirmez.

**Alan seçimi (Ferhat, 2026-12-13):** Herkes istediği alanı kendisi alır. İlk isteyen alır: boş bir alanın "Kişi" sütununa GitHub kullanıcı adını yazan küçük bir PR açar. Bir alanda bir kişi olur; alanı bırakan adını siler.

| Alan | Sistemler | Demo görevleri | Kişi |
|---|---|---|---|
| **A · Altyapı ve oyuncu** | Shared, Networking, Player, Save, Voice | #2, #3, #4, #6, #25, #36 | ? |
| **B · Gün ve para** | DayCycle, Economy, UI, Roles, Upgrades, OldMan | #7, #8, #9, #10, #23, #24, #26-#30 | ? |
| **C · Müşteri ve gazino** | Venue, Customers, Entry, Tables, Cctv, Bar, Baskets | #5, #11, #12, #14, #15, #21, #22 | ? |
| **D · Kavga ve tehlike** | Combat, Props, Gang, Suspicion, Laundering, Machines | #13, #16, #17, #18, #19, #20, #35 | ? |

Notlar:

- **#2 ve #3 her şeyden önce**, tek kişi yapar. Bitene kadar başka Unity görevi başlamaz (proje ve `Shared` olayları yok).
- **`Shared`** herkesin kullandığı yer. Yeni olay/arayüz eklemek ayrı, küçük bir PR'dır ve hemen merge edilir; başkaları onu `main`'den çeker. Var olanı değiştirmek A alanının onayıyla olur.
- **Sahneler:** `Venue_*` sahnelerinin sahibi C alanı. Başka alan sahneye bir şey koyacaksa prefab'ını hazırlar, yerleştirmeyi C yapar ya da issue'da açıkça sahneyi yazar ([14](14-git-ve-unity.md#çakışma-önleme-kuralları)).
- **Gün görevleri (#26-#30)** her sistemi bir araya getirir, en son yapılır, sırayla (1. gün bitmeden 2. gün başlamaz). Yalnızca `DayDefinition` verisine ve DayCycle klasörüne dokunur; eksik bir şey varsa ilgili sistemin issue'suna yazılır.
- Kişi sayısı değişirse (5. kişi gelirse) B alanı ikiye bölünür: DayCycle+UI ve Roles+Upgrades+OldMan.

## Proje panosu (isteğe bağlı görünüm)

Issue etiketleri yeter; pano yalnızca toplu bakmak için. Ferhat bir kez kurar (GitHub Project, ücretsiz):

1. Repo > **Projects** > **New project** > **Board** şablonu. Adı: `Mr Washee Washee`.
2. Sütunlar (Status): `Todo`, `In progress`, `Review`, `Done`.
3. Project > ⋯ > **Workflows**:
   - **Auto-add to project**: filtre `is:issue is:open`, repo `mr-washee-washee` > açık.
   - **Item closed** ve **Pull request merged** > Status `Done`.
4. Görünüme **Assignees** ve **Labels** alanlarını ekle; kart üstünde kimin baktığı görünür.

`In progress` / `Review` sütununa geçiş elle sürüklenir ya da etiketten okunur (`durum:devam`, `durum:inceleme`); doğru bilgi her zaman issue'dadır.

## Repo ayarları

Ferhat'ın açtığı ayarlar buraya yazılır.

| Ayar | Durum |
|---|---|
| Ekip üyeleri collaborator (Write) | Ekip: `Metaton0` (Ferhat, admin), `EfeTalhaDolgun`; 2 kişi daha bekleniyor |
| `main` koruması | Bekliyor: Ferhat'ın kararı |
| Merge sonrası branch'i sil | Bekliyor |
