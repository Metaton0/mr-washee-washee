# Gerçekçi prop yardımcıları: kumaş simülasyonu, ızgaralı sepet, tel araba, kabuk sandalye.
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix

mw = sys.modules["mw"]


def active(o):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o


def apply_all(o):
    active(o)
    for md in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=md.name)


def add_collider(o):
    if not any(m.type == "COLLISION" for m in o.modifiers):
        o.modifiers.new("Collision", "COLLISION")
    o.collision.thickness_outer = 0.006
    o.collision.cloth_friction = 8.0
    o.collision.damping = 0.6


def remove_colliders():
    for o in bpy.data.objects:
        if o.type == "MESH":
            for m in list(o.modifiers):
                if m.type == "COLLISION":
                    o.modifiers.remove(m)


def _mesh_obj(name, bm, m):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    if m is not None:
        o.data.materials.append(m)
    return o


def lattice_walls(name, loc, size, m, cuts=6, wire=0.01, rot_z=0.0):
    """Open box walls turned into a lattice (square slots) with a wireframe modifier."""
    sx, sy, sz = size
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    bm.normal_update()
    caps = [f for f in bm.faces if abs(f.normal.z) > 0.9]
    bmesh.ops.delete(bm, geom=caps, context="FACES_ONLY")
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    o = _mesh_obj(name, bm, m)
    o.location = loc
    o.rotation_euler = (0, 0, math.radians(rot_z))
    w = o.modifiers.new("Wire", "WIREFRAME")
    w.thickness = wire
    w.use_even_offset = True
    w.use_relative_offset = False
    w.use_replace = True
    return o


def basket(name, loc, size, m, rot_z=0.0, cuts=6):
    """Plastic laundry basket: solid bottom band, lattice walls, thick rim with handle slots."""
    sx, sy, sz = size
    x, y, z = loc
    parts = []
    band = 0.06
    parts.append(
        mw.box(name + "_bottom", (x, y, z + band / 2), (sx, sy, band), m, bevel=0.02)
    )
    parts.append(
        lattice_walls(
            name + "_walls",
            (x, y, z + band + (sz - band - 0.04) / 2),
            (sx, sy, sz - band - 0.04),
            m,
            cuts=cuts,
            wire=0.012,
        )
    )
    rim_z = z + sz - 0.02
    t = 0.03
    parts.append(
        mw.box(
            name + "_rim1", (x, y - sy / 2, rim_z), (sx + t, t, 0.05), m, bevel=0.012
        )
    )
    parts.append(
        mw.box(
            name + "_rim2", (x, y + sy / 2, rim_z), (sx + t, t, 0.05), m, bevel=0.012
        )
    )
    parts.append(
        mw.box(
            name + "_rim3", (x - sx / 2, y, rim_z), (t, sy + t, 0.05), m, bevel=0.012
        )
    )
    parts.append(
        mw.box(
            name + "_rim4", (x + sx / 2, y, rim_z), (t, sy + t, 0.05), m, bevel=0.012
        )
    )
    # handle grips (raised loops on the short sides)
    for s in (-1, 1):
        parts.append(
            mw.torus(
                name + "_handle",
                (x + s * (sx / 2 + 0.005), y, rim_z + 0.035),
                0.07,
                0.012,
                m,
                rot=(90, 0, 90),
            )
        )
    for o in parts:
        apply_all(o)
    o = mw.join(name, parts)
    if rot_z:
        pivot = Vector((x, y, z))
        o.data.transform(Matrix.Translation(-pivot))
        o.data.transform(Matrix.Rotation(math.radians(rot_z), 4, "Z"))
        o.data.transform(Matrix.Translation(pivot))
    return o


def wire_cart(name, loc, chrome, rubber):
    """Laundromat cart: chrome wire basket on a tube frame with casters."""
    x, y, z0 = loc
    sx, sy, sz = 0.62, 0.44, 0.36
    top = 0.92
    parts = []
    parts.append(
        lattice_walls(
            name + "_walls",
            (x, y, top - sz / 2),
            (sx, sy, sz),
            chrome,
            cuts=9,
            wire=0.005,
        )
    )
    # wire floor of the basket
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=10, y_segments=8, size=0.5)
    bmesh.ops.scale(bm, vec=(sx, sy, 1), verts=bm.verts)
    fl = _mesh_obj(name + "_floor", bm, chrome)
    fl.location = (x, y, top - sz)
    w = fl.modifiers.new("Wire", "WIREFRAME")
    w.thickness = 0.005
    w.use_relative_offset = False
    parts.append(fl)
    # rim tube
    for dy in (-sy / 2, sy / 2):
        parts.append(
            mw.cyl(
                name + "_rim",
                (x, y + dy, top),
                0.011,
                sx,
                chrome,
                rot=(0, 90, 0),
                verts=10,
                bevel=0,
            )
        )
    for dx in (-sx / 2, sx / 2):
        parts.append(
            mw.cyl(
                name + "_rim",
                (x + dx, y, top),
                0.011,
                sy,
                chrome,
                rot=(90, 0, 0),
                verts=10,
                bevel=0,
            )
        )
    # legs, cross bars, casters
    for dx in (-sx / 2 + 0.02, sx / 2 - 0.02):
        for dy in (-sy / 2 + 0.02, sy / 2 - 0.02):
            parts.append(
                mw.cyl(
                    name + "_leg",
                    (x + dx, y + dy, (top + 0.1) / 2),
                    0.013,
                    top - 0.1,
                    chrome,
                    verts=10,
                    bevel=0,
                )
            )
            parts.append(
                mw.cyl(
                    name + "_fork",
                    (x + dx, y + dy, 0.09),
                    0.02,
                    0.03,
                    chrome,
                    verts=10,
                    bevel=0,
                )
            )
            parts.append(
                mw.cyl(
                    name + "_wheel",
                    (x + dx, y + dy, 0.045),
                    0.045,
                    0.025,
                    rubber,
                    rot=(90, 0, 0),
                    verts=16,
                    bevel=0.004,
                )
            )
    for dy in (-sy / 2 + 0.02, sy / 2 - 0.02):
        parts.append(
            mw.cyl(
                name + "_bar",
                (x, y + dy, 0.2),
                0.009,
                sx - 0.04,
                chrome,
                rot=(0, 90, 0),
                verts=8,
                bevel=0,
            )
        )
    # push handle
    parts.append(
        mw.cyl(
            name + "_hpost",
            (x - sx / 2 - 0.03, y - 0.18, top + 0.2),
            0.011,
            0.4,
            chrome,
            verts=8,
            bevel=0,
        )
    )
    parts.append(
        mw.cyl(
            name + "_hpost",
            (x - sx / 2 - 0.03, y + 0.18, top + 0.2),
            0.011,
            0.4,
            chrome,
            verts=8,
            bevel=0,
        )
    )
    parts.append(
        mw.cyl(
            name + "_hbar",
            (x - sx / 2 - 0.03, y, top + 0.4),
            0.016,
            0.4,
            rubber,
            rot=(90, 0, 0),
            verts=10,
            bevel=0,
        )
    )
    for o in parts:
        apply_all(o)
    return mw.join(name, parts), top - sz


def cloth(
    name,
    center,
    size,
    m,
    colliders,
    frames=50,
    res=26,
    height=0.3,
    rot=(0, 0, 0),
    pins=None,
    stiffness=4.0,
    bend=0.05,
    jitter=0.015,
    seed=0,
):
    """Drop (or hang, with pins) a cloth sheet onto colliders and freeze the settled shape."""
    rnd = random.Random(seed)
    sc = bpy.context.scene
    cx, cy, cz = center
    ny = max(4, int(res * size[1] / size[0]))
    bpy.ops.mesh.primitive_grid_add(
        x_subdivisions=res,
        y_subdivisions=ny,
        size=1,
        location=(cx, cy, cz + height),
        rotation=[math.radians(a) for a in rot],
    )
    o = bpy.context.active_object
    o.name = name
    o.scale = (size[0], size[1], 1)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for v in o.data.vertices:
        v.co.z += rnd.uniform(-jitter, jitter)
    if pins is not None:
        vg = o.vertex_groups.new(name="PIN")
        idx = pins(o)
        vg.add(idx, 1.0, "REPLACE")
    for c in colliders:
        add_collider(c)
    cl = o.modifiers.new("Cloth", "CLOTH")
    s = cl.settings
    s.quality = 7
    s.mass = 0.15
    s.tension_stiffness = stiffness
    s.compression_stiffness = stiffness
    s.shear_stiffness = stiffness
    s.bending_stiffness = bend
    s.air_damping = 1.0
    if pins is not None:
        s.vertex_group_mass = "PIN"
    cs = cl.collision_settings
    cs.collision_quality = 3
    cs.distance_min = 0.006
    cs.use_self_collision = True
    cs.self_distance_min = 0.005
    cl.point_cache.frame_start = 1
    cl.point_cache.frame_end = frames
    sc.frame_start = 1
    sc.frame_set(1)
    for f in range(1, frames + 1):
        sc.frame_set(f)
    active(o)
    bpy.ops.object.modifier_apply(modifier=cl.name)
    if pins is not None:
        o.vertex_groups.clear()
    sc.frame_set(1)
    so = o.modifiers.new("Solid", "SOLIDIFY")
    so.thickness = 0.006
    ss = o.modifiers.new("Sub", "SUBSURF")
    ss.levels = 1
    ss.render_levels = 1
    bpy.ops.object.shade_smooth()
    o.data.materials.append(m)
    apply_all(o)
    return o


def top_pins(cols):
    """Pin the top row at the given fractional columns (clothespins)."""

    def f(o):
        vs = o.data.vertices
        zmax = max(v.co.z for v in vs)
        top = [v for v in vs if abs(v.co.z - zmax) < 1e-4]
        top.sort(key=lambda v: v.co.x)
        out = []
        for c in cols:
            i = int(round(c * (len(top) - 1)))
            out += [top[j].index for j in range(max(0, i - 1), min(len(top), i + 2))]
        return out

    return f


def chair_shell(name, loc, m):
    """One-piece moulded plastic seat + back (curved), back towards +X."""
    pts = [
        (-0.23, 0.40),
        (-0.215, 0.44),
        (-0.18, 0.455),
        (0.12, 0.455),
        (0.18, 0.465),
        (0.21, 0.50),
        (0.225, 0.60),
        (0.245, 0.75),
        (0.255, 0.86),
        (0.245, 0.885),
    ]
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "2D"
    cu.extrude = 0.215
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for i, (px, py) in enumerate(pts):
        sp.points[i].co = (px, py, 0, 1)
    o = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(o)
    active(o)
    bpy.ops.object.convert(target="MESH")
    o = bpy.context.active_object
    o.rotation_euler = (math.radians(90), 0, 0)
    o.location = loc
    s = o.modifiers.new("Solid", "SOLIDIFY")
    s.thickness = 0.014
    s.offset = 0
    ss = o.modifiers.new("Sub", "SUBSURF")
    ss.levels = 2
    bpy.ops.object.shade_smooth()
    o.data.materials.append(m)
    apply_all(o)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    return o


def mid_pins(o):
    """Pin the middle row (cloth folded over a line)."""
    vs = o.data.vertices
    ys = sorted(set(round(v.co.y, 4) for v in vs))
    mid = ys[len(ys) // 2]
    return [v.index for v in vs if abs(round(v.co.y, 4) - mid) < 1e-4]
