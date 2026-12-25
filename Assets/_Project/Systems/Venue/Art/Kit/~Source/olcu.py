# Model ölçü tablosu / karşılaştırması (#194).
#   blender -b --factory-startup -P olcu.py -- yaz <klasör> <çıktı.json>          (FBX'lerin kutusu, üçgeni, nesne adları)
#   blender -b --factory-startup -P olcu.py -- bak <klasör> <eski.json> [Ad ...]  (farkı yazar; %2'yi aşan HATA)
import bpy, sys, os, json


def oku(yol):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=yol)
    lo, hi, uc = [1e9] * 3, [-1e9] * 3, 0
    ad = []
    mat = set()
    for o in bpy.data.objects:
        ad.append(o.name)
        if o.type != "MESH":
            continue
        for v in o.data.vertices:
            c = o.matrix_world @ v.co
            for i in range(3):
                lo[i], hi[i] = min(lo[i], c[i]), max(hi[i], c[i])
        uc += sum(len(p.vertices) - 2 for p in o.data.polygons)
        mat |= {m.name for m in o.data.materials if m}
    return {"lo": [round(x, 5) for x in lo], "hi": [round(x, 5) for x in hi], "ucgen": uc, "nesne": sorted(ad), "malzeme": sorted(mat)}


a = sys.argv[sys.argv.index("--") + 1 :]
if a[0] == "yaz":
    d = {f[:-4]: oku(os.path.join(a[1], f)) for f in sorted(os.listdir(a[1])) if f.endswith(".fbx")}
    json.dump(d, open(a[2], "w", encoding="utf-8"), indent=0)
    print("OLCU", len(d))
else:
    eski = json.load(open(a[2], encoding="utf-8"))
    for n in a[3:] or [f[:-4] for f in sorted(os.listdir(a[1])) if f.endswith(".fbx")]:
        y, e = oku(os.path.join(a[1], n + ".fbx")), eski.get(n)
        if e is None:
            print("YENI", n, [round(h - l, 3) for l, h in zip(y["lo"], y["hi"])], y["ucgen"], y["malzeme"])
            continue
        if y["lo"] == e["lo"] and y["hi"] == e["hi"] and y["ucgen"] == e["ucgen"]:
            continue
        kot = []
        for i in range(3):
            b = max(0.10, e["hi"][i] - e["lo"][i])
            for k in ("lo", "hi"):
                f = abs(y[k][i] - e[k][i]) / b
                if f > 0.02:
                    kot.append("%s%s %.3f>%.3f" % ("xyz"[i], k, e[k][i], y[k][i]))
        if y["nesne"] != e["nesne"]:
            kot.append("nesne %s>%s" % (e["nesne"], y["nesne"]))
        print("HATA " if kot else "TAMAM", n, "ucgen %d>%d" % (e["ucgen"], y["ucgen"]), y["malzeme"], "; ".join(kot))
