# Mr Washee Washee - yaylı kapının çerçevesi ve kanadı (#199). Pişmiş ../Models/Ext_Door.fbx'i ikiye ayırır:
# aynı şekil (iç kol düzeltmesi hariç), aynı UV, aynı Kit_B_Ext_Door malzemesi. Kapı modeli değişince yeniden çalıştır.
#   blender -b --factory-startup -P kit_door.py [-- <çıktı klasörü>]
# Ext_DoorFrame: köken Ext_Door ile aynı (boşluğun yerdeki ortası, duvarın dış yüzü y=0).
# Ext_DoorLeaf: köken menteşe ekseninin yerdeki noktası; kapalı duruşta kanat +X'e uzanır.
import bpy, sys, os, math
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.normpath(os.path.join(HERE, "..", "Models"))
OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else MODELS

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, "Ext_Door.fbx"))
door = next(o for o in bpy.context.scene.objects if o.type == "MESH")
bpy.ops.object.select_all(action="DESELECT")
door.select_set(True)
bpy.context.view_layer.objects.active = door
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.mesh.separate(type="LOOSE")
frame, leaf = [], []
for o in list(bpy.context.selected_objects):
    ys = [v.co.y for v in o.data.vertices]
    # Çerçevenin dört parçası duvarın içinde (y ortası +0,1); kanat dışarıda.
    (frame if (min(ys) + max(ys)) / 2 > 0.05 else leaf).append(o)


def closed():
    """Kanadı kapalı duruşa getiren dönüşüm: en büyük parçanın (tabla) uzun ekseni +X, menteşe kenarı x=0, kalınlık ortası y=0."""
    panel = max(leaf, key=lambda o: o.dimensions.x * o.dimensions.y * o.dimensions.z)
    pts = [v.co.copy() for v in panel.data.vertices]
    mid = sum(pts, Vector()) / len(pts)
    xx = sum((p.x - mid.x) ** 2 for p in pts)
    yy = sum((p.y - mid.y) ** 2 for p in pts)
    xy = sum((p.x - mid.x) * (p.y - mid.y) for p in pts)
    a = 0.5 * math.atan2(2 * xy, xx - yy)
    if math.sin(a) > 0:  # kanat menteşeden dışarı (-Y) uzanır
        a += math.pi
    turn = Matrix.Rotation(-a, 4, "Z")
    flat = [turn @ p for p in pts]
    x0 = min(p.x for p in flat)
    y0 = (min(p.y for p in flat) + max(p.y for p in flat)) / 2
    print("DOOR aci", round(math.degrees(a), 1))
    return Matrix.Translation((-x0, -y0, 0)) @ turn


def save(objs, name, matrix):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.data.transform(matrix)
    o.name = o.data.name = name
    tri = o.modifiers.new("tri", "TRIANGULATE")
    tri.keep_custom_normals = True
    tri.min_vertices = 5
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP", embed_textures=False)
    vs = [v.co for v in o.data.vertices]
    print("DOOR", name, len(objs), [round(min(v[i] for v in vs), 3) for i in range(3)], [round(max(v[i] for v in vs), 3) for i in range(3)])


def fix_handle(matrix):
    """Ext_Door'da iç yüzün kolu serbest kenardan dışarı taşar (#213); dış yüzdeki gibi menteşeye bakacak biçimde aynalanır."""
    def span(o):
        xs = [(matrix @ v.co).x for v in o.data.vertices]
        return min(xs), max(xs)

    edge = span(max(leaf, key=lambda o: o.dimensions.x * o.dimensions.y * o.dimensions.z))[1]
    over = [o for o in leaf if span(o)[1] > edge + 0.005]
    if len(over) != 1:
        raise RuntimeError("Kenardan taşan tek kol bekleniyordu: %d" % len(over))
    lever = over[0]
    # Dış yüzdeki eşi aynı köşe sayısında; ikisinin ortası kolun mili.
    twin = next(o for o in leaf if o is not lever and len(o.data.vertices) == len(lever.data.vertices))
    axis = (span(lever)[1] + span(twin)[0]) / 2
    flip = Matrix.Translation((axis, 0, 0)) @ Matrix.Scale(-1, 4, (1, 0, 0)) @ Matrix.Translation((-axis, 0, 0))
    local = matrix.inverted() @ flip @ matrix
    me = lever.data
    normals = {(p.index, me.loops[i].vertex_index): local.to_3x3() @ me.corner_normals[i].vector for p in me.polygons for i in p.loop_indices}
    me.transform(local)
    me.flip_normals()
    me.normals_split_custom_set([normals[(p.index, me.loops[i].vertex_index)].normalized() for p in me.polygons for i in p.loop_indices])
    print("DOOR kol", [round(v, 3) for v in span(lever)], "kenar", round(edge, 3))


matrix = closed()
fix_handle(matrix)
save(frame, "Ext_DoorFrame", Matrix.Identity(4))
save(leaf, "Ext_DoorLeaf", matrix)
