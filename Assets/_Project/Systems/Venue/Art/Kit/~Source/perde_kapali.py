"""Gazino girişinin kapalı perdesi (#209): var olan CurtainDoor modelinden ve dokusundan üretilir.

- CurtainFrame: çerçeve, boru ve halkalar (halkalar kapalı perdeye göre yayılır; bağ halatı ve püskül yok).
- CurtainCloth: iki kanat kumaş, kapalı; dokusu eski kanattan süzülür (Textures/Bake/CurtainCloth*). Genişlik düz (x -> u), kıvrım yalnızca derinlikte; ClothCurtain bunu
  çalışırken CurtainSim ızgarasına bindirir.

Çalıştır (Blender 4+/bpy): python perde_kapali.py <Models klasörü>
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

import bpy  # pip'teki bpy: bmesh'ten önce gelmeli.
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

MODELS = sys.argv[-1]
DIS, IC = 0.698, -0.018  # Kanadın dış ve iç kenarı; iç kenarlar ortada 3,6 cm üst üste biner.
BINDIRME = 0.007         # Kanatların derinlik farkı (üst üste binen yerde titreşmesin).
KAT, ZB, Z0, Z1 = 6, 1.120, 0.0487, 2.108  # kit_e3.curtain_door ile aynı.
N = 480
NU, NV, KALIN = 36, 14, 0.006  # Kumaş ızgarası ve kalınlığı.
GEN, BOY = 1024, 2048    # Kumaş dokusu.


def kenar(z):
    if z >= ZB:
        return 0.112 + 0.318 * min(1.0, (z - ZB) / (Z1 - ZB)) ** 1.45
    return 0.112 + 0.130 * (1 - (1 - (ZB - z) / (ZB - Z0)) ** 2.2)


def egri(z):
    """Eski kanadın z yüksekliğindeki kesiti: (u, x, y)."""
    w = kenar(z)
    sikma = max(0.0, 1 - abs(z - ZB) / 0.30)
    out = []
    for j in range(N + 1):
        u = j / N
        dal = math.sin(2 * math.pi * KAT * u + 0.5)
        dalga = 0.034 * (0.75 + 0.25 * math.sin(KAT * u * 3 + 1)) * abs(dal) ** 0.75 * (1 if dal > 0 else -1)
        kay = 0.012 * math.sin(4 * math.pi * KAT * u) * (1 - sikma * 0.7) * (w / 0.42) * (0 < u < 1)
        y = -0.060 - 0.010 * sikma + dalga * (1 - 0.35 * sikma)
        out.append((u, 0.698 - w * u + kay, max(-0.106, min(-0.012, y)), max(-0.106, min(-0.012, -0.060 + dalga))))
    return out


def adalar(bm):
    seen, out = set(), []
    for v in bm.verts:
        if v in seen:
            continue
        seen.add(v)
        stack, isl = [v], []
        while stack:
            a = stack.pop()
            isl.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in seen:
                    seen.add(b)
                    stack.append(b)
        out.append(isl)
    return out


def kutu(isl):
    return [(min(v.co[i] for v in isl), max(v.co[i] for v in isl)) for i in range(3)]


def tur(isl):
    (x0, x1), (y0, y1), (z0, z1) = kutu(isl)
    dx, dy, dz = x1 - x0, y1 - y0, z1 - z0
    if len(isl) > 1000:
        return "kumas"
    if dz < 0.006 and dx < 0.08 and max(abs(x0), abs(x1)) < 0.70 and (z0 > 2.04 or 0.11 < z0 < 0.13):
        return "dikis"
    if z0 > 2.08 and dx < 0.03 and max(abs(x0), abs(x1)) < 0.70:
        return "halka"
    if 0.80 < z0 and z1 < 1.33 and min(abs(x0), abs(x1)) < 0.70:
        return "bag"
    return "cerceve"


def yukle():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, "CurtainDoor.fbx"))
    o = bpy.context.selected_objects[0]
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


def kaydet(o, ad):
    o.name = o.data.name = ad
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(MODELS, ad + ".fbx"), use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
        path_mode="STRIP", bake_anim=False)


def cerceve():
    o = yukle()
    bm = bmesh.new()
    bm.from_mesh(o.data)
    sil = []
    say = {}
    for isl in adalar(bm):
        t = tur(isl)
        say[t] = say.get(t, 0) + 1
        if t in ("kumas", "dikis", "bag"):
            sil += isl
        elif t == "halka":
            x = sum(kutu(isl)[0]) / 2
            s = 1 if x > 0 else -1
            j = (0.690 - abs(x)) / 0.424 * (KAT + 0.3) - 0.15
            yeni = s * (DIS - 0.012 - (DIS - IC - 0.04) * max(0.0, j) / KAT)
            for v in isl:
                v.co.x += yeni - x
    print(say)
    bmesh.ops.delete(bm, geom=sil, context="VERTS")
    bm.to_mesh(o.data)
    bm.free()
    kaydet(o, "CurtainFrame")


def eski_doku(kanallar):
    """Eski kanadın bağdan uzak kısmından (z 1,5-2,0) kıvrım boyunca ortalama renk: {harita: (N, 3)}."""
    o = yukle()
    me = o.data
    yuzler = [p for p in me.polygons if p.center.x > 0.2 and p.center.z > 0.2 and len(p.vertices) == 3]
    agac = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in yuzler])
    uv = me.uv_layers[0].data
    top = {k: np.zeros((GEN, 3)) for k in kanallar}
    say = np.zeros((GEN, 1))
    for z in np.linspace(1.5, 2.0, 40):
        kesit = egri(z)
        for i in range(GEN):
            _, x, y, _ = kesit[round(i / (GEN - 1) * N)]
            nokta, normal, yuz, uzak = agac.find_nearest(Vector((x, y - 0.004, z)))
            if yuz is None or uzak > 0.008 or normal.y > 0.2:
                continue
            p = yuzler[yuz]
            a, b, c = (me.vertices[k].co for k in p.vertices)
            t = barycentric_transform(nokta, a, b, c, *(uv[k].uv.to_3d() for k in p.loop_indices))
            say[i] += 1
            for k, im in kanallar.items():
                h, w = im.shape[:2]
                top[k][i] += im[min(h - 1, int((1 - t.y) * h)), min(w - 1, int(t.x * w)), :3]
    dolu = np.flatnonzero(say[:, 0] > 3)
    # Kıvrımın önden görünmeyen dik yüzleri komşudan tamamlanır.
    cizgi = {k: np.stack([np.interp(np.arange(GEN), dolu, v[dolu, c] / say[dolu, 0]) for c in range(3)], 1) for k, v in top.items()}
    print("profil", len(dolu), "/", GEN)
    return cizgi


def doku():
    """Kapalı perdenin kendi dokusu: eski perdenin kıvrım gölgesi + aynı kadife dokusu, bağ izi olmadan."""
    bake = os.path.join(MODELS, "..", "Textures", "Bake")
    ham = {k: np.asarray(Image.open(os.path.join(bake, "CurtainDoor" + k + ".png")).convert("RGB")).astype(float) for k in ("", "_M", "_N")}
    profil = eski_doku(ham)
    for k, im in ham.items():
        h, w = im.shape[:2]
        # Atlastaki düz kadife alanı; kıvrım çizgisini ve bağ izini at, yalnızca iplik/pütür kalsın.
        yama = im[int(0.10 * h):int(0.25 * h), int(0.60 * w):int(0.68 * w)]
        r = max(4, h // 90)
        genis = np.asarray(Image.fromarray(yama.astype(np.uint8)).filter(ImageFilter.BoxBlur(r))).astype(float)
        puruz = np.clip(yama - genis, -22, 22)
        # Aynalı döşenir: ek yeri görünmez.
        puruz = np.concatenate([puruz, puruz[:, ::-1]], 1)
        puruz = np.concatenate([puruz, puruz[::-1]], 0)
        puruz = np.asarray(Image.fromarray((puruz + 128).astype(np.uint8)).resize((GEN, BOY * 2 // 3), Image.LANCZOS)).astype(float) - 128
        puruz = np.concatenate([puruz, puruz], 0)[:BOY]
        zemin = np.array([[[128, 128, 255]]]) if k == "_N" else np.stack(
            [np.convolve(np.pad(profil[k][:, c], 8, "edge"), np.full(17, 1 / 17), "valid") for c in range(3)], 1)[None]
        cikti = zemin + puruz
        if k == "":
            for z in (Z1 - 0.055, Z0 + 0.075):
                y = int((Z1 - z) / (Z1 - Z0) * BOY)
                for j in range(30):
                    a = int((j + 0.12) / 30 * GEN)
                    cikti[y - 1:y + 2, a:a + int(0.55 / 30 * GEN)] = (214, 178, 104)
        son = Image.fromarray(np.clip(cikti, 0, 255).astype(np.uint8))
        if k == "_M":
            # Alfa parlaklıktır (URP Lit); atılırsa kadife ayna gibi yansıtır.
            alfa = np.asarray(Image.open(os.path.join(bake, "CurtainDoor_M.png")).convert("RGBA"))[..., 3]
            son.putalpha(int(alfa[int(0.10 * h):int(0.25 * h), int(0.60 * w):int(0.68 * w)].mean()))
        son.save(os.path.join(bake, "CurtainCloth" + k + ".png"), optimize=True)


def kumas():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    me = bpy.data.meshes.new("CurtainCloth")
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    for s in (-1, 1):
        kose = {}
        for yuz in (0, 1):  # 0: ön, 1: arka
            for i in range(NV + 1):
                v = i / NV
                for j in range(NU + 1):
                    u = j / NU
                    dal = math.sin(2 * math.pi * KAT * u + 0.5)
                    y = -0.060 + 0.034 * (0.75 + 0.25 * math.sin(KAT * u * 3 + 1)) * abs(dal) ** 0.75 * (1 if dal > 0 else -1)
                    kose[yuz, i, j] = (bm.verts.new((s * (DIS - (DIS - IC) * u), y + s * BINDIRME + (yuz - 0.5) * KALIN, Z1 + (Z0 - Z1) * v)), u, 1 - v)

        def dortgen(*k):
            f = bm.faces.new([kose[q][0] for q in (k if s > 0 else k[::-1])])
            for l in f.loops:
                l[uvl].uv = uvler[l.vert]
            f.smooth = True

        uvler = {q[0]: (q[1], q[2]) for q in kose.values()}
        for i in range(NV):
            for j in range(NU):
                dortgen((0, i, j), (0, i, j + 1), (0, i + 1, j + 1), (0, i + 1, j))
                dortgen((1, i, j), (1, i + 1, j), (1, i + 1, j + 1), (1, i, j + 1))
            for j in (0, NU):
                k = ((0, i, j), (0, i + 1, j), (1, i + 1, j), (1, i, j))
                dortgen(*(k if j else k[::-1]))
        for j in range(NU):
            for i in (0, NV):
                k = ((0, i, j), (1, i, j), (1, i, j + 1), (0, i, j + 1))
                dortgen(*(k if not i else k[::-1]))
    # Kanat aynalı: hangi sarmalın dışa baktığını Blender bulsun.
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for e in bm.edges:
        e.smooth = e.calc_face_angle(0) < math.radians(60)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(bpy.data.materials.new("Kit_B_CurtainCloth"))
    o = bpy.data.objects.new("CurtainCloth", me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    kaydet(o, "CurtainCloth")
    print("ucgen", sum(len(p.vertices) - 2 for p in me.polygons))


cerceve()
doku()
kumas()
