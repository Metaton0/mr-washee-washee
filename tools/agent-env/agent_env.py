# /// script
# requires-python = ">=3.11"
# ///
"""Mr Washee Washee: ekip geliştirme ortamı kurulum ve doğrulama aracı.

Kullanım (repo kökünde):
    uv run tools/agent-env/agent_env.py check   # yalnızca kontrol eder, hiçbir şey değiştirmez
    uv run tools/agent-env/agent_env.py setup   # skill'leri eşitler, Antigravity MCP ayarını yazar (önce yedek alır)
    uv run tools/agent-env/agent_env.py vendor-skills  # dış skill paketlerini versions.json'daki commit'ten repoya alır (yalnızca paket güncellerken)

Tek kaynak: tools/agent-env/versions.json. Ayrıntı: docs/17-gelistirme-ortami.md
"""
from __future__ import annotations

import json
import os
import platform
import re
import shutil
import subprocess
import sys
import time
import tomllib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
VERSIONS = json.loads((ROOT / "tools/agent-env/versions.json").read_text(encoding="utf-8"))
SKILLS_SRC = ROOT / ".agents/skills"
SKILLS_CLAUDE = ROOT / ".claude/skills"
ANTIGRAVITY_FRAGMENT = ROOT / "tools/agent-env/antigravity-mcp.json"
HOME = Path.home()
WINDOWS = platform.system() == "Windows"

results: list[tuple[str, str, str]] = []  # (durum, başlık, ayrıntı)


def ok(title: str, detail: str = "") -> None:
    results.append(("OK", title, detail))


def warn(title: str, detail: str = "") -> None:
    results.append(("UYARI", title, detail))


def fail(title: str, detail: str = "") -> None:
    results.append(("HATA", title, detail))


def parse_ver(text: str) -> tuple[int, ...] | None:
    m = re.search(r"(\d+)\.(\d+)(?:\.(\d+))?", text)
    if not m:
        return None
    return tuple(int(x) for x in m.groups(default="0"))


def run(cmd: list[str]) -> str | None:
    exe = shutil.which(cmd[0])
    if not exe:
        return None
    try:
        out = subprocess.run([exe, *cmd[1:]], capture_output=True, text=True, timeout=30)
    except (OSError, subprocess.TimeoutExpired):
        return None
    return (out.stdout or "") + (out.stderr or "")


def load_env() -> dict[str, str]:
    env = dict(os.environ)
    f = ROOT / ".env"
    if f.exists():
        for line in f.read_text(encoding="utf-8").splitlines():
            line = line.strip()
            if line and not line.startswith("#") and "=" in line:
                k, v = line.split("=", 1)
                if v.strip():
                    env.setdefault(k.strip(), v.strip())
    return env


# ---------------------------------------------------------------- araçlar
def check_tools() -> None:
    cmds = {
        "git": ["git", "--version"],
        "git-lfs": ["git", "lfs", "version"],
        "gh": ["gh", "--version"],
        "uv": ["uv", "--version"],
        "node": ["node", "--version"],
        "claude": ["claude", "--version"],
        "codex": ["codex", "--version"],
    }
    for name, minimum in VERSIONS["minimum"].items():
        out = run(cmds[name])
        if out is None:
            fail(f"{name} bulunamadı", f"en az {minimum} kur (docs/17-gelistirme-ortami.md)")
            continue
        have = parse_ver(out)
        need = parse_ver(minimum)
        if have is None:
            warn(f"{name} sürümü okunamadı", out.strip()[:80])
        elif have < need:
            fail(f"{name} eski", f"{'.'.join(map(str, have))} var, en az {minimum} gerekli")
        else:
            ok(f"{name} {'.'.join(map(str, have))}", f"en az {minimum}")


def check_unity(env: dict[str, str]) -> None:
    want = VERSIONS["exact"]["unity"]
    pv = ROOT / "ProjectSettings/ProjectVersion.txt"
    if pv.exists():
        m = re.search(r"m_EditorVersion:\s*(\S+)", pv.read_text(encoding="utf-8"))
        if m and m.group(1) != want:
            fail("Proje Unity sürümü listeyle uyuşmuyor", f"ProjectVersion.txt {m.group(1)}, liste {want}")
        elif m:
            ok(f"Proje Unity sürümü {want}")
    candidates = []
    if env.get("UNITY_EDITOR_PATH"):
        candidates.append(Path(env["UNITY_EDITOR_PATH"]))
    if WINDOWS:
        candidates.append(Path(rf"C:\Program Files\Unity\Hub\Editor\{want}\Editor\Unity.exe"))
    elif platform.system() == "Darwin":
        candidates.append(Path(f"/Applications/Unity/Hub/Editor/{want}/Unity.app"))
    else:
        candidates.append(HOME / f"Unity/Hub/Editor/{want}/Editor/Unity")
    if any(p.exists() and want in str(p) for p in candidates):
        ok(f"Unity {want} kurulu")
    elif any(p.exists() for p in candidates):
        warn("UNITY_EDITOR_PATH listedeki sürümü göstermiyor", f"beklenen {want}")
    else:
        fail(f"Unity {want} bulunamadı", "Unity Hub > Installs > Install Editor > Archive; ya da .env içinde UNITY_EDITOR_PATH ver")


def check_blender(env: dict[str, str]) -> None:
    want = VERSIONS["exact"]["blender"]
    exe = env.get("BLENDER_PATH") or shutil.which("blender")
    if not exe and WINDOWS:
        p = Path(rf"C:\Program Files\Blender Foundation\Blender {want}\blender.exe")
        exe = str(p) if p.exists() else None
    if not exe or not Path(exe).exists():
        warn(f"Blender {want} bulunamadı", "yalnızca asset işi yapacaksan gerekli; .env içinde BLENDER_PATH ver")
        return
    out = run([exe, "--version"]) or ""
    have = parse_ver(out)
    if have and ".".join(map(str, have[:2])) == want:
        ok(f"Blender {'.'.join(map(str, have))}")
    else:
        fail("Blender sürümü listeyle uyuşmuyor", f"{out.splitlines()[0] if out else '?'} var, {want}.x gerekli")


# ---------------------------------------------------------------- config
def expected_servers() -> dict:
    return json.loads(ANTIGRAVITY_FRAGMENT.read_text(encoding="utf-8"))["mcpServers"]


def norm(server: dict) -> tuple:
    return (server.get("command"), tuple(server.get("args", [])), tuple(sorted((server.get("env") or {}).items())))


def check_repo_configs() -> None:
    want = expected_servers()
    claude = json.loads((ROOT / ".mcp.json").read_text(encoding="utf-8"))["mcpServers"]
    codex = tomllib.loads((ROOT / ".codex/config.toml").read_text(encoding="utf-8")).get("mcp_servers", {})
    for label, conf in (("Claude Code .mcp.json", claude), ("Codex .codex/config.toml", codex)):
        if {k: norm(v) for k, v in conf.items()} == {k: norm(v) for k, v in want.items()}:
            ok(f"{label} ortak listeyle aynı")
        else:
            fail(f"{label} ortak listeden farklı", "üç config dosyası aynı PR'da birlikte değişmeli")
    names = set(VERSIONS["mcp_servers"])
    if set(want) != names:
        fail("versions.json mcp_servers ile config uyuşmuyor", f"{sorted(want)} vs {sorted(names)}")


def check_skills() -> None:
    if not SKILLS_SRC.exists():
        fail(".agents/skills yok")
        return
    diffs = []
    for src in SKILLS_SRC.rglob("*"):
        if src.is_file():
            dst = SKILLS_CLAUDE / src.relative_to(SKILLS_SRC)
            if not dst.exists() or dst.read_bytes() != src.read_bytes():
                diffs.append(str(src.relative_to(SKILLS_SRC)))
    if SKILLS_CLAUDE.exists():
        for dst in SKILLS_CLAUDE.rglob("*"):
            if dst.is_file() and not (SKILLS_SRC / dst.relative_to(SKILLS_CLAUDE)).exists():
                diffs.append(f"fazla: {dst.relative_to(SKILLS_CLAUDE)}")
    if diffs:
        fail(".claude/skills, .agents/skills ile aynı değil", "setup çalıştır: " + ", ".join(diffs[:5]))
    else:
        ok("Skill'ler üç ajanda aynı (.agents/skills = .claude/skills)")


def global_servers() -> dict[str, list[str]]:
    found: dict[str, list[str]] = {}
    f = HOME / ".claude.json"
    if f.exists():
        try:
            found["Claude Code (~/.claude.json)"] = list(json.loads(f.read_text(encoding="utf-8")).get("mcpServers", {}))
        except (json.JSONDecodeError, UnicodeDecodeError):
            pass
    f = HOME / ".codex/config.toml"
    if f.exists():
        try:
            found["Codex (~/.codex/config.toml)"] = list(tomllib.loads(f.read_text(encoding="utf-8")).get("mcp_servers", {}))
        except (tomllib.TOMLDecodeError, UnicodeDecodeError):
            pass
    f = antigravity_config_path()
    if f.exists():
        try:
            found["Antigravity (~/.gemini/config/mcp_config.json)"] = list(json.loads(f.read_text(encoding="utf-8")).get("mcpServers", {}))
        except (json.JSONDecodeError, UnicodeDecodeError):
            pass
    return found


def check_global_servers() -> None:
    names = set(VERSIONS["mcp_servers"])
    lower = {n.lower(): n for n in names}
    for agent, servers in global_servers().items():
        for s in servers:
            if s in names:
                continue
            if s.lower() in lower:
                warn(f"{agent}: '{s}' global tanımı var", f"repodaki '{lower[s.lower()]}' ile çift Unity/Blender aracı çıkar; bu repoda kapat (docs/17)")
            else:
                warn(f"{agent}: ortak listede olmayan MCP '{s}'", "bu repoda kapalı tut (docs/17 > Kişisel MCP ve skill'ler)")


def antigravity_config_path() -> Path:
    return HOME / ".gemini/config/mcp_config.json"


def check_antigravity() -> None:
    f = antigravity_config_path()
    if not f.exists():
        fail("Antigravity MCP ayarı yok", "setup çalıştır")
        return
    try:
        servers = json.loads(f.read_text(encoding="utf-8")).get("mcpServers", {})
    except json.JSONDecodeError:
        fail("Antigravity mcp_config.json bozuk JSON")
        return
    want = expected_servers()
    bad = [k for k, v in want.items() if k not in servers or norm(servers[k]) != norm(v) or servers[k].get("disabled")]
    if bad:
        fail("Antigravity MCP ayarı ortak listeden farklı", "setup çalıştır: " + ", ".join(bad))
    else:
        ok("Antigravity MCP ayarı ortak listeyle aynı")


# ---------------------------------------------------------------- dış skill paketleri
THIRD_PARTY = ROOT / "tools/agent-env/third_party"


def vendor_skills() -> int:
    """versions.json > skill_packs içindeki paketleri sabit commit'ten .agents/skills altına kopyalar."""
    import tempfile

    owners: dict[str, str] = {}
    for pack in VERSIONS["skill_packs"]:
        old = THIRD_PARTY / pack["name"] / "manifest.txt"
        if old.exists():  # önceki sürümün klasörlerini temizle
            for line in old.read_text(encoding="utf-8").splitlines():
                if line and not line.startswith("#") and (SKILLS_SRC / line).exists():
                    shutil.rmtree(SKILLS_SRC / line)
        with tempfile.TemporaryDirectory() as tmp:
            repo = Path(tmp) / "repo"
            subprocess.run(["git", "init", "-q", str(repo)], check=True)
            subprocess.run(["git", "-C", str(repo), "fetch", "-q", "--depth", "1", pack["repo"], pack["commit"]], check=True)
            subprocess.run(["git", "-C", str(repo), "checkout", "-q", "FETCH_HEAD"], check=True)
            copied = []
            for source in pack["sources"]:
                base = repo / source["path"]
                dirs = [base] if (base / "SKILL.md").exists() else sorted(d for d in base.iterdir() if d.is_dir())
                for d in dirs:
                    if "include" in source and d.name not in source["include"]:
                        continue
                    if d.name in source.get("exclude", []):
                        continue
                    if d.name in owners:
                        raise SystemExit(f"isim çakışması: '{d.name}' hem {owners[d.name]} hem {pack['name']} içinde")
                    owners[d.name] = pack["name"]
                    dst = SKILLS_SRC / d.name
                    if dst.exists():
                        shutil.rmtree(dst)
                    shutil.copytree(d, dst)
                    copied.append(d.name)
            out = THIRD_PARTY / pack["name"]
            out.mkdir(parents=True, exist_ok=True)
            for lf in pack["license_files"]:
                shutil.copy2(repo / lf, out / lf)
        (out / "manifest.txt").write_text(
            f"# {pack['repo']} @ {pack['commit']} ({pack['license']})\n# Bu klasörleri elle düzenleme; güncelleme: versions.json + vendor-skills\n"
            + "\n".join(copied) + "\n",
            encoding="utf-8",
        )
        print(f"{pack['name']}: {len(copied)} skill")
    print("Şimdi setup çalıştır ki .claude/skills de güncellensin.")
    return 0


# ---------------------------------------------------------------- setup
def setup() -> None:
    # 1) skill'leri eşitle
    if SKILLS_CLAUDE.exists():
        shutil.rmtree(SKILLS_CLAUDE)
    shutil.copytree(SKILLS_SRC, SKILLS_CLAUDE)
    print("skill'ler kopyalandı: .agents/skills -> .claude/skills")

    # 2) Antigravity global MCP ayarına ortak sunucuları yaz (önce yedek)
    f = antigravity_config_path()
    data = {"mcpServers": {}}
    if f.exists():
        stamp = time.strftime("%Y%m%d-%H%M%S")
        backup = f.with_name(f"mcp_config.json.mrwashee-{stamp}.bak")
        shutil.copy2(f, backup)
        print(f"yedek alındı: {backup}")
        data = json.loads(f.read_text(encoding="utf-8"))
        data.setdefault("mcpServers", {})
    want = expected_servers()
    for name in list(data["mcpServers"]):
        if name.lower() in {n.lower() for n in want} and name not in want:
            print(f"Antigravity: '{name}' adı '{[n for n in want if n.lower() == name.lower()][0]}' olarak değiştirildi")
            del data["mcpServers"][name]
    data["mcpServers"].update(want)
    f.parent.mkdir(parents=True, exist_ok=True)
    f.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"Antigravity MCP ayarı yazıldı: {f}")

    # 3) .env yoksa örnekten oluştur
    env = ROOT / ".env"
    if not env.exists():
        shutil.copy2(ROOT / ".env.example", env)
        print(".env oluşturuldu (.env.example'dan). Gerekirse yolları doldur.")
    print("\nŞimdi kontrol ediliyor...\n")


def check() -> int:
    env = load_env()
    check_tools()
    check_unity(env)
    check_blender(env)
    check_repo_configs()
    check_skills()
    check_antigravity()
    check_global_servers()
    width = max(len(t) for _, t, _ in results)
    for status, title, detail in results:
        print(f"[{status:5}] {title.ljust(width)}  {detail}")
    errors = sum(1 for s, _, _ in results if s == "HATA")
    warns = sum(1 for s, _, _ in results if s == "UYARI")
    print(f"\n{errors} hata, {warns} uyarı.")
    print("Hata yoksa sıradaki adım: docs/17-gelistirme-ortami.md > 'MCP bağlantısını doğrula'.")
    return 1 if errors else 0


def main() -> int:
    if sys.stdout.encoding and sys.stdout.encoding.lower() != "utf-8":
        try:
            sys.stdout.reconfigure(encoding="utf-8")
        except AttributeError:
            pass
    cmd = sys.argv[1] if len(sys.argv) > 1 else "check"
    if cmd == "setup":
        setup()
        return check()
    if cmd == "check":
        return check()
    if cmd == "vendor-skills":
        return vendor_skills()
    print(__doc__)
    return 2


if __name__ == "__main__":
    raise SystemExit(main())
