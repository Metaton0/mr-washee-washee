---
name: gorev-al
description: Mr Washee Washee'de bir GitHub issue'yu (görev) baştan sona yap - issue oku, branch aç, Unity MCP ile çalış, doğrula, PR aç. Kullanıcı "#12'yi yap", "şu görevi al", "issue'ya başla" dediğinde kullan.
---

# Görev al (issue → PR)

Bu skill [AGENTS.md](../../../AGENTS.md) kurallarının adım sırasıdır. Kural çelişirse AGENTS.md ve `docs/` kazanır.

## 1. Hazırlık
1. Ortam doğrulanmış mı? Bu oturumda yapılmadıysa önce `ortam-dogrula` skill'ini çalıştır. Unity MCP bağlı değilse Unity işine başlama, kullanıcıya söyle.
2. Issue'yu oku: `gh issue view <no>`. "Bağımlılıklar" bölümündeki issue'lar kapalı değilse **başlama**, kullanıcıya söyle.
3. `oneri-onayi` etiketi varsa PR açıklamasına "Ferhat'ın onayını bekleyen öneri var" yaz.
4. Sistemi bul (`sistem:<Ad>` etiketi), o sistemin `README.md`'sini ve issue'daki tasarım kaynağını oku.

## 2. Branch
```
git fetch origin
git switch -c gorev/<issue-no>-<kisa-ad> origin/main
```
Örnek: `gorev/12-sifre-kontrolu`. Bir branch = bir issue.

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
gh pr create --fill --body "Closes #<issue-no>"
```
PR açıklamasına hangi ajanla (Claude Code / Codex / Antigravity) yapıldığını ve doğrulama sonuçlarını yaz.
