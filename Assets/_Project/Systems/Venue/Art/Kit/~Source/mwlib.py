# Mr Washee Washee - Cozy eşya seti için Blender yardımcıları (#145).
# Blender 5.x, arka planda çalışır: blender -b -P kit_build.py
# Malzemeler Blender'da düz renktir; doku türü (kind) ve renkleri kit_materials.json'a yazılır, Unity kurulumu
# (CozyKitSetup) malzemeleri bu dosyadan üretir.
import bpy, bmesh, math, json
from mathutils import Vector, Matrix

MATS = {}
SPEC = {}


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for me in list(bpy.data.meshes):
        bpy.data.meshes.remove(me)
    for cu in list(bpy.data.curves):
        bpy.data.curves.remove(cu)


def mat(
    name,
    color,
    rough=0.5,
    metal=0.0,
    noise=0.0,
    grime=0.0,
    kind="flat",
    scale=1.0,
    color2=None,
):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (color[0], color[1], color[2], 1)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    m.diffuse_color = (color[0], color[1], color[2], 1)
    MATS[name] = m
    SPEC[name] = {
        "name": name,
        "color": list(color),
        "color2": list(color2) if color2 else list(color),
        "smoothness": round(1.0 - rough, 3),
        "metallic": metal,
        "kind": kind,
        "scale": scale,
        "noise": noise,
        "emission": 0.0,
    }
    return m


def emit(name, color, strength):
    m = mat(name, color, rough=0.5)
    SPEC[name]["kind"] = "emit"
    SPEC[name]["emission"] = strength
    return m


# Bevel verilmeyen parçalara da ince bir pah: keskin bilgisayar kenarı yerine ışığı yakalayan yumuşak kenar.
AUTO_BEVEL = 0.006
AUTO_BEVEL_RATIO = 0.2


def _auto_bevel(dims):
    smallest = min(dims)
    if smallest < 0.01:
        return 0.0
    return min(AUTO_BEVEL, smallest * AUTO_BEVEL_RATIO)


def _finish(o, m, bevel=0.0, segs=3, harden=True):
    if m is not None:
        o.data.materials.append(m)
    if bevel:
        b = o.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = segs
        b.limit_method = "ANGLE"
        if harden:
            b.harden_normals = True
            try:
                bpy.ops.object.shade_smooth_by_angle(angle=math.radians(30))
            except Exception:
                bpy.ops.object.shade_smooth()
    return o


def box(name, loc, size, m, bevel=0.0, rot=(0, 0, 0), segs=3):
    bpy.ops.mesh.primitive_cube_add(
        size=1, location=loc, rotation=[math.radians(a) for a in rot]
    )
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if not bevel:
        bevel, segs = _auto_bevel(size), 2
    return _finish(o, m, bevel, segs)


def cyl(name, loc, r, depth, m, rot=(0, 0, 0), verts=24, bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts,
        radius=r,
        depth=depth,
        location=loc,
        rotation=[math.radians(a) for a in rot],
    )
    o = bpy.context.active_object
    o.name = name
    if verts >= 16:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(40))
    if not bevel:
        bevel = _auto_bevel((r * 2, r * 2, depth)) * 0.6
    return _finish(o, m, bevel, 2, harden=False)


def torus(name, loc, R, r, m, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=R,
        minor_radius=r,
        major_segments=32,
        minor_segments=10,
        location=loc,
        rotation=[math.radians(a) for a in rot],
    )
    o = bpy.context.active_object
    o.name = name
    bpy.ops.object.shade_smooth()
    return _finish(o, m)


def sphere(name, loc, scale, m, segs=20):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segs, ring_count=max(8, segs // 2), radius=0.5, location=loc
    )
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bpy.ops.object.shade_smooth()
    return _finish(o, m)


def cone(name, loc, r, depth, m, rot=(0, 0, 0), verts=8):
    bpy.ops.mesh.primitive_cone_add(
        vertices=verts,
        radius1=r,
        depth=depth,
        location=loc,
        rotation=[math.radians(a) for a in rot],
    )
    o = bpy.context.active_object
    o.name = name
    return _finish(o, m)


def apply_mods(o):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    for md in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=md.name)


def join(name, objs):
    objs = [o for o in objs if o is not None]
    for o in objs:
        if o.modifiers:
            apply_mods(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    return o


def uv_meters(o):
    """1 UV birimi = 1 metre (küp izdüşümü); Unity'deki döşenen dokular bu ölçüyle eşleşir."""
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.cube_project(cube_size=2.0, correct_aspect=False, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")


def export_fbx(o, path):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        path_mode="STRIP",
        embed_textures=False,
    )


def write_spec(path):
    used = {}
    for m in bpy.data.materials:
        if m.users and m.name in SPEC:
            used[m.name] = SPEC[m.name]
    with open(path, "w", encoding="utf-8") as f:
        json.dump(
            {"materials": sorted(used.values(), key=lambda s: s["name"])}, f, indent=2
        )
