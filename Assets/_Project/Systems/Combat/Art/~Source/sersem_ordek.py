"""Sersemleyenin başında dönen plastik ördek (#218): gizli zilin ördeği (Alarm_Duck), tablası ve çubuğu olmadan, sadeleştirilmiş.

Köken ördeğin gövdesinin ortası; gagası Unity'de +z. Malzemeler kitin kendi malzemeleri (Kit_Duck*).
Çalıştır (bpy ya da blender -b -P): python sersem_ordek.py
"""
import os

import bpy
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
KAYNAK = os.path.join(HERE, "..", "..", "..", "Venue", "Art", "Kit", "Models", "Alarm_Duck.fbx")
CIKTI = os.path.join(HERE, "..", "Dizzy_Duck.fbx")
ORAN = 0.4  # Küçük görünür: üçgenlerin bu kadarı kalır.

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=KAYNAK)
o = next(x for x in bpy.data.objects if x.type == "MESH")
bpy.context.view_layer.objects.active = o
o.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.mesh.separate(type="LOOSE")
kalan = []
for p in list(bpy.context.selected_objects):
    adlar = {p.data.materials[f.material_index].name for f in p.data.polygons}
    tabla = adlar & {"Kit_Brass", "Kit_Chrome"} or max(v.co.z for v in p.data.vertices) < 0.03  # tabla, vidalar, çubuk
    if tabla:
        bpy.data.objects.remove(p, do_unlink=True)
    else:
        kalan.append(p)

bpy.ops.object.select_all(action="DESELECT")
for p in kalan:
    p.select_set(True)
bpy.context.view_layer.objects.active = kalan[0]
bpy.ops.object.join()
o = bpy.context.view_layer.objects.active
bpy.ops.object.material_slot_remove_unused()
az = o.modifiers.new("az", "DECIMATE")
az.ratio = ORAN
bpy.ops.object.modifier_apply(modifier="az")
xs, ys, zs = zip(*[v.co for v in o.data.vertices])
o.data.transform(Matrix.Translation([-(min(a) + max(a)) / 2 for a in (xs, ys, zs)]))
o.name = o.data.name = "Dizzy_Duck"
o.modifiers.new("tri", "TRIANGULATE")
bpy.ops.export_scene.fbx(
    filepath=CIKTI, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z", axis_up="Y", bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type="FACE",
    add_leaf_bones=False, path_mode="STRIP", embed_textures=False)
print("ORDEK", len(o.data.vertices), [round(max(a) - min(a), 3) for a in (xs, ys, zs)], [m.name for m in o.data.materials])
