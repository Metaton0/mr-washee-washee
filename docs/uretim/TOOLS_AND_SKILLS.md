# Araçlar ve skill'ler (#191)

Bu işte kullanılan araçların listesi. Sürümlerin tek kaynağı [`tools/agent-env/versions.json`](../../tools/agent-env/versions.json), kurulum adımları [docs/17](../17-gelistirme-ortami.md). Bu iş için **yeni araç, paket ya da MCP eklenmedi, sürüm değişmedi.**

## Araçlar

| Araç | Ne için | Nasıl |
| --- | --- | --- |
| Unity 6000.3.30f1 (URP) | Oyun, kurulum menüleri, testler | Proje kökünü Unity Hub'dan aç |
| UnityMCP 10.3.0 | Derleme, menü çalıştırma, test, konsol, oyun içi görüntü | `.mcp.json` içinde tanımlı |
| Blender 5.3 | Karakter, eşya ve sokak modelleri | Arka planda script ile (`-b --factory-startup -P`) |
| Python (Blender içindeki) + numpy | Heykel (SDF), doku pişirme, FBX çıktısı | Ayrı kurulum gerekmez |
| Git + Git LFS | `.fbx`, `.png`, ses dosyaları | `tools/git-setup.ps1` bir kez çalıştırılır |
| Codex CLI | İki bağımsız hata düzeltme turu (20 bulgu) | Bkz. [BUG_TRACKER.md](BUG_TRACKER.md) |

Blender MCP sahneye bakmak için hazır, ama modeller **scriptten** üretilir: aynı script aynı modeli verir, elle düzenlenmiş `.blend` saklanmaz.

## Skill'ler

| Skill | Nerede kullanıldı |
| --- | --- |
| `gorev-al` | Issue #191'i alma, branch açma |
| `cloth-sim`, `prop-artist`, `cozy-wholesome-mood` | Kıyafet dökümü, eşya silueti, sıcak atmosfer ölçütleri |

## Kullanılmayanlar

- Ücretli servis, AI model/doku/müzik üretimi (Meshy, Blender MCP `generate_*`) kullanılmadı.
- Animation Rigging paketi yok; el ve ayak uzanması projenin kendi `LimbMath` koduyla yapılır.
