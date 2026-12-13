---
name: ortam-dogrula
description: Mr Washee Washee geliştirme ortamının ekip listesine uyduğunu ve Unity/Blender MCP bağlantısının çalıştığını doğrula. Oturum başında, kurulumdan sonra ya da "ortamı kontrol et", "MCP çalışıyor mu" denince kullan.
---

# Ortam doğrula

Ayrıntı: [docs/17-gelistirme-ortami.md](../../../docs/17-gelistirme-ortami.md).

1. Repo kökünde çalıştır ve çıktıyı kullanıcıya özetle:
   ```
   uv run tools/agent-env/agent_env.py check
   ```
   `HATA` satırı varsa düzeltmeyi kullanıcıya öner (çoğu zaman `uv run tools/agent-env/agent_env.py setup`). Sürüm yükseltmeyi kendin yapma; ekip listesi `tools/agent-env/versions.json`'dır.
2. Unity MCP: Unity Editor açıksa MCP ile Console'u oku ve aktif sahnenin adını söyle. Araç yoksa ya da bağlanamıyorsa: Unity'de `Window > MCP for Unity` penceresinin bağlı göründüğünü kontrol ettir.
3. Blender MCP (yalnızca asset işi yapılacaksa): Blender açık ve eklenti bağlıysa `get_scene_info` ile sahnedeki nesneleri listele.
4. Sonucu tek satırla bitir: "Ortam hazır" ya da neyin eksik olduğu.

Bu skill hiçbir dosyayı değiştirmez. `setup` yalnızca kullanıcı onaylarsa çalıştırılır.
