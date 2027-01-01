"""Makine tamirinde elde beliren İngiliz anahtarı (#218): ayarlı ağız, tırtıklı ayar vidası, sapında delik.

Çizgi film ölçüsünde, biraz iri. Köken ağzın ortası (vidanın yeri); sap Unity'de +y, vidanın ekseni z.
Malzemeler kitin kendi malzemeleri. Çalıştır (bpy ya da blender -b -P): python ingiliz_anahtari.py
"""
import math
import os

import bpy
import bmesh

HERE = os.path.dirname(os.path.abspath(__file__))
CIKTI = os.path.join(HERE, "..", "Tool_Wrench.fbx")
BOY = 0.30  # Ağzın ortasından sapın ucuna (m).

bpy.ops.wm.read_factory_settings(use_empty=True)
celik, kirmizi, lastik = (bpy.data.materials.new(n) for n in ("Kit_Steel", "Kit_BarRed", "Kit_Rubber"))
parca = []


def levha(ad, nokta, kalin, mat, pah):
    """xz düzleminde kapalı çizgi, y boyunca kalın."""
    bm = bmesh.new()
    alt = [bm.verts.new((x, -kalin / 2, z)) for x, z in nokta]
    ust = [bm.verts.new((x, kalin / 2, z)) for x, z in nokta]
    bm.faces.new(alt)
    bm.faces.new(ust[::-1])
    for i in range(len(nokta)):
        j = (i + 1) % len(nokta)
        bm.faces.new((alt[j], alt[i], ust[i], ust[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(ad)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(ad, me)
    bpy.context.scene.collection.objects.link(o)
    me.materials.append(mat)
    b = o.modifiers.new("pah", "BEVEL")
    b.width, b.segments, b.limit_method = pah, 2, "ANGLE"
    parca.append(o)
    return o


def yay(mx, mz, r, a0, a1, n):
    return [(mx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), mz + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


# Sabit çene ve boyun: ağız yukarı (−z) açık, sap +z.
levha("sabit", [(-0.050, -0.040), (-0.021, -0.046), (-0.021, 0.018), (0.034, 0.018), (0.040, 0.034), (0.022, 0.062),
                (-0.022, 0.066), (-0.046, 0.030)], 0.026, celik, 0.004)
# Oynak çene.
levha("oynak", [(0.021, -0.040), (0.046, -0.030), (0.046, 0.016), (0.021, 0.016)], 0.022, celik, 0.004)
# Sap: ortası kırmızı kauçuk tutamak, ucu yuvarlak.
levha("sap", [(-0.015, 0.055), (0.015, 0.055), (0.017, 0.120), (-0.017, 0.120)], 0.018, celik, 0.003)
levha("tutamak", [(-0.019, 0.115), (0.019, 0.115), (0.023, 0.200)] + yay(0, BOY - 0.026, 0.026, 0, 180, 10) + [(-0.023, 0.200)],
      0.026, kirmizi, 0.006)
# Ayar vidası (tırtıklı).
bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.0115, depth=0.024, location=(0.008, 0, 0.032), rotation=(0, math.pi / 2, 0))
vida = bpy.context.object
vida.data.materials.append(lastik)
parca.append(vida)

for o in parca:
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.select_all(action="SELECT")
bpy.context.view_layer.objects.active = parca[0]
bpy.ops.object.join()
o = bpy.context.view_layer.objects.active
o.name = o.data.name = "Tool_Wrench"
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.cube_project(cube_size=1.0)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.convert(target="MESH")
o.modifiers.new("tri", "TRIANGULATE")
bpy.ops.export_scene.fbx(
    filepath=CIKTI, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z", axis_up="Y", bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type="FACE",
    add_leaf_bones=False, path_mode="STRIP", embed_textures=False)
xs, ys, zs = zip(*[v.co for v in o.data.vertices])
print("ANAHTAR", len(o.data.polygons), [round(min(a), 3) for a in (xs, ys, zs)], [round(max(a), 3) for a in (xs, ys, zs)])
