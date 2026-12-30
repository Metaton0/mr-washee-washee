# Mr Washee Washee - seviye eşyalarının önceden parçalanmış (pre-fractured) halleri (docs/13 "Kırılabilir eşyalar", #197).
# Oyundaki pişmiş modelin KENDİSİNİ (../Models/<Ad>.fbx) içe alır: aynı şekil, aynı UV, aynı Kit_B_ malzemesi. Kopuk yüzey
# adalarını uzayda kümeler, en büyük parçaları tırtıklı bir kesiciyle ikiye böler. Model değişince yeniden çalıştır.
#   blender -b --factory-startup -P kit_fracture.py                       (hepsi)
#   blender -b --factory-startup -P kit_fracture.py -- Chair_Cozy         (yalnızca o model)
#   blender -b --factory-startup -P kit_fracture.py -- --resim <klasör>   (ek olarak dağıtılmış önizleme resmi)
# Çıktı: ../Models/Fractured/<Ad>_Fractured.fbx; parçaların adı Piece_<n>, kökeni parçanın ortası, konumu sağlam
# modelin kökenine göre. Unity tarafı: Props/Editor/TierDebrisSetup.cs (parça başına Rigidbody + kutu çarpıştırıcı).
import bpy, bmesh, sys, os, math, random
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.normpath(os.path.join(HERE, "..", "Models"))
OUT = os.path.join(MODELS, "Fractured")

ARGS = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
SHOTS = None
if "--resim" in ARGS:
    i = ARGS.index("--resim")
    SHOTS = os.path.abspath(ARGS[i + 1])
    del ARGS[i : i + 2]
ONLY = set(ARGS)

# (model, parça sayısı, bütün eşyayı bölen kesimler (uzunluğun oranı), tek parça kesimi sayısı, tohum)
TARGETS = [
    ("CasinoTable_Plastic", 8, (0.33, 0.66), 0, 21),
    ("CasinoTable_Wood", 8, (0.36, 0.68), 0, 22),
    ("CasinoTable_Cozy", 8, (0.32, 0.64), 0, 23),
    ("Chair_Folding", 6, (), 2, 24),
    ("Chair_Wood", 6, (), 2, 25),
    ("Chair_Cozy", 6, (), 2, 26),
]


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for me in list(bpy.data.meshes):
        bpy.data.meshes.remove(me)
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)


def select(objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def box(o):
    pts = [o.matrix_world @ v.co for v in o.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    return lo, hi


def center(o):
    lo, hi = box(o)
    return (lo + hi) / 2


def volume(o):
    lo, hi = box(o)
    d = hi - lo
    return max(d.x, 1e-3) * max(d.y, 1e-3) * max(d.z, 1e-3)


def load(model):
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, model + ".fbx"))
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    select(objs)
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


def close(o):
    """Görünmeyen yüzü silinmiş kabuğu kesimden önce kapatır; kapağın UV'si komşu yüzün bir noktasıdır (tek renk)."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    uv = bm.loops.layers.uv.active
    edges = [e for e in bm.edges if e.is_boundary]
    if edges:
        for f in bmesh.ops.holes_fill(bm, edges=edges, sides=0)["faces"]:
            near = next((l.link_loop_radial_next.face for l in f.loops if l.link_loop_radial_next.face != f), None)
            if near is not None:
                at = near.loops[0][uv].uv.copy()
                for l in f.loops:
                    l[uv].uv = at
    bm.to_mesh(o.data)
    bm.free()


def longest(lo, hi):
    d = hi - lo
    return max(range(3), key=lambda i: d[i])


def jagged_cutter(o, lo, hi, axis, at, seed):
    """[lo, hi] kutusunu eksende `at` noktasından kesen, yüzü tırtıklı kalın levha (yarı uzay). Aynı tohum aynı yüzü verir."""
    rnd = random.Random(seed)
    d, c = hi - lo, (lo + hi) / 2
    c[axis] = at
    a1, a2 = (axis + 1) % 3, (axis + 2) % 3
    reach = [0.0, 0.0, 0.0]
    reach[a1], reach[a2] = d[a1] * 1.6 + 0.1, d[a2] * 1.6 + 0.1
    jag = min(0.06, d[axis] * 0.12)
    n = 9
    bm = bmesh.new()
    grid = []
    for i in range(n + 1):
        row = []
        for j in range(n + 1):
            p = [0.0, 0.0, 0.0]
            p[axis] = rnd.uniform(-jag, jag)
            p[a1], p[a2] = (i / n - 0.5) * reach[a1], (j / n - 0.5) * reach[a2]
            row.append(bm.verts.new(p))
        grid.append(row)
    for i in range(n):
        for j in range(n):
            bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1]))
            bm.faces.new((grid[i][j], grid[i + 1][j + 1], grid[i][j + 1]))
    ext = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    move = Vector((0, 0, 0))
    move[axis] = d[axis] * 2 + 0.5
    bmesh.ops.translate(bm, vec=move, verts=[g for g in ext["geom"] if isinstance(g, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    # Kesik yüz parçanın kendi dokusundan tek bir noktayı gösterir: kırık yüzü aynı renkte.
    src = o.data
    big = max(src.polygons, key=lambda p: p.area)
    at = src.uv_layers.active.data[big.loop_start].uv.copy()
    uv = bm.loops.layers.uv.new(src.uv_layers.active.name)
    for f in bm.faces:
        for l in f.loops:
            l[uv].uv = at
    me = bpy.data.meshes.new("cutter")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(src.materials[0])
    cut = bpy.data.objects.new("cutter", me)
    bpy.context.collection.objects.link(cut)
    cut.location = c
    return cut


def area(o):
    return sum(p.area for p in o.data.polygons)


def slice_flat(o, source, axis, at):
    """Tırtıklı kesim tutmayan (kapanmayan) kabuk için düz kesim: iki yarı, kesik yüzü kapalı."""
    halves = []
    for keep_low in (True, False):
        x = o if keep_low else o.copy()
        x.data = source.copy()
        if not keep_low:
            bpy.context.collection.objects.link(x)
        co, no = Vector((0, 0, 0)), Vector((0, 0, 0))
        co[axis], no[axis] = at, 1.0
        inv = x.matrix_world.inverted()
        bm = bmesh.new()
        bm.from_mesh(x.data)
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=inv @ co, plane_no=no,
                               clear_outer=keep_low, clear_inner=not keep_low)
        bm.to_mesh(x.data)
        bm.free()
        close(x)
        halves.append(x)
    return halves


def split(o, seed, lo=None, hi=None, axis=None, at=None):
    """Parçayı ikiye böler: önce tırtıklı kesim, sonuç eksik ya da bozuksa düz kesim."""
    if lo is None:
        lo, hi = box(o)
        axis = longest(lo, hi)
        at = (lo[axis] + hi[axis]) / 2
    source = o.data.copy()
    close(o)
    closed = area(o)
    cut = jagged_cutter(o, lo, hi, axis, at, seed)
    b = o.copy()
    b.data = o.data.copy()
    bpy.context.collection.objects.link(b)
    for target, op in ((o, "DIFFERENCE"), (b, "INTERSECT")):
        md = target.modifiers.new("cut", "BOOLEAN")
        md.operation, md.object, md.solver = op, cut, "EXACT"
        select([target])
        bpy.ops.object.modifier_apply(modifier=md.name)
    bpy.data.objects.remove(cut, do_unlink=True)
    olo, ohi = box(o) if o.data.vertices else (None, None)
    blo, bhi = box(b) if b.data.vertices else (None, None)
    slack = 0.08
    ok = (olo is not None and blo is not None and ohi[axis] < at + slack and blo[axis] > at - slack
          and closed * 0.95 < area(o) + area(b) < closed * 2)
    if ok:
        return [o, b]
    print("FRACTURE_FLAT", o.name)
    bpy.data.objects.remove(b, do_unlink=True)
    return slice_flat(o, source, axis, at)


def cluster(objs, k):
    """Parçaları k kümeye toplar. Merkezler yalnızca büyük parçalardan seçilir: ayak lastiği, çivi tek başına parça olmaz."""
    order = sorted(objs, key=volume, reverse=True)
    big = [o for o in order if volume(o) > volume(order[0]) * 0.02] or order
    if len(big) < k:
        big = order[:k]
    pts = [center(o) for o in big]
    cs = [pts[0]]
    while len(cs) < min(k, len(pts)):
        cs.append(max(pts, key=lambda p: min((p - c).length for c in cs)))
    groups = [[] for _ in cs]
    for o in objs:
        p = center(o)
        groups[min(range(len(cs)), key=lambda i: (p - cs[i]).length)].append(o)
    return [g for g in groups if g]


def shot(model, pieces):
    """Solda sağlam model, sağda aynı parçalar birbirinden ayrılmış."""
    os.makedirs(SHOTS, exist_ok=True)
    tex = bpy.data.images.load(os.path.join(HERE, "..", "Textures", "Bake", model + ".png"))
    for m in bpy.data.materials:
        m.use_nodes = True
        nt = m.node_tree
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        im = nt.nodes.new("ShaderNodeTexImage")
        im.image = tex
        nt.links.new(im.outputs["Color"], bsdf.inputs["Base Color"])
    mid = sum((center(o) for o in pieces), Vector()) / len(pieces)
    size = max(max(box(o)[1] - mid) for o in pieces) + 0.5
    for o in pieces:
        o.location += (center(o) - mid) * 0.5 + Vector((size * 1.6, 0, 0))
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, model + ".fbx"))
    for o in bpy.context.selected_objects:
        o.data.materials.clear()
        o.data.materials.append(pieces[0].data.materials[0])
        o.location.x -= size * 0.6
    sc = bpy.context.scene
    target = Vector((size * 0.6, 0, mid.z))
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sc.collection.objects.link(cam)
    sc.collection.objects.link(sun)
    cam.location = target + Vector((0, -size * 5.6, size * 3))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    sun.data.energy = 3
    sun.rotation_euler = (0.7, 0.2, 0.5)
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (0.6, 0.6, 0.6, 1)
    sc.world, sc.camera = world, cam
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 16
    sc.render.resolution_x, sc.render.resolution_y = 900, 450
    sc.render.filepath = os.path.join(SHOTS, model + ".png")
    bpy.ops.render.render(write_still=True)


def fracture(model, pieces, slices, cuts, seed):
    clear()
    whole = load(model)
    lo, hi = box(whole)
    select([whole])
    bpy.ops.mesh.separate(type="LOOSE")
    parts = [o for o in bpy.context.selected_objects if o.type == "MESH" and len(o.data.polygons) > 0]
    # Bütün eşyayı aynı yerden böl: tabla, çuha ve bordür birlikte kırılır.
    axis = longest(lo, hi)
    for n, ratio in enumerate(slices):
        at = lo[axis] + (hi[axis] - lo[axis]) * ratio
        for o in list(parts):
            a, b = box(o)
            if a[axis] < at - 0.06 and b[axis] > at + 0.06:
                parts.remove(o)
                parts += split(o, seed * 100 + n, lo, hi, axis, at)
    # Tek tek en büyük parçalar.
    done = set()
    for n in range(cuts):
        o = max((x for x in parts if x.name not in done), key=volume)
        parts.remove(o)
        halves = split(o, seed * 100 + 50 + n)
        done.update(h.name for h in halves)
        parts += halves
    result = []
    for i, g in enumerate(cluster(parts, pieces)):
        select(g)
        if len(g) > 1:
            bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active
        o.name = o.data.name = "Piece_%d" % i
        bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")
        result.append(o)
    for o in result:
        a, b = box(o)
        assert all(a[i] > lo[i] - 0.005 and b[i] < hi[i] + 0.005 for i in range(3)), (model, o.name, a, b, lo, hi)
        # Unity girintili çokgenleri silebiliyor: üçgenle.
        tri = o.modifiers.new("tri", "TRIANGULATE")
        tri.keep_custom_normals = True
        tri.min_vertices = 5
    os.makedirs(OUT, exist_ok=True)
    select(result)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, model + "_Fractured.fbx"),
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
    print("FRACTURE", model, len(result), [len(o.data.polygons) for o in result],
          sorted({m.name for o in result for m in o.data.materials}))
    if SHOTS:
        shot(model, result)


for target in TARGETS:
    if not ONLY or target[0] in ONLY:
        fracture(*target)
print("FRACTURE_DONE")
