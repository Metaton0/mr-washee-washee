"""Karakterleri heykelden üretir (#191): yüksek ayrıntılı yüzey -> oyun mesh'i + pişmiş renk ve normal dokusu + iskelet + klipler.

  blender -b --factory-startup -P character_sculpt.py -- <id> <çıktı klasörü> [--on-izleme <klasör>] [--hizli]
--hizli: doku pişirmeden yüksek ayrıntılı heykeli render eder (şekil denemesi). İskelet ve klipler glb/casual.glb'den (Quaternius, CC0).
"""
import sys, os, math, time, types
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from sculpt import *
import heads, people, bodies, wardrobe, cast, portrait, portraits, weave
from people import FACES
from bodies import Fig, joints, AX_Z, BODY
from wardrobe import flat

old = types.ModuleType('character_build'); old.__file__ = os.path.join(HERE, 'character_build.py')
exec(compile(open(old.__file__, encoding='utf-8').read(), old.__file__, 'exec'), old.__dict__)
HEAD = V(0, .043, 1.587); TEX = 2048
BUMP = {'cotton': (900, .10), 'twill': (700, .16), 'tweed': (420, .30), 'knit': (330, .45), 'terry': (520, .35), 'leather': (260, .12), 'skin': (420, .05), 'hair': (300, .08), 'felt': (600, .12), 'none': (0, 0), 'metal': (0, 0), 'satin': (900, .05)}
GLOSS = {'cotton': .14, 'tweed': .09, 'hair': .38, 'metal': .75, 'gloss': .70, 'glass': .85, 'knit': .08, 'terry': .08, 'felt': .12, 'satin': .45}

class Part:
    def __init__(self, name, hi, paint, weave, gloss, rule, tris, uv, slot, vcol=None, pos0=None, back=None, lo0=None, tone=None, relief=None, ramp=None): self.__dict__.update(locals())  # pos0: kafesle bükülmeden önceki yer (boya), back: bükülmüş -> eski yer (ağırlık)
    def paint_at(self): return self.pos0 if self.pos0 is not None else coords(self.hi.data)

def whiten(c): v = np.asarray(c, float) @ np.array([.3, .59, .11]); return np.repeat(clamp(.90 * v / .612, 0, 1)[:, None], 3, 1)

def portrait_parts(name, fig):
    """#194 yüzü: portraits.py'nin kurduğu parçalar gövdenin üstüne yerleşir."""
    K = portraits.MADE[name](); k = fig.b['head']; off = HEAD + V(0, 0, fig.b['neck_up']); fig.head_at = lambda *p: off + k * V(*p); mx = Matrix.Translation((off[0], -off[1], off[2])) @ Matrix.Scale(k, 4); out = []
    def loc(fn): return lambda x, f, z: fn(x / k, (f - off[1]) / k, (z - off[2]) / k)
    for q in K.parts:
        for o in (q['hi'], q['lo']):
            if o: o.data.transform(mx)
        tint = name == 'employee' and q['name'] == 'cap'; paint = loc(q['paint'])  # çalışanın şapkası host'un verdiği renge boyanır: beyaz pişer
        out.append(Part(q['name'], q['hi'], (lambda p: lambda x, f, z: whiten(p(x, f, z)))(paint) if tint else paint, q['weave'], q['gloss'], q['rule'], q['tris'], q['uv'], 'outfit' if tint else 'cloth', lo0=q['lo'], tone=q['tone'], relief=q['relief'] or (weave.clay() if q['weave'] == 'skin' else None)))
    P = K.P; mz = P['mouth'][1]; P.update(mouth_z=mz, mouth_f=float(K.R.front(0., mz)) + .004); fig.eyes = {s: fig.head_at(*e.c) for s, e in zip('LR', K.eyes)}; return out, P, fig.eyes['L']

def head_parts(name, fig):
    if name in portraits.MADE: return portrait_parts(name, fig)
    Q = FACES[name]; F, P = heads.head(Q['face']); S = heads.Scalp(P); up = fig.b['neck_up']; off = HEAD + V(0, 0, up); k = fig.b['head']; out = []; cage = heads.Cage(P, Q.get('cage')); fig.cage = cage; fig.head_at = lambda *p: off + k * V(*[float(v[0]) for v in cage(*[np.array([q]) for q in p])])
    def place(o, flat_=False):
        x, f, z = coords(o.data); p0 = tuple((v * k + d).astype(np.float32) for v, d in zip((x, f, z), off)); x, f, z = cage(x, f, z, flat_); o.data.vertices.foreach_set('co', np.stack([off[0] + k * x, -(off[1] + k * f), off[2] + k * z], 1).astype(np.float32).ravel()); o.data.update(); return p0 if cage.on else None
    def back(x, f, z): return tuple(v * k + d for v, d in zip(cage.inverse(*((v - d) / k for v, d in zip((x, f, z), off))), off))
    def loc(fn): return lambda x, f, z: fn(x / k, (f - off[1]) / k, (z - off[2]) / k)
    def put(n, field, paint, weave, gloss, rule, tris, uv, slot='cloth'):
        o = to_object(n, field); p0 = place(o, n in ('frame', 'lens')); out.append(Part(n, o, loc(paint), weave, gloss, rule, tris, uv, slot, pos0=p0, back=back if cage.on else None)); return o
    put('baş', F, lambda x, f, z: heads.face_paint(P, x, f, z, Q['skin'], Q.get('lips', tuple(np.array(Q['skin']) * (.84, .62, .60))), Q.get('blush', .5), Q.get('stubble'), Q.get('freckles', 0), Q.get('lash', .35)), 'skin', .32, 'head', 7200, 1.75)
    E, paint, c = heads.eyeball(P, Q['iris']); L, _ = heads.eyelid(P); eye = fig.head_at(*c)
    for s, side in ((1, 'L'), (-1, 'R')):
        for n, field, fn, g, t in (('göz', E, paint, .80, 260), ('kapak', L, lambda x, f, z: np.tile(np.array(Q['skin']) * (.95, .82, .80), (len(x), 1)), .3, 200)):
            o = to_object(n + side, field); 
            if s < 0: o.data.transform(Matrix.Translation((-2 * c[0], 0, 0)))
            p0 = place(o); fn2 = (lambda fn, s: lambda x, f, z: fn(x if s > 0 else x + 2 * c[0], f, z))(fn, s); out.append(Part(n + side, o, loc(fn2), 'none', g, ('Eye.' if n == 'göz' else 'Lid.') + side, t, 1.6 if n == 'göz' else 1., 'cloth', pos0=p0, back=back if cage.on else None))
    pal = {'plaid_cap': wardrobe.cap_plaid(hx_('5e5453'), [(hx_('8c4a48'), 1, .10, 0), (hx_('b9aca4'), 1, .05, .5), (hx_('2c292c'), 1, .16, .28)], .034), 'polka': wardrobe.dots(hx_('b3262b'), hx_('f3e8da'), .0200, .0043, lambda x, f, z: (np.arctan2(x, .7 * z + .05) * .11, f * .8 - z * .5)), 'bandana': (wardrobe.bandana_paint, 'cotton', .15), 'OUTFIT': flat((.90, .90, .90), 'twill', .16)} | ({k: v(wardrobe) for k, v in cast.HAT.items()} if name in cast.NEW else {})
    for group in (people.hair(name, S, P), people.headgear(name, S, P)):
        for n, (field, col, kind) in group.items():
            p, w, g = pal[col] if isinstance(col, str) else flat(col, kind if kind in BUMP else 'none', GLOSS.get(kind, .15), .10 if kind == 'hair' else .05)
            if kind == 'hair': g = .36
            put(n, field, p, w, GLOSS.get(kind, g) if not isinstance(col, str) else g, 'jaw' if n in ('mask', 'sakal') else 'headall', {'sakal': 2600, 'tie': 200, 'hair': cast.HAIR_TRIS[name] if name in cast.NEW else 6200 if name in ('student', 'housewife', 'old_man') else 4800 if name in ('employee', 'neighbour') else 2600, 'brows': 420, 'stache': 700, 'frame': 1500, 'lens': 160, 'cap': 1900, 'band': 420, 'mask': 1700}[n], 1.25, 'outfit' if col == 'OUTFIT' else 'cloth')
    return out, P, eye

hx_ = people.hx; CLOTH = weave.CLOTH

def weights(rule, x, f, z, fig, P, name):
    """Kemik ağırlıkları: T-pozundaki yere göre hesaplanır."""
    W = {}; n = len(x); sw = fig.b['sw']; ds = fig.ds; ax = np.abs(x); L = x > 0; k = fig.b['head']; hz = (z - HEAD[2] - fig.b['neck_up']) / k; hf = (f - HEAD[1]) / k
    def add(bone, w): W[bone] = W.get(bone, 0) + w
    def sided(bone, w): add(bone + '.L', w * L); add(bone + '.R', w * ~L)
    if rule.startswith(('Eye.', 'Lid.')): add(rule, np.ones(n)); return W
    if rule in ('head', 'jaw', 'headall'):
        if rule == 'headall' and name in ('neighbour',) + cast.LOOSE: low = sstep(-.02, -.09, hz) * .45; add('Head', 1 - low); add('Neck', low); return W
        if rule == 'headall': add('Head', np.ones(n)); return W
        neck = sstep(-.005, -.050, hz + .30 * np.maximum(.02 - hf, 0) * (hz < .05)); chest = sstep(-.075, -.135, hz); mz = P['mouth_z']
        jaw = sstep(.012, -.006, hz - mz + .30 * np.maximum(.075 - hf, 0) * 1.) * sstep(.015, .055, hf) * (1 - neck)
        if rule == 'jaw': jaw = jaw * .7
        add('Jaw', jaw * (1 - neck)); add('Head', (1 - jaw) * (1 - neck)); add('Neck', neck * (1 - chest)); add('Chest', neck * chest); return W
    if rule == 'arm':  # açık kol + el: bilekten sonrası el kuralı
        H, U = weights('hand', x, f, z, fig, P, name), weights('upper', x, f, z, fig, P, name); t = sstep(.568 + ds - .030, .568 + ds - .004, ax)
        for d, q in ((H, t), (U, 1 - t)):
            for b, w in d.items(): add(b, w * q)
        return W
    if rule == 'hand':
        J = joints(fig); left = np.ones(n); P3 = np.stack([ax, f, z], 1)
        best = np.full(n, 9.); own = np.zeros(n, int); names = ['Index', 'Middle', 'Ring', 'Pinky', 'Thumb']; t_all = {}
        for i, nm in enumerate(names):
            pts = J[nm]; d = np.full(n, 9.); pos = np.zeros(n); acc = 0.
            for a, b in zip(pts, pts[1:]):
                a, b = np.array(a), np.array(b); ab = b - a; l = np.linalg.norm(ab); t = (P3 - a) @ ab / l; q = np.linalg.norm(P3 - a - np.clip(t / l, 0, 1)[:, None] * ab, axis=1); m = q < d; pos = np.where(m, acc + t, pos); d = np.where(m, q, d); acc += l
            t_all[nm] = pos; m = d < best; best = np.where(m, d, best); own = np.where(m, i, own)
        palm = np.zeros(n)
        for i, nm in enumerate(names):
            m = own == i; pts = J[nm]; seg = np.cumsum([0] + [np.linalg.norm(np.array(b) - np.array(a)) for a, b in zip(pts, pts[1:])]); t = t_all[nm]; b0 = sstep(-.010, .007, t); prev = b0 * m; palm += (1 - b0) * m
            idx = [2, 3, 4] if nm != 'Thumb' else [2, 3]
            for j, bi in enumerate(idx):
                nxt = sstep(seg[j + 1] - .006, seg[j + 1] + .006, t) * m if j + 1 < len(idx) else np.zeros(n); sided('%s%d' % (nm, bi), np.maximum(prev - nxt, 0)); prev = nxt
        wr = sstep(.568 + ds - .022, .568 + ds + .012, ax); sided('Wrist', palm * wr); sided('LowerArm', palm * (1 - wr)); return W
    if rule == 'foot': sided('Foot', np.ones(n)); return W
    if rule == 'hips': add('Hips', np.ones(n)); return W
    if rule == 'chest': add('Chest', sstep(1.18, 1.34, z)); add('Torso', 1 - sstep(1.18, 1.34, z)); return W
    if rule == 'neck': c = sstep(1.50, 1.44, z); add('Neck', 1 - c); add('Chest', c); return W
    side = sstep(-.030, .030, x) if rule != 'legs' else sstep(-.012, .012, x)
    def lower(down, knee=0.):  # aşağısı bacaklara
        add('UpperLeg.L', down * side * (1 - knee)); add('UpperLeg.R', down * (1 - side) * (1 - knee)); add('LowerLeg.L', down * side * knee); add('LowerLeg.R', down * (1 - side) * knee)
    if rule == 'legs':
        d = sstep(1.000, .860, z); lower(d, sstep(.585, .480, z)); add('Hips', 1 - d); return W
    if rule in ('skirt', 'apron'):
        back = sstep(.03, -.06, f); d = sstep(1.04, .84, z) * (.96 - .05 * back); lower(d, sstep(.56, .40, z) * .55); r = 1 - d; up = sstep(1.04, 1.13, z); add('Hips', r * (1 - up)); hi = sstep(1.24, 1.36, z); mid = sstep(1.10, 1.20, z); add('Abdomen', r * up * (1 - mid)); add('Torso', r * up * mid * (1 - hi)); add('Chest', r * up * mid * hi); return W
    a = sstep(sw - .058, sw + .050, ax) * sstep(AX_Z - .150, AX_Z - .060, z + .25 * np.maximum(ax - sw, 0)); a = np.where((ax > sw + .09) & (z > 1.24), 1., a)
    sh = np.clip(np.minimum(a * 2, (1 - a) * 2), 0, 1) * .30; el = sstep(.334 + ds - .034, .334 + ds + .034, ax); wr = sstep(.568 + ds - .006, .568 + ds + .030, ax) * .6
    arm = a * (1 - sh); sided('Shoulder', a * sh); sided('UpperArm', arm * (1 - el)); sided('LowerArm', arm * el * (1 - wr)); sided('Wrist', arm * el * wr); r = 1 - a
    nk = sstep(1.475, 1.530, z) * sstep(.12, .08, ax); add('Neck', r * nk); r = r * (1 - nk); d = sstep(.985, .800, z) * .82; lower(r * d); r = r * (1 - d)
    c, t, b = sstep(1.300, 1.420, z), sstep(1.095, 1.215, z), sstep(.955, 1.050, z); add('Chest', r * c); r = r * (1 - c); add('Torso', r * t); r = r * (1 - t); add('Abdomen', r * b); add('Hips', r * (1 - b)); return W

def vertex_normals(me): a = np.empty(len(me.vertices) * 3, np.float32); me.vertex_normals.foreach_get('vector', a); a = a.reshape(-1, 3); return a * (1, -1, 1)

def occlusion(parts):
    """Bütün parçaların birleşik kaba alanından ortam gölgesi (köşe başına)."""
    import openvdb
    v = .007; lo = np.array([-.95, -.45, -.02]); n = np.array([272, 130, 290]); D = np.full(n, .05, np.float32)
    tr = openvdb.createLinearTransform(voxelSize=v); tr.postTranslate(tuple(lo))
    for p in parts:
        me = p.hi.data; c = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', c); c = c.reshape(-1, 3) * (1, -1, 1); me.calc_loop_triangles(); t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', t); t = t.reshape(-1, 3)[:, ::-1]
        if len(t) > 60000 and p.name not in ('baş',): pass
        g = openvdb.FloatGrid.createLevelSetFromPolygons(c.astype(np.float64), triangles=t.astype(np.uint32), transform=tr, halfWidth=6.0); a = np.empty(n, np.float32); g.copyToArray(a)
        neg, vol = float((a < 0).sum()) * v ** 3, abs(signed_volume(me)) / 6  # ince ya da açık parçada iç/dış karışır: hacim tutmuyorsa işaretsiz uzaklık
        if neg > 1.5 * vol + 4e-5: print('    gölge işaretsiz %s %.4f > %.4f' % (p.name, neg, vol)); a = np.abs(a)
        D = np.minimum(D, np.where(np.isfinite(a), a, .05))
    def sample(x, f, z):
        q = [(c - l) / v for c, l in zip((x, f, z), lo)]; i = [np.clip(np.floor(c).astype(int), 0, m - 2) for c, m in zip(q, n)]; w = [np.clip(c - j, 0, 1) for c, j in zip(q, i)]; r = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): r = r + D[i[0] + a, i[1] + b, i[2] + c] * (w[0] if a else 1 - w[0]) * (w[1] if b else 1 - w[1]) * (w[2] if c else 1 - w[2])
        return r
    for p in parts:
        x, f, z = coords(p.hi.data); N = vertex_normals(p.hi.data); ao = np.ones(len(x))
        for d, k in ((.010, .30), (.022, .34), (.038, .32)): ao *= 1 - k * np.clip(1 - sample(x + N[:, 0] * d, f + N[:, 1] * d, z + N[:, 2] * d) / d, 0, 1)
        p.ao = np.clip(ao, 0, 1)

def sculpt_all(name):
    t = time.time(); fig, suit = wardrobe.suit_of(name); parts, P, eye = head_parts(name, fig); fig.P = P
    for r in suit.parts:
        n, field, (paint, weave_, gloss), rule, tris, uv = r[:6]
        if isinstance(field, portrait.Lock):  # süpürülmüş parça (fular ucu, kuşak...)
            hi, lo, tone = field.objects(n); parts.append(Part(n, hi, paint, weave_, gloss, rule, tris, uv, 'cloth', lo0=lo, tone=tone, ramp=(.62, 1.10))); continue
        bump = getattr(field, 'relief', None) or CLOTH.get(weave_); weave = weave_
        if n in ('hand', 'shoe', 'sole', 'lace'): # tek taraf: aynala
            a = to_object(n, field)
            if rule == 'foot' and fig.b['foot']: x_, f_, z_ = bodies.foot_shape(fig.b, *coords(a.data)); a.data.vertices.foreach_set('co', np.stack([x_, -f_, z_], 1).astype(np.float32).ravel()); a.data.update()
            b = a.copy(); b.data = a.data.copy(); b.data.transform(Matrix.Scale(-1, 4, (1, 0, 0))); b.data.flip_normals(); bpy.context.scene.collection.objects.link(b)
            for q in (a, b): parts.append(Part(n, q, paint, weave, gloss, rule, tris, uv, 'cloth', relief=bump))
        else: parts.append(Part(n, to_object(n, field), paint, weave, gloss, rule, tris, uv, 'outfit' if len(r) > 6 else 'cloth', relief=bump))
    print('HEYKEL', name, len(parts), 'parça', sum(len(p.hi.data.vertices) for p in parts), 'nokta', round(time.time() - t, 1), 'sn'); return fig, parts, P, eye

def rig_bones(arm, fig, eye):
    """Kemikleri ölçülere taşır; göz, kapak ve çene kemikleri ekler."""
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones; ds = fig.ds; J = joints(fig)
    for s, side in ((1, 'L'), (-1, 'R')):
        def to(n, p): b = eb[n + '.' + side]; d = b.tail - b.head; b.head = Vector((s * p[0], -p[1], p[2])); b.tail = b.head + d
        for b in eb:
            if b.name.endswith('.' + side) and not b.name.startswith(('UpperLeg', 'LowerLeg', 'Foot', 'PT')):
                k = .5 if b.name.startswith('Shoulder') else 1; b.head.x += s * ds * k; b.tail.x += s * ds * k
        for n, pts in J.items():
            for i, p in enumerate(pts[:3] if n != 'Thumb' else pts[:2]): to('%s%d' % (n, i + 2), p)
        for n, par in (('Eye', 'Head'), ('Lid', 'Head')): b = eb.new(n + '.' + side); e_ = fig.eyes[side] if hasattr(fig, 'eyes') else V(s * eye[0], eye[1], eye[2]); b.head = Vector((e_[0], -e_[1], e_[2])); b.tail = b.head + Vector((0, 0, .01)); b.parent = eb[par]
    b = eb.new('Jaw'); j_ = fig.head_at(0, .012, .060); b.head = Vector((0, -j_[1], j_[2])); b.tail = b.head + Vector((0, 0, .01)); b.parent = eb['Head']
    mo = fig.P; b = eb.new('Mouth'); j_ = fig.head_at(0, mo['mouth_f'], mo['mouth_z']); b.head = Vector((0, -j_[1], j_[2])); b.tail = b.head + Vector((0, 0, .01)); b.parent = eb['Head']  # bardak ve lokma buraya gelir
    up = fig.b['neck_up']
    if up: eb['Head'].head.z += up; eb['Head'].tail.z += up
    bpy.ops.object.mode_set(mode='OBJECT')

def move_co(me, b):
    """Boy oranını mesh'e uygular (bodies.reshape)."""
    if b['legs'] == 1 and b['arms'] == 1 and not b['stance'] and not b['drop']: return
    c = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', c); c = c.reshape(-1, 3); c[:, 0], c[:, 2] = bodies.reshape(b, c[:, 0], c[:, 2]); me.vertices.foreach_set('co', c.ravel()); me.update()

def move_bones(arm, b):
    """Aynı oranı iskelete uygular; bacak boyunun değişim katsayısını döndürür."""
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones; L0 = eb['UpperLeg.L'].head.z - eb['Foot.L'].head.z
    for e in eb:
        d = e.tail - e.head; x, z = bodies.reshape(b, e.head.x, e.head.z)
        if e.name[:-2] in ('UpperLeg', 'LowerLeg', 'Foot', 'PT'): x = e.head.x + math.copysign(b['stance'], e.head.x)
        e.head = Vector((float(x), e.head.y, float(z))); e.tail = e.head + d
    L1 = eb['UpperLeg.L'].head.z - eb['Foot.L'].head.z; bpy.ops.object.mode_set(mode='OBJECT'); return L1 / L0

def open_arms(arm, actions, deg):
    """Bütün kliplerde üst kolu gövdeden deg derece açar: geniş gövdede el ceketin içine girmez, omuz şişkin durmaz."""
    for s, side in ((1, 'L'), (-1, 'R')):
        b = arm.data.bones['UpperArm.' + side]; M = b.matrix_local.to_3x3(); q = (M.inverted() @ Matrix.Rotation(math.radians(-s * deg), 3, 'Y') @ M).to_quaternion(); w, x, y, z = q; Q = np.array([[w, -x, -y, -z], [x, w, -z, y], [y, z, w, -x], [z, -y, x, w]])
        for act in actions.values():
            C = sorted((c for c in old.curves(act) if c.data_path == 'pose.bones["UpperArm.%s"].rotation_quaternion' % side), key=lambda c: c.array_index)
            assert len(C) == 4 and len({len(c.keyframe_points) for c in C}) == 1, (act.name, side)
            for ks in zip(*(c.keyframe_points for c in C)):
                for at in ('handle_left', 'handle_right', 'co'):
                    v = Q @ np.array([getattr(k, at).y for k in ks])
                    for k, y_ in zip(ks, v): p = getattr(k, at); setattr(k, at, (p.x, float(y_)))

RELAX = {'Idle': 1., 'Walk': 1., 'Hit': .9, 'Interact': .45, 'Wave': .30}  # klip: parmakların gevşek kıvrılma payı
CURL = {'Index': (.20, .26, .16), 'Middle': (.25, .30, .18), 'Ring': (.30, .33, .20), 'Pinky': (.36, .36, .22), 'Thumb': (.30, .40, .25)}
def relax_hands(arm, actions):
    """Düz duran parmakları yumruk pozuna doğru biraz büker; yön ve eksen yumruk klibinden alınır."""
    fist = next(a for n, a in actions.items() if n.endswith('PunchL')); path = 'pose.bones["%s"].rotation_quaternion'
    def quats(act, bone): C = sorted((c for c in old.curves(act) if c.data_path == path % bone), key=lambda c: c.array_index); return C if len(C) == 4 else None
    def made(act, p):
        """Klipte bu parmağın eğrisi yoksa (dümdüz duruyordu) klip boyunca sabit eğri açar."""
        bag = act.layers[0].strips[0].channelbags[0]; a, b = act.frame_range
        for c in [c for c in bag.fcurves if c.data_path == p]: bag.fcurves.remove(c)
        C = [bag.fcurves.new(p, index=i) for i in range(4)]
        for c in C:
            for f in (a, b): c.keyframe_points.insert(f, 0.)
        return C
    for n, act in actions.items():
        k = next((v for q, v in RELAX.items() if n.endswith(q)), 0.)
        if not k: continue
        for f, cu in CURL.items():
            for i, t in enumerate(cu):
                for side in 'LR':
                    bone = '%s%d.%s' % (f, i + (1 if f == 'Thumb' else 2), side); A, B = quats(act, bone) or made(act, path % bone), quats(fist, bone); assert B, bone
                    q = Quaternion([c.evaluate(c.keyframe_points[0].co.x) for c in B]); r = Quaternion().slerp(q if q.w >= 0 else -q, t * k)
                    for c, v in zip(A, r):
                        for p in c.keyframe_points: p.handle_left.y = p.co.y = p.handle_right.y = float(v)
                        c.update()

def col_attr(me, name, a): c = me.color_attributes.new(name, 'FLOAT_COLOR', 'POINT'); c.data.foreach_set('color', np.concatenate([a, np.ones((len(a), 1))], 1).astype(np.float32).ravel())

HIDE = {'employee': .965, 'retired_uncle': .860, 'suit_clerk': .860, 'gang_leader': .850, 'old_man': .850, 'glutton': .925, 'student': .955, 'neighbour': .860, 'tracksuit_youth': .940, 'thief': .940}  | cast.HIDE  # üst giysinin örttüğü pantolon

def smooth_weights(me, A, n):
    """Ağırlıkları kenarlar boyunca yumuşatır: başparmak ile işaret parmağının arası yırtılmaz."""
    e = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2); d = np.bincount(e.ravel(), minlength=len(A)).astype(float)
    for _ in range(n):
        s = np.zeros_like(A)
        for j in range(A.shape[1]): s[:, j] = np.bincount(e[:, 0], A[e[:, 1], j], len(A)) + np.bincount(e[:, 1], A[e[:, 0], j], len(A))
        A = .5 * A + .5 * s / np.maximum(d, 1)[:, None]
    return A

def low(p, fig, P, name):
    """Oyun mesh'i: sadeleştirme + ağırlık."""
    o = p.lo0 or p.hi.copy(); o.data = o.data if p.lo0 else p.hi.data.copy(); o.name = p.name + '_lo'; me = o.data
    bpy.context.scene.collection.objects.link(o)
    me.calc_loop_triangles(); n = len(me.loop_triangles)
    if n > p.tris and not p.lo0: m = o.modifiers.new('d', 'DECIMATE'); m.ratio = p.tris / n; m.use_collapse_triangulate = True; old.apply(o)
    if p.rule == 'legs' and name in HIDE and p.name in ('pantolon', 'alt', 'kot', 'şort'):
        b = bmesh.new(); b.from_mesh(o.data); top = HIDE[name]; bmesh.ops.delete(b, geom=[q for q in b.faces if min(v.co.z for v in q.verts) > top and not (name in ('neighbour', 'old_man') and q.calc_center_median().y < -.05 and abs(q.calc_center_median().x) < (.105 if name == 'neighbour' else .085))], context='FACES'); b.to_mesh(o.data); b.free()
    x, f, z = coords(o.data)
    if p.back: x, f, z = p.back(x, f, z)
    a0 = o.data.attributes.new('p0', 'FLOAT_VECTOR', 'POINT'); a0.data.foreach_set('vector', np.stack([x, f, z], 1).astype(np.float32).ravel()); W = weights(p.rule, x, f, z, fig, P, name); names = list(W); A = np.stack([np.broadcast_to(np.asarray(W[k], float), x.shape) for k in names], 1); A = smooth_weights(o.data, A, 6) if p.rule in ('hand', 'arm') else A; keep = np.argsort(-A, 1)[:, :4]; M = np.zeros_like(A); np.put_along_axis(M, keep, np.take_along_axis(A, keep, 1), 1); M[M < .01] = 0; M /= np.maximum(M.sum(1, keepdims=True), 1e-9)
    for j, k in enumerate(names):
        idx = np.nonzero(M[:, j])[0]
        if len(idx) == 0: continue
        g = o.vertex_groups.new(name=k); q = np.round(M[idx, j], 2)
        for w in np.unique(q): 
            if w > 0: g.add(idx[q == w].tolist(), float(w), 'REPLACE')
    p.lo = o; return o

def drop_buried(parts, depth=.006, v=.004):
    """Ceketin içinde kalan gömlek yüzlerini siler: kol kalkınca koltuk altından dışarı çıkıyorlardı."""
    import openvdb
    tops = [p for p in parts if p.rule == 'upper' and p.name != 'dugme' and p.lo]; lo = np.array([-.95, -.45, .60]); n = np.array([475, 225, 260]); tr = openvdb.createLinearTransform(voxelSize=v); tr.postTranslate(tuple(lo))
    big = sorted(tops, key=lambda p: -len(p.hi.data.vertices))[:3]; grids = {}
    for p in big:
        me = p.hi.data; c = np.stack(coords(me), 1); me.calc_loop_triangles(); t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', t)
        g = openvdb.FloatGrid.createLevelSetFromPolygons(c.astype(np.float64), triangles=t.reshape(-1, 3).astype(np.uint32), transform=tr, halfWidth=4.0); a = np.empty(n, np.float32); g.copyToArray(a); grids[p.name] = a
    for p in tops:
        x, f, z = coords(p.lo.data); q = [np.clip(np.round((c - l) / v).astype(int), 0, m - 1) for c, l, m in zip((x, f, z), lo, n)]; hid = np.zeros(len(x), bool)
        for k, a in grids.items():
            if k != p.name: hid |= a[q[0], q[1], q[2]] < -depth
        if not hid.any(): continue
        b = bmesh.new(); b.from_mesh(p.lo.data); b.verts.ensure_lookup_table(); before = len(b.faces)
        bmesh.ops.delete(b, geom=[w for w in b.faces if all(hid[e.index] for e in w.verts)], context='FACES'); after = len(b.faces); b.to_mesh(p.lo.data); b.free(); print('  gömülü', p.name, before - after, '/', before)

def drop_hidden_hair(parts, depth=.0012, v=.002):
    """Başka tutamın ya da başın içinde kalan saç yüzlerini siler; üçgen ve doku boşa gitmez."""
    import openvdb
    H = [p for p in parts if p.lo0]; 
    if not H: return
    A = np.concatenate([np.stack(coords(p.lo.data), 1) for p in H]); lo = A.min(0) - .02; n = np.ceil((A.max(0) + .02 - lo) / v).astype(int); tr = openvdb.createLinearTransform(voxelSize=v); tr.postTranslate(tuple(lo)); D = np.full(n, .02, np.float32)
    own = [p for p in parts if p.name in ('baş', 'hair') and not p.lo0]; hairy = None
    for p in H + own:
        if own and p is own[0]: hairy = D.copy()
        me = p.lo.data; me.calc_loop_triangles(); t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', t); g = openvdb.FloatGrid.createLevelSetFromPolygons(np.stack(coords(me), 1).astype(np.float64), triangles=t.reshape(-1, 3).astype(np.uint32), transform=tr, halfWidth=5.0); a = np.empty(n, np.float32); g.copyToArray(a); D = np.minimum(D, a)
    cut = tot = 0
    for p in H:
        q = np.clip(np.round((np.stack(coords(p.lo.data), 1) - lo) / v).astype(int), 0, n - 1); hid = D[q[:, 0], q[:, 1], q[:, 2]] < -depth - v * .5; b = bmesh.new(); b.from_mesh(p.lo.data); tot += len(b.faces); dead = [w for w in b.faces if all(hid[e.index] for e in w.verts)]
        if len(dead) == len(b.faces): dead = dead[1:]
        cut += len(dead); bmesh.ops.delete(b, geom=dead, context='FACES'); b.to_mesh(p.lo.data); b.free()
    print('  gizli saç yüzü', cut, '/', tot)
    for p in own:  # saçın altında kalan kafa derisi: dokunun büyük kısmını yiyordu
        x, f, z = coords(p.lo.data); q = np.clip(np.round((np.stack((x, f, z), 1) - lo) / v).astype(int), 0, n - 1); hid = hairy[q[:, 0], q[:, 1], q[:, 2]] < -.0035; b = bmesh.new(); b.from_mesh(p.lo.data); t0 = len(b.faces); dead = [w for w in b.faces if all(hid[e.index] for e in w.verts)]; bmesh.ops.delete(b, geom=dead, context='FACES'); b.to_mesh(p.lo.data); b.free(); print('  saç altı', p.name, len(dead), '/', t0)

def shader(m, kind):
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); return nt, nt.nodes.new, nt.links.new

def gpu():
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
        for d in pr.devices: d.use = d.type == 'OPTIX'
        sc.cycles.device = 'GPU'
    except Exception as e: print('GPU yok:', e)

def toned(p, c, t): return c if p.tone is None else portrait.ramp(c, t, *(p.ramp or ()))

def bake(parts, name, outdir):
    """Yüksek ayrıntıdan düşüğe: konum, gölge/parça ve normal pişer; renk numpy'de piksel başına hesaplanır."""
    t0 = time.time(); step = 3.0; HI, LO = [], []
    weaves = sorted({p.weave for p in parts}); mats = {}
    for w in weaves:
        m = bpy.data.materials.new('b_' + w); nt, N, L = shader(m, w); b = N('ShaderNodeBsdfDiffuse'); o_ = N('ShaderNodeOutputMaterial'); L(b.outputs[0], o_.inputs[0]); s, amp = BUMP[w]
        if s:
            a = N('ShaderNodeVertexColor'); a.layer_name = 'pos'; bm = N('ShaderNodeBump'); bm.inputs['Strength'].default_value = amp; bm.inputs['Distance'].default_value = .0012
            if w in ('twill', 'knit', 'tweed'): t = N('ShaderNodeTexWave'); t.bands_direction = 'DIAGONAL' if w != 'knit' else 'Z'; t.inputs['Scale'].default_value = s / 6.28; t.inputs['Distortion'].default_value = 1.2 if w == 'twill' else 5; t.inputs['Detail Scale'].default_value = 2
            else: t = N('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = s; t.inputs['Detail'].default_value = 2
            L(a.outputs[0], t.inputs['Vector']); L(t.outputs['Color'], bm.inputs['Height']); L(bm.outputs[0], b.inputs['Normal'])
        mats[w] = m
    for i, p in enumerate(parts):
        me = p.hi.data; x, f, z = p.paint_at(); col_attr(me, 'pos', np.stack([x, f, z], 1) + 1.0); col_attr(me, 'inf', np.stack([p.ao, np.full(len(x), (i + 1) / 128), np.full(len(x), .5) if p.tone is None else p.tone], 1)); me.materials.clear(); me.materials.append(mats[p.weave])
        for o, L_ in ((p.hi, HI), (p.lo, LO)): o.data.transform(Matrix.Translation(((i % 12) * step, 0, (i // 12) * step))); L_.append(o)
        p.lo.data.materials.clear(); p.lo.data.materials.append(bpy.data.materials.new('CH_' + p.slot + '_%d' % i))
        for q in p.lo.data.polygons: q.use_smooth = True
    sc = bpy.context.scene
    def join(objs):
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); return objs[0]
    for o in LO:
        if 'UVMap' not in o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
    for o in LO: sc.collection.objects.link(o)
    print('    hazır', round(time.time() - t0, 1), flush=True)
    lo = join(LO); bpy.ops.object.select_all(action='DESELECT'); lo.select_set(True); bpy.context.view_layer.objects.active = lo
    part_of = np.empty(len(lo.data.polygons), np.int32); lo.data.polygons.foreach_get('material_index', part_of); order = [int(m.name.split('_')[2].split('.')[0]) for m in lo.data.materials]; part_of = np.array(order)[part_of]
    ready = np.array([p.lo0 is not None for p in parts])[part_of]; bpy.context.tool_settings.mesh_select_mode = (False, False, True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT'); lo.data.polygons.foreach_set('select', ~ready); lo.data.update(); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.smart_project(angle_limit=math.radians(80), island_margin=.0, area_weight=.3); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
    uvl = lo.data.uv_layers.active.data; uv = np.empty(len(uvl) * 2, np.float32); uvl.foreach_get('uv', uv); uv = uv.reshape(-1, 2); ls = np.empty(len(lo.data.polygons), np.int32); lt = np.empty_like(ls); lo.data.polygons.foreach_get('loop_start', ls); lo.data.polygons.foreach_get('loop_total', lt); lp = np.repeat(part_of, lt); uv *= np.array([p.uv for p in parts])[lp][:, None]; uvl.foreach_set('uv', uv.ravel())
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=.0022, scale=True); bpy.ops.object.mode_set(mode='OBJECT')
    print('  uv', round(time.time() - t0, 1), flush=True)
    for o in HI: sc.collection.objects.link(o)
    hi = join(HI); print('  birleşti', round(time.time() - t0, 1), flush=True); gpu(); sc.cycles.samples = 1; sc.cycles.use_denoising = False; sc.render.bake.use_selected_to_active = True; sc.render.bake.cage_extrusion = .010; sc.render.bake.max_ray_distance = .024; sc.render.bake.margin = 0; sc.render.bake.use_clear = True
    imgs = {}; hi.hide_render = False; lo.hide_render = False; bpy.ops.object.select_all(action='DESELECT'); hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
    def run(tag, kind):
        img = bpy.data.images.new(tag, TEX, TEX, alpha=True, float_buffer=True); img.colorspace_settings.name = 'Non-Color'; img.generated_color = (0, 0, 0, 0)
        for m in lo.data.materials: m.use_nodes = True; nt = m.node_tree; n = next((n for n in nt.nodes if n.type == 'TEX_IMAGE'), None) or nt.nodes.new('ShaderNodeTexImage'); n.image = img; nt.nodes.active = n
        bpy.ops.object.bake(type=kind); a = np.empty(TEX * TEX * 4, np.float32); img.pixels.foreach_get(a); imgs[tag] = a.reshape(TEX, TEX, 4)
    sc.cycles.samples = 4; run('normal', 'NORMAL'); sc.cycles.samples = 1
    em = {}
    for att in ('pos', 'inf'):
        m = bpy.data.materials.new('e_' + att); nt, N, L = shader(m, 0); a = N('ShaderNodeVertexColor'); a.layer_name = att; e = N('ShaderNodeEmission'); o_ = N('ShaderNodeOutputMaterial'); L(a.outputs[0], e.inputs[0]); L(e.outputs[0], o_.inputs[0]); em[att] = m
    n_slots = len(hi.data.materials)
    for att in ('pos', 'inf'):
        for i in range(n_slots): hi.data.materials[i] = em[att]
        sc.cycles.samples = 8 if att == 'pos' else 1; run(att, 'EMIT')
    x, f, z = coords(lo.data); lv = np.empty(len(lo.data.loops), np.int32); lo.data.loops.foreach_get('vertex_index', lv); vpart = np.zeros(len(x), int); vpart[lv] = np.repeat(part_of, lt)
    p0 = np.empty(len(x) * 3, np.float32); lo.data.attributes['p0'].data.foreach_get('vector', p0); lo.data.attributes.remove(lo.data.attributes['p0']); col_attr(lo.data, 'pos', p0.reshape(-1, 3) + 1.0); col_attr(lo.data, 'inf', np.stack([np.full(len(x), .8), (vpart + 1) / 128, np.full(len(x), .5)], 1)); own = dict(imgs); sc.render.bake.use_selected_to_active = False
    for att in ('pos', 'inf'):
        for i in range(len(lo.data.materials)):
            nt = lo.data.materials[i].node_tree; nt.nodes.clear(); a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = att; e = nt.nodes.new('ShaderNodeEmission'); o_ = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(a.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], o_.inputs[0])
        bpy.ops.object.select_all(action='DESELECT'); lo.select_set(True); run(att, 'EMIT')
    own_pos, own_inf = imgs['pos'], imgs['inf']; imgs.update(own); real = imgs['inf'][..., 1] > .003; miss = ~real & (own_inf[..., 1] > .003); print('  ıskalanan piksel %', round(100 * miss.sum() / max(real.sum(), 1), 2)); imgs['pos'][miss] = own_pos[miss]; imgs['inf'][miss] = own_inf[miss]
    away = np.linalg.norm(imgs['pos'][..., :3] - own_pos[..., :3], axis=2) * (real & (own_inf[..., 1] > .003)); ids = np.round(own_inf[..., 1] * 128).astype(int) - 1
    for i, p in enumerate(parts):
        w_ = ids == i; bad = (w_ & (away > .014)).sum()
        if bad > 400: print('  UZAK piksel %s %d / %d, en çok %.3f' % (p.name, bad, w_.sum(), away[w_].max()))
    if os.environ.get('TANI'): np.savez_compressed(os.path.join(outdir, 'tani_%s.npz' % name), away=away.astype(np.float16), ids=ids.astype(np.int16), ao=imgs['inf'][..., 0].astype(np.float16), pid=np.round(imgs['inf'][..., 1] * 128).astype(np.int16))
    for n_ in ('pos', 'inf'): lo.data.color_attributes.remove(lo.data.color_attributes[n_])
    print('  pişti', round(time.time() - t0, 1)); hit = imgs['inf'][..., 1] > .003; pid = np.round(imgs['inf'][..., 1] * 128).astype(int) - 1; col = np.zeros((TEX, TEX, 4), np.float32); col[..., 3] = .2; ys, xs = np.nonzero(hit); o_ = np.argsort(pid[ys, xs], kind='stable'); ys, xs = ys[o_], xs[o_]; ends = np.searchsorted(pid[ys, xs], np.arange(len(parts) + 1)); spot = [(ys[a:b], xs[a:b]) for a, b in zip(ends, ends[1:])]
    for i, p in enumerate(parts):
        m = spot[i]
        if not len(m[0]): print('  UYARI pikselsiz', p.name); continue
        q = imgs['pos'][m] - 1.0; c = toned(p, np.clip(p.paint(q[:, 0].astype(float), q[:, 1].astype(float), q[:, 2].astype(float)), 0, 1), imgs['inf'][m[0], m[1], 2]); ao = imgs['inf'][m[0], m[1], 0][:, None]; ao = np.maximum(ao, .5) if p.weave == 'skin' else ao; tint = np.array((.62, .42, .38)) if p.weave == 'skin' else np.array((.46, .42, .46)); col[m[0], m[1], :3] = c * (tint + (1 - tint) * ao); col[m[0], m[1], 3] = np.clip(p.gloss * (.55 + .45 * ao[:, 0]), 0, 1)
    cavity = np.ones((TEX, TEX), np.float32)
    for i, p in enumerate(parts):  # piksel başına kabartma: yükseklik farkı teğet uzayında eğime döner
        if p.relief is None: continue
        ys, xs = spot[i]
        if len(ys) == 0: continue
        m = np.zeros((TEX, TEX), bool); m[ys, xs] = real[ys, xs]
        y0, y1, x0, x1 = max(ys.min() - 1, 0), ys.max() + 2, max(xs.min() - 1, 0), xs.max() + 2; m = m[y0:y1, x0:x1]; q = (imgs['pos'][y0:y1, x0:x1, :3] - 1.0).astype(float); h = np.zeros(m.shape); h[m] = p.relief(*q[m].T); sl = []
        for ax in (1, 0):
            a, b = np.roll(h, -1, ax), np.roll(h, 1, ax); qa, qb = np.roll(q, -1, ax), np.roll(q, 1, ax); ok_a = np.roll(m, -1, ax) & (np.linalg.norm(qa - q, axis=2) < .006); ok_b = np.roll(m, 1, ax) & (np.linalg.norm(qb - q, axis=2) < .006); hi_, lo_ = np.where(ok_a, a, h), np.where(ok_b, b, h); d = np.linalg.norm(np.where(ok_a[..., None], qa, q) - np.where(ok_b[..., None], qb, q), axis=2); sl.append(np.where(m & (d > 1e-5), (hi_ - lo_) / np.maximum(d, 1e-5), 0))
        n_ = imgs['normal'][y0:y1, x0:x1, :3] * 2 - 1; nz = np.maximum(n_[..., 2], .25); w = np.stack([n_[..., 0] / nz - np.clip(sl[0], -1.6, 1.6), n_[..., 1] / nz - np.clip(sl[1], -1.6, 1.6), np.ones_like(nz)], -1); w /= np.linalg.norm(w, axis=2)[..., None]; imgs['normal'][y0:y1, x0:x1, :3][m] = (w[m] * .5 + .5); top = getattr(p.relief, 'top', 0)
        if top: cavity[y0:y1, x0:x1][m] = .62 + .42 * np.clip(h[m] / top, 0, 1)
    col[..., :3] *= cavity[..., None]
    more = []; Q = FACES.get(name, {}); keep_ = dict(Q)
    for hair_, skin_, own_ in cast.variants(wardrobe, name):  # aynı heykel, başka kıyafet / saç / ten rengi
        Q.update({'skin': skin_ or keep_['skin'], 'lips': keep_['lips'] if 'lips' in keep_ else tuple(np.array(skin_ or keep_['skin']) * (.84, .62, .60))}); alt = col.copy(); known = {p.name for p in parts}
        for n_ in own_:
            if n_ not in known: print('  UYARI çeşitte bilinmeyen parça', n_)
        for i, p in enumerate(parts):
            m = spot[i]; hairy = hair_ is not None and p.name in ('hair', 'brows', 'stache', 'sakal')
            if not len(m[0]) or not (hairy or p.name in own_ or p.weave == 'skin' or p.name.startswith('kapak')): continue
            q = (imgs['pos'][m] - 1.0).astype(float); fn = own_[p.name][0] if p.name in own_ else flat(np.array(hair_) * (.82 if p.name == 'brows' else 1), 'hair', .36, .10)[0] if hairy else p.paint
            ao = imgs['inf'][m[0], m[1], 0][:, None]; ao = np.maximum(ao, .5) if p.weave == 'skin' else ao; tint = np.array((.62, .42, .38)) if p.weave == 'skin' else np.array((.46, .42, .46)); alt[m[0], m[1], :3] = toned(p, np.clip(fn(q[:, 0], q[:, 1], q[:, 2]), 0, 1), imgs['inf'][m[0], m[1], 2]) * (tint + (1 - tint) * ao)
        for i, p in enumerate(parts):
            if p.relief is not None and (p.name in own_): m = spot[i]; alt[m[0], m[1], :3] *= cavity[m][:, None]
        more.append(alt)
    if more: Q.clear(); Q.update(keep_)
    nm = imgs['normal'][..., :3]; ln = np.linalg.norm(nm * 2 - 1, axis=2); bad = ~real | (ln < .5) | (nm[..., 2] < .55);  # z < .5: ışın tutamın arka yüzüne çarpmış, siyah leke olur
    nm = np.where(bad[..., None], np.array((.5, .5, 1.)), nm); ok = ~bad
    def spread(a, ok, n=8):
        """Ada kenarını dışa taşırır; yalnızca sınıra komşu boş piksellere bakar."""
        a, ok = a.copy().reshape(-1, a.shape[2]), ok.copy().ravel(); E_ = np.array((1, -1, TEX, -TEX)); y, x = np.divmod(np.arange(TEX * TEX), TEX); near = np.zeros(TEX * TEX, bool); g_ = ok.reshape(TEX, TEX)
        for d in range(4): near |= np.roll(g_, ((0, 1), (0, -1), (1, 0), (-1, 0))[d], (0, 1)).ravel()
        idx = np.nonzero(near & ~ok)[0]
        for _ in range(n):
            q = (idx[:, None] + E_[None]) % (TEX * TEX); w = ok[q]; k = w.sum(1); v_ = k > 0; idx, q, w, k = idx[v_], q[v_], w[v_], k[v_]; a[idx] = (a[q] * w[..., None]).sum(1) / k[:, None]; ok[idx] = True; idx = np.unique(q[~w]); idx = idx[~ok[idx]]
        return a.reshape(TEX, TEX, -1)
    col = spread(col, hit); nm = spread(nm, ok)
    def save(a, tag, srgb):
        img = bpy.data.images.new(tag, TEX, TEX, alpha=a.shape[2] == 4); img.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; img.alpha_mode = 'CHANNEL_PACKED'; b = np.ones((TEX, TEX, 4), np.float32); b[..., :a.shape[2]] = a; img.pixels.foreach_set(b.ravel()); path = os.path.join(outdir, tag + '.png'); img.filepath_raw = path; img.file_format = 'PNG'; img.save(); return img
    ci, ni = save(col, 'CH_%s' % name, True), save(nm, 'CH_%s_N' % name, False)
    for i, a in enumerate(more): save(spread(a, hit), 'CH_%s_%d' % (name, i + 2), True)
    # yerine topla, malzemeleri indir
    co = np.empty(len(lo.data.vertices) * 3, np.float32); lo.data.vertices.foreach_get('co', co); co = co.reshape(-1, 3); vp = np.zeros(len(co), int); li = np.empty(len(lo.data.loops), np.int32); lo.data.loops.foreach_get('vertex_index', li); vp[li] = lp; co[:, 0] -= (vp % 12) * step; co[:, 2] -= (vp // 12) * step; lo.data.vertices.foreach_set('co', co.ravel())
    slot = np.array([0 if p.slot == 'cloth' else 1 for p in parts])[part_of]; lo.data.materials.clear()
    for s in ('cloth', 'outfit') if slot.any() else ('cloth',):
        m = bpy.data.materials.new('CH_' + s); nt, N, L = shader(m, s); b = N('ShaderNodeBsdfPrincipled'); o_ = N('ShaderNodeOutputMaterial'); t = N('ShaderNodeTexImage'); t.image = ci; n = N('ShaderNodeTexImage'); n.image = ni; nn = N('ShaderNodeNormalMap'); iv = N('ShaderNodeMath'); iv.operation = 'SUBTRACT'; iv.inputs[0].default_value = 1
        L(t.outputs[1], iv.inputs[1]); L(iv.outputs[0], b.inputs['Roughness']); L(n.outputs[0], nn.inputs['Color']); L(nn.outputs[0], b.inputs['Normal']); L(b.outputs[0], o_.inputs[0])
        if s == 'outfit': x = N('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; x.inputs[7].default_value = (.02, .16, .17, 1); L(t.outputs[0], x.inputs[6]); L(x.outputs[2], b.inputs['Base Color'])
        else: L(t.outputs[0], b.inputs['Base Color'])
        lo.data.materials.append(m)
    lo.data.polygons.foreach_set('material_index', slot.astype(np.int32)); lo.data.update(); bpy.data.objects.remove(hi); lo.name = 'Body'; print('  bitti', round(time.time() - t0, 1)); return lo

def studio(folder, name, shots, res=(620, 900)):
    sc = bpy.context.scene; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.75, .72, .70, 1); bg.inputs[1].default_value = .6
    for r, e in (((.8, .1, .6), 3), ((1.1, 0, -1.1), .9)): l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.angle = .15; l.rotation_euler = r; sc.collection.objects.link(l)
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; sc.view_settings.view_transform = 'Standard'; gpu(); sc.cycles.samples = 8; sc.cycles.use_denoising = True
    for tag, loc, tgt, fov, rs in shots:
        c.location = loc; c.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(fov); sc.render.resolution_x, sc.render.resolution_y = rs; sc.render.filepath = os.path.join(folder, '%s_%s.png' % (name, tag)); bpy.ops.render.render(write_still=True)

def hands_main(outdir, prev):
    """Birinci şahıs sağ el: yumruk ve tutuş; aynı heykel, tek doku. Bilek merkezde, parmaklar -Y, el sırtı +Z, başparmak +X.
    Sol el Unity'de aynalanır."""
    fig = Fig('employee'); fig.b['palm'] = 1.; s = wardrobe.suit_of('employee')[1]; r = next(q for q in s.parts if q[0] == 'hand'); wx = .568 + fig.ds
    P = [Part('hand', to_object('hand', bodies.hand_field(fig, wx - .235)), r[2][0], 'skin', r[2][2], 'arm', 5200, 1., 'cloth')]
    occlusion(P); low(P[0], fig, None, 'hands'); o = bake(P, 'hands', outdir); J = joints(fig); W0 = np.array((wx, .086, AX_Z))
    x, f, z = coords(o.data); base = np.stack([x, f, z], 1); W = weights('hand', x, f, z, fig, None, 'hands'); ks = list(W); A = smooth_weights(o.data, np.stack([np.broadcast_to(np.asarray(W[k], float), x.shape) for k in ks], 1), 6); W = {k: A[:, i] for i, k in enumerate(ks)}; made = []
    def rot(axis, deg): return np.array(Matrix.Rotation(math.radians(deg), 3, Vector(axis)))
    POSE = {'Fist': dict(Index=(78, 100, 62), Middle=(82, 102, 64), Ring=(84, 102, 64), Pinky=(86, 100, 62), Thumb=((.10, .45, -1), 56, (.30, 1., -.70), 62)),
            'Grip': dict(Index=(42, 56, 34), Middle=(48, 60, 38), Ring=(52, 62, 40), Pinky=(56, 62, 40), Thumb=((0, 1, 0), 26, (.1, 1, -.2), 30)),
            'Cup': dict(Index=(38, 54, 36), Middle=(42, 56, 38), Ring=(44, 58, 40), Pinky=(46, 58, 40), Thumb=((.42, .30, -.86), None, 30))}  # bardak: başparmak öteki yandan sarar
    for pose, table in POSE.items():
        out = np.zeros_like(base); used = np.zeros(len(base))
        for n, pts in J.items():
            R, t = np.eye(3), np.zeros(3); steps = table[n]; idx = (2, 3, 4) if n != 'Thumb' else (2, 3)
            for i, bi in enumerate(idx):
                p = np.array(pts[i]); u = np.array(pts[i + 1]) - p
                if n == 'Thumb' and steps[1] is None:  # hedef yön + uç boğumun bükülmesi
                    u = u / np.linalg.norm(u); g = np.array(steps[0]) / np.linalg.norm(steps[0]); a_ = np.cross(u, g); r_ = rot(a_ / np.linalg.norm(a_), math.degrees(math.acos(np.clip(u @ g, -1, 1))) if i == 0 else steps[2])
                elif n == 'Thumb': r_ = rot(steps[i * 2], steps[i * 2 + 1])
                else: ax_ = np.cross(u, (0, 0, -1)); r_ = rot(ax_ / np.linalg.norm(ax_), steps[i])
                # p noktası etrafında: önce bu boğum, sonra öncekiler
                t = R @ (p - r_ @ p) + t; R = R @ r_; w = np.asarray(W.get('%s%d.L' % (n, bi), 0)) * np.ones(len(base)); out += w[:, None] * (base @ R.T + t); used += w
        q = out + (1 - used)[:, None] * base - W0  # x kol boyunca, f başparmak, z el sırtı
        d = o.copy(); d.data = o.data.copy(); d.name = 'Hand_' + pose; bpy.context.scene.collection.objects.link(d); d.vertex_groups.clear()
        # sol el (x ileri, f başparmak) -> sağ el (ileri -Y, başparmak +X): aynalama
        v = np.stack([q[:, 1], -q[:, 0], q[:, 2]], 1); d.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); m = np.array(((0, 1, 0), (-1, 0, 0), (0, 0, 1)), float)
        if np.linalg.det(m @ np.diag((1, -1, 1))) < 0: d.data.flip_normals()
        d.data.update(); made.append(d)
    bpy.data.objects.remove(o)
    if prev:
        for d in made:
            for e in made: e.hide_render = e is not d
            studio(prev, d.name, [('ust', (.10, .55, .32), (0, -.04, 0), 30, (600, 600)), ('yan', (.55, -.12, .10), (0, -.04, 0), 30, (600, 600)), ('on', (.12, -.55, .10), (0, -.04, 0), 30, (600, 600)), ('alt', (0, -.1, -.6), (0, -.04, 0), 30, (600, 600))])
        for e in made: e.hide_render = False
    old.export(os.path.join(outdir, 'CH_hands.fbx'), made, False); print('YAZILDI hands')

def main():
    a = sys.argv[sys.argv.index('--') + 1:]; name, outdir = a[0], os.path.abspath(a[1]); os.makedirs(outdir, exist_ok=True); prev = a[a.index('--on-izleme') + 1] if '--on-izleme' in a else None
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30
    if '--hizli' in a:
        fig, parts, P, eye = sculpt_all(name); ms = {}
        for p in parts:
            x, f, z = p.paint_at(); c = toned(p, np.clip(p.paint(x.astype(float), f.astype(float), z.astype(float)), 0, 1), p.tone)
            if p.lo0: p.lo0.hide_render = True
            if p.relief is not None and getattr(p.relief, 'top', 0): c = c * (.62 + .42 * np.clip(p.relief(x.astype(float), f.astype(float), z.astype(float)) / p.relief.top, 0, 1))[:, None]
            if p.slot == 'outfit': c = c * (.12, .46, .47)
            col_attr(p.hi.data, 'col', c ** 2.2); m = bpy.data.materials.new('v'); nt, N, L = shader(m, 0); b = N('ShaderNodeBsdfPrincipled'); b.inputs['Roughness'].default_value = 1 - p.gloss; v = N('ShaderNodeVertexColor'); v.layer_name = 'col'; o_ = N('ShaderNodeOutputMaterial'); L(v.outputs[0], b.inputs['Base Color']); L(b.outputs[0], o_.inputs[0]); p.hi.data.materials.append(m)
        for p in parts: move_co(p.hi.data, fig.b)
        studio(prev, name, [('on', (0, -5, 1.0), (0, 0, .93), 23.5, (900, 900)), ('yan', (-3.6, -3.4, 1.2), (0, 0, .93), 23.5, (900, 900)), ('arka', (0, 5, 1.0), (0, 0, .93), 23.5, (900, 900)), ('yuz', (-.62, -1.5, 1.60), (0, 0, 1.52), 25, (900, 900)), ('ense', (.7, 1.5, 1.60), (0, 0, 1.52), 25, (900, 900))]); return
    if name == 'hands': hands_main(outdir, prev); return
    t = time.time(); fig, parts, P, eye = sculpt_all(name); occlusion(parts); print('  gölge', round(time.time() - t, 1), flush=True)
    C_ = bpy.context.scene.collection.objects
    for o in list(C_): C_.unlink(o)  # her adımda bütün ağır mesh'ler yeniden hesaplanmasın
    for p in parts:
        low(p, fig, P, name)
        for o in list(C_): C_.unlink(o)
    print('  sade', round(time.time() - t, 1), flush=True)
    drop_buried(parts); drop_hidden_hair(parts)
    tri = sum(len(q.vertices) - 2 for p in parts for q in p.lo.data.polygons); o = bake(parts, name, outdir)
    arm, base, actions = old.load('casual'); old.drop(list(base.values())); rig_bones(arm, fig, eye); move_co(o.data, fig.b); step = move_bones(arm, fig.b)
    top = max(v.co.z for v in o.data.vertices if True); k = old.HEIGHT / 1.865 * fig.b['scale']; mx = Matrix.Scale(k, 4); o.data.transform(mx); arm.data.transform(mx)
    for act in actions.values():
        for fc in old.curves(act):
            if fc.data_path.endswith('.location'): old.scale_curve(fc, k * (step if any(n in fc.data_path for n in ('"Body"', '"Foot.', '"PT.')) else 1))  # kısa bacak kısa adım atar
    open_arms(arm, actions, fig.b['open']); relax_hands(arm, actions)
    arm.name = 'Rig'; o.parent = arm; o.modifiers.new('arm', 'ARMATURE').object = arm; print('KARAKTER', name, 'tri', tri, 'boy', round(top * k, 3), 'klip', sorted(actions))
    for clip, act in actions.items(): act.name = clip
    if prev:
        arm.animation_data_create(); shots = []
        def pose(clip, frame): act = actions[clip]; arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]; bpy.context.scene.frame_set(frame)
        ez = float(bodies.reshape(fig.b, 0., eye[2])[1]) * k; pose('Idle', 10); studio(prev, name, [('on', (-1.5, -4.4, 1.05), (0, 0, .88), 23.5, (460, 800)), ('arka', (.9, 4.6, 1.05), (0, 0, .88), 23.5, (460, 800)), ('yuz', (-.42, -1.15, ez + .02), (0, 0, ez - .035), 24, (680, 800))])
        arm.animation_data.action = None
        for b in arm.pose.bones: b.matrix_basis = Matrix()
    if not arm.animation_data: arm.animation_data_create()
    old.export(os.path.join(outdir, 'CH_%s.fbx' % name), [arm, o], True); print('YAZILDI', name)

if __name__ == '__main__':
    if os.environ.get('PROFIL'): import cProfile, pstats; q_ = cProfile.Profile(); q_.enable(); main(); q_.disable(); pstats.Stats(q_).sort_stats('tottime').print_stats(22)
    else: main()
