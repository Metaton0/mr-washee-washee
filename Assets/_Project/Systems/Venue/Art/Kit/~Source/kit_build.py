# Mr Washee Washee - Cozy eşya seti (#145). Onaylanan stil denemesindeki (diorama) eşyaları gerçek mekana
# yerleşecek ayrı modeller olarak üretir. Çalıştırma (Blender açık olmasa da):
#   blender -b --factory-startup -P kit_build.py                 (hepsi)
#   blender -b --factory-startup -P kit_build.py -- bare_bulb    (yalnızca o fonksiyonun eşyası, hızlı)
# Çıktı: ../Models/<Ad>.fbx ve ../kit_materials.json. Kurallar: köken eşyanın zemine değen merkezi, ön yüz -Y
# (duvar eşyasında arka yüz y=0, tavan eşyasında köken tavana değen nokta). Unity tarafı: Editor/CozyKitSetup.cs.
import bpy, sys, os, math, random, types, json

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
