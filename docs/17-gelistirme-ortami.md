# 17 · Geliştirme ortamı ve ajan manueli

> **Durum:** Karar (Ferhat, 2026-12-13). Amaç: ekipteki herkesin ajanı (Claude Code, Codex, Antigravity) **aynı araçlar, aynı sürümler, aynı MCP'ler ve aynı skill'lerle** çalışsın; biri "bende çalışıyor" demesin.

Ekipte herkes üç ajanı da kullanır: **Claude Code, Codex, Antigravity**. Hangisiyle çalıştığın fark etmez; üçü de bu repodan aynı ayarı okur.

## Sabit sürüm listesi

Tek kaynak: [`tools/agent-env/versions.json`](../tools/agent-env/versions.json). Bu tablo onun okunabilir hali; ikisi çelişirse JSON doğrudur. Sürüm değiştirmek **ekip kararıdır**: tek PR'da `versions.json` + üç config dosyası + bu tablo birlikte değişir.

### Birebir aynı olması gerekenler

| Araç                         | Sürüm                                                         | Kurulum                                                                                                                                                                                 |
| ---------------------------- | ------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Unity Editor                 | **6000.3.30f1** (Unity 6.3 LTS, desteği Aralık 2027'ye kadar) | Unity Hub > Installs > Install Editor > Archive > `6000.3.30f1`. Modül: Windows Build Support (IL2CPP).                                                                                 |
| MCP for Unity (Unity paketi) | **10.3.0**                                                    | Proje açılınca `Packages/manifest.json`'dan otomatik gelir (git URL `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0`). Proje henüz yoksa issue #2 ekler.          |
| MCP for Unity sunucusu       | **mcpforunityserver 10.3.0**                                  | Elle kurulmaz; ajan açılınca `uvx` indirir (config'te sabit).                                                                                                                           |
| Blender                      | **5.3.x**                                                     | [blender.org](https://www.blender.org/download/) (yalnızca asset işi yapanlar).                                                                                                         |
| Blender MCP                  | **mcp-for-blender 2.4.1**                                     | Sunucuyu `uvx` indirir. Blender eklentisi: `uvx mcp-for-blender@2.4.1 setup`, sonra Blender'da N paneli > BlenderMCP > Connect.                                                         |
| FishNet                      | **4.7.4** (Apache-2.0)                                        | `Packages/manifest.json`'dan otomatik gelir (git URL `https://github.com/FirstGearGames/FishNet.git?path=/Assets/FishNet#4.7.4`). Elle kurulmaz.                                        |
| FishySteamworks              | **4.1.1** (BSD-2-Clause)                                      | Kaynak `Assets/Plugins/FishySteamworks/`'te (etiket `4.1.1`, commit `21e8582`; UPM paketi asmdef'siz olduğu için derlenmez). Yükseltme adımı: `README-KAYNAK.md`. |
| Steamworks.NET               | **2025.165.0** (MIT)                                          | `Packages/manifest.json`'dan otomatik gelir (git URL `https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#2025.165.0`). FishySteamworks buna bağlıdır. |
| Unity Localization           | **1.5.14** (Unity Companion License)                          | `Packages/manifest.json`'dan otomatik gelir. docs/20. |
| Newtonsoft JSON (Unity)      | **3.2.2** (`com.unity.nuget.newtonsoft-json`)                 | `Packages/manifest.json`'dan otomatik gelir. Kayıt formatı (docs/19). |
| Multiplayer Play Mode        | **2.0.2** (`com.unity.multiplayer.playmode`, Unity Companion License) | `Packages/manifest.json`'dan otomatik gelir. Yalnızca Editor: iki oyuncuyu build almadan dener (Networking README). |
| Skill paketleri              | `versions.json > skill_packs` içindeki commit'ler             | Repoda hazır, kurulum yok (bkz. [Skill'ler](#skiller)).                                                                                                                                 |

> **Neden Unity 6.3 LTS, 6.7 LTS değil?** 6.7 LTS 9 Aralık 2026'da çıktı, çok yeni. Kullandığımız Unity skill paketi 6.3 LTS üzerinde doğrulanmış; ağ kütüphanesi ve MCP for Unity de 6.3'te oturmuş durumda. Demo bittikten sonra 6.7'ye geçiş ayrıca konuşulur (Unity 6 içinde yükseltme kolay).

### En az bu sürüm olması gerekenler

Bunlar kendini güncelleyen araçlar; altına düşme yeter.

| Araç              | En az   | Kurulum (Windows)                                                          | Neden                                                                 |
| ----------------- | ------- | -------------------------------------------------------------------------- | --------------------------------------------------------------------- |
| Git               | 2.45    | `winget install Git.Git`                                                   |                                                                       |
| Git LFS           | 3.5     | Git for Windows ile gelir; `git lfs version`                               | Görsel/model/ses dosyaları ([14-git-ve-unity.md](14-git-ve-unity.md)) |
| GitHub CLI (`gh`) | 2.60    | `winget install GitHub.cli`, sonra `gh auth login`                         | Ajanlar issue okur, PR açar                                           |
| uv                | 0.11    | `winget install astral-sh.uv`                                              | MCP sunucularını ve kurulum scriptini çalıştırır                      |
| Node.js           | 22 LTS  | `winget install OpenJS.NodeJS.LTS`                                         | Codex kurulumu                                                        |
| Claude Code       | 2.1.346 | [code.claude.com](https://code.claude.com/docs/en/setup) yerel kurulum     |                                                                       |
| Codex CLI         | 0.177.4 | `npm install -g @openai/codex`                                             |                                                                       |
| Antigravity       | güncel  | [antigravity.google](https://antigravity.google), otomatik güncelleme açık |                                                                       |

## Kurulum (her ekip üyesi, bir kez)

1. Yukarıdaki iki tablodaki araçları kur.
2. Repoyu klonla, git kurulumunu yap: [14-git-ve-unity.md > İlk kurulum](14-git-ve-unity.md).
3. Repo kökünde:
   ```
   uv run tools/agent-env/agent_env.py setup
   ```
   Bu komut:
   - `.agents/skills/` içeriğini `.claude/skills/`'e eşitler (Claude Code ikinci klasörü okur),
   - Antigravity'nin global MCP ayarına (`~/.gemini/config/mcp_config.json`) ortak sunucuları yazar; **önce yedek alır** (`mcp_config.json.mrwashee-<tarih>.bak`), adı farklı yazılmış eski kopyayı (`unityMCP` gibi) siler,
   - `.env` yoksa `.env.example`'dan oluşturur,
   - sonunda `check` çalıştırır.
4. Her ajanda bir kez onay ver:
   - **Claude Code:** repoda `claude` aç; `.mcp.json` sunucularını onayla (sorarsa). `/mcp` ile `UnityMCP` ve `blender` görünmeli.
   - **Codex:** repoda `codex` aç; projeyi **trusted** yap (yoksa `.codex/config.toml` okunmaz). `/mcp` ile iki sunucu görünmeli.
   - **Antigravity:** repo klasörünü workspace olarak aç; Agent paneli > MCP Servers'ta iki sunucu görünmeli.
5. [Doğrulama](#doğrulama) adımlarını yap.

### Ortam değişkenleri

- [`.env.example`](../.env.example) şablondur; kendi `.env`'in git'e girmez.
- Şu an ortak kurulum **hiç gizli anahtar istemiyor**. GitHub girişi `gh auth login` ile yapılır, token dosyaya yazılmaz.
- Gizli anahtar gereken bir araç eklenirse: anahtar yalnızca `.env`'e (ya da ajanın kendi gizli ayarına) girer, `.env.example`'a boş satır ve açıklama eklenir. Config dosyalarına ve dokümanlara gerçek anahtar **asla** yazılmaz.
- MCP sunucularının telemetrisi kapalı (`DISABLE_TELEMETRY=true`, config'lerde sabit).

## Repodaki ortak ayar dosyaları

| Dosya                                                                             | Kimin için         | İçerik                                                                       |
| --------------------------------------------------------------------------------- | ------------------ | ---------------------------------------------------------------------------- |
| [`.mcp.json`](../.mcp.json)                                                       | Claude Code        | UnityMCP + blender                                                           |
| [`.claude/settings.json`](../.claude/settings.json)                               | Claude Code        | Proje MCP'lerini açık tutar                                                  |
| [`.codex/config.toml`](../.codex/config.toml)                                     | Codex              | UnityMCP + blender                                                           |
| [`tools/agent-env/antigravity-mcp.json`](../tools/agent-env/antigravity-mcp.json) | Antigravity        | `setup` bunu global ayara yazar (Antigravity proje bazlı MCP ayarı okumuyor) |
| [`AGENTS.md`](../AGENTS.md)                                                       | Codex, Antigravity | Ajan kuralları                                                               |
| [`CLAUDE.md`](../CLAUDE.md)                                                       | Claude Code        | `@AGENTS.md` + CCGS bölümü (Unity, C# ayarlı); kurallar `AGENTS.md`'de       |
| `.agents/skills/`                                                                 | Codex, Antigravity | Ortak skill'ler (asıl kaynak)                                                |
| `.claude/skills/`                                                                 | Claude Code        | `.agents/skills/`'in birebir kopyası; elle düzenleme                         |

Üç MCP config dosyası **her zaman aynı PR'da birlikte** değişir. `check` farklıysa hata verir.

## MCP sunucuları

| Ad         | Ne yapar                                                               | Ne zaman açık olmalı                                                           |
| ---------- | ---------------------------------------------------------------------- | ------------------------------------------------------------------------------ |
| `UnityMCP` | Unity Editor'ü yönetir: sahne, prefab, asset, script, Console, testler | Unity işi yaparken Unity açık olmalı; `Window > MCP for Unity` bağlı görünmeli |
| `blender`  | Blender'ı yönetir: model, materyal, dışa aktarım                       | Yalnızca asset işi; Blender açık ve eklenti bağlı olmalı                       |

**GitHub için MCP yok:** ajanlar `gh` komutunu kullanır (issue okuma, PR açma). Token config'e girmez, herkes kendi `gh auth login`'i ile çalışır.

**Unity Editor'ü yalnızca Unity MCP yönetir.** Bir skill Unity CLI ya da `com.unity.pipeline` önerirse aynı işi Unity MCP araçlarıyla yap; ek araç kurma.

### Kişisel MCP ve skill'ler

Herkesin kendi bilgisayarında başka MCP'ler ve global skill'ler olabilir (Figma, Krita, kişisel skill'ler…). Bu repoda çalışırken:

- **Ortak listede olmayan MCP'leri bu projede kapat.** Claude Code: `/mcp disable <ad>`. Codex: `~/.codex/config.toml`'da önce yedek al, sonra o sunucuya `enabled = false`. Antigravity: `mcp_config.json`'da önce yedek al, sonra `"disabled": true`.
- Aynı sunucunun global kopyası (ör. `unityMCP`) repodakiyle (`UnityMCP`) birlikte açık kalırsa ajan araçları iki kez görür; globalini bu projede kapat.
- Global skill'lerin bu repodaki kurallarla çelişirse (kod stili, git akışı) **repo kazanır**.
- `check` ortak listede olmayan global MCP'leri uyarı olarak gösterir.

## Skill'ler

Hepsi `.agents/skills/` altında, repoya commit'li; kurulum yok, herkes aynı sürümü görür.

| Paket                                                                                          | Ne var                                                                                                                                                 | Kaynak                  |
| ---------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------ | ----------------------- |
| Ekip skill'leri                                                                                | `gorev-al` (issue → PR akışı), `ortam-dogrula`                                                                                                         | bu repo                 |
| [blender-skills](https://github.com/arjun988/blender-skills)                                   | Blender asset üretimi: modelleme, UV, materyal, retopoloji, LOD, `unity-export`, stiller (71 skill)                                                    | MIT                     |
| [awesome-gamedev-agent-skills](https://github.com/gamedev-skills/awesome-gamedev-agent-skills) | `router` + Unity (C#, input, physics, navmesh, ScriptableObject, build) + motor bağımsız disiplinler (game feel, AI, kamera, kayıt, UI/UX…) (23 skill) | Apache-2.0              |
| [Unity resmi skill'leri](https://github.com/Unity-Technologies/skills)                         | UI, 3D fizik, ışık, NavMesh, yerelleştirme, ses, URP post-process, Project Auditor… (14 skill)                                                         | Unity Companion License |
| [Claude Code Game Studios](https://github.com/Donchitos/Claude-Code-Game-Studios) (CCGS)       | Stüdyo akışı: `/start`, `/brainstorm`, `/design-system`, `/sprint-plan`, `/dev-story`, `/code-review`… (78 skill) + 49 ajan, hook, kural (yalnızca Claude Code) | MIT                     |

Hangi skill'in alındığı, hangisinin neden alınmadığı: `versions.json > skill_packs` (`_not` alanları) ve `tools/agent-env/third_party/<paket>/manifest.txt`.

Kurallar:

- **Dış paketlerin klasörlerini elle düzenleme.** Güncelleme: `versions.json`'da commit'i değiştir, `uv run tools/agent-env/agent_env.py vendor-skills`, sonra `setup`, sonra PR.
- **Ekip skill'i** eklemek/değiştirmek: `.agents/skills/<ad>/SKILL.md` yaz, `setup` çalıştır (kopyayı `.claude/skills/`'e alır), ikisini birlikte commit'le.
- Bir skill'in önerisi `docs/` ya da [AGENTS.md](../AGENTS.md) ile çelişirse (ör. başka bir ağ kütüphanesi ya da sesli sohbet aracı önerirse; kararlar [09-ag.md](09-ag.md) ve diğer dokümanlarda) **repo kararları kazanır**.
- Çok skill var; ajanlar listedeki açıklamaları kısaltabilir. Doğru skill'i kendisi seçmezse adını söyleyerek çağır (ör. "`unity-export` skill'ini kullan").

## Doğrulama

1. **Ortam:**
   ```
   uv run tools/agent-env/agent_env.py check
   ```
   `HATA` kalmamalı. `UYARI`lar bilgi içindir (ör. Blender yoksa ve asset işi yapmıyorsan sorun değil).
2. **MCP bağlantısı** (her ajanda bir kez): Unity'yi projeyle aç, ajana yaz:

   > `ortam-dogrula` skill'ini çalıştır.

   Ajan Unity Console'u okuyup aktif sahnenin adını söylemeli. Blender açıksa sahnedeki nesneleri listelemeli.

3. Üç ajanda da aynı cevabı alıyorsan ortam hazır.

## CCGS (Claude Code Game Studios)

Ekip CCGS'yi bu repoda kullanır. Kaynak: [Donchitos/Claude-Code-Game-Studios](https://github.com/Donchitos/Claude-Code-Game-Studios), sürüm **1.3.0**, commit `abc0de79d6ceb0b5d7aa693945849b3937afbe6a`, MIT.

**Yalnızca Claude Code** kullanır. Codex ve Antigravity CCGS ajanlarını, hook'larını ve komutlarını çalıştırmaz.

| Ne | Nerede | Nasıl güncellenir |
| --- | --- | --- |
| 78 skill | `.agents/skills/` ve `.claude/skills/` | `versions.json > skill_packs` (`claude-code-game-studios`), `vendor-skills`, `setup` |
| 49 ajan, hook, kural, betik, doküman, motor tabloları | `.claude/agents`, `hooks`, `rules`, `scripts`, `docs`, `engines`, `genres`, `statusline.sh` | CCGS'nin yeni commit'inden bu klasörleri kopyala, tek PR'da `versions.json`'daki commit'i de değiştir. Elle düzenleme |
| Proje ayarı | `project.yaml` (`engine: Unity 6000.3.30f1, C#`) | `/project-settings` |
| Tasarım ve üretim çıktıları | `design/`, `production/`, `docs/architecture/`, `docs/registry/`, `docs/engine-reference/` | CCGS komutları yazar |
| Hook ve izinler | `.claude/settings.json` | Hook'lar ve `deny` kuralları herkeste açık |

Çakışma kuralı: CCGS ile [AGENTS.md](../AGENTS.md) ya da bu klasördeki kararlar çelişirse **repo kazanır**. Görev alma, branch ve PR akışı ([18](18-ekip-is-akisi.md)) CCGS'nin sprint komutlarından önce gelir. CCGS komutları yazmadan önce onay sorar; bu bilinçli.

Gereksinim: Git Bash (Windows'ta Git for Windows ile gelir) ve Python 3. Hook'lar bash betiğidir.

## Çalışma akışı (ajanla)

1. Ajanı repo kökünde aç.
2. Görev ver: "`#12`'yi yap" → ajan `gorev-al` skill'iyle issue'yu okur, `gorev/<no>-<kısa-ad>` branch'i açar, Unity MCP ile çalışır, Console + EditMode testlerini kontrol eder, PR açar.
3. PR'da hangi ajanla yapıldığı ve doğrulama sonucu yazılır.
4. Kurallar: [AGENTS.md](../AGENTS.md). Git ve sahne çakışmaları: [14-git-ve-unity.md](14-git-ve-unity.md).

## Sorun giderme

| Belirti                             | Çözüm                                                                                                                      |
| ----------------------------------- | -------------------------------------------------------------------------------------------------------------------------- |
| Ajan `UnityMCP` araçlarını görmüyor | Unity açık mı, `Window > MCP for Unity` bağlı mı? Codex'te proje trusted mı? Ajanı yeniden başlat.                         |
| Windows'ta `uvx` bulunamadı         | uv kurulduktan sonra terminali/ajanı kapatıp aç. Olmazsa `where uvx` ile tam yolu bul; config'i değiştirme, PATH'i düzelt. |
| Araçlar iki kez görünüyor           | Global ayarda aynı sunucunun eski kopyası var; [Kişisel MCP ve skill'ler](#kişisel-mcp-ve-skilller).                       |
| `check`: `.claude/skills` farklı    | `setup` çalıştır, değişeni commit'le.                                                                                      |
| Unity sürümü uyuşmuyor              | Projeyi başka sürümle **açma**, Unity yükseltme diyaloğunu onaylama. Doğru sürümü kur.                                     |

## Kaynaklar

- [MCP for Unity](https://github.com/CoplayDev/unity-mcp), [PyPI mcpforunityserver](https://pypi.org/project/mcpforunityserver/)
- [MCP for Blender](https://github.com/ahujasid/blender-mcp), [PyPI mcp-for-blender](https://pypi.org/project/mcp-for-blender/)
- [Unity 6.3 LTS 6000.3.30f1](https://unity.com/releases/editor/whats-new/6000.3.30f1), [Unity 6 destek süreleri](https://unity.com/releases/unity-6/support)
- [Claude Code skill'leri](https://code.claude.com/docs/en/skills), [Codex MCP](https://learn.chatgpt.com/docs/extend/mcp), [Antigravity skill'leri](https://antigravity.google/docs/skills)
