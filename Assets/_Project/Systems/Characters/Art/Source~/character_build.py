"""Karakter modelleri (#159). Quaternius CC0 parçalarından (glb/) kılıkları kurar, boyanmış doku pişirir, FBX yazar.

Kullanım (Source~ klasöründen):
  blender -b --factory-startup -P character_build.py -- <karakter|hands> <çıktı klasörü> [--preview <png>]
"""
from mathutils.bvhtree import BVHTree
import bpy, bmesh, sys, os, math, re
from mathutils import Vector, Matrix, Quaternion

HERE = os.path.dirname(os.path.abspath(__file__))
HEIGHT = 1.74
HEAD_SCALE = 1.22
HAND_SCALE = 1.08
CLIPS = {'Idle_Neutral': 'Idle', 'Walk': 'Walk', 'Run': 'Run', 'HitRecieve': 'Hit', 'Punch_Left': 'PunchL',
         'Punch_Right': 'PunchR', 'Interact': 'Interact', 'Wave': 'Wave'}

SKIN = (0.93, 0.66, 0.50)
def hx(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
GREY, WHITE, BLACK = hx('8f8a86'), hx('f1ebe0'), hx('26242a')
OUT = 'OUTFIT'  # host'un verdiği renkle boyanan üst giysi

# parça: (kaynak, {özgün malzeme: renk}); renk OUT ise üst giysi.
SPECS = {
    'retired_uncle': dict(head=('casual', dict(Hair=hx('b9b4ad'), Eyebrows=hx('a29c95'))), body=('business', {'Suit.001': OUT, 'White': WHITE, 'Tie': hx('7a5a44')}),
                          legs=('casual', {'*': hx('6d6256')}), feet=('business', {'*': hx('5a3a28')}), add=['flat_cap', 'moustache', 'glasses'], cap=hx('6d6256'), hair=hx('b9b4ad')),
    'student': dict(head=('casual', dict(Hair=hx('4a2d1e'))), body=('casual', {'*': OUT}), legs=('casual', {'*': hx('3f5a7d')}),
                    feet=('casual', {'White': WHITE, '*': hx('d9d2c4')}), add=['glasses', 'backpack'], pack=hx('b5533c'), hair=hx('4a2d1e')),
    'housewife': dict(head=('womanB', dict(Red=hx('6b3a26'), Brown=hx('3a2018'))), body=('womanB', dict(LimeGreen=OUT, Gold=hx('d9a441'))),
                      legs=('womanB', dict(LimeGreen=OUT)), feet=('womanB', dict(Red=hx('8a4b3c'))), add=['apron', 'headband'], apron=WHITE, hair=hx('6b3a26')),
    'courier': dict(head=('casual', dict(Hair=hx('2d211b'))), body=('casual', {'*': OUT}), legs=('casual', {'*': hx('3c4048')}),
                    feet=('worker', {'*': hx('3a3230')}), add=['ball_cap', 'vest', 'stubble'], cap=hx('d9622b'), vest=hx('3c4048'), hair=hx('2d211b')),
    'suit_clerk': dict(head=('business', dict(Hair=hx('3b2417'))), body=('business', {'Suit.001': OUT, 'White': WHITE, 'Tie': hx('a33b3b')}),
                       legs=('business', {'*': hx('3e4150')}), feet=('business', {'*': hx('2b211d')}), add=['glasses'], hair=hx('3b2417')),
    'tracksuit_youth': dict(head=('hoodie', dict(Hair=hx('1f1a19'))), body=('hoodie', {'*': OUT}), legs=('casual', {'*': hx('2f3340')}),
                            feet=('hoodie', {'White': WHITE, '*': hx('e6e2da')}), add=['stripes', 'sweatband'], hair=hx('1f1a19')),
    'neighbour': dict(head=('womanC', {'*hair': hx('c98f4a')}), body=('womanC', {'*': OUT}), legs=('womanC', {'*': hx('7b5a4a')}),
                      feet=('womanC', {'*': hx('efe6d8')}), add=['scarf'], scarf=hx('d8a14a'), hair=hx('c98f4a')),
    'gang_member': dict(head=('business', dict(Hair=hx('17130f'))), body=('punk', {}), legs=('casual', {'*': hx('2a2a31')}),
                        feet=('worker', {'*': hx('1f1a18')}), add=['sunglasses', 'stubble', 'chain'], hair=hx('17130f'),
                        bodyall=dict(vest=hx('2c2226'), shirt=hx('8e2f2f'))),
    'gang_leader': dict(head=('business', dict(Hair=hx('2a2423'))), body=('business', {'Suit.001': hx('5b2430'), 'White': hx('1f1c20'), 'Tie': hx('c9973a')}),
                        legs=('business', {'*': hx('4a1f2a')}), feet=('business', {'*': WHITE}), add=['fedora', 'sunglasses', 'moustache', 'chain'], cap=hx('4a1f2a'), hair=hx('2a2423'), scale=1.05),
    'old_man': dict(head=('advent', {'*hair': hx('e9e4dc')}), body=('business', {'Suit.001': hx('7d6a4f'), 'White': hx('d9cdb4'), 'Tie': hx('9c4a36')}),
                    legs=('casual', {'*': hx('57503f')}), feet=('business', {'*': hx('4b3324')}), add=['flat_cap', 'glasses'], cap=hx('57503f'), hair=hx('e9e4dc'), scale=.95),
    'thief': dict(head=('hoodie', dict(Hair=hx('1c1a1d'))), body=('hoodie', {'*': hx('35343d')}), legs=('casual', {'*': hx('26262c')}),
                  feet=('hoodie', {'White': hx('77737a'), '*': hx('2a2a30')}), add=['beanie', 'bandana'], cap=hx('202024'), hair=hx('1c1a1d')),
    # Yemeye gelen, az oynayan misafir: bej ceket, haki gömlek, kır saç, göbek, dolu yanak, elinde peçeteli börek.
    'glutton': dict(head=('business', dict(Hair=hx('5d5a59'), Eyebrows=hx('2f2a28'))), body=('business', {'Suit.001': hx('a8965f'), 'White': hx('a8965f'), 'Tie': hx('e9b08a')}),
                    legs=('business', {'*': hx('33302f')}), feet=('business', {'*': hx('3a271c')}), add=['belt', 'buttons', 'blazer', 'full_mouth', 'pastry'], hair=hx('5d5a59'), belly=1.7),
    'employee': dict(head=('casual', dict(Hair=hx('8a4f2a'))), body=('casual', {'*': WHITE}), legs=('casual', {'*': hx('3f5a7d')}),
                     feet=('casual', {'White': WHITE, '*': hx('b5533c')}), add=['apron', 'ball_cap'], apron=OUT, cap=OUT, hair=hx('8a4f2a')),
}

def principled(m): return next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')

def load(name):
    """GLB'yi metre ölçeğinde, dönüşsüz iskelet + parça mesh'leri olarak alır. Dönüş: (iskelet, {parça: mesh}, {klip: action})."""
    objs, acts = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=os.path.join(HERE, 'glb', name + '.glb'))
    new = [o for o in bpy.data.objects if o not in objs]
    actions = {}
    for a in [a for a in bpy.data.actions if a not in acts]:
        base = re.sub(r'\.\d+$', '', a.name.split('|')[-1])
        if base in CLIPS: actions[CLIPS[base]] = a
        else: bpy.data.actions.remove(a)
    arm = next(o for o in new if o.type == 'ARMATURE')
    arm.animation_data_clear()
    for b in arm.pose.bones: b.matrix_basis = Matrix()
    bpy.context.view_layer.update()
    parts = {}
    for o in new:
        if o.type != 'MESH' or o.name.startswith('Ico'): continue
        key = next((k for k in ('Head', 'Body', 'Legs', 'Feet') if k in o.name), None)
        if key is None: continue
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix(); o.data.transform(mw)
        parts[key.lower()] = o
    mw = arm.matrix_world.copy(); factor = mw.to_scale().x
    arm.parent = None; arm.matrix_world = Matrix(); arm.data.transform(mw)
    for a in actions.values():
        for fc in curves(a):
            if fc.data_path.endswith('.location'): scale_curve(fc, factor)
    for o in new:
        if o != arm and o not in parts.values(): bpy.data.objects.remove(o)
    return arm, parts, actions

def curves(a):
    for layer in a.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                yield from bag.fcurves

def scale_curve(fc, k):
    for p in fc.keyframe_points:
        p.co.y *= k; p.handle_left.y *= k; p.handle_right.y *= k

def drop(objs):
    for o in objs: bpy.data.objects.remove(o)

MATS = {}
def mat(kind, color):
    """kind: outfit | cloth | skin. Renk köşe rengine değil malzemeye yazılır; doku pişirilirken okunur."""
    key = (kind, tuple(round(c, 3) for c in color))
    if key not in MATS:
        m = bpy.data.materials.new('%s_%d' % (kind, len(MATS))); m['kind'] = kind; m['rgb'] = color; MATS[key] = m
    return MATS[key]

def recolor(o, table, part, hair):
    for s in o.material_slots:
        n = re.sub(r'\.\d+$', '', s.material.name) if s.material.name not in table else s.material.name
        src = principled(s.material).inputs['Base Color'].default_value[:3]
        low = n.lower()
        if low.startswith('skin') and part != 'legs' or (low.startswith('skin') and 'skin_keep' in table): c, k = SKIN, 'skin'
        elif low.startswith('skin') and part == 'legs' and '*' not in table: c, k = SKIN, 'skin'
        elif (low.startswith('eye') and 'brow' not in low) or (part == 'head' and n == 'Brown'): c, k = hx('2b1a14'), 'skin'
        elif n in table: c, k = table[n], 'cloth'
        elif part == 'head': c, k = hair, 'skin'
        elif '*' in table: c, k = table['*'], 'cloth'
        else: c, k = tuple(x ** (1 / 2.2) for x in src), 'cloth'
        if part == 'head' and k == 'cloth': k = 'skin'
        if part == 'feet' and k == 'cloth': k = 'skin'
        s.material = mat('outfit', (.92, .92, .92)) if c == OUT else mat(k, c)

def group_weights(o, names):
    idx = {o.vertex_groups[n].index for n in names if n in o.vertex_groups}
    return [sum(g.weight for g in v.groups if g.group in idx) for v in o.data.vertices]

def swell(o, arm, bones, pivot, k):
    w = group_weights(o, bones)
    for v, x in zip(o.data.vertices, w):
        if x > 0: v.co = pivot + (v.co - pivot) * (1 + (k - 1) * x)

def smooth(o, levels=1):
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bm.to_mesh(o.data); bm.free()
    for p in o.data.polygons: p.use_smooth = True
    if o.data.has_custom_normals:
        bpy.context.view_layer.objects.active = o
        with bpy.context.temp_override(object=o, active_object=o): bpy.ops.mesh.customdata_custom_splitnormals_clear()
    if levels:
        s = o.modifiers.new('s', 'SUBSURF'); s.levels = levels
        apply(o)

def apply(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    o.modifiers.clear(); o.data = me

def new_mesh(name, bm, m, bone, smooth_=True):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    me.materials.append(m)
    for p in me.polygons: p.use_smooth = smooth_
    g = o.vertex_groups.new(name=bone); g.add(range(len(me.vertices)), 1, 'REPLACE')
    return o

def ball(name, center, size, m, bone, rot=None, seg=24, keep=None):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=1)
    if keep: bmesh.ops.delete(bm, geom=[v for v in bm.verts if not keep(v.co)], context='VERTS')
    mx = Matrix.Translation(center) @ (rot.to_matrix().to_4x4() if rot else Matrix()) @ Matrix.Diagonal((*size, 1))
    bm.transform(mx); return new_mesh(name, bm, m, bone)

def torus(name, center, R, r, m, bone, rot=None, squash=(1, 1, 1), seg=28, ring=8, arc=1.0):
    bm = bmesh.new(); rows = []
    n = seg if arc >= 1 else seg + 1
    for i in range(n):
        a = 2 * math.pi * arc * i / seg
        rows.append([bm.verts.new(((R + r * math.cos(b)) * math.cos(a) * squash[0], (R + r * math.cos(b)) * math.sin(a) * squash[1], r * math.sin(b) * squash[2]))
                     for b in [2 * math.pi * j / ring for j in range(ring)]])
    for i in range(seg):
        a, b = rows[i], rows[(i + 1) % n] if arc >= 1 else rows[i + 1]
        for j in range(ring): bm.faces.new((a[j], b[j], b[(j + 1) % ring], a[(j + 1) % ring]))
    bm.transform(Matrix.Translation(center) @ (rot.to_matrix().to_4x4() if rot else Matrix()))
    return new_mesh(name, bm, m, bone)

def box(name, center, size, m, bone, bevel=.02, rot=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.transform(Matrix.Diagonal((*size, 1)))
    bmesh.ops.bevel(bm, geom=bm.edges[:] + bm.verts[:], offset=bevel, segments=3, profile=.6, affect='EDGES')
    bm.transform(Matrix.Translation(center) @ (rot.to_matrix().to_4x4() if rot else Matrix()))
    return new_mesh(name, bm, m, bone)

SHELLS = []

def trim(bm, share=.15, rounds=6):
    """Kesimden kalan kopuk parçaları atar, tırtıklı kenarı kenar boyunca yumuşatır."""
    left, islands = set(bm.faces), []
    while left:
        stack, island = [left.pop()], []
        while stack:
            f = stack.pop(); island.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g in left: left.discard(g); stack.append(g)
        islands.append(island)
    area = [sum(f.calc_area() for f in i) for i in islands]
    bmesh.ops.delete(bm, geom=[f for i, a in zip(islands, area) if a < share * max(area) for f in i], context='FACES')
    for _ in range(rounds):
        moves = []
        for v in bm.verts:
            near = [e.other_vert(v).co for e in v.link_edges if e.is_boundary]
            if len(near) == 2: moves.append((v, v.co.lerp((near[0] + near[1]) / 2, .5)))
        for v, co in moves: v.co = co

def shell(src, name, keep, offset, m, thick=.006, x=(), y=(), z=()):
    """Gövdenin bir bölümünü kopyalayıp dışarı alır (önlük, yelek, bandana). Kemik ağırlıkları aynen gelir.
    x/y/z: kenar düzlemleri; mesh önce buralardan kesilir ki kenar düz çıksın."""
    o = src.copy(); o.data = src.data.copy(); o.name = name; bpy.context.scene.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(o.data)
    for axis, values in enumerate((x, y, z)):
        for value in values:
            no = Vector((0, 0, 0)); no[axis] = 1; co = Vector((0, 0, 0)); co[axis] = value
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no, dist=1e-5)
    bm.normal_update()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not keep(f.calc_center_median(), f.normal)], context='FACES')
    if not bm.verts: raise RuntimeError(name + ': boş kabuk')
    trim(bm)
    bm.normal_update()
    for v in bm.verts: v.co += v.normal * offset
    bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if not v.is_boundary], factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    tree = BVHTree.FromPolygons([v.co for v in src.data.vertices], [p.vertices for p in src.data.polygons])
    for v in bm.verts:  # yumuşatma kumaşı gövdeye yaklaştırır: pay her yerde en az offset kalsın
        hit, no, _, _ = tree.find_nearest(v.co)
        if hit is not None and (v.co - hit).dot(no) < offset: v.co += no * (offset - (v.co - hit).dot(no))
    bm.to_mesh(o.data); bm.free(); SHELLS.append((src, o))
    o.data.materials.clear(); o.data.materials.append(m)
    for p in o.data.polygons: p.material_index = 0; p.use_smooth = True
    s = o.modifiers.new('t', 'SOLIDIFY'); s.thickness = thick; s.offset = 1
    apply(o); return o

def sink(parts, depth=.012):
    """Üst katın (önlük, yelek, ceket, askı) altında kalan kumaşı içeri alır ki eğilip uzanınca dışarı çıkmasın."""
    for key in ('body', 'legs'):
        src = parts[key]; trees = [BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons]) for s, o in SHELLS if s == src]
        moves = []
        for v in src.data.vertices:
            if any(t.ray_cast(v.co + v.normal * .001, v.normal, .045)[0] is not None for t in trees): moves.append((v, v.normal * depth))
        for v, d in moves: v.co -= d

def face_info(head):
    """Yüz ölçüleri: gözlerin ortası, kafa genişliği, tepe, yüz önü (karakter -Y'ye bakar)."""
    eye_slots = [i for i, s in enumerate(head.material_slots) if s.material.get('rgb') and tuple(s.material['rgb']) == hx('2b1a14')]
    ev = {v for p in head.data.polygons if p.material_index in eye_slots for v in p.vertices}
    co = [v.co for v in head.data.vertices]
    if not ev: ev = {min(range(len(co)), key=lambda i: co[i].y)}
    if ev and max(co[i].z for i in ev) - min(co[i].z for i in ev) > .03:  # kaş ve göz aynı malzemede: alttaki ada gözdür
        mid = sum(co[i].z for i in ev) / len(ev); ev = {i for i in ev if co[i].z < mid}
    L = [co[i] for i in ev if co[i].x > 0] or [co[i] for i in ev]
    eye = sum(L, Vector()) / len(L)
    top = max(c.z for c in co); w = max(c.x for c in co if abs(c.z - eye.z) < .04)
    front = min(c.y for c in co if abs(c.z - eye.z) < .05); back = max(c.y for c in co if abs(c.z - eye.z) < .05)
    nose = min((c for c in co if abs(c.x) < .012 and eye.z - .07 < c.z < eye.z), key=lambda c: c.y)
    return dict(eye=eye, top=top, w=w, front=front, back=back, nose=nose.copy(), mid=(front + back) / 2)

def drape(legs, m, lo, hi, half=.165, cols=16, rows=14):
    """Pantolonun önünde düz sarkan önlük eteği. İki bacağa yumuşak geçişle bağlanır ki yürürken kumaş gibi gerilsin."""
    bm = bmesh.new(); co = [v.co for v in legs.data.vertices]; grid = []
    for r in range(rows + 1):
        z = lo + (hi - lo) * r / rows; near = [c.y for c in co if abs(c.z - z) < .03]; front = min(near) if near else front
        grid.append([bm.verts.new((half * (2 * c / cols - 1), front - .026 + .035 * (2 * c / cols - 1) ** 2, z)) for c in range(cols + 1)])
    for r in range(rows):
        for c in range(cols): bm.faces.new((grid[r][c], grid[r][c + 1], grid[r + 1][c + 1], grid[r + 1][c]))
    o = new_mesh('apron_b', bm, m, 'Hips'); g = o.vertex_groups; hip = g['Hips']; L, Rg = g.new(name='UpperLeg.L'), g.new(name='UpperLeg.R')
    for v in o.data.vertices:
        down = min(1, max(0, (hi - v.co.z) / (hi - lo))) * .8; t = min(1, max(0, .5 + v.co.x / (half * 1.6)))
        hip.add([v.index], 1 - down, 'REPLACE'); L.add([v.index], down * t, 'REPLACE'); Rg.add([v.index], down * (1 - t), 'REPLACE')
    s = o.modifiers.new('t', 'SOLIDIFY'); s.thickness = .006; s.offset = 0; apply(o); return o

def tuck(head, center, radii):
    """Şapkanın dışına taşan saçı şapkanın içine çeker."""
    for v in head.data.vertices:
        d = v.co - center
        if d.z < -.01: continue
        r = math.sqrt(sum((d[i] / radii[i]) ** 2 for i in range(3)))
        if r > .93: v.co = center + d * (.93 / r)

def fatten(parts, arm, amount):
    """Göbek, dolu gövde ve şişkin yanak."""
    B = {b.name: b.head_local.copy() for b in arm.data.bones}; belly = Vector((0, B['Abdomen'].y, B['Abdomen'].z + .03))
    for key in ('body', 'legs'):
        w = group_weights(parts[key], ['Body', 'Hips', 'Abdomen', 'Torso', 'Chest', 'UpperLeg.L', 'UpperLeg.R'])
        for v, x in zip(parts[key].data.vertices, w):
            d = v.co - belly; g = math.exp(-(d.z / .17) ** 2) * min(1, x) * amount
            v.co.x += d.x * .34 * g; v.co.y += d.y * (.62 if d.y < 0 else .22) * g
    for key, bones, piv in (('body', ['Body', 'Hips', 'Abdomen', 'Torso', 'Chest', 'Shoulder.L', 'Shoulder.R', 'Neck'], B['Torso']), ('legs', ['Body', 'Hips', 'UpperLeg.L', 'UpperLeg.R', 'LowerLeg.L', 'LowerLeg.R'], B['Hips'])):
        for v, x in zip(parts[key].data.vertices, group_weights(parts[key], bones)):
            f = min(1, x) * min(1, max(0, (B['Neck'].z + .02 - v.co.z) / .08)); wide = math.exp(-((v.co.z - B['Torso'].z) / .20) ** 2)
            if key == 'body': v.co.x += v.co.x * .20 * f * wide; v.co.y += (v.co.y - piv.y) * (.16 + .1 * wide) * f
            else: side = B['UpperLeg.L'].x * (1 if v.co.x > 0 else -1); v.co.x += (v.co.x - side) * .20 * f; v.co.y += (v.co.y - piv.y) * .20 * f
    e = face_info(parts['head'])['eye']
    for v in parts['head'].data.vertices:
        for s in (-1, 1):
            c = Vector((s * .062, e.y + .028, e.z - .066)); t = math.exp(-((v.co - c).length / .042) ** 2); v.co += Vector((s * .020, -.012, -.002)) * t * amount
        t = math.exp(-((v.co - Vector((0, e.y + .05, e.z - .135))).length / .05) ** 2); v.co += Vector((0, -.012, -.010)) * t * amount

def additions(spec, parts, arm):
    f = face_info(parts['head']); out = []; body, legs = parts['body'], parts['legs']
    bone = {b.name: b.head_local.copy() for b in arm.data.bones}
    hz, chest, hips = bone['Neck'].z, bone['Chest'], bone['Hips']
    def cmat(key, kind='cloth'):
        c = spec[key]; return mat('outfit', (.92, .92, .92)) if c == OUT else mat(kind, c)
    depth = (f['back'] - f['front']) / 2; hc = Vector((0, f['mid'], f['eye'].z + .035)); H = 'Head'
    eye, nose = f['eye'], f['nose']
    for s in (-1, 1):
        c = Vector((s * eye.x, eye.y - .001, eye.z)); shine = mat('skin', (1, 1, 1))
        out += [ball('eye', c, (.0135, .007, .0175), mat('skin', hx('2b1a14')), H, seg=16), ball('shine', c + Vector((.0045, -.0058, .0065)), (.0042, .002, .005), shine, H, seg=10)]
    if 'bandana' not in spec['add'] and 'full_mouth' not in spec['add']:
        ym = min(c.co.y for c in parts['head'].data.vertices if abs(c.co.x) < .012 and abs(c.co.z - (nose.z - .043)) < .012)
        grin = torus('mouth', Vector((0, ym - .0008, nose.z - .036)), .03, .0032, mat('skin', hx('8d3f35')), H, Quaternion((1, 0, 0), math.pi / 2), squash=(1, .42, 1.6), seg=14, ring=6, arc=.5)
        for v in grin.data.vertices: v.co.z = 2 * (nose.z - .036) - v.co.z; v.co.y += abs(v.co.x) ** 2 * 7
        grin.data.flip_normals(); out.append(grin)
    for a in spec['add']:
        if a == 'flat_cap':
            m = cmat('cap'); tuck(parts['head'], hc + Vector((0, -.012, .045)), (f['w'] * 1.02, depth * 1.08, .066))
            out += [ball('cap', hc + Vector((0, -.012, .045)), (f['w'] * 1.13, depth * 1.2, .085), m, H, Quaternion((1, 0, 0), .13), keep=lambda c: c.z > -.25),
                    ball('brim', hc + Vector((0, -depth * 1.02, .038)), (f['w'] * .8, .065, .012), m, H, Quaternion((1, 0, 0), .22))]
        elif a == 'ball_cap':
            m = cmat('cap'); tuck(parts['head'], hc + Vector((0, .004, .03)), (f['w'] * 1.1, depth * 1.12, f['top'] - hc.z - .012))
            out += [ball('cap', hc + Vector((0, .004, .03)), (f['w'] * 1.1, depth * 1.12, f['top'] - hc.z - .012), m, H, keep=lambda c: c.z > -.12),
                    ball('brim', hc + Vector((0, -depth * 1.25, .034)), (f['w'] * .82, .085, .011), m, H, Quaternion((1, 0, 0), .16)),
                    ball('button', Vector((0, hc.y + .004, f['top'] + .016)), (.01, .01, .006), m, H, seg=12)]
        elif a == 'beanie':
            m = cmat('cap'); tuck(parts['head'], hc + Vector((0, .006, .02)), (f['w'] * 1.12, depth * 1.14, f['top'] - hc.z + .02))
            out += [ball('cap', hc + Vector((0, .006, .02)), (f['w'] * 1.12, depth * 1.14, f['top'] - hc.z + .02), m, H, keep=lambda c: c.z > -.05),
                    torus('cuff', hc + Vector((0, .006, .028)), 1, .16, m, H, squash=(f['w'] * 1.08, depth * 1.1, .12))]
        elif a == 'fedora':
            m = cmat('cap'); band = mat('cloth', hx('1c1719'))
            base = hc + Vector((0, 0, .045)); tuck(parts['head'], base, (f['w'] * 1.04, depth * 1.08, .085))
            crown = ball('crown', base, (f['w'] * 1.08, depth * 1.12, .135), m, H, keep=lambda c: c.z > -.05)
            for v in crown.data.vertices:  # tepe çukuru
                t = max(0, v.co.z - base.z - .07) * max(0, 1 - abs(v.co.x) / .05); v.co.z -= t * .8
            out += [crown, torus('band', base + Vector((0, 0, .012)), 1, .05, band, H, squash=(f['w'] * 1.08, depth * 1.12, .3)),
                    ball('brim', base, (f['w'] * 1.75, depth * 1.7, .012), m, H)]
        elif a in ('glasses', 'sunglasses'):
            dark = a == 'sunglasses'; fm = mat('skin', BLACK if dark else hx('5a3a26')); y = min(f['front'], f['eye'].y) - .012
            for s in (-1, 1):
                c = Vector((s * f['eye'].x, y, f['eye'].z - .002)); rx = Quaternion((1, 0, 0), math.pi / 2)
                if dark: out.append(ball('lens', c, (.034, .006, .024), fm, H, seg=20))
                else: out.append(torus('rim', c, .027, .0032, fm, H, rx, squash=(1.08, .95, 1)))
                a0 = Vector((s * (f['eye'].x + .031), y + .002, f['eye'].z + .004)); a1 = Vector((s * (f['w'] - .004), f['mid'] - .01, f['eye'].z + .006)); d = a1 - a0
                out.append(box('arm', (a0 + a1) / 2, (.004, d.length, .007), fm, H, .0015, Vector((0, 1, 0)).rotation_difference(d)))
            out.append(box('bridge', Vector((0, y - .001, f['eye'].z + .003)), (max(.008, 2 * f['eye'].x - .05), .005, .006), fm, H, .0015))
        elif a == 'moustache':
            m = mat('skin', tuple(c * .8 for c in spec['hair']))
            for s in (-1, 1):
                out.append(ball('mou', Vector((s * .021, f['nose'].y + .017, f['nose'].z - .021)), (.028, .011, .0095), m, H, Quaternion((0, 1, 0), s * .3), seg=16))
        elif a == 'headband' or a == 'sweatband':
            m = mat('cloth', hx('e8b04a') if a == 'headband' else WHITE)
            z = f['eye'].z + (.066 if a == 'headband' else .06); ring = [v.co for v in parts['head'].data.vertices if abs(v.co.z - z) < .012]
            y0, y1, rx = min(c.y for c in ring), max(c.y for c in ring), max(abs(c.x) for c in ring)
            out.append(torus('band', Vector((0, (y0 + y1) / 2, z)), 1, .06, m, H, Quaternion((1, 0, 0), -.10), squash=(rx * .97, (y1 - y0) / 2 * .97, .26), seg=40, ring=10))
        elif a == 'bandana':
            out.append(shell(parts['head'], 'mask', lambda c, n: f['eye'].z - .115 < c.z < f['eye'].z - .022 and n.z > -.75, .007, mat('cloth', hx('8e2f2f')), z=(f['eye'].z - .115, f['eye'].z - .022)))
        elif a == 'full_mouth':  # çiğnerken büzülmüş dudak
            ym = min(v.co.y for v in parts['head'].data.vertices if abs(v.co.x) < .015 and abs(v.co.z - (nose.z - .04)) < .014); lip = mat('skin', hx('b9685a'))
            out += [ball('lip1', Vector((0, ym - .002, nose.z - .033)), (.019, .010, .0068), lip, H, seg=16), ball('lip2', Vector((0, ym - .001, nose.z - .045)), (.0165, .010, .0068), lip, H, seg=16),
                    ball('crumb', Vector((.017, ym - .004, nose.z - .049)), (.0032, .003, .0028), mat('skin', hx('e0b060')), H, seg=8)]
        elif a == 'belt':
            z = hips.z + .012; out.append(shell(legs, 'belt', lambda c, n: z < c.z < z + .034 and abs(c.x) < .165, .003, mat('skin', hx('1c1614')), .006, x=(-.165, .165), z=(z, z + .034)))
            y = min(v.co.y for v in legs.data.vertices if abs(v.co.z - z - .017) < .03 and abs(v.co.x) < .03)
            out.append(box('buckle', Vector((0, y - .018, z + .017)), (.044, .008, .034), mat('skin', hx('d2ab55')), 'Hips', .004))
        elif a == 'buttons':
            for k in range(4):
                z = hips.z + .10 + k * .075; near = [v.co.y for v in body.data.vertices if abs(v.co.z - z) < .025 and abs(v.co.x) < .025]
                if near: out.append(ball('btn', Vector((0, min(near) - .001, z)), (.0065, .003, .0065), mat('skin', hx('efe3c4')), 'Torso' if k > 1 else 'Abdomen', seg=10))
        elif a == 'pastry':  # sol elde peçete + börek (T duruşunda avuç aşağı bakar)
            p = bone['Wrist.L'] + Vector((.125, -.030, -.050)); W = 'Wrist.L'; nap = mat('cloth', hx('fbf8f0'))
            n1 = ball('nap', p, (.074, .070, .040), nap, W, seg=20)
            for i, v in enumerate(n1.data.vertices): v.co += (v.co - p).normalized() * .010 * math.sin(i * 2.4)
            out += [n1, ball('borek', p + Vector((.004, -.055, -.010)), (.052, .062, .034), mat('skin', hx('d9963f')), W, Quaternion((0, 0, 1), .15), seg=20),
                    ball('susam', p + Vector((.004, -.075, -.034)), (.026, .024, .010), mat('skin', hx('f3d58e')), W, seg=10)]
        elif a == 'stubble':
            parts['head']['stubble'] = 1
        elif a == 'chain':
            out.append(torus('chain', Vector((0, chest.y - .055, hz - .075)), .085, .0055, mat('skin', hx('e0a93b')), 'Chest', Quaternion((1, 0, 0), .95), squash=(1, 1.15, 1)))
        elif a == 'scarf':
            m = cmat('scarf')
            out += [torus('scarf', bone['Neck'] + Vector((0, -.004, .012)), .068, .025, m, 'Neck', Quaternion((1, 0, 0), .15), squash=(1.05, 1, .95)),
                    ball('tail', bone['Neck'] + Vector((.035, -.098, -.075)), (.027, .013, .085), m, 'Chest', Quaternion((1, 0, 0), -.12))]
        elif a == 'apron':
            m = cmat('apron'); lo, hi = hips.z - .30, hz - .155
            waist = hips.z + .14; ym = bone['Torso'].y
            out.append(shell(body, 'apron_t', lambda c, n: abs(c.x) < .098 and waist < c.z < hi and c.y < ym - .02, .013, m, x=(-.098, .098), z=(waist, hi)))
            out.append(shell(body, 'apron_m', lambda c, n: abs(c.x) < .15 and lo < c.z < waist and c.y < ym, .016, m, x=(-.15, .15), y=(ym,), z=(waist,)))
            if spec['legs'][0] == 'casual': out.append(drape(legs, m, lo, waist + .01))
            else: out.append(shell(legs, 'apron_b', lambda c, n: lo < c.z and c.y < ym and abs(c.x) < .19, .02, m, x=(-.19, .19), y=(ym,), z=(lo,)))
            out.append(shell(body, 'tie', lambda c, n: waist - .012 < c.z < waist + .016 and abs(c.x) < .2, .022, m, z=(waist - .012, waist + .016)))
            for s in (-1, 1):
                out.append(shell(body, 'neck', lambda c, n, s=s: .062 < s * c.x < .086 and hi - .01 < c.z and n.z > -.2, .012, m, x=(s * .062, s * .086), z=(hi - .01,)))
        elif a == 'vest':
            out.append(shell(body, 'vest', lambda c, n: hips.z - .06 < c.z < hz - .02 and abs(c.x) < .138 and not (c.y < bone['Torso'].y and abs(c.x) < .035), .012, cmat('vest'), x=(-.138, -.035, .035, .138), y=(bone['Torso'].y,), z=(hips.z - .06, hz - .02)))
            out.append(shell(body, 'reflect', lambda c, n: hips.z + .15 < c.z < hips.z + .19 and abs(c.x) < .138 and not (c.y < bone['Torso'].y and abs(c.x) < .035), .02, mat('cloth', hx('e8d27a')), .003, x=(-.138, -.035, .035, .138), y=(bone['Torso'].y,), z=(hips.z + .15, hips.z + .19)))
        elif a == 'blazer':  # önü açık ceket: göbeğin iki yanına düşer
            ty = bone['Torso'].y; cloth = mat('cloth', hx('d9c6a3')); lo, hi = hips.z - .05, hz - .012; wr = bone['Wrist.L'].x - .035
            def keep(c, n):
                if abs(c.x) > wr or not lo < c.z < hi + .05: return False
                return not (c.y < ty and abs(c.x) < .062)
            j = shell(body, 'blazer', keep, .014, cloth, .007, x=(-wr, -.062, .062, wr), y=(ty,), z=(lo,)); out.append(j)
            for s in (-1, 1):  # yaka
                rows = []
                for k in range(9):
                    t = k / 8; z = hi - .012 - t * .27; near = [v.co for v in j.data.vertices if abs(v.co.z - z) < .03 and .055 < s * v.co.x < .10 and v.co.y < ty]
                    y = min(v.y for v in near) if near else ty; w = .052 * math.sin(math.pi * min(1, .28 + t * .72)) + .004; rows.append(((s * .060, y - .007, z), (s * (.060 + w), y - .004, z + .016)))
                bm = bmesh.new(); vs = [[bm.verts.new(q) for q in r] for r in rows]
                for q, r in zip(vs, vs[1:]): bm.faces.new((q[0], q[1], r[1], r[0]) if s > 0 else (q[1], q[0], r[0], r[1]))
                lap = new_mesh('lapel', bm, mat('cloth', hx('c9b48d')), 'Chest'); m = lap.modifiers.new('t', 'SOLIDIFY'); m.thickness = .008; m.offset = 0; apply(lap); out.append(lap)
            p = j.data.vertices
            out.append(box('pocket', Vector((-.115, min(v.co.y for v in p if abs(v.co.x + .115) < .02 and abs(v.co.z - chest.z + .07) < .03) - .004, chest.z - .07)), (.05, .008, .014), mat('cloth', hx('fbf8f0')), 'Chest', .003))
        elif a == 'stripes':
            y = bone['UpperLeg.L'].y
            for q in (-1, 1):
                for d in (-.017, .009):
                    out.append(shell(legs, 'str', lambda c, n, q=q, d=d: q * n.x > .3 and q * c.x > .05 and y + d < c.y < y + d + .009, .003, mat('cloth', WHITE), .002, y=(y + d, y + d + .009)))
        elif a == 'backpack':
            m = cmat('pack'); back = max(v.co.y for v in body.data.vertices if abs(v.co.z - chest.z) < .08 and abs(v.co.x) < .08)
            out += [box('bp', Vector((0, back + .065, chest.z - .1)), (.27, .14, .37), m, 'Torso', .05), box('bp2', Vector((0, back + .145, chest.z - .165)), (.2, .06, .17), m, 'Torso', .025)]
            for s in (-1, 1):
                out.append(shell(body, 'strap', lambda c, n, s=s: .075 < s * c.x < .108 and chest.z - .2 < c.z and (c.y < bone['Torso'].y or c.z > hz - .10), .012, m, x=(s * .075, s * .108), y=(bone['Torso'].y,), z=(chest.z - .2, hz - .10)))
        else: raise RuntimeError('bilinmeyen ek: ' + a)
    return out, f

def join(objs, arm, name):
    for o in objs:
        for s in o.material_slots: assert s.material.get('kind'), (o.name, s.material.name)
    with bpy.context.temp_override(active_object=objs[0], object=objs[0], selected_objects=objs, selected_editable_objects=objs): bpy.ops.object.join()
    o = objs[0]; o.name = name; o.data.name = name
    for m in list(o.modifiers): o.modifiers.remove(m)
    # Kullanılmayan yuvaları at, yüzleri türe göre üç yuvada topla (pişirmeden sonra).
    return o

def paint(o, face, stubble):
    """Köşe başına çarpan: yanak/burun/kulak pembesi, sakal gölgesi, aşağı doğru hafif koyulaşma."""
    me = o.data; att = me.color_attributes.new('shade', 'FLOAT_COLOR', 'POINT')
    skin = set()
    for p in me.polygons:
        m = me.materials[p.material_index]
        if m['kind'] == 'skin' and tuple(m['rgb']) == SKIN: skin.update(p.vertices)
    e, n = face['eye'], face['nose'] if face else (None, None)
    for v in me.vertices:
        c = Vector((1, 1, 1)); k = .90 + .10 * min(1, max(0, v.co.z / HEIGHT)); c *= k
        if v.index in skin and v.co.z > e.z - .2:
            pink = 0
            for q, r, s in ((Vector((e.x * 1.15, e.y, e.z - .045)), .028, .8), (Vector((-e.x * 1.15, e.y, e.z - .045)), .028, .8), (n, .016, .6),
                            (Vector((face['w'], face['mid'], e.z - .01)), .03, .5), (Vector((-face['w'], face['mid'], e.z - .01)), .03, .5)):
                pink += s * math.exp(-((v.co - q).length / r) ** 2 * .7)
            pink = min(1, pink); c = Vector((c.x, c.y * (1 - .22 * pink), c.z * (1 - .24 * pink)))
            if stubble and v.co.z < e.z - .045 and v.co.y < face['mid']:
                t = min(1, (e.z - .045 - v.co.z) / .02) * .28; c *= 1 - t
        att.data[v.index].color = (*c, 1)

def bake(o, path, size):
    if '--fast' in sys.argv: size = 128
    me = o.data
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name='UVMap')
    for x in bpy.context.scene.objects: x.select_set(x == o)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.004, area_weight=.2); bpy.ops.object.mode_set(mode='OBJECT')
    img = bpy.data.images.new('bake', size, size)
    for m in {s.material for s in o.material_slots}:
        m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
        out, em, ao, vc = N('ShaderNodeOutputMaterial'), N('ShaderNodeEmission'), N('ShaderNodeAmbientOcclusion'), N('ShaderNodeVertexColor')
        vc.layer_name = 'shade'; ao.inputs['Distance'].default_value = .12; ao.samples = 8
        noise = N('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 9 if m['kind'] != 'skin' else 25; noise.inputs['Detail'].default_value = 4
        coord = N('ShaderNodeTexCoord'); L(coord.outputs['Object'], noise.inputs['Vector'])
        def ramp(src, lo, hi):
            r = N('ShaderNodeMapRange'); r.inputs['To Min'].default_value = lo; r.inputs['To Max'].default_value = hi; L(src, r.inputs['Value']); return r.outputs[0]
        def mul(a, b):
            x = N('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; L(a, x.inputs[6]); L(b, x.inputs[7]); return x.outputs[2]
        rgb = N('ShaderNodeRGB'); rgb.outputs[0].default_value = (*[c ** 2.2 for c in m['rgb']], 1)
        g = nt.nodes.new('ShaderNodeValToRGB'); g.color_ramp.elements[0].color = (.50, .38, .36, 1); g.color_ramp.elements[1].color = (1, 1, 1, 1); L(ao.outputs['AO'], g.inputs[0])
        amp = .10 if m['kind'] != 'skin' else .04
        c = mul(mul(mul(rgb.outputs[0], vc.outputs['Color']), g.outputs[0]), ramp(noise.outputs[0], 1 - amp, 1 + amp))
        L(c, em.inputs[0]); L(em.outputs[0], out.inputs[0])
        t = N('ShaderNodeTexImage'); t.image = img; nt.nodes.active = t
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 6; sc.cycles.use_denoising = False
    sc.render.bake.margin = 6; sc.render.bake.use_selected_to_active = False
    bpy.ops.object.bake(type='EMIT')
    img.filepath_raw = path; img.file_format = 'PNG'; img.save()
    return img

def slots(o, img, kinds=('outfit', 'cloth', 'skin')):
    """Yüzleri üç yuvada toplar; Unity malzemeleri bu adlarla eşler."""
    me = o.data; kind = [m['kind'] for m in me.materials]; per = [kind[p.material_index] for p in me.polygons]
    used = [k for k in kinds if k in per]; me.materials.clear()
    for k in used:
        m = bpy.data.materials.new('CH_' + k); m.use_nodes = True; b = principled(m); b.inputs['Roughness'].default_value = .85 if k != 'skin' else .6
        t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img; m.node_tree.links.new(t.outputs[0], b.inputs['Base Color']); me.materials.append(m)
    me.polygons.foreach_set('material_index', [used.index(k) for k in per]); me.update()
    if 'shade' in me.color_attributes: me.color_attributes.remove(me.color_attributes['shade'])

def build(name, outdir):
    spec = SPECS[name]; cache = {}; parts = {}
    arm, base, actions = load(spec['body'][0]); cache[spec['body'][0]] = base
    for part in ('head', 'body', 'legs', 'feet'):
        src, table = spec[part]
        if src not in cache:
            a2, p2, act2 = load(src); cache[src] = p2
            for q in p2.values():  # farklı duruşla gelen iskelet: parça ana iskeletin duruşuna taşınır
                bn = {'head': 'Head', 'body': 'Chest', 'legs': 'Hips', 'feet': 'Root'}[next(k for k, v in p2.items() if v == q)]
                q.data.transform(arm.data.bones[bn].matrix_local @ a2.data.bones[bn].matrix_local.inverted())
            bpy.data.objects.remove(a2)
            for a in act2.values(): bpy.data.actions.remove(a)
        o = cache[src][part].copy(); o.data = o.data.copy(); bpy.context.scene.collection.objects.link(o); parts[part] = o
        t = dict(table)
        if '*hair' in t: t = {}
        if part == 'body' and 'bodyall' in spec:
            dark = {}
            for s in o.material_slots:
                rgb = principled(s.material).inputs['Base Color'].default_value; dark[s.material.name] = sum(rgb[:3])
            for n, v in dark.items():
                if not n.lower().startswith('skin'): t[n] = spec['bodyall']['vest'] if v < .4 else spec['bodyall']['shirt']
        recolor(o, t, part, spec['hair'])
        for m in list(o.modifiers): o.modifiers.remove(m)
    drop([x for p in cache.values() for x in p.values()])
    B = {b.name: b.head_local.copy() for b in arm.data.bones}
    swell(parts['head'], arm, ['Head'], B['Head'] - Vector((0, 0, .02)), HEAD_SCALE)
    for s in 'LR':
        swell(parts['body'], arm, ['Wrist.' + s] + ['%s%d.%s' % (f, i, s) for f in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb') for i in range(1, 5)], B['Wrist.' + s], HAND_SCALE)
    for o in parts.values(): smooth(o)
    if spec.get('belly'): fatten(parts, arm, spec['belly'])
    print('BAŞ', name, [tuple(round(x, 3) for x in (min(v.co[i] for v in parts['head'].data.vertices), max(v.co[i] for v in parts['head'].data.vertices))) for i in range(3)], 'göz', [round(x, 3) for x in face_info(parts['head'])['eye']], [s.material.name for s in parts['head'].material_slots])
    extra, face = additions(spec, parts, arm); sink(parts)
    stub = 'stubble' in spec['add']
    o = join(list(parts.values()) + extra, arm, 'Body'); paint(o, face, stub)
    img = bake(o, os.path.join(outdir, 'CH_%s.png' % name), 1024); slots(o, img)
    k = HEIGHT / max(v.co.z for v in o.data.vertices if True) * spec.get('scale', 1)
    if 'fedora' in spec['add'] or 'ball_cap' in spec['add']: k = spec.get('scale', 1) * HEIGHT / (face['top'] + .01)
    mx = Matrix.Scale(k, 4); o.data.transform(mx); arm.data.transform(mx)
    for a in actions.values():
        for fc in curves(a):
            if fc.data_path.endswith('.location'): scale_curve(fc, k)
    arm.name = 'Rig'; o.parent = arm; o.modifiers.new('arm', 'ARMATURE').object = arm
    print('KARAKTER', name, 'tri', sum(len(p.vertices) - 2 for p in o.data.polygons), 'boy', round(max(v.co.z for v in o.data.vertices), 3), 'klip', sorted(actions))
    return arm, o, actions

def strip_local_paths(path):
    """Blender STRIP modunda bile dokunun tam yolunu yazar; bilgisayara özel klasör aynı uzunlukta göreli yola çevrilir."""
    with open(path, 'rb') as f: data = f.read()
    clean = re.sub(rb'[A-Za-z]:[\\/](?:[\w .~-]+[\\/])*(?=\w+\.png)', lambda m: (b'.//' if len(m.group()) % 2 else b'./').ljust(len(m.group()), b'?').replace(b'??', b'./'), data)
    if clean != data:
        with open(path, 'wb') as f: f.write(clean)

def export(path, objs, anim):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             add_leaf_bones=False, bake_anim=anim, bake_anim_use_all_actions=anim, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=.3, mesh_smooth_type='FACE', use_mesh_modifiers=False, path_mode='STRIP', armature_nodetype='NULL')
    strip_local_paths(path)

def limb(bm, points, radii, flat=1.0, seg=18):
    """Noktalar boyunca yuvarlak uçlu uzuv (parmak, kol)."""
    for (a, b), (ra, rb) in zip(zip(points, points[1:]), zip(radii, radii[1:])):
        a, b = Vector(a), Vector(b); q = Vector((0, 0, 1)).rotation_difference(b - a).to_matrix().to_4x4()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=ra, radius2=rb, depth=(b - a).length, matrix=Matrix.Translation((a + b) / 2) @ q)
    for p, r in zip(points, radii): bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=r, matrix=Matrix.Translation(p))

def clay(name, bm, material, voxel=.0030, relax=5):
    """Üst üste binen parçaları tek kil yüzeyine çevirir."""
    o = new_mesh(name, bm, material, 'Root')
    r = o.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = voxel; r.use_smooth_shade = True
    s = o.modifiers.new('s', 'SMOOTH'); s.factor = .5; s.iterations = relax
    apply(o)
    bm = bmesh.new(); bm.from_mesh(o.data); left = set(bm.verts); parts = []  # içeride kalan boşlukların yüzeyi atılır
    while left:
        stack = [left.pop()]; part = list(stack)
        while stack:
            for e in stack.pop().link_edges:
                for v in e.verts:
                    if v in left: left.remove(v); stack.append(v); part.append(v)
        parts.append(part)
    parts.sort(key=len, reverse=True)
    bmesh.ops.delete(bm, geom=[v for q in parts[1:] for v in q], context='VERTS'); bm.to_mesh(o.data); bm.free()
    o.data.materials.clear(); o.data.materials.append(material)
    for p in o.data.polygons: p.use_smooth = True; p.material_index = 0
    if not o.vertex_groups: o.vertex_groups.new(name='Root')
    return o

def hands(outdir):
    """Birinci şahıs sağ el: yumruk ve tutuş (tombul, kil gibi). Sol el Unity'de aynalanır.
    Bilek merkezde, parmaklar ileri (-Y), el sırtı yukarı (+Z), başparmak +X tarafında."""
    skin, cuff, nail = mat('skin', SKIN), mat('cloth', WHITE), mat('skin', (1.0, .80, .71)); made = []
    X, R = (.0325, .0108, -.0112, -.0318), (.0128, .0132, .0126, .0112)
    for pose in ('Fist', 'Grip'):
        bm = bmesh.new(); knuckles = []
        limb(bm, [(0, .25, -.004), (0, .10, -.001), (0, .012, 0), (0, -.02, 0)], [.040, .036, .0275, .028], seg=28)
        for x in (.022, .007, -.008, -.022): limb(bm, [(x * .8, -.012, -.002), (x * 1.25, -.09, -.001)], [.021, .020])
        for i, (x, r) in enumerate(zip(X, R)):
            k = (.0, .004, .001, -.006)[i]
            if pose == 'Fist': pts = [(x, -.088 - k, .009), (x, -.120 - k, -.004), (x * .98, -.118 - k, -.037), (x * .95, -.078, -.043), (x * .9, -.060, -.026)]
            else: pts = [(x, -.090 - k, .007), (x * 1.18, -.128 - k * 2, .006), (x * 1.24, -.160 - k * 2.5, -.012), (x * 1.18, -.172 - k * 2.5, -.040)]
            limb(bm, pts, [r * 1.10, r * 1.08, r * 1.02, r * .96, r * .9][:len(pts)]); knuckles.append(Vector(pts[1] if pose == 'Fist' else pts[0]))
        if pose == 'Fist': th = [(.026, -.018, -.008), (.046, -.060, -.022), (.040, -.098, -.044), (.008, -.108, -.060)]
        else: th = [(.026, -.018, -.008), (.052, -.052, -.020), (.066, -.088, -.032), (.060, -.118, -.040)]
        limb(bm, th, [.0205, .0165, .0145, .0128])
        o = clay('Hand_' + pose, bm, skin); extra = []
        d = Vector(th[3]) - Vector(th[2]); out = Vector((.35, -.45, -.75)) if pose == 'Fist' else Vector((.75, -.1, .65)); n = (out - d.normalized() * out.dot(d.normalized())).normalized()
        q = Matrix((d.normalized(), n.cross(d.normalized()), n)).transposed().to_quaternion()
        extra.append(ball('nail', Vector(th[3]) + n * .0112 + d.normalized() * .002, (.0085, .0068, .0026), nail, 'Root', q, seg=16))
        # Kıvrılmış gömlek kolu
        bm = bmesh.new(); prof = [(.108, .0465), (.103, .0500), (.106, .0535), (.116, .0550), (.135, .0545), (.142, .0520), (.144, .0490), (.150, .0485), (.260, .0520)]; rings = []
        for y, r in prof: rings.append([bm.verts.new((r * math.cos(a), y, r * .95 * math.sin(a) - .002)) for a in [2 * math.pi * k / 40 for k in range(40)]])
        for a, b in zip(rings, rings[1:]):
            for k in range(40): bm.faces.new((a[k], a[(k + 1) % 40], b[(k + 1) % 40], b[k]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); extra.append(new_mesh('sleeve', bm, cuff, 'Root'))
        o = join([o] + extra, None, 'Hand_' + pose); o.vertex_groups.clear()
        paint(o, dict(eye=Vector((9, 9, 9)), nose=Vector((9, 9, 9)), w=9, mid=9), False)
        for v, c in zip(o.data.vertices, o.data.color_attributes['shade'].data):
            t = min(1, sum(math.exp(-((v.co - k).length / .015) ** 2) for k in knuckles)) if v.co.y < .1 else 0; r = c.color; c.color = (r[0], r[1] * (1 - .15 * t), r[2] * (1 - .18 * t), 1)
        for x in made: x.hide_render = True  # aynı noktada duran öteki el gölge düşürmesin
        img = bake(o, os.path.join(outdir, 'CH_hand_%s.png' % pose.lower()), 1024); slots(o, img); made.append(o)
        print('EL', pose, 'tri', sum(len(p.vertices) - 2 for p in o.data.polygons))
    for x in made: x.hide_render = False
    return made

def preview(path, shots):
    sc = bpy.context.scene; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (1, .93, .85, 1); bg.inputs[1].default_value = .55
    for rot, e in (((.9, .1, .5), 2.6), ((1.0, 0, -1.2), .8)):
        l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.angle = .2; l.rotation_euler = rot; sc.collection.objects.link(l)
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; sc.view_settings.view_transform = 'Standard'
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = True
    for tag, loc, tgt, fov, res in shots:
        c.location = loc; c.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(fov)
        sc.render.resolution_x, sc.render.resolution_y = res; sc.render.filepath = path.replace('.png', tag + '.png'); bpy.ops.render.render(write_still=True)

if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; name, outdir = args[0], os.path.abspath(args[1]); os.makedirs(outdir, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30
    if name == 'hands':
        made = hands(outdir)
        if '--preview' in args:
            made[1].location.x = .32
            preview(args[args.index('--preview') + 1], [('_alt', (.30, -.45, -.22), (0, -.07, -.01), 28, (560, 560)), ('', (.16, .42, .30), (.16, -.06, -.01), 50, (900, 560)), ('_yan', (.45, -.30, .16), (.0, -.05, 0), 34, (700, 560))]); made[1].location.x = 0
        export(os.path.join(outdir, 'CH_hands.fbx'), made, False); sys.exit()
    arm, o, actions = build(name, outdir)
    for clip, a in actions.items(): a.name = clip
    if '--preview' in args:
        png = args[args.index('--preview') + 1]
        t = next(m for m in o.data.materials if m.name.startswith('CH_outfit')) if any(m.name.startswith('CH_outfit') for m in o.data.materials) else None
        if t:
            b = principled(t); tex = next(n for n in t.node_tree.nodes if n.type == 'TEX_IMAGE'); x = t.node_tree.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'
            x.inputs[0].default_value = 1; x.inputs[7].default_value = (*[c ** 2.2 for c in hx('6f93b8')], 1); t.node_tree.links.new(tex.outputs[0], x.inputs[6]); t.node_tree.links.new(x.outputs[2], b.inputs['Base Color'])
        arm.animation_data_create(); a = actions['Idle']; arm.animation_data.action = a
        if a.slots: arm.animation_data.action_slot = a.slots[0]
        bpy.context.scene.frame_set(10)
        preview(png, [('', (-1.0, -3.2, 1.35), (0, 0, .9), 34, (420, 640)), ('_yuz', (-.35, -.95, 1.62), (0, 0, 1.56), 30, (420, 420))])
        arm.animation_data.action = None
        for b in arm.pose.bones: b.matrix_basis = Matrix()
    if not arm.animation_data: arm.animation_data_create()  # yoksa FBX'e klip yazılmaz
    export(os.path.join(outdir, 'CH_%s.fbx' % name), [arm, o], True)
