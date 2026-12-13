---
name: gorev-al
description: Mr Washee Washee'de bir GitHub issue'yu (görev) baştan sona yap - issue oku, görevi üstüne al (assign), branch aç, Unity MCP ile çalış, doğrula, PR aç. Kullanıcı "#12'yi yap", "şu görevi al", "issue'ya başla" dediğinde kullan.
---

# Görev al (issue → PR)

Bu skill [AGENTS.md](../../../AGENTS.md) kurallarının adım sırasıdır. Kural çelişirse AGENTS.md ve `docs/` kazanır.

## 1. Hazırlık
1. Ortam doğrulanmış mı? Bu oturumda yapılmadıysa önce `ortam-dogrula` skill'ini çalıştır. Unity MCP bağlı değilse Unity işine başlama, kullanıcıya söyle.
2. Issue'yu oku: `gh issue view <no>`.
   - **Assignee'si var ve kullanıcı değilse dur.** Kullanıcı ısrar etse de başlama; kimin baktığını söyle, issue'ya yorumla sormasını öner. Kullanıcının login'i: `gh api user --jq .login`.
   - "Bağımlılıklar" bölümündeki issue'lar kapalı değilse **başlama**, kullanıcıya söyle.
   - Kullanıcının zaten 2 açık görevi varsa (`gh issue list --assignee @me --state open`) söyle, onay almadan üçüncüsüne başlama.
3. `oneri-onayi` etiketi varsa PR açıklamasına "Ferhat'ın onayını bekleyen öneri var" yaz.
4. Sistemi bul (`sistem:<Ad>` etiketi), o sistemin `README.md`'sini ve issue'daki tasarım kaynağını oku.

## 2. Görevi al (claim) ve branch aç
Ayrıntı: [docs/18-ekip-is-akisi.md](../../../docs/18-ekip-is-akisi.md#görev-alma-claim).
```
gh issue edit <no> --add-assignee @me
gh issue view <no> --json assignees --jq '[.assignees[].login]'
```
Listede kullanıcıdan başka biri de varsa aynı anda biri daha almıştır: `gh issue edit <no> --remove-assignee @me`, dur, kullanıcıya söyle. `durum:devam` etiketini Action koyar, elle ekleme.
```
git fetch origin
git switch -c gorev/<issue-no>-<kisa-ad> origin/main
gh issue comment <no> --body "Başladım: <kullanıcı> (<Claude Code / Codex / Antigravity>). Branch: gorev/<issue-no>-<kisa-ad>"
```
Örnek: `gorev/12-sifre-kontrolu`. Bir branch = bir issue. İlk anlamlı commit'i hemen push'la ki işin yürüdüğü görünsün. Takılırsan `gh issue edit <no> --add-label durum:takildi` ve issue'ya neye takıldığını yaz.

## 3. Çalış
- Yalnızca görevin sistem klasörüne dokun (`Assets/_Project/Systems/<Ad>/`).
- Unity'deki asset/sahne/prefab işini **Unity MCP** araçlarıyla yap; `.meta` dosyalarını elle oluşturma, silme.
- Sayılar ScriptableObject'te, mantık düz C# sınıfında.
- Tasarımda olmayan bir kural gerekirse uydurma: issue'ya soru yaz ya da `> **Öneri:**` olarak işaretle.

## 4. Doğrula (bitti sayılır)
1. Unity MCP ile Console'u oku: hata ve yeni uyarı yok.
2. Unity MCP ile EditMode testlerini çalıştır: hepsi geçiyor.
3. Issue'daki "Bitti sayılır" listesinin her maddesini tek tek kontrol et.
4. Sistem `README.md`'si güncel.

## 5. PR
```
git add <yalnızca bu görevin dosyaları>
git commit -m "<Sistem>: <ne yapıldı> (#<issue-no>)"
git push -u origin gorev/<issue-no>-<kisa-ad>
gh pr create --title "<Sistem>: <ne yapıldı> (#<issue-no>)" --body-file <doldurulmuş şablon>
```
PR açıklaması [`.github/pull_request_template.md`](../../../.github/pull_request_template.md)'den doldurulur: ilk satır `Closes #<issue-no>`, hangi ajanla yapıldığı ve doğrulama sonuçları. AI review (Codex/Claude) PR'a yorum bırakır; gerçek bulguları düzelt, düzeltmediklerinin nedenini PR'a yaz. Onayı bir ekip üyesi verir, merge'i ajan yapmaz.

Görevi bırakıyorsan: `gh issue edit <no> --remove-assignee @me` ve issue'ya nerede kaldığını yaz.
