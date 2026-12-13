# 20 · Dil ve yerelleştirme

> **Durum:** Karar (Ferhat, 2026-12-13): oyun **demodan itibaren Türkçe + İngilizce**. Teknik ayrıntılar karar (Claude).

## Karar

- Demo ve tam sürüm iki dilde: **Türkçe (kaynak dil)** ve **İngilizce**.
- Varsayılan dil Steam'in dil ayarından gelir; Türkçe değilse İngilizce açılır. Ayarlardan değişir.
- Türk havası korunur: bazı kelimeler İngilizcede de Türkçe kalır ve oyun içinde açıklanır (**haraç**, **gazino**, **abi**). Liste: aşağıda "Çevrilmeyen kelimeler". Yeni kelime eklemek Ferhat'a sorulur.

## Teknik

- Unity **Localization** paketi (`com.unity.localization`). Ekrandaki her metin bir **String Table**'dan gelir.
- Tablolar sisteme göre: `UI`, `Dialogue`, `Customers`, `OldMan`, `Ledger`, `Tutorial`. Bir sistemin metni kendi tablosunda.
- Anahtar biçimi: `sistem.yer.anlam`, İngilizce, küçük harf: `entry.password.prompt`, `ledger.day_end.title`.
- **Koda ya da prefaba düz metin yazılmaz.** Geçici metin bile tabloya girer. Debug log'ları hariç.
- Önce Türkçe yazılır, İngilizce çevirisi aynı PR'da eklenir. Çeviri bilinmiyorsa İngilizce hücreye `[TODO] ` ile başlayan geçici metin yazılır; CI ileride bunu sayar.
- Sayı ve para biçimi dilin kültüründen gelir (`₺` her iki dilde de kalır; oyun Türkiye'de geçiyor).

### Türkçe karakter tuzakları

- Fontlar (TextMeshPro font asset) **ğ, ü, ş, ı, İ, ö, ç** karakterlerini içermeli. Font asset oluştururken bu karakterleri ekle.
- Kodda büyük/küçük harf çevirisi **her zaman `ToUpperInvariant()` / `ToLowerInvariant()`** ile. Türkçe bilgisayarda `"i".ToUpper()` → `"İ"` olur ve id karşılaştırmaları bozulur.
- Metin karşılaştırması `StringComparison.Ordinal` ile.

### Şifre ve diyaloglar

- Günün şifresi (ör. "tavşan") seed'den **kelime id'si** olarak seçilir (`password.rabbit`), ekranda/seste dile göre gösterilir. Kayıtta id durur.
- Şifre varyasyonu cümleleri ve "yanlış ama benzer" kelimeler (bkz. [11-npc.md](11-npc.md)) **her dil için ayrı yazılır**; birebir çeviri değil, o dilde çalışan kelime oyunu.
- Karma dilli oyunda (host Türkçe, misafir İngilizce) herkes kendi dilinde görür; şifre id'si aynı olduğu için oyun bozulmaz.
- NPC seslendirmesi yoksa (demo) konuşmalar altyazı balonu ile verilir.

## Çevrilmeyen kelimeler (öneri, ilk liste)

| Kelime | İngilizcede | Not |
|---|---|---|
| haraç | haraç | İlk görünüşte "protection money" açıklaması |
| gazino | gazino | |
| abi | abi | Yaşlı adam ve çete konuşmalarında |
