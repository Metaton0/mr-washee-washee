# Doku pişirme (#194): modelin bütün parçalarını tek atlasa açar; renk, köşe aşınması, köşe gölgesi, metal/parlaklık ve
# kabartmayı düğümlerden hesaplayıp Textures/Bake/<Ad>.png, _M.png, _N.png yazar. Fotoğraf ya da dış doku yok: hepsi koddan.
# Işıyan ve saydam Kit_* malzemeleri (ve SAKLA listesi) pişmez, kendi yuvasında kalır. Unity tarafı: Editor/KitBakeSetup.cs.
import bpy, bmesh, math, os, json, random
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

TARIF = {}  # malzeme adı -> ayarlar
SAKLA = {"Kit_DeviceRed", "Kit_Glass"}
_UV = "Desen"


def dogrusal(c):
    return tuple((x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4) for x in c)


def T(ad, renk, tur="duz", renk2=None, puruz=0.5, metal=0.0, olcek=1.0, kenar=0.0, kenar_renk=None, pas=0.0, kir=0.15,
      kabart=0.0, oynak=0.07, resim=None):
    """Pişecek malzeme. tur: duz, ahsap, kumas, cizgi, potikare, puan, kece, tas, orgu, resim. olcek: desenin metredeki sıklık çarpanı.
    kenar: köşe aşınması (0-1), pas: paslı alan payı, kir: köşe kiri, kabart: yüzey pürüzü, oynak: ton oynaması."""
    m = bpy.data.materials.get(ad) or bpy.data.materials.new(ad)
    m.diffuse_color = (*dogrusal(renk), 1)
    TARIF[ad] = dict(renk=renk, tur=tur, renk2=renk2 or tuple(x * 0.72 for x in renk), puruz=puruz, metal=metal, olcek=olcek, kenar=kenar,
                     kenar_renk=kenar_renk or tuple(min(1, x * 1.18 + 0.05) for x in renk), pas=pas, kir=kir, kabart=kabart, oynak=oynak, resim=resim)
    return m


def tarif(m, spec):
    """Kit_* malzemesinden pişirme ayarı (yeniden kullanılan eski parçalar)."""
    if m.name in TARIF:
        return TARIF[m.name]
    s = spec.get(m.name)
    if s is None:
        raise RuntimeError("Tarifi olmayan malzeme: " + m.name)
    tur = {"wood": "ahsap", "fabric": "kumas", "stripes": "cizgi", "noise": "tas", "plaster": "tas"}.get(s["kind"], "duz")
    if m.name.startswith("Kit_Grain"):
        tur = "ahsap"
    pr = 1 - s["smoothness"]
    T(m.name, tuple(s["color"]), tur, tuple(s["color2"]), pr, s["metallic"], 1.0, 0.35 if tur == "ahsap" else 0.2 if s["metallic"] < 0.5 else 0.0,
      kabart=0.3 if tur in ("ahsap", "kumas") else 0.0)
    return TARIF[m.name]


class _D:
    """Kısa düğüm yazımı: d("MATH", {...}, giriş...) -> ilk çıkış."""

    def __init__(self, nt):
        self.nt = nt

    def __call__(self, tip, ayar=None, *giris, cikis=0, **adli):
        n = self.nt.nodes.new("ShaderNode" + tip)
        for k, v in (ayar or {}).items():
            setattr(n, k, v)
        for i, g in enumerate(giris):
            self.bag(g, n.inputs[i])
        for k, g in adli.items():
            self.bag(g, n.inputs[k.replace("_", " ")])
        return n.outputs[cikis]

    def bag(self, g, s):
        if g is None:
            return
        if isinstance(g, bpy.types.NodeSocket):
            self.nt.links.new(g, s)
        elif isinstance(g, (tuple, list)) and len(g) == 3 and len(s.default_value) == 4:
            s.default_value = (*g, 1)
        else:
            s.default_value = g

    def mat(self, op, a, b=None, c=None, clamp=False):
        return self("Math", {"operation": op, "use_clamp": clamp}, a, b, c)

    def vek(self, op, a, b):
        return self("VectorMath", {"operation": op}, a, b)

    def karis(self, t, a, b, tip="MIX"):
        n = self.nt.nodes.new("ShaderNodeMix")
        n.data_type, n.blend_type = "RGBA", tip
        self.bag(t, n.inputs[0])
        self.bag(a, n.inputs[6])
        self.bag(b, n.inputs[7])
        return n.outputs[2]

    def basamak(self, x, a, b):
        n = self.nt.nodes.new("ShaderNodeMapRange")
        n.interpolation_type = "SMOOTHSTEP"
        for i, g in enumerate((x, a, b, 0.0, 1.0)):
            self.bag(g, n.inputs[i])
        return n.outputs[0]

    def gurultu(self, v, sik, det=3.0, kaba=0.55, boz=0.0):
        n = self.nt.nodes.new("ShaderNodeTexNoise")
        self.bag(v, n.inputs["Vector"])
        n.inputs["Scale"].default_value, n.inputs["Detail"].default_value = sik, det
        n.inputs["Roughness"].default_value, n.inputs["Distortion"].default_value = kaba, boz
        return n.outputs[0]


def _agac(m, t, ao_uz, pah):
    """Malzemenin pişirme ağacı; dönen: (renk, metal, pürüz, ao, normal) çıkışları."""
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    d = _D(nt)
    # Aynı parçanın dış yüzü: dikiş izi olmasın diye 3B koordinat.
    p3 = d("TexCoord", None, cikis=3)
    uv = nt.nodes.new("ShaderNodeUVMap")
    uv.uv_map = _UV
    s = t["olcek"]
    # uv_pro 2 metreye böler
    duv = d("Mapping", None, uv.outputs[0], None, None, (2.0 * s, 2.0 * s, 1))
    sep = d("SeparateXYZ", None, duv).node
    u, v = sep.outputs[0], sep.outputs[1]
    a, b = dogrusal(t["renk"]), dogrusal(t["renk2"])
    tur, yuk = t["tur"], None
    if tur == "ahsap":
        g = d("CombineXYZ", None, d.mat("MULTIPLY", u, 14.0), d.mat("MULTIPLY", v, 1.3), 0.0)
        kaba = d.gurultu(g, 1.0, 3.0, 0.6, 0.8)
        lif = d.gurultu(d("CombineXYZ", None, d.mat("MULTIPLY", u, 160.0), d.mat("MULTIPLY", v, 5.0), 0.0), 1.0, 2.0)
        halka = d.mat("FRACT", d.mat("MULTIPLY", kaba, 5.0))
        halka = d.basamak(d.mat("ABSOLUTE", d.mat("SUBTRACT", halka, 0.5)), 0.5, 0.18)
        x = d.mat("ADD", d.mat("MULTIPLY", halka, 0.45), d.mat("MULTIPLY", d.basamak(lif, 0.42, 0.72), 0.5), clamp=True)
        renk = d.karis(x, a, b)
        yuk = d.mat("MULTIPLY", x, -0.6)
    elif tur in ("kumas", "cizgi", "potikare", "puan"):
        ip = d.mat("MULTIPLY", d.mat("ADD", d.mat("SINE", d.mat("MULTIPLY", u, 2200.0)), d.mat("SINE", d.mat("MULTIPLY", v, 2200.0))), 0.25)
        yuk = d.mat("ADD", ip, d.gurultu(p3, 60.0))
        if tur == "kumas":
            renk = d.karis(d.basamak(d.gurultu(p3, 26.0, 4.0), 0.35, 0.75), a, b)
        else:
            cu = d.basamak(d.mat("ABSOLUTE", d.mat("SUBTRACT", d.mat("FRACT", u), 0.5)), 0.24, 0.26)
            cv = d.basamak(d.mat("ABSOLUTE", d.mat("SUBTRACT", d.mat("FRACT", v), 0.5)), 0.24, 0.26)
            if tur == "cizgi":
                renk = d.karis(cu, a, b)
            elif tur == "potikare":
                renk = d.karis(d.mat("MULTIPLY", d.mat("ADD", cu, cv), 0.5), a, b)
            else:
                kay = d.mat("MULTIPLY", d.mat("FLOOR", v), 0.5)
                du = d.mat("SUBTRACT", d.mat("FRACT", d.mat("ADD", u, kay)), 0.5)
                dv = d.mat("SUBTRACT", d.mat("FRACT", v), 0.5)
                r = d.mat("SQRT", d.mat("ADD", d.mat("MULTIPLY", du, du), d.mat("MULTIPLY", dv, dv)))
                renk = d.karis(d.basamak(r, 0.27, 0.24), a, b)
    elif tur == "kece":
        yuk = d.gurultu(p3, 420.0, 4.0, 0.8)
        renk = d.karis(d.basamak(d.gurultu(p3, 90.0, 5.0, 0.8), 0.3, 0.7), a, b)
    elif tur == "orgu":
        cu, cv = d.mat("SINE", d.mat("MULTIPLY", u, 6.2832)), d.mat("SINE", d.mat("MULTIPLY", v, 6.2832))
        x = d.basamak(d.mat("MULTIPLY", cu, cv), -0.5, 0.5)
        renk, yuk = d.karis(x, b, a), x
    elif tur == "tas":
        renk = d.karis(d.basamak(d.gurultu(p3, 5.0 * s, 5.0, 0.6, 0.6), 0.36, 0.74), a, b)
        yuk = d.gurultu(p3, 120.0 * s, 4.0)
    elif tur == "resim":
        im = nt.nodes.new("ShaderNodeTexImage")
        im.image = t["resim"]
        im.extension = "EXTEND"
        nt.links.new(uv.outputs[0], im.inputs[0])
        renk = im.outputs[0]
    else:
        renk = d("RGB", None)
        renk.default_value = (*a, 1)
    # Ton oynaması
    iri = d.gurultu(p3, 3.5, 3.0)
    oy = d.mat("ADD", 1.0 - t["oynak"], d.mat("MULTIPLY", iri, 2 * t["oynak"]))
    renk = d.karis(1.0, renk, d("CombineColor", None, oy, oy, oy), "MULTIPLY")
    # Köşe ve kuytu
    ao = d("AmbientOcclusion", {"samples": 8}, (1, 1, 1), ao_uz, cikis=1)
    pn = d("Bevel", {"samples": 6}, pah)
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    nokta = nt.nodes.new("ShaderNodeVectorMath")
    nokta.operation = "DOT_PRODUCT"
    nt.links.new(pn, nokta.inputs[0])
    nt.links.new(geo.outputs["Normal"], nokta.inputs[1])
    kose = d.mat("MULTIPLY", d.basamak(d.mat("SUBTRACT", 1.0, nokta.outputs["Value"]), 0.015, 0.20), d.basamak(ao, 0.55, 0.9))
    metal, puruz = t["metal"], t["puruz"]
    ince = d.gurultu(p3, 38.0, 4.0, 0.65)
    if metal > 0.5:
        puruz = d.mat("ADD", puruz - 0.05, d.mat("MULTIPLY", ince, 0.12))
    if t["kenar"] > 0:
        x = d.basamak(d.mat("ADD", d.mat("MULTIPLY", kose, 0.75), d.mat("MULTIPLY", ince, 0.75)), 0.92 - 0.35 * t["kenar"], 1.02 - 0.25 * t["kenar"])
        renk = d.karis(d.mat("MULTIPLY", x, min(1.0, 0.35 + t["kenar"])), renk, dogrusal(t["kenar_renk"]))
    # Işığı yakalayan köşe: çok hafif açık çizgi
    renk = d.karis(d.mat("MULTIPLY", kose, 0.16 if metal < 0.5 else 0.05), renk, (1, 0.97, 0.92))
    if t["pas"] > 0:
        yama = d.gurultu(p3, 7.0, 6.0, 0.62, 0.4)
        x = d.mat("ADD", d.mat("ADD", yama, d.mat("MULTIPLY", kose, 0.22)), d.mat("MULTIPLY", d.mat("SUBTRACT", 1.0, ao), 0.16))
        es = 0.78 - 0.30 * t["pas"]
        k = d.basamak(x, es, es + 0.035)
        hale = d.mat("MULTIPLY", d.basamak(x, es - 0.10, es + 0.02), 0.35)
        renk = d.karis(hale, renk, dogrusal((0.70, 0.45, 0.24)))
        pr = d.karis(d.basamak(ince, 0.35, 0.68), dogrusal((0.30, 0.16, 0.10)), dogrusal((0.62, 0.34, 0.18)))
        renk = d.karis(k, renk, pr)
        metal = d.mat("MULTIPLY", d.mat("SUBTRACT", 1.0, k), metal)
        puruz = d.mat("ADD", d.mat("MULTIPLY", k, 0.42), d.mat("MULTIPLY", puruz, 0.92) if isinstance(puruz, bpy.types.NodeSocket) else puruz * 0.92, clamp=True)
        ek = d.mat("MULTIPLY", k, d.mat("ADD", ince, 0.5))
        yuk = d.mat("ADD", yuk, ek) if yuk else ek
    golge = d.mat("SUBTRACT", 1.0, ao)
    renk = d.karis(d.mat("MULTIPLY", golge, 0.85, clamp=True), renk, d.karis(1.0, renk, (0.34, 0.25, 0.23), "MULTIPLY"))
    if t["kir"] > 0:
        x = d.mat("MULTIPLY", d.basamak(d.mat("ADD", d.mat("MULTIPLY", golge, 1.2), d.mat("MULTIPLY", ince, 0.5)), 0.45, 1.1), t["kir"])
        renk = d.karis(x, renk, dogrusal((0.30, 0.20, 0.13)))
    nor = pn
    if yuk is not None and (t["kabart"] > 0 or t["pas"] > 0):
        n = nt.nodes.new("ShaderNodeBump")
        n.inputs["Strength"].default_value = max(t["kabart"], 0.35 if t["pas"] else 0)
        n.inputs["Distance"].default_value = 0.0012
        nt.links.new(yuk, n.inputs["Height"])
        nt.links.new(pn, n.inputs["Normal"])
        nor = n.outputs[0]
    return d, renk, metal, puruz, ao, nor


def _hazirla_cycles(ornek):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    pr = bpy.context.preferences.addons["cycles"].preferences
    pr.compute_device_type = "OPTIX"
    pr.get_devices()
    for d in pr.devices:
        d.use = d.type == "OPTIX"
    sc.cycles.device = "GPU"
    sc.cycles.samples = ornek
    sc.cycles.use_denoising = False
    sc.render.bake.margin = 12
    sc.render.bake.use_clear = True


def gizli_sil(o, isin=26):
    """Başka parçanın içinde kalan, hiçbir yönden görünmeyen yüzleri siler (atlas ve üçgen boşa gitmesin)."""
    me = o.data
    # Camın arkası görünür: cam yüzler ışını kesmez
    cam = {i for i, m in enumerate(me.materials) if m is not None and m.name.startswith("Kit_Glass")}
    agac = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons if p.material_index not in cam])
    rnd = random.Random(7)
    yon = [Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized() for _ in range(isin * 3)]
    sil = []
    for p in me.polygons:
        n, vs = p.normal, [me.vertices[i].co for i in p.vertices]
        noktalar = [p.center] + [p.center.lerp(v, 0.9) for v in vs]
        # Büyük yüz sık örneklenir; yoksa ortası kapalı ama kenarı görünen yüz de silinir
        for _ in range(min(6000, 40 + int(p.area / 0.0001))):
            i = rnd.randrange(len(vs) - 2) + 1
            u, w = rnd.random(), rnd.random()
            if u + w > 1:
                u, w = 1 - u, 1 - w
            noktalar.append(vs[0] + (vs[i] - vs[0]) * u + (vs[i + 1] - vs[0]) * w)
        gor = False
        for q in noktalar:
            k = 0
            for d in yon:
                if d.dot(n) < 0.05:
                    continue
                k += 1
                if k > isin:
                    break
                if agac.ray_cast(q + n * 2e-4, d)[0] is None:
                    gor = True
                    break
            if gor:
                break
        if not gor:
            sil.append(p.index)
    if sil:
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.faces[i] for i in sil], context="FACES")
        bm.to_mesh(me)
        bm.free()
    return len(sil)


def _aktif(*obs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]


def ucgenle(o):
    _aktif(o)
    md = o.modifiers.new("t", "TRIANGULATE")
    md.keep_custom_normals = True
    md.min_vertices = 4
    bpy.ops.object.modifier_apply(modifier=md.name)


def _png(yol, dizi):
    h, w = dizi.shape[:2]
    im = bpy.data.images.new("yaz", w, h, alpha=True, float_buffer=False)
    im.colorspace_settings.name = "Non-Color"
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.clip(dizi, 0, 1).astype(np.float32).ravel())
    im.filepath_raw, im.file_format = yol, "PNG"
    im.save()
    bpy.data.images.remove(im)


def pisir(o, ad, kok, spec, uv_pro, boy=1024, ornek=12, ortak=None, ortak_var=False, gizli=True, ao=None):
    """o: birleşik model. Dönen: json satırı. ortak: maske ve normali paylaşan renk çeşitlerinin ortak adı."""
    hedef = os.path.join(kok, "Textures", "Bake")
    os.makedirs(hedef, exist_ok=True)
    # Önce üçgen: düz olmayan dörtgenin ortası yüzeyin altında kalır ve yanlışlıkla gizli sayılır
    ucgenle(o)
    if gizli:
        print("GIZLI_SILINDI", ad, gizli_sil(o))
    # Alanı sıfır üçgen açılımı bozar (NaN)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_area() < 1e-10], context="FACES")
    bm.to_mesh(o.data)
    bm.free()
    mats = [s.material for s in o.material_slots]
    kalan = {i for i, m in enumerate(mats) if m.name in SAKLA or m.name.startswith("Kit_Emit") or spec.get(m.name, {}).get("kind") in ("emit", "glass")}
    uv_pro(o)
    me = o.data
    me.uv_layers["UVMap"].name = _UV
    ek = None
    if any(p.material_index in kalan for p in me.polygons):
        _aktif(o)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_mode(type="FACE")
        bpy.ops.mesh.select_all(action="DESELECT")
        bpy.ops.object.mode_set(mode="OBJECT")
        for p in me.polygons:
            p.select = p.material_index in kalan
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.separate(type="SELECTED")
        bpy.ops.object.mode_set(mode="OBJECT")
        ek = next(q for q in bpy.context.selected_objects if q != o)
        ek.hide_render = True
    _aktif(o)
    ust = me.uv_layers.new(name="UVMap")
    me.uv_layers.active = ust
    ust.active_render = True
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.0, area_weight=0.2, correct_aspect=False, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, margin_method="ADD", margin=2.0 / boy, shape_method="AABB")
    bpy.ops.object.mode_set(mode="OBJECT")
    ust = me.uv_layers["UVMap"]
    dolu = sum(abs((q[1] - p[1]) * (r[0] - p[0]) - (q[0] - p[0]) * (r[1] - p[1])) / 2 for f in me.polygons for p, q, r in [[ust.data[i].uv for i in f.loop_indices[:3]]])
    if dolu != dolu:
        raise RuntimeError("Atlas açılımı bozuk: " + ad)
    olcu = max(o.dimensions)
    ao_uz, pah = ao or min(0.22, 0.16 * olcu + 0.01), min(0.006, 0.012 * olcu)
    _hazirla_cycles(ornek)
    im = bpy.data.images.new("bake", boy * 2, boy * 2, alpha=False, float_buffer=True)
    im.colorspace_settings.name = "Non-Color"
    baglar = []
    for i, m in enumerate(mats):
        if i in kalan or not any(p.material_index == i for p in me.polygons):
            continue
        t = tarif(m, spec)
        d, renk, metal, puruz, oc, nor = _agac(m, t, ao_uz, pah)
        out = d.nt.nodes.new("ShaderNodeOutputMaterial")
        em = d.nt.nodes.new("ShaderNodeEmission")
        maske = d("CombineColor", None, metal, oc, d.mat("SUBTRACT", 1.0, puruz))
        bs = d.nt.nodes.new("ShaderNodeBsdfDiffuse")
        d.nt.links.new(nor, bs.inputs["Normal"])
        t_ = d.nt.nodes.new("ShaderNodeTexImage")
        t_.image = im
        d.nt.nodes.active = t_
        baglar.append((d.nt, out, em, renk, maske, bs))
    # Silinmemiş ama yüzü kalmamış yuvalar da pişirmede görüntü düğümü ister.
    for i, m in enumerate(mats):
        if i not in kalan and not m.use_nodes:
            m.use_nodes = True
    sonuc = {}
    for gecis in ("renk", "maske", "normal"):
        if gecis != "renk" and ortak_var:
            continue
        for nt, out, em, renk, maske, bs in baglar:
            if gecis == "normal":
                nt.links.new(bs.outputs[0], out.inputs[0])
            else:
                nt.links.new(renk if gecis == "renk" else maske, em.inputs[0])
                nt.links.new(em.outputs[0], out.inputs[0])
        _aktif(o)
        bpy.ops.object.bake(type="NORMAL" if gecis == "normal" else "EMIT")
        dz = np.empty(boy * 2 * boy * 2 * 4, dtype=np.float32)
        im.pixels.foreach_get(dz)
        dz = dz.reshape(boy, 2, boy, 2, 4).mean(axis=(1, 3))
        sonuc[gecis] = dz
    r = sonuc["renk"]
    r[..., :3] = np.where(r[..., :3] <= 0.0031308, r[..., :3] * 12.92, 1.055 * np.clip(r[..., :3], 1e-6, 1) ** (1 / 2.4) - 0.055)
    r[..., 3] = 1
    _png(os.path.join(hedef, ad + ".png"), r)
    pay = ortak or ad
    if not ortak_var:
        k = sonuc["maske"]
        q = np.stack([k[..., 0], k[..., 1], np.zeros_like(k[..., 0]), k[..., 2]], axis=-1)
        # Maske ve normal yarı boy: göze çarpan renk, bellek yarıya iner.
        yari = lambda z: z.reshape(boy // 2, 2, boy // 2, 2, 4).mean(axis=(1, 3))
        _png(os.path.join(hedef, pay + "_M.png"), yari(q))
        n = yari(sonuc["normal"])
        v = n[..., :3] * 2 - 1
        v /= np.maximum(1e-6, np.linalg.norm(v, axis=-1, keepdims=True))
        n[..., :3], n[..., 3] = v * 0.5 + 0.5, 1
        _png(os.path.join(hedef, pay + "_N.png"), n)
    bpy.data.images.remove(im)
    # Tek yuva
    yeni = bpy.data.materials.get("Kit_B_" + ad) or bpy.data.materials.new("Kit_B_" + ad)
    me.materials.clear()
    me.materials.append(yeni)
    me.polygons.foreach_set("material_index", [0] * len(me.polygons))
    me.uv_layers.remove(me.uv_layers[_UV])
    if ek:
        # Kalan parçaların tek yuvası kendi malzemesi
        kul = sorted({p.material_index for p in ek.data.polygons})
        tut = [ek.data.materials[i] for i in kul]
        yer = {k: j for j, k in enumerate(kul)}
        idx = [yer[p.material_index] for p in ek.data.polygons]
        ek.data.materials.clear()
        for m in tut:
            ek.data.materials.append(m)
        ek.data.polygons.foreach_set("material_index", idx)
        ek.data.uv_layers[_UV].name = "UVMap"
        ek.hide_render = False
        _aktif(o, ek)
        bpy.ops.object.join()
    print("PISTI", ad, "atlas doluluk %.2f" % dolu)
    return {"ad": ad, "maske": pay, "boy": boy, "modeller": [ad]}


def listeye(kok, satir):
    """kit_bake.json: Unity kurulumunun okuduğu liste (ada göre sıralı). Yan yana çalışan üretimler birbirini ezmesin diye kilitli."""
    import time

    yol, kilit = os.path.join(kok, "kit_bake.json"), os.path.join(kok, "Textures", "Bake", ".kilit")
    for _ in range(300):
        try:
            os.close(os.open(kilit, os.O_CREAT | os.O_EXCL))
            break
        except FileExistsError:
            time.sleep(0.1)
    try:
        hepsi = {}
        if os.path.exists(yol):
            with open(yol, encoding="utf-8") as f:
                hepsi = {s["ad"]: s for s in json.load(f)["dokular"]}
        hepsi[satir["ad"]] = satir
        with open(yol, "w", encoding="utf-8", newline="\n") as f:
            json.dump({"dokular": [hepsi[k] for k in sorted(hepsi)]}, f, indent=1, ensure_ascii=False)
    finally:
        os.remove(kilit)
