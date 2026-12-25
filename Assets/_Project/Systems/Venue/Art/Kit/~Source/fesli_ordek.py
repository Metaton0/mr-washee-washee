# Fesli ördek portresi (#194, grup 32): blender -b --factory-startup -P fesli_ordek.py -> resim/fesli_ordek.png
import bpy, math, os, random, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
S = bpy.context.scene
R = math.radians


def mal(ad, renk, puruz=0.7, metal=0.0, renk2=None, olcek=6.0, kabart=0.15, sheen=0.0):
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Roughness"].default_value, b.inputs["Metallic"].default_value = puruz, metal
    if "Sheen Weight" in b.inputs:
        b.inputs["Sheen Weight"].default_value = sheen
    g = nt.nodes.new("ShaderNodeTexNoise")
    g.inputs["Scale"].default_value, g.inputs["Detail"].default_value = olcek, 6
    k = nt.nodes.new("ShaderNodeValToRGB")
    k.color_ramp.elements[0].position, k.color_ramp.elements[1].position = 0.35, 0.68
    k.color_ramp.elements[0].color, k.color_ramp.elements[1].color = (*(renk2 or [c * 0.72 for c in renk]), 1), (*renk, 1)
    c = nt.nodes.new("ShaderNodeTexCoord")
    nt.links.new(c.outputs["Object"], g.inputs["Vector"])
    nt.links.new(g.outputs["Fac"], k.inputs["Fac"])
    nt.links.new(k.outputs["Color"], b.inputs["Base Color"])
    bu = nt.nodes.new("ShaderNodeBump")
    bu.inputs["Strength"].default_value = kabart
    nt.links.new(g.outputs["Fac"], bu.inputs["Height"])
    nt.links.new(bu.outputs["Normal"], b.inputs["Normal"])
    return m


def rgb(r, g, b):
    return tuple(((c / 255) / 12.92 if c / 255 <= 0.04045 else ((c / 255 + 0.055) / 1.055) ** 2.4) for c in (r, g, b))


SARI = mal("sari", rgb(240, 184, 52), 0.62, 0, rgb(214, 146, 30), 5, 0.25)
TURUNCU = mal("turuncu", rgb(226, 120, 40), 0.45, 0, rgb(198, 84, 24), 4, 0.12)
FES = mal("fes", rgb(150, 26, 36), 0.95, 0, rgb(112, 12, 22), 14, 0.2, 0.15)
KAFTAN = mal("kaftan", rgb(104, 18, 32), 0.95, 0, rgb(66, 6, 18), 7, 0.25, 0.2)
YAKA = mal("yaka", rgb(66, 14, 24), 0.9, 0, rgb(46, 6, 14), 9, 0.2, 0.1)
GOMLEK = mal("gomlek", rgb(232, 218, 188), 0.8, 0, rgb(198, 178, 140), 8, 0.2)
ALTIN = mal("altin", rgb(214, 160, 66), 0.35, 0.9, rgb(168, 112, 36), 10, 0.1)
SIYAH = mal("siyah", rgb(26, 24, 26), 0.55, 0, rgb(12, 12, 14), 20, 0.2)
BEYAZ = mal("beyaz", rgb(236, 228, 208), 0.25, 0, rgb(220, 210, 186), 3, 0.0)
IRIS = mal("iris", rgb(30, 22, 20), 0.10, 0, rgb(18, 12, 12), 3, 0.0)
kok = bpy.data.objects.new("kok", None)
S.collection.objects.link(kok)


def ekle(me, m, ad="o", yumusak=True):
    o = bpy.data.objects.new(ad, me)
    S.collection.objects.link(o)
    me.materials.append(m)
    if yumusak:
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    o.parent = kok
    return o


def kure(loc, r, m=None, rot=(0, 0, 0), n=48):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=n, ring_count=n // 2, radius=1)
    o = bpy.context.active_object
    r = r if isinstance(r, tuple) else (r, r, r)
    o.data.transform(Matrix.LocRotScale(Vector(loc), Matrix.Rotation(R(rot[2]), 3, "Z") @ Matrix.Rotation(R(rot[1]), 3, "Y") @ Matrix.Rotation(R(rot[0]), 3, "X"), Vector(r)))
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    if m:
        o.data.materials.append(m)
    o.parent = kok
    return o


def boru(pts, r, m, kapali=False, res=8):
    cu = bpy.data.curves.new("c", "CURVE")
    cu.dimensions, cu.bevel_depth, cu.bevel_resolution, cu.resolution_u = "3D", 1.0, 4, res
    sp = cu.splines.new("BEZIER")
    sp.bezier_points.add(len(pts) - 1)
    for i, (b, q) in enumerate(zip(sp.bezier_points, pts)):
        b.co, b.handle_left_type, b.handle_right_type = q, "AUTO", "AUTO"
        b.radius = r[i] if isinstance(r, (list, tuple)) else r
    sp.use_cyclic_u = kapali
    cu.use_fill_caps = True
    o = bpy.data.objects.new("boru", cu)
    S.collection.objects.link(o)
    cu.materials.append(m)
    o.parent = kok
    return o


def loft(halkalar, m, kapak=True):
    vs, fs, n = [], [], len(halkalar[0])
    for h in halkalar:
        vs += [tuple(q) for q in h]
    for i in range(len(halkalar) - 1):
        for j in range(n):
            fs.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
    if kapak:
        fs += [tuple(range(n - 1, -1, -1)), tuple(range((len(halkalar) - 1) * n, len(halkalar) * n))]
    me = bpy.data.meshes.new("loft")
    me.from_pydata(vs, [], fs)
    me.validate()
    return ekle(me, m)


def birles(obs, vox, m, it=10):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    o = obs[0]
    md = o.modifiers.new("r", "REMESH")
    md.mode, md.voxel_size, md.use_smooth_shade = "VOXEL", vox, True
    s = o.modifiers.new("s", "SMOOTH")
    s.iterations, s.factor = it, 0.6
    o.data.materials.clear()
    o.data.materials.append(m)
    return o


# Baş: geniş yanak, kalın boyun
birles([kure((0, 0.02, 0.02), (0.90, 0.88, 0.88)), kure((0, -0.08, -0.26), (1.04, 0.90, 0.60)), kure((0, 0.10, -0.80), (0.78, 0.72, 0.52)),
        kure((0, -0.78, 0.16), (0.24, 0.16, 0.20))], 0.035, SARI, 8)
# Gözler
for s in (-1, 1):
    kure((s * 0.385, -0.725, 0.175), (0.200, 0.150, 0.175), BEYAZ)
    kure((s * 0.350, -0.845, 0.170), (0.112, 0.060, 0.118), IRIS)
    kure((s * 0.350 - 0.045, -0.905, 0.215), (0.022, 0.012, 0.022), BEYAZ)
    # Üst kapak
    boru([(s * 0.175, -0.860, 0.185), (s * 0.30, -0.915, 0.262), (s * 0.46, -0.860, 0.330), (s * 0.585, -0.720, 0.350)], [0.060, 0.105, 0.110, 0.060], SARI)
    boru([(s * 0.215, -0.850, 0.080), (s * 0.36, -0.885, 0.018), (s * 0.52, -0.800, 0.050)], [0.018, 0.034, 0.018], SARI)


def gaga(alt):
    h = []
    for i in range(19):
        t = i / 18
        y = -0.72 - 0.92 * t
        w = (0.30 + 0.34 * math.sin(math.pi * min(1, t * 0.86 + 0.06)) ** 0.8) * (1 if t < 0.8 else max(0.03, 1 - ((t - 0.8) / 0.2) ** 2.2 * 0.95))
        kal = (0.21 * (1 - t) + 0.085) * (1 if t < 0.86 else max(0.06, 1 - ((t - 0.86) / 0.14) ** 2 * 0.9))
        z = -0.13 - 0.17 * math.sin(math.pi * min(1, t * 0.75)) + 0.14 * t ** 2
        q = []
        for j in range(40):
            a = 2 * math.pi * j / 40
            x, zz = w * math.cos(a), kal * math.sin(a)
            # Kenarlar aşağı sarkar: somurtkan ağız
            sark = -0.20 * (abs(x) / max(0.05, w)) ** 2.2 * (1 - t) ** 0.8
            if alt:
                q.append((x * 0.80, y + 0.09, z - 0.135 + min(0.02, zz * 0.75) + sark * 0.95))
            else:
                q.append((x, y, z + (zz if zz > 0 else zz * 0.42) + sark))
        h.append(q)
    loft(h, TURUNCU)


gaga(True)
gaga(False)
for s in (-1, 1):
    kure((s * 0.10, -1.02, 0.005), (0.030, 0.060, 0.022), mal("delik", rgb(150, 62, 18), 0.6), rot=(16, 0, s * 12))
# Fes
f = []
eg = Matrix.Translation((0.02, 0.10, 0.56)) @ Matrix.Rotation(R(-7), 4, "X") @ Matrix.Rotation(R(6), 4, "Y")
for r_, z in ((0.74, -0.06), (0.80, -0.04), (0.815, 0.0), (0.80, 0.05), (0.755, 0.40), (0.705, 0.78), (0.685, 0.84), (0.64, 0.875), (0.40, 0.89), (0.05, 0.895)):
    f.append([eg @ Vector((r_ * math.cos(2 * math.pi * k / 72), r_ * math.sin(2 * math.pi * k / 72), z)) for k in range(72)])
loft(f, FES)
tp = eg @ Vector((0, 0, 0.90))
kure(tp, (0.05, 0.05, 0.035), SIYAH)
A = [tp + Vector((0, 0, 0.02)), eg @ Vector((0.36, -0.14, 0.93)), eg @ Vector((0.66, -0.30, 0.86)), eg @ Vector((0.80, -0.40, 0.60)), eg @ Vector((0.88, -0.46, 0.34))]
boru(A, 0.026, SIYAH)
u = A[-1]
kure(u + Vector((0, 0, -0.05)), (0.085, 0.085, 0.09), ALTIN)
kure(u + Vector((0, 0, -0.14)), (0.060, 0.060, 0.045), ALTIN)
random.seed(3)
for k in range(46):
    a, r_ = random.uniform(0, 6.28), random.uniform(0.3, 1) ** 0.5
    b = Vector((math.cos(a), math.sin(a), 0))
    boru([u + b * 0.045 * r_ + Vector((0, 0, -0.16)), u + b * 0.095 * r_ + Vector((0, 0, -0.38)), u + b * 0.115 * r_ + Vector((random.uniform(-0.01, 0.01), 0, -0.80 - random.uniform(0, 0.05)))], [0.018, 0.022, 0.016], SIYAH, res=4)
# Gövde: omuzlar, gömlek, yaka
bas = kok
kok = bpy.data.objects.new("govde", None)
S.collection.objects.link(kok)
govde = birles([kure((0, 0.30, -2.55), (1.72, 0.92, 1.18)), kure((-1.12, 0.32, -2.45), (0.72, 0.68, 0.92)), kure((1.12, 0.32, -2.45), (0.72, 0.68, 0.92)), kure((0, 0.20, -1.72), (0.98, 0.72, 0.42))], 0.05, KAFTAN, 14)
birles([kure((0, 0.10, -1.62), (0.76, 0.76, 0.42)), kure((0, -0.05, -2.45), (0.80, 0.74, 1.10))], 0.04, GOMLEK, 6)
for s in (-1, 1):
    # Gömlek yakası
    me = bpy.data.meshes.new("y")
    me.from_pydata([(s * 0.03, -0.74, -1.62), (s * 0.50, -0.58, -1.38), (s * 0.60, -0.56, -1.62), (s * 0.24, -0.86, -1.94)], [], [(0, 1, 2, 3)])
    o = ekle(me, GOMLEK)
    o.modifiers.new("k", "SOLIDIFY").thickness = 0.05
    b = o.modifiers.new("b", "BEVEL")
    b.width, b.segments = 0.02, 3
    # Şal yaka: gövdeyi izleyen kalın bant, üstünde altın sırma
    ana = [Vector(q) for q in ((s * 0.72, 0.42, -1.18), (s * 0.80, 0.02, -1.24), (s * 0.70, -0.42, -1.50), (s * 0.50, -0.68, -1.92), (s * 0.30, -0.78, -2.45), (s * 0.12, -0.80, -3.10))]
    boru([q + Vector((0, 0.06, 0)) for q in ana], [0.13, 0.15, 0.20, 0.235, 0.24, 0.24], YAKA)
    cu = [ana[i].lerp(ana[i + 1], t / 8) for i in range(1, 5) for t in range(8)]
    for q in (-1, 1):
        boru([c + Vector((s * q * 0.155, -0.155 if q < 0 else -0.10, 0)) for c in cu[::4]], 0.016, ALTIN)
    for i in range(2, len(cu) - 1, 2):
        c, y = cu[i] + Vector((0, -0.215, 0.03)), (cu[i + 1] - cu[i - 1]).normalized()
        yn = 1 if i % 4 else -1
        d = Vector((y.z, 0, -y.x)) * yn
        boru([c, c + y * 0.05 + d * 0.06, c + y * 0.02 + d * 0.125, c - y * 0.04 + d * 0.095], [0.012, 0.018, 0.018, 0.024], ALTIN, res=5)
        kure(c + y * 0.10 + d * 0.035, (0.050, 0.018, 0.024), ALTIN, rot=(0, math.degrees(math.atan2(-y.z, y.x)) + yn * 40, 0), n=16)
    boru([c + Vector((0, -0.21, 0.03)) for c in cu[::2]], 0.012, ALTIN)
for z, y in ((-1.98, -0.80), (-2.32, -0.83), (-2.66, -0.84)):
    kure((0, y, z), (0.060, 0.035, 0.060), ALTIN)
bas.rotation_euler.z = R(-34)
kok.rotation_euler.z, kok.location.z = R(-34), 0.52
# Zemin: koyu, fırça izli
bpy.ops.mesh.primitive_plane_add(size=16, location=(0, 3.0, 0), rotation=(R(90), 0, 0))
z = bpy.context.active_object
z.data.materials.append(mal("zemin", rgb(66, 58, 40), 0.95, 0, rgb(30, 25, 19), 1.3, 0.8))


def isik(loc, g, boy, renk):
    d = bpy.data.lights.new("i", "AREA")
    d.energy, d.size, d.color = g, boy, renk
    o = bpy.data.objects.new("i", d)
    S.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = (Vector((0, 0, -0.5)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()


isik((-4.2, -5.0, 4.0), 620, 2.2, (1.0, 0.90, 0.72))
isik((4.5, -3.0, 0.5), 70, 3.0, (0.75, 0.82, 1.0))
isik((3.0, 1.8, 3.2), 200, 1.5, (1.0, 0.82, 0.55))
S.world = bpy.data.worlds.new("w")
S.world.use_nodes = True
S.world.node_tree.nodes["Background"].inputs[0].default_value = (0.10, 0.09, 0.07, 1)
cam = bpy.data.cameras.new("k")
cam.lens = 90
ko = bpy.data.objects.new("k", cam)
S.collection.objects.link(ko)
ko.location = (0.16, -16.0, 0.40)
ko.rotation_euler = (Vector((0.16, 0, -0.10)) - ko.location).to_track_quat("-Z", "Y").to_euler()
S.camera = ko
S.render.engine = "CYCLES"
try:
    c = bpy.context.preferences.addons["cycles"].preferences
    c.compute_device_type = "OPTIX"
    c.get_devices()
    for d in c.devices:
        d.use = True
    S.cycles.device = "GPU"
except Exception as e:
    print("GPU yok", e)
S.cycles.samples, S.cycles.use_denoising = 96, True
S.render.resolution_x, S.render.resolution_y = 1100, 770
S.view_settings.view_transform = "Standard"
S.render.filepath = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.join(HERE, "resim", "fesli_ordek_ham.png")
bpy.ops.render.render(write_still=True)
print("RESIM fesli_ordek")
