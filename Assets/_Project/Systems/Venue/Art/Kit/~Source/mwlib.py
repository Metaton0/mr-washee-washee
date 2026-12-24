# Mr Washee Washee - Cozy eşya seti için Blender yardımcıları (#145).
# Blender 5.x, arka planda çalışır: blender -b -P kit_build.py
# Malzemeler Blender'da düz renktir; doku türü (kind) ve renkleri kit_materials.json'a yazılır, Unity kurulumu
# (CozyKitSetup) malzemeleri bu dosyadan üretir.
import bpy, bmesh, math, json, random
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


def fix_facing(o, rays=2600):
    """
    Ters bakan parçaları çevirir. Blender iki yüzü de çizer, Unity arka yüzü çizmez: ters parça oyunda delik görünür.
    Kapalı parçada işaretli hacim, açık parçada dışarıdan atılan ışınların çoğunun hangi yüze çarptığı karar verir.
    """
    from mathutils.bvhtree import BVHTree

    me = o.data
    keys, vert = {}, []
    for v in me.vertices:
        vert.append(keys.setdefault((round(v.co.x, 5), round(v.co.y, 5), round(v.co.z, 5)), len(keys)))
    parent = list(range(len(keys)))

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    edges = {}
    for p in me.polygons:
        ids = [vert[i] for i in p.vertices]
        for a, b in zip(ids, ids[1:] + ids[:1]):
            if a != b:
                edges[(min(a, b), max(a, b))] = edges.get((min(a, b), max(a, b)), 0) + 1
                parent[find(a)] = find(b)
    islands = {}
    for p in me.polygons:
        islands.setdefault(find(vert[p.vertices[0]]), []).append(p.index)
    is_open = {find(a) for (a, b), n in edges.items() if n != 2}
    flip, owner = set(), {}
    for key, faces in islands.items():
        if key in is_open:
            owner.update((i, key) for i in faces)
        elif sum(me.polygons[i].center.dot(me.polygons[i].normal) * me.polygons[i].area for i in faces) < -1e-9:
            flip.update(faces)
    if owner:
        tree = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
        lo = Vector([min(v.co[k] for v in me.vertices) for k in range(3)])
        hi = Vector([max(v.co[k] for v in me.vertices) for k in range(3)])
        mid, rad = (lo + hi) / 2, (hi - lo).length * 0.75 + 0.01
        rnd, votes = random.Random(5), {}
        targets = [(i, me.polygons[i]) for i in owner]
        weights = [p.area for _, p in targets]
        picks = rnd.choices(targets, weights, k=min(rays * 4, max(rays, len(targets) * 2)))
        # Küçük parça (ör. yaya geçidinin tek çizgisi) alan payıyla hiç seçilmeyebilir: her parçaya en az 12 ışın.
        for key in is_open:
            picks += [(i, me.polygons[i]) for i in rnd.choices(islands[key], k=12)]
        for i, p in picks:
            d = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0.35, 1))).normalized()
            hit = tree.ray_cast(mid + d * rad * 2 + (p.center - mid), -d)
            if hit[2] in owner:
                normal = me.polygons[hit[2]].normal
                front = normal.dot(d)
                # Zemin gibi yatay yüzeyin altını kimse görmez.
                if abs(front) > 0.08 and not (d.z < 0 and abs(normal.z) > 0.6):
                    votes.setdefault(owner[hit[2]], [0, 0])[front < 0] += 1
        for key, (front, back) in votes.items():
            if back > 3 and back > front * 3:
                flip.update(islands[key])
    if flip:
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        bmesh.ops.reverse_faces(bm, faces=[bm.faces[i] for i in sorted(flip)])
        bm.to_mesh(me)
        bm.free()
        print("YUZ_CEVRILDI", o.name, len(flip), "/", len(me.polygons))
    return len(flip)


def export_fbx(o, path):
    fix_facing(o)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    # Unity girintili çokgenlerin bir kısmını siler (araba yan sacı kayboluyordu): üçgenleri burada böl.
    tri = o.modifiers.new("tri", "TRIANGULATE")
    tri.keep_custom_normals = True
    tri.min_vertices = 5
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


# ---------------- Eşya işçiliği (#191): az üçgenli, gerçek pahlı parçalar ----------------
# Ön yüz -Y. axis="z": halkalar yukarı büyür; axis="y": halkalar öne (-Y) büyür (kapak, pano, düğme).
from mathutils import noise as _noise


def _map(axis, x, y, h):
    return (x, y, h) if axis == "z" else (x, -h, y)


def raw(name, vs, fs, m, ang=35.0, loc=(0, 0, 0), rot=(0, 0, 0), fix=False, weld=True, uv=None, fm=None):
    """Ham mesh. uv: köşe başına (u, v) metre listesi (yüz sırasıyla); verilirse uv_pro korur. m liste olabilir (fm: yüz malzemesi)."""
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in vs], [], [tuple(f) for f in fs])
    for q in m if isinstance(m, (list, tuple)) else [m]:
        me.materials.append(q)
    if fm:
        me.polygons.foreach_set("material_index", fm)
    if uv is not None:
        layer = me.uv_layers.new(name="UVMap")
        layer.data.foreach_set("uv", [c for p in uv for c in p])
        me.attributes.new("uvkeep", "INT", "FACE").data.foreach_set("value", [1] * len(me.polygons))
    if weld or fix:
        bm = bmesh.new()
        bm.from_mesh(me)
        if weld:
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        if fix:
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me)
        bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = [math.radians(a) for a in rot]
    return soft(o, ang)


def soft(o, ang=35.0):
    """Yumuşak gölge + keskin kenar + yüz ağırlıklı normal: tek dilim pah bile yuvarlak okunur."""
    me = o.data
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.set_sharp_from_angle(angle=math.radians(ang))
    if not any(md.type == "WEIGHTED_NORMAL" for md in o.modifiers):
        w = o.modifiers.new("WN", "WEIGHTED_NORMAL")
        w.keep_sharp = True
        w.weight = 80
    me.update()
    return o


def cb(name, loc, size, m, r=0.004, rot=(0, 0, 0), segs=1):
    """Pahlı kutu (tek dilimde 44 üçgen)."""
    x, y, z = (s / 2 for s in size)
    vs = [(a * x, b * y, c * z) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]
    fs = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    o = raw(name, vs, fs, m, 40, loc, rot, fix=True)
    if r > 0:
        b = o.modifiers.new("B", "BEVEL")
        b.width = min(r, min(size) * 0.45)
        b.segments = segs
        b.limit_method = "NONE"
        o.modifiers.move(1, 0)
        apply_mods(o)
        soft(o, 60)
    return o


def rrect(w, d, r, s=4):
    """Köşesi yuvarlak dikdörtgen: [(x, y, nx, ny)], saat yönünün tersine."""
    r = max(1e-5, min(r, w / 2 - 1e-5, d / 2 - 1e-5))
    out = []
    for q, (cx, cy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for k in range(s + 1):
            a = math.pi / 2 * (q + k / s)
            c, n = math.cos(a), math.sin(a)
            out.append((cx * (w / 2 - r) + r * c, cy * (d / 2 - r) + r * n, c, n))
    return out


def rr(name, loc, rings, m, s=4, axis="z", rot=(0, 0, 0), caps=(True, True), ang=35.0):
    """Köşesi yuvarlak dikdörtgen halkalardan gövde; halka: (en, boy, köşe r, yükseklik[, dx, dy])."""
    vs, fs = [], []
    n = 4 * (s + 1)
    for q in rings:
        dx, dy = (q[4], q[5]) if len(q) > 4 else (0, 0)
        for x, y, _, _ in rrect(q[0], q[1], q[2], s):
            vs.append(_map(axis, x + dx, y + dy, q[3]))
    for k in range(len(rings) - 1):
        for j in range(n):
            fs.append((k * n + j, k * n + (j + 1) % n, (k + 1) * n + (j + 1) % n, (k + 1) * n + j))
    if caps[0]:
        fs.append(tuple(range(n - 1, -1, -1)))
    if caps[1]:
        fs.append(tuple(range((len(rings) - 1) * n, len(rings) * n)))
    return raw(name, vs, fs, m, ang, loc, rot)


def puck(name, loc, w, d, h, r, m, bev=0.004, s=4, axis="z", rot=(0, 0, 0), steps=2, bottom=False):
    """Üst kenarı (istenirse altı da) yuvarlatılmış yassı gövde; taban h=0."""
    rings = []
    if bottom:
        rings += [(w - 2 * bev * (1 - math.sin(a)), d - 2 * bev * (1 - math.sin(a)), r - bev * (1 - math.sin(a)), bev * (1 - math.cos(a))) for a in (math.pi / 2 * k / steps for k in range(steps))]
    else:
        rings.append((w, d, r, 0))
    rings += [(w - 2 * bev * (1 - math.cos(a)), d - 2 * bev * (1 - math.cos(a)), max(1e-4, r - bev * (1 - math.cos(a))), h - bev * (1 - math.sin(a))) for a in (math.pi / 2 * k / steps for k in range(steps + 1))]
    return rr(name, loc, rings, m, s, axis, rot)


def spin(name, loc, prof, m, n=24, axis="z", rot=(0, 0, 0), ang=35.0, start=0.0):
    """(yarıçap, yükseklik) kesitini döndürür. Kesit yukarı giderken yüz dışa, aşağı inerken içe bakar."""
    vs, fs, idx = [], [], []
    for r, h in prof:
        if r < 1e-6:
            idx.append([len(vs)] * n)
            vs.append(_map(axis, 0, 0, h))
        else:
            idx.append([len(vs) + j for j in range(n)])
            for j in range(n):
                t = 2 * math.pi * j / n + start
                vs.append(_map(axis, r * math.cos(t), r * math.sin(t), h))
    for a, b in zip(idx, idx[1:]):
        for j in range(n):
            q = (j + 1) % n
            f = [a[j], a[q], b[q], b[j]]
            f = [v for i, v in enumerate(f) if v != f[i - 1]]
            if len(f) > 2:
                fs.append(f)
    return raw(name, vs, fs, m, ang, loc, rot)


def fillet(prof, r, steps=2):
    """Kesitin iç köşelerini yuvarlatır (uçlar ve r=0 noktaları kalır)."""
    out = [prof[0]]
    for a, b, c in zip(prof, prof[1:], prof[2:]):
        va, vc = Vector((a[0] - b[0], a[1] - b[1])), Vector((c[0] - b[0], c[1] - b[1]))
        d = min(r, va.length * 0.45, vc.length * 0.45)
        p, q, o = Vector(b[:2]) + va.normalized() * d, Vector(b[:2]) + vc.normalized() * d, Vector(b[:2])
        for k in range(steps + 1):
            t = k / steps
            v = p * (1 - t) ** 2 + o * 2 * t * (1 - t) + q * t * t
            out.append((v.x, v.y))
    out.append(prof[-1])
    return out


def sweep(name, path, sec, m, closed=True, plane="xy", at=0.0, loc=(0, 0, 0), rot=(0, 0, 0), ang=40.0):
    """Kesiti (dışa ofset, yükseklik) düzlemdeki yol boyunca süpürür; yol: [(x, y, nx, ny)]. plane "xz": yükseklik öne (-Y).
    UV yol boyunca akar: ahşap damarı çıtayı izler."""
    vs, fs, uv = [], [], []
    n, c = len(path), len(sec)
    run = [0.0]
    for a, b in zip(path, path[1:] + path[:1]):
        run.append(run[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    girth = [0.0]
    for a, b in zip(sec, sec[1:] + sec[:1]):
        girth.append(girth[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    ax = "z" if plane == "xy" else "y"
    for x, y, nx, ny in path:
        for off, h in sec:
            vs.append(_map(ax, x + nx * off, y + ny * off, h + at))
    for k in range(n if closed else n - 1):
        k2 = (k + 1) % n
        for j in range(c):
            j2 = (j + 1) % c
            fs.append((k * c + j, k2 * c + j, k2 * c + j2, k * c + j2))
            uv += [(girth[j], run[k]), (girth[j], run[k + 1]), (girth[j + 1], run[k + 1]), (girth[j + 1], run[k])]
    if not closed:
        for q, rev in ((0, False), (n - 1, True)):
            f = [q * c + j for j in range(c)]
            fs.append(tuple(reversed(f)) if rev else tuple(f))
            uv += [(sec[j - q * c][0], sec[j - q * c][1]) for j in fs[-1]]
    return raw(name, vs, fs, m, ang, loc, rot, fix=True, uv=uv)


def mitre(pts, closed=True):
    """Köşeli yol: gönye normalleri (dışa, yol saat yönünün tersine ise)."""
    out, n = [], len(pts)
    for i in range(n):
        a, b, c = pts[i - 1] if i or closed else None, pts[i], pts[(i + 1) % n] if i < n - 1 or closed else None
        e = [Vector((q[0] - p[0], q[1] - p[1])).normalized() for p, q in ((a, b), (b, c)) if p and q]
        nn = [Vector((v.y, -v.x)) for v in e]
        if len(nn) == 1:
            v = nn[0]
        else:
            v = (nn[0] + nn[1]).normalized()
            v = v / max(0.35, v.dot(nn[0]))
        out.append((b[0], b[1], v.x, v.y))
    return out


def curve(pts, sub=4, closed=False):
    """Catmull-Rom ile yumuşatılmış nokta listesi (3B)."""
    p = [Vector(q) for q in pts]
    n, out = len(p), []
    for i in range(n if closed else n - 1):
        a, b, c, d = (p[(i - 1) % n], p[i], p[(i + 1) % n], p[(i + 2) % n]) if closed else (p[max(0, i - 1)], p[i], p[i + 1], p[min(n - 1, i + 2)])
        for k in range(sub):
            t = k / sub
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    if not closed:
        out.append(p[-1])
    return out


def rod(name, pts, r, m, n=8, closed=False, sub=0, caps=True, ang=50.0, flat=None):
    """Yuvarlak çubuk/boru; r tek sayı ya da nokta başına liste. sub: eğri yumuşatma. flat: (yan, dik) kesit oranı."""
    p = curve(pts, sub, closed) if sub else [Vector(q) for q in pts]
    rs = r if isinstance(r, (list, tuple)) else [r] * len(p)
    if len(rs) != len(p):
        rs = [rs[min(len(rs) - 1, int(i * (len(rs) - 1) / (len(p) - 1)))] + (rs[min(len(rs) - 1, int(i * (len(rs) - 1) / (len(p) - 1)) + 1)] - rs[int(i * (len(rs) - 1) / (len(p) - 1))]) * ((i * (len(rs) - 1) / (len(p) - 1)) % 1) for i in range(len(p))]
    vs, fs, uv = [], [], []
    N = len(p)
    up, run = None, [0.0]
    for i in range(N):
        t = (p[(i + 1) % N] - p[i - 1]) if closed or 0 < i < N - 1 else (p[1] - p[0] if i == 0 else p[-1] - p[-2])
        t.normalize()
        if up is None:
            up = t.cross(Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((0, 1, 0))).normalized()
        up = (up - t * up.dot(t)).normalized()
        sd = t.cross(up)
        fu, fs_ = flat or (1, 1)
        for j in range(n):
            a = 2 * math.pi * j / n
            vs.append(p[i] + up * (rs[i] * fu * math.cos(a)) + sd * (rs[i] * fs_ * math.sin(a)))
        run.append(run[-1] + (p[(i + 1) % N] - p[i]).length)
    g = [2 * math.pi * rs[0] * j / n for j in range(n + 1)]
    for i in range(N if closed else N - 1):
        k = (i + 1) % N
        for j in range(n):
            q = (j + 1) % n
            fs.append((i * n + j, i * n + q, k * n + q, k * n + j))
            uv += [(g[j], run[i]), (g[j + 1], run[i]), (g[j + 1], run[i + 1]), (g[j], run[i + 1])]
    if caps and not closed:
        for f in (tuple(range(n - 1, -1, -1)), tuple(range((N - 1) * n, N * n))):
            fs.append(f)
            uv += [(0.0, 0.0)] * n
    return raw(name, vs, fs, m, ang, fix=True, uv=uv)


def disc(name, loc, r, m, n=12, axis="z", rot=(0, 0, 0)):
    """Tek yüzlü yassı daire (leke, delik, işaret)."""
    return raw(name, [_map(axis, r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), 0) for k in range(n)], [tuple(range(n))], m, 35, loc, rot)


def tile(name, loc, w, h, m, axis="y", rot=(0, 0, 0)):
    """Tek yüzlü dikdörtgen (yazı çizgisi, işaret)."""
    return raw(name, [_map(axis, a * w / 2, b * h / 2, 0) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3)], m, 35, loc, rot)


def slab(name, pts, h, m, bev=0.0, axis="z", loc=(0, 0, 0), rot=(0, 0, 0), bottom=True, ang=35.0):
    """Çokgen levha: (x, y) saat yönünün tersine; üst kenarı pahlı."""
    q = mitre([(p[0], p[1]) for p in pts])
    n = len(q)
    rings = [(0.0, 0.0), (0.0, h - bev), (bev, h)] if bev else [(0.0, 0.0), (0.0, h)]
    vs = [_map(axis, x - nx * i, y - ny * i, z) for i, z in rings for x, y, nx, ny in q]
    fs = [(k * n + j, k * n + (j + 1) % n, (k + 1) * n + (j + 1) % n, (k + 1) * n + j) for k in range(len(rings) - 1) for j in range(n)]
    fs.append(tuple(range((len(rings) - 1) * n, len(rings) * n)))
    if bottom:
        fs.append(tuple(range(n - 1, -1, -1)))
    return raw(name, vs, fs, m, ang, loc, rot)


def gbox(name, loc, size, m, r=0.02, steps=2, cuts=(0, 0, 0)):
    """Kenarı yuvarlak, yüzü ızgaralı kutu: ezik, aşınma ve çarpıklık için köşe noktası olan gövde."""
    h = [s / 2 for s in size]
    ax = []
    for i in range(3):
        e = [r * math.tan(math.pi / 4 * k / steps) for k in range(steps + 1)]
        a = [-(h[i] - r) - v for v in reversed(e)]
        n = cuts[i] + 1
        mid = [-(h[i] - r) + 2 * (h[i] - r) * k / n for k in range(1, n)]
        ax.append(a + mid + [-v for v in reversed(a)])
    vs, fs, seen = [], [], {}

    def vert(p):
        q = [max(-(h[i] - r), min(h[i] - r, p[i])) for i in range(3)]
        d = Vector([p[i] - q[i] for i in range(3)])
        v = Vector(q) + d.normalized() * r
        key = tuple(round(c, 6) for c in v)
        if key not in seen:
            seen[key] = len(vs)
            vs.append(v)
        return seen[key]

    for i in range(3):
        j, k = (i + 1) % 3, (i + 2) % 3
        for sgn in (-1, 1):
            for a, b in zip(ax[j], ax[j][1:]):
                for c, d in zip(ax[k], ax[k][1:]):
                    f = []
                    for u, w in ((a, c), (b, c), (b, d), (a, d)):
                        p = [0, 0, 0]
                        p[i], p[j], p[k] = sgn * h[i], u, w
                        f.append(vert(p))
                    fs.append(f if sgn > 0 else f[::-1])
    return raw(name, vs, fs, m, 50, loc)


def warp(o, fn):
    """Köşeleri oynatır: fn(Vector) -> Vector (ezik, çarpıklık)."""
    for v in o.data.vertices:
        v.co = fn(v.co.copy())
    return soft(o, 50)


def fbm(p, f, seed=0.0, oct=3):
    v, a, s = 0.0, 0.5, 0.0
    for _ in range(oct):
        v += a * _noise.noise(Vector(p) * f + Vector((seed, seed * 1.7, -seed)))
        s, a, f = s + a, a * 0.5, f * 2.1
    return v / s


def wear(o, fn, m, only=None):
    """fn(nokta) > 0 olan bölgeyi m malzemesine boyar; sınır üçgenleri kesilerek pürüzsüz çizilir (pas, soyulma, leke)."""
    apply_mods(o)
    me = o.data
    me.materials.append(m)
    k = len(me.materials) - 1
    bm = bmesh.new()
    bm.from_mesh(me)
    faces = [f for f in bm.faces if only is None or f.material_index in only]
    vals = {v: fn(v.co) for f in faces for v in f.verts}
    hot = [f for f in faces if max(vals[v] for v in f.verts) > 0]
    bmesh.ops.triangulate(bm, faces=[f for f in hot if len(f.verts) > 3])
    edges = {e for v in vals if v.is_valid for e in v.link_edges if all(q in vals for q in e.verts)}
    cut = []
    for e in edges:
        a, b = (vals[v] for v in e.verts)
        if (a > 0) != (b > 0):
            cut.append((e, e.verts[0], a / (a - b)))
    new = []
    for e, v, t in cut:
        _, nv = bmesh.utils.edge_split(e, v, min(0.97, max(0.03, t)))
        vals[nv] = 0.0
        new.append(nv)
    bmesh.ops.connect_verts(bm, verts=new)
    for f in bm.faces:
        q = [vals.get(v) for v in f.verts]
        if None not in q and sum(q) > 0 and (only is None or f.material_index in only):
            f.material_index = k
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-4)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5)
    bm.to_mesh(me)
    bm.free()
    return soft(o, 50)


def hole(o, cutter):
    """Kesiciyi çıkarır; kesici silinir."""
    apply_mods(o)
    b = o.modifiers.new("H", "BOOLEAN")
    b.operation, b.object, b.solver = "DIFFERENCE", cutter, "EXACT"
    apply_mods(o)
    bpy.data.objects.remove(cutter, do_unlink=True)
    return soft(o, 40)


# Malzemenin UV çarpanı: (damara dik, damar boyunca, damarlı mı). Listede yoksa 1 metre = 1 doku.
UV_K = {}


def uv_pro(o, seed=1):
    """Küp izdüşümü yerine: her parçanın damarı kendi uzun ekseninde akar, parça başına kayar; malzeme ölçeği UV_K'dan."""
    import random as _r

    me = o.data
    keep = me.attributes.get("uvkeep")
    keep = [d.value for d in keep.data] if keep else [0] * len(me.polygons)
    layer = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    parent = list(range(len(me.vertices)))

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    for e in me.edges:
        a, b = find(e.vertices[0]), find(e.vertices[1])
        if a != b:
            parent[a] = b
    group = {}
    for v in me.vertices:
        group.setdefault(find(v.index), []).append(v.co)
    rnd, info = _r.Random(seed), {}
    for g, cos in group.items():
        ext = [max(c[i] for c in cos) - min(c[i] for c in cos) for i in range(3)]
        L = Vector([1.0 if i == ext.index(max(ext)) else 0.0 for i in range(3)])
        if len(cos) >= 4 and max(ext) > 1.4 * sorted(ext)[1] - 1e-9:
            # Eğik parçada damar parçanın kendi eksenini izler.
            mid = sum(cos, Vector()) / len(cos)
            d = L.copy()
            for _ in range(12):
                w = Vector()
                for c in cos:
                    q = c - mid
                    w += q * q.dot(d)
                if w.length > 1e-12:
                    d = w.normalized()
            L = d if abs(d.dot(L)) < 0.985 else L
        S = L.cross(Vector((0, 0, 1)) if abs(L.z) < 0.9 else Vector((1, 0, 0))).normalized()
        info[g] = (L, S, L.cross(S).normalized(), rnd.random(), rnd.random())
    names = [mm.name if mm else "" for mm in me.materials]
    X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
    for p in me.polygons:
        ku, kv, grain = UV_K.get(names[p.material_index], (1.0, 1.0, False))
        L, S, T, ou, ov = info[find(p.vertices[0])]
        if not grain:
            n = p.normal
            i = max(range(3), key=lambda q: abs(n[q]))
            U, V = ((Y, Z), (X, Z), (X, Y))[i]
        elif abs(p.normal.dot(L)) > 0.75:
            U, V = T, S
        else:
            U, V = (T, L) if abs(p.normal.dot(S)) > abs(p.normal.dot(T)) else (S, L)
        if grain is False and (ku, kv) == (1.0, 1.0):
            ou = ov = 0.0
        for li in p.loop_indices:
            if keep[p.index]:
                u, v = layer.data[li].uv
            else:
                c = me.vertices[me.loops[li].vertex_index].co
                u, v = c.dot(U), c.dot(V)
            layer.data[li].uv = ((u * ku + ou) / 2.0, (v * kv + ov) / 2.0)
    if me.attributes.get("uvkeep"):
        me.attributes.remove(me.attributes["uvkeep"])
