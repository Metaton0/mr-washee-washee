"""Çalışan makinenin içinde dönen çamaşırlar ve köpükler (#218): her parça ayrı nesne, kökeni ortasında.

Parçaların yerini ve dönüşünü oyunda LaundrySpin verir. Malzemeler kitin kendi malzemeleri (Kit_*).
Çalıştır (bpy ya da blender -b -P): python donen_camasir.py
"""
import math
import os

import bpy
from mathutils import Vector

CIKTI = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Laundry_Tumble.fbx")
HALKA, DILIM = 7, 28

bpy.ops.wm.read_factory_settings(use_empty=True)


def nesne(ad, malzeme, noktalar, yuzler, kalinlik=0.0):
    m = bpy.data.meshes.new(ad)
    m.from_pydata(noktalar, [], yuzler)
    m.materials.append(bpy.data.materials.get(malzeme) or bpy.data.materials.new(malzeme))
    m.polygons.foreach_set("use_smooth", [True] * len(m.polygons))
    o = bpy.data.objects.new(ad, m)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    if kalinlik:
        k = o.modifiers.new("kalinlik", "SOLIDIFY")
        k.thickness = kalinlik
        bpy.ops.object.modifier_apply(modifier="kalinlik")
    eksen = list(zip(*[v.co for v in m.vertices]))
    orta = Vector([(min(a) + max(a)) / 2 for a in eksen])
    for v in m.vertices:
        v.co -= orta
    m.uv_layers.new(name="UVMap")
    for d in m.loops:
        c = m.vertices[d.vertex_index].co
        m.uv_layers[0].data[d.index].uv = (c.x * 6, c.y * 6 + c.z * 6)
    return o


def bez(ad, malzeme, r, kat, derin, faz):
    """Ortasından tutulmuş bez: kenara doğru büyüyen kıvrımlar."""
    n, f = [Vector((0, 0, 0))], []
    for h in range(1, HALKA + 1):
        t = h / HALKA
        for d in range(DILIM):
            a = 2 * math.pi * d / DILIM
            dalga = math.sin(kat * a + faz) + 0.45 * math.sin((kat - 2) * a + 2.1 * faz)
            y = r * math.sin(t * 1.75) * (0.8 + 0.2 * dalga * t)
            n.append(Vector((y * math.cos(a), y * math.sin(a) * 0.8, -derin * t * t + 0.016 * dalga * t + 0.01 * math.sin(5 * t + faz))))
    for d in range(DILIM):
        e = (d + 1) % DILIM
        f.append((0, 1 + d, 1 + e))
        for h in range(HALKA - 1):
            i = 1 + h * DILIM
            f.append((i + d, i + DILIM + d, i + DILIM + e, i + e))
    return nesne(ad, malzeme, n, f, 0.004)


def corap(ad, malzeme):
    """Bilekten bükük, ağzı açık çorap."""
    yol = [(0, 0.062), (0, 0.045), (0, 0.02), (0.003, -0.005), (0.016, -0.024), (0.038, -0.03), (0.058, -0.03), (0.07, -0.029)]
    yari = [0.02, 0.0185, 0.0175, 0.019, 0.02, 0.0185, 0.0165, 0.006]
    n, f, k = [], [], 12
    for i, (x, z) in enumerate(yol):
        a, b = yol[max(0, i - 1)], yol[min(len(yol) - 1, i + 1)]
        ileri = Vector((b[0] - a[0], 0, b[1] - a[1])).normalized()
        yan = Vector((0, 1, 0)).cross(ileri)
        for j in range(k):
            w = 2 * math.pi * j / k
            n.append(Vector((x, 0, z)) + yan * math.cos(w) * yari[i] + Vector((0, 1, 0)) * math.sin(w) * yari[i])
    for i in range(len(yol) - 1):
        for j in range(k):
            f.append((i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j))
    f.append(tuple(range((len(yol) - 1) * k, len(yol) * k)))
    return nesne(ad, malzeme, n, f, 0.003)


def kopuk(ad, r):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r)
    g = bpy.context.active_object
    n, f = [v.co.copy() for v in g.data.vertices], [tuple(p.vertices) for p in g.data.polygons]
    bpy.data.objects.remove(g, do_unlink=True)
    return nesne(ad, "Kit_Foam", n, f)


bez("Cloth_1", "Kit_Coral", 0.056, 5, 0.04, 0.0)
bez("Cloth_2", "Kit_Sky", 0.06, 6, 0.045, 1.3)
bez("Cloth_3", "Kit_ClothWhite", 0.05, 4, 0.035, 2.2)
bez("Cloth_4", "Kit_Butter", 0.054, 5, 0.045, 3.4)
bez("Cloth_5", "Kit_ClothPink", 0.05, 7, 0.035, 4.1)
corap("Cloth_6", "Kit_PaintBlue")
for i in range(8):
    kopuk(f"Foam_{i + 1}", 0.011 + 0.0035 * (i % 3))

bpy.ops.object.select_all(action="SELECT")
for o in bpy.data.objects:
    bpy.context.view_layer.objects.active = o
    o.modifiers.new("tri", "TRIANGULATE")
bpy.ops.export_scene.fbx(
    filepath=CIKTI, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z", axis_up="Y", bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type="FACE",
    add_leaf_bones=False, path_mode="STRIP", embed_textures=False)
for o in bpy.data.objects:
    print("PARCA", o.name, len(o.data.vertices), round(max(v.co.length for v in o.data.vertices), 3))
