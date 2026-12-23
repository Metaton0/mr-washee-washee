# Mr Washee Washee - Cozy eşya seti (#145). Onaylanan stil denemesindeki (diorama) eşyaları gerçek mekana
# yerleşecek ayrı modeller olarak üretir. Çalıştırma (Blender açık olmasa da):
#   blender -b --factory-startup -P kit_build.py                 (hepsi)
#   blender -b --factory-startup -P kit_build.py -- bare_bulb    (yalnızca o fonksiyonun eşyası, hızlı)
# Çıktı: ../Models/<Ad>.fbx ve ../kit_materials.json. Kurallar: köken eşyanın zemine değen merkezi, ön yüz -Y
# (duvar eşyasında arka yüz y=0, tavan eşyasında köken tavana değen nokta). Unity tarafı: Editor/CozyKitSetup.cs.
import bpy, sys, os, math, random, types, json
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "Models"))
os.makedirs(OUT, exist_ok=True)

mw = types.ModuleType("mw")
exec(open(os.path.join(HERE, "mwlib.py"), encoding="utf-8").read(), mw.__dict__)
sys.modules["mw"] = mw
R = types.ModuleType("realism")
exec(open(os.path.join(HERE, "realism.py"), encoding="utf-8").read(), R.__dict__)
sys.modules["realism"] = R

M = mw.mat
ONLY = (
    set(a for a in sys.argv[sys.argv.index("--") + 1 :]) if "--" in sys.argv else set()
)


def B(name, loc, size, m, bevel=0.01, rot=(0, 0, 0), segs=3):
    return mw.box(name, loc, size, m, bevel=bevel, rot=rot, segs=segs)


# ---------------- Malzemeler (diorama ile aynı) ----------------
woodl = M(
    "Kit_WoodLight",
    (0.86, 0.62, 0.38),
    rough=0.5,
    kind="wood",
    scale=3.0,
    color2=(0.70, 0.46, 0.25),
)
wood_panel = M(
    "Kit_WoodPanel",
    (0.95, 0.80, 0.55),
    rough=0.5,
    kind="wood",
    scale=4.0,
    color2=(0.86, 0.66, 0.42),
)
wood_dark = M(
    "Kit_WoodDark",
    (0.42, 0.22, 0.14),
    rough=0.45,
    kind="wood",
    scale=3.0,
    color2=(0.30, 0.15, 0.09),
)
white = M("Kit_White", (0.97, 0.95, 0.90), rough=0.45)
chrome = M("Kit_Chrome", (0.85, 0.85, 0.83), rough=0.2, metal=1.0)
rubber = M("Kit_Rubber", (0.18, 0.17, 0.17), rough=0.8)
drum = M("Kit_Drum", (0.55, 0.57, 0.60), rough=0.35, metal=0.8)
lam = M("Kit_Laminate", (0.98, 0.93, 0.82), rough=0.35)
coral = M("Kit_Coral", (0.98, 0.52, 0.42), rough=0.4)
sky = M("Kit_Sky", (0.55, 0.75, 0.95), rough=0.45)
butter = M("Kit_Butter", (1.0, 0.84, 0.40), rough=0.45)
mint = M("Kit_Mint", (0.55, 0.85, 0.72), rough=0.45)
pink = M("Kit_Pink", (0.98, 0.68, 0.74), rough=0.5)
cloth_w = M(
    "Kit_ClothWhite",
    (0.97, 0.96, 0.92),
    rough=0.9,
    kind="fabric",
    scale=30,
    color2=(0.90, 0.88, 0.84),
)
cloth_s = M(
    "Kit_ClothStripe",
    (0.97, 0.95, 0.90),
    rough=0.9,
    kind="stripes",
    scale=12,
    color2=(0.45, 0.62, 0.90),
)
cloth_p = M(
    "Kit_ClothPink",
    (0.98, 0.70, 0.72),
    rough=0.9,
    kind="fabric",
    scale=30,
    color2=(0.92, 0.62, 0.66),
)
cloth_y = M(
    "Kit_ClothYellow",
    (1.0, 0.86, 0.50),
    rough=0.9,
    kind="fabric",
    scale=30,
    color2=(0.95, 0.80, 0.44),
)
bohca = M(
    "Kit_Bohca",
    (0.95, 0.80, 0.55),
    rough=0.9,
    kind="stripes",
    scale=16,
    color2=(0.85, 0.40, 0.40),
)
glass = M("Kit_Glass", (0.60, 0.78, 0.82), rough=0.05)
mw.SPEC["Kit_Glass"]["kind"] = "glass"
paper = M("Kit_Paper", (0.99, 0.97, 0.90), rough=0.9)
cork = M(
    "Kit_Cork",
    (0.85, 0.66, 0.45),
    rough=1.0,
    kind="noise",
    scale=40,
    color2=(0.72, 0.52, 0.34),
)
leaf = M("Kit_Leaf", (0.40, 0.70, 0.35), rough=0.6)
terracotta = M("Kit_Terracotta", (0.92, 0.55, 0.40), rough=0.8)
brass = M("Kit_Brass", (0.95, 0.75, 0.35), rough=0.3, metal=1.0)
velvet = M(
    "Kit_Velvet",
    (0.80, 0.12, 0.16),
    rough=0.85,
    kind="fabric",
    scale=6,
    color2=(0.55, 0.06, 0.10),
)
shade_green = M("Kit_ShadeGreen", (0.20, 0.45, 0.25), rough=0.4)
card = M(
    "Kit_Cardboard",
    (0.78, 0.60, 0.40),
    rough=0.95,
    kind="noise",
    scale=20,
    color2=(0.70, 0.52, 0.34),
)
ink = M("Kit_Ink", (0.45, 0.40, 0.38), rough=0.8)
bottle_m = M("Kit_BottleBlue", (0.55, 0.78, 0.95), rough=0.08)
tube = mw.emit("Kit_EmitTube", (1.0, 0.95, 0.85), 3.0)
warm = mw.emit("Kit_EmitWarm", (1.0, 0.72, 0.42), 2.5)
tv_screen = mw.emit("Kit_EmitScreen", (0.55, 0.85, 0.95), 1.2)
neon = mw.emit("Kit_EmitNeon", (1.0, 0.35, 0.45), 4.0)
frame_gold = M("Kit_Gold", (0.85, 0.65, 0.30), rough=0.35, metal=1.0)
canvas = M(
    "Kit_Painting",
    (0.30, 0.42, 0.55),
    rough=0.8,
    kind="stripes",
    scale=3,
    color2=(0.85, 0.55, 0.35),
)

ASSETS = []


def asset(fn):
    ASSETS.append(fn)
    return fn


def floor_plane(name, size=(3, 3)):
    return B(name, (0, 0, -0.05), (size[0], size[1], 0.1), None, bevel=0)


def drop(objs):
    for o in objs:
        bpy.data.objects.remove(o, do_unlink=True)


# ---------------- Çamaşır / kurutma makinesi ----------------
ACCENTS = {"Mint": mint, "Sky": sky, "Butter": butter, "Pink": pink}


def machine(dryer, acc, inside, body=None):
    body = body or white
    p = []
    Wd, D, Hh = 0.64, 0.64, 0.9
    x, y, z0 = 0.0, 0.0, 0.0
    fy = y - D / 2
    p.append(B("body", (x, y, Hh / 2), (Wd, D, Hh), body, bevel=0.05, segs=4))
    p.append(B("kick", (x, fy + 0.004, 0.05), (Wd - 0.1, 0.01, 0.06), acc, bevel=0.01))
    p.append(
        B("panel", (x, fy - 0.01, Hh - 0.09), (Wd - 0.1, 0.04, 0.13), acc, bevel=0.02)
    )
    for k in range(2):
        p.append(
            mw.cyl(
                "knob",
                (x + 0.13 + k * 0.08, fy - 0.04, Hh - 0.09),
                0.026,
                0.03,
                white,
                rot=(90, 0, 0),
                verts=20,
                bevel=0.008,
            )
        )
    p.append(
        B(
            "coin",
            (x - 0.15, fy - 0.035, Hh - 0.09),
            (0.1, 0.02, 0.08),
            chrome,
            bevel=0.01,
        )
    )
    p.append(
        B(
            "slot",
            (x - 0.15, fy - 0.046, Hh - 0.075),
            (0.035, 0.004, 0.01),
            rubber,
            bevel=0,
        )
    )
    p.append(
        B("led", (x, fy - 0.034, Hh - 0.09), (0.05, 0.004, 0.025), rubber, bevel=0)
    )
    dz = 0.42 if not dryer else 0.45
    Rr = 0.2 if not dryer else 0.22
    p.append(mw.torus("ring", (x, fy - 0.03, dz), Rr, 0.035, chrome, rot=(90, 0, 0)))
    p.append(
        mw.cyl(
            "gasket",
            (x, fy - 0.005, dz),
            Rr + 0.015,
            0.02,
            acc,
            rot=(90, 0, 0),
            verts=32,
        )
    )
    p.append(
        mw.cyl(
            "drum", (x, fy + 0.02, dz), Rr - 0.02, 0.02, drum, rot=(90, 0, 0), verts=32
        )
    )
    p.append(
        B(
            "handle",
            (x + Rr + 0.025, fy - 0.05, dz),
            (0.03, 0.035, 0.11),
            chrome,
            bevel=0.012,
        )
    )
    p.append(
        mw.cyl(
            "glass",
            (x, fy - 0.02, dz),
            Rr - 0.015,
            0.012,
            glass,
            rot=(90, 0, 0),
            verts=32,
        )
    )
    if not dryer:
        p.append(
            mw.sphere(
                "inside", (x - 0.03, fy + 0.06, dz - 0.07), (0.28, 0.08, 0.16), inside
            )
        )
        p.append(
            B(
                "drawer",
                (x - 0.15, fy - 0.012, Hh - 0.22),
                (0.24, 0.025, 0.07),
                white,
                bevel=0.012,
            )
        )
    else:
        for k in range(4):
            p.append(
                B(
                    "vent",
                    (x, fy - 0.004, 0.12 + k * 0.03),
                    (0.3, 0.006, 0.01),
                    acc,
                    bevel=0,
                )
            )
    return p


for _i, (_n, _a) in enumerate(ACCENTS.items()):

    def _w(n=_n, a=_a, i=_i):
        return "Washer_" + n, machine(False, a, [cloth_p, cloth_s, cloth_y, cloth_p][i])

    def _d(n=_n, a=_a):
        return "Dryer_" + n, machine(True, a, None)

    asset(_w)
    asset(_d)


# ---------------- Tezgah (2,6 m; gerçek tezgahın ölçüsü) ----------------
@asset
def counter():
    L, D, H = 2.6, 0.7, 1.06
    p = [B("c_body", (0, 0, H / 2), (L, D, H), woodl, bevel=0.02)]
    n = 6
    for k in range(n):
        x = -L / 2 + (k + 0.5) * L / n
        p.append(
            B(
                "c_panel",
                (x, -D / 2 - 0.01, 0.55),
                (L / n - 0.06, 0.02, 0.8),
                wood_panel,
                bevel=0.01,
            )
        )
    p.append(B("c_kick", (0, -D / 2 - 0.02, 0.05), (L, 0.04, 0.1), coral, bevel=0.01))
    p.append(
        B(
            "c_top",
            (0, -0.03, H + 0.0275),
            (L + 0.15, D + 0.15, 0.055),
            lam,
            bevel=0.022,
        )
    )
    # uçlarda süs: zil, kupa, bozuk para kavanozu (ortası oyun düğmelerine boş kalır)
    p.append(mw.cyl("bell_b", (-1.15, -0.15, H + 0.065), 0.05, 0.02, rubber, verts=24))
    p.append(mw.sphere("bell", (-1.15, -0.15, H + 0.085), (0.09, 0.09, 0.07), chrome))
    p.append(
        mw.cyl("mug", (-1.0, 0.12, H + 0.105), 0.045, 0.1, butter, verts=20, bevel=0.01)
    )
    p.append(
        mw.cyl("jar", (1.15, -0.1, H + 0.13), 0.06, 0.15, glass, verts=24, bevel=0.01)
    )
    p.append(
        mw.cyl(
            "jar_lid",
            (1.15, -0.1, H + 0.215),
            0.062,
            0.02,
            coral,
            verts=24,
            bevel=0.004,
        )
    )
    p.append(
        B(
            "ledger",
            (1.0, 0.15, H + 0.07),
            (0.32, 0.24, 0.03),
            sky,
            bevel=0.008,
            rot=(0, 0, 8),
        )
    )
    return "Counter", p


# ---------------- Katlama masası + katlanmış havlular + örtülen havlu ----------------
@asset
def folding_table():
    p = [B("t_top", (0, 0, 0.8), (1.4, 0.75, 0.05), lam, bevel=0.025)]
    for dx in (-0.6, 0.6):
        for dy in (-0.28, 0.28):
            p.append(mw.cyl("t_leg", (dx, dy, 0.39), 0.022, 0.78, mint, verts=12))
    for k, (x, y, m, rz) in enumerate(
        [
            (-0.35, -0.1, cloth_w, 3),
            (-0.35, -0.1, cloth_s, -4),
            (-0.35, -0.1, cloth_p, 2),
            (-0.35, -0.1, cloth_y, -2),
            (0.15, 0.15, cloth_s, 5),
            (0.15, 0.15, cloth_w, -3),
        ]
    ):
        z = 0.855 + (k if k < 4 else k - 4) * 0.065
        p.append(
            B(
                "fold",
                (x, y, z),
                (0.36, 0.28, 0.06),
                m,
                bevel=0.028,
                rot=(0, 0, rz),
                segs=4,
            )
        )
    top = p[0]
    fl = floor_plane("f_floor")
    p.append(
        R.cloth(
            "towel",
            (0.38, -0.08, 0.83),
            (0.55, 0.42),
            cloth_p,
            [top, fl],
            frames=55,
            height=0.12,
            rot=(12, 0, 8),
            seed=1,
        )
    )
    R.remove_colliders()
    drop([fl])
    return "FoldingTable", p


# ---------------- Bekleme sandalyeleri (kiriş üstünde dört kabuk) ----------------
@asset
def waiting_chairs():
    p, n, pitch = [], 4, 0.52
    ys = [(-(n - 1) / 2 + i) * pitch for i in range(n)]
    for i, y in enumerate(ys):
        c = R.chair_shell("chair%d" % i, (0.0, y, 0.0), coral)
        p.append(c)
        for dy in (-0.15, 0.15):
            p.append(
                mw.cyl(
                    "strut",
                    (0.02, y + dy, 0.405),
                    0.012,
                    0.36,
                    chrome,
                    rot=(0, 90, 0),
                    verts=8,
                )
            )
    L = (n - 1) * pitch + 0.5
    p.append(B("beam", (0.07, 0, 0.37), (0.05, L, 0.05), chrome, bevel=0.012))
    for y in (-L / 2 + 0.1, L / 2 - 0.1):
        p.append(mw.cyl("post", (0.07, y, 0.19), 0.02, 0.38, chrome, verts=12))
        p.append(B("foot", (0.07, y, 0.012), (0.46, 0.06, 0.024), chrome, bevel=0.008))
    p.append(
        B(
            "mag",
            (-0.03, ys[1] + 0.02, 0.475),
            (0.21, 0.28, 0.012),
            sky,
            bevel=0.002,
            rot=(0, 0, 14),
        )
    )
    o = mw.join("tmp", p)
    # kabuğun sırtı +X'e bakar; ön yüz -Y kuralı için 90 derece çevir
    o.rotation_euler = (0, 0, math.radians(-90))
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    return "WaitingChairs", [o]


# ---------------- Tel araba (içinde çamaşır) ----------------
@asset
def wire_cart():
    cart, _ = R.wire_cart("cart", (0.0, 0.0, 0.0), chrome, rubber)
    p = [cart]
    for k, (m, sz, rot) in enumerate(
        [
            (cloth_s, (0.6, 0.5), (25, -15, 10)),
            (cloth_w, (0.5, 0.45), (-30, 20, 60)),
            (cloth_p, (0.4, 0.3), (40, 10, -30)),
        ]
    ):
        c = R.cloth(
            "cc%d" % k,
            ((k - 1) * 0.08, 0.0, 0.95),
            sz,
            m,
            [cart] + p[1:],
            frames=55,
            height=0.12 + k * 0.08,
            rot=rot,
            seed=10 + k,
        )
        p.append(c)
    R.remove_colliders()
    return "WireCart", p


# ---------------- Plastik sepetler (içinde çamaşır) ----------------
def basket_with_laundry(m, mats, seed):
    b = R.basket("b", (0, 0, 0), (0.52, 0.38, 0.30), m)
    fl = floor_plane("bf")
    p, prev = [b], []
    for k, cm in enumerate(mats):
        c = R.cloth(
            "bc%d" % k,
            (0.03 * (k - 1), 0.02 * (k - 1), 0.3),
            (0.40, 0.34),
            cm,
            [b, fl] + prev,
            frames=70,
            height=0.12 + k * 0.12,
            res=22,
            stiffness=2.5,
            bend=0.02,
            rot=(25 - 25 * k, 20 * (k - 1), 40 * k),
            seed=seed + k,
        )
        prev.append(c)
        p.append(c)
    R.remove_colliders()
    drop([fl])
    return p


@asset
def basket_butter():
    return "LaundryBasket_Butter", basket_with_laundry(
        butter, (cloth_p, cloth_w, cloth_y), 20
    )


@asset
def basket_mint():
    return "LaundryBasket_Mint", basket_with_laundry(
        mint, (cloth_s, cloth_y, cloth_p), 30
    )


# ---------------- Bohça ----------------
@asset
def bundle():
    lump = mw.sphere("core", (0, 0, 0.2), (0.42, 0.38, 0.34), cloth_w)
    fl = floor_plane("bf")
    c = R.cloth(
        "bundle",
        (0, 0, 0.4),
        (0.95, 0.95),
        bohca,
        [lump, fl],
        frames=60,
        height=0.08,
        res=32,
        stiffness=3,
        seed=5,
    )
    R.remove_colliders()
    drop([fl])
    return "ClothBundle", [lump, c]


# ---------------- Kayıp eşya kutusu ----------------
@asset
def lost_box():
    import bmesh

    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(0.42, 0.34, 0.3), verts=bm.verts)
    bm.normal_update()
    bmesh.ops.delete(
        bm, geom=[f for f in bm.faces if f.normal.z > 0.9], context="FACES_ONLY"
    )
    lf = R._mesh_obj("box", bm, card)
    lf.location = (0, 0, 0.15)
    s = lf.modifiers.new("Solid", "SOLIDIFY")
    s.thickness = 0.008
    R.apply_all(lf)
    p = [lf]
    for dx, ang in [(-0.21, -120), (0.21, 120)]:
        p.append(
            B(
                "flap",
                (dx, 0, 0.31),
                (0.008, 0.33, 0.16),
                card,
                bevel=0,
                rot=(0, ang / 4, 0),
            )
        )
    p.append(B("label", (0.02, -0.172, 0.2), (0.2, 0.004, 0.08), paper, bevel=0))
    fl = floor_plane("bf")
    p.append(
        R.cloth(
            "scarf",
            (0, 0, 0.32),
            (0.5, 0.16),
            cloth_s,
            [lf, fl],
            frames=55,
            height=0.08,
            rot=(0, 0, 40),
            seed=31,
        )
    )
    R.remove_colliders()
    drop([fl])
    return "LostBox", p


# ---------------- Saksı bitki ----------------
@asset
def plant():
    rnd = random.Random(7)
    p = [mw.cyl("pot", (0, 0, 0.2), 0.2, 0.4, terracotta, verts=24, bevel=0.02)]
    p.append(mw.cyl("soil", (0, 0, 0.39), 0.18, 0.02, card, verts=24))
    for k in range(18):
        a = math.radians(k * 137.5)
        r = 0.1 + 0.18 * rnd.random()
        z = 0.6 + 0.75 * rnd.random()
        o = mw.sphere(
            "leaf", (math.cos(a) * r, math.sin(a) * r, z), (0.28, 0.12, 0.04), leaf
        )
        o.rotation_euler = (
            math.radians(rnd.uniform(-35, 35)),
            math.radians(rnd.uniform(20, 50)),
            a,
        )
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
        p.append(o)
        p.append(
            mw.cyl(
                "stem",
                (math.cos(a) * r * 0.5, math.sin(a) * r * 0.5, (0.4 + z) / 2),
                0.008,
                z - 0.4,
                leaf,
                verts=6,
            )
        )
    return "PottedPlant", p


@asset
def hanging_plant():
    # köken tavanda; aşağı sarkar
    p = [mw.cyl("cord", (0, 0, -0.3), 0.004, 0.6, white, verts=6)]
    p.append(mw.cyl("pot", (0, 0, -0.69), 0.14, 0.18, white, verts=20, bevel=0.01))
    for k in range(10):
        a = math.radians(k * 36)
        p.append(
            mw.sphere(
                "vine",
                (math.cos(a) * 0.15, math.sin(a) * 0.15, -0.85 - 0.12 * (k % 3)),
                (0.08, 0.08, 0.35),
                leaf,
            )
        )
    return "HangingPlant", p


# ---------------- Duvar rafı + deterjan şişeleri ----------------
@asset
def shelf_bottles():
    p = []
    for z in (0.0, 0.4):
        p.append(B("shelf", (0, -0.14, z), (1.6, 0.28, 0.035), woodl, bevel=0.01))
        for x in (-0.65, 0.65):
            p.append(
                B(
                    "bracket",
                    (x, -0.06, z - 0.08),
                    (0.03, 0.12, 0.14),
                    white,
                    bevel=0.005,
                )
            )
    cols = [sky, mint, butter, coral, pink, sky, mint]
    for k, h in enumerate([0.24, 0.22, 0.2, 0.26, 0.2, 0.24, 0.18]):
        x = -0.65 + k * 0.16
        p.append(
            B(
                "det",
                (x, -0.14, 0.0175 + h / 2),
                (0.1, 0.12, h),
                cols[k],
                bevel=0.035,
                segs=4,
            )
        )
        p.append(
            mw.cyl(
                "cap",
                (x + 0.02, -0.14, 0.0175 + h + 0.02),
                0.028,
                0.04,
                white,
                verts=16,
                bevel=0.008,
            )
        )
    # üst rafta: radyo ve katlanmış havlular
    p.append(B("radio", (-0.45, -0.14, 0.5), (0.26, 0.14, 0.16), mint, bevel=0.025))
    p.append(
        mw.cyl("spk", (-0.5, -0.215, 0.5), 0.05, 0.01, white, rot=(90, 0, 0), verts=20)
    )
    for k, m in enumerate([cloth_w, cloth_s, cloth_y]):
        p.append(
            B(
                "fold",
                (0.35, -0.14, 0.45 + k * 0.06),
                (0.36, 0.24, 0.06),
                m,
                bevel=0.025,
                rot=(0, 0, 3 - 2 * k),
                segs=4,
            )
        )
    return "ShelfBottles", p


# ---------------- Retro televizyon (duvar rafında) ----------------
@asset
def retro_tv():
    p = [B("arm", (0, -0.12, 0.0), (0.3, 0.24, 0.03), white, bevel=0.01)]
    p.append(B("tv", (0, -0.2, 0.19), (0.42, 0.34, 0.34), coral, bevel=0.06, segs=4))
    p.append(B("bezel", (0, -0.375, 0.2), (0.32, 0.02, 0.26), white, bevel=0.03))
    p.append(B("screen", (0, -0.388, 0.2), (0.27, 0.005, 0.2), tv_screen, bevel=0))
    for rx in (25, -25):
        p.append(
            mw.cyl(
                "ant",
                (0.1 * (1 if rx > 0 else -1), -0.2, 0.5),
                0.006,
                0.35,
                chrome,
                rot=(0, rx, 0),
                verts=8,
            )
        )
    return "RetroTV", p


# ---------------- Tavan vantilatörü ----------------
@asset
def ceiling_fan():
    p = [mw.cyl("rod", (0, 0, -0.15), 0.012, 0.3, white, verts=10)]
    p.append(mw.cyl("cap", (0, 0, -0.01), 0.07, 0.02, white, verts=20))
    p.append(mw.cyl("motor", (0, 0, -0.33), 0.11, 0.1, white, verts=24, bevel=0.02))
    p.append(mw.sphere("bowl", (0, 0, -0.41), (0.36, 0.36, 0.2), butter, segs=24))
    for k in range(4):
        a = k * 90 + 20
        r = 0.42
        p.append(
            B(
                "blade",
                (math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r, -0.325),
                (0.62, 0.14, 0.012),
                woodl,
                bevel=0.006,
                rot=(0, 0, a),
            )
        )
    return "CeilingFan", p


@asset
def fluorescent():
    p = [B("fix", (0, 0, -0.03), (1.3, 0.26, 0.06), white, bevel=0.02)]
    for dy in (-0.05, 0.05):
        p.append(
            mw.cyl("tube", (0, dy, -0.075), 0.018, 1.2, tube, rot=(0, 90, 0), verts=12)
        )
    return "FluorescentLight", p


@asset
def pendant():
    p = [mw.cyl("cord", (0, 0, -0.35), 0.005, 0.7, white, verts=6)]
    p.append(mw.sphere("shade", (0, 0, -0.75), (0.34, 0.34, 0.2), butter, segs=24))
    p.append(mw.sphere("bulb", (0, 0, -0.83), (0.1, 0.1, 0.08), warm))
    return "PendantLamp", p


@asset
def casino_lamp():
    # bilardo tipi yeşil abajur, masaların üstüne
    p = [mw.cyl("cord", (0, 0, -0.45), 0.006, 0.9, rubber, verts=6)]
    p.append(
        mw.cyl("shade", (0, 0, -0.98), 0.3, 0.16, shade_green, verts=28, bevel=0.01)
    )
    p.append(mw.cyl("rim", (0, 0, -1.065), 0.305, 0.02, brass, verts=28))
    p.append(mw.sphere("bulb", (0, 0, -1.04), (0.16, 0.16, 0.08), warm))
    return "CasinoLamp", p


@asset
def wall_sconce():
    p = [B("plate", (0, -0.015, 0), (0.12, 0.03, 0.2), brass, bevel=0.01)]
    p.append(
        mw.cyl("arm", (0, -0.09, 0.0), 0.012, 0.14, brass, rot=(90, 0, 0), verts=8)
    )
    p.append(
        mw.cyl("shade", (0, -0.17, 0.08), 0.08, 0.14, velvet, verts=20, bevel=0.005)
    )
    p.append(mw.sphere("bulb", (0, -0.17, 0.04), (0.07, 0.07, 0.07), warm))
    return "WallSconce", p


# ---------------- Duvar süsleri ----------------
@asset
def wall_clock():
    p = [
        mw.cyl(
            "clock",
            (0, -0.025, 0),
            0.18,
            0.05,
            butter,
            rot=(90, 0, 0),
            verts=40,
            bevel=0.01,
        )
    ]
    p.append(
        mw.cyl("face", (0, -0.052, 0), 0.15, 0.01, paper, rot=(90, 0, 0), verts=40)
    )
    p.append(B("hand1", (0, -0.06, 0.04), (0.014, 0.004, 0.09), rubber, bevel=0))
    p.append(
        B(
            "hand2",
            (0.04, -0.06, 0.0),
            (0.11, 0.004, 0.012),
            rubber,
            bevel=0,
            rot=(0, 30, 0),
        )
    )
    return "WallClock", p


@asset
def corkboard():
    rnd = random.Random(3)
    p = [B("frame", (0, -0.01, 0), (0.76, 0.02, 0.56), white, bevel=0.008)]
    p.append(B("cork", (0, -0.025, 0), (0.7, 0.012, 0.5), cork, bevel=0))
    for k in range(7):
        x = -0.25 + (k % 4) * 0.17 + rnd.uniform(-0.03, 0.03)
        z = -0.13 + (k // 4) * 0.24 + rnd.uniform(-0.03, 0.03)
        p.append(
            B(
                "note",
                (x, -0.033, z),
                (0.12, 0.004, 0.15),
                [paper, butter, pink, sky][k % 4],
                bevel=0,
                rot=(0, rnd.uniform(-10, 10), 0),
            )
        )
        p.append(
            mw.cyl(
                "pin",
                (x, -0.038, z + 0.06),
                0.009,
                0.01,
                coral,
                rot=(90, 0, 0),
                verts=10,
            )
        )
    return "Corkboard", p


@asset
def poster_sun():
    p = [B("frame", (0, -0.005, 0), (0.6, 0.01, 0.83), white, bevel=0)]
    p.append(B("bg", (0, -0.012, 0), (0.55, 0.006, 0.78), sky, bevel=0))
    p.append(
        mw.cyl("sun", (0, -0.017, 0.15), 0.16, 0.006, butter, rot=(90, 0, 0), verts=32)
    )
    p.append(B("hill", (0, -0.018, -0.25), (0.55, 0.006, 0.28), mint, bevel=0))
    return "PosterSun", p


@asset
def price_board():
    p = [B("board", (0, -0.006, 0), (0.5, 0.012, 0.6), paper, bevel=0.005)]
    p.append(B("head", (0, -0.014, 0.22), (0.5, 0.006, 0.12), coral, bevel=0))
    for k, c in enumerate([mint, sky, butter, pink]):
        p.append(
            B(
                "line",
                (-0.05, -0.014, 0.08 - k * 0.09),
                (0.32, 0.006, 0.02),
                ink,
                bevel=0,
            )
        )
        p.append(
            mw.cyl(
                "dot",
                (0.2, -0.015, 0.08 - k * 0.09),
                0.02,
                0.006,
                c,
                rot=(90, 0, 0),
                verts=12,
            )
        )
    return "PriceBoard", p


@asset
def bunting():
    # 4 m boyunca flama; köken ipin ortası, ip y=0'da
    p = [mw.cyl("string", (0, 0, 0), 0.003, 4.0, white, rot=(0, 90, 0), verts=6)]
    cols = [coral, butter, mint, sky, pink]
    for k in range(17):
        x = -1.92 + k * 0.24
        z = -0.08 * math.sin(math.pi * ((k % 8) / 7.0))
        p.append(
            mw.cone(
                "flag",
                (x, 0, z - 0.06),
                0.08,
                0.004,
                cols[k % 5],
                rot=(90, 180, 0),
                verts=3,
            )
        )
    return "Bunting", p


@asset
def dispenser():
    p = [B("disp", (0, -0.06, 0), (0.3, 0.12, 0.5), coral, bevel=0.04, segs=4)]
    p.append(B("win", (0, -0.125, 0.1), (0.2, 0.01, 0.2), sky, bevel=0.01))
    p.append(B("slot", (0, -0.125, -0.15), (0.12, 0.01, 0.05), chrome, bevel=0.005))
    return "SoapDispenser", p


@asset
def hook_rail():
    p = [B("rail", (0, -0.015, 0), (0.8, 0.03, 0.08), woodl, bevel=0.012)]
    for x in (-0.25, 0.0, 0.25):
        p.append(
            mw.cyl("hook", (x, -0.05, 0), 0.008, 0.06, brass, rot=(90, 0, 0), verts=8)
        )
    p.append(
        B(
            "jacket",
            (-0.15, -0.07, -0.42),
            (0.42, 0.1, 0.75),
            butter,
            bevel=0.06,
            segs=4,
        )
    )
    return "HookRail", p


@asset
def clothesline():
    # 3 m ip, üstünde mandallı çamaşırlar; köken ipin ortası
    p = [mw.cyl("line", (0, 0, 0), 0.004, 3.0, white, rot=(0, 90, 0), verts=6)]
    for x in (-1.5, 1.5):
        p.append(B("plate", (x, 0, 0), (0.03, 0.06, 0.06), white, bevel=0.01))
    pin_wood = M("Kit_PinWood", (0.90, 0.72, 0.48), rough=0.6)
    for k, (x, (w, h), m) in enumerate(
        [
            (-1.1, (0.42, 0.55), cloth_s),
            (-0.5, (0.55, 0.42), cloth_p),
            (0.1, (0.38, 0.5), cloth_y),
            (0.75, (0.6, 0.38), cloth_w),
        ]
    ):
        p.append(
            R.cloth(
                "hang%d" % k,
                (x, 0, 0.006),
                (w, h * 1.6),
                m,
                [],
                frames=60,
                height=0.0,
                res=22,
                pins=R.mid_pins,
                stiffness=3,
                bend=0.02,
                jitter=0.004,
                seed=40 + k,
            )
        )
        for s_ in (-1, 1):
            p.append(
                B(
                    "pin",
                    (x + s_ * (w / 2 - 0.05), 0, 0.01),
                    (0.012, 0.03, 0.07),
                    pin_wood,
                    bevel=0.003,
                )
            )
    return "Clothesline", p


@asset
def water_cooler():
    p = [B("cooler", (0, 0, 0.48), (0.32, 0.32, 0.96), white, bevel=0.03)]
    p.append(B("recess", (0, -0.162, 0.66), (0.2, 0.01, 0.22), rubber, bevel=0.01))
    for dx, col in ((-0.05, sky), (0.05, coral)):
        p.append(
            mw.cyl(
                "tap",
                (dx, -0.175, 0.73),
                0.018,
                0.04,
                col,
                rot=(90, 0, 0),
                verts=12,
                bevel=0.004,
            )
        )
    p.append(B("drip", (0, -0.15, 0.56), (0.16, 0.08, 0.02), chrome, bevel=0.005))
    p.append(mw.cyl("bottle", (0, 0, 1.22), 0.14, 0.44, bottle_m, verts=32, bevel=0.04))
    p.append(mw.cyl("neck", (0, 0, 0.98), 0.05, 0.06, bottle_m, verts=16, bevel=0.005))
    for k in range(3):
        p.append(
            mw.cyl("ring", (0, 0, 1.08 + k * 0.14), 0.142, 0.012, bottle_m, verts=32)
        )
    return "WaterCooler", p


@asset
def trash_bin():
    p = [mw.cyl("bin", (0, 0, 0.21), 0.14, 0.42, white, verts=28, bevel=0.01)]
    p.append(mw.cyl("lid", (0, 0, 0.435), 0.145, 0.04, coral, verts=28, bevel=0.012))
    p.append(B("pedal", (0, -0.15, 0.03), (0.1, 0.05, 0.02), rubber, bevel=0.005))
    return "TrashBin", p


@asset
def wet_floor_sign():
    yellow = butter
    p = []
    for s in (-1, 1):
        p.append(
            B(
                "leaf",
                (0, s * 0.1, 0.3),
                (0.3, 0.02, 0.6),
                yellow,
                bevel=0.01,
                rot=(s * 10, 0, 0),
            )
        )
    p.append(
        B("icon", (0, -0.115, 0.32), (0.14, 0.004, 0.18), ink, bevel=0, rot=(-10, 0, 0))
    )
    return "WetFloorSign", p


@asset
def doormat():
    return "Doormat", [B("mat", (0, 0, 0.006), (1.2, 0.7, 0.012), bohca, bevel=0.004)]


@asset
def open_sign():
    # vitrinde "AÇIK" neon tabelası (yazı değil şekil: kalp ve çerçeve)
    p = [B("back", (0, -0.01, 0), (0.6, 0.02, 0.3), rubber, bevel=0.01)]
    p.append(
        mw.torus("frame", (0, -0.03, 0), 0.0, 0.0, neon)
        if False
        else B("f1", (0, -0.03, 0.13), (0.54, 0.012, 0.012), neon, bevel=0)
    )
    p.append(B("f2", (0, -0.03, -0.13), (0.54, 0.012, 0.012), neon, bevel=0))
    p.append(B("f3", (-0.27, -0.03, 0), (0.012, 0.012, 0.27), neon, bevel=0))
    p.append(B("f4", (0.27, -0.03, 0), (0.012, 0.012, 0.27), neon, bevel=0))
    for s in (-1, 1):
        p.append(
            mw.sphere("heart", (s * 0.035, -0.03, 0.02), (0.08, 0.012, 0.08), neon)
        )
    p.append(
        mw.cone("tip", (0, -0.03, -0.03), 0.075, 0.012, neon, rot=(90, 0, 180), verts=3)
    )
    return "OpenSign", p


# ---------------- Perde kapı (depoya geçiş; açık, yanlara toplanmış) ----------------
@asset
def curtain_door():
    W, H = 1.4, 2.3

    def panel(name, x0, x1, gather):
        bpy.ops.mesh.primitive_grid_add(x_subdivisions=40, y_subdivisions=14, size=1)
        o = bpy.context.active_object
        o.name = name
        w = x1 - x0
        for v in o.data.vertices:
            u = v.co.x + 0.5
            t = v.co.y + 0.5
            folds = 0.04 * math.sin(u * math.pi * 7) * (0.6 + 0.4 * t)
            sway = gather * (1 - t) ** 2 * (u - (0 if gather > 0 else 1))
            v.co = (x0 + u * w + sway, -0.06 + folds, 0.05 + t * (H - 0.1))
        s = o.modifiers.new("Solid", "SOLIDIFY")
        s.thickness = 0.015
        o.data.materials.append(velvet)
        bpy.ops.object.shade_smooth()
        return o

    p = [
        panel("cl", -W / 2, -W / 2 + 0.42, -0.12),
        panel("cr", W / 2 - 0.42, W / 2, 0.12),
    ]
    p.append(
        mw.cyl(
            "rod", (0, -0.06, H - 0.02), 0.02, W + 0.2, brass, rot=(0, 90, 0), verts=16
        )
    )
    for k in range(12):
        x = -W / 2 + 0.05 + k * (W - 0.1) / 11
        p.append(
            mw.torus("ring", (x, -0.06, H - 0.02), 0.03, 0.007, brass, rot=(0, 90, 0))
        )
    for s in (-1, 1):
        p.append(
            mw.sphere(
                "tie", (s * (W / 2 - 0.05), -0.08, 1.1), (0.08, 0.08, 0.08), brass
            )
        )
    p.append(B("sign", (0, -0.07, H - 0.2), (0.38, 0.012, 0.13), coral, bevel=0.01))
    p.append(B("sign_b", (0, -0.063, H - 0.2), (0.41, 0.008, 0.16), brass, bevel=0.005))
    return "CurtainDoor", p


# ---------------- Depo / gazino eşyaları ----------------
@asset
def box_stack():
    p = []
    for k, (x, y, z, s, rz) in enumerate(
        [
            (0, 0, 0.2, (0.6, 0.45, 0.4), 0),
            (0.05, 0.02, 0.6, (0.5, 0.4, 0.4), 8),
            (-0.02, 0, 0.92, (0.4, 0.32, 0.24), -6),
        ]
    ):
        p.append(B("box", (x, y, z), s, card, bevel=0.012, rot=(0, 0, rz)))
        p.append(
            B(
                "tape",
                (x, y, z + s[2] / 2 + 0.001),
                (0.06, s[1] + 0.004, 0.003),
                lam,
                bevel=0,
                rot=(0, 0, rz),
            )
        )
    return "BoxStack", p


@asset
def laundry_sacks():
    rnd = random.Random(9)
    p = []
    for k, (x, y, m) in enumerate(
        [(-0.25, 0.05, cloth_w), (0.22, -0.05, bohca), (0.0, 0.25, cloth_s)]
    ):
        o = mw.sphere("sack", (x, y, 0.26), (0.5, 0.45, 0.55), m, segs=16)
        for v in o.data.vertices:
            v.co.z = max(v.co.z, 0.0)
            v.co *= 1.0 + rnd.uniform(-0.04, 0.04)
        p.append(o)
        p.append(mw.cyl("knot", (x, y, 0.57), 0.05, 0.08, m, verts=10))
    return "LaundrySacks", p


@asset
def painting():
    p = [B("frame", (0, -0.02, 0), (0.8, 0.04, 0.6), frame_gold, bevel=0.012)]
    p.append(B("canvas", (0, -0.042, 0), (0.68, 0.006, 0.48), canvas, bevel=0))
    return "Painting", p


@asset
def palm():
    rnd = random.Random(12)
    p = [mw.cyl("pot", (0, 0, 0.25), 0.24, 0.5, brass, verts=24, bevel=0.02)]
    p.append(mw.cyl("trunk", (0, 0, 0.9), 0.035, 0.9, wood_dark, verts=10))
    for k in range(9):
        a = math.radians(k * 40)
        o = mw.sphere(
            "frond",
            (math.cos(a) * 0.35, math.sin(a) * 0.35, 1.3),
            (0.75, 0.16, 0.03),
            leaf,
        )
        o.rotation_euler = (0, math.radians(25 + rnd.uniform(-8, 8)), a)
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
        p.append(o)
    return "PalmPlant", p


@asset
def table_rim():
    # gazino masasının çuhasına ahşap kenar (masa 1,6 x 0,9); köken masa üstü
    L, D, t = 1.6, 0.9, 0.05
    p = []
    for s in (-1, 1):
        p.append(
            B(
                "rl",
                (0, s * (D / 2 + t / 2), 0.0),
                (L + 2 * t, t, 0.05),
                wood_dark,
                bevel=0.015,
            )
        )
        p.append(
            B("rs", (s * (L / 2 + t / 2), 0, 0.0), (t, D, 0.05), wood_dark, bevel=0.015)
        )
    return "CasinoTableRim", p


# ---------------- Eşya seviyeleri (#156, docs/26 §6): köhne (1) ve düzgün (2) varyantlar ----------------
# Seviye 3 yukarıdaki Cozy eşyalardır. Köhne: sararmış, paslı, bantlı; düzgün: sade beyaz/tahta.
old_white = M("Kit_OldWhite", (0.80, 0.76, 0.64), rough=0.7, noise=0.35, kind="noise", color2=(0.55, 0.38, 0.22))
rust = M("Kit_Rust", (0.48, 0.30, 0.18), rough=0.85, noise=0.5, kind="noise", color2=(0.30, 0.18, 0.10))
tape = M("Kit_Tape", (0.62, 0.62, 0.60), rough=0.6)
steel = M("Kit_Steel", (0.62, 0.64, 0.66), rough=0.45, metal=0.6)
plastic_w = M("Kit_PlasticWhite", (0.90, 0.90, 0.88), rough=0.55, noise=0.15, kind="noise", color2=(0.70, 0.68, 0.62))
plastic_g = M("Kit_PlasticGrey", (0.45, 0.46, 0.47), rough=0.6)
felt_cheap = M("Kit_FeltCheap", (0.18, 0.40, 0.24), rough=0.95, noise=0.2, kind="fabric", color2=(0.14, 0.32, 0.19))
chipboard = M("Kit_Chipboard", (0.72, 0.60, 0.42), rough=0.9, noise=0.6, kind="noise", color2=(0.50, 0.38, 0.24))
paint_blue = M("Kit_PaintBlue", (0.48, 0.60, 0.68), rough=0.6)


def _broken_sign(fy, z):
    return [
        B("sign", (0.0, fy - 0.055, z), (0.26, 0.004, 0.18), paper, bevel=0, rot=(0, 4, 0)),
        B("sign_ink", (0.0, fy - 0.058, z + 0.03), (0.2, 0.002, 0.035), ink, bevel=0, rot=(0, 4, 0)),
        B("sign_ink2", (0.0, fy - 0.058, z - 0.03), (0.14, 0.002, 0.02), ink, bevel=0, rot=(0, 4, 0)),
    ]


def old_machine(dryer):
    p = machine(dryer, rust, cloth_w if not dryer else None, body=old_white)
    fy = -0.32
    dz = 0.42 if not dryer else 0.45
    # çapraz bant ve "ARIZALI" kağıdı, pas lekeleri, yamuk ayak
    p.append(B("tape1", (0, fy - 0.05, dz), (0.5, 0.006, 0.05), tape, bevel=0, rot=(0, 35, 0)))
    p.append(B("tape2", (0, fy - 0.052, dz), (0.5, 0.006, 0.05), tape, bevel=0, rot=(0, -35, 0)))
    if not dryer:
        p += _broken_sign(fy, 0.72)
    for k, (rx, rz, w) in enumerate([(-0.24, 0.12, 0.09), (0.22, 0.2, 0.06), (-0.2, 0.62, 0.05)]):
        p.append(B("rust_spot", (rx, fy - 0.001, rz), (w, 0.004, w * 0.7), rust, bevel=0))
    p.append(B("foot_shim", (0.26, -0.26, 0.01), (0.08, 0.06, 0.02), card, bevel=0))
    return p


@asset
def washer_old():
    return "Washer_Old", old_machine(False)


@asset
def dryer_old():
    return "Dryer_Old", old_machine(True)


@asset
def washer_plain():
    return "Washer_Plain", machine(False, steel, cloth_w, body=white)


@asset
def dryer_plain():
    return "Dryer_Plain", machine(True, steel, None, body=white)


# Masa ve sandalye: CasinoTable / Chair prefab'larının ölçüsü (masa 1,6 × 0,9, üst 0,78; sandalye oturak 0,45, arkalık +Y).
@asset
def table_plastic():
    p = [B("top", (0, 0, 0.74), (1.5, 0.85, 0.04), plastic_w, bevel=0.03, segs=4)]
    for sx in (-0.65, 0.65):
        for sy in (-0.33, 0.33):
            p.append(mw.cyl("leg", (sx, sy, 0.36), 0.025, 0.72, plastic_g, verts=16))
    p.append(B("stain", (0.3, 0.1, 0.761), (0.22, 0.16, 0.002), card, bevel=0))
    return "CasinoTable_Plastic", p


@asset
def chair_folding():
    p = [B("seat", (0, 0, 0.45), (0.42, 0.4, 0.03), plastic_g, bevel=0.01)]
    for sx in (-0.19, 0.19):
        p.append(B("legf", (sx, -0.12, 0.22), (0.025, 0.025, 0.46), steel, bevel=0, rot=(12, 0, 0)))
        p.append(B("legb", (sx, 0.14, 0.46), (0.025, 0.025, 0.92), steel, bevel=0, rot=(-8, 0, 0)))
    p.append(B("back", (0, 0.2, 0.78), (0.4, 0.03, 0.2), plastic_g, bevel=0.01))
    return "Chair_Folding", p


@asset
def table_wood():
    p = [
        B("top", (0, 0, 0.75), (1.6, 0.9, 0.05), wood_panel, bevel=0.015),
        B("felt", (0, 0, 0.778), (1.44, 0.74, 0.006), felt_cheap, bevel=0),
        B("apron", (0, 0, 0.68), (1.5, 0.8, 0.08), wood_panel, bevel=0.01),
    ]
    for sx in (-0.7, 0.7):
        for sy in (-0.35, 0.35):
            p.append(B("leg", (sx, sy, 0.34), (0.07, 0.07, 0.68), wood_panel, bevel=0.01))
    return "CasinoTable_Wood", p


@asset
def chair_wood():
    p = [B("seat", (0, 0, 0.45), (0.44, 0.42, 0.045), wood_panel, bevel=0.012)]
    for sx in (-0.18, 0.18):
        for sy in (-0.17, 0.17):
            p.append(B("leg", (sx, sy, 0.21), (0.04, 0.04, 0.42), wood_panel, bevel=0.006))
    for sx in (-0.18, 0.18):
        p.append(B("post", (sx, 0.19, 0.7), (0.04, 0.04, 0.5), wood_panel, bevel=0.006))
    p.append(B("rail", (0, 0.19, 0.88), (0.4, 0.035, 0.1), wood_panel, bevel=0.01))
    p.append(B("rail2", (0, 0.19, 0.66), (0.4, 0.03, 0.05), wood_panel, bevel=0.008))
    return "Chair_Wood", p


@asset
def counter_old():
    L, D, H = 2.6, 0.7, 1.06
    p = [
        B("c_body", (0, 0, H / 2), (L, D, H), chipboard, bevel=0.005),
        B("c_top", (0.05, -0.02, H + 0.02), (L - 0.1, D + 0.06, 0.04), chipboard, bevel=0.004),
        B("chip", (L / 2 - 0.08, -D / 2 - 0.01, H - 0.05), (0.12, 0.03, 0.1), rust, bevel=0),
        B("tape", (-0.6, -D / 2 - 0.006, 0.7), (0.5, 0.004, 0.05), tape, bevel=0, rot=(0, 6, 0)),
        B("kick", (0, -D / 2 - 0.01, 0.04), (L, 0.02, 0.08), rubber, bevel=0),
        mw.cyl("mug", (-1.0, 0.12, H + 0.09), 0.045, 0.1, old_white, verts=16),
    ]
    p += [B("ledger", (1.0, 0.15, H + 0.05), (0.3, 0.22, 0.02), card, bevel=0, rot=(0, 0, -6))]
    return "Counter_Old", p


@asset
def counter_plain():
    L, D, H = 2.6, 0.7, 1.06
    p = [
        B("c_body", (0, 0, H / 2), (L, D, H), paint_blue, bevel=0.015),
        B("c_top", (0, -0.03, H + 0.025), (L + 0.08, D + 0.1, 0.05), woodl, bevel=0.015),
        B("kick", (0, -D / 2 - 0.015, 0.05), (L, 0.03, 0.1), rubber, bevel=0.005),
        mw.cyl("bell_b", (-1.15, -0.15, H + 0.06), 0.05, 0.02, rubber, verts=24),
        mw.sphere("bell", (-1.15, -0.15, H + 0.08), (0.09, 0.09, 0.07), chrome),
    ]
    return "Counter_Plain", p


# Cozy (3) gazino masası ve sandalyesi: koyu ceviz, yeşil çuha, pirinç ayak ucu, kadife oturak.
felt_rich = M("Kit_FeltRich", (0.10, 0.38, 0.24), rough=0.9, noise=0.15, kind="fabric", color2=(0.08, 0.30, 0.19))


@asset
def table_cozy():
    L, D, H = 1.6, 0.9, 0.78
    p = [
        B("top", (0, 0, H - 0.04), (L, D, 0.06), wood_dark, bevel=0.02, segs=4),
        B("felt", (0, 0, H - 0.008), (L - 0.16, D - 0.16, 0.006), felt_rich, bevel=0.002),
        B("apron", (0, 0, H - 0.11), (L - 0.12, D - 0.12, 0.1), wood_dark, bevel=0.012),
    ]
    for sx in (-1, 1):
        p.append(B("rim_l", (0, sx * (D / 2 - 0.035), H + 0.012), (L - 0.02, 0.06, 0.035), wood_dark, bevel=0.016))
        p.append(B("rim_s", (sx * (L / 2 - 0.035), 0, H + 0.012), (0.06, D - 0.02, 0.035), wood_dark, bevel=0.016))
    for sx in (-0.68, 0.68):
        for sy in (-0.33, 0.33):
            p.append(mw.cyl("leg", (sx, sy, 0.34), 0.04, 0.64, wood_dark, verts=16, bevel=0.01))
            p.append(mw.cyl("leg_ring", (sx, sy, 0.6), 0.047, 0.03, brass, verts=16, bevel=0.005))
            p.append(mw.cyl("foot", (sx, sy, 0.02), 0.045, 0.04, brass, verts=16, bevel=0.008))
    p.append(B("brass_strip", (0, -D / 2 + 0.004, H - 0.075), (L - 0.1, 0.006, 0.012), brass, bevel=0))
    return "CasinoTable_Cozy", p


@asset
def chair_cozy():
    p = [
        B("seat", (0, 0, 0.44), (0.46, 0.44, 0.05), wood_dark, bevel=0.014),
        B("cushion", (0, -0.01, 0.485), (0.42, 0.38, 0.05), velvet, bevel=0.022, segs=4),
    ]
    for sx in (-0.19, 0.19):
        for sy in (-0.17, 0.17):
            p.append(mw.cyl("leg", (sx, sy, 0.21), 0.022, 0.42, wood_dark, verts=12, bevel=0.005))
            p.append(mw.cyl("foot", (sx, sy, 0.015), 0.025, 0.03, brass, verts=12))
    for sx in (-0.19, 0.19):
        p.append(B("post", (sx, 0.2, 0.72), (0.04, 0.04, 0.56), wood_dark, bevel=0.008))
    p.append(B("back_pad", (0, 0.205, 0.75), (0.34, 0.04, 0.3), velvet, bevel=0.018, segs=4))
    p.append(B("crest", (0, 0.2, 0.98), (0.46, 0.05, 0.06), wood_dark, bevel=0.02))
    return "Chair_Cozy", p


# Köhne gazino (1): çıplak ampul (kökeni tavan) ve damlayan tavanın altındaki kova.
bulb_on = mw.emit("Kit_EmitBulb", (1.0, 0.80, 0.50), 5.0)
bucket_m = M("Kit_BucketTin", (0.55, 0.57, 0.58), rough=0.5, metal=0.6)
puddle = M("Kit_DirtyWater", (0.30, 0.27, 0.20), rough=0.08)


@asset
def bare_bulb():
    p = [
        mw.cyl("rose", (0, 0, -0.015), 0.05, 0.03, old_white, verts=20, bevel=0.006),
        mw.cyl("cable", (0, 0, -0.5), 0.006, 0.95, rubber, verts=8),
        mw.cyl("tape", (0.0, 0, -0.62), 0.011, 0.06, tape, verts=10),
        mw.cyl("socket", (0, 0, -1.0), 0.024, 0.08, rubber, verts=16, bevel=0.005),
        mw.sphere("bulb", (0, 0, -1.085), (0.085, 0.085, 0.105), bulb_on),
    ]
    return "BareBulb", p


@asset
def leak_bucket():
    p = []
    for k in range(6):
        p.append(mw.cyl("side", (0, 0, 0.025 + k * 0.045), 0.115 + k * 0.007, 0.047, bucket_m, verts=28))
    p.append(mw.torus("lip", (0, 0, 0.275), 0.152, 0.008, bucket_m))
    p.append(mw.cyl("water", (0, 0, 0.272), 0.143, 0.006, puddle, verts=28))
    p.append(mw.torus("handle", (0, 0.02, 0.285), 0.15, 0.005, rubber, rot=(12, 0, 0)))
    p.append(mw.cyl("puddle", (0.12, -0.08, 0.002), 0.3, 0.003, puddle, verts=32))
    p.append(mw.cyl("puddle2", (-0.16, -0.17, 0.002), 0.17, 0.003, puddle, verts=28))
    return "LeakBucket", p


# Cozy gazino (3): avize, neon iskambil panosu, kadife ipli bariyer, içki arabası.
# Renk doygun, güç düşük: fazlası kamerada beyaza patlıyor.
amber = mw.emit("Kit_EmitAmber", (1.0, 0.42, 0.06), 1.5)
rose = mw.emit("Kit_EmitRose", (1.0, 0.07, 0.13), 1.9)
crystal = M("Kit_Crystal", (0.98, 0.93, 0.84), rough=0.04)
sign_black = M("Kit_SignBlack", (0.05, 0.035, 0.04), rough=0.35)
bottle_a = M("Kit_BottleAmber", (0.52, 0.24, 0.06), rough=0.12)
bottle_g = M("Kit_BottleGreen", (0.08, 0.26, 0.14), rough=0.12)


def tube(name, pts, r, m, closed=False):
    """Noktalardan geçen boru (neon, halat)."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r
    cu.bevel_resolution = 3
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for q, co in zip(sp.points, pts):
        q.co = (co[0], co[1], co[2], 1)
    sp.use_cyclic_u = closed
    o = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.convert(target="MESH")
    o = bpy.context.active_object
    o.data.materials.clear()
    o.data.materials.append(m)
    bpy.ops.object.shade_smooth()
    return o


@asset
def chandelier():
    p = [
        mw.cyl("rose", (0, 0, -0.02), 0.09, 0.04, brass, verts=28, bevel=0.01),
        mw.cyl("stem", (0, 0, -0.27), 0.012, 0.5, brass, verts=12),
        mw.sphere("ball", (0, 0, -0.5), (0.12, 0.12, 0.12), brass),
        mw.torus("ring", (0, 0, -0.62), 0.42, 0.014, brass),
        mw.torus("ring_low", (0, 0, -0.72), 0.2, 0.011, brass),
        mw.sphere("drop", (0, 0, -0.84), (0.09, 0.09, 0.12), crystal),
    ]
    for k in range(8):
        a = k * math.pi / 4
        c, s = math.cos(a), math.sin(a)
        p.append(tube("arm", [(c * 0.04, s * 0.04, -0.5), (c * 0.2, s * 0.2, -0.47), (c * 0.34, s * 0.34, -0.54), (c * 0.42, s * 0.42, -0.62)], 0.007, brass))
        p.append(mw.cyl("cup", (c * 0.42, s * 0.42, -0.595), 0.03, 0.03, brass, verts=16, bevel=0.005))
        p.append(mw.cyl("candle", (c * 0.42, s * 0.42, -0.545), 0.012, 0.08, old_white, verts=12))
        p.append(mw.sphere("flame", (c * 0.42, s * 0.42, -0.48), (0.034, 0.034, 0.06), warm, segs=12))
        b = a + math.pi / 8
        p.append(mw.sphere("tear", (math.cos(b) * 0.42, math.sin(b) * 0.42, -0.675), (0.032, 0.032, 0.06), crystal, segs=10))
        p.append(mw.sphere("tear_low", (c * 0.2, s * 0.2, -0.765), (0.028, 0.028, 0.055), crystal, segs=10))
    return "Chandelier", p


@asset
def neon_suits():
    W, H = 1.7, 0.5
    p = [
        B("board", (0, -0.02, 0), (W, 0.04, H), sign_black, bevel=0.015),
        B("frame_t", (0, -0.028, H / 2), (W + 0.05, 0.056, 0.03), brass, bevel=0.006),
        B("frame_b", (0, -0.028, -H / 2), (W + 0.05, 0.056, 0.03), brass, bevel=0.006),
        B("frame_l", (-W / 2, -0.028, 0), (0.03, 0.056, H), brass, bevel=0.006),
        B("frame_r", (W / 2, -0.028, 0), (0.03, 0.056, H), brass, bevel=0.006),
    ]
    y, r = -0.062, 0.009

    def heart(cx, flip):
        pts = []
        for k in range(40):
            t = k / 40 * 2 * math.pi
            hx = 16 * math.sin(t) ** 3
            hz = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
            pts.append((cx + hx * 0.0092, y, (-hz if flip else hz) * 0.0092 + (0.03 if flip else 0.02)))
        return pts

    # maça, kupa, sinek, karo (soldan sağa; ön yüz -Y)
    p.append(tube("spade", heart(-0.6, True), r, amber, True))
    p.append(tube("spade_stem", [(-0.6, y, -0.06), (-0.64, y, -0.16), (-0.56, y, -0.16)], r, amber, True))
    p.append(tube("heart", heart(-0.2, False), r, rose, True))
    for cx, cz in ((0.2, 0.09), (0.13, -0.03), (0.27, -0.03)):
        p.append(tube("club", [(cx + 0.066 * math.cos(k / 20 * 2 * math.pi), y, cz + 0.066 * math.sin(k / 20 * 2 * math.pi)) for k in range(20)], r, amber, True))
    p.append(tube("club_stem", [(0.2, y, -0.03), (0.16, y, -0.16), (0.24, y, -0.16)], r, amber, True))
    p.append(tube("diamond", [(0.6, y, 0.17), (0.72, y, 0), (0.6, y, -0.17), (0.48, y, 0)], r, rose, True))
    return "NeonSuits", p


@asset
def velvet_rope():
    p = []
    for sx in (-0.6, 0.6):
        p.append(mw.cyl("base", (sx, 0, 0.015), 0.15, 0.03, brass, verts=32, bevel=0.01))
        p.append(mw.cyl("base2", (sx, 0, 0.04), 0.06, 0.03, brass, verts=24, bevel=0.01))
        p.append(mw.cyl("pole", (sx, 0, 0.48), 0.02, 0.9, brass, verts=20))
        p.append(mw.cyl("collar", (sx, 0, 0.88), 0.032, 0.05, brass, verts=20, bevel=0.006))
        p.append(mw.sphere("knob", (sx, 0, 0.96), (0.075, 0.075, 0.075), brass))
        p.append(mw.cyl("hook", (sx * 0.94, 0, 0.87), 0.024, 0.05, brass, rot=(0, 90, 0), verts=16, bevel=0.005))
    p.append(tube("rope", [(x / 12 * 0.55, 0, 0.62 + 0.25 * (x / 12) ** 2) for x in range(-12, 13)], 0.022, velvet))
    return "VelvetRope", p


@asset
def drink_cart():
    p = []
    for z in (0.28, 0.78):
        p.append(B("shelf", (0, 0, z), (0.8, 0.42, 0.025), wood_dark, bevel=0.006))
        for sy in (-0.215, 0.215):
            p.append(mw.cyl("rail", (0, sy, z + 0.06), 0.008, 0.8, brass, rot=(0, 90, 0), verts=12))
    for sx in (-0.4, 0.4):
        for sy in (-0.215, 0.215):
            p.append(mw.cyl("leg", (sx, sy, 0.5), 0.011, 0.84, brass, verts=14))
            p.append(mw.sphere("cap", (sx, sy, 0.925), (0.034, 0.034, 0.034), brass, segs=12))
            p.append(mw.cyl("wheel", (sx, sy, 0.045), 0.045, 0.022, rubber, rot=(90, 0, 0), verts=20, bevel=0.004))
        p.append(mw.cyl("side", (sx, 0, 0.84), 0.008, 0.43, brass, rot=(90, 0, 0), verts=12))

    def bottle(x, y, z, m, h=0.2, r=0.036):
        p.append(mw.cyl("body", (x, y, z + h / 2), r, h, m, verts=20, bevel=0.01))
        p.append(mw.cyl("neck", (x, y, z + h + 0.045), r * 0.36, 0.09, m, verts=14))
        p.append(mw.cyl("cork", (x, y, z + h + 0.1), r * 0.42, 0.025, brass, verts=14))
        p.append(mw.cyl("label", (x, y, z + h * 0.45), r + 0.001, h * 0.4, old_white, verts=20))

    top = 0.793
    bottle(-0.3, 0.09, top, bottle_a)
    bottle(-0.2, 0.12, top, bottle_g, 0.23, 0.033)
    bottle(-0.1, 0.09, top, bottle_a, 0.17, 0.042)
    bottle(-0.28, 0.05, 0.293, bottle_g, 0.23, 0.033)
    bottle(-0.16, 0.05, 0.293, bottle_a)
    bottle(-0.04, 0.05, 0.293, bottle_g, 0.2)
    p.append(mw.cyl("bucket", (0.22, 0.06, top + 0.075), 0.085, 0.15, brass, verts=28, bevel=0.01))
    for k, (x, y) in enumerate(((0.2, 0.05), (0.26, 0.04), (0.22, 0.1))):
        p.append(B("ice", (x, y, top + 0.155), (0.045, 0.045, 0.045), crystal, bevel=0.006, rot=(20 * k, 30, 15 * k)))
    for x in (-0.22, -0.08, 0.06):
        p.append(mw.cyl("glass", (x, -0.1, top + 0.045), 0.03, 0.09, crystal, verts=20, bevel=0.004))
        p.append(mw.cyl("drink", (x, -0.1, top + 0.092), 0.025, 0.004, bottle_a, verts=20))
    return "DrinkCart", p


# ---------------- Cihazlar (#159): oyuncunun kullandığı şeyler ----------------
# Köken ve ölçüler greybox parçalarla aynı; Unity tarafı Editor/DeviceSetup.cs. Ön yüz -Y.
cream = M("Kit_DeviceCream", (0.90, 0.84, 0.70), rough=0.5)
cream_d = M("Kit_DeviceCreamDark", (0.74, 0.66, 0.52), rough=0.55)
dark = M("Kit_DeviceDark", (0.13, 0.13, 0.15), rough=0.45)
red_b = M("Kit_DeviceRed", (0.86, 0.16, 0.13), rough=0.25)
glow_g = mw.emit("Kit_EmitGreen", (0.35, 1.0, 0.45), 2.0)
money = M("Kit_Money", (0.55, 0.72, 0.50), rough=0.8)
chip_r = M("Kit_ChipRed", (0.78, 0.13, 0.13), rough=0.4)
chip_b = M("Kit_ChipBlue", (0.15, 0.30, 0.62), rough=0.4)
chip_g = M("Kit_ChipGreen", (0.12, 0.45, 0.25), rough=0.4)
wine = M("Kit_BottleGreen", (0.10, 0.24, 0.12), rough=0.08)
pastry = M("Kit_Pastry", (0.88, 0.60, 0.24), rough=0.55)


@asset
def dev_terminal():
    p = [B("foot", (0, 0.05, 0.03), (0.34, 0.28, 0.06), cream_d, bevel=0.02)]
    p.append(B("tilt", (0, 0.05, 0.07), (0.22, 0.2, 0.05), dark, bevel=0.015))
    p.append(B("tube", (0, 0.17, 0.28), (0.38, 0.22, 0.3), cream, bevel=0.06, segs=4))
    p.append(B("case", (0, 0.02, 0.285), (0.54, 0.2, 0.42), cream, bevel=0.035, segs=4))
    # Ekran çukuru: dört kenar ekranın önüne taşar
    for n, loc, size in (("bt", (0, -0.092, 0.452), (0.5, 0.05, 0.05)), ("bb", (0, -0.092, 0.108), (0.5, 0.05, 0.05)),
                         ("bl", (-0.228, -0.092, 0.28), (0.045, 0.05, 0.34)), ("br", (0.228, -0.092, 0.28), (0.045, 0.05, 0.34))):
        p.append(B(n, loc, size, cream_d, bevel=0.014))
    p.append(mw.cyl("knob", (0.19, -0.122, 0.106), 0.012, 0.016, dark, rot=(90, 0, 0), verts=16))
    p.append(mw.cyl("led", (0.155, -0.119, 0.106), 0.005, 0.008, glow_g, rot=(90, 0, 0), verts=10))
    for k in range(5):
        p.append(B("vent", (0, 0.07 + k * 0.022, 0.497), (0.3, 0.008, 0.006), cream_d, bevel=0.002))
    p.append(B("kb", (-0.03, -0.26, 0.018), (0.42, 0.15, 0.028), cream, bevel=0.01, rot=(4, 0, 0)))
    for r in range(4):
        for c in range(12):
            if r == 0 and 3 <= c <= 8:
                continue
            m = coral if (r, c) == (3, 11) else cream_d if c in (0, 11) else white
            p.append(B("key", (-0.216 + c * 0.0338, -0.306 + r * 0.031, 0.035 + r * 0.002), (0.027, 0.025, 0.014), m, bevel=0.004, segs=2))
    p.append(B("space", (-0.03, -0.306, 0.035), (0.19, 0.025, 0.014), white, bevel=0.004, segs=2))
    p.append(B("pad", (0.27, -0.25, 0.003), (0.17, 0.17, 0.005), sky, bevel=0.002))
    p.append(mw.sphere("mouse", (0.27, -0.25, 0.016), (0.052, 0.084, 0.036), cream))
    for k, (x, m) in enumerate(((-0.2, butter), (0.17, pink))):
        p.append(B("note", (x, -0.119, 0.475 - k * 0.02), (0.06, 0.003, 0.06), m, bevel=0.001, rot=(0, 5 - 12 * k, 0)))
    return "Dev_Terminal", p


@asset
def dev_register():
    p = [B("cab", (0, 0.01, 0.38), (0.76, 0.54, 0.68), wood_panel, bevel=0.015)]
    p.append(B("plinth", (0, 0.02, 0.03), (0.7, 0.5, 0.06), wood_dark, bevel=0.01))
    p.append(B("top", (0, 0, 0.735), (0.84, 0.62, 0.045), wood_dark, bevel=0.015))
    for x in (-0.185, 0.185):
        p.append(B("door", (x, -0.265, 0.39), (0.34, 0.02, 0.58), woodl, bevel=0.01))
        p.append(mw.sphere("pull", (x * 0.25, -0.285, 0.45), (0.028, 0.028, 0.028), brass))
    p.append(B("drawer", (0, -0.02, 0.81), (0.56, 0.46, 0.1), wood_dark, bevel=0.015))
    p.append(B("dface", (0, -0.255, 0.81), (0.5, 0.012, 0.07), brass, bevel=0.006))
    p.append(mw.sphere("dkey", (0, -0.268, 0.81), (0.032, 0.024, 0.032), dark))
    p.append(B("body", (0, 0.06, 0.94), (0.5, 0.3, 0.19), coral, bevel=0.05, segs=4))
    p.append(B("slope", (0, -0.1, 0.885), (0.48, 0.22, 0.05), coral, bevel=0.02, rot=(26, 0, 0)))
    for r in range(4):
        for c in range(6):
            y = -0.185 + r * 0.047
            m = chip_b if c == 5 else butter if c == 0 else white
            z = 0.878 + r * 0.023
            p.append(mw.cyl("stem", (-0.17 + c * 0.068, y, z + 0.006), 0.005, 0.03, chrome, verts=8))
            p.append(mw.cyl("key", (-0.17 + c * 0.068, y, z + 0.024), 0.019, 0.011, m, verts=18, bevel=0.003))
    p.append(B("neck", (0, 0.06, 1.07), (0.3, 0.12, 0.1), coral, bevel=0.03))
    p.append(B("hood", (0, 0.045, 1.2), (0.5, 0.12, 0.29), coral, bevel=0.05, segs=4))
    p.append(B("rim", (0, -0.013, 1.2), (0.45, 0.02, 0.24), brass, bevel=0.012))
    p.append(mw.cyl("arm", (0.29, 0.03, 0.99), 0.011, 0.2, chrome, rot=(-15, 0, 0), verts=12))
    p.append(mw.sphere("grip", (0.29, 0.004, 1.095), (0.048, 0.048, 0.048), dark))
    p.append(mw.cyl("axle", (0.265, 0.055, 0.9), 0.016, 0.06, chrome, rot=(0, 90, 0), verts=14))
    p.append(B("slip", (-0.31, -0.08, 0.763), (0.1, 0.16, 0.004), paper, bevel=0.001, rot=(0, 0, 14)))
    for k in range(3):
        p.append(B("cash", (0.33, -0.05 + k * 0.004, 0.765 + k * 0.012), (0.08, 0.16, 0.011), money, bevel=0.002, rot=(0, 0, -8 + 7 * k)))
    return "Dev_CashRegister", p


def push_button(name, cap, base, r, high):
    p = [B("base", (0, 0, 0.022), (r * 2.9, r * 2.9, 0.044), base, bevel=0.012)]
    p.append(mw.cyl("ring", (0, 0, 0.05), r * 1.18, 0.018, chrome, verts=36, bevel=0.005))
    p.append(mw.cyl("stem", (0, 0, 0.05 + high * 0.4), r * 0.92, high * 0.8, cap, verts=36, bevel=0.004))
    p.append(mw.sphere("cap", (0, 0, 0.05 + high * 0.8), (r * 1.84, r * 1.84, high * 0.7), cap, segs=32))
    for x in (-1, 1):
        for y in (-1, 1):
            p.append(mw.cyl("screw", (x * r * 1.2, y * r * 1.2, 0.045), r * 0.09, 0.006, chrome, verts=10))
    return name, p


@asset
def dev_route_button():
    # Kapağın rengi Unity'de düğmeye göre (makine / gazino / dışarı) değişir.
    return push_button("Dev_RouteButton", red_b, wood_dark, 0.055, 0.05)


@asset
def dev_day_button():
    n, p = push_button("Dev_DayButton", red_b, butter, 0.075, 0.07)
    for k in range(4):
        p.append(B("hz", (-0.075 + k * 0.05, -0.1095, 0.022), (0.02, 0.003, 0.034), dark, bevel=0.001, rot=(0, 28, 0)))
    return n, p


@asset
def dev_cabinet():
    # Gizli dolap: menteşe x=0, 1,58 m geniş, raflar önde (-Y) dolu
    w, h, x0 = 1.58, 2.3, 0.01
    cx = x0 + w / 2
    p = [B("back", (cx, 0.12, h / 2), (w, 0.05, h), wood_dark, bevel=0.005)]
    for x in (x0 + 0.03, x0 + w - 0.03):
        p.append(B("side", (x, -0.1, h / 2), (0.06, 0.44, h), wood_panel, bevel=0.012))
    p.append(B("top", (cx, -0.1, h - 0.03), (w, 0.46, 0.06), wood_panel, bevel=0.012))
    p.append(B("crown", (cx, -0.12, h + 0.02), (w + 0.06, 0.5, 0.05), wood_dark, bevel=0.015))
    p.append(B("plinth", (cx, -0.09, 0.06), (w - 0.1, 0.4, 0.12), wood_dark, bevel=0.01))
    levels = (0.13, 0.62, 1.1, 1.56, 1.98)
    for z in levels:
        p.append(B("shelf", (cx, -0.1, z), (w - 0.1, 0.42, 0.035), woodl, bevel=0.008))
    random.seed(5)
    colors = [coral, sky, butter, mint, pink, wood_dark, velvet, shade_green]
    # Klasörler / kitaplar
    for z, a, b in ((0.62, 0.12, 0.85), (1.56, 0.75, 1.42), (1.1, 0.1, 0.5)):
        x = a
        while x < b:
            t = random.uniform(0.03, 0.06)
            hh = random.uniform(0.24, 0.33)
            p.append(B("book", (x + t / 2, -0.16, z + 0.018 + hh / 2), (t * 0.94, 0.2, hh), random.choice(colors), bevel=0.005, rot=(0, random.uniform(-2, 2), 0)))
            x += t
    for x, z, sx, sz in ((0.36, 0.15, 0.42, 0.3), (1.05, 0.15, 0.5, 0.36), (1.18, 0.64, 0.42, 0.28), (0.4, 1.58, 0.44, 0.26)):
        p.append(B("box", (x, -0.13, z + sz / 2), (sx, 0.28, sz), card, bevel=0.008, rot=(0, 0, random.uniform(-4, 4))))
        p.append(B("tape", (x, -0.13, z + sz), (sx * 0.98, 0.05, 0.004), butter, bevel=0.001))
        p.append(B("lbl", (x, -0.277, z + sz * 0.55), (0.12, 0.004, 0.08), paper, bevel=0.001))
    for k in range(5):
        m = (mint, sky, white, coral, butter)[k]
        x = 0.68 + k * 0.155
        p.append(mw.cyl("det", (x, -0.15, 1.12 + 0.1), 0.045, 0.2, m, verts=20, bevel=0.012))
        p.append(mw.cyl("cap", (x, -0.15, 1.12 + 0.225), 0.022, 0.045, white, verts=14, bevel=0.005))
        p.append(B("tag", (x, -0.196, 1.12 + 0.09), (0.05, 0.004, 0.07), paper, bevel=0.001))
    for k in range(3):
        p.append(B("towel", (0.4, -0.13, 2.03 + k * 0.05), (0.42, 0.26, 0.048), (cloth_w, cloth_s, cloth_p)[k], bevel=0.02))
    p.append(mw.cyl("pot", (1.2, -0.14, 2.07), 0.075, 0.13, terracotta, verts=24, bevel=0.01))
    for k in range(9):
        a = k * 0.7
        p.append(mw.sphere("lf", (1.2 + 0.07 * math.cos(a), -0.14 + 0.05 * math.sin(a), 2.17 + 0.012 * (k % 3)), (0.1, 0.06, 0.07), leaf, segs=12))
    return "Dev_Cabinet", p


@asset
def dev_cctv():
    p = [B("top", (0, 0, 0.73), (1.24, 0.64, 0.04), wood_dark, bevel=0.012)]
    for x in (-0.42, 0.42):
        p.append(B("ped", (x, 0.02, 0.355), (0.34, 0.54, 0.71), wood_panel, bevel=0.01))
        for k in range(3):
            p.append(B("dr", (x, 0.02 - 0.28, 0.14 + k * 0.215), (0.3, 0.02, 0.19), woodl, bevel=0.01))
            p.append(B("hn", (x, 0.02 - 0.298, 0.14 + k * 0.215), (0.1, 0.014, 0.014), brass, bevel=0.005))
    p.append(B("mod", (0, 0.22, 0.45), (0.54, 0.02, 0.5), wood_panel, bevel=0.005))
    p.append(B("stand", (0, 0.05, 0.77), (0.34, 0.24, 0.05), dark, bevel=0.015))
    p.append(B("tube", (0, 0.13, 1.05), (0.5, 0.26, 0.36), dark, bevel=0.06, segs=4))
    p.append(B("case", (0, 0.03, 1.05), (0.76, 0.12, 0.51), dark, bevel=0.03, segs=4))
    for n, loc, size in (("t", (0, -0.045, 1.262), (0.72, 0.04, 0.05)), ("b", (0, -0.045, 0.838), (0.72, 0.04, 0.05)),
                         ("l", (-0.337, -0.045, 1.05), (0.05, 0.04, 0.44)), ("r", (0.337, -0.045, 1.05), (0.05, 0.04, 0.44))):
        p.append(B(n, loc, size, rubber, bevel=0.012))
    p.append(mw.cyl("led", (0.3, -0.068, 0.836), 0.006, 0.008, glow_g, rot=(90, 0, 0), verts=10))
    p.append(B("vcr", (-0.43, 0.08, 0.79), (0.3, 0.26, 0.08), dark, bevel=0.01))
    p.append(B("slot", (-0.46, -0.052, 0.8), (0.18, 0.006, 0.022), rubber, bevel=0.003))
    p.append(mw.cyl("led2", (-0.32, -0.053, 0.8), 0.005, 0.006, red_b, rot=(90, 0, 0), verts=10))
    p.append(B("panel", (0.06, -0.2, 0.765), (0.36, 0.16, 0.03), cream_d, bevel=0.01, rot=(5, 0, 0)))
    for k in range(4):
        p.append(mw.cyl("b", (-0.06 + k * 0.06, -0.2, 0.787), 0.016, 0.016, (coral, butter, mint, sky)[k], verts=16, bevel=0.003))
    p.append(mw.cyl("joy", (0.2, -0.2, 0.81), 0.007, 0.07, chrome, verts=10))
    p.append(mw.sphere("joyb", (0.2, -0.2, 0.85), (0.036, 0.036, 0.036), dark))
    p.append(mw.cyl("mug", (0.46, -0.14, 0.8), 0.04, 0.09, coral, verts=24, bevel=0.006))
    p.append(mw.torus("mugh", (0.505, -0.14, 0.8), 0.026, 0.007, coral, rot=(90, 0, 0)))
    p.append(mw.cyl("tea", (0.46, -0.14, 0.838), 0.034, 0.012, wood_dark, verts=24))
    return "Dev_CctvDesk", p


@asset
def dev_package():
    p = [B("box", (0, 0, 0), (0.6, 0.45, 0.4), card, bevel=0.008)]
    p.append(B("tape", (0, 0, 0.0015), (0.608, 0.06, 0.404), butter, bevel=0.002))
    p.append(B("seam", (0, 0, 0.2025), (0.6, 0.004, 0.002), wood_dark, bevel=0.0005))
    p.append(B("label", (0.15, -0.228, 0.03), (0.18, 0.004, 0.13), paper, bevel=0.001))
    for k in range(5):
        p.append(B("bar", (0.09 + k * 0.022, -0.231, 0.0), (0.004 + 0.004 * (k % 3), 0.002, 0.04), dark, bevel=0.0005))
    p.append(B("stamp", (-0.18, -0.228, 0.08), (0.09, 0.004, 0.09), coral, bevel=0.001, rot=(0, 8, 0)))
    return "Dev_Package", p


@asset
def dev_envelope():
    p = [B("env", (0, 0, 0), (0.3, 0.2, 0.022), card, bevel=0.006)]
    for k in range(4):
        p.append(B("bill", (0.012 * k - 0.02, 0.052 + 0.012 * k, 0.006 - 0.004 * k), (0.22, 0.16, 0.003), money, bevel=0.001, rot=(0, 0, -5 + 4 * k)))
    p.append(B("flap", (0, 0.03, 0.013), (0.28, 0.12, 0.003), card, bevel=0.001, rot=(3, 0, 0)))
    p.append(B("band", (0.03, 0, 0), (0.012, 0.206, 0.028), chip_r, bevel=0.004))
    return "Dev_Envelope", p


@asset
def dev_bottle():
    prof = [(0.0, 0.0), (0.034, 0.0), (0.038, 0.006), (0.038, 0.135), (0.034, 0.155), (0.018, 0.178), (0.0145, 0.19), (0.0145, 0.225), (0.0175, 0.227), (0.0175, 0.238), (0.0, 0.239)]
    import bmesh
    bm = bmesh.new()
    n = 28
    rings = []
    for r, z in prof:
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), z)) for k in range(n)])
    for a, b in zip(rings, rings[1:]):
        for k in range(n):
            bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("bottle")
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("bottle", me)
    bpy.context.collection.objects.link(o)
    me.materials.append(wine)
    for f in me.polygons:
        f.use_smooth = True
    p = [o, mw.cyl("label", (0, 0, 0.078), 0.0388, 0.07, paper, verts=28, bevel=0.001), mw.cyl("band", (0, 0, 0.104), 0.0391, 0.006, coral, verts=28, bevel=0.001),
         mw.cyl("foil", (0, 0, 0.215), 0.0162, 0.05, coral, verts=20, bevel=0.003)]
    return "Dev_Bottle", p


def chip(p, x, y, z, m, seed):
    p.append(mw.cyl("chip", (x, y, z), 0.02, 0.0085, m, verts=28, bevel=0.0015))
    for k in range(6):
        a = k * math.pi / 3 + seed
        p.append(B("edge", (x + 0.0185 * math.cos(a), y + 0.0185 * math.sin(a), z), (0.0042, 0.007, 0.0089), white, bevel=0.0006, rot=(0, 0, math.degrees(a)), segs=1))


@asset
def dev_chips():
    p = []
    random.seed(2)
    for i, (x, y, n, m) in enumerate(((0, 0, 6, chip_r), (0.045, 0.012, 4, chip_b), (0.018, -0.042, 3, chip_g))):
        for k in range(n):
            chip(p, x + random.uniform(-0.0015, 0.0015), y + random.uniform(-0.0015, 0.0015), 0.0045 + k * 0.0088, m, random.uniform(0, 1))
    return "Dev_Chips", p


@asset
def dev_deck():
    p = [B("deck", (0, 0, 0.009), (0.062, 0.088, 0.018), paper, bevel=0.002)]
    p.append(B("back", (0, 0, 0.0186), (0.056, 0.082, 0.0012), chip_r, bevel=0.0005))
    p.append(B("dia", (0, 0, 0.0195), (0.022, 0.022, 0.0008), white, bevel=0.0003, rot=(0, 0, 45)))
    p.append(B("loose", (0.03, -0.045, 0.001), (0.062, 0.088, 0.0012), paper, bevel=0.0004, rot=(0, 0, 24)))
    p.append(B("pip", (0.03, -0.045, 0.002), (0.018, 0.018, 0.0008), chip_r, bevel=0.0003, rot=(0, 0, 69)))
    return "Dev_CardDeck", p


@asset
def dev_plate():
    # Obur misafirin tabağı: börekler, peçete, çay
    p = [mw.cyl("plate", (0, 0, 0.007), 0.115, 0.014, white, verts=40, bevel=0.005), mw.torus("rim", (0, 0, 0.014), 0.106, 0.007, sky)]
    random.seed(8)
    for k in range(7):
        a = k * 0.95
        r = 0.055 if k < 6 else 0
        p.append(B("borek", (r * math.cos(a), r * math.sin(a), 0.032 + (0.03 if k == 6 else 0)), (0.075, 0.042, 0.03), pastry, bevel=0.012, rot=(0, 0, math.degrees(a) + 90), segs=4))
    p.append(B("nap", (-0.17, -0.02, 0.004), (0.09, 0.12, 0.006), cloth_w, bevel=0.002, rot=(0, 0, 8)))
    p.append(mw.cyl("saucer", (0.17, 0.03, 0.005), 0.045, 0.008, white, verts=28, bevel=0.003))
    p.append(mw.cyl("tea", (0.17, 0.03, 0.045), 0.023, 0.072, coral, verts=24, bevel=0.006))
    p.append(mw.cyl("teatop", (0.17, 0.03, 0.082), 0.02, 0.004, wood_dark, verts=24))
    return "Dev_Plate", p


@asset
def dev_card():
    # Tek kart: üst yüz desenli arka, alt yüz sayı tarafı (kart açılınca 180 döner)
    p = [B("card", (0, 0, 0), (0.09, 0.128, 0.0024), paper, bevel=0.0008)]
    p.append(B("back", (0, 0, 0.0014), (0.08, 0.118, 0.0008), chip_b, bevel=0.0003))
    p.append(B("dia", (0, 0, 0.0019), (0.034, 0.034, 0.0006), white, bevel=0.0002, rot=(0, 0, 45)))
    for x, y, s in ((0, 0, 0.028), (-0.03, 0.045, 0.011), (0.03, -0.045, 0.011)):
        p.append(B("pip", (x, y, -0.0014), (s, s, 0.0008), chip_r, bevel=0.0002, rot=(0, 0, 45)))
    return "Dev_Card", p


@asset
def dev_money():
    # Sepetteki para: bantlı desteler
    p = []
    random.seed(11)
    for x, y, z, a in ((-0.12, -0.06, 0.02, 8), (0.05, -0.07, 0.02, -12), (0.13, 0.06, 0.02, 80), (-0.06, 0.07, 0.02, -4), (0.0, 0.0, 0.06, 25), (-0.11, 0.03, 0.06, 95), (0.1, -0.01, 0.06, -20)):
        p.append(B("wad", (x, y, z), (0.16, 0.075, 0.036), money, bevel=0.004, rot=(0, 0, a)))
        p.append(B("band", (x, y, z), (0.022, 0.078, 0.039), paper, bevel=0.002, rot=(0, 0, a)))
    return "Dev_Money", p


@asset
def dev_basket():
    # İçinden para çıkan sepetin boş hali (LaundryBasket_Butter ile aynı gövde)
    return "Dev_Basket", [R.basket("b", (0, 0, 0), (0.52, 0.38, 0.30), butter)]


@asset
def dev_bat():
    # Beyzbol sopası, boyu Y ekseninde 0,8 m, köken ortada
    import bmesh
    prof = [(0.0, -0.4), (0.024, -0.398), (0.026, -0.385), (0.016, -0.37), (0.0145, -0.2), (0.02, -0.02), (0.031, 0.18), (0.034, 0.33), (0.03, 0.385), (0.018, 0.399), (0.0, 0.4)]
    bm = bmesh.new()
    n = 24
    rings = [[bm.verts.new((r * math.cos(2 * math.pi * k / n), y, r * math.sin(2 * math.pi * k / n))) for k in range(n)] for r, y in prof]
    for a, b in zip(rings, rings[1:]):
        for k in range(n):
            bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("bat")
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("bat", me)
    bpy.context.collection.objects.link(o)
    me.materials.append(woodl)
    for f in me.polygons:
        f.use_smooth = True
    p = [o]
    for k in range(9):
        p.append(mw.torus("grip", (0, -0.35 + k * 0.018, 0), 0.0155, 0.004, dark if k % 2 else coral, rot=(90, 0, 0)))
    p.append(mw.cyl("stripe", (0, 0.2, 0), 0.0325, 0.02, coral, rot=(90, 0, 0), verts=24, bevel=0.002))
    return "Dev_Bat", p


@asset
def dev_crate():
    # 1 m tahta kasa, köken ortada
    p = [B("in", (0, 0, 0), (0.93, 0.93, 0.93), wood_dark, bevel=0.005)]
    for k in range(5):
        z = -0.37 + k * 0.185
        for y in (-0.475, 0.475):
            p.append(B("sl", (0, y, z), (0.94, 0.03, 0.165), woodl, bevel=0.008))
        for x in (-0.475, 0.475):
            p.append(B("sl", (x, 0, z), (0.03, 0.94, 0.165), woodl, bevel=0.008))
        p.append(B("tp", (0, z, 0.475), (0.94, 0.165, 0.03), woodl, bevel=0.008))
    for x in (-0.45, 0.45):
        for y in (-0.45, 0.45):
            p.append(B("post", (x, y, 0), (0.1, 0.1, 1.0), wood_panel, bevel=0.01))
    return "Dev_Crate", p


@asset
def dev_carton():
    # 0,5 m karton koli, köken ortada
    p = [B("box", (0, 0, 0), (0.5, 0.5, 0.5), card, bevel=0.008), B("tape", (0, 0, 0.001), (0.506, 0.06, 0.503), butter, bevel=0.002)]
    p.append(B("label", (0.1, -0.253, 0.08), (0.17, 0.004, 0.12), paper, bevel=0.001))
    p.append(B("arrow", (-0.14, -0.253, -0.1), (0.02, 0.004, 0.12), coral, bevel=0.001))
    p.append(B("arrowh", (-0.14, -0.253, -0.04), (0.05, 0.004, 0.05), coral, bevel=0.001, rot=(0, 45, 0)))
    return "Dev_Carton", p


# ---------------- Sokak ve ön cephe (#159) ----------------
# Unity tarafı Editor/StreetSetup.cs. Bina: köken cephenin yerdeki ortası, cephe y=0 ve -Y'ye bakar, gövde +Y'ye uzanır.
ext_conc = M("Kit_ExtConcrete", (0.62, 0.60, 0.57), rough=0.9)
ext_curb = M("Kit_ExtCurb", (0.78, 0.76, 0.72), rough=0.85)
ext_asph = M("Kit_ExtAsphalt", (0.21, 0.21, 0.23), rough=0.95)
ext_line = M("Kit_ExtLine", (0.90, 0.88, 0.80), rough=0.8)
ext_win = M("Kit_ExtWindow", (0.16, 0.24, 0.32), rough=0.08)
ext_lit = mw.emit("Kit_EmitWindow", (1.0, 0.78, 0.45), 1.1)
ext_tile = M("Kit_ExtRoof", (0.68, 0.32, 0.22), rough=0.8)
ext_green = M("Kit_ExtMetalGreen", (0.13, 0.30, 0.24), rough=0.45)
ext_walls = {
    "Peach": M("Kit_ExtPeach", (0.93, 0.70, 0.52), rough=0.9),
    "Mint": M("Kit_ExtMint", (0.62, 0.78, 0.68), rough=0.9),
    "Cream": M("Kit_ExtCream", (0.93, 0.86, 0.70), rough=0.9),
    "Rose": M("Kit_ExtRose", (0.82, 0.55, 0.52), rough=0.9),
    "Blue": M("Kit_ExtBlue", (0.58, 0.70, 0.82), rough=0.9),
}
sign_neon = mw.emit("Kit_EmitSign", (0.35, 0.95, 1.0), 3.0)


def awning(p, x, z, w, a, b, d=1.0):
    n = max(4, int(w / 0.3))
    for k in range(n):
        p.append(B("aw", (x - w / 2 + (k + 0.5) * w / n, -d / 2, z), (w / n, d * 1.08, 0.03), a if k % 2 else b, bevel=0.004, rot=(24, 0, 0), segs=1))
        p.append(B("awf", (x - w / 2 + (k + 0.5) * w / n, -d, z - 0.3), (w / n * 0.96, 0.02, 0.18), a if k % 2 else b, bevel=0.006, segs=1))


def building(name, w, floors, wall, trim, seed, roof, shop):
    rnd = random.Random(seed)
    d, g, f = 6.0, 3.3, 2.9
    h = g + floors * f
    p = [B("body", (0, d / 2, h / 2), (w, d, h), wall, bevel=0.03, segs=1)]
    p.append(B("base", (0, -0.03, 0.2), (w + 0.04, 0.1, 0.4), ext_conc, bevel=0.01, segs=1))
    p.append(B("cord", (0, -0.07, g), (w + 0.12, 0.22, 0.16), trim, bevel=0.02, segs=1))
    # Dükkan: vitrin, kapı, tabela, tente
    dx = w * 0.32
    sw = w - 2.6
    sx = -w / 2 + 0.45 + sw / 2
    p.append(B("sf", (sx, -0.02, 1.45), (sw + 0.16, 0.12, 2.06), trim, bevel=0.015, segs=1))
    p.append(B("sg", (sx, -0.07, 1.45), (sw, 0.06, 1.9), ext_lit if shop[2] else ext_win, bevel=0.004, segs=1))
    for k in range(1, 3):
        p.append(B("sm", (sx - sw / 2 + k * sw / 3, -0.1, 1.45), (0.06, 0.05, 1.9), trim, bevel=0.006, segs=1))
    ddx = w / 2 - 1.05
    p.append(B("df", (ddx, -0.03, 1.15), (1.16, 0.14, 2.3), trim, bevel=0.015, segs=1))
    p.append(B("dd", (ddx, -0.08, 1.12), (0.96, 0.08, 2.18), wood_dark, bevel=0.01, segs=1))
    p.append(B("dw", (ddx, -0.13, 1.5), (0.6, 0.02, 1.0), ext_win, bevel=0.004, segs=1))
    p.append(mw.sphere("dk", (ddx - 0.36, -0.16, 1.05), (0.06, 0.06, 0.06), brass, segs=10))
    p.append(B("sign", (sx, -0.12, 2.86), (sw + 0.1, 0.14, 0.5), shop[0], bevel=0.03, segs=2))
    n = 5
    for k in range(n):
        p.append(mw.cyl("dot", (sx - sw * 0.36 + k * sw * 0.18, -0.2, 2.86), 0.12, 0.05, shop[1], rot=(90, 0, 0), verts=16, bevel=0.01))
    awning(p, sx, 2.42, sw + 0.3, shop[1], cloth_w)
    # Katlar
    cols = max(2, int(w / 2.1))
    for fl in range(floors):
        z = g + fl * f + 1.45
        for c in range(cols):
            x = -w / 2 + (c + 0.5) * w / cols
            balcony = (c + fl + seed) % 3 == 0
            wh = 1.9 if balcony else 1.35
            zz = z - 0.27 if balcony else z
            p.append(B("wf", (x, -0.02, zz), (1.16, 0.1, wh + 0.16), white, bevel=0.012, segs=1))
            p.append(B("wg", (x, -0.05, zz), (1.0, 0.08, wh), ext_lit if rnd.random() < 0.3 else ext_win, bevel=0.004, segs=1))
            p.append(B("wm", (x, -0.1, zz), (0.05, 0.03, wh), white, bevel=0.004, segs=1))
            if balcony:
                p.append(B("bs", (x, -0.45, z - 1.27), (1.6, 0.9, 0.12), ext_conc, bevel=0.015, segs=1))
                for k in range(9):
                    p.append(B("br", (x - 0.74 + k * 0.185, -0.86, z - 0.78), (0.025, 0.025, 0.88), ext_green, bevel=0.004, segs=1))
                p.append(B("bt", (x, -0.86, z - 0.33), (1.58, 0.05, 0.05), ext_green, bevel=0.008, segs=1))
                for sd in (-0.77, 0.77):
                    p.append(B("bt2", (x + sd, -0.45, z - 0.33), (0.04, 0.84, 0.04), ext_green, bevel=0.006, segs=1))
                for k in range(3):
                    m = rnd.choice([cloth_w, coral, sky, butter, pink, mint])
                    p.append(B("wash", (x - 0.45 + k * 0.45, -0.92, z - 0.62), (0.34, 0.02, 0.5), m, bevel=0.006, segs=1))
            else:
                p.append(B("ws", (x, -0.12, z - 0.78), (1.3, 0.24, 0.07), trim, bevel=0.012, segs=1))
                if rnd.random() < 0.45:
                    p.append(B("ac", (x + 0.1, -0.24, z - 1.12), (0.72, 0.32, 0.5), white, bevel=0.03, segs=2))
                    p.append(mw.cyl("acf", (x - 0.02, -0.41, z - 1.12), 0.19, 0.02, ext_conc, rot=(90, 0, 0), verts=18, bevel=0.004))
                elif rnd.random() < 0.6:
                    p.append(B("pot", (x, -0.16, z - 0.65), (0.8, 0.18, 0.16), terracotta, bevel=0.02, segs=1))
                    for k in range(6):
                        p.append(mw.sphere("fl", (x - 0.33 + k * 0.13, -0.17, z - 0.53), (0.17, 0.17, 0.17), leaf if k % 2 else pink, segs=8))
    # Çatı
    if roof == "tile":
        for sd, ry in ((-1, 0), (1, 0)):
            p.append(B("rt", (0, d / 2 + sd * d * 0.27, h + 0.75), (w + 0.6, d * 0.66, 0.12), ext_tile, bevel=0.02, rot=(-22 * sd, 0, 0), segs=1))
        p.append(B("gb", (0, d / 2, h + 0.3), (w - 0.1, d * 0.8, 0.7), wall, bevel=0.01, segs=1))
        p.append(B("ch", (w * 0.3, d * 0.4, h + 1.5), (0.5, 0.5, 1.2), ext_tile, bevel=0.02, segs=1))
    else:
        p.append(B("pr", (0, 0.06, h + 0.3), (w + 0.1, 0.2, 0.7), trim, bevel=0.02, segs=1))
        p.append(mw.cyl("tank", (-w * 0.25, 1.6, h + 0.95), 0.5, 1.2, sky, verts=24, bevel=0.05))
        p.append(B("tk", (-w * 0.25, 1.6, h + 0.2), (0.9, 0.9, 0.4), ext_conc, bevel=0.01, segs=1))
        p.append(mw.sphere("dish", (w * 0.22, 0.9, h + 0.95), (0.9, 0.25, 0.9), white, segs=20))
        p.append(mw.cyl("dp", (w * 0.22, 1.0, h + 0.4), 0.03, 1.0, chrome, verts=10))
    return name, p


@asset
def ext_building_a():
    return building("Ext_BuildingA", 7.0, 3, ext_walls["Peach"], ext_curb, 1, "flat", (ext_green, butter, True))


@asset
def ext_building_b():
    return building("Ext_BuildingB", 6.0, 2, ext_walls["Mint"], white, 2, "tile", (velvet, coral, True))


@asset
def ext_building_c():
    return building("Ext_BuildingC", 8.0, 4, ext_walls["Cream"], ext_curb, 3, "flat", (sky, white, False))


@asset
def ext_building_d():
    return building("Ext_BuildingD", 6.5, 3, ext_walls["Rose"], white, 4, "tile", (wood_dark, mint, True))


@asset
def ext_building_e():
    return building("Ext_BuildingE", 7.5, 2, ext_walls["Blue"], ext_curb, 5, "flat", (coral, butter, False))


@asset
def ext_ground():
    # Dükkanın kapısı y=0'da; -Y sokağa. İç kaldırım zemini oyunun Street kutusunun 1 cm üstünde.
    p = [B("road", (0, -6.2, 0.004), (60, 7.6, 0.008), ext_asph, bevel=0.0005, segs=1)]
    p.append(B("walk2", (0, -11.6, 0.06), (60, 3.2, 0.14), ext_conc, bevel=0.01, segs=1))
    p.append(B("curb2", (0, -9.95, 0.07), (60, 0.2, 0.18), ext_curb, bevel=0.02, segs=1))
    p.append(B("walk1", (0, -1.1, 0.006), (60, 2.2, 0.012), ext_conc, bevel=0.0005, segs=1))
    p.append(B("curb1", (0, -2.3, 0.01), (60, 0.2, 0.03), ext_curb, bevel=0.008, segs=1))
    for k in range(50):
        p.append(B("jt", (-29.4 + k * 1.2, -1.1, 0.0125), (0.02, 2.2, 0.002), ext_asph, bevel=0.0003, segs=1))
        p.append(B("jt2", (-29.4 + k * 1.2, -11.6, 0.1305), (0.02, 3.2, 0.003), ext_asph, bevel=0.0003, segs=1))
    for k in range(20):
        p.append(B("ln", (-28.5 + k * 3, -6.2, 0.009), (1.5, 0.14, 0.004), ext_line, bevel=0.0005, segs=1))
    for k in range(7):
        p.append(B("zb", (0, -3.0 - k * 1.05, 0.0105), (2.6, 0.55, 0.004), ext_line, bevel=0.0005, segs=1))
    p.append(mw.cyl("mh", (3.4, -5.0, 0.01), 0.36, 0.008, ext_conc, verts=28, bevel=0.002))
    return "Ext_Ground", p


def car(name, body, taxi):
    p = [B("low", (0, 0, 0.5), (3.9, 1.66, 0.5), body, bevel=0.14, segs=4)]
    p.append(B("cab", (-0.12, 0, 0.98), (2.15, 1.46, 0.6), body, bevel=0.2, segs=4))
    for y in (-0.725, 0.725):
        for x, w in ((-0.62, 0.86), (0.36, 0.86)):
            p.append(B("gl", (x, y, 1.0), (w, 0.03, 0.36), ext_win, bevel=0.012, segs=2))
        for x in (-0.12, 0.8):
            p.append(B("hd", (x - 0.35, y * 1.155, 0.66), (0.16, 0.03, 0.03), chrome, bevel=0.008, segs=1))
    for x, ry in ((0.93, 14), (-1.17, -14)):
        p.append(B("ws", (x, 0, 1.0), (0.05, 1.22, 0.4), ext_win, bevel=0.01, rot=(0, -ry, 0), segs=2))
    for x in (-1.2, 1.22):
        for y in (-0.76, 0.76):
            p.append(mw.cyl("wh", (x, y, 0.33), 0.33, 0.2, rubber, rot=(90, 0, 0), verts=28, bevel=0.03))
            p.append(mw.cyl("hub", (x, y * 1.12, 0.33), 0.17, 0.06, chrome, rot=(90, 0, 0), verts=20, bevel=0.012))
    for y in (-0.56, 0.56):
        p.append(mw.cyl("hl", (1.94, y, 0.56), 0.12, 0.05, ext_line, rot=(0, 90, 0), verts=18, bevel=0.01))
        p.append(B("tl", (-1.95, y, 0.58), (0.04, 0.26, 0.12), red_b, bevel=0.01, segs=1))
    for x in (-1.96, 1.96):
        p.append(B("bp", (x, 0, 0.36), (0.12, 1.6, 0.14), chrome, bevel=0.04, segs=2))
    if taxi:
        p.append(B("tx", (-0.1, 0, 1.36), (0.22, 0.5, 0.15), ext_lit, bevel=0.03, segs=2))
        for y in (-0.835, 0.835):
            for k in range(12):
                p.append(B("ck", (-1.0 + k * 0.17, y, 0.62 + 0.04 * (k % 2)), (0.085, 0.012, 0.04), dark, bevel=0.002, segs=1))
    return name, p


@asset
def ext_car_taxi():
    return car("Ext_CarTaxi", butter, True)


@asset
def ext_car_blue():
    return car("Ext_CarBlue", ext_walls["Blue"], False)


@asset
def ext_lamp():
    p = [mw.cyl("b", (0, 0, 0.15), 0.13, 0.3, ext_green, verts=16, bevel=0.03), mw.cyl("p", (0, 0, 2.0), 0.05, 3.9, ext_green, verts=14, bevel=0.005)]
    p.append(B("arm", (0, -0.35, 3.85), (0.06, 0.8, 0.06), ext_green, bevel=0.015, segs=2))
    p.append(mw.cone("sh", (0, -0.7, 3.74), 0.27, 0.26, ext_green, verts=24))
    p.append(mw.sphere("bulb", (0, -0.7, 3.62), (0.22, 0.22, 0.22), ext_lit, segs=16))
    return "Ext_StreetLamp", p


@asset
def ext_tree():
    rnd = random.Random(4)
    p = [mw.cyl("tr", (0, 0, 1.0), 0.1, 2.0, wood_dark, verts=12, bevel=0.02)]
    p.append(B("gr", (0, 0, 0.02), (1.0, 1.0, 0.04), ext_green, bevel=0.01, segs=1))
    for k in range(15):
        a, r = k * 2.4, 0.18 + 0.16 * (k % 4)
        s = rnd.uniform(0.75, 1.15)
        p.append(mw.sphere("lf", (r * math.cos(a), r * math.sin(a), 2.2 + 0.11 * k * 0.9), (s, s, s * 0.85), leaf, segs=14))
    return "Ext_Tree", p


@asset
def ext_door():
    # Köken: kapı boşluğunun yerdeki ortası, duvarın dış yüzü y=0 (duvar +Y'ye 0,2). Boşluk 1,4 x 2,3; kanat dışa açık durur.
    p = []
    for x in (-0.67, 0.67):
        p.append(B("jb", (x, 0.1, 1.15), (0.09, 0.28, 2.3), ext_green, bevel=0.012, segs=2))
    p.append(B("hd", (0, 0.1, 2.27), (1.43, 0.28, 0.09), ext_green, bevel=0.012, segs=2))
    p.append(B("th", (0, 0.1, 0.008), (1.3, 0.28, 0.016), chrome, bevel=0.004, segs=1))
    # Kanat: menteşe solda, 100 derece dışa açık
    hx, hy, w = -0.64, -0.05, 1.2
    a = math.radians(-100)
    def leaf_part(n, u, z, su, sz, t, m, bev=0.01):
        x, y = hx + u * math.cos(a), hy + u * math.sin(a)
        p.append(B(n, (x, y, z), (su, t, sz), m, bevel=bev, rot=(0, 0, -100), segs=2))
    leaf_part("st", 0.05, 1.13, 0.1, 2.18, 0.045, ext_green)
    leaf_part("st", w - 0.05, 1.13, 0.1, 2.18, 0.045, ext_green)
    leaf_part("rl", w / 2, 2.17, w, 0.1, 0.045, ext_green)
    leaf_part("rl", w / 2, 0.17, w, 0.26, 0.045, ext_green)
    leaf_part("rl", w / 2, 1.0, w, 0.07, 0.045, ext_green)
    leaf_part("gl", w / 2, 1.6, w - 0.2, 1.1, 0.012, glass, 0.002)
    leaf_part("gl", w / 2, 0.63, w - 0.2, 0.7, 0.012, glass, 0.002)
    leaf_part("bar", w * 0.72, 1.12, 0.5, 0.035, 0.12, brass, 0.012)
    return "Ext_Door", p


@asset
def ext_window():
    # Vitrin çerçevesi: köken boşluğun yerdeki ortası, dış yüz y=0; boşluk 2 x 1,5, alt kenar 0,5
    p = []
    for x in (-0.97, 0.97):
        p.append(B("fv", (x, 0.1, 1.25), (0.08, 0.26, 1.5), ext_green, bevel=0.012, segs=2))
    for z in (0.53, 1.97):
        p.append(B("fh", (0, 0.1, z), (2.0, 0.26, 0.08), ext_green, bevel=0.012, segs=2))
    p.append(B("sill", (0, -0.04, 0.47), (2.16, 0.2, 0.05), ext_curb, bevel=0.012, segs=1))
    p.append(B("tr", (0, 0.03, 1.66), (1.9, 0.045, 0.045), ext_green, bevel=0.008, segs=1))
    return "Ext_WindowFrame", p


@asset
def ext_sign():
    # Dükkan tabelası (marka adı, çevrilmez): köken tabelanın arkasının ortası, duvara yaslı
    p = [B("bd", (0, -0.07, 0), (5.2, 0.14, 0.92), ext_green, bevel=0.05, segs=3), B("in", (0, -0.145, 0), (5.02, 0.02, 0.76), velvet, bevel=0.03, segs=2)]
    bpy.ops.object.text_add(location=(0.42, -0.165, -0.19), rotation=(math.radians(90), 0, 0))
    t = bpy.context.active_object
    t.data.body = "MR WASHEE WASHEE"
    t.data.size = 0.5
    t.data.align_x = "CENTER"
    t.data.extrude = 0.02
    t.data.bevel_depth = 0.006
    bpy.ops.object.convert(target="MESH")
    t = bpy.context.active_object
    t.scale.x = min(1.0, 3.95 / t.dimensions.x)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    t.data.materials.clear()
    t.data.materials.append(ext_lit)
    p.append(t)
    p.append(mw.torus("dr", (-2.08, -0.17, 0), 0.27, 0.035, sign_neon, rot=(90, 0, 0)))
    p.append(mw.cyl("gl", (-2.08, -0.16, 0), 0.24, 0.02, ext_win, rot=(90, 0, 0), verts=32, bevel=0.004))
    for x, z, r in ((-2.16, -0.06, 0.07), (-2.02, -0.09, 0.05), (-2.06, 0.05, 0.045)):
        p.append(mw.torus("bb", (x, -0.18, z), r, 0.012, sign_neon, rot=(90, 0, 0)))
    for k in range(27):
        for z in (-0.41, 0.41):
            p.append(mw.sphere("lb", (-2.47 + k * 0.19, -0.165, z), (0.05, 0.05, 0.05), ext_lit, segs=8))
    return "Ext_ShopSign", p


@asset
def ext_facade():
    # Dükkanın üst katları (oyuncu dışarı çıkınca görür): genişlik 12,4, köken zeminde cephe y=0, 3,2 m'den başlar
    p = [B("up", (0, 2.0, 5.6), (12.4, 4.0, 4.6), ext_walls["Cream"], bevel=0.03, segs=1)]
    p.append(B("cd", (0, -0.02, 3.3), (12.6, 0.3, 0.36), ext_curb, bevel=0.02, segs=1))
    p.append(B("pr", (0, 0.0, 8.0), (12.7, 0.3, 0.36), ext_curb, bevel=0.03, segs=1))
    for k in range(5):
        x = -4.8 + k * 2.4
        p.append(B("wf", (x, -0.02, 6.0), (1.26, 0.12, 1.66), white, bevel=0.012, segs=1))
        p.append(B("wg", (x, -0.05, 6.0), (1.1, 0.1, 1.5), ext_lit if k in (1, 3) else ext_win, bevel=0.004, segs=1))
        p.append(B("wm", (x, -0.11, 6.0), (0.05, 0.03, 1.5), white, bevel=0.004, segs=1))
        p.append(B("ws", (x, -0.12, 5.12), (1.4, 0.26, 0.08), ext_curb, bevel=0.012, segs=1))
        for sd in (-0.86, 0.86):
            p.append(B("shut", (x + sd, -0.05, 6.0), (0.42, 0.06, 1.6), ext_green, bevel=0.012, segs=1))
    return "Ext_ShopFacade", p


# ---------------- Alarm (#164): gazinoyu çamaşır odası gibi gösteren örtüler ----------------
alarm_red = mw.emit("Kit_EmitAlarm", (1.0, 0.05, 0.03), 3.0)
duck_y = M("Kit_DuckYellow", (1.0, 0.80, 0.10), rough=0.28)
duck_o = M("Kit_DuckOrange", (0.98, 0.46, 0.10), rough=0.35)


def outline(name, pts, y, depth, m, bevel=0.006):
    """Ön yüzü -Y'ye bakan, verilen (x, z) hattından kesilmiş kumaş/karton parça."""
    n = len(pts)
    vs = [(x, y - depth / 2, z) for x, z in pts] + [(x, y + depth / 2, z) for x, z in pts]
    fs = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    fs += [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(vs, [], fs)
    me.validate()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    return mw._finish(o, m, bevel, 2)


def heart(x, y, z, r, m):
    pts = []
    for k in range(18):
        t = 2 * math.pi * k / 18
        pts.append((x + r * math.sin(t) ** 3, z + r * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 16))
    return outline("heart", pts, y, 0.006, m, bevel=0.001)


def folded(x, y, z, w, d, mats, seed):
    """Katlanmış havlu yığını; her kat biraz kayık."""
    random.seed(seed)
    out = []
    for k, m in enumerate(mats):
        h = random.uniform(0.045, 0.06)
        out.append(B("fold", (x + random.uniform(-0.015, 0.015), y + random.uniform(-0.012, 0.012), z + h / 2), (w, d, h), m, bevel=0.02, rot=(0, 0, random.uniform(-6, 6))))
        z += h * 0.96
    return out


@asset
def alarm_duck():
    # Gizli zil: tezgahın altına vidalanmış plastik ördek. Basınca ezilir. Köken tabanı.
    p = [mw.cyl("plate", (0, 0, 0.008), 0.085, 0.016, brass, verts=32, bevel=0.004)]
    p.append(mw.sphere("body", (0, 0.01, 0.065), (0.135, 0.17, 0.105), duck_y, segs=28))
    p.append(mw.sphere("head", (0, -0.045, 0.142), (0.088, 0.09, 0.086), duck_y, segs=24))
    p.append(mw.cone("tail", (0, 0.1, 0.088), 0.034, 0.07, duck_y, rot=(-52, 0, 0), verts=14))
    p.append(mw.sphere("beak", (0, -0.098, 0.134), (0.052, 0.05, 0.018), duck_o, segs=16))
    p.append(mw.sphere("beak2", (0, -0.092, 0.124), (0.04, 0.036, 0.014), duck_o, segs=16))
    for s_ in (-1, 1):
        p.append(mw.sphere("wing", (s_ * 0.058, 0.03, 0.062), (0.034, 0.10, 0.056), duck_y, segs=16))
        p.append(mw.sphere("eye", (s_ * 0.027, -0.078, 0.158), (0.02, 0.014, 0.024), white, segs=12))
        p.append(mw.sphere("pupil", (s_ * 0.026, -0.085, 0.157 + 0.003 * s_), (0.011, 0.008, 0.013), rubber, segs=10))
        p.append(mw.cyl("screw", (s_ * 0.07, 0, 0.018), 0.007, 0.005, chrome, verts=10))
    p.append(mw.cyl("wire", (0, 0.13, 0.008), 0.004, 0.12, rubber, rot=(90, 0, 0), verts=8))
    return "Alarm_Duck", p


@asset
def alarm_table_cover():
    # Masanın üstüne düşen çizgili çarşaf; altındaki çip yığınları belli olur. Köken masanın zemin merkezi.
    top = B("t", (0, 0, 0.785), (1.66, 1.01, 0.07), white, bevel=0.02)
    lumps = [top]
    for x, y, h in ((-0.42, 0.18, 0.09), (0.36, -0.16, 0.11), (0.05, 0.22, 0.06)):
        lumps.append(mw.cyl("chips", (x, y, 0.82 + h / 2), 0.045, h, white, verts=16))
    fl = floor_plane("bf", (4, 4))
    c = R.cloth("cover", (0, 0, 0.96), (2.42, 1.76), cloth_s, lumps + [fl], frames=60, height=0.02, res=36, stiffness=5, bend=0.12, jitter=0.01, seed=164)
    R.remove_colliders()
    drop(lumps + [fl])
    p = [c]
    p += folded(-0.12, -0.12, 0.835, 0.34, 0.26, (cloth_p, cloth_w, cloth_y, cloth_p), 3)
    p += folded(0.33, 0.13, 0.85, 0.28, 0.22, (cloth_w, cloth_y), 9)
    # Tek kalmış çorap: her çamaşırhanenin sırrı
    p.append(outline("sock", [(-0.05, 0.12), (0.03, 0.12), (0.03, 0.0), (0.12, -0.05), (0.12, -0.10), (0.0, -0.10), (-0.05, -0.04)], -0.545, 0.022, bohca, bevel=0.009))
    p[-1].location.z += 0.74
    return "Alarm_TableCover", p


@asset
def alarm_bar_sheet():
    # Bar rafının önüne inen çamaşır ipi: iki çarşaf ve kalpli don. Köken ipin ortası; aşağı sarkar.
    pin = M("Kit_PinWood", (0.90, 0.72, 0.48), rough=0.6)
    p = [mw.cyl("line", (0, 0, 0), 0.006, 3.0, white, rot=(0, 90, 0), verts=8)]
    for k, (x, w, h, m) in enumerate(((-0.74, 1.46, 1.42, cloth_s), (0.74, 1.46, 1.30, cloth_y))):
        nx, nz = 40, 14
        vs, fs = [], []
        for j in range(nz + 1):
            v = j / nz
            for i in range(nx + 1):
                u = i / nx
                sag = 0.05 * math.sin(math.pi * u * 3) ** 2 * (1 - v)
                fold = (0.018 + 0.05 * v) * math.sin(u * 23 + k * 2 + v * 1.3) + 0.02 * v * math.sin(u * 9 + k)
                hem = 0.03 * math.sin(u * 7 + k * 3) * v
                vs.append((x + (u - 0.5) * w * (1 + 0.03 * v), fold, -0.01 - sag - v * h - hem))
        for j in range(nz):
            for i in range(nx):
                a = j * (nx + 1) + i
                fs.append((a, a + nx + 1, a + nx + 2, a + 1))
        me = bpy.data.meshes.new("sheet")
        me.from_pydata(vs, [], fs)
        o = bpy.data.objects.new("sheet%d" % k, me)
        bpy.context.collection.objects.link(o)
        for poly in me.polygons:
            poly.use_smooth = True
        me.materials.append(m)
        solid = o.modifiers.new("s", "SOLIDIFY")
        solid.thickness = 0.008
        p.append(o)
        for q in (-0.46, -0.16, 0.16, 0.46):
            p.append(B("pin", (x + q * w, -0.012, -0.012), (0.014, 0.034, 0.085), pin, bevel=0.003))
    # Kalpli don: öne asılı, iki çarşafın birleştiği yeri örter
    y = -0.105
    p.append(outline("boxer", [(-0.27, -0.03), (0.27, -0.03), (0.35, -0.52), (0.045, -0.55), (0.0, -0.30), (-0.045, -0.55), (-0.35, -0.50)], y, 0.05, cloth_w, bevel=0.02))
    p.append(B("waist", (0, y, -0.05), (0.57, 0.065, 0.06), coral, bevel=0.014))
    for hx, hz, r in ((-0.17, -0.19, 0.055), (0.12, -0.16, 0.048), (0.2, -0.37, 0.06), (-0.2, -0.39, 0.05), (-0.02, -0.25, 0.036)):
        p.append(heart(hx, y - 0.027, hz, r, red_b))
    for q in (-0.21, 0.21):
        p.append(B("pin", (q, y * 0.6, -0.01), (0.016, 0.11, 0.09), pin, bevel=0.003))
    return "Alarm_BarSheet", p


@asset
def alarm_money():
    # Ortada kalmış kirli para: taburenin üstünde devrilmek üzere desteler. Köken zemin.
    random.seed(7)
    p = [mw.cyl("seat", (0, 0, 0.40), 0.24, 0.05, wood_dark, verts=28, bevel=0.012)]
    for k in range(3):
        a = math.radians(120 * k + 20)
        p.append(mw.cyl("leg", (math.cos(a) * 0.17, math.sin(a) * 0.17, 0.19), 0.018, 0.40, wood_dark, rot=(9 * math.sin(a), -9 * math.cos(a), 0), verts=12))
    z = 0.426
    for row, n in enumerate((5, 5, 4, 3, 2, 1)):
        for i in range(n):
            a = 2 * math.pi * i / n + row * 0.7
            r = 0.115 * (1 - row / 7.0) if n > 1 else 0
            pos = (math.cos(a) * r + 0.012 * row, math.sin(a) * r, z + 0.02)
            turn = math.degrees(a) + 90 + random.uniform(-16, 16)
            p.append(B("wad", pos, (0.17, 0.08, 0.04), money, bevel=0.005, rot=(0, random.uniform(-3, 3), turn)))
            p.append(B("band", pos, (0.024, 0.083, 0.043), paper, bevel=0.002, rot=(0, 0, turn)))
        z += 0.041
    for x, y, a in ((0.36, -0.12, 20), (-0.33, 0.10, -50), (0.12, -0.36, 75)):
        p.append(B("bill", (x, y, 0.004), (0.16, 0.075, 0.003), money, bevel=0.001, rot=(0, 0, a)))
    return "Alarm_Money", p


@asset
def alarm_laundry_heap():
    # Paranın üstüne devrilen çamaşır yığını. Köken zemin; içi boş, taburenin tamamını örter.
    core = mw.sphere("core", (0.03, 0, 0.36), (0.62, 0.60, 0.80), white, segs=24)
    skirt = mw.sphere("skirt", (0, 0, 0.12), (0.92, 0.86, 0.62), white, segs=24)
    fl = floor_plane("bf")
    # Üst kat çamaşırlar biraz büyük bir çekirdeğe düşer ki alttaki çarşafın içine girmesin.
    core2 = mw.sphere("core2", (0.03, 0, 0.36), (0.70, 0.68, 0.89), white, segs=24)
    p = []
    for k, (m, size, rot) in enumerate(((cloth_s, (1.95, 1.95), 0), (cloth_p, (0.72, 0.62), 35), (bohca, (0.62, 0.62), -25))):
        c = R.cloth("heap%d" % k, (0.10 * k - 0.05, 0.12 * (1 - k), 0.80 + 0.10 * k), size, m, [core, skirt, fl] if k == 0 else [core2, fl], frames=60 if k == 0 else 34, height=0.04 + 0.05 * k, res=28 if k == 0 else 20, stiffness=3, bend=0.03, rot=(0, 0, rot), seed=70 + k)
        if k == 1:
            c.location.x -= 0.02
        if k == 2:
            c.location.z += 0.02
        p.append(c)
    R.remove_colliders()
    drop([core, core2, skirt, fl])
    p.append(outline("sock", [(-0.06, 0.15), (0.04, 0.15), (0.04, 0.0), (0.15, -0.06), (0.15, -0.12), (0.0, -0.12), (-0.06, -0.05)], -0.44, 0.03, cloth_y, bevel=0.012))
    p[-1].location.z += 0.42
    p[-1].rotation_euler.x = math.radians(-14)
    return "Alarm_LaundryHeap", p


@asset
def alarm_beacon():
    # Duvardaki gizli ikaz lambası ve geri sayım kutusu (sayı Unity'de yazılır). Arka yüz y=0.
    p = [B("back", (0, -0.03, 0), (0.62, 0.06, 0.34), wood_dark, bevel=0.015)]
    p.append(B("face", (0, -0.066, -0.02), (0.50, 0.02, 0.22), rubber, bevel=0.008))
    for x in (-0.28, 0.28):
        for z in (-0.14, 0.14):
            p.append(mw.cyl("screw", (x, -0.062, z), 0.010, 0.008, brass, rot=(90, 0, 0), verts=12))
    p.append(mw.cyl("base", (0, -0.10, 0.19), 0.105, 0.05, chrome, verts=32, bevel=0.008))
    p.append(mw.cyl("lamp", (0, -0.10, 0.26), 0.078, 0.11, alarm_red, verts=28, bevel=0.01))
    p.append(mw.sphere("dome", (0, -0.10, 0.315), (0.156, 0.156, 0.10), alarm_red, segs=28))
    for k in range(4):
        a = math.radians(45 + 90 * k)
        p.append(mw.cyl("bar", (math.cos(a) * 0.095, -0.10 + math.sin(a) * 0.095, 0.285), 0.006, 0.17, chrome, verts=8))
    p.append(mw.torus("ring", (0, -0.10, 0.285), 0.095, 0.006, chrome))
    p.append(mw.torus("ring2", (0, -0.10, 0.37), 0.095, 0.006, chrome))
    return "Alarm_Beacon", p


@asset
def alarm_marker():
    # Saklanmayı bekleyen şeyin üstünde zıplayan ok. Köken ucu.
    return "Alarm_Marker", [outline("arrow", [(0, 0), (0.11, 0.13), (0.045, 0.13), (0.045, 0.26), (-0.045, 0.26), (-0.045, 0.13), (-0.11, 0.13)], 0, 0.05, alarm_red, bevel=0.012)]


@asset
def alarm_shirt():
    # Çamaşır katlıyormuş gibi yapan müşterinin elindeki tişört. Köken ortası.
    o = outline("shirt", [(-0.13, -0.17), (0.13, -0.17), (0.13, 0.08), (0.21, 0.03), (0.25, 0.11), (0.12, 0.19), (0.05, 0.19), (0, 0.165), (-0.05, 0.19), (-0.12, 0.19), (-0.25, 0.11), (-0.21, 0.03), (-0.13, 0.08)], 0, 0.02, coral, bevel=0.007)
    return "Alarm_Shirt", [o, heart(0, -0.013, 0.03, 0.05, white)]


bag_canvas = M(
    "Kit_BagCanvas",
    (0.76, 0.70, 0.58),
    rough=0.95,
    kind="fabric",
    scale=24,
    color2=(0.66, 0.60, 0.48),
)
boot_black = M("Kit_BootBlack", (0.045, 0.045, 0.052), rough=0.32)


def loft(name, rings, m, caps=True):
    """Aynı sayıda noktadan oluşan halkaları birleştiren yumuşak gövde."""
    n = len(rings[0])
    vs = [v for ring in rings for v in ring]
    fs = [(k * n + j, k * n + (j + 1) % n, (k + 1) * n + (j + 1) % n, (k + 1) * n + j) for k in range(len(rings) - 1) for j in range(n)]
    if caps:
        fs.append(tuple(range(n - 1, -1, -1)))
        fs.append(tuple(range((len(rings) - 1) * n, len(rings) * n)))
    me = bpy.data.meshes.new(name)
    me.from_pydata(vs, [], fs)
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    o = mw._finish(o, m, 0.0)
    for f in o.data.polygons:
        f.use_smooth = len(f.vertices) == 4
    return o


@asset
def cop_laundry():
    # Sivil polisin getirdiği çamaşır: zaten ütülü ve katlı. En üstte yakası dik bir gömlek. Köken altı, ortası.
    p = folded(0, 0, 0, 0.33, 0.25, (cloth_w, sky), 41)
    z = 0.10
    p.append(B("shirt", (0, 0, z + 0.02), (0.29, 0.23, 0.045), cloth_w, bevel=0.016))
    p.append(B("placket", (0, 0.0, z + 0.0435), (0.026, 0.20, 0.004), white, bevel=0.001))
    for k in range(3):
        p.append(mw.cyl("button", (0, 0.045 - k * 0.055, z + 0.0465), 0.006, 0.004, ink, verts=10))
    for s_ in (-1, 1):
        p.append(B("collar", (s_ * 0.034, 0.088, z + 0.05), (0.062, 0.040, 0.016), white, bevel=0.005, rot=(0, 0, s_ * 28)))
    return "Cop_Laundry", p


@asset
def cop_bag():
    # Sivil polisin torbası: içinde tek bir gömlek var, torba sarkık. Köken sapın tepesi (elin tuttuğu yer).
    n = 28
    rings = []
    # (derinlik, yarı en, yarı kalınlık, sarkma): ağzı açık, altı boş olduğu için çökmüş
    for z, w, d, sag in ((-0.16, 0.135, 0.040, 0.0), (-0.20, 0.140, 0.034, 0.004), (-0.28, 0.143, 0.022, 0.008), (-0.37, 0.150, 0.019, 0.012),
                         (-0.45, 0.158, 0.030, 0.018), (-0.51, 0.150, 0.036, 0.024), (-0.54, 0.120, 0.024, 0.030)):
        ring = []
        for j in range(n):
            t = 2 * math.pi * j / n
            c, s_ = math.cos(t), math.sin(t)
            wrinkle = 0.006 * math.sin(5 * t + z * 40)
            ring.append((w * math.copysign(abs(c) ** 0.7, c), (d + wrinkle) * s_, z - sag * abs(c) ** 2))
        rings.append(ring)
    p = [loft("sack", rings, bag_canvas)]
    p.append(B("mouth", (0, 0, -0.158), (0.23, 0.052, 0.006), dark, bevel=0.002))
    for y in (-0.034, 0.034):
        p.append(pipe("handle", [(-0.075, y, -0.19), (-0.066, y * 0.8, -0.09), (-0.035, y * 0.25, -0.012), (0.035, y * 0.25, -0.012), (0.066, y * 0.8, -0.09), (0.075, y, -0.19)], 0.0085, bag_canvas, res=2))
    # Ağzından sarkan gömlek kolu
    p.append(outline("sleeve", [(0.03, -0.15), (0.115, -0.15), (0.128, -0.31), (0.052, -0.30)], -0.050, 0.014, sky, bevel=0.006))
    p.append(B("cuff", (0.090, -0.051, -0.300), (0.084, 0.022, 0.030), white, bevel=0.005, rot=(0, 5, 0)))
    return "Cop_Bag", p


def _boot_ring(z, front, back, half, n=24):
    """Ayak hizasında yatay kesit: burnu -Y'de."""
    mid, reach = (back - front) / 2, (back + front) / 2
    out = []
    for j in range(n):
        t = 2 * math.pi * j / n
        c, s_ = math.cos(t), math.sin(t)
        out.append((half * math.copysign(abs(c) ** 0.75, c), mid + reach * math.copysign(abs(s_) ** 0.85, s_), z))
    return out


@asset
def cop_boot():
    # Polis botunun ayağı. Köken yerde, bileğin altında; burnu -Y. İçinde karakterin ayakkabısı durur.
    upper = [_boot_ring(z, f, b, h) for z, f, b, h in ((0.022, 0.222, 0.060, 0.064), (0.050, 0.224, 0.062, 0.066), (0.078, 0.200, 0.062, 0.064),
                                                        (0.100, 0.150, 0.062, 0.062), (0.122, 0.108, 0.064, 0.062), (0.150, 0.092, 0.068, 0.064))]
    p = [loft("upper", upper, boot_black)]
    sole = [_boot_ring(z, f, b, h) for z, f, b, h in ((0.0, 0.226, 0.064, 0.066), (0.006, 0.232, 0.069, 0.071), (0.024, 0.232, 0.069, 0.071), (0.028, 0.228, 0.066, 0.068))]
    p.append(loft("sole", sole, rubber))
    for k in range(4):
        y, z = -0.150 + k * 0.018, 0.100 + k * 0.0125
        p.append(B("lace", (0, y, z), (0.070, 0.007, 0.007), rubber, bevel=0.0025, rot=(-38, 0, 0)))
    return "Cop_Boot", p


@asset
def cop_boot_shaft():
    # Polis botunun koncu: baldırla döner. Köken yerde, bileğin altında; önü -Y.
    rings = [_boot_ring(z, f, b, h) for z, f, b, h in ((0.105, 0.084, 0.060, 0.058), (0.130, 0.090, 0.067, 0.064), (0.190, 0.092, 0.072, 0.066),
                                                        (0.240, 0.094, 0.076, 0.069), (0.246, 0.098, 0.080, 0.073), (0.262, 0.098, 0.080, 0.073), (0.268, 0.094, 0.076, 0.069))]
    p = [loft("shaft", rings, boot_black)]
    for k in range(5):
        p.append(B("lace", (0, -0.094 - 0.001 * k, 0.138 + k * 0.022), (0.066, 0.007, 0.007), rubber, bevel=0.0025))
    return "Cop_BootShaft", p


@asset
def audio_turntable():
    # Gazinonun pikabı: ceviz kasa, pirinç borulu hoparlör, plak hafif yamuk. Köken tezgah üstünde, taban ortası.
    p = [B("case", (0, 0, 0.075), (0.46, 0.38, 0.11), wood_dark, bevel=0.018), B("top", (0, 0, 0.133), (0.42, 0.34, 0.012), brass, bevel=0.004)]
    for x in (-0.19, 0.19):
        for y in (-0.15, 0.15):
            p.append(mw.sphere("foot", (x, y, 0.014), (0.045, 0.045, 0.03), rubber, segs=12))
    p.append(mw.cyl("platter", (-0.05, -0.01, 0.146), 0.145, 0.014, chrome, verts=40, bevel=0.003))
    p.append(mw.cyl("record", (-0.05, -0.01, 0.158), 0.138, 0.006, rubber, rot=(1.6, -1.2, 0), verts=40, bevel=0.002))
    p.append(mw.cyl("label", (-0.05, -0.01, 0.1625), 0.047, 0.004, duck_o, rot=(1.6, -1.2, 0), verts=24))
    p.append(mw.cyl("pin", (-0.05, -0.01, 0.168), 0.005, 0.018, chrome, verts=10))
    p.append(mw.cyl("armbase", (0.16, 0.10, 0.155), 0.024, 0.032, chrome, verts=20, bevel=0.004))
    p.append(mw.cyl("arm", (0.098, 0.045, 0.178), 0.006, 0.17, chrome, rot=(90, 0, -48), verts=10))
    p.append(B("head", (0.035, -0.012, 0.172), (0.03, 0.045, 0.014), rubber, bevel=0.004, rot=(0, 0, -48)))
    for i, x in enumerate((-0.12, -0.03, 0.10)):
        p.append(mw.cyl("knob", (x, -0.196, 0.075), 0.021 if i < 2 else 0.03, 0.02, brass, rot=(90, 0, 0), verts=20, bevel=0.004))
    # Boru: arkadan çıkar, öne ve yukarı açılır; ağzı biraz ezik.
    path = [(0.15, 0.13, 0.15, 0.017), (0.15, 0.16, 0.24, 0.019), (0.14, 0.165, 0.33, 0.026), (0.12, 0.13, 0.42, 0.040), (0.09, 0.06, 0.48, 0.066), (0.06, -0.01, 0.51, 0.110), (0.045, -0.055, 0.525, 0.175)]
    verts, faces, n = [], [], 28
    for k, (x, y, z, r) in enumerate(path):
        a = path[max(0, k - 1)]
        b = path[min(len(path) - 1, k + 1)]
        d = Vector((b[0] - a[0], b[1] - a[1], b[2] - a[2])).normalized()
        u = d.cross(Vector((1, 0, 0))).normalized()
        w = d.cross(u)
        for j in range(n):
            t = 2 * math.pi * j / n
            petal = 1 + (0.07 * math.cos(8 * t) if k == len(path) - 1 else 0.03 * math.cos(8 * t) if k == len(path) - 2 else 0)
            dent = 1 - 0.10 * max(0, math.cos(t - 0.9)) ** 6 * (k == len(path) - 1)
            verts.append(Vector((x, y, z)) + (u * math.cos(t) + w * math.sin(t)) * r * petal * dent)
    for k in range(len(path) - 1):
        for j in range(n):
            faces.append((k * n + j, k * n + (j + 1) % n, (k + 1) * n + (j + 1) % n, (k + 1) * n + j))
    me = bpy.data.meshes.new("horn")
    me.from_pydata(verts, [], faces)
    horn = bpy.data.objects.new("horn", me)
    bpy.context.collection.objects.link(horn)
    me.materials.append(brass)
    for f in me.polygons:
        f.use_smooth = True
    bpy.context.view_layer.objects.active = horn
    solid = horn.modifiers.new("s", "SOLIDIFY")
    solid.thickness = 0.005
    solid.offset = 0
    with bpy.context.temp_override(object=horn, active_object=horn, selected_objects=[horn]):
        bpy.ops.object.modifier_apply(modifier="s")
    p.append(horn)
    return "Audio_Turntable", p


@asset
def audio_radio():
    # Tezgah radyosu: yuvarlak sırtlı krem kasa, bantla tutturulmuş askı telinden anten. Köken taban ortası.
    p = [B("body", (0, 0, 0.105), (0.32, 0.13, 0.18), cream, bevel=0.045, segs=6), B("band", (0, 0, 0.03), (0.325, 0.136, 0.024), red_b, bevel=0.01)]
    p.append(mw.cyl("grille", (-0.065, -0.066, 0.11), 0.062, 0.012, rubber, rot=(90, 0, 0), verts=32, bevel=0.003))
    p.append(mw.cyl("rim", (-0.065, -0.064, 0.11), 0.069, 0.010, brass, rot=(90, 0, 0), verts=32, bevel=0.003))
    for i in range(5):
        z = 0.11 + (i - 2) * 0.021
        w = 2 * (0.058 ** 2 - (z - 0.11) ** 2) ** 0.5
        p.append(B("slat", (-0.065, -0.0735, z), (w, 0.006, 0.007), cream, bevel=0.002))
    p.append(B("dial", (0.075, -0.066, 0.145), (0.105, 0.010, 0.038), amber, bevel=0.004))
    p.append(B("needle", (0.092, -0.0725, 0.145), (0.004, 0.004, 0.034), red_b, bevel=0.001))
    p.append(mw.cyl("knob1", (0.045, -0.072, 0.085), 0.019, 0.022, brass, rot=(90, 0, 0), verts=20, bevel=0.004))
    p.append(mw.cyl("knob2", (0.105, -0.072, 0.085), 0.015, 0.022, red_b, rot=(90, 0, 0), verts=20, bevel=0.004))
    # Askı teli: iki kez bükülmüş, dibinde bant yumağı
    p.append(mw.cyl("wire1", (0.115, 0.02, 0.265), 0.0035, 0.17, chrome, rot=(0, 14, 0), verts=8))
    p.append(mw.cyl("wire2", (0.114, 0.02, 0.395), 0.0035, 0.115, chrome, rot=(0, -23, 0), verts=8))
    p.append(mw.sphere("hook", (0.092, 0.02, 0.449), (0.014, 0.014, 0.014), chrome, segs=10))
    p.append(mw.cyl("tape", (0.098, 0.02, 0.2), 0.012, 0.03, tape, rot=(0, 14, 0), verts=12, bevel=0.003))
    return "Audio_Radio", p



# ---------------- Bar: eski çamaşır makinelerinden yapılmış içki duvarı ----------------
bar_green = M("Kit_BarGreen", (0.16, 0.42, 0.24), rough=0.12)
bar_amber = M("Kit_BarAmber", (0.72, 0.34, 0.08), rough=0.12)
bar_red = M("Kit_BarRed", (0.70, 0.10, 0.14), rough=0.12)
bar_glow = mw.emit("Kit_EmitBarGlow", (1.0, 0.50, 0.14), 0.75)
neon_y = mw.emit("Kit_EmitNeonYellow", (1.0, 0.66, 0.05), 1.5)
neon_p = mw.emit("Kit_EmitNeonPink", (1.0, 0.16, 0.30), 1.6)
bar_velvet = M("Kit_BarVelvet", (0.74, 0.09, 0.13), rough=0.7)
neon_b = mw.emit("Kit_EmitNeonBlue", (0.08, 0.60, 1.0), 1.5)


def pipe(name, pts, r, m, closed=False, res=2):
    """Noktalardan geçen yuvarlak boru (neon, ray)."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r
    cu.bevel_resolution = res
    cu.resolution_u = 4
    sp = cu.splines.new("NURBS" if len(pts) > 3 else "POLY")
    sp.points.add(len(pts) - 1)
    for q, c in zip(sp.points, pts):
        q.co = (c[0], c[1], c[2], 1)
    sp.use_cyclic_u = closed
    sp.use_endpoint_u = True
    if len(pts) > 3:
        sp.order_u = 3
    o = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(o)
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    out = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(out)
    bpy.data.objects.remove(o)
    me.materials.clear()
    me.materials.append(m)
    for f in me.polygons:
        f.use_smooth = True
        f.material_index = 0
    return out


def lathe(name, x, y, z, prof, m, n=16):
    """(yarıçap, yükseklik) kesitinden döner gövde."""
    vs, fs = [], []
    for r, h in prof:
        for j in range(n):
            t = 2 * math.pi * j / n
            vs.append((x + r * math.cos(t), y + r * math.sin(t), z + h))
    for k in range(len(prof) - 1):
        for j in range(n):
            fs.append((k * n + j, k * n + (j + 1) % n, (k + 1) * n + (j + 1) % n, (k + 1) * n + j))
    fs.append(tuple(range(n - 1, -1, -1)))
    fs.append(tuple(range((len(prof) - 1) * n, len(prof) * n)))
    me = bpy.data.meshes.new(name)
    me.from_pydata(vs, [], fs)
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    o = mw._finish(o, m, 0.0)
    for f in o.data.polygons:
        f.use_smooth = len(f.vertices) == 4
    return o


BOTTLES = (
    lambda h: [(0.036, 0), (0.038, 0.01), (0.038, h * 0.58), (0.030, h * 0.68), (0.013, h * 0.76), (0.013, h * 0.93)],
    lambda h: [(0.046, 0), (0.050, 0.012), (0.050, h * 0.42), (0.046, h * 0.50), (0.016, h * 0.62), (0.015, h * 0.90)],
    lambda h: [(0.030, 0), (0.044, h * 0.10), (0.050, h * 0.28), (0.036, h * 0.50), (0.014, h * 0.62), (0.014, h * 0.92)],
)


def bar_bottle(x, y, z, h, kind, m, cap):
    r = BOTTLES[kind](h)
    neck = r[-1]
    p = [lathe("b", x, y, z, r, m, 14), mw.cyl("cap", (x, y, z + neck[1] + 0.012), neck[0] + 0.003, 0.026, cap, verts=10, bevel=0.003)]
    p.append(mw.cyl("lab", (x, y, z + h * 0.27), max(a for a, _ in r) + 0.0015, h * 0.2, paper, verts=14))
    return p


def plate_hole(x, z, w, h, r, y, depth, m, n=40):
    """Ortası yuvarlak delikli kare pano; deliğin et kalınlığı var."""
    vs, fs = [], []
    for k in range(n):
        t = 2 * math.pi * k / n
        c, s = math.cos(t), math.sin(t)
        f = min(w / 2 / abs(c) if abs(c) > 1e-6 else 9, h / 2 / abs(s) if abs(s) > 1e-6 else 9)
        vs += [(x + r * c, y, z + r * s), (x + f * c, y, z + f * s), (x + r * c, y + depth, z + r * s)]
    for k in range(n):
        a, b = 3 * k, 3 * ((k + 1) % n)
        fs += [(a, b, b + 1, a + 1), (a + 2, b + 2, b, a)]
    corners = []
    for cx, cz in ((1, 1), (-1, 1), (-1, -1), (1, -1)):
        corners.append(len(vs))
        vs.append((x + cx * w / 2, y, z + cz * h / 2))
        ang = math.atan2(cz * h, cx * w) % (2 * math.pi)
        k = int(ang / (2 * math.pi) * n)
        fs.append((3 * k + 1, 3 * ((k + 1) % n) + 1, corners[-1]))
    me = bpy.data.meshes.new("plate")
    me.from_pydata(vs, [], fs)
    me.validate()
    o = bpy.data.objects.new("plate", me)
    bpy.context.collection.objects.link(o)
    me.materials.append(m)
    me.update()
    if me.polygons[0].normal.y > 0:
        me.flip_normals()
    return o


def quilt(x, z, w, h, y, m, nx=3, nz=3):
    """Kapitone minder: baklava dikiş, düğmeler çukurda."""
    n = 24
    vs, fs = [], []
    for j in range(n + 1):
        for i in range(n + 1):
            u, v = i / n, j / n
            a, b = u * nx + v * nz, u * nx - v * nz
            puff = (abs(math.sin(math.pi * a / 2)) * abs(math.sin(math.pi * b / 2))) ** 0.45
            edge = min(1, min(u, 1 - u) * 9) ** 0.5 * min(1, min(v, 1 - v) * 9) ** 0.5
            vs.append((x + (u - 0.5) * w, y - edge * (0.022 + 0.034 * puff), z + (v - 0.5) * h))
    for j in range(n):
        for i in range(n):
            a = j * (n + 1) + i
            fs.append((a, a + 1, a + n + 2, a + n + 1))
    me = bpy.data.meshes.new("quilt")
    me.from_pydata(vs, [], fs)
    o = bpy.data.objects.new("quilt", me)
    bpy.context.collection.objects.link(o)
    me.materials.append(m)
    for f in me.polygons:
        f.use_smooth = True
    p = [o]
    for i in range(1, 2 * nx):
        for j in range(1, 2 * nz):
            u, v = i / (2 * nx), j / (2 * nz)
            a, b = u * nx + v * nz, u * nx - v * nz
            if abs(a / 2 - round(a / 2)) < 1e-3 and abs(b / 2 - round(b / 2)) < 1e-3:
                p.append(mw.sphere("btn", (x + (u - 0.5) * w, y - 0.024, z + (v - 0.5) * h), (0.026, 0.014, 0.026), brass, segs=8))
    return p


@asset
def bar_back():
    # 2,8 x 2,42 m; köken tabanın ortası, ön yüz y=-0.175. Dört makine kapağı ışıklı şişe dolabı olmuş, biri açık kalmış.
    f = -0.175
    p = [B("base", (0, 0.0, 0.04), (2.72, 0.30, 0.08), rubber, bevel=0.005), B("low", (0, 0.0, 0.70), (2.8, 0.33, 1.24), wood_dark, bevel=0.01)]
    p.append(B("back", (0, 0.155, 1.86), (2.8, 0.03, 1.10), wood_dark, bevel=0))
    p.append(B("strip", (0, 0.0, 1.43), (2.8, 0.35, 0.23), wood_panel, bevel=0.008))
    for z in (1.325, 1.545):
        p.append(B("trim", (0, f - 0.004, z), (2.8, 0.02, 0.018), brass, bevel=0.004))
    p.append(B("crown", (0, -0.02, 2.385), (2.9, 0.42, 0.07), wood_dark, bevel=0.02))
    p.append(B("crown2", (0, -0.01, 2.335), (2.84, 0.38, 0.05), brass, bevel=0.012))
    for x in (-1.385, 1.385):
        p.append(B("side", (x, 0, 1.93), (0.03, 0.35, 0.80), wood_dark, bevel=0.004))
    bodies = (white, mint, cream, coral)
    caps = (brass, red_b, chrome, rubber)
    glasses = (bar_green, bar_amber, bar_red, bottle_m)
    random.seed(11)
    for k in range(4):
        x = -1.035 + 0.69 * k
        # Alt dolap kapağı
        p.append(B("door", (x, f - 0.003, 0.70), (0.63, 0.03, 1.08), wood_panel, bevel=0.012))
        p.append(B("inset", (x, f - 0.017, 0.72), (0.45, 0.014, 0.86), wood_dark, bevel=0.006))
        p.append(mw.sphere("knob", (x + (0.27 if k % 2 == 0 else -0.27), f - 0.035, 0.78), (0.04, 0.04, 0.04), brass, segs=12))
        # Makine yüzü
        m, zc, r = bodies[k], 1.86, 0.235
        p.append(plate_hole(x, zc, 0.68, 0.61, r, f, 0.30, m))
        p.append(B("panel", (x, f + 0.01, 2.24), (0.68, 0.05, 0.13), m, bevel=0.012))
        p.append(B("coin", (x - 0.2, f - 0.02, 2.24), (0.12, 0.018, 0.075), chrome, bevel=0.006))
        for q in range(2):
            p.append(mw.cyl("kn", (x + 0.11 + 0.11 * q, f - 0.028, 2.24), 0.030, 0.03, white if m is not white else sky, rot=(90, 0, 0), verts=18, bevel=0.007))
        p.append(mw.torus("ring", (x, f - 0.012, zc), r + 0.012, 0.024, chrome, rot=(90, 0, 0)))
        p.append(mw.cyl("glow", (x, 0.128, zc), r, 0.01, bar_glow, rot=(90, 0, 0), verts=32))
        p.append(B("shelf", (x, 0.0, zc - 0.135), (0.385, 0.26, 0.014), chrome, bevel=0.003))
        for q in range(3):
            h = (0.23, 0.27, 0.21)[(q + k) % 3]
            p += bar_bottle(x - 0.115 + 0.115 * q, -0.02 + random.uniform(-0.03, 0.05), zc - 0.128, h, (q + k) % 3, glasses[(q * 2 + k) % 4], caps[(q + k) % 4])
    # İkinci makinenin kapağı açık kalmış: menteşesi solda, öne savrulmuş
    hx, a = -0.345 - 0.25, math.radians(26)  # çarşaf önüne inince kapağa değmesin
    c = (hx + 0.25 * math.cos(a), f - 0.04 - 0.25 * math.sin(a), 1.86)
    p.append(mw.torus("dring", c, 0.225, 0.026, chrome, rot=(90, 0, -26)))
    p.append(mw.cyl("dglass", c, 0.205, 0.014, glass, rot=(90, 0, -26), verts=32))
    p.append(B("hinge", (hx, f - 0.03, 1.86), (0.03, 0.05, 0.12), chrome, bevel=0.006))
    return "Bar_Back", p


@asset
def bar_front():
    # 2,9 x 0,75 x 1,12 m; köken tabanın ortası, müşteri tarafı -Y.
    p = [B("base", (0, 0.02, 0.05), (2.70, 0.48, 0.10), rubber, bevel=0.006), B("body", (0, 0.02, 0.57), (2.8, 0.50, 0.98), wood_dark, bevel=0.012)]
    f = -0.23
    for k in range(4):
        x = -1.035 + 0.69 * k
        p += quilt(x, 0.60, 0.61, 0.70, f, bar_velvet)
    for k in range(5):
        x = -1.38 + 0.69 * k
        p.append(B("stile", (x, f - 0.022, 0.58), (0.07, 0.055, 0.90), wood_panel, bevel=0.012))
        p.append(mw.sphere("cap", (x, f - 0.05, 0.97), (0.045, 0.03, 0.045), brass, segs=12))
    for z in (0.205, 0.99):
        p.append(B("rail", (0, f - 0.018, z), (2.8, 0.05, 0.07), wood_panel, bevel=0.012))
    p.append(B("top", (0, 0, 1.085), (2.9, 0.75, 0.055), wood_dark, bevel=0.018, segs=4))
    p.append(B("inlay", (0, 0.02, 1.1135), (2.62, 0.50, 0.004), wood_panel, bevel=0))
    p.append(mw.cyl("bolster", (0, -0.375, 1.08), 0.042, 2.9, brass, rot=(0, 90, 0), verts=18, bevel=0.008))
    # Pirinç ayak rayı
    p.append(mw.cyl("foot", (0, -0.40, 0.19), 0.022, 2.76, brass, rot=(0, 90, 0), verts=16, bevel=0.004))
    for x in (-1.25, -0.42, 0.42, 1.25):
        p.append(mw.cyl("arm", (x, -0.33, 0.19), 0.013, 0.16, brass, rot=(90, 0, 0), verts=10))
        p.append(mw.sphere("joint", (x, -0.40, 0.19), (0.062, 0.062, 0.062), brass, segs=12))
    # Musluk kulesi: kolları deterjan şişesi
    tx, tz = -0.25, 1.115
    p.append(B("tray", (tx, -0.04, tz + 0.012), (0.56, 0.24, 0.024), chrome, bevel=0.006))
    for q in range(9):
        p.append(B("slit", (tx - 0.22 + 0.055 * q, -0.04, tz + 0.0245), (0.018, 0.17, 0.003), rubber, bevel=0))
    for x in (tx - 0.17, tx + 0.17):
        p.append(mw.cyl("post", (x, 0.09, tz + 0.15), 0.030, 0.28, chrome, verts=20, bevel=0.006))
    p.append(mw.cyl("bar", (tx, 0.09, tz + 0.30), 0.048, 0.54, chrome, rot=(0, 90, 0), verts=24, bevel=0.014))
    for q, m in enumerate((sky, butter, coral)):
        x = tx - 0.17 + 0.17 * q
        p.append(mw.cyl("spout", (x, 0.01, tz + 0.285), 0.014, 0.12, brass, rot=(78, 0, 0), verts=12))
        p.append(mw.cyl("spoutd", (x, -0.045, tz + 0.245), 0.012, 0.07, brass, verts=12))
        lean = (-8, 5, -14)[q]
        p.append(mw.cyl("stem", (x, 0.05, tz + 0.355), 0.010, 0.06, chrome, verts=10))
        p.append(B("det", (x, 0.045, tz + 0.445), (0.085, 0.055, 0.14), m, bevel=0.022, rot=(lean, 0, 0), segs=4))
        p.append(B("detl", (x, 0.016, tz + 0.44), (0.056, 0.006, 0.06), paper, bevel=0.002, rot=(lean, 0, 0)))
        p.append(mw.cyl("detc", (x, 0.045 - math.radians(lean) * 0.085, tz + 0.53), 0.021, 0.034, white, rot=(lean, 0, 0), verts=14, bevel=0.005))
    # Ters bardaklar, tepsi ve asılı havlu
    p.append(B("mat", (-0.98, 0.03, tz + 0.006), (0.46, 0.30, 0.012), rubber, bevel=0.004))
    for i in range(4):
        for j in range(2):
            if (i, j) == (2, 0):
                continue
            p.append(lathe("gl", -1.14 + 0.108 * i, -0.04 + 0.14 * j, tz + 0.012, [(0.042, 0), (0.042, 0.004), (0.034, 0.11), (0.030, 0.115)], glass, 14))
    p.append(B("towel", (0.38, -0.418, 1.0), (0.24, 0.012, 0.26), cloth_s, bevel=0.005, rot=(2, 0, 1.5)))
    p.append(B("towel2", (0.38, -0.36, 1.124), (0.24, 0.13, 0.014), cloth_s, bevel=0.006, rot=(-4, 0, 1.5)))
    # Bahşiş kabı: ölçü kabı, içinde bozukluk
    p.append(lathe("jar", 0.36, 0.13, tz, [(0.050, 0), (0.052, 0.005), (0.062, 0.12), (0.066, 0.122)], glass, 18))
    for q in range(6):
        p.append(mw.cyl("coin", (0.36 + 0.022 * math.cos(q * 2.4), 0.13 + 0.022 * math.sin(q * 2.4), tz + 0.012 + 0.009 * q), 0.021, 0.006, frame_gold, rot=(12 * math.sin(q), 9 * math.cos(q * 2), 0), verts=14))
    return "Bar_Front", p


@asset
def bar_stool():
    # Bar taburesi, oturak 0,76 m; oturak hafif yamuk.
    p = [mw.cyl("base", (0, 0, 0.018), 0.20, 0.036, chrome, verts=32, bevel=0.012), mw.sphere("hub", (0, 0, 0.04), (0.16, 0.16, 0.07), chrome, segs=20)]
    p.append(mw.cyl("post", (0, 0, 0.36), 0.026, 0.66, chrome, verts=18))
    p.append(mw.cyl("collar", (0, 0, 0.52), 0.036, 0.10, brass, verts=18, bevel=0.006))
    p.append(mw.torus("ring", (0, 0, 0.27), 0.155, 0.012, brass, rot=(0, 0, 0)))
    for t in (0, 120, 240):
        a = math.radians(t)
        p.append(mw.cyl("spoke", (0.077 * math.cos(a), 0.077 * math.sin(a), 0.27), 0.008, 0.155, brass, rot=(0, 90, t), verts=8))
    tilt = (2.5, -3, 0)
    p.append(mw.cyl("pan", (0, 0, 0.69), 0.165, 0.03, chrome, rot=tilt, verts=32, bevel=0.006))
    p.append(mw.cyl("seat", (0, 0, 0.735), 0.19, 0.085, bar_velvet, rot=tilt, verts=36, bevel=0.034))
    p.append(mw.torus("pipe", (0, 0, 0.703), 0.186, 0.009, brass, rot=tilt))
    p.append(mw.sphere("btn", (0, 0, 0.777), (0.034, 0.034, 0.012), brass, segs=12))
    p.append(B("patch", (0.09, -0.07, 0.779), (0.07, 0.05, 0.003), tape, bevel=0.001, rot=(2.5, -3, 28)))
    return "Bar_Stool", p


@asset
def bar_neon_duck():
    # Kokteyl bardağında yıkanan ördek: arka planı deterjan firması tabelası sanılsın. Köken alt ortası, 0,62 m.
    y = 0.0
    duck = [(-0.20, 0.30), (-0.235, 0.40), (-0.15, 0.37), (-0.06, 0.36), (0.0, 0.40), (-0.02, 0.48), (0.03, 0.555), (0.11, 0.55), (0.145, 0.49), (0.21, 0.475), (0.145, 0.44), (0.13, 0.40), (0.17, 0.34), (0.15, 0.29)]
    p = [pipe("duck", [(x, y, z) for x, z in duck], 0.011, neon_y)]
    p.append(pipe("wing", [(-0.12, y, 0.32), (-0.06, y, 0.285), (0.02, y, 0.29), (0.045, y, 0.335)], 0.008, neon_y))
    p.append(mw.sphere("eye", (0.075, y, 0.50), (0.022, 0.022, 0.022), neon_b, segs=10))
    p.append(pipe("rim", [(-0.30, y, 0.275), (0.30, y, 0.275)], 0.011, neon_p))
    p.append(pipe("gl", [(-0.30, y, 0.275), (0.0, y, 0.10)], 0.011, neon_p))
    p.append(pipe("gr", [(0.30, y, 0.275), (0.0, y, 0.10)], 0.011, neon_p))
    p.append(pipe("st", [(0, y, 0.10), (0, y, 0.0)], 0.011, neon_p))
    p.append(pipe("ft", [(-0.11, y, 0.0), (0.11, y, 0.0)], 0.011, neon_p))
    for bx, bz, r in ((-0.27, 0.38, 0.030), (-0.31, 0.47, 0.020), (0.26, 0.36, 0.024), (0.29, 0.45, 0.034), (0.24, 0.54, 0.016)):
        p.append(mw.torus("bub", (bx, y, bz), r, 0.006, neon_b, rot=(90, 0, 0)))
    p.append(B("board", (0, 0.045, 0.28), (0.52, 0.012, 0.05), rubber, bevel=0.004))
    p.append(B("board2", (0, 0.045, 0.27), (0.03, 0.012, 0.56), rubber, bevel=0.004))
    for x, z in ((-0.22, 0.28), (0.22, 0.28), (0, 0.05), (0.0, 0.52)):
        p.append(mw.cyl("clip", (x, 0.022, z), 0.008, 0.045, chrome, rot=(90, 0, 0), verts=8))
    return "Bar_NeonDuck", p


@asset
def bar_pendant():
    # Tavandan sarkan lamba: abajuru makine tamburu. Köken tavan bağlantısı, 0,85 m aşağı.
    p = [mw.cyl("rose", (0, 0, -0.012), 0.05, 0.024, brass, verts=20, bevel=0.006), mw.cyl("cord", (0, 0, -0.31), 0.006, 0.60, rubber, verts=8)]
    p.append(mw.cyl("neck", (0, 0, -0.61), 0.03, 0.06, brass, verts=18, bevel=0.006))
    p.append(lathe("shade", 0, 0, -0.84, [(0.150, 0), (0.158, 0.006), (0.150, 0.12), (0.110, 0.18), (0.035, 0.20)], brass, 28))
    p.append(mw.torus("lip", (0, 0, -0.84), 0.152, 0.008, chrome, rot=(0, 0, 0)))
    p.append(mw.sphere("bulb", (0, 0, -0.845), (0.13, 0.13, 0.10), warm, segs=14))
    return "Bar_Pendant", p


@asset
def bar_glass():
    # Kulplu bardak, 0,145 m; köken taban ortası. İçkisi ayrı model (Bar_Drink): boşaldıkça kısalır.
    p = [lathe("wall", 0, 0, 0, [(0.040, 0), (0.044, 0.006), (0.042, 0.016), (0.044, 0.135), (0.046, 0.145)], glass, 20)]
    p.append(mw.torus("rim", (0, 0, 0.143), 0.045, 0.0028, white, rot=(0, 0, 0)))
    p.append(mw.cyl("base", (0, 0, 0.006), 0.044, 0.012, white, verts=20, bevel=0.003))
    p.append(pipe("handle", [(-0.042, 0, 0.118), (-0.085, 0, 0.120), (-0.092, 0, 0.075), (-0.080, 0, 0.035), (-0.042, 0, 0.032)], 0.0075, white))
    return "Bar_Glass", p


@asset
def bar_drink():
    # Bardağın içi: köpüklü. Köken bardağın tabanı; y ölçeğiyle azalır.
    beer = M("Kit_Beer", (0.98, 0.66, 0.14), rough=0.15)
    foam = M("Kit_Foam", (1.0, 0.97, 0.88), rough=0.9)
    p = [mw.cyl("beer", (0, 0, 0.062), 0.0462, 0.10, beer, verts=24  # camdan biraz geniş: buğulu cam rengini örtmesin
             )]
    p.append(mw.cyl("foam", (0, 0, 0.124), 0.0470, 0.026, foam, verts=24, bevel=0.006))
    random.seed(4)
    for k in range(7):
        a = k * 0.9
        r = 0.026 if k < 6 else 0
        p.append(mw.sphere("bub", (r * math.cos(a), r * math.sin(a), 0.138), (0.030, 0.030, 0.022 + 0.008 * random.random()), foam, segs=8))
    return "Bar_Drink", p


# ---------------- Depo: raflar, kazan, kayıp çoraplar, koliler ----------------
shelf_steel = M("Kit_ShelfSteel", (0.36, 0.44, 0.50), rough=0.45, metal=0.4)
boiler_c = M("Kit_BoilerTeal", (0.22, 0.52, 0.52), rough=0.4)
copper = M("Kit_Copper", (0.85, 0.45, 0.28), rough=0.3, metal=1.0)


def shelf_frame(w, d, h, levels):
    p = []
    for x in (-w / 2 + 0.025, w / 2 - 0.025):
        for y in (-d / 2 + 0.025, d / 2 - 0.025):
            p.append(B("leg", (x, y, h / 2), (0.05, 0.05, h), shelf_steel, bevel=0.006))
    for z in levels:
        p.append(B("deck", (0, 0, z), (w - 0.02, d - 0.02, 0.03), woodl, bevel=0.006))
        p.append(B("lip", (0, -d / 2 + 0.012, z - 0.005), (w, 0.022, 0.06), shelf_steel, bevel=0.005))
    return p


def carton(x, y, z, w, d, h, rot, seed):
    random.seed(seed)
    p = [B("box", (x, y, z + h / 2), (w, d, h), card, bevel=0.008, rot=(0, 0, rot))]
    p.append(B("tape", (x, y, z + h + 0.0012), (w * 1.002, 0.05, 0.003), tape, bevel=0, rot=(0, 0, rot)))
    a = math.radians(rot)
    fx, fy = math.sin(a) * d / 2, -math.cos(a) * d / 2
    p.append(B("label", (x + fx * 1.012 + 0.2 * w * math.cos(a), y + fy * 1.012 + 0.2 * w * math.sin(a), z + h * 0.55), (0.10, 0.003, 0.07), paper, bevel=0, rot=(0, 0, rot)))
    return p


def bidon(x, y, z, m, cap, r=0.13, h=0.34):
    """Büyük deterjan bidonu, tutacaklı."""
    p = [mw.cyl("drum", (x, y, z + h / 2), r, h, m, verts=24, bevel=0.03)]
    p.append(mw.cyl("cap", (x + 0.05, y, z + h + 0.02), 0.034, 0.045, cap, verts=16, bevel=0.006))
    p.append(pipe("grip", [(x - 0.09, y, z + h - 0.01), (x - 0.08, y, z + h + 0.055), (x - 0.01, y, z + h + 0.055), (x, y, z + h - 0.01)], 0.012, m))
    p.append(mw.cyl("lab", (x, y, z + h * 0.48), r + 0.002, h * 0.4, paper, verts=24))
    p.append(mw.sphere("dot", (x, y - r - 0.001, z + h * 0.48), (0.075, 0.01, 0.075), cap, segs=12))
    return p


@asset
def depot_shelf_long():
    # 2,4 x 0,5 x 2,0 m dolu depo rafı; köken tabanın ortası, ön -Y.
    p = shelf_frame(2.4, 0.5, 2.0, (0.14, 0.76, 1.36, 1.93))
    p += bidon(-0.98, 0, 0.155, sky, white) + bidon(-0.68, 0.02, 0.155, mint, red_b) + bidon(-0.38, -0.02, 0.155, butter, white)
    p += carton(0.18, 0.02, 0.155, 0.52, 0.38, 0.40, 3, 1) + carton(0.82, 0.0, 0.155, 0.58, 0.40, 0.30, -4, 2) + carton(0.86, 0.02, 0.455, 0.36, 0.30, 0.20, 9, 3)
    p += folded(-0.90, 0, 0.775, 0.42, 0.36, [cloth_w, cloth_s, cloth_w, cloth_p, cloth_w], 5)
    p += folded(-0.42, 0, 0.775, 0.40, 0.36, [cloth_y, cloth_w, cloth_s], 6)
    p += carton(0.10, 0, 0.775, 0.42, 0.36, 0.34, -3, 4)
    for k, m in enumerate((coral, sky, butter, mint, coral, white)):
        p.append(B("det", (0.46 + k * 0.125, -0.06 + 0.02 * (k % 2), 0.775 + 0.12), (0.095, 0.12, 0.24), m, bevel=0.03, rot=(0, 0, (4, -6, 2, 0, -3, 7)[k])))
        p.append(mw.cyl("dc", (0.46 + k * 0.125, -0.06 + 0.02 * (k % 2), 1.035), 0.026, 0.05, white if m is not white else red_b, verts=14, bevel=0.005))
    p += carton(-0.84, 0, 1.375, 0.56, 0.40, 0.36, 2, 7) + bidon(-0.36, 0, 1.375, coral, white, 0.12, 0.30)
    # Sökülmüş makine tamburu
    p.append(mw.cyl("tub", (0.18, 0.02, 1.375 + 0.19), 0.19, 0.36, chrome, rot=(90, 0, 0), verts=32, bevel=0.01))
    p.append(mw.cyl("tubin", (0.18, -0.165, 1.375 + 0.19), 0.155, 0.01, rubber, rot=(90, 0, 0), verts=32))
    p.append(mw.torus("tubr", (0.18, -0.17, 1.375 + 0.19), 0.165, 0.014, chrome, rot=(90, 0, 0)))
    p += folded(0.78, 0, 1.375, 0.50, 0.38, [cloth_s, cloth_y, cloth_s, cloth_w, cloth_p, cloth_w], 9)
    p += carton(-0.55, 0.02, 1.945, 0.60, 0.40, 0.28, -5, 11) + carton(0.62, 0, 1.945, 0.46, 0.36, 0.24, 7, 12)
    return "Depot_ShelfLong", p


@asset
def depot_shelf_short():
    # 1,8 x 0,5 x 2,0 m; kayıp eşya rafı: tek ayakkabılar, şemsiye, oyuncak ayı yerine sıkışmış ördek.
    p = shelf_frame(1.8, 0.5, 2.0, (0.14, 0.76, 1.36, 1.93))
    p += carton(-0.52, 0, 0.155, 0.60, 0.40, 0.44, 4, 21) + carton(0.20, 0.02, 0.155, 0.48, 0.38, 0.34, -6, 22) + bidon(0.66, 0, 0.155, coral, white)
    p += folded(-0.60, 0, 0.775, 0.40, 0.36, [cloth_p, cloth_w, cloth_p, cloth_s], 23)
    p += bidon(-0.18, 0, 0.775, mint, white, 0.12, 0.30) + bidon(0.12, 0.02, 0.775, sky, red_b, 0.12, 0.30)
    p += carton(0.58, 0, 0.775, 0.44, 0.38, 0.36, 5, 24)
    # Kayıp eşya kutusu: açık koli, içinden taşan giysi ve ördek
    p.append(B("open", (-0.50, 0, 1.375 + 0.13), (0.60, 0.40, 0.26), card, bevel=0.008))
    for k, (dx, r, m) in enumerate(((-0.20, 22, cloth_s), (0.0, -14, cloth_y), (0.18, 30, cloth_p))):
        p.append(mw.sphere("spill", (-0.50 + dx, -0.03 + 0.05 * (k % 2), 1.375 + 0.27), (0.26, 0.30, 0.16), m, segs=14))
    p.append(B("sleeve", (-0.60, -0.205, 1.50), (0.10, 0.03, 0.24), cloth_s, bevel=0.012, rot=(3, 0, 8)))
    p.append(mw.sphere("dbody", (-0.38, -0.05, 1.375 + 0.37), (0.17, 0.14, 0.13), butter, segs=18))
    p.append(mw.sphere("dhead", (-0.33, -0.06, 1.375 + 0.475), (0.105, 0.10, 0.105), butter, segs=18))
    p.append(mw.sphere("dbeak", (-0.27, -0.07, 1.375 + 0.465), (0.06, 0.05, 0.022), coral, segs=10))
    p.append(mw.sphere("deye", (-0.30, -0.105, 1.375 + 0.495), (0.018, 0.012, 0.018), rubber, segs=8))
    p += folded(0.12, 0, 1.375, 0.38, 0.36, [cloth_w, cloth_w, cloth_y], 26)
    for k, m in enumerate((sky, coral, butter, mint)):
        p.append(B("det", (0.42 + k * 0.125, -0.04, 1.375 + 0.12), (0.095, 0.12, 0.24), m, bevel=0.03, rot=(0, 0, 5 - 4 * k)))
        p.append(mw.cyl("dc", (0.42 + k * 0.125, -0.04, 1.635), 0.026, 0.05, white, verts=14, bevel=0.005))
    p += carton(0.35, 0, 1.945, 0.62, 0.40, 0.30, 4, 27) + carton(-0.45, 0.02, 1.945, 0.40, 0.34, 0.22, -9, 28)
    return "Depot_ShelfShort", p


@asset
def depot_boiler():
    # Kazan: göbekli, iki göstergeli, yüzü varmış gibi. 0,8 x 0,8 x 2,1 m, borular tavana (3,2) çıkar.
    p = [lathe("tank", 0, 0, 0.16, [(0.24, 0), (0.33, 0.06), (0.37, 0.22), (0.385, 0.75), (0.37, 1.28), (0.31, 1.46), (0.18, 1.56), (0.10, 1.58)], boiler_c, 36)]
    for a in (45, 135, 225, 315):
        p.append(mw.cyl("leg", (0.25 * math.cos(math.radians(a)), 0.25 * math.sin(math.radians(a)), 0.10), 0.03, 0.20, rubber, verts=12, bevel=0.004))
    for z in (0.44, 1.38):
        p.append(mw.torus("band", (0, 0, z), 0.379 if z < 1 else 0.377, 0.014, brass, rot=(0, 0, 0)))
    # Göstergeler göz, ocak kapağı ağız
    for x, tilt in ((-0.13, 50), (0.13, -20)):
        y = -math.sqrt(0.385 ** 2 - x * x)
        yaw = math.degrees(math.asin(x / 0.385))
        p.append(mw.cyl("gauge", (x, y - 0.012, 1.18), 0.085, 0.045, brass, rot=(90, 0, yaw), verts=28, bevel=0.006))
        p.append(mw.cyl("face", (x * 1.03, y - 0.036, 1.18), 0.070, 0.004, paper, rot=(90, 0, yaw), verts=28))
        p.append(B("needle", (x * 1.04, y - 0.040, 1.19), (0.010, 0.004, 0.075), red_b, bevel=0, rot=(0, tilt, yaw)))
    p.append(B("door", (0, -0.385, 0.76), (0.34, 0.05, 0.20), rubber, bevel=0.03))
    for k in range(5):
        p.append(B("grate", (-0.11 + 0.055 * k, -0.413, 0.76), (0.026, 0.006, 0.12), warm, bevel=0.002))
    p.append(B("hdl", (0.20, -0.40, 0.76), (0.025, 0.05, 0.09), chrome, bevel=0.006))
    # Borular
    p.append(pipe("main", [(0, 0, 1.70), (0, 0, 2.3), (0, 0, 2.7), (0, 0, 3.2)], 0.055, copper))
    p.append(pipe("side", [(0.36, 0.05, 0.55), (0.56, 0.05, 0.56), (0.58, 0.05, 0.75), (0.58, 0.05, 1.6), (0.58, 0.05, 2.4), (0.58, 0.05, 3.2)], 0.035, copper))
    for x, y, z, r in ((0, 0, 2.05, 0.072), (0, 0, 2.85, 0.072), (0.58, 0.05, 1.05, 0.05), (0.58, 0.05, 2.5, 0.05)):
        p.append(mw.cyl("joint", (x, y, z), r, 0.07, brass, verts=20, bevel=0.01))
    p.append(mw.torus("wheel", (0.58, -0.05, 1.45), 0.07, 0.011, red_b, rot=(90, 0, 0)))
    for a in (0, 60, 120):
        p.append(mw.cyl("spoke", (0.58, -0.05, 1.45), 0.006, 0.14, red_b, rot=(0, a, 0), verts=8))
    p.append(mw.cyl("valve", (0.58, 0.0, 1.45), 0.02, 0.10, brass, rot=(90, 0, 0), verts=12))
    # Sızıntıya bağlanmış bez ve altında kova
    p.append(mw.torus("rag", (0.58, 0.05, 0.80), 0.045, 0.026, cloth_s, rot=(0, 0, 0)))
    p.append(B("ragt", (0.60, -0.02, 0.73), (0.05, 0.014, 0.12), cloth_s, bevel=0.005, rot=(6, 0, 14)))
    p.append(lathe("pail", 0.60, 0.0, 0.0, [(0.085, 0), (0.115, 0.20), (0.120, 0.205)], sky, 20))
    return "Depot_Boiler", p


def sock(x, z, m, band, s, tilt, y=-0.03):
    """Tek çorap; tabanı aşağıda, (x, z) mandal noktası."""
    pts = [(-0.045, 0), (0.045, 0), (0.042, -0.15), (0.050, -0.19), (0.12, -0.215), (0.135, -0.25), (0.10, -0.28), (-0.01, -0.28), (-0.045, -0.24)]
    c, q = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
    p = [outline("sock", [(x + s * (a * c - b * q), z + abs(s) * (a * q + b * c)) for a, b in pts], y, 0.022, m, bevel=0.008)]
    p.append(B("cuff", (x + s * 0.02 * q, y, z - 0.02 * abs(s)), (0.098 * abs(s), 0.030, 0.045 * abs(s)), band, bevel=0.006, rot=(0, -tilt * (1 if s > 0 else -1), 0)))
    p.append(B("pin", (x, y - 0.012, z + 0.012), (0.014, 0.030, 0.06), M("Kit_PinWood", (0.90, 0.72, 0.48), rough=0.6), bevel=0.003))
    return p


@asset
def depot_sock_wall():
    # Kayıp çoraplar panosu: eşini bekleyen tek çoraplar. 2,6 x 1,5 m; köken ortası, arka yüz y=0.
    p = [B("cork", (0, -0.012, 0), (2.5, 0.024, 1.4), cork, bevel=0.004)]
    for z in (-0.71, 0.71):
        p.append(B("fr", (0, -0.02, z), (2.6, 0.05, 0.07), woodl, bevel=0.01))
    for x in (-1.265, 1.265):
        p.append(B("fr", (x, -0.02, 0), (0.07, 0.05, 1.36), woodl, bevel=0.01))
    cols = (cloth_s, coral, mint, cloth_y, sky, cloth_p, butter, bohca)
    random.seed(17)
    for row, z in enumerate((0.55, 0.12, -0.31)):
        p.append(pipe("line", [(-1.22, -0.03, z + 0.03), (-0.4, -0.03, z), (0.4, -0.03, z), (1.22, -0.03, z + 0.03)], 0.004, white))
        n = 9
        for k in range(n):
            if (row, k) in ((1, 4), (2, 7)):
                continue
            m = cols[(k * 3 + row * 5) % len(cols)]
            p += sock(-1.08 + k * 0.27 + random.uniform(-0.02, 0.02), z + 0.01, m, white if m is not cloth_s else coral, random.choice((1, -1)) * random.uniform(0.95, 1.2), random.uniform(-5, 5))
    # Boş kalan yerde soru işareti kağıdı
    for x, z, r in ((0.0, 0.0, 5), (0.81, -0.44, -6)):
        p.append(B("note", (x, -0.03, z), (0.17, 0.004, 0.21), paper, bevel=0, rot=(0, r, 0)))
        p.append(mw.sphere("pinr", (x, -0.038, z + 0.085), (0.024, 0.020, 0.024), red_b, segs=10))
        p.append(pipe("q", [(x - 0.035, -0.035, z + 0.03), (x - 0.01, -0.035, z + 0.065), (x + 0.04, -0.035, z + 0.045), (x + 0.02, -0.035, z + 0.0), (x, -0.035, z - 0.03)], 0.007, ink))
        p.append(mw.sphere("qd", (x, -0.035, z - 0.06), (0.018, 0.010, 0.018), ink, segs=8))
    return "Depot_SockWall", p


@asset
def depot_parcels():
    # Teslimat yığını: iki koli, üstünde irsaliye; eski sarı küplerin yerine (0,7 x 0,6 x 0,95 m).
    p = carton(0, 0, 0, 0.62, 0.50, 0.50, 4, 31) + carton(0.03, 0.02, 0.50, 0.46, 0.38, 0.32, -11, 32) + carton(-0.05, 0, 0.82, 0.26, 0.22, 0.12, 24, 33)
    p.append(B("clip", (0.13, -0.05, 0.832), (0.16, 0.22, 0.010), wood_dark, bevel=0.003, rot=(0, 0, -20)))
    p.append(B("clipp", (0.13, -0.05, 0.839), (0.14, 0.19, 0.004), paper, bevel=0, rot=(0, 0, -20)))
    return "Depot_Parcels", p


# ---------------- Gazino: tek kollu makine ve ördek yarışı ----------------
slot_red = M("Kit_SlotRed", (0.78, 0.16, 0.18), rough=0.35)
slot_cream = M("Kit_SlotCream", (0.96, 0.88, 0.70), rough=0.4)
slot_green = M("Kit_SlotFelt", (0.10, 0.36, 0.26), rough=0.9)


def duck(x, y, z, s, m, face=1):
    """Yandan görünen küçük ördek; gagası face yönüne (x) bakar."""
    f = face
    return [
        mw.sphere("dk", (x, y, z), (0.20 * s, 0.13 * s, 0.13 * s), m, segs=16),
        mw.sphere("dt", (x - 0.10 * s * f, y, z + 0.035 * s), (0.08 * s, 0.07 * s, 0.07 * s), m, segs=10),
        mw.sphere("dh", (x + 0.06 * s * f, y, z + 0.11 * s), (0.11 * s, 0.10 * s, 0.11 * s), m, segs=16),
        mw.sphere("db", (x + 0.125 * s * f, y, z + 0.10 * s), (0.06 * s, 0.05 * s, 0.022 * s), coral, segs=10),
        mw.sphere("de", (x + 0.08 * s * f, y - 0.045 * s, z + 0.13 * s), (0.02 * s, 0.014 * s, 0.02 * s), rubber, segs=8),
    ]


@asset
def casino_slot():
    # Çamaşır makinesinden bozma "tek kollu": 0,74 x 0,70 x 1,86 m, ön -Y. Üç kapak penceresi, sağda kol, tepede ördek.
    p = [B("body", (0, 0, 0.47), (0.74, 0.62, 0.90), slot_cream, bevel=0.03)]
    p.append(B("plinth", (0, 0, 0.03), (0.70, 0.58, 0.06), rubber, bevel=0.01))
    # Alt gövde hâlâ çamaşır makinesi: kapağı para haznesi olmuş
    p.append(mw.torus("door", (0, -0.315, 0.46), 0.19, 0.032, chrome, rot=(90, 0, 0)))
    p.append(mw.cyl("glass", (0, -0.312, 0.46), 0.18, 0.02, rubber, rot=(90, 0, 0), verts=32))
    random.seed(41)
    for k in range(16):
        a, r = random.uniform(195, 345), random.uniform(0.04, 0.14)
        p.append(mw.cyl("coin", (r * math.cos(math.radians(a)), -0.328, 0.46 + r * math.sin(math.radians(a))), 0.030, 0.010, brass, rot=(90 + random.uniform(-25, 25), random.uniform(-25, 25), 0), verts=14))
    p.append(B("tray", (0, -0.36, 0.17), (0.44, 0.14, 0.05), brass, bevel=0.012))
    for k in range(5):
        p.append(mw.cyl("tc", (-0.14 + k * 0.07, -0.37 + 0.02 * (k % 2), 0.203), 0.028, 0.012, brass, rot=(12 * (k % 3), 0, 0), verts=14))
    # Üst gövde: üç makara penceresi
    p.append(B("head", (0, 0.03, 1.20), (0.74, 0.54, 0.58), slot_red, bevel=0.05))
    p.append(B("frame", (0, -0.245, 1.20), (0.64, 0.03, 0.30), brass, bevel=0.012))
    p.append(B("reel", (0, -0.262, 1.20), (0.58, 0.012, 0.24), paper, bevel=0.004))
    for x in (-0.097, 0.097):
        p.append(B("div", (x, -0.27, 1.20), (0.014, 0.016, 0.24), brass, bevel=0.003))
    p += duck(-0.20, -0.275, 1.185, 0.62, butter) + duck(0.0, -0.275, 1.185, 0.62, butter)
    p += sock(0.185, 1.275, cloth_s, coral, 0.52, 0, y=-0.275)
    for x, m in ((-0.22, slot_cream), (0.0, slot_red), (0.22, slot_cream)):
        p.append(mw.cyl("btn", (x, -0.262, 0.985), 0.032, 0.03, m, rot=(90, 0, 0), verts=18, bevel=0.005))
    # Tepe levhası: ampul çerçeveli kemer, üstünde ördek
    p.append(mw.cyl("arch", (0, 0.0, 1.49), 0.30, 0.10, slot_red, rot=(90, 0, 0), verts=40, bevel=0.012))
    p.append(mw.cyl("archf", (0, -0.054, 1.49), 0.235, 0.012, slot_green, rot=(90, 0, 0), verts=40))
    for k in range(9):
        a = math.radians(12 + k * 19.5)
        p.append(mw.sphere("bulb", (0.268 * math.cos(a), -0.060, 1.49 + 0.268 * math.sin(a)), (0.042, 0.036, 0.042), warm, segs=10))
    p += duck(-0.01, -0.075, 1.56, 1.15, butter)
    # Kol
    p.append(mw.cyl("hub", (0.40, -0.02, 1.10), 0.06, 0.08, chrome, rot=(0, 90, 0), verts=20, bevel=0.008))
    p.append(pipe("arm", [(0.43, -0.02, 1.10), (0.45, -0.05, 1.22), (0.45, -0.08, 1.36), (0.45, -0.09, 1.50)], 0.014, chrome))
    p.append(mw.sphere("knob", (0.45, -0.09, 1.54), (0.095, 0.095, 0.095), slot_red, segs=18))
    # Bant yaması: elde yapılmış
    p.append(B("patch", (-0.25, -0.312, 0.80), (0.16, 0.006, 0.05), tape, bevel=0, rot=(0, 9, 0)))
    return "Casino_Slot", p


@asset
def casino_duck_race():
    # Ördek yarışı panosu: beş kulvar, beş ördek, bitişte damalı şerit. 1,8 x 1,1 m; köken ortası, arka y=0.
    p = [B("board", (0, -0.02, 0), (1.76, 0.04, 1.06), slot_green, bevel=0.006)]
    for z in (-0.54, 0.54):
        p.append(B("fr", (0, -0.03, z), (1.86, 0.07, 0.07), brass, bevel=0.012))
    for x in (-0.90, 0.90):
        p.append(B("fr", (x, -0.03, 0), (0.07, 0.07, 1.02), brass, bevel=0.012))
    ms = (butter, coral, sky, mint, white)
    for k in range(5):
        z = 0.39 - k * 0.195
        p.append(B("slot", (0, -0.043, z - 0.055), (1.62, 0.006, 0.014), rubber, bevel=0))
        if k:
            p.append(pipe("wave", [(-0.80 + 0.1 * j, -0.044, z + 0.10 + 0.010 * (-1) ** j) for j in range(16)], 0.004, sky))
        x = (0.32, -0.22, 0.55, 0.04, -0.52)[k]
        p += duck(x, -0.075, z, 0.92, ms[k])
        p.append(mw.cyl("peg", (x, -0.06, z - 0.055), 0.008, 0.05, chrome, rot=(90, 0, 0), verts=8))
        p.append(mw.cyl("no", (-0.80, -0.046, z), 0.052, 0.012, ms[k], rot=(90, 0, 0), verts=20))
        for j in range(k + 1):
            p.append(B("tick", (-0.80 + (j - k / 2) * 0.016, -0.054, z), (0.007, 0.004, 0.05), rubber, bevel=0))
    for i in range(2):
        for j in range(20):
            p.append(B("chk", (0.72 + i * 0.05, -0.044, 0.475 - j * 0.05), (0.05, 0.006, 0.05), white if (i + j) % 2 else rubber, bevel=0))
    p += duck(0.0, -0.04, 0.63, 1.3, butter)
    return "Casino_DuckRace", p


# ---------------- Çamaşırhanenin ortası (#182) ----------------
isle_cushion = M("Kit_IsleCushion", (0.90, 0.42, 0.36), rough=0.6)


@asset
def laundromat_island():
    # Bekleme adası: ortasında çamaşır taşan eski tambur, tepesinde nöbetçi ördek, çevresinde yuvarlak minder.
    # Çap 1,7 m (kilim 2,7 m), yükseklik 1,6 m. Köken zemin.
    p = [mw.cyl("rug", (0, 0, 0.005), 1.35, 0.010, bohca, verts=56)]
    p.append(mw.cyl("rug2", (0, 0, 0.007), 1.20, 0.012, cloth_w, verts=56))
    p.append(lathe("base", 0, 0, 0.0, [(0.74, 0), (0.74, 0.10), (0.78, 0.12), (0.78, 0.30)], wood_panel, n=48))
    p.append(mw.torus("kick", (0, 0, 0.115), 0.775, 0.012, brass))
    p.append(lathe("seat", 0, 0, 0.28, [(0.78, 0), (0.84, 0.03), (0.855, 0.09), (0.83, 0.15), (0.76, 0.175), (0.42, 0.16)], isle_cushion, n=48))
    for k in range(8):
        a = math.radians(k * 45 + 22.5)
        c_, s_ = math.cos(a), math.sin(a)
        p.append(pipe("seam", [(0.44 * c_, 0.44 * s_, 0.445), (0.62 * c_, 0.62 * s_, 0.452), (0.77 * c_, 0.77 * s_, 0.452), (0.856 * c_, 0.856 * s_, 0.37)], 0.007, butter, res=1))
        b = math.radians(k * 45)
        p.append(mw.sphere("btn", (0.62 * math.cos(b), 0.62 * math.sin(b), 0.452), (0.045, 0.045, 0.02), butter, segs=10))
    # Tambur: sırt dayanağı
    p.append(lathe("drum", 0, 0, 0.42, [(0.40, 0), (0.40, 0.60), (0.43, 0.63), (0.43, 0.67), (0.36, 0.67), (0.35, 0.56)], drum, n=40))
    for z in (0.52, 0.94):
        p.append(mw.torus("rib", (0, 0, z), 0.402, 0.012, chrome))
    for row in range(3):
        for k in range(14):
            a = 2 * math.pi * (k + 0.5 * (row % 2)) / 14
            p.append(mw.sphere("hole", (0.400 * math.cos(a), 0.400 * math.sin(a), 0.62 + row * 0.11), (0.034, 0.034, 0.034), rubber, segs=6))
    # Taşan çamaşır
    core = mw.sphere("core", (0, 0, 1.06), (0.70, 0.70, 0.34), white, segs=24)
    wall = mw.cyl("wall", (0, 0, 0.75), 0.45, 0.68, white, verts=32)
    cl = []
    for k, (m, size, rot) in enumerate(((cloth_s, (1.10, 1.0), 10), (cloth_y, (0.62, 0.55), 50), (cloth_p, (0.55, 0.62), -35))):
        c = R.cloth("spill%d" % k, ((0, 0), (0.17, -0.13), (-0.17, 0.12))[k] + (1.24 + 0.05 * k,), size, m, [core, wall] + cl, frames=44, height=0.03, res=22, stiffness=3, bend=0.03, rot=(0, 0, rot), seed=182 + k)
        cl.append(c)
    R.remove_colliders()
    drop([core, wall])
    p += cl
    # Nöbetçi ördek: ön -Y
    z, q = 1.235, 2.0
    p.append(mw.sphere("d_body", (0, 0.02, z + 0.075), (0.135 * q, 0.17 * q, 0.105 * q), duck_y, segs=24))
    p.append(mw.sphere("d_head", (0, -0.09, z + 0.225), (0.088 * q, 0.09 * q, 0.086 * q), duck_y, segs=22))
    p.append(mw.cone("d_tail", (0, 0.20, z + 0.12), 0.034 * q, 0.07 * q, duck_y, rot=(-52, 0, 0), verts=14))
    p.append(mw.sphere("d_beak", (0, -0.196, z + 0.21), (0.052 * q, 0.05 * q, 0.022 * q), duck_o, segs=14))
    for s_ in (-1, 1):
        p.append(mw.sphere("d_wing", (s_ * 0.118, 0.05, z + 0.075), (0.034 * q, 0.10 * q, 0.056 * q), duck_y, segs=14))
        p.append(mw.sphere("d_eye", (s_ * 0.054, -0.156, z + 0.257), (0.04, 0.028, 0.048), white, segs=10))
        p.append(mw.sphere("d_pupil", (s_ * 0.052, -0.170, z + 0.255), (0.022, 0.016, 0.026), rubber, segs=8))
    # Minderde unutulanlar: katlı havlular ve tek çorap
    p += folded(0.60, -0.20, 0.45, 0.24, 0.20, (cloth_w, mint, cloth_p), 9)
    return "Laundromat_Island", p


@asset
def ceiling_airer():
    # Tavana asılı ahşap çamaşır askısı: 1,9 x 0,6 m; köken tavana değen nokta, en alçak çamaşır -1,07 m.
    p = []
    for x in (-0.75, 0.75):
        p.append(mw.cyl("hook", (x, 0, -0.015), 0.045, 0.03, brass, verts=16, bevel=0.004))
        for y in (-0.27, 0.27):
            p.append(pipe("rope", [(x, 0, -0.03), (x, y, -0.52)], 0.006, cloth_w, res=1))
        p.append(B("arm", (x, 0, -0.53), (0.03, 0.62, 0.05), woodl, bevel=0.008))
    ys = (-0.27, -0.09, 0.09, 0.27)
    for y in ys:
        p.append(mw.cyl("slat", (0, y, -0.51), 0.014, 1.9, woodl, rot=(0, 90, 0), verts=10))
    shirt = [(-0.10, 0), (0.10, 0), (0.27, -0.06), (0.33, -0.20), (0.24, -0.24), (0.19, -0.17), (0.20, -0.52), (-0.20, -0.52), (-0.19, -0.17), (-0.24, -0.24), (-0.33, -0.20), (-0.27, -0.06)]
    for x, y, m, s_ in ((-0.45, ys[0], coral, 1.0), (0.38, ys[2], sky, 0.92)):
        p.append(outline("shirt", [(x + a * s_, -0.52 + b * s_) for a, b in shirt], y, 0.02, m, bevel=0.007))
        for d in (-0.07, 0.07):
            p.append(B("pin", (x + d, y, -0.505), (0.014, 0.05, 0.06), wood_panel, bevel=0.003))
    for x, y, w, h, m in ((0.45, ys[0], 0.50, 0.42, cloth_s), (-0.42, ys[2], 0.46, 0.50, cloth_y), (0.0, ys[3], 0.60, 0.36, cloth_p)):
        p.append(B("towel", (x, y, -0.51 - h / 2), (w, 0.034, h), m, bevel=0.012))
    for k, (x, m) in enumerate(((-0.62, mint), (-0.40, butter), (-0.10, cloth_s), (0.14, coral), (0.62, sky))):
        p += sock(x, -0.52, m, white if m is not cloth_s else coral, (1, -1)[k % 2] * 1.05, (-4, 3, 5, -3, 4)[k], y=ys[1])
    return "CeilingAirer", p


def main():
    os.makedirs(OUT, exist_ok=True)
    done = []
    # Fonksiyon adıyla istenirse (ör. bare_bulb) öbür eşyalar hiç kurulmaz: hepsi dakikalar sürüyor.
    by_function = bool(ONLY) and ONLY <= {fn.__name__ for fn in ASSETS}
    for fn in ASSETS:
        if by_function and fn.__name__ not in ONLY:
            continue
        mw.clear()
        name, parts = fn()
        if ONLY and not by_function and name not in ONLY:
            drop([o for o in parts if o.name in bpy.data.objects])
            continue
        o = mw.join(name, parts)
        mw.uv_meters(o)
        mw.export_fbx(o, os.path.join(OUT, name + ".fbx"))
        done.append(name)
        print("KIT", name, len(o.data.polygons), [round(v, 2) for v in o.dimensions])
    spec_path = os.path.join(HERE, "..", "kit_materials.json")
    specs = dict(mw.SPEC)
    if ONLY and os.path.exists(spec_path):
        # Kısmi üretim: kurulmayan eşyaların içinde tanımlanan malzemeler listeden düşmesin.
        with open(spec_path, encoding="utf-8") as f:
            for old in json.load(f)["materials"]:
                specs.setdefault(old["name"], old)
    with open(spec_path, "w", encoding="utf-8") as f:
        json.dump(
            {"materials": sorted(specs.values(), key=lambda s: s["name"])},
            f,
            indent=2,
        )
    print("KIT_DONE", len(done))


main()
