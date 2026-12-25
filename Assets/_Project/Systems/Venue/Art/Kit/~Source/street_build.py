# Mr Washee Washee - Canlı sokak modelleri (#191). kit_build.py'den bağımsızdır; mwlib.py'yi aynı şekilde yükler.
#   blender -b --factory-startup -P street_build.py                      (hepsi)
#   blender -b --factory-startup -P street_build.py -- car_taxi bench    (yalnızca o fonksiyonlar)
# Çıktı: ../Models/Str_<Ad>.fbx ve ../street_materials.json (yalnızca bu dosyada tanımlanan yeni malzemeler).
# Kurallar kit_build.py ile aynı: köken zemine değen merkez, ön yüz -Y (Unity'de +Z), 1 UV birimi = 2 m.
# Str_Ground dünya konumundadır (Unity'de (0,0,0), yön 180): Blender x,y = oyundaki x,z.
# Yerleşimin kaynağı Systems/Street/Data/street_layout.json; Unity tarafı Systems/Street/Editor/StreetLifeSetup.cs.
import bpy, bmesh, sys, os, math, random, types, json
from mathutils import Vector, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "Models"))
SPEC_PATH = os.path.normpath(os.path.join(HERE, "..", "street_materials.json"))

mw = types.ModuleType("mw")
exec(open(os.path.join(HERE, "mwlib.py"), encoding="utf-8").read(), mw.__dict__)

ONLY = set(sys.argv[sys.argv.index("--") + 1 :]) if "--" in sys.argv else set()
OWN = []


def K(name, color, rough=0.5, metal=0.0, **kw):
    """Kit'te zaten var olan malzeme: yalnızca adı eşleşsin, listeye yazılmaz."""
    return mw.mat(name, color, rough=rough, metal=metal, **kw)


def S(name, color, rough=0.5, metal=0.0, emission=0.0, meters=1.0, photo=None, repeat=1, strength=0.0, relief=0.0, **kw):
    """Sokağa özgü yeni malzeme (street_materials.json)."""
    m = mw.mat(name, color, rough=rough, metal=metal, **kw)
    spec = mw.SPEC[name]
    if emission > 0:
        spec["kind"] = "emit"
        spec["emission"] = emission
    # Dokunun kapladığı metre ve üstüne işlenen fotoğraf (Kit/PolyHaven~); yalnızca sokak malzemelerinde var.
    spec["meters"] = meters
    if photo:
        spec.update(photo=photo, photoRepeat=repeat, photoStrength=strength, photoRelief=relief)
    OWN.append(name)
    return m


# ---------------- Kit'ten ortak malzemeler (renkler kit_build.py ile aynı) ----------------
conc = K("Kit_ExtConcrete", (0.62, 0.60, 0.57), 0.9)
curb = K("Kit_ExtCurb", (0.78, 0.76, 0.72), 0.85)
line = K("Kit_ExtLine", (0.90, 0.88, 0.80), 0.8)
win = K("Kit_ExtWindow", (0.16, 0.24, 0.32), 0.08)
green = K("Kit_ExtMetalGreen", (0.13, 0.30, 0.24), 0.45)
white = K("Kit_White", (0.97, 0.95, 0.90), 0.45)
chrome = K("Kit_Chrome", (0.85, 0.85, 0.83), 0.2, 1.0)
rubber = K("Kit_Rubber", (0.18, 0.17, 0.17), 0.8)
steel = K("Kit_Steel", (0.62, 0.64, 0.66), 0.35, 0.9)
brass = K("Kit_Brass", (0.95, 0.75, 0.35), 0.3, 1.0)
woodd = K("Kit_WoodDark", (0.42, 0.22, 0.14), 0.45, kind="wood", scale=3.0, color2=(0.30, 0.15, 0.09))
woodl = K("Kit_WoodLight", (0.86, 0.62, 0.38), 0.5, kind="wood", scale=3.0, color2=(0.70, 0.46, 0.25))
coral = K("Kit_Coral", (0.98, 0.52, 0.42), 0.4)
skyb = K("Kit_Sky", (0.55, 0.75, 0.95), 0.45)
butter = K("Kit_Butter", (1.0, 0.84, 0.40), 0.45)
mint = K("Kit_Mint", (0.55, 0.85, 0.72), 0.45)
pink = K("Kit_Pink", (0.98, 0.68, 0.74), 0.5)
terra = K("Kit_Terracotta", (0.92, 0.55, 0.40), 0.8)
leaf = K("Kit_Leaf", (0.40, 0.70, 0.35), 0.6)
card = K("Kit_Cardboard", (0.78, 0.60, 0.40), 0.95, kind="noise", scale=20, color2=(0.70, 0.52, 0.34))
paper = K("Kit_Paper", (0.99, 0.97, 0.90), 0.9)
pastry = K("Kit_Pastry", (0.86, 0.58, 0.28), 0.6)
clothw = K("Kit_ClothWhite", (0.97, 0.96, 0.92), 0.9, kind="fabric", scale=30, color2=(0.90, 0.88, 0.84))
velvet = K("Kit_Velvet", (0.80, 0.12, 0.16), 0.85, kind="fabric", scale=6, color2=(0.55, 0.06, 0.10))
lit = mw.emit("Kit_EmitWindow", (1.0, 0.78, 0.45), 1.1)

# ---------------- Yeni malzemeler ----------------
paint = S("Kit_StrCarPaint", (0.92, 0.90, 0.84), 0.26)
PAINTS = {"Taxi": (1.0, 0.72, 0.14), "Teal": (0.33, 0.60, 0.60), "Red": (0.83, 0.33, 0.26), "Cream": (0.93, 0.88, 0.76), "Blue": (0.42, 0.60, 0.80), "Olive": (0.56, 0.62, 0.40), "Plum": (0.56, 0.36, 0.46)}
for _n, _c in PAINTS.items():  # araç başına Kit_StrCarPaint yerine takılan renkler (Unity'de paylaşılan malzeme)
    S("Kit_StrPaint" + _n, _c, 0.26)
trim = S("Kit_StrCarTrim", (0.075, 0.075, 0.085), 0.55)
cglass = S("Kit_StrCarGlass", (0.16, 0.22, 0.26), 0.05, kind="glass")  # yarı saydam: içerideki koltuklar görünür
headl = S("Kit_StrHeadLight", (1.0, 0.95, 0.82), 0.2, emission=0.45)
taill = S("Kit_StrTailLight", (0.80, 0.06, 0.05), 0.25, emission=0.25)
amber = S("Kit_StrAmber", (0.98, 0.55, 0.10), 0.3)
seat = S("Kit_StrSeat", (0.50, 0.33, 0.23), 0.8)
lining = S("Kit_StrCarLining", (0.62, 0.55, 0.46), 0.85)
hub = S("Kit_StrHubcap", (0.74, 0.75, 0.77), 0.24, 0.9)
cbump = S("Kit_StrBumper", (0.66, 0.67, 0.69), 0.30, 0.8)
lowmint = S("Kit_StrTwoToneMint", (0.45, 0.76, 0.66), 0.28)
lowblue = S("Kit_StrTwoToneBlue", (0.25, 0.42, 0.66), 0.28)
check = S("Kit_StrCheckNavy", (0.07, 0.13, 0.22), 0.4)
asph = S("Kit_StrAsphalt", (0.30, 0.30, 0.325), 0.93, kind="noise", scale=24, color2=(0.24, 0.24, 0.265), meters=3.0,
         photo="asphalt_02", repeat=1, strength=0.8, relief=0.8)
patch = S("Kit_StrAsphaltPatch", (0.215, 0.215, 0.235), 0.95, kind="noise", scale=24, color2=(0.18, 0.18, 0.20), meters=3.0,
          photo="asphalt_02", repeat=1, strength=0.6, relief=0.8)
pave = S("Kit_StrPaving", (0.79, 0.735, 0.655), 0.88, kind="tiles", scale=4, color2=(0.62, 0.57, 0.505), meters=2.0)
pave2 = S("Kit_StrPavingRose", (0.76, 0.60, 0.52), 0.88, kind="tiles", scale=8, color2=(0.60, 0.46, 0.40), meters=2.0)
grass = S("Kit_StrGrass", (0.47, 0.66, 0.30), 0.95, kind="noise", scale=16, color2=(0.36, 0.56, 0.25), meters=2.5)
soil = S("Kit_StrSoil", (0.36, 0.25, 0.18), 0.95)
gravel = S("Kit_StrGravel", (0.86, 0.77, 0.60), 0.95, kind="noise", scale=32, color2=(0.76, 0.66, 0.50), meters=1.5)
bark = S("Kit_StrBark", (0.44, 0.31, 0.22), 0.9)
leafa = S("Kit_StrLeafA", (0.42, 0.63, 0.27), 0.8)
leafb = S("Kit_StrLeafB", (0.55, 0.73, 0.32), 0.8)
leafc = S("Kit_StrLeafC", (0.30, 0.51, 0.25), 0.85)
apricot = S("Kit_StrApricot", (0.95, 0.74, 0.52), 0.92, kind="plaster", scale=1, color2=(0.88, 0.65, 0.44), meters=3.0)
sage = S("Kit_StrSage", (0.67, 0.79, 0.65), 0.92, kind="plaster", scale=1, color2=(0.58, 0.71, 0.58), meters=3.0)
blush = S("Kit_StrBlush", (0.91, 0.66, 0.60), 0.92, kind="plaster", scale=1, color2=(0.83, 0.57, 0.52), meters=3.0)
powder = S("Kit_StrPowder", (0.64, 0.76, 0.86), 0.92, kind="plaster", scale=1, color2=(0.55, 0.68, 0.79), meters=3.0)
cream = S("Kit_StrCream", (0.96, 0.90, 0.76), 0.92, kind="plaster", scale=1, color2=(0.89, 0.82, 0.67), meters=3.0)
roof = S("Kit_StrRoofTile", (0.80, 0.40, 0.27), 0.85, kind="stripes", scale=4, color2=(0.69, 0.32, 0.21), meters=1.0)
inner = S("Kit_StrInterior", (0.74, 0.54, 0.36), 0.9)
innerd = S("Kit_StrInteriorDark", (0.20, 0.145, 0.11), 0.95)
iron = S("Kit_StrCastIron", (0.235, 0.235, 0.25), 0.55, 0.6)
signb = S("Kit_StrSignBlue", (0.11, 0.33, 0.66), 0.4)
signr = S("Kit_StrSignRed", (0.83, 0.13, 0.12), 0.4)
signg = S("Kit_StrSignGreen", (0.17, 0.46, 0.30), 0.4)
orange = S("Kit_StrOrange", (0.97, 0.42, 0.12), 0.5)
water = S("Kit_StrWater", (0.36, 0.66, 0.74), 0.04)
sred = S("Kit_StrSignalRed", (0.95, 0.10, 0.07), 0.3, emission=2.2)
samb = S("Kit_StrSignalAmber", (1.0, 0.62, 0.10), 0.3, emission=2.2)
sgrn = S("Kit_StrSignalGreen", (0.12, 0.90, 0.42), 0.3, emission=2.2)
melon = S("Kit_StrMelon", (0.20, 0.42, 0.18), 0.45)
fruitr = S("Kit_StrFruitRed", (0.86, 0.20, 0.13), 0.35)
fruito = S("Kit_StrFruitOrange", (0.97, 0.58, 0.14), 0.45)
fruity = S("Kit_StrFruitYellow", (0.97, 0.83, 0.27), 0.45)
aubergine = S("Kit_StrAubergine", (0.27, 0.13, 0.28), 0.3)
bda = S("Kit_StrFarCream", (0.88, 0.80, 0.70), 0.95)
bdb = S("Kit_StrFarRose", (0.83, 0.68, 0.62), 0.95)
bdc = S("Kit_StrFarBlue", (0.69, 0.75, 0.80), 0.95)
bdr = S("Kit_StrFarRoof", (0.72, 0.44, 0.35), 0.95)
bdw = S("Kit_StrFarWindow", (0.42, 0.48, 0.54), 0.6)

ASSETS = []


def asset(fn):
    ASSETS.append(fn)
    return fn


# ---------------- Kurucu: bütün parçalar tek ağda toplanır (bpy.ops'suz, hızlı) ----------------
class Part:
    def __init__(self, name, smooth=42.0, weighted=True):
        self.name, self.smooth, self.weighted = name, smooth, weighted
        self.v, self.f, self.m, self.mats = [], [], [], []

    def mi(self, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        return self.mats.index(mat)

    def add(self, verts, faces, mat, mx=None):
        """mat: malzeme ya da yüz sırasına göre malzeme listesi."""
        base = len(self.v)
        self.v += [tuple(mx @ Vector(p)) if mx is not None else tuple(p) for p in verts]
        flip = mx is not None and mx.to_3x3().determinant() < 0
        for k, face in enumerate(faces):
            face = [base + i for i in face]
            self.f.append(face[::-1] if flip else face)
            self.m.append(self.mi(mat[k] if isinstance(mat, list) else mat))

    def _bm(self, bm, mat, mx=None):
        bm.verts.index_update()
        self.add([v.co[:] for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces], mat, mx)
        bm.free()

    @staticmethod
    def mx(loc, rot=(0, 0, 0)):
        return Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()

    def box(self, loc, size, mat, bevel=0.0, rot=(0, 0, 0), segs=1):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        if bevel > 0:
            bevel = min(bevel, min(size) * 0.49)
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=segs, profile=0.5, affect="EDGES", clamp_overlap=True)
        self._bm(bm, mat, self.mx(loc, rot))

    def cyl(self, loc, r, depth, mat, rot=(0, 0, 0), verts=14, r2=None, bevel=0.0, cap=True):
        r2 = r if r2 is None else r2
        prof = [(r, -depth / 2), (r2, depth / 2)]
        if bevel > 0:
            prof = [(r - bevel, -depth / 2), (r, -depth / 2 + bevel), (r2, depth / 2 - bevel), (r2 - bevel, depth / 2)]
        self.lathe(prof, mat, verts, self.mx(loc, rot), cap)

    def lathe(self, prof, mat, verts=16, mx=None, cap=True):
        vs, fs = [], []
        for r, z in prof:
            for k in range(verts):
                a = 2 * math.pi * k / verts
                vs.append((r * math.cos(a), r * math.sin(a), z))
        n = len(prof)
        for i in range(n - 1):
            for k in range(verts):
                j = (k + 1) % verts
                fs.append([i * verts + k, i * verts + j, (i + 1) * verts + j, (i + 1) * verts + k])
        if cap:
            if prof[0][0] > 1e-4:
                fs.append(list(range(verts))[::-1])
            if prof[-1][0] > 1e-4:
                fs.append([(n - 1) * verts + k for k in range(verts)])
        self.add(vs, fs, mat, mx)

    def sphere(self, loc, scale, mat, seg=10, rings=6, rot=(0, 0, 0)):
        prof = [(0.5 * math.sin(math.pi * i / rings) if 0 < i < rings else 0.0005, -0.5 * math.cos(math.pi * i / rings)) for i in range(rings + 1)]
        self.lathe(prof, mat, seg, self.mx(loc, rot) @ Matrix.Diagonal((*scale, 1)), cap=False)

    def blob(self, loc, scale, mat, rnd, sub=2, rough=0.10):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=0.5)
        ph = [rnd.uniform(0, 6.28) for _ in range(3)]
        for v in bm.verts:
            n = v.co.normalized()
            k = 1 + rough * (math.sin(n.x * 5 + ph[0]) + math.sin(n.y * 6 + ph[1]) + math.sin(n.z * 5 + ph[2]))
            v.co = Vector((v.co.x * scale[0] * k, v.co.y * scale[1] * k, v.co.z * scale[2] * k))
        self._bm(bm, mat, self.mx(loc))

    def tube(self, pts, r, mat, verts=8, closed=False, r2=None):
        pts = [Vector(p) for p in pts]
        n, vs, fs, up = len(pts), [], [], None
        for i, p in enumerate(pts):
            a = pts[i - 1] if (i or closed) else p
            b = pts[(i + 1) % n] if (i < n - 1 or closed) else p
            d = (b - a).normalized()
            if up is None:
                up = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
            side = d.cross(up).normalized()
            up = side.cross(d).normalized()
            rr = r if r2 is None else r + (r2 - r) * i / max(1, n - 1)
            for k in range(verts):
                t = 2 * math.pi * k / verts
                vs.append(p + side * (rr * math.cos(t)) + up * (rr * math.sin(t)))
        for i in range(n if closed else n - 1):
            for k in range(verts):
                j, i2 = (k + 1) % verts, (i + 1) % n
                fs.append([i * verts + k, i * verts + j, i2 * verts + j, i2 * verts + k])
        if not closed:
            fs.append(list(range(verts))[::-1])
            fs.append([(n - 1) * verts + k for k in range(verts)])
        self.add(vs, fs, mat)

    def ring(self, loc, R, r, mat, rot=(0, 0, 0), seg=24, verts=8, arc=1.0):
        m = self.mx(loc, rot)
        full = arc >= 1.0
        n = seg if full else seg + 1
        self.tube([m @ Vector((R * math.cos(2 * math.pi * arc * k / seg), R * math.sin(2 * math.pi * arc * k / seg), 0)) for k in range(n)],
                  r, mat, verts, closed=full)

    def prism(self, pts, z0, z1, mat, side=None, mx=None, bottom=False):
        """Yukarıdan bakınca saat yönünün tersi çokgen; üst yüz + yanlar."""
        area = sum(pts[i - 1][0] * pts[i][1] - pts[i][0] * pts[i - 1][1] for i in range(len(pts)))
        pts = pts if area > 0 else pts[::-1]
        n = len(pts)
        vs = [(x, y, z1) for x, y in pts] + [(x, y, z0) for x, y in pts]
        self.add(vs, [list(range(n))], mat, mx)
        self.add(vs, [[(i + 1) % n, i, n + i, n + (i + 1) % n] for i in range(n)], side or mat, mx)
        if bottom:
            self.add(vs, [list(range(n, 2 * n))[::-1]], mat, mx)

    def plate(self, pts, y, depth, mat, side=None):
        """x-z düzleminde çizilmiş, -Y'ye bakan levha (tabela simgesi)."""
        self.prism([(x, z) for x, z in pts], 0, depth, mat, side, Matrix.Translation((0, y, 0)) @ Matrix.Rotation(math.radians(90), 4, "X"))

    def quad(self, a, b, c, d, mat):
        self.add([a, b, c, d], [[0, 1, 2, 3]], mat)

    def grid(self, rows, mat, closed=False):
        """rows[i][j] noktaları; mat(i, j) ya da malzeme."""
        w = len(rows[0])
        fs, ms = [], []
        for i in range(len(rows) - 1):
            for j in range(w if closed else w - 1):
                k = (j + 1) % w
                fs.append([i * w + j, i * w + k, (i + 1) * w + k, (i + 1) * w + j])
                ms.append(mat(i, j) if callable(mat) and not hasattr(mat, "name") else mat)
        keep = [k for k, m in enumerate(ms) if m is not None]
        self.add([p for r in rows for p in r], [fs[k] for k in keep], [ms[k] for k in keep])

    def merge(self, other, mx):
        for mi, m in enumerate(other.mats):
            sel = [f for f, k in zip(other.f, other.m) if k == mi]
            if sel:
                used = sorted({i for f in sel for i in f})
                idx = {i: k for k, i in enumerate(used)}
                self.add([other.v[i] for i in used], [[idx[i] for i in f] for f in sel], m, mx)

    def build(self):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.v, [], self.f)
        for m in self.mats:
            me.materials.append(m)
        me.polygons.foreach_set("material_index", self.m)
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0002)
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=0.0001)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        loose = [v for v in bm.verts if not v.link_faces]
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
        bm.to_mesh(me)
        bm.free()
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        me.set_sharp_from_angle(angle=math.radians(self.smooth))
        o = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(o)
        if self.weighted:
            md = o.modifiers.new("W", "WEIGHTED_NORMAL")
            md.keep_sharp = True
        mw.apply_mods(o)
        return o


def lerp(a, b, t):
    return a + (b - a) * t


def interp(keys, x):
    """[(x, değer)] arası yumuşak ara değer."""
    if x <= keys[0][0]:
        return keys[0][1]
    for (x0, y0), (x1, y1) in zip(keys, keys[1:]):
        if x <= x1:
            t = (x - x0) / (x1 - x0)
            return lerp(y0, y1, t)
    return keys[-1][1]


def smoothed(keys, x, r=0.09):
    return sum(interp(keys, x + r * k / 2) for k in range(-2, 3)) / 5


# ---------------- Araçlar ----------------
# Araç yerel ekseni: f ileri (Blender -Y), y yana. Gövde tek parça parametrik yüzey: her istasyonda yarı genişlik, alt kenar
# (çamurluk kemeri dahil), üst kenar. Kabin ayrı bir halka kulesi: direkler boya, aralar içeri çekilmiş cam.
class Car:
    def __init__(self, name, L, W, wheels, r, hood, plan, sill=0.24, belt_r=0.12, bulge=0.035, arch=1.17):
        self.p = Part(name, smooth=38)
        kutu = self.p.box

        def ince(loc, size, mat, bevel=0.0, rot=(0, 0, 0), segs=1):
            # Bütçe (araç tekerleriyle 9 bin): 1 cm'den küçük pah sokaktan görünmez, koltukta tek sıra pah yeter.
            return kutu(loc, size, mat, bevel if bevel > 0.0105 else 0.0, rot=rot, segs=1 if mat is seat else segs)

        self.p.box = ince
        self.L, self.W, self.wheels, self.r = L, W, wheels, r
        self.hood, self.plan, self.sill, self.belt_r, self.bulge, self.arch = hood, plan, sill, belt_r, bulge, arch
        self.f0, self.f1 = -L / 2, L / 2

    def P(self, f, y, z):
        return (y, -f, z)

    def half(self, f):
        return self.W / 2 * smoothed(self.plan, f)

    def top(self, f):
        return smoothed(self.hood, f)

    def bottom(self, f):
        z = self.sill
        for w in self.wheels:
            R = self.r * self.arch
            d = abs(f - w)
            if d < R:
                z = max(z, self.r + math.sqrt(R * R - d * d) * 1.0)
        # Tampon altları hafif kalkık
        z += 0.10 * max(0, (f - (self.f1 - 0.45)) / 0.45) + 0.12 * max(0, ((self.f0 + 0.45) - f) / 0.45)
        return z

    def curve_y(self, f, z):
        w, zt = self.half(f), self.top(f)
        t = max(0.0, min(1.0, (z - self.sill) / max(0.01, zt - self.belt_r - self.sill)))
        return w - self.bulge * (1 - math.sin(math.pi * (0.18 + 0.72 * t))) * 1.6

    def side_points(self, f, zb, zt):
        """Yan yüzün dört noktası; iki renkli araçta üçüncüsü tam renk sınırında durur."""
        hi = zt - min(self.belt_r, (zt - zb) * 0.4)
        zs = [lerp(zb, hi, t) for t in (0.06, 0.36, 0.68, 0.94)]
        if self.split is not None and zb < self.split < hi:
            zs = [lerp(zb, self.split, 0.1), lerp(zb, self.split, 0.55), self.split, lerp(self.split, hi, 0.8)]
        near = min(abs(f - q) for q in self.wheels) < self.r * self.arch * 1.25
        return [(self.curve_y(f, z) + (0.022 if near and k == 0 else 0), z) for k, z in enumerate(zs)]

    def side_y(self, f, z):
        """Gövde yanının z yüksekliğindeki y'si (panel çizgisi, kol, çıta bunun üstüne oturur)."""
        pts = self.side_points(f, self.bottom(f), self.top(f))
        return interp([(q, y) for y, q in pts], z)

    def stations(self):
        xs = set()
        n = 16
        for k in range(n + 1):
            xs.add(round(lerp(self.f0 + 0.10, self.f1 - 0.10, k / n), 3))
        for w in self.wheels:
            R = self.r * self.arch
            xs = {x for x in xs if abs(x - w) > R * 1.04}
            for k in range(11):
                xs.add(round(w - R * math.cos(math.pi * k / 10), 3))
            xs |= {round(w - R - 0.012, 3), round(w + R + 0.012, 3)}
        return sorted(xs)

    def body(self, mat_side=None):
        rows = []
        xs = self.stations()

        def section(f, shrink=0.0, inset=0.0):
            w = self.half(f) - inset
            zb, zt = self.bottom(f), self.top(f)
            if shrink:
                mid = (zb + zt) / 2
                zb, zt = lerp(zb, mid, shrink * 0.55), lerp(zt, mid, shrink * 0.7)
            r = min(self.belt_r, (zt - zb) * 0.4)
            pts = [(w - 0.10, zb + 0.02), (w - 0.025, zb)]
            for y, z in self.side_points(f, zb, zt):
                pts.append(((y - inset) if not shrink else w - self.bulge * 0.5, z))
            y0 = pts[-1][0]
            for a in (22, 48, 74):
                pts.append((y0 - r * (1 - math.cos(math.radians(a))), zt - r + r * math.sin(math.radians(a))))
            pts.append((y0 - r - 0.10, zt + 0.004))
            pts.append((0.0, zt + 0.02))
            full = pts + [(-y, z) for y, z in pts[-2::-1]]
            return [self.P(f, y, z) for y, z in full]

        rows.append(section(self.f0, 0.42 * self.yuv, 0.085 * self.yuv))
        rows.append(section(self.f0 + 0.035, 0.14 * self.yuv, 0.028 * self.yuv))
        rows += [section(f) for f in xs]
        rows.append(section(self.f1 - 0.035, 0.14 * self.yuv, 0.028 * self.yuv))
        rows.append(section(self.f1, 0.42 * self.yuv, 0.085 * self.yuv))
        side = mat_side or paint
        ncol = len(rows[0])

        def m(i, j):
            if self.split is not None and min(j, ncol - 2 - j) <= 3:
                return self.lower
            return side

        self.p.grid([r[::-1] for r in rows], (lambda i, j: m(i, ncol - 2 - j)))
        n = len(rows[0])
        for row, d in ((rows[0], 1), (rows[-1], -1)):
            if self.split is None:
                self.p.add(row, [list(range(n))[::d]], side)
            else:  # alt renk burunda ve arkada da sürer
                self.p.add(row, [(list(range(5)) + list(range(n - 5, n)))[::d]], self.lower)
                self.p.add(row, [list(range(4, n - 4))[::d]], side)
        # Karanlık iç: çamurluktan bakınca boşluk görünmesin.
        zt = min(self.top(w + s * self.r) for w in self.wheels for s in (-1, 1)) - 0.10
        fa, fb = self.wheels[0] - self.r * 1.25, self.wheels[1] + self.r * 1.25
        self.p.box((0, -(fa + fb) / 2, (0.20 + zt) / 2), (self.W - 0.52, fb - fa, zt - 0.20), trim)
        for w in self.wheels:
            for s in (-1, 1):
                # Çamurluk içi: tekerin üstünü saran yay
                R = self.r * self.arch + 0.012
                y0, y1 = s * (self.W / 2 - 0.30), s * (self.half(w) - self.bulge - 0.05)
                arc = [(w + R * math.cos(math.pi * k / 8), self.r + R * math.sin(math.pi * k / 8)) for k in range(9)]
                rows = [[self.P(f, y, z) for f, z in arc] for y in (y0, y1)]
                self.p.grid(rows if s > 0 else rows[::-1], trim)

    yuv = 1.0  # uçların yuvarlaklığı: küçük değer köşeli burun
    lower = trim
    nose = 0.06  # ön plakanın tampondan çıkıntısı
    split = None  # iki renkli araçta sınır yüksekliği; altı "lower" malzemesi

    def cabin(self, z0, z1, fb, ft, yb, yt, posts, corner=0.13, open_side=None, sill=0.05, head=0.075, roof_mat=None, rows_open=None):
        """
        Kabin: alt halka fb=(arka, ön), yb; üst halka ft, yt. posts: yan camların başladığı/bittiği f aralıkları (0-1, arkadan öne).
        """
        roof_mat = roof_mat or paint
        levels = [0.0, sill, 1.0 - head]
        cols = []  # (kenar, u) sırası: ön, sağ köşe, sağ yan, arka köşe, arka, sol...
        side_u = [0.0]
        for a, b in posts:
            side_u += [a, b]
        side_u.append(1.0)
        side_u = sorted(set(side_u))
        rows, kinds = [], []

        def ringpts(t, grow=0.0, lift=None):
            r0, r1 = lerp(fb[0], ft[0], t), lerp(fb[1], ft[1], t)
            y = lerp(yb, yt, t)
            r0, r1, y = r0 + grow, r1 - grow, y - grow
            c = min(corner, (r1 - r0) * 0.3)
            z = lerp(z0, z1, t) if lift is None else lift
            pts, kd = [], []

            def add(f, yy, kind):
                pts.append(self.P(f, yy, z))
                kd.append(kind)

            for k in range(5):  # ön cam
                add(r1 + 0.05 * math.sin(math.pi * k / 4) * (1 - t * 0.5), lerp(-(y - c), y - c, k / 4), "front" if k < 4 else "post")
            for a in (45,):
                add(r1 - c + c * math.cos(math.radians(90 - a)) * 1.0, y - c + c * math.sin(math.radians(90 - a)), "post")
            for i, u in enumerate(side_u):
                f = lerp(r1 - c, r0 + c, u)
                nxt = side_u[i + 1] if i + 1 < len(side_u) else None
                glass = nxt is not None and any(a <= u + 1e-6 and nxt <= b + 1e-6 for a, b in posts)
                add(f, y, "side" if glass else "post")
            add(r0 + c - c * math.cos(math.radians(45)), y - c + c * math.sin(math.radians(45)), "post")
            for k in range(3):
                add(r0, lerp(y - c, -(y - c), k / 2), "back" if k < 2 else "post")
            add(r0 + c - c * math.cos(math.radians(45)), -(y - c + c * math.sin(math.radians(45))), "post")
            for i, u in enumerate(side_u[::-1]):
                f = lerp(r1 - c, r0 + c, u)
                j = len(side_u) - 1 - i
                prv = side_u[j - 1] if j > 0 else None
                glass = prv is not None and any(a <= prv + 1e-6 and u <= b + 1e-6 for a, b in posts)
                add(f, -y, "side" if glass else "post")
            add(r1 - c + c * math.cos(math.radians(45)), -(y - c + c * math.sin(math.radians(45))), "post")
            return pts, kd

        for t in levels:
            pts, kinds = ringpts(t)
            rows.append(pts)
        zr = z1
        for g, dz in ((0.0, 0.0), (0.035, 0.045), (0.10, 0.075), (0.24, 0.092)):
            pts, _ = ringpts(1.0, g, zr + dz)
            rows.append(pts)
        n = len(rows[0])
        glass_faces = []

        def m(i, j):
            if i == 1 and kinds[j] != "post" and not (open_side and kinds[j] == "side" and not open_side):
                glass_faces.append((i, j))
                return None
            return roof_mat if i >= 2 else paint

        self.p.grid(rows, m, closed=True)
        self.p.add(rows[-1], [list(range(n))], roof_mat)
        # Camdan bakınca görünen iç astar: direklerin ve tavanın içeri bakan yüzü
        ym = -(fb[0] + fb[1]) / 2
        ic = [[Vector((q[0] * 0.955, ym + (q[1] - ym) * 0.965, q[2] - 0.02 * k)) for q in rr] for k, rr in enumerate(rows[1:4])]
        self.p.grid([rr[::-1] for rr in ic], lambda i, j: None if i == 0 and kinds[(n - 2 - j) % n] != "post" else lining, closed=True)
        self.p.add(ic[-1], [list(range(n))[::-1]], lining)
        for i, j in glass_faces:
            a, b = Vector(rows[i][j]), Vector(rows[i][(j + 1) % n])
            c, d = Vector(rows[i + 1][(j + 1) % n]), Vector(rows[i + 1][j])
            normal = (b - a).cross(d - a).normalized()
            mid = (a + b + c + d) / 4
            seam = kinds[j] in ("front", "back")
            first = not seam or kinds[j - 1] != kinds[j]
            last = not seam or kinds[(j + 1) % n] != kinds[j]
            e = 0.022

            def ins(p, across, up):
                q = p - normal * 0.022
                return q + (b - a).normalized() * across + (d - a).normalized() * up

            ga, gb = ins(a, e if first else 0, e), ins(b, -e if last else 0, e)
            gc, gd = ins(c, -e if last else 0, -e), ins(d, e if first else 0, -e)
            self.p.add([a, b, c, d, ga, gb, gc, gd],
                       [[0, 1, 5, 4], [2, 3, 7, 6]] + ([[3, 0, 4, 7]] if first else []) + ([[1, 2, 6, 5]] if last else []), trim)
            self.p.add([ga, gb, gc, gd], [[0, 1, 2, 3]], cglass)

    # ---- Ayrıntılar ----
    def vline(self, f, z0, z1, w=0.012, mat=None):
        for s in (-1, 1):
            pts = [(f, s * (self.side_y(f, lerp(z0, z1, t)) + 0.003), lerp(z0, z1, t)) for t in (0, 0.33, 0.66, 1)]
            rows = [[self.P(q[0] - w / 2, q[1], q[2]) for q in pts], [self.P(q[0] + w / 2, q[1], q[2]) for q in pts]]
            self.p.grid(rows if s < 0 else rows[::-1], mat or trim)

    def hstrip(self, fa, fb, z, h=0.045, out=0.016, mat=None, n=26):
        for s in (-1, 1):
            a, b, c, d = [], [], [], []
            for k in range(n + 1):
                f = lerp(fa, fb, k / n)
                y = self.side_y(f, z)
                a.append(self.P(f, s * (y - 0.01), z - h / 2))
                b.append(self.P(f, s * (y + out), z - h / 2 + 0.008))
                c.append(self.P(f, s * (y + out), z + h / 2 - 0.008))
                d.append(self.P(f, s * (y - 0.01), z + h / 2))
            rows = [a, b, c, d]
            ok = [all(self.bottom(lerp(fa, fb, q / n)) < z - h / 2 - 0.01 for q in (k, k + 1)) for k in range(n)]
            self.p.grid(rows[::-1] if s < 0 else rows, lambda i, j: (mat or trim) if ok[j] else None)

    def handle(self, f, z):
        for s in (-1, 1):
            self.p.box(self.P(f, s * (self.side_y(f, z) + 0.016), z), (0.022, 0.15, 0.028), chrome, 0.008)

    def mirror(self, f, z, mat=None):
        for s in (-1, 1):
            y = self.side_y(f, z - 0.05)
            self.p.box(self.P(f, s * (y - 0.01), z), (0.10, 0.03, 0.03), trim)
            self.p.box(self.P(f, s * (y + 0.10), z + 0.03), (0.15, 0.07, 0.12), mat or trim, 0.022)

    def bumper(self, front, z, h=0.13, mat=None, wrap=0.32, out=0.055):
        """Uca sarılan tampon."""
        self.nose = out + 0.032 if front else self.nose
        e = self.f1 if front else self.f0
        s = 1 if front else -1
        pts = []
        w = self.half(e - s * 0.12) + 0.012
        for y, back in ((-w, wrap), (-w, 0.10), (-w + 0.10, -out), (0, -out - 0.02), (w - 0.10, -out), (w, 0.10), (w, wrap)):
            pts.append((e - s * back, y))
        rows = []
        for dz, inn in ((-h / 2, 0.03), (-h / 2 + 0.025, 0.0), (h / 2 - 0.025, 0.0), (h / 2, 0.03)):
            rows.append([self.P(f - s * inn * 0.6, y * (1 - inn / w), z + dz) for f, y in pts])
        self.p.grid(rows if not front else [r[::-1] for r in rows], mat or trim)
        inn = [self.P(f - s * 0.05, y * 0.93, z + h / 2) for f, y in pts]
        self.p.grid([rows[-1], inn] if not front else [rows[-1][::-1], inn[::-1]], mat or trim)

    def plates(self, zf, zb):
        for f, z, s in ((self.f1 + self.nose, zf, 1), (self.f0 - 0.062, zb, -1)):
            self.p.box(self.P(f, 0, z), (0.50, 0.016, 0.115), white, 0.004)
            self.p.box(self.P(f + s * 0.004, s * 0.225 * 1, z), (0.045, 0.016, 0.105), signb)

    def round_lights(self, front, y, z, r, mat, ring=chrome, dip=0.0):
        e = self.f1 if front else self.f0
        s = 1 if front else -1
        for sd in (-1, 1):
            c = self.P(e + s * (0.015 - dip), sd * y, z)
            self.p.cyl(c, r * 1.16, 0.06, ring, rot=(90, 0, 0), verts=18, bevel=0.012)
            self.p.sphere(self.P(e + s * (0.035 - dip), sd * y, z), (r * 2, 0.07, r * 2), mat, 16, 6)

    def box_lights(self, front, y, z, w, h, mat, dip=0.0, d=0.07):
        e = self.f1 if front else self.f0
        s = 1 if front else -1
        for sd in (-1, 1):
            self.p.box(self.P(e + s * (0.0 - dip), sd * y, z), (w + 0.03, d, h + 0.03), trim, 0.012)
            self.p.box(self.P(e + s * (0.014 - dip), sd * y, z), (w, d, h), mat, 0.014)

    def grille(self, z, w, h, bars=5, mat=None, dip=0.0):
        f = self.f1 - dip
        self.p.box(self.P(f, 0, z), (w, 0.05, h), trim, 0.02)
        for k in range(bars):
            self.p.box(self.P(f + 0.018, 0, z - h / 2 + (k + 0.5) * h / bars), (w * 0.94, 0.03, h / bars * 0.32), mat or chrome, 0.005)

    def wipers(self, f, z, y):
        for s in (-0.55, 0.25):
            self.p.box(self.P(f, y * s, z), (0.42, 0.02, 0.016), trim, rot=(0, -6, 0))

    def seats(self, rows_, z, y, w=0.46, h=0.42, wheel=None):
        """Camdan görünen koltuk sırtları, başlıklar, direksiyon ve ön göğüs. rows_: f konumları."""
        for f in rows_:
            for s in y:
                self.p.box(self.P(f, s, z + h / 2 - 0.04), (w, 0.11, h), seat, 0.045, rot=(-8, 0, 0), segs=2)
                self.p.box(self.P(f - 0.05, s, z + h + 0.03), (w * 0.52, 0.075, 0.13), seat, rot=(-8, 0, 0))
        if wheel:
            f, s, zz = wheel
            self.p.box(self.P(f + 0.22, 0, zz - 0.07), (abs(s) * 2 + 0.62, 0.30, 0.12), trim, 0.03)
            m = self.p.mx(self.P(f, s, zz + 0.05), (62, 0, 0))
            self.p.tube([m @ Vector((0.17 * math.cos(2 * math.pi * k / 16), 0.17 * math.sin(2 * math.pi * k / 16), 0)) for k in range(16)], 0.013, trim, 5, closed=True)
            self.p.box(self.P(f, s, zz + 0.05), (0.32, 0.03, 0.035), trim, 0.008, rot=(62 - 90, 0, 0))

    def boxy_front(self, z, half, dip=0.0, lw=0.30, lh=0.17, bars=5):
        """Köşeli burun: krom çerçeveli dikdörtgen farlar, köşede turuncu sinyal, siyah ızgarada krom çıtalar."""
        f = self.f1 - dip
        gw = 2 * (half - 0.115 - lw) - 0.03
        self.p.box(self.P(f - 0.01, 0, z), (gw, 0.06, lh + 0.02), trim, 0.012)
        for k in range(bars):
            self.p.box(self.P(f + 0.022, 0, z - lh / 2 + (k + 0.5) * lh / bars), (gw * 0.97, 0.022, lh / bars * 0.34), chrome, 0.004)
        for x in (-gw / 2, gw / 2):
            self.p.box(self.P(f + 0.018, x, z), (0.018, 0.034, lh + 0.025), chrome, 0.005)
        for q in (z - lh / 2 - 0.012, z + lh / 2 + 0.012):
            self.p.box(self.P(f + 0.016, 0, q), (2 * half - 0.10, 0.032, 0.016), chrome, 0.004)
        for s in (-1, 1):
            c = s * (half - 0.115 - lw / 2)
            self.p.box(self.P(f - 0.005, c, z), (lw + 0.022, 0.07, lh + 0.020), chrome, 0.018, segs=2)
            self.p.box(self.P(f + 0.018, c, z), (lw - 0.020, 0.05, lh - 0.022), headl, 0.022, segs=2)
            # Köşeyi dönen sinyal
            a, b = s * (half - 0.112), s * (half + 0.006)
            pts = [(a, -(f + 0.030)), (b - s * 0.035, -(f + 0.022)), (b, -(f - 0.020)), (b, -(f - 0.115)), (a, -(f - 0.115))]
            self.p.prism(pts, z - lh / 2 + 0.004, z + lh / 2 - 0.004, amber, bottom=True)

    def boxy_back(self, z, half, dip=0.0, lw=0.32, lh=0.18):
        """Üç bölmeli köşeli stop."""
        f = self.f0 + dip
        for s in (-1, 1):
            c = s * (half - lw / 2)
            self.p.box(self.P(f + 0.005, c, z), (lw + 0.022, 0.07, lh + 0.022), trim, 0.012)
            self.p.box(self.P(f - 0.014, c + s * lw * 0.12, z), (lw * 0.70, 0.05, lh), taill, 0.012)
            self.p.box(self.P(f - 0.014, c - s * lw * 0.37, z + lh * 0.24), (lw * 0.22, 0.05, lh * 0.46), white, 0.010)
            self.p.box(self.P(f - 0.014, c - s * lw * 0.37, z - lh * 0.26), (lw * 0.22, 0.05, lh * 0.44), amber, 0.010)

    def guards(self, front, z, y, h=0.17):
        """Tamponun kauçuk babaları."""
        for s in (-1, 1):
            self.p.box(self.P((self.f1 + 0.070) if front else (self.f0 - 0.070), s * y, z), (0.075, 0.07, h), trim, 0.022, segs=2)

    def lips(self, mat=None):
        """Çamurluk ağzında kabarık dudak."""
        for w in self.wheels:
            R = self.r * self.arch
            for s in (-1, 1):
                pts = []
                for k in range(11):
                    a = math.pi * k / 10
                    f, z = w + (R + 0.012) * math.cos(a), max(self.sill + 0.01, self.r + (R + 0.012) * math.sin(a))
                    pts.append(self.P(f, s * (self.side_y(f, z) + 0.004), z))
                self.p.tube(pts, 0.022, mat or paint, 4)

    def flaps(self):
        for w in self.wheels:
            for s in (-1, 1):
                self.p.box(self.P(w - self.r * 1.22, s * (self.W / 2 - 0.17), 0.27), (0.20, 0.014, 0.17), trim, 0.004)

    def exhaust(self):
        self.p.cyl(self.P(self.f0 - 0.03, 0.42, 0.24), 0.032, 0.16, steel, rot=(90, 0, 0), verts=10)


def eski_binek(c, tampon):
    """Taksi ve sedanın ortak köşeli kabini, doğraması ve lambaları."""
    c.yuv = 0.42
    c.body()
    c.cabin(0.93, 1.43, (-1.44, 0.94), (-1.02, 0.30), 0.765, 0.635, [(0.03, 0.44), (0.50, 0.93)], sill=0.08, corner=0.11, head=0.07)
    c.lips()
    for f in (0.86, -0.12, -1.0):
        c.vline(f, 0.34 if f > -0.9 else 0.74, 0.92)
    for f in (0.04, -0.84):
        c.handle(f, 0.865)
    c.mirror(0.74, 0.955, chrome)
    c.bumper(True, 0.42, 0.15, tampon)
    c.bumper(False, 0.44, 0.15, tampon)
    c.guards(True, 0.42, 0.46)
    c.guards(False, 0.44, 0.46)
    c.boxy_front(0.665, 0.785, dip=0.012)
    c.boxy_back(0.70, 0.765, dip=0.015)
    c.seats((0.02, -0.92), 0.93, (-0.34, 0.34), wheel=(0.50, 0.36, 0.98))
    c.wipers(0.93, 0.965, 0.6)
    c.exhaust()
    c.flaps()


BINEK_KAPUT = [(-2.1, 0.90), (-1.95, 0.945), (-1.1, 0.96), (0.9, 0.945), (1.75, 0.885), (2.0, 0.85), (2.1, 0.80)]
BINEK_PLAN = [(-2.1, 0.95), (-1.7, 0.99), (0, 1.0), (1.5, 0.99), (2.1, 0.945)]


@asset
def car_taxi():
    # Köşeli eski taksi: sarı, lacivert damalı, tepesinde ışıklı kutu (yazısız)
    c = Car("Str_CarTaxi", 4.15, 1.72, (-1.24, 1.27), 0.33, BINEK_KAPUT, BINEK_PLAN, belt_r=0.09, bulge=0.028)
    eski_binek(c, trim)
    c.p.box(c.P(c.f0 - 0.012, 0, 0.70), (0.52, 0.03, 0.15), butter, 0.008)
    # Dama kuşağı: iki sıra küçük kare, kapılar boyunca
    n = 62
    for s in (-1, 1):
        for k in range(n):
            for row in range(2):
                if (k + row) % 2:
                    continue
                f0, f1 = lerp(-1.95, 1.80, k / n), lerp(-1.95, 1.80, (k + 1) / n)
                z0 = 0.700 + row * 0.055
                q = [(f0, z0), (f1, z0), (f1, z0 + 0.055), (f0, z0 + 0.055)]
                pts = [c.P(f, s * (c.side_y(f, z) + 0.006), z) for f, z in q]
                if max(c.bottom(f0), c.bottom(f1)) > z0 - 0.02:
                    continue
                c.p.add(pts, [[0, 1, 2, 3] if s > 0 else [3, 2, 1, 0]], check)
    c.p.box(c.P(-0.34, 0, 1.545), (0.50, 0.18, 0.045), trim, 0.015)
    c.p.box(c.P(-0.34, 0, 1.635), (0.46, 0.15, 0.145), lit, 0.045, segs=3)
    return c.p


@asset
def car_sedan():
    # Köşeli eski sedan: krom çıta, krom tampon
    c = Car("Str_CarSedan", 4.25, 1.70, (-1.26, 1.30), 0.34, [(f * 1.024, z) for f, z in BINEK_KAPUT], [(f * 1.024, w) for f, w in BINEK_PLAN], belt_r=0.10, bulge=0.030)
    eski_binek(c, cbump)
    c.hstrip(-2.0, 2.0, 0.62, 0.045, 0.016, cbump)
    return c.p


@asset
def car_hatch():
    # Küçük hatchback: kısa, eğik arka cam, arka direkte hava ızgarası
    c = Car("Str_CarHatch", 3.45, 1.60, (-1.05, 1.10), 0.31,
            [(-1.72, 0.86), (-1.6, 0.93), (-0.8, 0.95), (0.72, 0.94), (1.35, 0.875), (1.6, 0.835), (1.72, 0.79)],
            [(-1.72, 0.93), (-1.3, 0.99), (0, 1.0), (1.2, 0.99), (1.72, 0.935)], belt_r=0.09, bulge=0.028)
    c.yuv = 0.42
    c.body()
    c.cabin(0.92, 1.45, (-1.66, 0.84), (-1.26, 0.22), 0.715, 0.615, [(0.03, 0.47), (0.54, 0.86)], corner=0.11, sill=0.09, head=0.07)
    c.lips()
    for f in (0.78, -0.36):
        c.vline(f, 0.32, 0.90)
    c.hstrip(-1.62, 1.6, 0.56, 0.045, 0.016, trim)
    c.handle(-0.20, 0.80)
    c.mirror(0.66, 0.945, chrome)
    c.bumper(True, 0.40, 0.15, cbump)
    c.bumper(False, 0.42, 0.15, cbump)
    c.guards(True, 0.40, 0.42)
    c.guards(False, 0.42, 0.42)
    c.boxy_front(0.645, 0.720, dip=0.012, lw=0.27)
    c.boxy_back(0.70, 0.71, dip=0.015, lw=0.26)
    for s in (-1, 1):
        for k in range(4):
            f = -1.40 + 0.004 * k
            c.p.box(c.P(f, s * (0.715 - (0.98 + 0.045 * k - 0.92) * 0.19), 0.985 + 0.045 * k), (0.02, 0.16, 0.018), trim, 0.004)
    c.seats((0.02, -0.86), 0.92, (-0.32, 0.32), 0.42, wheel=(0.44, 0.33, 0.97))
    c.wipers(0.84, 0.96, 0.55)
    c.p.box(c.P(-1.625, 0, 1.02), (0.40, 0.018, 0.016), trim, rot=(0, 10, 0))
    c.exhaust()
    c.flaps()
    return c.p


@asset
def car_van():
    # Panelvan: iki renkli, kapalı kasa, tavanda ahşap tabanlı bagaj
    c = Car("Str_CarVan", 4.35, 1.80, (-1.30, 1.42), 0.34,
            [(-2.17, 1.02), (1.05, 1.02), (1.5, 1.0), (1.95, 0.95), (2.17, 0.88)],
            [(-2.17, 0.98), (-1.9, 1.0), (1.4, 1.0), (1.9, 0.975), (2.17, 0.935)], belt_r=0.08, bulge=0.02)
    c.yuv = 0.42
    c.lower, c.split = lowmint, 0.80
    c.body()
    c.cabin(1.00, 1.92, (-2.13, 1.76), (-2.08, 1.02), 0.875, 0.80, [(0.05, 0.25)], corner=0.12, sill=0.06, head=0.17)
    c.lips(lowmint)
    for f in (1.22, 0.32, -1.0):
        c.vline(f, 0.34, 0.98)
    c.hstrip(-2.05, 2.05, 0.80, 0.022, 0.010, chrome)
    c.handle(0.46, 0.90)
    c.mirror(1.30, 1.14, chrome)
    c.bumper(True, 0.42, 0.17, cbump)
    c.bumper(False, 0.42, 0.16, cbump)
    c.guards(True, 0.42, 0.50, 0.19)
    c.guards(False, 0.42, 0.50)
    c.boxy_front(0.690, 0.815, dip=0.010, lh=0.18)
    c.boxy_back(0.74, 0.80, dip=0.010, lw=0.16, lh=0.30)
    c.seats((0.62,), 1.00, (-0.42, 0.42), 0.50, 0.48, wheel=(1.18, 0.42, 1.08))
    c.wipers(1.74, 1.045, 0.66)
    c.exhaust()
    c.flaps()
    # Kasanın yan panelleri ve arka kapı ayrığı
    for s in (-1, 1):
        for f0, f1 in ((-1.95, -1.08), (-0.92, 0.16)):
            c.p.box(c.P((f0 + f1) / 2, s * 0.851, 1.40), (0.02, f1 - f0, 0.52), paint, 0.008, rot=(0, -5.0 * s, 0))
    c.p.box(c.P(-2.135, 0, 1.28), (0.014, 0.02, 1.0), trim)
    c.p.box(c.P(-2.16, 0.10, 1.00), (0.12, 0.03, 0.03), chrome, 0.008)
    # Tavan bagajı
    for k in range(7):
        c.p.box(c.P(-0.75, -0.48 + k * 0.16, 2.052), (0.135, 1.75, 0.022), woodl, 0.005)
    for z, y in ((2.045, 0.62), (2.170, 0.66)):
        c.p.tube([c.P(0.18, -y + 0.10, z), c.P(0.24, 0, z), c.P(0.18, y - 0.10, z), c.P(0.10, y, z), c.P(-1.60, y, z), c.P(-1.70, y - 0.10, z), c.P(-1.70, -y + 0.10, z), c.P(-1.60, -y, z), c.P(0.10, -y, z)], 0.018, cbump, 6, closed=True)
    for f in (0.02, -0.76, -1.54):
        for s in (-1, 1):
            c.p.tube([c.P(f, s * 0.66, 2.17), c.P(f, s * 0.64, 2.04), c.P(f, s * 0.72, 1.985)], 0.016, cbump, 6)
    return c.p


@asset
def car_minibus():
    # Dolmuş: iki renk, sıra sıra cam, yanda katlanır kapı, tavanda havalandırma
    c = Car("Str_CarMinibus", 5.15, 1.94, (-1.55, 1.62), 0.36,
            [(-2.57, 1.08), (2.0, 1.08), (2.35, 1.03), (2.57, 0.94)],
            [(-2.57, 0.97), (-2.2, 1.0), (1.9, 1.0), (2.3, 0.98), (2.57, 0.94)], sill=0.28, belt_r=0.07, bulge=0.02)
    c.yuv = 0.42
    c.lower, c.split = lowblue, 0.86
    c.body()
    c.cabin(1.06, 2.12, (-2.52, 2.40), (-2.44, 2.02), 0.945, 0.86,
            [(0.03, 0.18), (0.215, 0.40), (0.425, 0.60), (0.625, 0.79), (0.815, 0.965)], corner=0.16, sill=0.06, head=0.17)
    c.lips(lowblue)
    c.hstrip(-2.45, 2.42, 0.86, 0.022, 0.012, chrome, n=12)
    c.hstrip(-2.45, 2.42, 0.60, 0.050, 0.018, cbump)
    # Katlanır kapı: iki kanat, camlı (sağ yan)
    for s, f0, f1 in ((-1, 0.36, 0.72), (-1, 0.74, 1.10)):
        for a, b, z0, z1, m, o in ((f0, f1, 0.34, 1.80, lowblue, 0.0),):
            y = c.side_y((a + b) / 2, 0.8)
            c.p.box(c.P((a + b) / 2, s * (y + 0.004), 0.70), (0.020, b - a, 0.72), m, 0.006)
            c.p.box(c.P((a + b) / 2, s * (y + 0.016), 0.55), (0.014, b - a - 0.12, 0.26), m, 0.006)
            c.p.box(c.P((a + b) / 2, s * (y + 0.016), 0.88), (0.014, b - a - 0.12, 0.22), m, 0.006)
    c.p.box(c.P(0.73, -0.99, 0.33), (0.08, 0.80, 0.03), cbump, 0.008)
    c.vline(1.92, 0.36, 1.04)
    c.handle(1.98, 0.96)
    c.mirror(2.02, 1.30, chrome)
    c.bumper(True, 0.44, 0.18, cbump)
    c.bumper(False, 0.46, 0.17, cbump)
    c.guards(True, 0.44, 0.55, 0.20)
    c.guards(False, 0.46, 0.55)
    c.boxy_front(0.755, 0.885, dip=0.010, lw=0.31, lh=0.19)
    c.boxy_back(0.82, 0.87, dip=0.010, lw=0.17, lh=0.32)
    c.seats((1.32,), 1.06, (-0.45, 0.45), 0.52, 0.46, wheel=(1.86, 0.45, 1.14))
    c.seats((0.0, -1.45), 1.06, (-0.42, 0.42), 0.66, 0.34)
    c.wipers(2.42, 1.105, 0.72)
    c.exhaust()
    c.flaps()
    for s in (-0.72, 0.72):
        c.p.box(c.P(1.86, s, 2.205), (0.10, 0.07, 0.05), amber, 0.02)
    c.p.box(c.P(-0.35, 0, 2.225), (0.60, 0.62, 0.05), trim, 0.02)
    c.p.box(c.P(-0.35, 0, 2.255), (0.52, 0.54, 0.03), cbump, 0.012)
    return c.p


@asset
def wheel():
    # Tek teker, yarıçap 0,33; köken merkez, dönme ekseni X, jant +X yüzünde (Unity'de -X). Her araçta 4 kopya döner.
    p = Part("Str_Wheel", smooth=40)
    R, w = 0.33, 0.19
    m = Matrix.Rotation(math.radians(90), 4, "Y")
    prof = [(R * 0.62, -w / 2 + 0.01), (R * 0.88, -w / 2), (R * 0.965, -w / 2 + 0.018), (R, -w / 2 + 0.040), (R, w / 2 - 0.040), (R * 0.965, w / 2 - 0.018), (R * 0.88, w / 2), (R * 0.70, w / 2 - 0.004), (R * 0.66, w / 2 - 0.016)]
    p.lathe(prof, rubber, 16, m, cap=False)
    p.lathe([(R * 0.62, -w / 2 + 0.01), (0.0005, -w / 2 + 0.012)], trim, 12, m, cap=False)
    p.lathe([(R * 0.670, w / 2 - 0.014), (R * 0.655, w / 2 + 0.004), (R * 0.61, w / 2 + 0.002), (R * 0.565, w / 2 - 0.018), (R * 0.40, w / 2 - 0.016), (R * 0.34, w / 2 - 0.004), (R * 0.31, w / 2 + 0.010), (0.0005, w / 2 + 0.016)], hub, 14, m, cap=False)
    for k in range(8):
        a = 2 * math.pi * k / 8
        p.box((w / 2 - 0.0145, R * 0.48 * math.cos(a), R * 0.48 * math.sin(a)), (0.008, 0.044, 0.020), trim, rot=(math.degrees(a), 0, 0))
    return p


# ---------------- Cepheler ----------------
def facade(p, x0, x1, z0, z1, holes, mat, y=0.0, depth=0.16, reveal=None):
    """-Y'ye bakan duvar; holes: (x, z, genişlik, yükseklik) alt-orta. Boşlukların yanakları da örülür."""
    xs = sorted({x0, x1, *[round(h[0] - h[2] / 2, 4) for h in holes], *[round(h[0] + h[2] / 2, 4) for h in holes]})
    zs = sorted({z0, z1, *[round(h[1], 4) for h in holes], *[round(h[1] + h[3], 4) for h in holes]})
    for a, b in zip(xs, xs[1:]):
        for c, d in zip(zs, zs[1:]):
            mx, mz = (a + b) / 2, (c + d) / 2
            if any(abs(mx - h[0]) < h[2] / 2 and h[1] < mz < h[1] + h[3] for h in holes):
                continue
            p.quad((a, y, c), (b, y, c), (b, y, d), (a, y, d), mat)
    for hx, hz, w, h in holes:
        a, b, c, d, e = hx - w / 2, hx + w / 2, hz, hz + h, y + depth
        r = reveal or mat
        p.quad((a, y, c), (a, y, d), (a, e, d), (a, e, c), r)
        p.quad((b, y, d), (b, y, c), (b, e, c), (b, e, d), r)
        p.quad((a, y, d), (b, y, d), (b, e, d), (a, e, d), r)
        p.quad((b, y, c), (a, y, c), (a, e, c), (b, e, c), r)


def window(p, x, z, w, h, rnd, frame=None, y=0.0, light=0.3, sill=True, shutters=None, flowers=0.0, bars=1, curtain=0.5):
    f = frame or white
    g = y + 0.13
    p.quad((x - w / 2, g, z), (x + w / 2, g, z), (x + w / 2, g, z + h), (x - w / 2, g, z + h), lit if rnd.random() < light else win)
    t = 0.07
    for sx in (-1, 1):
        p.box((x + sx * (w / 2 - t / 2), g - 0.035, z + h / 2), (t, 0.07, h), f, 0.01)
    for zz in (z + t / 2, z + h - t / 2, z + h * 0.68):
        p.box((x, g - 0.035, zz), (w - t, 0.06, t * 0.8), f, 0.01)
    for k in range(bars):
        p.box((x + (k + 1) * w / (bars + 1) - w / 2, g - 0.03, z + h / 2), (0.045, 0.05, h - t), f, 0.008)
    if rnd.random() < curtain:
        p.box((x - w * 0.27, g - 0.008, z + h * 0.5), (w * 0.36, 0.012, h * 0.92), clothw)
    if sill:
        p.box((x, y - 0.05, z - 0.045), (w + 0.24, 0.24, 0.085), curb, 0.018)
    if shutters:
        for sx in (-1, 1):
            cx = x + sx * (w / 2 + 0.25)
            p.box((cx, y - 0.03, z + h / 2), (0.44, 0.05, h), shutters, 0.012)
            for k in range(5):
                p.box((cx, y - 0.062, z + h * (0.14 + 0.18 * k)), (0.33, 0.018, 0.05), shutters, 0.006)
    if rnd.random() < flowers:
        flowerbox(p, x, y - 0.14, z + 0.07, w * 0.9, rnd)


def flowerbox(p, x, y, z, w, rnd):
    p.box((x, y, z), (w, 0.2, 0.17), terra, 0.02)
    n = max(3, int(w / 0.14))
    for k in range(n):
        xx = x - w / 2 + (k + 0.5) * w / n
        p.blob((xx, y - rnd.uniform(0, 0.04), z + 0.12), (0.2, 0.2, 0.17), rnd.choice([leafa, leafc]), rnd, 1)
        if k % 2 == 0:
            p.blob((xx + 0.03, y - 0.07, z + 0.19), (0.10, 0.10, 0.09), rnd.choice([pink, coral, butter, velvet]), rnd, 1)


def balcony(p, x, z, w, d, rail, rnd, wash=True):
    p.box((x, -d / 2, z - 0.06), (w, d, 0.13), curb, 0.02)
    for s in (-1, 1):
        p.box((x + s * (w / 2 - 0.2), -d * 0.35, z - 0.2), (0.12, d * 0.6, 0.18), curb, 0.03)
    n = int(w / 0.13)
    for k in range(n + 1):
        p.box((x - w / 2 + 0.03 + k * (w - 0.06) / n, -d + 0.03, z + 0.45), (0.022, 0.022, 0.86), rail)
    for s in (-1, 1):
        for k in range(1, 5):
            p.box((x + s * (w / 2 - 0.03), -d + 0.03 + k * (d - 0.05) / 5, z + 0.45), (0.022, 0.022, 0.86), rail)
        p.box((x + s * (w / 2 - 0.03), -d / 2, z + 0.90), (0.05, d, 0.045), rail, 0.01)
    p.box((x, -d + 0.03, z + 0.90), (w, 0.05, 0.045), rail, 0.01)
    if wash:
        for k in range(3):
            m = rnd.choice([clothw, coral, skyb, butter, pink, mint])
            p.box((x - w * 0.3 + k * w * 0.3, -d - 0.03, z + 0.62), (w * 0.23, 0.025, rnd.uniform(0.42, 0.62)), m, 0.008)
    else:
        for s in (-1, 1):
            p.lathe([(0.10, 0), (0.15, 0.25)], terra, 10, Matrix.Translation((x + s * w * 0.33, -d + 0.22, z)))
            p.blob((x + s * w * 0.33, -d + 0.22, z + 0.42), (0.42, 0.40, 0.44), leafa, rnd, 1)


def awning(p, x, z, w, a, b, d=1.1, drop=0.42, scallop=0.17):
    n = max(4, int(round(w / 0.32)))
    s = w / n
    for k in range(n):
        m = a if k % 2 else b
        x0, x1 = x - w / 2 + k * s, x - w / 2 + (k + 1) * s
        p.quad((x0, 0, z), (x0, -d, z - drop), (x1, -d, z - drop), (x1, 0, z), m)
        p.quad((x0, 0, z - 0.03), (x1, 0, z - 0.03), (x1, -d, z - drop - 0.03), (x0, -d, z - drop - 0.03), m)
        c = (x0 + x1) / 2
        pts = [(x0, z - drop), (x0, z - drop - scallop * 0.6)] + [(c - s / 2 * math.cos(math.radians(t)), z - drop - scallop * 0.6 - scallop * 0.4 * math.sin(math.radians(t))) for t in (45, 90, 135)] + [(x1, z - drop - scallop * 0.6), (x1, z - drop)]
        p.plate(pts, -d, 0.02, m)
    for sd in (-1, 1):
        xx = x + sd * w / 2
        p.add([(xx, 0, z), (xx, -d, z - drop), (xx, 0, z - drop)], [[0, 1, 2], [2, 1, 0]], a)
        p.tube([(xx, 0, z - drop - 0.35), (xx, -d + 0.05, z - drop - 0.02)], 0.014, green, 5)


def tiled_roof(p, w, d, z, h=1.5, over=0.35, chimney=None):
    e = over
    y0, y1, ym = -e, d + e, d / 2
    a, b = -w / 2 - e * 0.5, w / 2 + e * 0.5
    t = 0.10
    p.quad((a, y0, z), (b, y0, z), (b, ym, z + h), (a, ym, z + h), roof)
    p.quad((b, y1, z), (a, y1, z), (a, ym, z + h), (b, ym, z + h), roof)
    p.quad((a, y0, z - t), (b, y0, z - t), (b, y0, z), (a, y0, z), roof)
    p.quad((a, y0 + 0.02, z - t), (a, y1, z - t), (b, y1, z - t), (b, y0 + 0.02, z - t), curb)
    for s, x in ((-1, a), (1, b)):
        f = [[0, 1, 2]] if s > 0 else [[2, 1, 0]]
        p.add([(x, y0, z), (x, y1, z), (x, ym, z + h)], f, cream)
    # Mahya ve ön kenarda yuvarlak kiremit ucu
    p.tube([(a - 0.03, ym, z + h + 0.02), (b + 0.03, ym, z + h + 0.02)], 0.085, roof, 6)
    n = int((b - a) / 0.25)
    for k in range(n):
        p.cyl((a + (k + 0.5) * (b - a) / n, y0 + 0.10, z + 0.055), 0.066, 0.26, roof, rot=(90 - 25, 0, 0), verts=6)
    p.tube([(a, y0 - 0.05, z - 0.02), (b, y0 - 0.05, z - 0.02)], 0.055, green, 6)
    if chimney:
        x, ch = chimney
        p.box((x, d * 0.42, z + h * 0.8 + ch / 2 - 0.2), (0.55, 0.45, ch), terra, 0.02)
        p.box((x, d * 0.42, z + h * 0.8 + ch - 0.18), (0.68, 0.58, 0.10), curb, 0.02)
        for s in (-0.13, 0.13):
            p.cyl((x + s, d * 0.42, z + h * 0.8 + ch - 0.02), 0.08, 0.24, terra, verts=8)


def shell(p, w, d, h, mat):
    """Yanlar, arka ve üst (ön yüzü cephe çizer)."""
    a, b = -w / 2, w / 2
    p.quad((a, d, 0), (a, 0, 0), (a, 0, h), (a, d, h), mat)
    p.quad((b, 0, 0), (b, d, 0), (b, d, h), (b, 0, h), mat)
    p.quad((b, d, 0), (a, d, 0), (a, d, h), (b, d, h), mat)
    p.quad((a, 0, h), (b, 0, h), (b, d, h), (a, d, h), conc)


def room(p, x0, x1, y0, y1, z1, wall, floor, back=None):
    """İçeri bakan oda kutusu (vitrin ya da kapı arkası)."""
    p.quad((x0, y1, 0.02), (x1, y1, 0.02), (x1, y1, z1), (x0, y1, z1), back or wall)
    p.quad((x0, y0, 0.02), (x0, y1, 0.02), (x0, y1, z1), (x0, y0, z1), wall)
    p.quad((x1, y1, 0.02), (x1, y0, 0.02), (x1, y0, z1), (x1, y1, z1), wall)
    p.quad((x0, y0, 0.02), (x1, y0, 0.02), (x1, y1, 0.02), (x0, y1, 0.02), floor)
    p.quad((x0, y1, z1), (x1, y1, z1), (x1, y0, z1), (x0, y0, z1), wall)


# Dükkan zemini: kapı boşluğu (DOOR_W x 2,25) ve arkasında yana dönen cep; giren yaya cebe sapınca dışarıdan görünmez.
DOOR_W, DOOR_H = 1.15, 2.25


def shopfront(p, w, door_x, disp, wall, frame, g=3.3, pocket=1, extra=()):
    """disp ve extra: vitrin/pencere boşlukları (x merkez, alt, genişlik, yükseklik). pocket: cebin yönü (+1 sağ, -1 sol)."""
    facade(p, -w / 2, w / 2, 0, g, [(door_x, 0, DOOR_W, DOOR_H), *([disp] if disp else []), *extra], wall, depth=0.18, reveal=frame if disp else wall)
    for a, b in ((-w / 2, door_x - DOOR_W / 2), (door_x + DOOR_W / 2, w / 2)):
        if b - a > 0.05:
            p.box(((a + b) / 2, -0.03, 0.17), (b - a, 0.08, 0.34), conc, 0.012)
    # Kapı arkası: karanlık geçit, dipte vitrinin arkasına (pocket yönüne) dönen cep
    x0, x1 = door_x - DOOR_W / 2, door_x + DOOR_W / 2
    y0, y1, y2, zc, side = 0.18, 1.0, 2.3, 2.5, 1.9
    a, b = (x1, x1 + side) if pocket > 0 else (x0 - side, x0)
    far, near = (b, x0) if pocket > 0 else (a, x1)
    m = innerd
    p.quad((min(far, near), y2, 0.02), (max(far, near), y2, 0.02), (max(far, near), y2, zc), (min(far, near), y2, zc), m)
    for x, ya, yb, right in ((near, y0, y2, pocket < 0), (x1 if pocket > 0 else x0, y0, y1, pocket > 0), (far, y1, y2, pocket > 0)):
        q = [(x, ya, 0.02), (x, yb, 0.02), (x, yb, zc), (x, ya, zc)]
        p.quad(*(q[::-1] if right else q), m)
    p.quad((b, y1, 0.02), (a, y1, 0.02), (a, y1, zc), (b, y1, zc), m)
    for xa, xb, ya, yb in ((x0, x1, y0, y2), (a, b, y1, y2)):
        p.quad((xa, ya, 0.02), (xb, ya, 0.02), (xb, yb, 0.02), (xa, yb, 0.02), m)
        p.quad((xa, yb, zc), (xb, yb, zc), (xb, ya, zc), (xa, ya, zc), m)
    beads(p, door_x, 0.24)
    # Kapı çerçevesi, üst cam, içeri açık kanat
    for s in (-1, 1):
        p.box((door_x + s * (DOOR_W / 2 + 0.04), -0.01, DOOR_H / 2 + 0.03), (0.12, 0.12, DOOR_H + 0.06), frame, 0.015)
    p.box((door_x, -0.01, DOOR_H + 0.05), (DOOR_W + 0.2, 0.12, 0.12), frame, 0.015)
    p.box((door_x, 0.02, 0.012), (DOOR_W, 0.36, 0.05), curb, 0.01)
    hx = x0 + 0.03 if pocket > 0 else x1 - 0.03  # açık kanat cebin karşı yanında
    p.box((hx, 0.62, 1.12), (0.05, 0.86, 2.14), frame, 0.012)
    p.box((hx, 0.62, 1.45), (0.06, 0.62, 1.1), win)
    if not disp:
        return
    dx, dz, dw, dh = disp
    # Vitrin: çerçeve, kayıtlar, sığ ışıklı bölme
    x0, x1 = dx - dw / 2, dx + dw / 2
    room(p, x0 + 0.01, x1 - 0.01, 0.18, 0.95, dz + dh + 0.05, inner, woodl, inner)
    p.quad((x0, 0.94, dz + dh - 0.35), (x1, 0.94, dz + dh - 0.35), (x1, 0.94, dz + dh), (x0, 0.94, dz + dh), lit)
    t = 0.08
    for s in (-1, 1):
        p.box((dx + s * (dw / 2 - t / 2), 0.05, dz + dh / 2), (t, 0.12, dh), frame, 0.012)
    for z in (dz + t / 2, dz + dh - t / 2, dz + dh * 0.78):
        p.box((dx, 0.05, z), (dw - t, 0.10, t * 0.8), frame, 0.012)
    k = max(1, int(dw / 1.3))
    for i in range(1, k + 1):
        p.box((x0 + i * dw / (k + 1), 0.05, dz + dh * 0.39), (0.05, 0.08, dh * 0.78), frame, 0.01)
    p.box((dx, -0.05, dz - 0.05), (dw + 0.2, 0.24, 0.09), curb, 0.018)


def beads(p, x, y):
    """Kapıda boncuk perde: içerinin görünmesini keser, oyuncunun giremediği kapı açık boşluk gibi durmaz."""
    n = 15
    rnd = random.Random(int(x * 100))
    cols = [butter, coral, white, mint, butter, skyb]
    p.box((x, y, DOOR_H - 0.03), (DOOR_W, 0.05, 0.05), woodd, 0.008)
    for k in range(n):
        xx = x - DOOR_W / 2 + (k + 0.5) * DOOR_W / n
        z, i = DOOR_H - 0.06, k
        while z > 0.16:
            h = rnd.uniform(0.16, 0.26)
            w = DOOR_W / n * 0.36
            p.add([(xx - w, y, max(0.12, z - h)), (xx + w, y, max(0.12, z - h)), (xx + w, y, z - 0.012), (xx - w, y, z - 0.012)], [[0, 1, 2, 3]], cols[i % len(cols)])
            z -= h
            i += 1


def signboard(p, x, z, w, h, back, edge):
    p.box((x, -0.09, z), (w, 0.16, h), edge, 0.03)
    p.box((x, -0.165, z), (w - 0.14, 0.03, h - 0.14), back, 0.012)


def corner_quoins(p, w, h, mat, step=0.62):
    for s in (-1, 1):
        for k in range(int(h / step)):
            ww = 0.42 if k % 2 else 0.30
            p.box((s * (w / 2 - ww / 2 + 0.02), -0.012, (k + 0.5) * step), (ww, 0.05, step - 0.06), mat, 0.012)


def drainpipe(p, x, h):
    p.tube([(x, -0.08, h), (x, -0.08, 0.25), (x, -0.2, 0.12)], 0.045, green, 7)
    for z in (0.8, h * 0.5, h - 0.6):
        p.cyl((x, -0.08, z), 0.062, 0.05, green, verts=8)


@asset
def shop_bakery():
    # Fırın: ahşap cumba, tuğla fırın ağzı, vitrinde ekmek, simit tabela
    rnd = random.Random(11)
    w, d, g, h = 6.5, 6.0, 3.35, 9.2
    p = Part("Str_ShopBakery")
    shell(p, w, d, h, apricot)
    shopfront(p, w, 2.15, (-1.0, 0.62, 3.7, 1.75), apricot, woodd, g, pocket=-1)
    # Raflarda ekmek ve simit
    for z in (0.66, 1.12):
        p.box((-1.0, 0.55, z), (3.5, 0.5, 0.05), woodl, 0.01)
        for k in range(11):
            x = -2.55 + k * 0.31
            if z < 1:
                p.sphere((x, 0.5, z + 0.10), (0.20, 0.36, 0.17), pastry, 8, 5)
            elif k % 3:
                p.ring((x, 0.42, z + 0.09), 0.085, 0.032, pastry, rot=(65, 0, 0), seg=12, verts=6)
            else:
                p.sphere((x, 0.5, z + 0.1), (0.26, 0.24, 0.18), pastry, 8, 5)
    signboard(p, -1.0, 2.95, 4.1, 0.56, cream, woodd)
    p.ring((-2.35, -0.21, 2.95), 0.16, 0.055, pastry, rot=(90, 0, 0), seg=18, verts=8)
    p.ring((0.35, -0.21, 2.95), 0.16, 0.055, pastry, rot=(90, 0, 0), seg=18, verts=8)
    p.sphere((-1.0, -0.2, 2.95), (0.95, 0.12, 0.26), pastry, 14, 6)
    for k in range(4):
        p.box((-1.27 + k * 0.18, -0.262, 2.97), (0.03, 0.02, 0.17), cream, 0.006, rot=(0, 25, 0))
    awning(p, -1.0, 2.66, 4.0, cream, coral, 1.15)
    # Yana asılı simit tabela
    p.tube([(3.0, 0, 3.1), (3.0, -0.85, 3.1)], 0.02, iron, 6)
    p.ring((3.0, -0.62, 2.72), 0.24, 0.07, pastry, rot=(0, 90, 0), seg=20, verts=8)
    p.tube([(3.0, -0.62, 3.1), (3.0, -0.62, 3.0)], 0.01, iron, 5)
    # Üst katlar: ortada ahşap cumba
    p.box((0, -0.04, g + 0.06), (w + 0.12, 0.24, 0.16), curb, 0.025)
    holes = [(s * 2.35, z, 1.0, 1.5) for s in (-1, 1) for z in (4.25, 7.0)]
    facade(p, -w / 2, w / 2, g, h, holes, apricot)
    for x, z, ww, hh in holes:
        window(p, x, z, ww, hh, rnd, shutters=green, flowers=0.6)
    cw, cd = 2.5, 0.8
    p.box((0, -cd / 2, 6.35), (cw, cd, 4.7), woodd, 0.03)
    for z in (4.05, 6.55, 8.68):
        p.box((0, -cd / 2 - 0.02, z), (cw + 0.12, cd + 0.10, 0.13), woodl, 0.02)
    for z in (4.62, 7.05):
        for k in range(3):
            x = -0.78 + k * 0.78
            p.box((x, -cd - 0.01, z + 0.62), (0.62, 0.04, 1.32), woodl, 0.012)
            p.box((x, -cd - 0.025, z + 0.62), (0.50, 0.04, 1.2), lit if (k + int(z)) % 3 == 0 else win, 0.004)
            p.box((x, -cd - 0.05, z + 0.86), (0.50, 0.02, 0.035), woodl)
        for s in (-1, 1):
            p.box((s * (cw / 2 + 0.01), -cd / 2, z + 0.62), (0.04, 0.46, 1.2), win)
    for s in (-0.85, 0.85):
        p.add([(s - 0.07, 0, 3.55), (s + 0.07, 0, 3.55), (s + 0.07, 0, 4.0), (s - 0.07, 0, 4.0), (s - 0.07, -0.7, 4.0), (s + 0.07, -0.7, 4.0)],
              [[0, 1, 5, 4], [0, 4, 3], [1, 2, 5]], woodd)
    p.box((0, -cd / 2 + 0.02, 8.86), (cw + 0.3, cd + 0.25, 0.26), roof, 0.05)
    corner_quoins(p, w, h, cream)
    drainpipe(p, -3.05, h)
    tiled_roof(p, w, d, h + 0.05, 1.5, chimney=(1.7, 1.5))
    return p


@asset
def shop_barber():
    # Berber: adaçayı yeşili, dönen direk, makas tabela, aynalı vitrin
    rnd = random.Random(5)
    w, d, g, h = 5.0, 6.0, 3.3, 9.0
    p = Part("Str_ShopBarber")
    shell(p, w, d, h, sage)
    shopfront(p, w, -1.55, (0.95, 0.62, 2.6, 1.75), sage, white, g, pocket=1)
    # Vitrin içi: ayna, raf, şişeler, koltuk
    for x in (0.35, 1.55):
        p.box((x, 0.9, 1.65), (0.72, 0.04, 0.95), woodd, 0.02)
        p.box((x, 0.872, 1.65), (0.60, 0.03, 0.83), chrome, 0.01)
    p.box((0.95, 0.78, 1.08), (2.3, 0.26, 0.05), woodl, 0.01)
    for k in range(9):
        p.cyl((0.05 + k * 0.22, 0.75, 1.18), 0.035, 0.16, rnd.choice([mint, coral, skyb, butter, white]), verts=8)
    p.cyl((0.95, 0.48, 0.55), 0.16, 0.3, chrome, verts=12)
    p.box((0.95, 0.48, 0.80), (0.5, 0.42, 0.14), velvet, 0.04, segs=2)
    p.box((0.95, 0.68, 1.08), (0.46, 0.12, 0.48), velvet, 0.04, segs=2)
    signboard(p, 0.9, 2.93, 2.9, 0.58, signb, white)
    # Makas ve tarak simgesi
    for s in (-1, 1):
        p.ring((0.38 + 0.02, -0.2, 2.93 + s * 0.11), 0.075, 0.02, white, rot=(90, 0, 0), seg=14, verts=6)
        p.box((0.72, -0.2, 2.93 - s * 0.035), (0.56, 0.025, 0.05), white, 0.01, rot=(0, s * 11, 0))
    p.box((1.55, -0.2, 3.0), (0.62, 0.025, 0.07), white, 0.01)
    for k in range(9):
        p.box((1.28 + k * 0.067, -0.2, 2.90), (0.03, 0.025, 0.16), white)
    # Berber direği: kırmızı-beyaz-mavi sarmal
    cx, cy, z0, z1, r = -0.72, -0.24, 1.35, 2.25, 0.105
    n, m = 14, 12
    rows = [[(cx + r * math.cos(2 * math.pi * j / n), cy + r * math.sin(2 * math.pi * j / n), lerp(z0, z1, i / m)) for j in range(n)] for i in range(m + 1)]
    cols = [signr, signr, white, white, signb, signb, white, white, signr, signr, white, signb, signb, white]
    p.grid(rows, lambda i, j: cols[(j + i) % n], closed=True)
    for z in (z0 - 0.05, z1 + 0.05):
        p.cyl((cx, cy, z), 0.135, 0.11, chrome, verts=14, bevel=0.02)
        p.box((cx, cy / 2, z), (0.06, 0.24, 0.05), chrome, 0.01)
    p.sphere((cx, cy, z1 + 0.18), (0.2, 0.2, 0.2), lit, 12, 7)
    # Üst katlar: Fransız balkonu ve köşede asma
    p.box((0, -0.04, g + 0.05), (w + 0.1, 0.22, 0.15), white, 0.025)
    holes = [(-1.2, 4.1, 1.15, 1.75), (1.2, 4.1, 1.15, 1.75), (-1.2, 6.85, 1.15, 1.5), (1.2, 6.85, 1.15, 1.5)]
    facade(p, -w / 2, w / 2, g, h, holes, sage)
    for k, (x, z, ww, hh) in enumerate(holes):
        window(p, x, z, ww, hh, rnd, sill=k > 1, flowers=1.0 if k == 3 else 0, light=0.35)
        p.box((x, -0.05, z + hh + 0.10), (ww + 0.3, 0.14, 0.12), white, 0.02)
    balcony(p, 1.2, 4.05, 1.7, 0.85, iron, rnd, wash=False)
    balcony(p, -1.2, 4.05, 1.7, 0.85, iron, rnd, wash=True)
    p.box((0, 0.05, h + 0.32), (w + 0.12, 0.24, 0.70), white, 0.03)
    p.box((0, -0.02, h + 0.66), (w + 0.24, 0.42, 0.10), curb, 0.025)
    p.cyl((-1.3, 2.0, h + 0.95), 0.55, 1.2, skyb, verts=18, bevel=0.05)
    p.box((-1.3, 2.0, h + 0.18), (0.95, 0.95, 0.36), conc)
    drainpipe(p, 2.35, h)
    return p


def fruit_crate(p, x, y, z, w, d, tilt, kind, rnd):
    m = Part.mx((x, y, z), (tilt, 0, 0))
    c = Part("c")
    c.box((0, 0, 0.02), (w, d, 0.03), woodl)
    for s in (-1, 1):
        c.box((s * (w / 2 - 0.01), 0, 0.08), (0.02, d, 0.15), woodl)
        c.box((0, s * (d / 2 - 0.01), 0.08), (w, 0.02, 0.15), woodl)
    mat, r, sq = {"apple": (fruitr, 0.085, 0.9), "orange": (fruito, 0.09, 0.95), "lemon": (fruity, 0.08, 0.85), "melon": (melon, 0.24, 0.92),
                  "egg": (aubergine, 0.085, 0.8), "green": (leafb, 0.09, 0.85), "tomato": (coral, 0.08, 0.8), "leafy": (leafa, 0.17, 0.8)}[kind]
    nx, ny = max(1, int((w - 0.04) / (r * 1.85))), max(1, int((d - 0.04) / (r * 1.85)))
    for i in range(nx):
        for j in range(ny):
            xx = (i + 0.5) / nx * (w - 0.05) - (w - 0.05) / 2
            yy = (j + 0.5) / ny * (d - 0.05) - (d - 0.05) / 2
            size = (r * 2, r * 2 * (1.5 if kind == "egg" else 1), r * 2 * sq)
            c.sphere((xx + rnd.uniform(-1, 1) * r * 0.15, yy, 0.12 + r * 0.45 + rnd.uniform(0, r * 0.3)), size, mat, 7 if r < 0.12 else 10, 4 if r < 0.12 else 6)
    p.merge(c, m)


@asset
def shop_greengrocer():
    # Manav: kaldırıma taşan kasalar, elma ve karpuz tabela
    rnd = random.Random(23)
    w, d, g, h = 5.5, 6.0, 3.3, 6.6
    p = Part("Str_ShopGreengrocer")
    shell(p, w, d, h, blush)
    shopfront(p, w, 1.85, (-0.8, 0.9, 3.3, 1.45), blush, green, g, pocket=-1)
    kinds = ["apple", "orange", "lemon", "green", "tomato", "egg", "leafy", "apple"]
    for k in range(6):
        p.sphere((-2.1 + k * 0.52, 0.6, 1.03), (0.3, 0.3, 0.26), [fruito, fruity, fruitr][k % 3], 8, 5)
    # Basamaklı tezgah (kaldırımda 1,2 m)
    for row in range(3):
        y, z = -1.0 + row * 0.38, 0.32 + row * 0.24
        p.box((-0.8, y, z - 0.03), (3.4, 0.40, 0.05), woodl, rot=(18, 0, 0))
        for k in range(5):
            if row == 0 and k in (1, 2):
                if k == 1:
                    fruit_crate(p, -2.14 + 1.5 * 0.67, y, z, 1.28, 0.42, 18, "melon", rnd)
                continue
            fruit_crate(p, -2.14 + k * 0.67, y, z, 0.62, 0.38, 18, kinds[(k * 3 + row * 2) % 8], rnd)
    for x in (-2.45, -0.8, 0.85):
        for y, zz in ((-1.15, 0.26), (-0.1, 0.86)):
            p.box((x, y, zz / 2), (0.06, 0.06, zz), woodd)
    # Kapı yanında üst üste karpuz ve terazi
    for x, y, z in ((2.62 - 0.05, -0.42, 0.2), (2.62 - 0.02, -0.78, 0.2), (2.6, -0.6, 0.5)):
        p.sphere((x, y, z), (0.40, 0.40, 0.37), melon, 12, 7)
    signboard(p, -0.7, 2.92, 3.7, 0.56, cream, green)
    p.sphere((-1.75, -0.2, 2.9), (0.34, 0.09, 0.32), fruitr, 14, 7)
    p.box((-1.72, -0.21, 3.09), (0.03, 0.03, 0.11), woodd, rot=(0, 15, 0))
    p.sphere((-1.60, -0.21, 3.10), (0.16, 0.04, 0.08), leafa, 8, 4, rot=(0, -20, 0))
    half = [(0.33 * math.cos(math.radians(a)), 0.33 * math.sin(math.radians(a))) for a in range(180, 361, 18)]
    for k, m in ((1.0, melon), (0.88, white), (0.78, fruitr)):
        p.plate([(-0.7 + x * k, 3.06 + z * k) for x, z in half], -0.18 - (1 - k) * 0.08, 0.02, m)
    p.sphere((0.4, -0.2, 2.9), (0.34, 0.09, 0.32), fruito, 14, 7)
    p.sphere((0.52, -0.21, 3.08), (0.18, 0.04, 0.08), leafa, 8, 4, rot=(0, 20, 0))
    awning(p, -0.7, 2.64, 3.9, white, signg, 1.45, 0.5)
    p.box((0, -0.04, g + 0.05), (w + 0.1, 0.22, 0.15), cream, 0.025)
    holes = [(-1.75, 4.2, 1.0, 1.5), (0.0, 4.2, 1.0, 1.5), (1.75, 4.2, 1.0, 1.5)]
    facade(p, -w / 2, w / 2, g, h, holes, blush)
    for x, z, ww, hh in holes:
        window(p, x, z, ww, hh, rnd, shutters=None, flowers=0.9, light=0.4)
        p.box((x, -0.03, z + hh + 0.12), (ww + 0.26, 0.12, 0.16), cream, 0.02)
        for s in (-1, 1):
            p.box((x + s * (ww / 2 + 0.07), -0.015, z + hh / 2), (0.11, 0.06, hh + 0.1), cream, 0.012)
    drainpipe(p, 2.6, h)
    tiled_roof(p, w, d, h + 0.05, 1.6, chimney=(-1.5, 1.4))
    return p


@asset
def shop_grocer():
    # Bakkal: gazete askısı, kasa kasa şişe, süt şişesi ve ekmek tabela
    rnd = random.Random(31)
    w, d, g, h = 6.4, 6.0, 3.3, 9.0
    p = Part("Str_ShopGrocer")
    shell(p, w, d, h, powder)
    shopfront(p, w, -0.2, (-1.95, 0.62, 2.0, 1.75), powder, woodd, g, pocket=1)
    # İkinci vitrin sağda (cebin önünde sığ)
    for z in (0.66, 1.05, 1.45):
        p.box((-1.95, 0.62, z), (1.85, 0.42, 0.04), woodl, 0.008)
        for k in range(8):
            x = -2.75 + k * 0.23
            m = rnd.choice([coral, butter, mint, skyb, velvet, card, white])
            if rnd.random() < 0.55:
                p.box((x, 0.58, z + 0.13), (0.15, 0.13, 0.22), m, 0.008)
            else:
                p.cyl((x, 0.58, z + 0.12), 0.065, 0.2, m, verts=9)
    p.box((1.95, -0.02, 1.35), (1.9, 0.12, 1.9), woodd, 0.02)
    p.box((1.95, -0.06, 1.35), (1.72, 0.08, 1.72), win, 0.006)
    for z in (0.95, 1.45, 1.9):
        p.box((1.95, -0.10, z), (1.72, 0.03, 0.04), woodd)
    for k in range(6):  # camda ilan kağıtları
        p.box((1.3 + (k % 3) * 0.55, -0.108, 1.18 + (k // 3) * 0.5), (0.26, 0.006, 0.34), [paper, butter, pink, mint][k % 4], rot=(0, rnd.uniform(-4, 4), 0))
    signboard(p, 0, 2.93, 5.9, 0.60, velvet, cream)
    # Süt şişesi, ekmek, peynir simgeleri
    p.box((-1.6, -0.2, 2.87), (0.19, 0.05, 0.30), white, 0.03)
    p.box((-1.6, -0.2, 3.07), (0.10, 0.05, 0.12), white, 0.015)
    p.box((-1.6, -0.2, 3.14), (0.13, 0.06, 0.04), skyb, 0.01)
    p.sphere((0, -0.2, 2.93), (0.85, 0.10, 0.27), pastry, 14, 6)
    for k in range(3):
        p.box((-0.2 + k * 0.2, -0.25, 2.95), (0.03, 0.02, 0.17), cream, rot=(0, 25, 0))
    p.plate([(1.3, 2.80), (1.95, 2.80), (1.95, 2.92), (1.3, 3.10)], -0.18, 0.05, butter)
    for x, z in ((1.5, 2.88), (1.72, 2.86), (1.62, 2.95)):
        p.cyl((x, -0.235, z), 0.03, 0.012, pastry, rot=(90, 0, 0), verts=8)
    # Kapı önü: gazete askısı, gazoz kasaları, top filesi
    p.box((0.78, -0.35, 0.55), (0.55, 0.3, 1.05), green, 0.02, rot=(-8, 0, 0))
    for r in range(3):
        for k in range(2):
            p.box((0.66 + k * 0.25, -0.50 + r * 0.035, 0.34 + r * 0.30), (0.22, 0.03, 0.27), paper if (k + r) % 2 else cream, 0.004, rot=(-14, 0, 0))
    for i, (x, y, z, m) in enumerate(((-2.75, -0.42, 0, coral), (-2.75, -0.42, 0.3, signb), (-2.25, -0.40, 0, butter))):
        p.box((x, y, z + 0.14), (0.44, 0.34, 0.26), m, 0.015)
        for a in range(4):
            for b in range(3):
                p.cyl((x - 0.15 + a * 0.10, y - 0.10 + b * 0.10, z + 0.30), 0.028, 0.12, melon if i % 2 else win, verts=6)
    for k in range(4):
        a = k * 0.9
        p.sphere((0.62 + 0.10 * math.cos(a), -0.35 + 0.10 * math.sin(a), 2.05 + 0.10 * k), (0.24, 0.24, 0.24), [coral, butter, skyb, white][k], 9, 6)
    p.tube([(0.62, -0.02, 2.62), (0.62, -0.35, 2.62), (0.62, -0.35, 1.9)], 0.012, iron, 5)
    awning(p, 0, 2.62, 6.0, butter, velvet, 1.0)
    p.box((0, -0.04, g + 0.06), (w + 0.1, 0.24, 0.16), cream, 0.025)
    holes = [(-2.1, 4.15, 1.1, 1.65), (0, 4.05, 1.3, 1.95), (2.1, 4.15, 1.1, 1.65), (-2.1, 6.95, 1.1, 1.45), (0, 6.85, 1.3, 1.6), (2.1, 6.95, 1.1, 1.45)]
    facade(p, -w / 2, w / 2, g, h, holes, powder)
    for k, (x, z, ww, hh) in enumerate(holes):
        window(p, x, z, ww, hh, rnd, sill=k not in (1, 4), shutters=white if k in (0, 2, 3, 5) else None, flowers=0.45, light=0.3)
    balcony(p, 0, 4.0, 2.2, 1.0, green, rnd, wash=True)
    balcony(p, 0, 6.8, 2.2, 1.0, green, rnd, wash=False)
    p.box((0, 0.05, h + 0.3), (w + 0.1, 0.24, 0.66), cream, 0.03)
    p.box((0, -0.02, h + 0.62), (w + 0.24, 0.42, 0.10), curb, 0.025)
    p.sphere((1.9, 1.0, h + 1.05), (0.85, 0.28, 0.85), white, 14, 7)
    p.cyl((1.9, 1.05, h + 0.4), 0.035, 0.9, chrome, verts=8)
    p.box((-1.6, 2.4, h + 0.7), (1.8, 1.8, 1.4), cream, 0.03)
    p.box((-1.6, 2.4, h + 1.45), (2.0, 2.0, 0.12), curb, 0.02)
    drainpipe(p, 3.0, h)
    return p


def house(name, seed, wall, accent, trimm, tiled):
    """Oturulan bina: zeminde kapı + iki pencere, üstte iki kat; yayalar kapısından girip çıkar."""
    rnd = random.Random(seed)
    w, d, g, h = 7.0, 6.0, 3.3, 9.1
    p = Part(name)
    shell(p, w, d, h, wall)
    # Zemin kat: shopfront kapıyı ve cebi kurar, vitrin yerine iki pencere
    door_x = 1.9
    holes = [(-2.15, 0.95, 1.25, 1.5), (-0.15, 0.95, 1.25, 1.5)]
    shopfront(p, w, door_x, None, wall, accent, g, pocket=-1, extra=holes)
    for x, z, ww, hh in holes:
        window(p, x, z, ww, hh, rnd, flowers=1.0, light=0.3)
        for k in range(6):
            p.box((x - ww / 2 + (k + 0.5) * ww / 6, -0.02, z + hh / 2), (0.02, 0.02, hh), iron)
        for zz in (z + 0.12, z + hh - 0.12):
            p.box((x, -0.02, zz), (ww, 0.025, 0.03), iron)
    p.box((door_x, -0.45, 2.62), (1.7, 0.95, 0.10), curb, 0.02)
    for s in (-0.72, 0.72):
        p.add([(door_x + s - 0.05, 0, 2.15), (door_x + s + 0.05, 0, 2.15), (door_x + s + 0.05, 0, 2.57), (door_x + s - 0.05, 0, 2.57), (door_x + s - 0.05, -0.7, 2.57), (door_x + s + 0.05, -0.7, 2.57)],
              [[0, 1, 5, 4], [0, 4, 3], [1, 2, 5]], curb)
    p.sphere((door_x, -0.5, 2.50), (0.2, 0.2, 0.17), lit, 12, 7)
    p.box((door_x + 0.86, -0.03, 1.35), (0.16, 0.05, 0.34), steel, 0.01)  # zil paneli
    for k in range(5):
        p.box((door_x + 0.86, -0.06, 1.24 + k * 0.055), (0.05, 0.012, 0.028), white)
    p.box((0, -0.04, g + 0.06), (w + 0.1, 0.24, 0.16), trimm, 0.025)
    up = [(x, z, 1.1, hh) for z, hh in ((4.15, 1.65), (6.9, 1.45)) for x in (-2.4, 0.0, 2.4)]
    facade(p, -w / 2, w / 2, g, h, up, wall)
    for k, (x, z, ww, hh) in enumerate(up):
        window(p, x, z, ww, hh, rnd, sill=k != 1, shutters=accent if k != 1 else None, flowers=0.5, light=0.3)
    balcony(p, 0, 4.0, 2.3, 1.0, iron, rnd, wash=seed % 2 == 0)
    corner_quoins(p, w, h, trimm)
    drainpipe(p, -3.3, h)
    if tiled:
        tiled_roof(p, w, d, h + 0.05, 1.5, chimney=(-1.9, 1.4))
    else:
        p.box((0, 0.05, h + 0.3), (w + 0.1, 0.24, 0.66), trimm, 0.03)
        p.box((0, -0.02, h + 0.62), (w + 0.24, 0.42, 0.10), curb, 0.025)
        p.cyl((1.7, 2.2, h + 0.85), 0.5, 1.1, skyb, verts=18, bevel=0.05)
        p.box((1.7, 2.2, h + 0.15), (0.9, 0.9, 0.3), conc)
    return p


@asset
def house_a():
    return house("Str_HouseA", 4, cream, green, curb, True)


@asset
def house_b():
    return house("Str_HouseB", 9, apricot, woodd, cream, False)


# ---------------- Sokak eşyası ----------------


@asset
def electric_box():
    p = Part("Str_ElectricBox")
    p.box((0, 0, 0.06), (0.96, 0.42, 0.12), conc, 0.015)
    p.box((0, 0, 0.72), (0.90, 0.36, 1.2), curb, 0.02)
    p.box((0, -0.01, 1.34), (0.96, 0.44, 0.06), conc, 0.02, rot=(4, 0, 0))
    for s in (-1, 1):
        p.box((s * 0.225, -0.185, 0.72), (0.42, 0.02, 1.12), curb, 0.01)
        for k in range(4):
            p.box((s * 0.225, -0.2, 0.32 + k * 0.05), (0.26, 0.012, 0.018), trim)
    p.box((0.04, -0.21, 0.75), (0.025, 0.03, 0.13), steel, 0.006)
    p.plate([(-0.32, 0.92), (-0.12, 0.92), (-0.22, 1.10)], -0.195, 0.006, butter)
    p.plate([(-0.215, 1.05), (-0.25, 0.99), (-0.225, 0.99), (-0.235, 0.94), (-0.19, 1.005), (-0.215, 1.005)], -0.2015, 0.004, trim)
    p.box((0.27, -0.198, 1.0), (0.26, 0.004, 0.34), pink, rot=(0, 5, 0))  # yapıştırılmış ilan
    p.box((0.24, -0.201, 0.96), (0.2, 0.004, 0.24), paper, rot=(0, -7, 0))
    return p


@asset
def billboard():
    # Reklam panosu: yazısız, köpük ve gömlek resmi (dükkanın kendi reklamı)
    p = Part("Str_Billboard")
    for s in (-1.35, 1.35):
        p.box((s, 0, 1.3), (0.10, 0.10, 2.6), green, 0.015)
        p.box((s, 0, 0.06), (0.26, 0.26, 0.12), conc, 0.02)
    p.box((0, 0, 1.85), (3.1, 0.16, 1.75), green, 0.03)
    p.box((0, -0.085, 1.85), (2.9, 0.02, 1.55), mint, 0.006)
    p.box((0, 0, 2.78), (3.2, 0.22, 0.08), green, 0.02)
    y = -0.105
    p.plate([(-1.45, 1.08), (1.45, 1.08), (1.45, 1.35), (0.7, 1.45), (-0.2, 1.32), (-1.45, 1.5)], y, 0.008, skyb)
    shirt = [(-0.32, 1.42), (0.32, 1.42), (0.32, 2.0), (0.52, 1.82), (0.68, 1.98), (0.36, 2.34), (0.14, 2.40), (0, 2.28), (-0.14, 2.40), (-0.36, 2.34), (-0.68, 1.98), (-0.52, 1.82), (-0.32, 2.0)]
    p.plate([(x + 0.55, z) for x, z in shirt], y - 0.01, 0.012, white)
    for k in range(3):
        p.cyl((0.55, y - 0.03, 1.6 + k * 0.22), 0.025, 0.01, coral, rot=(90, 0, 0), verts=8)
    for x, z, r in ((-0.95, 2.0, 0.26), (-0.55, 1.62, 0.17), (-0.45, 2.22, 0.13), (-1.2, 1.55, 0.12), (-0.8, 2.42, 0.08), (1.25, 2.4, 0.1)):
        p.cyl((x, y - 0.004, z), r, 0.012, white, rot=(90, 0, 0), verts=22)
        p.cyl((x, y - 0.012, z), r * 0.86, 0.012, skyb, rot=(90, 0, 0), verts=22)
        p.cyl((x - r * 0.35, y - 0.02, z + r * 0.35), r * 0.2, 0.012, white, rot=(90, 0, 0), verts=10)
    for x in (-0.9, 0.9):
        p.tube([(x, 0, 2.8), (x, -0.5, 2.95)], 0.02, green, 6)
        p.cyl((x, -0.52, 2.92), 0.09, 0.12, green, rot=(35, 0, 0), verts=10, r2=0.05)
    return p


def sign_pole(p, h=2.6):
    p.cyl((0, 0, h / 2), 0.034, h, steel, verts=10)
    p.cyl((0, 0, 0.03), 0.09, 0.06, conc, verts=12)
    p.sphere((0, 0, h), (0.08, 0.08, 0.06), steel, 8, 4)


def sign_back(p, z, w, h):
    """Levhanın galvaniz arka yüzü."""
    p.box((0, -0.028, z), (w - 0.03, 0.012, h - 0.03), steel, 0.004)


def walker(p, x, z, s, y, mat):
    """Yürüyen insan simgesi."""
    p.cyl((x + 0.02 * s, y, z + 0.40 * s), 0.055 * s, 0.01, mat, rot=(90, 0, 0), verts=12)
    for a, b, w in (((0.0, 0.32), (-0.02, 0.08), 0.085), ((-0.02, 0.10), (0.11, -0.22), 0.05), ((-0.03, 0.10), (-0.13, -0.22), 0.05), ((0.0, 0.30), (0.14, 0.12), 0.035), ((0.0, 0.30), (-0.13, 0.14), 0.035)):
        a, b = Vector((a[0] * s, a[1] * s)), Vector((b[0] * s, b[1] * s))
        n = (b - a).normalized()
        n = Vector((-n.y, n.x)) * (w * s / 2)
        p.plate([(x + q.x, z + q.y) for q in (a - n, a + n, b + n, b - n)], y + 0.005, 0.01, mat)


@asset
def sign_crossing():
    p = Part("Str_SignCrossing")
    sign_pole(p, 2.75)
    sign_back(p, 2.38, 0.62, 0.62)
    p.box((0, -0.045, 2.38), (0.62, 0.025, 0.62), signb, 0.03)
    p.plate([(-0.24, 2.14), (0.24, 2.14), (0, 2.62)], -0.06, 0.004, white)
    walker(p, 0, 2.27, 0.42, -0.072, trim)
    return p


@asset
def sign_no_walk():
    # Yaya giremez: yolun ucunda oyuncu sınırını açıklar
    p = Part("Str_SignNoWalk")
    sign_pole(p, 2.6)
    p.cyl((0, -0.03, 2.25), 0.30, 0.02, steel, rot=(90, 0, 0), verts=28)
    p.cyl((0, -0.05, 2.25), 0.32, 0.025, signr, rot=(90, 0, 0), verts=28, bevel=0.006)
    p.cyl((0, -0.066, 2.25), 0.25, 0.012, white, rot=(90, 0, 0), verts=28)
    walker(p, 0, 2.18, 0.46, -0.078, trim)
    p.box((0, -0.086, 2.25), (0.52, 0.008, 0.045), signr, rot=(0, 45, 0))
    return p


@asset
def sign_stop():
    # Dolmuş durağı levhası + küçük saat çizelgesi (yazısız)
    p = Part("Str_SignMinibus")
    sign_pole(p, 2.7)
    sign_back(p, 2.35, 0.52, 0.62)
    p.box((0, -0.045, 2.35), (0.52, 0.025, 0.62), signb, 0.03)
    p.box((0, -0.062, 2.42), (0.36, 0.012, 0.26), white, 0.03)
    p.box((0, -0.070, 2.46), (0.29, 0.01, 0.10), signb, 0.01)
    for s in (-0.1, 0.1):
        p.cyl((s, -0.066, 2.28), 0.045, 0.02, white, rot=(90, 0, 0), verts=12)
    p.box((0, -0.045, 1.45), (0.34, 0.02, 0.46), white, 0.01)
    for k in range(6):
        p.box((0, -0.057, 1.62 - k * 0.06), (0.26, 0.004, 0.018), signb if k % 2 else trim)
    return p


@asset
def traffic_light():
    p = Part("Str_TrafficLight")
    p.cyl((0, 0, 0.12), 0.11, 0.24, iron, verts=14, bevel=0.02)
    p.cyl((0, 0, 1.75), 0.05, 3.3, green, verts=12)
    p.box((0, -0.02, 3.05), (0.34, 0.24, 0.98), trim, 0.04)
    p.box((0, 0.11, 3.05), (0.46, 0.02, 1.10), trim, 0.03)
    for z, m in ((3.36, sred), (3.05, samb), (2.74, sgrn)):
        p.sphere((0, -0.135, z), (0.21, 0.07, 0.21), m, 16, 6)
        p.ring((0, -0.145, z), 0.112, 0.012, trim, rot=(90, 0, 0), seg=16, verts=5)
        rows = [[(0.125 * math.cos(math.radians(a)), y, z + 0.125 * math.sin(math.radians(a))) for a in range(0, 181, 30)] for y in (-0.13, -0.30)]
        p.grid(rows, trim)
        p.grid([[(q[0] * 0.95, q[1], z + (q[2] - z) * 0.95) for q in r] for r in rows][::-1], trim)
    return p


@asset
def flower_bed():
    # Çiçeklik: taş kasa, çalı ve çiçek
    rnd = random.Random(9)
    p = Part("Str_FlowerBed")
    p.box((0, 0, 0.22), (1.7, 0.62, 0.44), curb, 0.03)
    p.box((0, 0, 0.43), (1.78, 0.70, 0.08), conc, 0.025)
    p.box((0, 0, 0.47), (1.55, 0.48, 0.04), soil)
    for k in range(9):
        x = -0.68 + k * 0.17
        p.blob((x, rnd.uniform(-0.08, 0.10), 0.58), (0.36, 0.38, 0.34), [leafa, leafc, leafb][k % 3], rnd, 1)
    for k in range(20):
        x, y = rnd.uniform(-0.75, 0.75), rnd.uniform(-0.22, 0.18)
        p.blob((x, y, 0.74 + rnd.uniform(-0.05, 0.06)), (0.11, 0.11, 0.09), [pink, coral, butter, white, velvet][k % 5], rnd, 1, 0.05)
    return p


@asset
def manhole():
    # Rögar: döküm kapak, kabartma dama ve asfalt halkası
    p = Part("Str_Manhole", smooth=30)
    p.cyl((0, 0, 0.002), 0.46, 0.012, patch, verts=28)
    p.lathe([(0.38, 0.0), (0.38, 0.014), (0.335, 0.014), (0.33, 0.006), (0.315, 0.006), (0.31, 0.013), (0.0005, 0.013)], iron, 28)
    for i in range(-4, 5):
        for j in range(-4, 5):
            x, y = i * 0.062, j * 0.062
            if x * x + y * y < 0.066 and (i + j) % 2 == 0:
                p.box((x, y, 0.015), (0.045, 0.045, 0.008), iron)
    p.ring((0, 0, 0.014), 0.285, 0.006, iron, seg=28, verts=4)
    return p


@asset
def drain():
    p = Part("Str_Drain", smooth=30)
    p.box((0, 0, 0.004), (0.62, 0.36, 0.016), iron, 0.004)
    p.box((0, 0, 0.0128), (0.52, 0.27, 0.002), trim)
    for k in range(8):
        p.box((-0.228 + k * 0.065, 0, 0.013), (0.028, 0.27, 0.010), iron)
    return p


@asset
def cone():
    p = Part("Str_Cone")
    p.box((0, 0, 0.02), (0.36, 0.36, 0.04), trim, 0.01)
    p.lathe([(0.145, 0.04), (0.108, 0.22)], orange, 14, cap=False)
    p.lathe([(0.109, 0.22), (0.080, 0.36)], white, 14, cap=False)
    p.lathe([(0.079, 0.36), (0.034, 0.60), (0.0005, 0.61)], orange, 14, cap=False)
    return p


@asset
def road_barrier():
    # Kaldırım çalışması bariyeri: 2,2 m, kırmızı-beyaz çapraz şerit
    p = Part("Str_RoadBarrier")
    for x in (-0.95, 0.95):
        p.tube([(x, -0.32, 0.02), (x, 0, 1.12), (x, 0.32, 0.02)], 0.026, steel, 7)
        p.box((x, -0.34, 0.03), (0.12, 0.2, 0.05), rubber, 0.01)
        p.box((x, 0.34, 0.03), (0.12, 0.2, 0.05), rubber, 0.01)
    for z in (0.92, 0.55):
        p.box((0, 0, z), (2.2, 0.035, 0.22), white, 0.006)
        for k in range(6):
            x = -0.92 + k * 0.37
            for s in (-1, 1):
                q = [(x - 0.13, z - 0.108), (x + 0.03, z - 0.108), (x + 0.15, z + 0.108), (x - 0.01, z + 0.108)]
                if s < 0:
                    p.plate(q, -0.019, 0.002, signr)
                else:
                    p.add([(a, 0.021, b) for a, b in q], [[3, 2, 1, 0]], signr)
    for x in (-0.95, 0.95):
        p.cyl((x, 0, 1.18), 0.055, 0.08, amber, verts=10, bevel=0.01)
    return p


@asset
def dirt_pile():
    # Kaldırım çalışması: açılmış çukur, toprak, kazma kürek
    rnd = random.Random(7)
    p = Part("Str_DirtPile", smooth=60)
    p.blob((0, 0, 0.12), (1.5, 1.15, 0.9), soil, rnd, 3, 0.09)
    p.blob((0.7, 0.3, 0.06), (0.9, 0.8, 0.5), gravel, rnd, 2, 0.09)
    for k in range(9):
        a = rnd.uniform(0, 6.28)
        p.box((0.95 * math.cos(a), 0.75 * math.sin(a), 0.05), (0.2, 0.15, 0.09), pave2, 0.015, rot=(rnd.uniform(-20, 20), 0, rnd.uniform(0, 180)))
    p.tube([(-0.25, -0.35, 0.30), (-0.55, -0.55, 1.25)], 0.018, woodl, 6)
    p.box((-0.2, -0.32, 0.22), (0.22, 0.03, 0.28), steel, 0.01, rot=(-18, 18, 0))
    return p


@asset
def iron_fence():
    # 2 m'lik park çiti; uçları komşu parçayla direği paylaşır
    p = Part("Str_IronFence")
    p.box((0, 0, 0.14), (2.0, 0.22, 0.28), curb, 0.02)
    for z in (0.40, 1.12):
        p.box((0, 0, z), (2.0, 0.035, 0.04), green, 0.006)
    for k in range(13):
        x = -0.923 + k * 0.1538
        p.box((x, 0, 0.77), (0.02, 0.02, 0.98), green)
        p.cyl((x, 0, 1.31), 0.022, 0.10, green, verts=4, r2=0.002)
    for x in (-1.0, 1.0):
        p.box((x, 0, 0.72), (0.09, 0.09, 1.2), green, 0.012)
        p.sphere((x, 0, 1.39), (0.13, 0.13, 0.13), green, 10, 6)
    return p


@asset
def hedge():
    rnd = random.Random(14)
    p = Part("Str_Hedge", smooth=60)
    for k in range(9):
        p.blob((-0.88 + k * 0.22, rnd.uniform(-0.05, 0.05), 0.42), (0.56, 0.66, 0.88), [leafc, leafa][k % 2], rnd, 1, 0.07)
    leaves(p, [((-0.88 + k * 0.22, 0, 0.45), 0.36) for k in range(9)], 150, rnd, [leafa, leafb], 0.09, (0.9, 0.95, 1.25))
    return p


@asset
def bush():
    rnd = random.Random(15)
    p = Part("Str_Bush", smooth=60)
    c = [((0, 0, 0.36), 0.42), ((0.32, 0.1, 0.28), 0.3), ((-0.3, 0.12, 0.30), 0.32), ((0.05, -0.28, 0.26), 0.28)]
    for (x, y, z), r in c:
        p.blob((x, y, z), (r * 2, r * 2, r * 1.8), leafa, rnd, 1, 0.08)
    leaves(p, c, 120, rnd, [leafa, leafb], 0.10)
    return p


def leaves(p, clumps, count, rnd, mats, size, squash=(1, 1, 0.92)):
    """Kümelerin yüzeyine dışa bakan katlı yaprak (2 üçgen); silueti kırar."""
    for k in range(count):
        (cx, cy, cz), r = clumps[k % len(clumps)]
        n = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0.25, 1))).normalized()
        c = Vector((cx + n.x * r * squash[0], cy + n.y * r * squash[1], cz + n.z * r * squash[2]))
        t = n.cross(Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1)))).normalized()
        b = n.cross(t)
        s = size * rnd.uniform(0.75, 1.35)
        tip = c + t * s + n * s * 0.55
        base = c - t * s * 0.5 - n * s * 0.1
        l, q = c + b * s * 0.5 + n * s * 0.12, c - b * s * 0.5 + n * s * 0.12
        p.add([base, q, tip, l], [[0, 1, 2], [0, 2, 3]], rnd.choice(mats))


def tree(name, seed, h, spread, clumps, mats, count):
    rnd = random.Random(seed)
    p = Part(name, smooth=65)
    bend = [(0, 0, 0), (0.03, 0.02, h * 0.28), (-0.04, 0.05, h * 0.52), (0.02, 0.0, h * 0.70)]
    p.tube(bend, 0.135, bark, 9, r2=0.075)
    p.lathe([(0.24, 0), (0.15, 0.16), (0.125, 0.34)], bark, 9, cap=False)
    cs = []
    for k in range(clumps):
        a = k * 2.399 + seed
        t = k / max(1, clumps - 1)
        rr = spread * math.sin(math.pi * (0.22 + 0.62 * t)) * (0.85 if k % 2 else 0.62)
        z = h * lerp(0.62, 1.0, t)
        r = lerp(0.62, 0.46, t) * spread * rnd.uniform(0.85, 1.1)
        cs.append(((rr * math.cos(a), rr * math.sin(a), z), r))
    for i, ((x, y, z), r) in enumerate(cs):
        if i < 5:
            p.tube([bend[2], (x * 0.45, y * 0.45, lerp(h * 0.52, z, 0.55)), (x * 0.85, y * 0.85, z - r * 0.25)], 0.05, bark, 6, r2=0.02)
        p.blob((x, y, z), (r * 2, r * 2, r * 1.72), mats[i % len(mats)], rnd, 2, 0.09)
    leaves(p, cs, count, rnd, mats, 0.135)
    return p


@asset
def tree_a():
    return tree("Str_TreePlane", 2, 4.9, 1.45, 9, [leafa, leafb, leafa, leafc], 900)


@asset
def tree_b():
    return tree("Str_TreeRound", 6, 4.2, 1.05, 7, [leafb, leafa], 620)


@asset
def tree_c():
    # Servi: ince uzun, arka plan ve park
    rnd = random.Random(8)
    p = Part("Str_Cypress", smooth=65)
    p.cyl((0, 0, 0.3), 0.10, 0.6, bark, verts=8)
    cs = []
    for k in range(7):
        t = k / 6
        r = lerp(0.52, 0.16, t ** 1.25)
        cs.append(((0.03 * math.cos(k * 2), 0.03 * math.sin(k * 2), 0.75 + t * 4.4), r))
        p.blob(cs[-1][0], (r * 2, r * 2, 1.5 - 0.4 * t), leafc, rnd, 2 if k < 5 else 1, 0.06)
    leaves(p, cs, 170, rnd, [leafc, leafa], 0.11, (1, 1, 1.4))
    return p


@asset
def tree_grate():
    p = Part("Str_TreeGrate", smooth=30)
    s = 0.62
    p.prism([(-s, -s), (s, -s), (s, s), (-s, s)], 0.0, 0.016, soil)
    for k in range(4):
        a = k * 90
        m = Matrix.Rotation(math.radians(a), 4, "Z")
        q = Part("q")
        q.box((0, -s, 0.012), (s * 2 + 0.08, 0.08, 0.03), iron, 0.006)
        for i in range(5):
            q.box((-0.48 + i * 0.24, -0.45, 0.014), (0.045, 0.28, 0.018), iron)
        q.box((0, -0.32, 0.014), (0.66, 0.045, 0.018), iron)
        p.merge(q, m)
    return p


@asset
def swing():
    # İki kişilik salıncak
    p = Part("Str_Swing")
    for x in (-1.45, 1.45):
        for y in (-0.75, 0.75):
            p.tube([(x, y, 0), (x * 0.97, 0, 2.3)], 0.042, coral, 8)
        p.tube([(x * 0.99, -0.42, 1.0), (x * 0.99, 0.42, 1.0)], 0.028, coral, 7)
    p.tube([(-1.5, 0, 2.3), (1.5, 0, 2.3)], 0.05, butter, 9)
    for x, a in ((-0.68, 9), (0.68, -4)):
        t = math.radians(a)
        for s in (-0.22, 0.22):
            top, bot = Vector((x + s, 0, 2.28)), Vector((x + s, 1.80 * math.sin(t), 2.28 - 1.80 * math.cos(t)))
            p.tube([top, bot], 0.009, steel, 5)
        p.box((x, 1.80 * math.sin(t), 2.27 - 1.80 * math.cos(t)), (0.50, 0.21, 0.04), signb, 0.012, rot=(a, 0, 0))
        p.prism([(x + 0.55 * math.cos(q) * 1.0, 0.45 * math.sin(q)) for q in [k * math.pi / 8 for k in range(16)]], 0, 0.012, gravel)
    return p


@asset
def fountain():
    # Süs havuzu: sekizgen taş havuz, iki çanak, tepede ördek (dükkanın maskotu)
    p = Part("Str_Fountain")
    n = 8
    oct_ = lambda r: [(r * math.cos(math.pi / 8 + 2 * math.pi * k / n), r * math.sin(math.pi / 8 + 2 * math.pi * k / n)) for k in range(n)]
    p.prism(oct_(1.75), 0, 0.10, conc)
    for a, b, z0, z1, m in ((1.55, 1.27, 0.10, 0.50, curb), (1.62, 1.22, 0.50, 0.59, conc)):
        A, B = oct_(a), oct_(b)
        for k in range(n):
            j = (k + 1) % n
            p.quad((*A[k], z0), (*A[j], z0), (*A[j], z1), (*A[k], z1), m)
            p.quad((*B[j], z0), (*B[k], z0), (*B[k], z1), (*B[j], z1), m)
            p.quad((*A[k], z1), (*A[j], z1), (*B[j], z1), (*B[k], z1), m)
    p.prism(oct_(1.28), 0.1, 0.42, water)
    p.lathe([(0.30, 0.1), (0.22, 0.34), (0.14, 0.62), (0.16, 0.86), (0.62, 1.02), (0.68, 1.10), (0.62, 1.10), (0.20, 1.02)], curb, 18, cap=False)
    p.cyl((0, 0, 1.065), 0.58, 0.02, water, verts=18)
    p.lathe([(0.11, 1.05), (0.08, 1.35), (0.34, 1.46), (0.36, 1.51), (0.31, 1.51), (0.05, 1.47)], curb, 16, cap=False)
    p.cyl((0, 0, 1.485), 0.31, 0.02, water, verts=16)
    p.sphere((0, 0.02, 1.62), (0.24, 0.34, 0.22), butter, 12, 7)
    p.sphere((0, -0.10, 1.78), (0.17, 0.17, 0.17), butter, 12, 7)
    p.box((0, -0.20, 1.765), (0.07, 0.08, 0.03), orange, 0.01)
    for k in range(8):
        a = 2 * math.pi * k / 8
        pts = [(r * math.cos(a), r * math.sin(a), z) for r, z in ((0.60, 1.10), (0.72, 1.08), (0.82, 0.85), (0.88, 0.42))]
        p.tube(pts, 0.014, water, 5)
    return p


@asset
def laundry_line():
    # Ara sokağın üstünde çamaşır ipi: 2,4 m açıklık, köken ipin ortası (yükseklik yerleşimden)
    rnd = random.Random(21)
    p = Part("Str_LaundryLine")
    L = 2.4
    sag = lambda x: -0.10 * (1 - (2 * x / L) ** 2)
    p.tube([(x, 0, sag(x)) for x in [(-0.5 + k / 10) * L for k in range(11)]], 0.008, clothw, 5)
    kinds = [("sheet", 0.55, 0.7, clothw), ("shirt", 0.42, 0.5, skyb), ("sock", 0.1, 0.28, coral), ("sock", 0.1, 0.28, coral), ("shirt", 0.42, 0.52, butter)]
    x = -0.98
    for kind, w, h, m in kinds:
        cx, z = x + w / 2, sag(x + w / 2)
        if kind == "sheet":
            rows = [[(cx - w / 2 + w * i / 6, 0.02 * math.sin(i * 1.7) * j, z - h * j / 2) for i in range(7)] for j in range(3)]
            p.grid(rows[::-1], m)
            p.grid(rows, m)
        elif kind == "shirt":
            q = [(-w / 2 * 0.62, -h), (w / 2 * 0.62, -h), (w / 2 * 0.62, -h * 0.35), (w / 2, -h * 0.52), (w / 2 * 1.12, -h * 0.30), (w / 2 * 0.6, 0), (-w / 2 * 0.6, 0), (-w / 2 * 1.12, -h * 0.30), (-w / 2, -h * 0.52), (-w / 2 * 0.62, -h * 0.35)]
            p.plate([(cx + a, z + b) for a, b in q], 0.0, 0.02, m)
            p.add([(cx + a, 0.012, z + b) for a, b in q], [list(range(len(q)))[::-1]], m)
        else:
            p.box((cx, 0, z - h / 2), (0.085, 0.03, h), m, 0.012)
            p.box((cx - 0.05, 0, z - h + 0.04), (0.16, 0.03, 0.08), white, 0.012)
        for s in (-0.8, 0.8):
            p.box((cx + s * w / 2 * 0.62, 0, z + 0.01), (0.018, 0.03, 0.06), woodl)
        x += w + 0.06
    for s in (-1, 1):
        p.cyl((s * L / 2, 0, 0), 0.05, 0.04, iron, rot=(0, 90, 0), verts=10)
    return p


@asset
def alley_gate():
    # Ara sokağın dibi: tuğla duvar, demir kapı, üstünde sarmaşık (2,5 m geniş)
    rnd = random.Random(4)
    p = Part("Str_AlleyGate")
    for s in (-1, 1):
        p.box((s * 0.95, 0, 1.35), (0.6, 0.3, 2.7), terra, 0.02)
        for k in range(9):
            for j in range(2):
                p.box((s * (0.80 + j * 0.30), -0.155, 0.2 + k * 0.28 + 0.14 * (j % 2)), (0.26, 0.012, 0.115), apricot, 0.004)
        p.box((s * 0.95, 0, 2.76), (0.7, 0.4, 0.12), curb, 0.02)
    for z in (0.18, 1.1, 2.1):
        p.box((0, 0, z), (1.3, 0.05, 0.06), green)
    for k in range(10):
        p.box((-0.58 + k * 0.129, 0, 1.15), (0.028, 0.028, 2.1), green)
    p.quad((-0.65, 0.14, 0), (0.65, 0.14, 0), (0.65, 0.14, 2.6), (-0.65, 0.14, 2.6), innerd)
    p.box((0, 0, 2.62), (1.4, 0.24, 0.2), curb, 0.02)
    c = [((-1.0 + k * 0.28, -0.12, 2.75 - 0.10 * (k % 3)), 0.24) for k in range(8)]
    for (x, y, z), r in c:
        p.blob((x, y, z), (r * 2, r * 1.5, r * 1.7), leafc, rnd, 1)
    leaves(p, c, 110, rnd, [leafa, leafc, leafb], 0.10)
    return p


@asset
def cable_span():
    # Karşıdan karşıya sarkan teller (17 m), ortasında asılı lamba; köken orta nokta, uzun ekseni Y
    p = Part("Str_CableSpan")
    L = 17.0
    for x, sag in ((-0.16, 0.75), (0.0, 0.95), (0.14, 0.62)):
        p.tube([(x + 0.05 * math.sin(k), (k / 12 - 0.5) * L, sag * ((2 * k / 12 - 1) ** 2 - 1)) for k in range(13)], 0.014, trim, 4)
    return p


@asset
def curb_ramp():
    # Yaya geçidinde bordür rampası: köken bordürün yol yüzü, rampa -Y'ye (yola) iner; 0,12 m
    p = Part("Str_CurbRamp", smooth=20)
    w, d, h = 2.6, 0.55, 0.125
    p.add([(-w / 2, 0, h), (w / 2, 0, h), (w / 2 + 0.25, -d, 0.004), (-w / 2 - 0.25, -d, 0.004), (-w / 2 - 0.25, 0, 0.004), (w / 2 + 0.25, 0, 0.004)],
          [[3, 2, 1, 0], [3, 0, 4], [1, 2, 5]], curb)
    for i in range(16):
        for j in range(3):
            y = -0.12 - j * 0.13
            p.box((-w / 2 + 0.1 + i * 0.16, y, h * (1 + y / d) + 0.006), (0.075, 0.075, 0.014), butter, rot=(math.degrees(math.atan(h / d)), 0, 0))
    return p


# ---------------- Zemin ----------------
# Sayılar Systems/Street/Data/street_layout.json ile aynı düzen: yakın kaldırım y -0,2..-5,2; yol -5,2..-13,8 (son 2,2 m park);
# karşı kaldırım -14..-17,2; yan sokak x 12,3..18,7; uçlarda yol +Y'ye döner.
ROAD = -0.12
TOP = 0.012


def rounded(pts, radii, seg=5):
    out = []
    n = len(pts)
    for i, p in enumerate(pts):
        r = radii.get(i, 0)
        p = Vector(p)
        if r <= 0:
            out.append((p.x, p.y))
            continue
        a, b = (Vector(pts[i - 1]) - p).normalized(), (Vector(pts[(i + 1) % n]) - p).normalized()
        s, e = p + a * r, p + b * r
        c = s + e - p if abs(a.dot(b)) < 0.05 else (s + e) / 2
        a0, a1 = math.atan2(s.y - c.y, s.x - c.x), math.atan2(e.y - c.y, e.x - c.x)
        d = (a1 - a0 + math.pi) % (2 * math.pi) - math.pi
        out += [(c.x + r * math.cos(a0 + d * k / seg), c.y + r * math.sin(a0 + d * k / seg)) for k in range(seg + 1)]
    return out


def offset(pts, d):
    """Saat yönünün tersi çokgeni içeri kaydırır."""
    out, n = [], len(pts)
    for i in range(n):
        p0, p1, p2 = Vector(pts[i - 1]), Vector(pts[i]), Vector(pts[(i + 1) % n])
        e0, e1 = (p1 - p0).normalized(), (p2 - p1).normalized()
        n0, n1 = Vector((-e0.y, e0.x)), Vector((-e1.y, e1.x))
        m = (n0 + n1)
        m = m / max(0.3, m.dot(n0)) if m.length > 1e-6 else n0
        q = p1 + m * d
        out.append((q.x, q.y))
    return out


def sidewalk(p, pts, radii, mat=None, z=TOP, skirt=ROAD, kerb=0.2, kerb_mat=None):
    o = rounded(pts, radii)
    area = sum(o[i - 1][0] * o[i][1] - o[i][0] * o[i - 1][1] for i in range(len(o)))
    o = o if area > 0 else o[::-1]
    i1, i2 = offset(o, 0.018), offset(o, kerb)
    n = len(o)
    km = kerb_mat or curb
    for a, za, b, zb, m in ((o, skirt - 0.02, o, z - 0.018, km), (o, z - 0.018, i1, z, km), (i1, z, i2, z, km), (i2, z, i2, z - 0.006, km)):
        for k in range(n):
            j = (k + 1) % n
            p.quad((*a[k], za), (*a[j], za), (*b[j], zb), (*b[k], zb), m)
    p.add([(x, y, z - 0.006) for x, y in i2], [list(range(n))], mat or pave)


@asset
def ground():
    p = Part("Str_Ground", smooth=30, weighted=False)

    def sheet(x0, y0, x1, y1, z, m, cell=4.0):
        nx, ny = max(1, round((x1 - x0) / cell)), max(1, round((y1 - y0) / cell))
        p.grid([[(lerp(x0, x1, i / nx), lerp(y0, y1, j / ny), z) for i in range(nx + 1)] for j in range(ny + 1)], m)

    # Yol yüzeyi
    sheet(-41, -14.2, 41, -1.0, ROAD, asph)
    sheet(12.1, -42, 18.9, -14.2, ROAD, asph)
    sheet(-14, -42, 12.1, -35.2, ROAD, asph)
    sheet(-41, -1.0, -32.2, 30, ROAD, asph)
    sheet(32.2, -1.0, 41, 30, ROAD, asph)
    # Yakın kaldırım (dükkanın önü), ara sokak zemini
    sidewalk(p, [(-32.6, -5.2), (32.6, -5.2), (32.6, 30), (32.0, 30), (32.0, 0.3), (-32.0, 0.3), (-32.0, 30), (-32.6, 30)], {0: 3.0, 1: 3.0})
    p.quad((-14.9, -0.2, TOP + 0.001), (-12.3, -0.2, TOP + 0.001), (-12.3, 6.4, TOP + 0.001), (-14.9, 6.4, TOP + 0.001), pave2)
    # Karşı kaldırım batı: geçit ve kavşakta öne çıkar, arası park cebi
    west = [(-41, -40), (12.3, -40 + 4.6), (12.3, -11.8), (7.6, -11.8), (7.6, -13.8), (3.0, -13.8), (3.0, -11.8), (-3.0, -11.8), (-3.0, -13.8), (-13.4, -13.8),
            (-13.4, -11.8), (-14.8, -11.8), (-14.8, -13.8), (-41, -13.8)]
    west[0] = (-41, -35.4)
    west[1] = (12.3, -35.4)
    sidewalk(p, west, {1: 2.0, 2: 2.4, 3: 0.8, 4: 0.5, 5: 0.5, 6: 0.8, 7: 0.8, 8: 0.5, 9: 0.5, 10: 0.5, 11: 0.5, 12: 0.5})
    # Karşı kaldırım doğu
    east = [(18.7, -42), (41, -42), (41, -13.8), (23.0, -13.8), (23.0, -11.8), (18.7, -11.8)]
    sidewalk(p, east, {3: 0.5, 4: 0.8, 5: 2.4})
    # Batı ve doğu ucun dışı, arka cadde
    sidewalk(p, [(-46, -44), (-39.4, -44), (-39.4, 30), (-46, 30)], {})
    sidewalk(p, [(39.4, -44), (46, -44), (46, 30), (39.4, 30)], {})
    sidewalk(p, [(-14, -48), (22, -48), (22, -41.8), (-14, -41.8)], {})
    # Çizgiler
    z = ROAD + 0.004

    def stripe(x0, y0, x1, y1, m=line, zz=z):
        p.quad((x0, y0, zz), (x1, y0, zz), (x1, y1, zz), (x0, y1, zz), m)

    x = -33.0
    while x < 32:
        if not (-3.2 < x + 0.75 < 3.2 or 10.0 < x + 0.75 < 21.0):
            stripe(x, -8.46, x + 1.5, -8.34)
        x += 3.0
    y = -34.0
    while y < -20.5:
        stripe(15.44, y, 15.56, y + 1.5)
        y += 3.0
    for k in range(7):  # dükkanın önündeki geçit
        stripe(-1.5, -5.62 - k * 0.93, 1.5, -5.62 - k * 0.93 - 0.52)
    for k in range(7):  # yan sokağın ağzındaki geçit
        stripe(12.62 + k * 0.9, -17.0, 12.62 + k * 0.9 + 0.5, -14.4)
    stripe(-2.55, -8.4 - 3.15, -2.2, -8.4 - 0.05)
    stripe(2.2, -8.35, 2.55, -5.25)
    stripe(10.15, -11.55, 10.5, -8.45)
    stripe(20.5, -8.35, 20.85, -5.25)
    stripe(15.6, -18.35, 18.55, -18.0)
    for x0, x1 in ((-31, -14.9), (-13.3, -3.1), (3.1, 7.5), (23.1, 31)):  # park cebi
        stripe(x0, -11.66, x1, -11.56)
        n = int((x1 - x0) / 5.1)
        for k in range(1, n + (0 if (x1 - x0) / 5.1 - n < 0.4 else 1)):
            stripe(x0 + k * (x1 - x0) / max(1, round((x1 - x0) / 5.1)) - 0.05, -13.7, x0 + k * (x1 - x0) / max(1, round((x1 - x0) / 5.1)) + 0.05, -11.66)
    # Asfalt yamaları
    for x0, y0, x1, y1 in ((-9.6, -7.9, -6.9, -6.3), (5.4, -10.9, 8.6, -9.6), (24.0, -7.6, 26.4, -5.7), (-22, -10.6, -20.6, -8.0), (14.2, -26, 15.2, -22)):
        stripe(x0, y0, x1, y1, patch, ROAD + 0.002)
    return p


@asset
def park_ground():
    # Park: 0,30 m yüksek teras, önünde iki basamak; köken ön kenarın ortası (kaldırım), alan x ±6,4, y 0..12
    p = Part("Str_ParkGround", smooth=30, weighted=False)
    H = 0.30
    a, b, d = -6.4, 6.4, 12.0
    s0, s1 = -1.5, 1.5  # basamak
    # Duvar + çim
    for x0, x1 in ((a, s0), (s1, b)):
        p.box(((x0 + x1) / 2, 0.14, H / 2), (x1 - x0, 0.28, H + 0.05), curb, 0.02)
    for x in (a, b):
        p.box((x, d / 2, H / 2), (0.28, d, H + 0.05), curb, 0.02)
    p.box((0, d, H / 2), (b - a, 0.28, H + 0.05), curb, 0.02)
    p.box((0, 0.20, 0.075), (s1 - s0, 0.40, 0.15), conc, 0.015)
    p.box((0, 0.58, 0.15), (s1 - s0, 0.40, 0.30), conc, 0.015)
    # Çim, ortada çakıl yol ve havuzun çevresi
    n = 24
    c, r = (0, 5.4), 2.9
    path = [(-1.3, 0.75), (1.3, 0.75)]
    a0 = math.asin(1.3 / r)
    arc = [(c[0] + r * math.sin(a0 + (2 * math.pi - 2 * a0) * k / n), c[1] - r * math.cos(a0 + (2 * math.pi - 2 * a0) * k / n)) for k in range(n + 1)]
    p.add([(x, y, H + 0.006) for x, y in path + arc], [list(range(len(path + arc)))], gravel)
    p.grid([[(lerp(a, b, i / 6), lerp(0.78, d, j / 6), H) for i in range(7)] for j in range(7)], grass)
    for x0, x1 in ((a, s0), (s1, b)):
        p.quad((x0, 0.2, H), (x1, 0.2, H), (x1, 0.78, H), (x0, 0.78, H), grass)
    edge = [(1.3, 0.75)] + arc + [(-1.3, 0.75)]
    p.tube([(x, y, H + 0.01) for x, y in edge], 0.045, curb, 5)
    rnd = random.Random(6)
    for k in range(70):  # çim tutamları ve papatya
        x, y = rnd.uniform(a + 0.4, b - 0.4), rnd.uniform(0.6, d - 0.4)
        if (x - c[0]) ** 2 + (y - c[1]) ** 2 < (r + 0.25) ** 2 or (abs(x) < 1.7 and y < 3):
            continue
        for q in range(3):
            t = rnd.uniform(0, 6.28)
            p.add([(x + 0.05 * math.cos(t + 1.5), y + 0.05 * math.sin(t + 1.5), H), (x - 0.05 * math.cos(t + 1.5), y - 0.05 * math.sin(t + 1.5), H), (x + 0.07 * math.cos(t), y + 0.07 * math.sin(t), H + rnd.uniform(0.1, 0.17))], [[0, 1, 2], [2, 1, 0]], leafb)
        if k % 2 == 0:
            p.cyl((x + 0.08, y, H + 0.10), 0.035, 0.012, [white, butter, pink][k % 3], verts=6)
    return p


# ---------------- Ufuk ----------------
def far_house(p, x, y, w, d, h, wall, rnd, tile=True, front=-1):
    p.box((x, y, h / 2), (w, d, h), wall)
    if tile:
        a, b, e = x - w / 2 - 0.25, x + w / 2 + 0.25, d / 2 + 0.25
        p.quad((a, y - e, h), (b, y - e, h), (b, y, h + d * 0.28), (a, y, h + d * 0.28), bdr)
        p.quad((b, y + e, h), (a, y + e, h), (a, y, h + d * 0.28), (b, y, h + d * 0.28), bdr)
        for xx, f in ((a + 0.25, [[2, 1, 0]]), (b - 0.25, [[0, 1, 2]])):
            p.add([(xx, y - e, h), (xx, y + e, h), (xx, y, h + d * 0.28)], f, wall)
    else:
        p.box((x, y, h + 0.25), (w + 0.2, d + 0.2, 0.5), bda)
        p.box((x + w * 0.2, y, h + 1.0), (w * 0.3, d * 0.4, 1.2), wall)
    cols, rows = max(2, int(w / 1.9)), max(1, int((h - 0.6) / 2.8))
    for i in range(cols):
        for j in range(rows):
            xx, z = x + (i + 0.5) / cols * w - w / 2, 1.1 + j * 2.8
            m = lit if rnd.random() < 0.14 else bdw
            yy = y + front * (d / 2 + 0.02)
            q = [(xx - 0.45, yy, z), (xx + 0.45, yy, z), (xx + 0.45, yy, z + 1.4), (xx - 0.45, yy, z + 1.4)]
            p.add(q, [[0, 1, 2, 3] if front < 0 else [3, 2, 1, 0]], m)


@asset
def far_block():
    # Sokağın ucunu kapatan sıra bina: 6 m, düşük poligon ama yakın binalarla aynı kat yüksekliği
    rnd = random.Random(2)
    p = Part("Str_FarBlock", weighted=False)
    far_house(p, 0, 3, 6.0, 6.0, 9.4, bda, rnd)
    p.box((0, -0.03, 3.25), (6.1, 0.18, 0.16), curb)
    p.box((0, -0.02, 0.2), (6.02, 0.08, 0.4), conc)
    return p


def skyline(name, seed, minaret):
    rnd = random.Random(seed)
    p = Part(name, weighted=False)
    x = -26.0
    while x < 25:
        w = rnd.uniform(5, 8.5)
        h = rnd.uniform(8.5, 15.5)
        far_house(p, x + w / 2, rnd.uniform(0, 5), w, rnd.uniform(6, 8), h, rnd.choice([bda, bdb, bdc]), rnd, rnd.random() < 0.72)
        x += w + rnd.uniform(-0.3, 1.2)
    for k in range(5):
        xx, r = rnd.uniform(-24, 24), rnd.uniform(1.6, 2.4)
        p.blob((xx, -5.0, 6.5 + r), (r * 2, r * 2, r * 2.4), leafc, rnd, 2, 0.07)
        p.cyl((xx, -5.0, 3.5), 0.25, 7, bark, verts=6)
    if minaret:
        mx, my = 5.0, 12.0
        p.lathe([(1.0, 0), (0.95, 19), (1.35, 19.6), (1.35, 20.4), (0.75, 20.4), (0.72, 24.5), (0.95, 24.7), (0.0005, 30.5)], bda, 14, Matrix.Translation((mx, my, 0)))
        p.lathe([(1.0, 0), (0.0005, 5.8)], bdc, 14, Matrix.Translation((mx, my, 24.7)))
        dome = [(6.2 * math.cos(math.radians(a)), 11.5 + 5.2 * math.sin(math.radians(a))) for a in range(0, 90, 15)] + [(0.0005, 16.7)]
        p.lathe([(6.4, 0), (6.4, 11.5)] + dome, bdc, 20, Matrix.Translation((mx - 9.5, my + 3, 0)))
        p.cyl((mx - 9.5, my + 3, 17.4), 0.08, 1.4, brass, verts=6)
    return p


@asset
def skyline_a():
    return skyline("Str_SkylineA", 12, True)


@asset
def skyline_b():
    return skyline("Str_SkylineB", 29, False)


def tris(o):
    return sum(len(q.vertices) - 2 for q in o.data.polygons)


def write_specs():
    with open(SPEC_PATH, "w", encoding="utf-8", newline="\n") as f:
        json.dump({"materials": sorted((mw.SPEC[n] for n in OWN), key=lambda s: s["name"])}, f, indent=2)
        f.write("\n")


def build_all(only=None):
    out = []
    for fn in ASSETS:
        if only and fn.__name__ not in only:
            continue
        mw.clear()
        o = fn().build()
        mw.uv_meters(o)
        out.append((fn.__name__, o.name, tris(o), [round(v, 2) for v in o.dimensions]))
        yield o


def main():
    os.makedirs(OUT, exist_ok=True)
    unknown = ONLY - {f.__name__ for f in ASSETS}
    if unknown:
        raise SystemExit("Bilinmeyen: " + ", ".join(sorted(unknown)))
    for o in build_all(ONLY):
        mw.export_fbx(o, os.path.join(OUT, o.name + ".fbx"))
        print("STR", o.name, tris(o), [round(v, 2) for v in o.dimensions], len(o.data.materials))
    write_specs()
    print("STR_DONE")


if __name__ == "__main__":
    main()
