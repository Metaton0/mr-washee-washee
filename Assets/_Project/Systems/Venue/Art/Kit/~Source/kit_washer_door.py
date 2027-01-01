# Mr Washee Washee - çamaşır makinesinin açılan kapağı (docs/04 "Para çuvalı"). Pişmiş ../Models/Washer_<Ad>.fbx'i ikiye ayırır:
# aynı şekil, aynı UV, aynı malzeme. Asıl model değişmez; makine modeli değişince yeniden çalıştır.
#   python kit_washer_door.py   (bpy)   ya da   blender -b --factory-startup -P kit_washer_door.py
# Washer_<Ad>_Body: kapaksız gövde. Washer_<Ad>_Door: kapak halkası, cam, kulp, camın üstündeki bant ve kâğıt.
# İkisinin de kökeni asıl modelle aynıdır. Menteşenin yeri ekrana yazılır (Unity ekseni), LaunderingConfig'e girer.
import bpy, os

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.normpath(os.path.join(HERE, "..", "Models"))
NAMES = ("Old", "Plain", "Mint", "Sky", "Butter", "Pink")
CENTER_Z = 0.428   # camın ortası
REACH = 0.25       # kapak halkasının dışı (kulp dahil)
FRONT = -0.327     # bundan önde başlayan parça kapaktadır; conta ve ön yüz gövdede kalır


def bounds(o):
    v = [o.matrix_world @ x.co for x in o.data.vertices]
    return [(min(c[i] for c in v), max(c[i] for c in v)) for i in range(3)]


def is_door(b):
    (x0, x1), (y0, _), (z0, z1) = b
    return y0 < FRONT and max(abs(x0), abs(x1)) < REACH and z0 > CENTER_Z - REACH - 0.01 and z1 < CENTER_Z + REACH


def save(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = o.data.name = name
    used = {p.material_index for p in o.data.polygons}
    for i in reversed(range(len(o.data.materials))):
        if i not in used:
            o.data.materials.pop(index=i)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(MODELS, name + ".fbx"), use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    return len(o.data.polygons)


for n in NAMES:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, f"Washer_{n}.fbx"))
    washer = bpy.context.scene.objects[0]
    bpy.context.view_layer.objects.active = washer
    washer.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    total = len(washer.data.polygons)
    bpy.ops.mesh.separate(type="LOOSE")
    parts = [(o, bounds(o)) for o in bpy.context.scene.objects]
    door = [(o, b) for o, b in parts if is_door(b)]
    body = [o for o, b in parts if not is_door(b)]
    # Menteşe mili: gövdeyle kapak arasındaki üç küçük silindir (gövdede kalır).
    pins = [b for o, b in parts if b[0][0] > 0.2 and b[0][1] < 0.26 and b[1][0] < -0.31 and b[1][1] < -0.3 and 0.03 < b[2][1] - b[2][0] < 0.045]
    hx = sum(b[0][0] + b[0][1] for b in pins) / (2 * len(pins))
    hy = sum(b[1][0] + b[1][1] for b in pins) / (2 * len(pins))
    d, g = len(door), save([o for o, _ in door], f"Washer_{n}_Door")
    k = save(body, f"Washer_{n}_Body")
    assert g + k == total, (n, g, k, total)
    print(f"KAPAK {n}: {d} parça, {g} yüz; gövde {k} yüz; mil {len(pins)}; menteşe (Unity) ({-hx:.3f}, {CENTER_Z}, {-hy:.3f})", flush=True)
