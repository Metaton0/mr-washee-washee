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

# ---------------- Eşya işçiliği malzemeleri (#191)
# "plaster" deseni damar yönünde uzatılınca (UV_K) sakin, ince ahşap damarı verir; fotoğraflı "wood" açık renkte kaba çizgi yapıyordu.
grain_honey = M("Kit_GrainHoney", (0.91, 0.66, 0.40), rough=0.5, kind="plaster", color2=(0.74, 0.47, 0.25))
grain_oak = M("Kit_GrainOak", (0.62, 0.37, 0.20), rough=0.5, kind="plaster", color2=(0.42, 0.22, 0.11))
enamel_old = M("Kit_EnamelOld", (0.95, 0.90, 0.74), rough=0.45, kind="plaster", color2=(0.87, 0.76, 0.53))
plastic_aged = M("Kit_PlasticAged", (0.91, 0.87, 0.79), rough=0.55, kind="plaster", color2=(0.79, 0.71, 0.59))
karton = M("Kit_Carton", (0.80, 0.60, 0.40), rough=0.85, kind="plaster", color2=(0.70, 0.50, 0.32))
stoneware = M("Kit_Stoneware", (0.99, 0.94, 0.83), rough=0.3, kind="plaster", color2=(0.92, 0.82, 0.66))
mw.UV_K.update({
    "Kit_GrainHoney": (7.0, 0.8, True), "Kit_GrainOak": (8.0, 0.9, True), "Kit_WoodDark": (1.7, 1.0, True),
    "Kit_WoodLight": (2.2, 1.0, True), "Kit_WoodPanel": (2.2, 1.0, True), "Kit_EnamelOld": (0.9, 0.9, None),
    "Kit_PlasticAged": (1.6, 1.6, None), "Kit_Carton": (3.0, 3.0, None), "Kit_Stoneware": (22.0, 22.0, None), "Kit_Cardboard": (16.0, 16.0, None),
    "Kit_Chipboard": (7.0, 7.0, None), "Kit_Rust": (5.0, 5.0, None), "Kit_Cork": (3.0, 3.0, None), "Kit_Velvet": (0.35, 0.35, None),
    "Kit_FeltRich": (1.0, 1.0, None), "Kit_FeltCheap": (1.0, 1.0, None), "Kit_ClothWhite": (6.0, 6.0, None),
    "Kit_ClothPink": (3.0, 3.0, None), "Kit_ClothYellow": (3.0, 3.0, None), "Kit_ClothStripe": (2.0, 2.0, None),
})
# Damar/ölçek düzenli UV alan eşyalar (fonksiyon adı).
ISCILIK = set("""_w _d washer_old dryer_old washer_plain dryer_plain counter counter_old counter_plain table_plastic table_wood
table_cozy table_rim chair_folding chair_wood chair_cozy dev_chips bar_glass bar_drink dev_card dev_deck dev_plate dev_borek dev_borek_paper dev_money
dev_carton dev_package pendant casino_lamp bare_bulb fluorescent chandelier wall_sconce painting wall_clock corkboard poster_sun
bunting plant hanging_plant palm velvet_rope drink_cart leak_bucket bar_stool bar_pendant trash_bin laundromat_island""".split())
# Yaprak biçimleri: (boyca konum, en oranı, kenarın geri kayması)
OVAL = ((0, 0.0, 0), (0.16, 0.62, 0), (0.38, 1.0, 0), (0.62, 0.88, 0), (0.84, 0.48, 0), (1, 0.0, 0))
KALP = ((0, 0.0, 0), (0.06, 0.62, -0.14), (0.24, 1.0, -0.06), (0.48, 0.86, 0), (0.74, 0.50, 0), (1, 0.0, 0))
SERIT = ((0, 0.25, 0), (0.35, 1.0, 0), (1, 0.0, 0))
# ---------------- /Eşya işçiliği malzemeleri (#191)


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


def laundry(x, y, z, w, h, mats, seed):
    """Kapağın arkasındaki çamaşır: kıvrımlı, üst üste binen topaklar."""
    rnd, p = random.Random(seed), []
    for k, (u, v, s_) in enumerate(((-0.27, 0.02, 0.62), (0.26, -0.04, 0.60), (0.0, 0.30, 0.56), (0.02, -0.18, 0.66))):
        n, m_, vs, fs = 12, 7, [], []
        sd = seed + k * 3.1
        rx = rnd.uniform(-0.5, 0.5)
        for i in range(m_ + 1):
            t = math.pi * i / m_
            for j in range(n):
                a = 2 * math.pi * j / n
                d = Vector((math.sin(t) * math.cos(a), -math.cos(t), math.sin(t) * math.sin(a)))
                fold = 1 + 0.20 * math.sin(5 * (d.x * math.cos(rx) + d.z * math.sin(rx)) + sd) + 0.15 * mw.fbm(d, 2.2, sd)
                vs.append((x + (u + d.x * s_ * 0.5 * fold) * w, y + (0.012 * (k == 3)) * -1 + d.y * 0.055 * fold, z + (v + d.z * s_ * 0.42 * fold) * h))
        for i in range(m_):
            for j in range(n):
                fs.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
        p.append(mw.raw("cloth", vs, fs, mats[k % len(mats)], 180, fix=True))
    return p


def makine_kapak(p, dz, Ro, ring, trim, inner, dark, glass_, soft_ring):
    """Kapak: profilli halka, iç bilezik, bombeli cam; arkada delikli tambur."""
    f = (0, -0.32, dz)
    n = 36
    if soft_ring:
        prof = [(Ro - 0.002, -0.004), (Ro, 0.012), (Ro - 0.006, 0.027), (Ro - 0.021, 0.036), (Ro - 0.040, 0.034), (Ro - 0.053, 0.022), (Ro - 0.056, 0.006)]
        p.append(mw.spin("trim", f, [(Ro + 0.009, -0.004), (Ro + 0.009, 0.006), (Ro + 0.005, 0.010), (Ro - 0.002, 0.010)], trim, n, "y"))
    else:
        prof = [(Ro, -0.004), (Ro, 0.018), (Ro - 0.004, 0.023), (Ro - 0.030, 0.030), (Ro - 0.036, 0.029), (Ro - 0.040, 0.022), (Ro - 0.056, 0.006)]
    p.append(mw.spin("ring", f, prof, ring, n, "y", ang=50 if soft_ring else 28))
    ri = Ro - 0.056
    p.append(mw.spin("lip", f, [(ri + 0.004, 0.008), (ri - 0.003, 0.015), (ri - 0.010, 0.010), (ri - 0.011, -0.010)], trim, n, "y", ang=60))
    p.append(mw.spin("glass", f, [(ri - 0.009, 0.006), (ri * 0.72, 0.017), (ri * 0.36, 0.023), (0, 0.025)], glass_, 24, "y", ang=80))
    # Tambur içi
    p.append(mw.spin("tub", f, [(ri - 0.006, 0.004), (ri + 0.012, -0.030), (ri + 0.012, -0.235), (ri - 0.012, -0.255), (0, -0.262)], inner, 24, "y", ang=50))
    return ri


def delikler(p, dz, ri, m, dense=True):
    for r, c in ((0.030, 6), (0.062, 12), (0.094, 18), (0.126, 24))[: 4 if dense else 2]:
        for k in range(c):
            a = 2 * math.pi * k / c + r * 9
            p.append(mw.disc("del", (r * math.cos(a), -0.32 + 0.2555, dz + r * math.sin(a)), 0.0085, m, 5, "y"))
    for q in range(3):
        a = math.radians(90 + 120 * q)
        o = mw.rr("kanat", (0, 0, 0), [(0.052, 0.19, 0.012, 0), (0.026, 0.18, 0.012, 0.030), (0.012, 0.17, 0.005, 0.034)], steel if m is rust else chrome, s=1)
        o.rotation_euler = (0, math.radians(120 * q), 0)
        o.location = (-(ri + 0.014) * math.sin(math.radians(120 * q)), -0.32 + 0.14, dz - (ri + 0.014) * math.cos(math.radians(120 * q)))
        p.append(o)


def dugme(p, x, z, y, m, mark, tick, ang, r=0.027, tilt=0.0):
    """Çevrilen düğme: etekli gövde, parmak çıkıntısı, çevresinde derece çizgileri."""
    p.append(mw.spin("knob", (x, y, z), [(r + 0.004, 0), (r + 0.004, 0.004), (r, 0.007), (r * 0.94, 0.016), (r * 0.82, 0.020), (0, 0.020)], m, 18, "y", rot=(tilt, 0, 0), ang=40))
    p.append(mw.cb("fin", (x, y - 0.021, z), (r * 0.42, 0.012, r * 1.75), m, 0.003, rot=(tilt, ang, 0)))
    c, s_ = math.sin(math.radians(ang)), math.cos(math.radians(ang))
    p.append(mw.tile("mark", (x + c * r * 0.5, y - 0.0275, z + s_ * r * 0.5), 0.0035, r * 0.75, mark, rot=(tilt, ang, 0)))
    for k in range(7):
        a = math.radians(-120 + 40 * k)
        p.append(mw.tile("tick", (x + math.sin(a) * (r + 0.013), y - 0.0006, z + math.cos(a) * (r + 0.013)), 0.0028, 0.0075 if k % 3 == 0 else 0.005, tick, rot=(0, math.degrees(a), 0)))


def makine_kol(p, x, dz, m, y=-0.3565):
    """Kapak kolu: iki yuvada dik tutamak."""
    p.append(mw.rr("handle", (x, y, dz), [(0.020, 0.104, 0.010, 0.006), (0.027, 0.112, 0.0134, 0.014), (0.027, 0.112, 0.0134, 0.024), (0.018, 0.102, 0.009, 0.0300)], m, s=3, axis="y"))
    for s_ in (-1, 1):
        p.append(mw.cb("post", (x, y + 0.002, dz + s_ * 0.042), (0.031, 0.044, 0.020), m, 0.005))


def izgara(p, z, w, h, frame, slot, n=4):
    """Kurutucunun hava ızgarası: yuvarlak çerçeve, içinde eğik lameller."""
    p.append(mw.sweep("vframe", mw.rrect(w, h, 0.014, 3), [(-0.004, -0.004), (-0.004, 0.006), (0.0, 0.009), (0.006, 0.007), (0.008, -0.004)], frame, plane="xz", loc=(0, -0.32, z)))
    p.append(mw.puck("vback", (0, -0.32, z), w - 0.004, h - 0.004, 0.0012, 0.012, slot, 0.0004, 2, "y", steps=1))
    for k in range(n):
        p.append(mw.cb("vent", (0, -0.3235, z + (k - (n - 1) / 2) * (h - 0.012) / n), (w - 0.012, 0.005, (h - 0.012) / n * 0.52), frame, 0.0018, rot=(24, 0, 0)))


def machine(dryer, acc, inside, body=None, level=3):
    """Çamaşır (altta) / kurutma (üstte) makinesi, 0,64 x 0,64 x 0,90 m. level 3: yuvarlak gövde, renkli halka ve kuşak;
    level 2: köşeli sac kasa, ayrı üst tabla, çelik halka. Yıkamada deterjan çekmecesi, kurutucuda alt ızgara ayırt eder."""
    body = body or white
    p, W, H, f = [], 0.64, 0.9, -0.32
    cozy = level == 3
    dz, Ro = (0.435, 0.222) if not dryer else (0.468, 0.226)
    ri = Ro - 0.056
    metal = chrome if cozy else steel
    dark = rubber
    if cozy:
        R0, tp = 0.085, [(0.058 * (1 - math.cos(a)), 0.058 * math.sin(a)) for a in (math.pi / 2 * k / 4 for k in range(5))]
        rings = [(W - 0.006, W - 0.006, R0, 0.09)] + [(W - 0.006 - 2 * i, W - 0.006 - 2 * i, R0 - i * 0.7, H - 0.058 + h) for i, h in tp]
        o = mw.rr("body", (0, 0, 0), rings, body, s=5, ang=60)
        o = mw.hole(o, mw.spin("cut", (0, f, dz), [(0, -0.29), (ri + 0.006, -0.29), (ri + 0.006, 0.05), (0, 0.05)], body, 36, "y"))
        p.append(o)
        # Renkli etek kuşağı
        p.append(mw.rr("skirt", (0, 0, 0), [(W - 0.05, W - 0.05, R0 - 0.02, 0.030), (W - 0.014, W - 0.014, R0, 0.034), (W, W, R0 + 0.003, 0.044), (W, W, R0 + 0.003, 0.094), (W - 0.010, W - 0.010, R0, 0.101)], acc, s=5, caps=(True, False)))
        for sx in (-1, 1):
            for sy in (-1, 1):
                p.append(mw.spin("foot", (sx * 0.235, sy * 0.235, 0), [(0.030, 0), (0.034, 0.004), (0.034, 0.014), (0.022, 0.020), (0.018, 0.034)], metal, 12))
        pw, ph, pz = 0.530, 0.118, 0.795
        p.append(mw.puck("panel", (0, f + 0.0032, pz), pw, ph, 0.0145, 0.022, acc, 0.005, 3, "y"))
        py = f + 0.0032 - 0.0145
    else:
        o = mw.gbox("body", (0, 0, (0.040 + 0.852) / 2), (W, W, 0.812), body, 0.012, 2)
        o = mw.hole(o, mw.spin("cut", (0, f, dz), [(0, -0.29), (ri + 0.006, -0.29), (ri + 0.006, 0.05), (0, 0.05)], body, 36, "y"))
        p.append(o)
        p.append(mw.gbox("lid", (0, 0, 0.8785), (W, W, 0.043), body, 0.012, 2))
        p.append(mw.cb("seam", (0, 0, 0.8545), (W - 0.016, W - 0.016, 0.010), dark, 0))
        for sx in (-1, 1):
            for sy in (-1, 1):
                p.append(mw.spin("foot", (sx * 0.262, sy * 0.262, 0), [(0.030, 0), (0.030, 0.026), (0.018, 0.030), (0.018, 0.042)], dark, 10))
        pw, ph, pz = 0.606, 0.112, 0.786
        p.append(mw.puck("panel", (0, f, pz), pw, ph, 0.007, 0.007, body, 0.003, 2, "y", steps=1))
        py = f - 0.007
    if not dryer:
        # Deterjan çekmecesi: panelin solunda, oyuk tutamaklı ayrı kapak
        dx, dw = (-0.158, 0.186) if cozy else (-0.196, 0.196)
        p.append(mw.puck("drawer", (dx, py, pz), dw, ph - 0.024, 0.009, 0.014 if cozy else 0.006, acc if cozy else body, 0.004, 3, "y"))
        p.append(mw.puck("grip", (dx, py - 0.0085, pz), dw * 0.56, 0.030, 0.0012, 0.010, metal, 0.0005, 2, "y", steps=1))
        p.append(mw.rr("pull", (dx, py - 0.0085, pz + 0.009), [(dw * 0.60, 0.012, 0.005, 0), (dw * 0.60, 0.014, 0.006, 0.010), (dw * 0.56, 0.008, 0.004, 0.0145)], white if cozy else body, s=2, axis="y"))
        if not cozy:
            p.append(mw.tile("split", (dx + dw / 2 + 0.012, py - 0.0006, pz), 0.0035, ph - 0.012, dark))
    else:
        # Kurutucuda çekmece yok: düz panelde program ışıkları ve filtre kapağı dikişi
        for k in range(3):
            p.append(mw.spin("led", (-0.215 + 0.034 * k, py, pz), [(0.0075, 0), (0.0075, 0.003), (0.0045, 0.005), (0, 0.005)], metal, 10, "y"))
    kx = (0.095, 0.195) if cozy else (0.120, 0.226)
    for k, x in enumerate(kx):
        dugme(p, x, pz, py, white if cozy else metal, metal if cozy else dark, white if cozy else dark, (-35, 40)[k])
    p.append(mw.spin("led", (kx[0] - 0.062, py, pz), [(0.006, 0), (0.006, 0.003), (0.0035, 0.0045), (0, 0.0045)], metal, 10, "y"))
    makine_kapak(p, dz, Ro, acc if cozy else metal, metal, metal, dark, glass, cozy)
    makine_kol(p, Ro + 0.004, dz, metal)
    # Menteşe
    p.append(mw.cb("hinge", (-Ro + 0.004, f - 0.012, dz), (0.020, 0.026, 0.070), metal, 0.006))
    if not dryer:
        p += laundry(0, f + 0.070, dz - ri * 0.30, ri * 1.75, ri * 1.45, (inside, white, inside, acc if cozy else white), 3)
    else:
        delikler(p, dz, ri, dark)
        izgara(p, 0.158 if cozy else 0.130, 0.40 if cozy else 0.44, 0.088, acc if cozy else body, dark)
    return p


for _i, (_n, _a) in enumerate(ACCENTS.items()):

    def _w(n=_n, a=_a, i=_i):
        return "Washer_" + n, machine(False, a, [cloth_p, cloth_s, cloth_y, cloth_p][i])

    def _d(n=_n, a=_a):
        return "Dryer_" + n, machine(True, a, None)

    asset(_w)
    asset(_d)


# ---------------- Tezgah (2,6 m; gerçek tezgahın ölçüsü) ----------------
def bant(p, loc, L, w, m, rot, seed=0, n=8, plane="y"):
    """Düz yüzeye yapışmış bant: buruşuk, uçları yırtık."""
    vs, fs = [], []
    for k in range(n + 1):
        u = (k / n - 0.5) * L
        for v in (-1, 0, 1):
            e = 0.12 * w * (1 + v * (k == n) - v * (k == 0)) * mw.fbm((v * 2.3, k, seed), 1.7, 2) * 4 if k in (0, n) else 0
            x, y, h = u + e, v * w / 2 * (1 + 0.04 * math.sin(k * 2.1 + v + seed)), 0.0016 + 0.0012 * math.sin(k * 2.7 + v * 1.3 + seed)
            vs.append((x, -h, y) if plane == "y" else (x, y, h))
    for k in range(n):
        for v in range(2):
            fs.append((k * 3 + v, (k + 1) * 3 + v, (k + 1) * 3 + v + 1, k * 3 + v + 1))
    p.append(mw.raw("tape", vs, fs, m, 25, loc, rot))


def kupa(p, x, y, z, m, r=0.042, h=0.098, yaw=30):
    """Küçük kulplu kupa (tezgâh süsü)."""
    p.append(mw.spin("mug", (x, y, z), [(0, 0.0), (r * 0.86, 0), (r * 0.95, 0.004), (r, 0.016), (r, h - 0.003), (r - 0.0015, h), (r - 0.005, h), (r - 0.006, h - 0.006), (r - 0.007, 0.010), (0, 0.008)], m, 18, ang=50))
    o = mw.rod("mughandle", [(r - 0.003, 0, h * 0.80), (r + 0.020, 0, h * 0.82), (r + 0.030, 0, h * 0.55), (r + 0.020, 0, h * 0.26), (r - 0.003, 0, h * 0.22)], 0.0055, m, n=6, sub=2, caps=False)
    o.location, o.rotation_euler = (x, y, z), (0, 0, math.radians(yaw))
    p.append(o)


def zil(p, x, y, z, base):
    """Tezgâh zili: basamaklı taban, kubbe, düğme."""
    p.append(mw.spin("bell_b", (x, y, z), [(0.056, 0), (0.056, 0.010), (0.051, 0.016), (0.044, 0.018), (0, 0.018)], base, 20))
    p.append(mw.spin("bell", (x, y, z + 0.020), [(0.046, 0), (0.048, 0.002), (0.046, 0.012), (0.036, 0.030), (0.020, 0.040), (0.007, 0.043), (0.005, 0.045), (0.005, 0.054), (0.010, 0.056), (0.010, 0.061), (0, 0.0635)], chrome, 20, ang=45))


@asset
def counter():
    # Cozy: çerçeveli altı meşe pano, yuvarlak köşe dikmeleri, kalın laminat tabla, mercan süpürgelik. Çalışan tarafı da panolu.
    L, D, H = 2.6, 0.7, 1.06
    p = [mw.cb("c_core", (0, 0, 0.58), (L - 0.06, D - 0.06, 0.94), grain_honey, 0)]
    p.append(mw.rr("c_kick", (0, 0, 0), [(L - 0.03, D - 0.03, 0.05, 0), (L - 0.03, D - 0.03, 0.05, 0.094), (L - 0.045, D - 0.045, 0.045, 0.104)], coral, s=3, caps=(True, False)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mw.rr("c_post", (sx * (L / 2 - 0.05), sy * (D / 2 - 0.05), 0), [(0.1, 0.1, 0.046, 0.102), (0.1, 0.1, 0.046, H)], grain_honey, s=3, caps=(False, False)))

    def cephe(n, sy):
        w = (L - 0.2) / n
        y = sy * (D / 2 - 0.018)
        for z, h in ((0.155, 0.10), (1.012, 0.096)):
            p.append(mw.cb("c_rail", (0, y, z), (L - 0.18, 0.030, h), grain_honey, 0.004))
        for k in range(1, n):
            p.append(mw.cb("c_stile", (-L / 2 + 0.1 + k * w, y, 0.585), (0.074, 0.028, 0.775), grain_honey, 0.004))
        for k in range(n):
            a = -L / 2 + 0.1 + k * w + (0.037 if k else 0.0)
            b = -L / 2 + 0.1 + (k + 1) * w - (0.037 if k < n - 1 else 0.0)
            pano((a + b) / 2, y, b - a, sy)

    def pano(x, y, w, sy, side=False):
        h, z = 0.76, 0.584
        o = mw.sweep("c_mould", mw.mitre([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]), [(0.001, -0.012), (0.001, 0.015), (-0.006, 0.0205), (-0.013, 0.016), (-0.019, 0.007), (-0.026, 0.003), (-0.026, -0.012)], grain_honey, plane="xz")
        f = mw.cb("c_field", (0, 0, 0), (w - 0.105, 0.016, h - 0.105), grain_honey, 0.0075)
        for q in (o, f):
            q.location = (x, y, z)
            q.rotation_euler = (0, 0, side if side else (0 if sy < 0 else math.pi))
            p.append(q)

    cephe(6, -1)
    cephe(3, 1)
    for sx in (-1, 1):
        x = sx * (L / 2 - 0.018)
        for z, h in ((0.155, 0.10), (1.012, 0.096)):
            p.append(mw.cb("c_rail", (x, 0, z), (0.030, D - 0.18, h), grain_honey, 0.004))
        pano(x, 0, D - 0.2, 1, side=sx * math.pi / 2)
    W2, D2 = L + 0.15, D + 0.15
    p.append(mw.rr("c_top", (0, -0.03, H), [(W2 - 0.024, D2 - 0.024, 0.060, 0), (W2 - 0.006, D2 - 0.006, 0.069, 0.005), (W2, D2, 0.072, 0.016), (W2, D2, 0.072, 0.036), (W2 - 0.006, D2 - 0.006, 0.069, 0.047), (W2 - 0.020, D2 - 0.020, 0.062, 0.0535), (W2 - 0.044, D2 - 0.044, 0.050, 0.055)], lam, s=5, ang=60))
    # uçlarda süs: zil, kupa, bozuk para kavanozu, defter (ortası oyun düğmelerine boş kalır)
    T = H + 0.055
    zil(p, -1.15, -0.15, T, coral)
    kupa(p, -1.0, 0.12, T, butter, yaw=-30)
    p.append(mw.spin("jar", (1.15, -0.1, T), [(0.050, 0), (0.058, 0.004), (0.061, 0.014), (0.061, 0.118), (0.054, 0.134), (0.048, 0.140), (0.048, 0.150)], glass, 20, ang=60))
    p.append(mw.spin("jar_lid", (1.15, -0.1, T + 0.146), [(0.050, 0), (0.053, 0.002), (0.053, 0.018), (0.050, 0.022), (0, 0.024)], chrome, 20))
    random.seed(6)
    p.append(mw.spin("pile", (1.15, -0.1, T + 0.003), [(0.046, 0), (0.054, 0.010), (0.055, 0.045), (0.040, 0.060), (0, 0.068)], butter, 14))
    for q in range(22):
        a, up = q * 2.4, q >= 15
        r, h = (0.012 + 0.011 * (q % 3), 0.0665 - 0.0035 * (q % 3)) if up else (0.0555, 0.010 + 0.012 * (q % 5))
        rot = (random.uniform(-14, 14), random.uniform(-14, 14), 0) if up else (90, 0, math.degrees(a) + 90)
        p.append(mw.spin("coin", (1.15 + r * math.cos(a), -0.1 + r * math.sin(a), T + h + 0.010), [(0.0125, 0), (0.0125, 0.003), (0, 0.003)], chrome if q % 3 else butter, 10, rot=rot))
    p.append(mw.cb("ledger", (1.0, 0.18, T + 0.004), (0.30, 0.215, 0.005), coral, 0.0018, rot=(0, 0, 8)))
    p.append(mw.cb("pages", (1.002, 0.18, T + 0.0155), (0.288, 0.203, 0.020), lam, 0.0012, rot=(0, 0, 8)))
    p.append(mw.cb("cover", (1.0, 0.18, T + 0.0275), (0.30, 0.215, 0.005), coral, 0.0018, rot=(0, 0, 8)))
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
def saksi(p, r, h, m, toprak, n=24):
    """Bileziği ve iç duvarı olan saksı."""
    p.append(mw.spin("pot", (0, 0, 0), [(0, 0.0), (r * 0.70, 0), (r * 0.73, 0.008), (r * 0.90, h * 0.76), (r * 0.91, h * 0.79), (r * 0.985, h * 0.80), (r, h * 0.83), (r, h * 0.97), (r * 0.975, h), (r * 0.93, h), (r * 0.91, h * 0.98), (r * 0.89, h * 0.90)], m, n, ang=40))
    o = mw.spin("soil", (0, 0, 0), [(r * 0.90, h * 0.915), (r * 0.6, h * 0.93), (r * 0.25, h * 0.95), (0, h * 0.955)], toprak, 14, ang=60)
    p.append(o)


@asset
def plant():
    # Deve tabanı benzeri saksı bitkisi: yaylanan saplar, kalp yapraklar, bilezikli toprak saksı.
    rnd = random.Random(7)
    p, tac = [], []
    saksi(p, 0.2, 0.4, terracotta, card)
    vs, fs = [], []
    for k in range(22):
        yaw = k * 137.5
        u = (k + 0.5) / 22
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        out, z = 0.23 - 0.17 * u + 0.03 * rnd.random(), 0.52 + 0.74 * u ** 0.85
        b = 0.035 + 0.05 * (1 - u)
        tac.append(mw.rod("stem", [(b * c, b * s, 0.37), ((b + out * 0.25) * c, (b + out * 0.25) * s, 0.37 + (z - 0.37) * 0.55), ((b + out) * c * 0.8, (b + out) * s * 0.8, z)], [0.0085, 0.0070, 0.0050], leaf, n=5, sub=3, caps=False))
        L = 0.36 - 0.10 * u + rnd.uniform(-0.02, 0.02)
        yaprak(vs, fs, ((b + out) * c * 0.8, (b + out) * s * 0.8, z), yaw + rnd.uniform(-22, 22), 8 + 40 * u, L, L * 0.78, KALP, 58, 0.18, rnd.uniform(-22, 22))
    tac.append(mw.raw("leaves", vs, fs, leaf, 70))
    sigdir(tac, (-0.3268, -0.365), (0.3433, 0.2415), 0.40, 1.3864)
    return "PottedPlant", p + tac


@asset
def hanging_plant():
    # Köken tavanda; üç ipli askıda saksı, kenarından sarkan sarmaşık.
    rnd = random.Random(4)
    p, tac = [], []
    p.append(mw.spin("rose", (0, 0, 0), [(0.004, -0.020), (0.016, -0.016), (0.022, -0.004), (0.022, 0)], white, 12))
    p.append(mw.rod("cord", [(0, 0, -0.015), (0, 0, -0.34)], 0.004, white, n=6))
    p.append(mw.spin("knot", (0, 0, -0.34), [(0, -0.012), (0.009, -0.006), (0.009, 0.006), (0, 0.012)], white, 8, ang=80))
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.5
        c, s = math.cos(a), math.sin(a)
        p.append(mw.rod("cord", [(0, 0, -0.34), (0.146 * c, 0.146 * s, -0.61), (0.128 * c, 0.128 * s, -0.70), (0.070 * c, 0.070 * s, -0.795), (0, 0, -0.812)], 0.0030, white, n=5))
    p.append(mw.spin("pot", (0, 0, 0), [(0, -0.790), (0.078, -0.790), (0.090, -0.782), (0.122, -0.690), (0.132, -0.640), (0.140, -0.636), (0.140, -0.606), (0.134, -0.600), (0.127, -0.606), (0.124, -0.630)], white, 24, ang=45))
    p.append(mw.spin("soil", (0, 0, 0), [(0.126, -0.622), (0, -0.612)], leaf, 12))
    vs, fs = [], []
    for k in range(9):
        a0 = 40 * k + rnd.uniform(-8, 8)
        L = (0.62, 0.36, 0.50, 0.28, 0.58, 0.33, 0.46, 0.30, 0.54)[k]
        a = math.radians(a0)
        pts = [(0.07 * math.cos(a), 0.07 * math.sin(a), -0.615), (0.125 * math.cos(a), 0.125 * math.sin(a), -0.580)]
        m = 4
        for q in range(1, m + 1):
            b = a + 0.10 * math.sin(q * 1.9 + k)
            r = 0.158 + 0.008 * math.sin(q * 2.3 + k)
            pts.append((r * math.cos(b), r * math.sin(b), -0.60 - L * q / m))
        cv = mw.curve(pts, 2)
        tac.append(mw.rod("vine", cv, 0.0028, leaf, n=3, caps=False))
        for i, v in enumerate(cv[2::2] if L < 0.4 else cv[3:]):
            yan = 70 if i % 2 else -70
            yaprak(vs, fs, v, a0 + yan * rnd.uniform(0.5, 1), -8, rnd.uniform(0.052, 0.072), 0.055, KALP, 62, 0.25, rnd.uniform(-20, 20))
    for k in range(14):
        a = math.radians(k * 137.5)
        r = 0.02 + 0.075 * (k / 14)
        yaprak(vs, fs, (r * math.cos(a), r * math.sin(a), -0.612), math.degrees(a), 70 - 40 * k / 14, 0.105, 0.070, KALP, 75, 0.25)
    tac.append(mw.raw("leaves", vs, fs, leaf, 70))
    sigdir(tac, (-0.19, -0.1827), (0.19, 0.1827), -0.60, -1.265)
    return "HangingPlant", p + tac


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
    # Trapez reflektörlü armatür: uç kapakları, duylar ve iki tüp.
    lamba = bpy.data.materials["Kit_EmitTube"]
    d = [(-0.130, 0.0), (-0.130, -0.010), (-0.088, -0.050), (-0.030, -0.053), (0.0, -0.040), (0.030, -0.053), (0.088, -0.050), (0.130, -0.010), (0.130, 0.0)]
    p = [mw.sweep("fix", mw.mitre([(-0.628, 0), (0.628, 0)], False), d, white, closed=False, ang=20)]
    for sx in (-1, 1):
        p.append(mw.sweep("cap", mw.mitre(sorted([(sx * 0.650, 0), (sx * 0.624, 0)]), False), [(-0.130, 0), (-0.130, -0.014), (-0.094, -0.056), (0.094, -0.056), (0.130, -0.014), (0.130, 0)], white, closed=False, ang=20))
        for dy in (-0.05, 0.05):
            p.append(mw.cb("sock", (sx * 0.617, dy, -0.069), (0.016, 0.034, 0.040), white, 0.004))
            p.append(mw.spin("ferrule", (sx * 0.609, dy, -0.075), [(0.0182, 0), (0.0182, 0.024), (0.0168, 0.026)], chrome, 12, rot=(0, -90 * sx, 0)))
    for dy in (-0.05, 0.05):
        p.append(mw.rod("tube", [(-0.590, dy, -0.075), (0.590, dy, -0.075)], 0.0172, lamba, n=12, caps=False))
    p.append(mw.rod("chain", [(0.45, 0.0, -0.045), (0.45, 0.0, -0.090)], 0.0016, chrome, n=4))
    return "FluorescentLight", p


def sigdir(objs, lo, hi, z0, zt):
    """Parçaları verilen kutuya oturtur: x/y merkezden iki yana ayrı, z z0'dan zt'ye doğru ölçeklenir (bitki tacı)."""
    vs = [v for o in objs for v in o.data.vertices]
    k = [(lo[i] / min(v.co[i] for v in vs), hi[i] / max(v.co[i] for v in vs)) for i in (0, 1)]
    e = max if zt > z0 else min
    kz = (zt - z0) / (e(v.co.z for v in vs) - z0)
    for v in vs:
        v.co.x *= k[0][v.co.x > 0]
        v.co.y *= k[1][v.co.y > 0]
        if (v.co.z - z0) * (zt - z0) > 0:
            v.co.z = z0 + (v.co.z - z0) * kz
    for o in objs:
        mw.soft(o, 70)


def yaprak(vs, fs, base, yaw, pitch, L, W, shape=OVAL, droop=60.0, fold=0.25, roll=0.0):
    """İki yüzlü yaprak ekler: orta damarda V katlı, ucu sarkar. Açılar derece."""
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    cr, sr = math.cos(math.radians(roll)), math.sin(math.radians(roll))
    x = z = t0 = 0.0
    rows, kal = [], []
    for t, w, back in shape:
        a = math.radians(pitch - droop * (t + t0) / 2)
        x, z, t0 = x + (t - t0) * L * math.cos(a), z + (t - t0) * L * math.sin(a), t
        row, nrm = [], (-math.sin(a) * c, -math.sin(a) * s, math.cos(a))
        for sd in (-1, 0, 1):
            y, u = sd * w * W / 2, abs(sd) * w * W / 2 * fold
            y, u = y * cr - u * sr, y * sr + u * cr
            xx = x + (back * L * abs(sd)) * math.cos(a) - u * math.sin(a)
            zz = z + (back * L * abs(sd)) * math.sin(a) + u * math.cos(a)
            row.append((base[0] + xx * c - y * s, base[1] + xx * s + y * c, base[2] + zz))
        rows.append(row)
        kal.append(nrm)
    for side in (0, 1):
        k = len(vs)
        for r, nn in zip(rows, kal):
            vs += [tuple(p[i] - 0.0012 * side * nn[i] for i in range(3)) for p in r]
        for i in range(len(rows) - 1):
            for j in (0, 1):
                f = [k + i * 3 + j, k + (i + 1) * 3 + j, k + (i + 1) * 3 + j + 1, k + i * 3 + j + 1]
                q = []
                for v in f:
                    if all((Vector(vs[v]) - Vector(vs[u])).length > 1e-6 for u in q):
                        q.append(v)
                fs.append(tuple(q[::-1] if side else q))


def ampul(p, x, y, top, r, h, m, n=12):
    """Armut biçimli ampul: boynu yukarıda, z=top."""
    zc = top - h + r
    prof = [(r * math.cos(math.radians(a)), zc + r * math.sin(math.radians(a))) for a in (-90, -62, -34, -6, 22, 46)]
    p.append(mw.spin("bulb", (x, y, 0), prof + [(r * 0.40, top - (h - 2 * r) * 0.3 if h > 2 * r else top - 0.01), (r * 0.36, top)], m, n, ang=80))


def abajur(p, dis, m, ic, n=28, kal=0.004):
    """Çift yüzlü abajur: dis kesiti kenardan tepeye; iç yüz ayrı malzeme."""
    p.append(mw.spin("shade", (0, 0, 0), dis, m, n, ang=45))
    p.append(mw.spin("inner", (0, 0, 0), [(max(0.0, r - kal), z - kal * 0.4) for r, z in reversed(dis)] + [dis[0]], ic, n, ang=60))


@asset
def pendant():
    # Kubbe abajurlu sarkıt; içi beyaz emaye, ampul görünür.
    p = [mw.spin("rose", (0, 0, 0), [(0.010, -0.032), (0.030, -0.026), (0.046, -0.010), (0.046, 0)], white, 18)]
    p.append(mw.rod("cord", [(0, 0, -0.03), (0, 0, -0.645)], 0.004, white, n=6))
    p.append(mw.spin("neck", (0, 0, 0), [(0.036, -0.690), (0.036, -0.676), (0.029, -0.672), (0.029, -0.654), (0.022, -0.648), (0.018, -0.632), (0.006, -0.626), (0, -0.626)], white, 16))
    abajur(p, [(0.166, -0.846), (0.170, -0.842), (0.169, -0.834), (0.163, -0.812), (0.146, -0.770), (0.116, -0.728), (0.076, -0.700), (0.036, -0.688), (0.0, -0.688)], butter, white)
    ampul(p, 0, 0, -0.745, 0.046, 0.125, warm, 14)
    p.append(mw.spin("sock", (0, 0, 0), [(0.020, -0.752), (0.022, -0.692)], white, 12))
    return "PendantLamp", p


@asset
def casino_lamp():
    # Bilardo tipi yeşil abajur, masaların üstüne: basık kubbe, pirinç başlık ve kenar.
    p = [mw.spin("rose", (0, 0, 0), [(0.012, -0.036), (0.036, -0.028), (0.052, -0.010), (0.052, 0)], brass, 18)]
    p.append(mw.rod("cord", [(0, 0, -0.03), (0, 0, -0.84)], 0.006, rubber, n=6))
    p.append(mw.spin("cap", (0, 0, 0), [(0.072, -0.912), (0.072, -0.900), (0.058, -0.892), (0.046, -0.886), (0.046, -0.872), (0.036, -0.864), (0.028, -0.850), (0.028, -0.834), (0.012, -0.826), (0, -0.826)], brass, 20))
    abajur(p, [(0.300, -1.066), (0.300, -1.058), (0.292, -1.036), (0.264, -0.994), (0.216, -0.954), (0.150, -0.924), (0.070, -0.908), (0.0, -0.906)], shade_green, white, 32)
    p.append(mw.spin("rim", (0, 0, 0), [(0.292, -1.066), (0.294, -1.076), (0.300, -1.080), (0.305, -1.074), (0.305, -1.064), (0.299, -1.056)], brass, 32, ang=60))
    p.append(mw.spin("sock", (0, 0, 0), [(0.026, -0.975), (0.028, -0.912)], brass, 12))
    ampul(p, 0, 0, -0.965, 0.052, 0.108, warm, 14)
    return "CasinoLamp", p


@asset
def wall_sconce():
    # Pirinç madalyon, S kol, kadife konik abajur; iki ucu açık, ampul görünür.
    p = [mw.rr("plate", (0, 0, 0), [(0.120, 0.200, 0.058, 0), (0.120, 0.200, 0.058, 0.008), (0.112, 0.192, 0.054, 0.012), (0.094, 0.174, 0.045, 0.013), (0.086, 0.166, 0.041, 0.020), (0.060, 0.140, 0.028, 0.024)], brass, s=5, axis="y", caps=(False, True))]
    p.append(mw.spin("boss", (0, -0.022, -0.030), [(0.022, 0), (0.022, 0.004), (0.014, 0.010), (0, 0.012)], brass, 14, "y"))
    p.append(mw.rod("arm", [(0, -0.028, -0.030), (0, -0.075, -0.052), (0, -0.130, -0.062), (0, -0.166, -0.040), (0, -0.170, -0.008)], 0.0065, brass, n=8, sub=3, caps=False))
    p.append(mw.spin("cup", (0, -0.17, 0), [(0.007, -0.022), (0.014, -0.012), (0.026, -0.004), (0.027, 0.0), (0.014, 0.002), (0.014, 0.030), (0, 0.030)], brass, 14))
    d = [(0.080, 0.012), (0.056, 0.148)]
    p.append(mw.spin("shade", (0, -0.17, 0), d, velvet, 24))
    p.append(mw.spin("inner", (0, -0.17, 0), [(0.0545, 0.148), (0.0785, 0.012)], velvet, 24))
    for r, z in ((0.0785, 0.012), (0.0548, 0.146)):
        p.append(mw.spin("band", (0, -0.17, z), [(r - 0.002, -0.001), (r + 0.0014, -0.001), (r + 0.0008, 0.0045), (r - 0.003, 0.0040), (r - 0.002, -0.001)], brass, 24))
    prof = [(0.013, 0.030), (0.020, 0.045), (0.0265, 0.064), (0.0265, 0.080), (0.018, 0.098), (0.008, 0.108), (0, 0.110)]
    p.append(mw.spin("bulb", (0, -0.17, 0), prof, warm, 12, ang=80))
    return "WallSconce", p


# ---------------- Duvar süsleri ----------------
@asset
def wall_clock():
    # Bombeli kasa, krem kadran, dakika çizgileri (rakam yok), mercan saniye ibresi.
    p = [mw.spin("case", (0, 0, 0), [(0.168, 0), (0.177, 0.010), (0.180, 0.026), (0.177, 0.042), (0.169, 0.053), (0.160, 0.055), (0.152, 0.050), (0.149, 0.040)], butter, 40, "y", ang=60)]
    p.append(mw.spin("face", (0, 0, 0), [(0.150, 0.0405), (0, 0.0405)], paper, 40, "y"))
    for k in range(60):
        a = math.radians(6 * k)
        L, w = (0.024, 0.0070) if k % 5 == 0 else (0.009, 0.0022)
        r = 0.140 - L / 2
        p.append(mw.tile("tick", (r * math.sin(a), -0.0412, r * math.cos(a)), w, L, rubber, rot=(0, 6 * k, 0)))

    def ibre(name, deg, L, w, h, m, arka=0.020):
        pts = [(-w * 0.5, -arka), (w * 0.5, -arka), (w * 0.62, L * 0.55), (0.0, L), (-w * 0.62, L * 0.55)]
        p.append(mw.slab(name, pts, 0.0024, m, 0.0006, "y", (0, h, 0), (0, deg, 0)))

    ibre("hand1", 300, 0.082, 0.0125, -0.0440, rubber)
    ibre("hand2", 48, 0.122, 0.0090, -0.0480, rubber)
    ibre("hand3", 190, 0.130, 0.0030, -0.0520, coral, 0.034)
    p.append(mw.spin("pin", (0, 0, 0), [(0.0095, 0.0410), (0.0095, 0.0585), (0.0070, 0.0615), (0, 0.0620)], coral, 14, "y"))
    return "WallClock", p


@asset
def corkboard():
    # Meşe çerçeveli mantar pano: köşesi kıvrık notlar, makbuz, fotoğraf, raptiyeler.
    W, H = 0.76, 0.56
    p = [mw.sweep("frame", mw.mitre([(-W / 2, -H / 2), (W / 2, -H / 2), (W / 2, H / 2), (-W / 2, H / 2)]), [(0, 0), (0, 0.016), (-0.004, 0.022), (-0.012, 0.025), (-0.024, 0.024), (-0.030, 0.018), (-0.032, 0)], grain_honey, plane="xz")]
    p.append(mw.tile("cork", (0, -0.0140, 0), W - 0.05, H - 0.05, cork))
    notlar = [(-0.262, 0.115, 0.115, 0.145, paper, -5, 1), (-0.118, 0.135, 0.100, 0.100, butter, 6, 2), (0.020, 0.105, 0.130, 0.165, paper, 3, 3), (0.215, 0.130, 0.175, 0.125, coral, -4, 4), (-0.240, -0.115, 0.150, 0.110, butter, 4, 5), (-0.060, -0.125, 0.085, 0.180, paper, -3, 1), (0.085, -0.135, 0.100, 0.100, coral, 7, 0), (0.245, -0.110, 0.120, 0.150, paper, -6, 3)]
    for x, z, w, h, m, rot, tur in notlar:
        n, vs, fs = 5, [], []
        for i in range(n + 1):
            for j in range(4):
                u, v = j / 3, i / n
                kiv = 0.010 * max(0, 1 - v * 2.2) ** 2 * (0.35 + 0.65 * u) + 0.0012 * math.sin(3 * v + 2 * u)
                vs.append(((u - 0.5) * w, -0.0012 - max(0, kiv), (v - 0.5) * h))
        fs = [(i * 4 + j, i * 4 + j + 1, i * 4 + j + 5, i * 4 + j + 4) for i in range(n) for j in range(3)]
        loc = (x, -0.0145, z)
        p.append(mw.raw("note", vs, fs, m, 60, loc, (0, rot, 0)))
        p.append(mw.raw("note_b", [(a, b + 0.0006, c) for a, b, c in vs], [f[::-1] for f in fs], m, 60, loc, (0, rot, 0)))
        a = math.radians(rot)

        def koy(o, u, v):
            o.location = (x + u * math.cos(a) + v * math.sin(a), -0.0172, z - u * math.sin(a) + v * math.cos(a))
            o.rotation_euler = (0, a, 0)
            p.append(o)

        if tur in (1, 3):
            for k in range(4):
                L = w * (0.68, 0.72, 0.55, 0.40)[k]
                koy(mw.tile("line", (0, 0, 0), L, 0.0040, coral if tur == 3 and k == 0 else grain_honey), -(w * 0.72 - L) / 2, h * (0.20 - 0.085 * k))
        if tur == 2:
            koy(mw.slab("heart", [(0.020 * 0.0625 * 16 * math.sin(t) ** 3, 0.00125 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))) for t in (-2 * math.pi * k / 18 for k in range(18))], 0.0004, coral, 0, "y", bottom=False), 0, -0.004)
        if tur in (4, 5):
            koy(mw.tile("photo", (0, 0, 0), w * 0.82, h * 0.46, paper), 0, h * 0.09)
        tepe = (x + math.sin(a) * h * 0.40, -0.0165, z + math.cos(a) * h * 0.40)
        p.append(mw.spin("pin", tepe, [(0.0045, 0), (0.0045, 0.006), (0.0095, 0.009), (0.0095, 0.012), (0.0060, 0.0145), (0, 0.0150)], coral if m != coral else butter, 10, "y"))
    p.append(mw.spin("pinmax", (0.330, -0.0140, 0.225), [(0.0045, 0), (0.0045, 0.018), (0.0100, 0.022), (0.0100, 0.026), (0.0060, 0.0285), (0, 0.0290)], butter, 10, "y"))
    return "Corkboard", p


@asset
def poster_sun():
    # Çerçeveli afiş: ışınlı güneş, bulutlar, kat kat tepeler ve ipte çamaşır (yazı yok).
    W, H = 0.6, 0.83
    p = [mw.sweep("frame", mw.mitre([(-W / 2, -H / 2), (W / 2, -H / 2), (W / 2, H / 2), (-W / 2, H / 2)]), [(0, 0), (0, 0.016), (-0.003, 0.0205), (-0.016, 0.0205), (-0.021, 0.016), (-0.021, 0)], white, plane="xz")]
    w, h, y = 0.565, 0.795, -0.0080
    p.append(mw.tile("bg", (0, y, 0), w, h, sky))

    def kat(pts, m, k):
        p.append(mw.slab("art", pts, 0.0008, m, 0, "y", (0, y - 0.0008 * k, 0), bottom=False))

    cx, cz = 0.0, 0.115
    for k in range(16):
        a, d = 2 * math.pi * k / 16, 0.075
        r1 = 0.232 if k % 2 else 0.202
        kat([(cx + 0.150 * math.cos(a - d), cz + 0.150 * math.sin(a - d)), (cx + 0.150 * math.cos(a + d), cz + 0.150 * math.sin(a + d)), (cx + r1 * math.cos(a), cz + r1 * math.sin(a))], butter, 1)
    kat([(cx + 0.128 * math.cos(2 * math.pi * k / 32), cz + 0.128 * math.sin(2 * math.pi * k / 32)) for k in range(32)], butter, 1)
    for bx, bz, s_ in ((-0.170, 0.300, 1.0), (0.185, 0.235, 0.8), (-0.205, 0.010, 0.7)):
        q = [(bx + s_ * u, bz + s_ * v) for u, v in ((-0.075, 0), (0.075, 0), (0.082, 0.014), (0.068, 0.030), (0.046, 0.030), (0.030, 0.052), (0.0, 0.056), (-0.022, 0.040), (-0.040, 0.042), (-0.060, 0.030), (-0.078, 0.022))]
        kat(q, white, 3)

    def tepe(z0, a1, f, ph, m, k):
        ust = [(w / 2 - w * i / 14, z0 + a1 * math.sin(f * i / 14 + ph)) for i in range(15)]
        kat([(-w / 2, -h / 2), (w / 2, -h / 2)] + ust, m, k)

    tepe(-0.120, 0.034, 5.2, 0.4, white, 4)
    tepe(-0.135, 0.034, 5.2, 0.4, mint, 5)
    tepe(-0.225, 0.028, 4.4, 2.6, white, 6)
    tepe(-0.238, 0.028, 4.4, 2.6, butter, 7)
    # Çamaşır ipi
    for x in (-0.215, 0.215):
        kat([(x - 0.006, -0.350), (x + 0.006, -0.350), (x + 0.006, -0.160), (x - 0.006, -0.160)], white, 8)
    ip = lambda x: -0.176 - 0.030 * (1 - (x / 0.215) ** 2)
    for i in range(8):
        a, b = -0.215 + 0.43 * i / 8, -0.215 + 0.43 * (i + 1) / 8
        kat([(a, ip(a) - 0.0022), (b, ip(b) - 0.0022), (b, ip(b) + 0.0022), (a, ip(a) + 0.0022)], white, 8)
    for x, g, m in ((-0.140, 0.062, coral), (0.0, 0.080, white), (0.140, 0.062, coral)):
        t = ip(x)
        if m is white:
            kat([(x - g / 2, t - 0.095), (x + g / 2, t - 0.095), (x + g / 2, t), (x - g / 2, t)], m, 9)
        else:
            kat([(x - 0.022, t - 0.090), (x + 0.022, t - 0.090), (x + 0.022, t - 0.036), (x + 0.038, t - 0.046), (x + 0.048, t - 0.026), (x + 0.022, t), (x + 0.008, t), (x, t - 0.010), (x - 0.008, t), (x - 0.022, t), (x - 0.048, t - 0.026), (x - 0.038, t - 0.046), (x - 0.022, t - 0.036)], m, 9)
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
    # 4 m boyunca flama; köken ipin ortası, ip y=0'da. İp iki sarkım yapar, flamalar ipe katlanıp dikilidir.
    ip = lambda x: -0.088 * (1 - (2 * abs(abs(x) / 2 - 0.5)) ** 2)
    p = [mw.rod("string", [(-2 + 4 * k / 24, 0, ip(-2 + 4 * k / 24)) for k in range(25)], 0.0028, coral, n=4)]
    cols = [coral, butter, mint, sky, pink]
    for k in range(17):
        x = -1.92 + k * 0.24
        e = math.degrees(math.atan2(ip(x + 0.05) - ip(x - 0.05), 0.1))
        q = [(-0.070, 0.005), (-0.0705, -0.012), (-0.036, -0.074), (-0.010, -0.126), (0.0, -0.130), (0.010, -0.126), (0.036, -0.074), (0.0705, -0.012), (0.070, 0.005)]
        p.append(mw.slab("flag", q, 0.0026, cols[k % 5], 0.0006, "y", (x, 0.0013, ip(x)), (0, -e, 0)))
        p.append(mw.slab("hem", [(-0.0715, -0.012), (0.0715, -0.012), (0.071, 0.0052), (-0.071, 0.0052)], 0.0058, cols[k % 5], 0.0012, "y", (x, 0.0029, ip(x)), (0, -e, 0)))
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
    # Pedallı çöp kovası: hafif konik gövde, kauçuk taban, bombeli mercan kapak, menteşe.
    p = [mw.spin("foot", (0, 0, 0), [(0.128, 0), (0.133, 0.004), (0.133, 0.024), (0.129, 0.028)], rubber, 28)]
    p.append(mw.spin("bin", (0, 0, 0), [(0.128, 0.026), (0.130, 0.032), (0.136, 0.330), (0.139, 0.334), (0.139, 0.344), (0.1365, 0.348), (0.138, 0.398)], white, 28))
    p.append(mw.spin("lid", (0, 0, 0), [(0.139, 0.392), (0.144, 0.394), (0.145, 0.399), (0.145, 0.416), (0.140, 0.427), (0.120, 0.438), (0.080, 0.4465), (0.034, 0.450), (0.030, 0.4545), (0.024, 0.455), (0, 0.4535)], coral, 28, ang=45))
    p.append(mw.rr("pedal", (0, 0, 0), [(0.056, 0.060, 0.012, 0.016, 0, -0.144), (0.060, 0.062, 0.014, 0.019, 0, -0.144), (0.060, 0.062, 0.014, 0.025, 0, -0.144), (0.054, 0.056, 0.012, 0.028, 0, -0.144)], rubber, s=2))
    for k in range(3):
        p.append(mw.cb("grip", (0, -0.150 - 0.008 * k, 0.0288), (0.040, 0.003, 0.0024), white, 0.0008))
    p.append(mw.cb("hinge", (0, 0.136, 0.388), (0.060, 0.014, 0.036), rubber, 0.003))
    for s_ in (-1, 1):
        o = mw.rod("sap", [(s_ * 0.137, -0.040, 0.300), (s_ * 0.1425, -0.028, 0.292), (s_ * 0.1425, 0.028, 0.292), (s_ * 0.137, 0.040, 0.300)], 0.0035, rubber, n=5)
        p.append(o)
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
    # Oymalı altın çerçeve; içinde paspartu ve gün batımında kıyı şehri (katmanlı kâğıt kesme).
    W, H = 0.8, 0.6
    fr = mw.mitre([(-W / 2, -H / 2), (W / 2, -H / 2), (W / 2, H / 2), (-W / 2, H / 2)])
    p = [mw.sweep("frame", fr, [(0, 0), (0, 0.020), (-0.007, 0.030), (-0.014, 0.0305), (-0.018, 0.026), (-0.026, 0.040), (-0.034, 0.0445), (-0.043, 0.040), (-0.049, 0.028), (-0.054, 0.0265), (-0.058, 0.031), (-0.063, 0.031), (-0.067, 0.022), (-0.067, 0.0)], frame_gold, plane="xz", ang=45)]
    y = -0.0185
    p.append(mw.tile("mat", (0, y, 0), 0.68, 0.48, paper))
    w, h = 0.52, 0.33
    p.append(mw.sweep("bead", mw.mitre([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]), [(0.006, 0), (0.006, 0.0025), (0.0, 0.0035), (0.0, 0)], frame_gold, plane="xz", at=0.0185))

    def kat(pts, m, k):
        p.append(mw.slab("art", pts, 0.0007, m, 0, "y", (0, y - 0.0005 * k, 0), bottom=False))

    su = -0.055
    kat([(0.085 + 0.052 * math.cos(math.radians(a)), su + 0.010 + 0.052 * math.sin(math.radians(a))) for a in range(-10, 200, 15)], coral, 1)
    kat([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, su), (-w / 2, su)], paint_blue, 2)
    # Uzak tepeler, evler, saat kulesi
    kat([(-w / 2, su), (w / 2, su), (w / 2, su + 0.020), (0.20, su + 0.030), (0.15, su + 0.012), (0.02, su + 0.010), (-0.05, su + 0.022), (-w / 2, su + 0.030)], paint_blue, 3)
    ev = [(-w / 2, su), (-0.020, su), (-0.020, su + 0.022), (-0.045, su + 0.040), (-0.070, su + 0.022), (-0.070, su + 0.050), (-0.100, su + 0.050), (-0.100, su + 0.100), (-0.106, su + 0.100), (-0.120, su + 0.142), (-0.134, su + 0.100), (-0.140, su + 0.100), (-0.140, su + 0.040), (-0.165, su + 0.062), (-0.190, su + 0.040), (-0.190, su + 0.066), (-0.225, su + 0.066), (-0.225, su + 0.050), (-w / 2, su + 0.050)]
    kat(ev, ink, 4)
    kat([(0.215, su), (w / 2, su), (w / 2, su + 0.060), (0.238, su + 0.074), (0.215, su + 0.060)], ink, 4)
    # Köprü: üç kemerli
    for k in range(3):
        a, b = -0.02 + k * 0.0783, -0.02 + (k + 1) * 0.0783
        arc = [(b - 0.008 - (b - a - 0.016) * t / 8, su - 0.012 + 0.030 * math.sin(math.pi * t / 8)) for t in range(9)]
        kat([(a, su - 0.012), (a, su + 0.026), (b, su + 0.026), (b, su - 0.012)][::-1] and [(b, su - 0.012), (b, su + 0.027), (a, su + 0.027), (a, su - 0.012)] + arc[::-1], ink, 5)
    for x, z, L in ((0.085, -0.082, 0.080), (0.070, -0.098, 0.052), (0.098, -0.114, 0.066), (0.082, -0.130, 0.030)):
        p.append(mw.tile("glint", (x, y - 0.0022, z), L, 0.0042, coral))
    for x, z, L in ((-0.17, -0.090, 0.10), (-0.10, -0.118, 0.07), (-0.20, -0.138, 0.06), (0.20, -0.125, 0.07)):
        p.append(mw.tile("wave", (x, y - 0.0022, z), L, 0.0030, paper))
    # Kayık
    kat([(-0.075, -0.122), (-0.020, -0.122), (-0.006, -0.106), (-0.090, -0.106)], ink, 6)
    kat([(-0.046, -0.101), (-0.012, -0.101), (-0.046, -0.040)], paper, 6)
    kat([(-0.052, -0.101), (-0.052, -0.054), (-0.074, -0.101)], coral, 6)
    return "Painting", p


@asset
def palm():
    # Areka palmiyesi: pirinç saksı, boğumlu gövde, tüysü (şerit yaprakçıklı) dallar.
    rnd = random.Random(12)
    p, tac = [], []
    saksi(p, 0.24, 0.5, brass, wood_dark, 28)
    prof = []
    for k in range(9):
        z, r = 0.46 + 0.082 * k, 0.040 - 0.0016 * k
        prof += [(r * 0.86, z), (r * 1.08, z + 0.066)]
    p.append(mw.spin("trunk", (0, 0, 0), prof, wood_dark, 10, ang=30))
    vs, fs = [], []
    for k in range(10):
        yaw, u = k * 137.5, (k + 0.5) / 10
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        L, a0 = 0.78 - 0.10 * u, 38 + 40 * u
        x, z, pts = 0.012, 1.17, []
        n = 10
        for i in range(n + 1):
            pts.append((x * c, x * s, z))
            a = math.radians(a0 - 98 * (i / n) ** 1.1)
            x, z = x + L / n * math.cos(a), z + L / n * math.sin(a)
        tac.append(mw.rod("rachis", pts, [0.0075 - 0.0055 * i / n for i in range(n + 1)], leaf, n=3, caps=False))
        for i in range(2, n + 1):
            t = i / n
            ll = 0.235 * math.sin(math.pi * (0.18 + 0.74 * t)) + 0.02
            for sd in (-1, 1):
                yaprak(vs, fs, pts[i], yaw + sd * (66 - 36 * t), 18 - 40 * t + rnd.uniform(-6, 6), ll, 0.036, SERIT, 55, 0.2, sd * 20)
        yaprak(vs, fs, pts[-1], yaw, -58, 0.13, 0.034, SERIT, 30, 0.2)
    tac.append(mw.raw("leaves", vs, fs, leaf, 70))
    sigdir(tac, (-0.6656, -0.6646), (0.691, 0.6718), 1.17, 1.4873)
    return "PalmPlant", p + tac


@asset
def table_rim():
    # gazino masasının çuhasına ahşap kenar (masa 1,6 x 0,9); köken masa üstü. Dış köşe yuvarlak, iç köşe masaya oturur.
    path = mw.rrect(1.7, 1.0, 0.055, 5)
    sec = [(-0.010, -0.025), (-0.001, -0.018), (0.0, -0.010), (-0.005, -0.003), (-0.001, 0.004), (-0.002, 0.012), (-0.011, 0.022), (-0.024, 0.025), (-0.038, 0.022), (-0.048, 0.012), (-0.050, 0.0), (-0.050, -0.025)]
    return "CasinoTableRim", [mw.sweep("rim", path, sec, wood_dark, ang=50)]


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
    """Köhne: aynı sac kasa ama ezilmiş, paslanmış, bantlanmış; bir ayağı takozda, bir düğmesi kopuk."""
    p, W, f = [], 0.64, -0.32
    dz, Ro = (0.425, 0.222) if not dryer else (0.460, 0.226)
    ri = Ro - 0.056
    sd = 4.0 if not dryer else 11.0
    dents = [((-0.32, -0.16, 0.62), (0.20, 0.10, 0.17), (0.046, 0, 0)), ((-0.32, -0.06, 0.40), (0.20, 0.14, 0.09), (0.034, 0, 0)), ((0.32, 0.05, 0.30), (0.2, 0.13, 0.11), (-0.024, 0, 0)),
             ((0.25, -0.32, 0.22), (0.075, 0.10, 0.075), (0, 0.022, 0)), ((-0.30, -0.30, 0.17), (0.07, 0.07, 0.06), (0.012, 0.012, 0)), ((-0.23, -0.32, 0.69), (0.08, 0.1, 0.05), (0, 0.009, 0))]

    def ezik(c):
        d = Vector()
        for q, s_, v in dents:
            e = sum(((c[i] - q[i]) / s_[i]) ** 2 for i in range(3))
            if e < 1:
                # Dibi keskin çukur: kıvrılmış sac
                d += Vector(v) * (1 - e) ** 0.8
        return c + d

    o = mw.gbox("body", (0, 0, 0), (W, W, 0.812), enamel_old, 0.012, 1, (9, 9, 12))
    for v in o.data.vertices:
        v.co = ezik(v.co + Vector((0, 0, 0.446)))
    o = mw.hole(o, mw.spin("cut", (0, f, dz), [(0, -0.29), (ri + 0.006, -0.29), (ri + 0.006, 0.05), (0, 0.05)], enamel_old, 24, "y"))

    def pas(c):
        kose = max(0, max(abs(c.x), abs(c.y)) + min(abs(c.x), abs(c.y)) - 0.575) * 6
        alt = max(0, 0.20 - c.z) * 3.4
        n = mw.fbm(c, 13, sd, 2)
        return n * 1.0 + kose + alt - 0.48

    o = mw.wear(o, pas, rust)
    p.append(o)
    lid = mw.gbox("lid", (0, 0, 0), (W, W, 0.043), enamel_old, 0.012, 1, (5, 5, 0))
    for v in lid.data.vertices:
        c = v.co
        k = max(0, 1 - ((c.x - 0.26) ** 2 + (c.y + 0.28) ** 2) / 0.012)
        v.co = Vector((c.x, c.y, c.z + 0.8785 - 0.016 * k))
    p.append(mw.wear(lid, lambda c: mw.fbm(c, 9, sd + 3, 2) + max(0, max(abs(c.x), abs(c.y)) - 0.29) * 14 - 0.80, rust))
    p.append(mw.cb("seam", (0, 0, 0.8545), (W - 0.016, W - 0.016, 0.010), rust, 0))
    for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        up = 0.020 if (sx, sy) == (-1, -1) else 0
        p.append(mw.spin("foot", (sx * 0.262, sy * 0.262, up), [(0.030, 0), (0.030, 0.026 - up * 0.5), (0.018, 0.030 - up * 0.5), (0.018, 0.046 - up)], steel, 8))
    # Takoz: katlanmış mukavva
    for k in range(3):
        p.append(mw.cb("shim", (-0.258 + 0.006 * k, -0.262 - 0.004 * k, 0.0034 + 0.0068 * k), (0.115 - 0.008 * k, 0.095, 0.0062), rust, 0.0016, rot=(0, 0, 12 - 7 * k)))
    pw, ph, pz = 0.606, 0.112, 0.786
    p.append(mw.puck("panel", (0, f, pz), pw, ph, 0.007, 0.007, enamel_old, 0.003, 2, "y", steps=1))
    py = f - 0.007
    dugme(p, 0.120, pz, py, steel, rust, rust, -60)
    if dryer:
        dugme(p, 0.226, pz, py, steel, rust, rust, 25)
    else:
        # Kopan düğmenin mili
        p.append(mw.spin("shaft", (0.226, py, pz), [(0.022, 0), (0.022, 0.0012), (0.007, 0.0012), (0.007, 0.016), (0, 0.016)], rust, 10, "y"))
    if not dryer:
        # Çekmece yamuk, tam kapanmıyor
        dx, dw = -0.196, 0.196
        p.append(mw.puck("dback", (dx, py, pz), dw - 0.006, ph - 0.030, 0.001, 0.006, rust, 0.0004, 2, "y", steps=1))
        p.append(mw.puck("drawer", (dx, py - 0.004, pz), dw, ph - 0.026, 0.012, 0.006, enamel_old, 0.004, 2, "y", rot=(0, 2.6, 0), steps=1))
        p.append(mw.puck("grip", (dx, py - 0.0155, pz), dw * 0.56, 0.030, 0.0012, 0.010, rust, 0.0005, 2, "y", rot=(0, 2.6, 0), steps=1))
        p.append(mw.rr("pull", (dx, py - 0.0155, pz + 0.009), [(dw * 0.60, 0.012, 0.005, 0), (dw * 0.60, 0.014, 0.006, 0.010), (dw * 0.56, 0.008, 0.004, 0.0145)], enamel_old, s=1, axis="y", rot=(0, 2.6, 0)))
    makine_kapak(p, dz, Ro, steel, steel, steel, rust, glass, False)
    ring = next(o for o in p if o.name.startswith("ring"))
    ring.data.transform(mw.Matrix.Translation(ring.location))
    ring.location = (0, 0, 0)
    mw.wear(ring, lambda c: mw.fbm(c, 17, sd + 9, 2) - 0.24, rust)
    makine_kol(p, Ro + 0.004, dz, steel)
    p.append(mw.cb("hinge", (-Ro + 0.004, f - 0.012, dz), (0.020, 0.026, 0.070), rust, 0.006))
    if not dryer:
        p += laundry(0, f + 0.070, dz - ri * 0.30, ri * 1.75, ri * 1.45, (enamel_old, tape, rust, enamel_old), 8)
    else:
        delikler(p, dz, ri, rust, dense=False)
        izgara(p, 0.130, 0.44, 0.088, enamel_old, rust)
    # Çapraz bant: kapağın bombesini izler, uçları yırtık, ortası buruşuk
    for q, (a, y0) in enumerate(((38, -0.3515), (-36, -0.3535))):
        L, w, n = 0.45, 0.050, 9
        vs, fs = [], []
        for k in range(n + 1):
            u = (k / n - 0.5) * L
            r = abs(u)
            dip = 0.0 if r < Ro - 0.012 else 0.018 * min(1, (r - Ro + 0.012) / 0.012)
            dip -= 0.0016 * math.sin(k * 2.4 + q)
            for v in (-1, 0, 1):
                e = 0.010 * mw.fbm((v * 3, k, q), 1.3, 2) if k in (0, n) else 0
                vs.append((u + e, y0 + dip + 0.0010 * abs(v), v * w / 2 * (1 + 0.05 * math.sin(k * 1.9 + v))))
        for k in range(n):
            for v in range(2):
                fs.append((k * 3 + v, (k + 1) * 3 + v, (k + 1) * 3 + v + 1, k * 3 + v + 1))
        p.append(mw.raw("tape", vs, fs, tape, 25, (0, 0, dz), (0, a, 0)))
    if not dryer:
        # Boş kâğıt: iki bantla tutturulmuş, köşesi kıvrık (yazı yerelleştirme kuralı gereği yok)
        vs, fs, nx, nz = [], [], 5, 4
        for j in range(nz + 1):
            for i in range(nx + 1):
                u, v = i / nx, j / nz
                curl = max(0, (1 - v) + u - 1.35) ** 1.5 * 0.05
                vs.append(((u - 0.5) * 0.170 - curl * 0.6, -curl - 0.002 * math.sin(u * 5), (v - 0.5) * 0.125 + curl * 0.7))
        for j in range(nz):
            for i in range(nx):
                a = j * (nx + 1) + i
                fs.append((a, a + 1, a + nx + 2, a + nx + 1))
        p.append(mw.raw("note", vs, fs, enamel_old, 40, (-0.195, f - 0.0325, 0.640), (0, -9, 0)))
        p.append(mw.cb("ntape", (-0.250, f - 0.0350, 0.697), (0.062, 0.0012, 0.024), tape, 0, rot=(0, -38, 0)))
        p.append(mw.cb("ntape2", (-0.128, f - 0.0350, 0.690), (0.058, 0.0012, 0.022), tape, 0, rot=(0, 34, 0)))
    return p


@asset
def washer_old():
    return "Washer_Old", old_machine(False)


@asset
def dryer_old():
    return "Dryer_Old", old_machine(True)


@asset
def washer_plain():
    return "Washer_Plain", machine(False, steel, cloth_s, body=white, level=2)


@asset
def dryer_plain():
    return "Dryer_Plain", machine(True, steel, None, body=white, level=2)


# Masa ve sandalye: CasinoTable / Chair prefab'larının ölçüsü (masa 1,6 × 0,9, üst 0,78; sandalye oturak 0,45, arkalık +Y).
def boru_ayak(p, x, y, top, m, cap, r=0.0145, dx=0.0, dy=0.0):
    p.append(mw.rod("leg", [(x + dx, y + dy, 0.006), (x, y, top)], r, m, n=8))
    p.append(mw.spin("cap", (x + dx, y + dy, 0), [(r + 0.004, 0), (r + 0.005, 0.004), (r + 0.004, 0.034), (r, 0.038)], cap, 10))


@asset
def table_plastic():
    # Köhne: şişirme plastik katlanır masa; çatlak, bardak izi, aşınmış kenar, çapraz destekli boru ayak.
    o = mw.rr("top", (0, 0, 0), [(1.44, 0.79, 0.045, 0.720), (1.488, 0.838, 0.062, 0.724), (1.50, 0.85, 0.066, 0.734), (1.50, 0.85, 0.066, 0.748), (1.488, 0.838, 0.062, 0.757), (1.462, 0.812, 0.050, 0.760)], plastic_aged, s=5, ang=60)
    p = [o]
    # Kenar aşınması
    random.seed(3)
    for k in range(9):
        t, w = random.uniform(-0.62, 0.62), random.uniform(0.012, 0.035)
        pts = [(t + w * math.cos(a) * random.uniform(0.7, 1.2), 0.0075 * math.sin(a) * random.uniform(0.6, 1.2)) for a in (2 * math.pi * q / 8 for q in range(8))]
        p.append(mw.raw("chip", [(x, -0.4253, 0.741 + z) for x, z in pts], [tuple(range(8))], chipboard))

    def catlak(pts, w):
        q = mw.mitre(pts, closed=False)
        n = len(q)
        ws = [w * (1 - 0.8 * abs(2 * i / (n - 1) - 0.7)) for i in range(n)]
        vs = [(x + s_ * nx * g, y + s_ * ny * g, 0.7606) for (x, y, nx, ny), g in zip(q, ws) for s_ in (1, -1)]
        p.append(mw.raw("crack", vs, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(n - 1)], rust, 35, fix=False))

    catlak([(0.728, -0.23), (0.66, -0.20), (0.62, -0.14), (0.55, -0.13), (0.50, -0.06), (0.43, -0.05)], 0.0022)
    catlak([(0.62, -0.14), (0.585, -0.19), (0.52, -0.205)], 0.0014)
    catlak([(-0.728, 0.12), (-0.67, 0.15), (-0.64, 0.21), (-0.57, 0.22)], 0.0020)
    catlak([(-0.35, -0.20), (-0.22, -0.13), (-0.10, -0.15), (0.02, -0.08)], 0.0010)
    catlak([(-0.05, 0.28), (0.08, 0.20), (0.16, 0.22)], 0.0009)
    for x, y, r in ((0.30, 0.10, 0.052), (0.352, 0.135, 0.050), (-0.42, 0.02, 0.048)):
        p.append(mw.spin("stain", (x, y, 0.7605), [(r, 0), (r - 0.007, 0.0004)], chipboard, 20))
    blob = [(0.02 + 0.075 * math.cos(a) * (1 + 0.35 * math.sin(3 * a + 1)), 0.05 + 0.055 * math.sin(a) * (1 + 0.3 * math.cos(2 * a))) for a in (2 * math.pi * k / 18 for k in range(18))]
    p.append(mw.raw("blob", [(x, y, 0.7604) for x, y in blob], [tuple(range(18))], chipboard))
    p.append(mw.cb("pan", (0, 0, 0.716), (1.36, 0.70, 0.010), steel, 0))
    for sx in (-1, 1):
        for sy in (-1, 1):
            boru_ayak(p, sx * 0.65, sy * 0.33, 0.722, steel, rubber, 0.0150)
            p.append(mw.rod("brace", [(sx * 0.65, sy * 0.33, 0.515), (sx * 0.43, sy * 0.33, 0.712)], 0.0075, steel, n=6))
            p.append(mw.cb("clamp", (sx * 0.65, sy * 0.33, 0.515), (0.038, 0.038, 0.026), rust if (sx, sy) == (1, -1) else steel, 0.005))
        p.append(mw.rod("cross", [(sx * 0.65, -0.33, 0.150), (sx * 0.65, 0.33, 0.150)], 0.0095, steel, n=6))
    return "CasinoTable_Plastic", p


def kabuk(name, xs, alt, ust, yf, t, m, ang=50):
    """Enine kavisli levha (sırtlık): x boyunca kesit; alt/ust/yf x'in fonksiyonu."""
    vs, fs, c = [], [], 8
    for x in xs:
        a, b, y = alt(x), ust(x), yf(x)
        e = min(t * 0.35, (b - a) * 0.3)
        vs += [(x, y - t / 2, a + e), (x, y - t / 2, b - e), (x, y - t / 2 + e, b), (x, y + t / 2 - e, b), (x, y + t / 2, b - e), (x, y + t / 2, a + e), (x, y + t / 2 - e, a), (x, y - t / 2 + e, a)]
    for i in range(len(xs) - 1):
        for j in range(c):
            fs.append((i * c + j, i * c + (j + 1) % c, (i + 1) * c + (j + 1) % c, (i + 1) * c + j))
    fs += [tuple(range(c)), tuple(range(len(vs) - 1, len(vs) - c - 1, -1))]
    return mw.raw(name, vs, fs, m, ang, fix=True)


@asset
def chair_folding():
    # Köhne: X makaslı boru iskelet, bombeli plastik oturak ve kavisli sırtlık, çatlak ve pas.
    p = [mw.rr("seat", (0, -0.020, 0), [(0.352, 0.330, 0.050, 0.434), (0.368, 0.352, 0.060, 0.438), (0.374, 0.358, 0.062, 0.448), (0.368, 0.352, 0.060, 0.460), (0.345, 0.330, 0.050, 0.465), (0.26, 0.25, 0.05, 0.4615)], plastic_aged, s=4, ang=60)]
    xs = [-0.196, -0.1945, -0.189, -0.179, -0.164, -0.144, -0.120, -0.060, 0.0, 0.060, 0.120, 0.144, 0.164, 0.179, 0.189, 0.1945, 0.196]

    def ust(x):
        u = max(0, abs(x) - 0.120) / 0.076
        return 0.908 - 0.075 * (1 - math.sqrt(max(0, 1 - u * u)))

    p.append(kabuk("back", xs, lambda x: 0.700 - 0.030 * (abs(x) / 0.196) ** 2 + 0.012 * (abs(x) > 0.193), ust, lambda x: 0.205 - 0.030 * (abs(x) / 0.196) ** 2, 0.017, plastic_aged))
    for sx in (-1, 1):
        # Uzun boru: ön ayaktan sırtlığa; kısa boru: arka ayaktan oturak önüne
        p.append(mw.rod("legf", [(sx * 0.196, -0.180, 0.008), (sx * 0.193, 0.075, 0.560), (sx * 0.186, 0.165, 0.760), (sx * 0.170, 0.186, 0.845)], 0.0115, steel, n=8, sub=2))
        p.append(mw.rod("legb", [(sx * 0.168, 0.186, 0.008), (sx * 0.172, -0.120, 0.446)], 0.0105, steel, n=8))
        for x, y in ((sx * 0.196, -0.180), (sx * 0.168, 0.186)):
            p.append(mw.spin("cap", (x, y, 0), [(0.0145, 0), (0.0155, 0.004), (0.0150, 0.028), (0.0120, 0.032)], rubber, 8))
        p.append(mw.cb("link", (sx * 0.190, 0.045, 0.475), (0.006, 0.024, 0.115), steel, 0.002, rot=(-20, 0, 0)))
        for y, z in ((0.0225, 0.429), (0.066, 0.527)):
            p.append(mw.spin("rivet", (sx * 0.193, y, z), [(0.0075, 0), (0.006, 0.006), (0, 0.007)], rust, 8, rot=(0, 90 * sx, 0)))
    p.append(mw.rod("barf", [(-0.196, -0.130, 0.116), (0.196, -0.130, 0.116)], 0.0075, steel, n=6))
    p.append(mw.rod("barb", [(-0.168, 0.105, 0.124), (0.168, 0.105, 0.124)], 0.0075, steel, n=6))
    for pts in ([(-0.14, 0.02), (-0.09, 0.05), (-0.07, 0.10), (-0.02, 0.11)], [(0.16, -0.10), (0.11, -0.08), (0.08, -0.03), (0.10, 0.02)]):
        q = mw.mitre(pts, closed=False)
        vs = [(x + s_ * nx * g, y + s_ * ny * g, 0.4657) for (x, y, nx, ny), g in zip(q, (0.0018, 0.0016, 0.0012, 0.0004)) for s_ in (1, -1)]
        p.append(mw.raw("crack", vs, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(3)], rust))

    return "Chair_Folding", p


@asset
def table_wood():
    # Düzgün: masif çerçeveli düz ahşap masa, gömme ince keçe, kare ayaklar.
    L, D = 1.6, 0.9
    p = [mw.sweep("top", mw.mitre([(-L / 2, -D / 2), (L / 2, -D / 2), (L / 2, D / 2), (-L / 2, D / 2)]), [(0, 0.733), (0, 0.767), (-0.008, 0.775), (-0.077, 0.775), (-0.082, 0.770), (-0.082, 0.725), (-0.008, 0.725)], grain_oak)]
    p.append(mw.cb("board", (0, 0, 0.738), (L - 0.12, D - 0.12, 0.020), grain_oak, 0))
    p.append(mw.puck("felt", (0, 0, 0.760), L - 0.158, D - 0.158, 0.021, 0.006, felt_cheap, 0.004, 1, steps=2))
    for sy in (-1, 1):
        p.append(mw.cb("apron", (0, sy * 0.368, 0.682), (1.36, 0.024, 0.088), grain_oak, 0.004))
    for sx in (-1, 1):
        p.append(mw.cb("apron", (sx * 0.718, 0, 0.682), (0.024, 0.66, 0.088), grain_oak, 0.004))
        for sy in (-1, 1):
            p.append(mw.rr("leg", (sx * 0.715, sy * 0.365, 0), [(0.048, 0.048, 0.005, 0), (0.054, 0.054, 0.007, 0.006), (0.072, 0.072, 0.008, 0.62), (0.072, 0.072, 0.008, 0.728)], grain_oak, s=1))
            # Kavela başları
            p.append(mw.disc("peg", (sx * 0.715, sy * 0.4018, 0.690), 0.0085, wood_dark, 10, "y", rot=(0, 0, 0 if sy < 0 else 180)))
    return "CasinoTable_Wood", p


def yay(name, L, sec, m, bow, z, y=0.0, n=6):
    """X boyunca, ortası arkaya (+Y) kavisli çıta."""
    pts = [(-L / 2 + L * k / n, y + bow * (1 - (2 * k / n - 1) ** 2)) for k in range(n + 1)]
    return mw.sweep(name, mw.mitre(pts, closed=False), sec, m, closed=False, at=z)


def cita_kesit(t, h, e=0.004):
    return [(t / 2, -h / 2 + e), (t / 2, h / 2 - e), (t / 2 - e, h / 2), (-t / 2 + e, h / 2), (-t / 2, h / 2 - e), (-t / 2, -h / 2 + e), (-t / 2 + e, -h / 2), (t / 2 - e, -h / 2)]


@asset
def chair_wood():
    # Düzgün: sade masif sandalye; oyuk oturak, arkaya kaykık dikmeler, üç dikey çıta, H kayıt.
    p = [mw.rr("seat", (0, 0, 0), [(0.420, 0.400, 0.022, 0.4300), (0.436, 0.416, 0.028, 0.4335), (0.440, 0.420, 0.030, 0.4420), (0.440, 0.420, 0.030, 0.4610), (0.434, 0.414, 0.028, 0.4690), (0.418, 0.398, 0.024, 0.4725), (0.30, 0.28, 0.06, 0.4690)], grain_oak, s=3, ang=55)]
    for sx in (-1, 1):
        p.append(mw.rr("legf", (0, 0, 0), [(0.030, 0.030, 0.004, 0, sx * 0.186, -0.180), (0.033, 0.033, 0.005, 0.005, sx * 0.186, -0.180), (0.042, 0.042, 0.006, 0.36, sx * 0.180, -0.172), (0.042, 0.042, 0.006, 0.432, sx * 0.180, -0.172)], grain_oak, s=1))
        rear = [(0.030, 0.030, 0.004, 0, 0.192), (0.034, 0.034, 0.005, 0.005, 0.191), (0.040, 0.042, 0.006, 0.26, 0.176), (0.040, 0.043, 0.006, 0.45, 0.170), (0.040, 0.040, 0.006, 0.64, 0.174), (0.038, 0.036, 0.006, 0.80, 0.182), (0.036, 0.034, 0.006, 0.935, 0.191), (0.026, 0.024, 0.006, 0.950, 0.192)]
        p.append(mw.rr("legb", (0, 0, 0), [(a, b, r, z, sx * 0.182, y) for a, b, r, z, y in rear], grain_oak, s=1))
        p.append(mw.cb("strs", (sx * 0.184, -0.002, 0.185), (0.020, 0.325, 0.028), grain_oak, 0.004))
        p.append(mw.cb("aprs", (sx * 0.183, 0.0, 0.402), (0.020, 0.310, 0.052), grain_oak, 0.003))
    p.append(mw.cb("strc", (0, -0.002, 0.185), (0.352, 0.022, 0.026), grain_oak, 0.004))
    p.append(mw.cb("aprf", (0, -0.176, 0.402), (0.326, 0.020, 0.052), grain_oak, 0.003))
    p.append(yay("crest", 0.334, cita_kesit(0.022, 0.092, 0.005), grain_oak, 0.012, 0.878, 0.184))
    p.append(yay("rail", 0.334, cita_kesit(0.020, 0.044), grain_oak, 0.010, 0.600, 0.172))
    for x in (-0.082, 0, 0.082):
        b = 0.010 * (1 - (x / 0.167) ** 2)
        p.append(mw.rr("slat", (0, 0, 0), [(0.032, 0.013, 0.003, 0.618, x, 0.172 + b), (0.032, 0.013, 0.003, 0.836, x, 0.184 + b)], grain_oak, s=1))
    return "Chair_Wood", p


@asset
def counter_old():
    # Köhne: kabarmış laminat, sağ ön köşesi kırılıp yongası çıkmış tabla, rutubet lekeli gövde, bant, teneke kupa, defter.
    L, D, H = 2.6, 0.7, 1.06
    o = mw.gbox("c_body", (0, 0, 0), (L, D, 0.98), plastic_aged, 0.006, 1, (24, 6, 11))
    for v in o.data.vertices:
        v.co.z += 0.57

    def yipranma(c):
        kose = max(0, 1 - (L / 2 - abs(c.x) + D / 2 - abs(c.y)) / 0.030) * 0.9
        nem = max(0, 0.36 - c.z) * 2.5
        kirik = max(0, 1 - math.hypot(c.x - 1.30, c.z - 1.06) / 0.13) * 1.6 if c.y < 0 else 0
        return 1.15 * mw.fbm(c, 8, 6.0, 3) + nem + kose + kirik - 0.66

    p = [mw.wear(o, yipranma, chipboard)]
    p.append(mw.cb("kick", (0, 0.004, 0.045), (L - 0.05, D - 0.05, 0.09), rust, 0.004))
    # Tabla: yonga çekirdek (iki basamaklı kırık) + üstünde ince laminat + ön kenar bandı
    a, b, y0, y1 = -1.20, 1.30, -0.40, 0.36
    alt = [(a + 0.004, y0 + 0.004), (1.150, y0 + 0.004), (1.165, -0.368), (1.215, -0.352), (1.228, -0.300), (1.272, -0.282), (1.280, -0.232), (b - 0.004, -0.215), (b - 0.004, y1 - 0.004), (a + 0.004, y1 - 0.004)]
    ust = [(a + 0.004, y0 + 0.004), (1.075, y0 + 0.004), (1.092, -0.372), (1.120, -0.362), (1.118, -0.325), (1.170, -0.305), (1.182, -0.258), (1.232, -0.240), (1.248, -0.185), (b - 0.004, -0.165), (b - 0.004, y1 - 0.004), (a + 0.004, y1 - 0.004)]
    deri = [(a, y0), (1.010, y0), (1.030, -0.366), (1.018, -0.345), (1.078, -0.322), (1.074, -0.290), (1.134, -0.270), (1.140, -0.215), (1.190, -0.205), (1.212, -0.150), (b, -0.112), (b, y1), (a, y1)]
    p.append(mw.slab("core1", alt, 0.016, chipboard, 0.002, loc=(0, 0, H)))
    p.append(mw.slab("core2", ust, 0.018, chipboard, 0.003, loc=(0, 0, H + 0.015)))
    skin = mw.slab("skin", deri, 0.0065, plastic_aged, 0.0015, loc=(0, 0, H + 0.0335))
    p.append(skin)
    # Kırığın kenarında kalkmış laminat dili
    p.append(mw.raw("lift", [(1.010, y0, 0), (1.030, -0.366, 0), (0.900, y0, 0.0), (1.055, -0.425 + 0.02, 0.016)], [(2, 0, 3), (2, 3, 1)], plastic_aged, 80, (0, 0, H + 0.0402)))
    zig = [(a, 0), (0.985, 0), (0.978, 0.008), (1.002, 0.015), (0.990, 0.023), (1.010, 0.0335), (a, 0.0335)]
    p.append(mw.slab("band", zig, 0.0022, plastic_aged, 0, "y", (0, y0 + 0.0022, H)))
    p.append(mw.cb("band2", (a + 0.001, (y0 + y1) / 2, H + 0.0168), (0.0025, y1 - y0, 0.0335), plastic_aged, 0))
    p.append(mw.cb("band3", (b - 0.001, 0.125, H + 0.0168), (0.0025, 0.47, 0.0335), plastic_aged, 0))
    random.seed(12)
    for k in range(16):
        t = random.random()
        x, y = 1.09 + 0.17 * t + random.uniform(-0.012, 0.02), -0.375 + 0.17 * t + random.uniform(-0.012, 0.02)
        s_ = random.uniform(0.012, 0.030)
        p.append(mw.cb("crumb", (x, y, H + random.uniform(0.014, 0.024)), (s_, s_ * 0.6, s_ * 0.35), chipboard, 0.002, rot=[random.uniform(-35, 35), random.uniform(-35, 35), random.uniform(0, 180)]))
    bant(p, (0.46, -D / 2 - 0.0005, 0.72), 0.50, 0.056, tape, (0, -6, 0), 1, 9)
    bant(p, (0.50, -D / 2 - 0.0015, 0.69), 0.20, 0.050, tape, (0, 52, 0), 2, 5)
    bant(p, (-0.55, y0 + 0.21, H + 0.0400), 0.34, 0.050, tape, (0, 0, 84), 3, 7, plane="z")
    for x, z in ((-1.255, 0.93), (1.245, 0.80), (-1.255, 0.42), (1.245, 0.38)):
        p.append(mw.spin("screw", (x, -D / 2, z), [(0.0095, 0), (0.0085, 0.0025), (0, 0.003)], tape, 8, "y"))
    # Çay bardağı izleri
    for x, y, r in ((-0.80, -0.16, 0.046), (-0.75, -0.10, 0.044)):
        p.append(mw.spin("iz", (x, y, H + 0.0402), [(r, 0), (r - 0.0055, 0.0003)], chipboard, 20))
    T = H + 0.04
    kupa(p, -1.0, 0.12, T, plastic_aged, 0.044, 0.100, -35)
    p.append(mw.spin("mugrim", (-1.0, 0.12, T + 0.0965), [(0.0446, 0), (0.0446, 0.0025), (0.042, 0.0036), (0.0385, 0.0025)], rust, 18))
    p.append(mw.cb("ledger", (1.0, 0.15, T + 0.003), (0.30, 0.22, 0.005), rust, 0.0015, rot=(0, 0, -6)))
    p.append(mw.cb("pages", (1.002, 0.15, T + 0.0155), (0.288, 0.208, 0.020), chipboard, 0.0012, rot=(0, 0, -6)))
    p.append(mw.cb("cover", (0.999, 0.151, T + 0.0285), (0.30, 0.22, 0.005), rust, 0.0015, rot=(0.6, -0.8, -7.5)))
    p.append(mw.cb("label", (1.0, 0.18, T + 0.0320), (0.11, 0.055, 0.0010), plastic_aged, 0, rot=(0.6, -0.8, -7.5)))
    return "Counter_Old", p


@asset
def counter_plain():
    # Düzgün: mavi boyalı gövde (köşelerde boyası aşınmış), masif ahşap tabla, siyah süpürgelik, zil.
    L, D, H = 2.6, 0.7, 1.06
    o = mw.gbox("c_body", (0, 0, 0), (L, D, 0.96), paint_blue, 0.012, 2, (11, 3, 13))
    for v in o.data.vertices:
        v.co.z += 0.58

    def soyuk(c):
        k = (L / 2 - abs(c.x)) + (D / 2 - abs(c.y))
        return (1 - k / 0.016) * 0.55 + 1.1 * mw.fbm(c, 11, 3.0, 3) - 0.24 if k < 0.03 else -1

    p = [mw.wear(o, soyuk, grain_honey)]
    p.append(mw.cb("kick", (0, 0, 0.05), (L - 0.05, D - 0.05, 0.10), rubber, 0.005))
    for y in (-1, 1):
        for x in (-L / 6, L / 6):
            p.append(mw.cb("joint", (x, y * D / 2, 0.58), (0.004, 0.0014, 0.93), rubber, 0))
    # Tabla: yan yana üç tahta, kenarı yuvarlak
    W2, D2 = L + 0.08, D + 0.10
    for k in range(3):
        d = D2 / 3
        p.append(mw.cb("c_top", (0, -0.03 + (k - 1) * d, H + 0.025), (W2, d - 0.0006, 0.05), grain_honey, 0.0025))
    p.append(mw.cb("c_edge", (0, -0.03, H + 0.025), (W2 + 0.0, D2 + 0.0, 0.036), grain_honey, 0.004))
    zil(p, -1.15, -0.15, H + 0.05, rubber)
    return "Counter_Plain", p


# Cozy (3) gazino masası ve sandalyesi: koyu ceviz, yeşil çuha, pirinç ayak ucu, kadife oturak.
felt_rich = M("Kit_FeltRich", (0.10, 0.38, 0.24), rough=0.9, noise=0.15, kind="fabric", color2=(0.08, 0.30, 0.19))


def torna_ayak(p, x, y, h, wood, metal, r=0.05, n=14, blok=0.10):
    """Torna işi ayak: pirinç pabuç, incelen gövde, bilezikler, üstte kare blok."""
    k, z = r / 0.05, h - blok
    p.append(mw.spin("foot", (x, y, 0), [(0.024 * k, 0), (0.028 * k, 0.003), (0.0315 * k, 0.048), (0.036 * k, 0.052), (0.036 * k, 0.060), (0.028 * k, 0.064)], metal, n))
    prof = [(0.028, 0.062), (0.0345, 0.080), (0.0345, 0.090), (0.029, 0.100), (0.036, 0.135), (0.047, 0.74), (0.050, 0.80), (0.046, 0.845), (0.034, 0.862), (0.034, 0.880), (0.048, 0.905), (0.0495, 0.930), (0.044, 0.955), (0.036, 0.965), (0.036, 0.980), (0.046, 0.992), (0.046, 1.0)]
    p.append(mw.spin("leg", (x, y, 0), [(a * k, b if b < 0.14 else 0.135 + (b - 0.135) / 0.865 * (z - 0.135)) for a, b in prof], wood, n, ang=40))
    p.append(mw.spin("leg_ring", (x, y, 0.135 + (0.871 - 0.135) / 0.865 * (z - 0.135)), [(0.034 * k, -0.007), (0.040 * k, -0.005), (0.040 * k, 0.005), (0.034 * k, 0.007)], metal, n))
    p.append(mw.rr("block", (x, y, 0), [(0.098 * k, 0.098 * k, 0.010 * k, z), (0.104 * k, 0.104 * k, 0.012 * k, z + 0.006), (0.104 * k, 0.104 * k, 0.012 * k, h)], wood, s=1))


@asset
def table_cozy():
    # Cozy: yuvarlak köşeli profilli ceviz kenar, pirinç fitil, gömme çuha, torna ayak, pirinç pabuç.
    L, D, H = 1.6, 0.9, 0.78
    path = mw.rrect(L, D, 0.115, 6)
    # Kenar profili: alt damla, oluk, yuvarlak bilezik, içe inen sırt
    kenar = [(-0.016, 0.700), (-0.002, 0.708), (0.0, 0.722), (-0.007, 0.733), (-0.012, 0.738), (-0.005, 0.745), (0.0, 0.757), (0.0, 0.783), (-0.009, 0.800), (-0.025, 0.8085), (-0.040, 0.8065), (-0.055, 0.796), (-0.064, 0.778), (-0.064, 0.700)]
    p = [mw.sweep("rim", path, kenar, wood_dark, ang=50)]
    p.append(mw.sweep("inlay", path, [(-0.0635, 0.765), (-0.0635, 0.7815), (-0.0665, 0.7825), (-0.0700, 0.7815), (-0.0700, 0.765)], brass))
    p.append(mw.puck("felt", (0, 0, 0.755), L - 0.139, D - 0.139, 0.020, 0.046, felt_rich, 0.003, 5, steps=1))
    p.append(mw.puck("board", (0, 0, 0.705), L - 0.10, D - 0.10, 0.020, 0.066, wood_dark, 0.001, 3, steps=1))
    for sy in (-1, 1):
        p.append(mw.cb("apron", (0, sy * 0.352, 0.652), (1.30, 0.026, 0.110), wood_dark, 0.004))
        p.append(mw.cb("bead", (0, sy * 0.3665, 0.606), (1.27, 0.008, 0.007), brass, 0.002))
    for sx in (-1, 1):
        p.append(mw.cb("apron", (sx * 0.702, 0, 0.652), (0.026, 0.62, 0.110), wood_dark, 0.004))
        p.append(mw.cb("bead", (sx * 0.7165, 0, 0.606), (0.008, 0.59, 0.007), brass, 0.002))
        for sy in (-1, 1):
            torna_ayak(p, sx * 0.685, sy * 0.335, 0.712, wood_dark, brass, 0.056)
    return "CasinoTable_Cozy", p


@asset
def chair_cozy():
    # Cozy: kamburlu tepeli ceviz çerçeve, kabarık kadife sırt ve oturak, fitil, torna ön ayak, pirinç pabuç.
    p = [mw.rr("seat", (0, 0, 0), [(0.430, 0.410, 0.045, 0.402), (0.452, 0.432, 0.052, 0.408), (0.460, 0.440, 0.056, 0.420), (0.452, 0.432, 0.052, 0.431), (0.458, 0.438, 0.055, 0.440), (0.456, 0.436, 0.054, 0.452), (0.440, 0.420, 0.048, 0.459)], wood_dark, s=4, ang=50)]
    p.append(mw.rr("cushion", (0, -0.012, 0), [(0.420, 0.372, 0.050, 0.455), (0.436, 0.388, 0.058, 0.463), (0.442, 0.394, 0.062, 0.476), (0.434, 0.386, 0.060, 0.491), (0.404, 0.356, 0.060, 0.5025), (0.320, 0.272, 0.070, 0.5085), (0.150, 0.110, 0.050, 0.5100)], velvet, s=4, ang=80))
    p.append(mw.sweep("piping", mw.rrect(0.442, 0.394, 0.062, 4), [(0.0052 * math.cos(a), 0.0052 * math.sin(a)) for a in (2 * math.pi * k / 5 for k in range(5))], velvet, at=0.4620, loc=(0, -0.012, 0), ang=180))
    half = [(0, 0.570), (0.110, 0.570), (0.158, 0.574), (0.176, 0.600), (0.184, 0.680), (0.197, 0.790), (0.208, 0.880), (0.202, 0.925), (0.172, 0.945), (0.130, 0.952), (0.090, 0.970), (0.045, 0.988)]
    key = half + [(0, 0.993)] + [(-x, z) for x, z in reversed(half[1:])]
    out = [(q.x, q.y) for q in mw.curve([(x, z, 0) for x, z in key], 2, True)]
    path = mw.mitre(out)

    def egim(o, dy=0.0):
        # Sırt hafif arkaya yatık
        for v in o.data.vertices:
            v.co.y += 0.186 + dy + (v.co.z - 0.57) * 0.045
        return mw.soft(o, 50)

    sec = [(0.017, -0.010), (0.017, 0.010), (0.010, 0.0175), (0.002, 0.0145), (-0.006, 0.0175), (-0.016, 0.012), (-0.018, -0.012), (0.008, -0.0165)]
    p.append(egim(mw.sweep("frame", path, sec, wood_dark, plane="xz")))
    cz = 0.785
    for s_ in (-1, 1):
        vs, fs, n = [], [], len(path)
        for k, h in ((0.95, 0.004), (0.93, 0.016), (0.86, 0.024), (0.66, 0.030), (0.33, 0.033)):
            vs += [(x * k, -s_ * -h * -1 if s_ > 0 else h * 0.55, cz + (z - cz) * k) for x, z, _, _ in path]
        vs.append((0, -0.034 if s_ > 0 else 0.034 * 0.55, cz))
        for i in range(4):
            fs += [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for j in range(n)]
        fs += [(4 * n + j, 4 * n + (j + 1) % n, 5 * n) for j in range(n)]
        p.append(egim(mw.raw("back_pad", vs, [f if s_ > 0 else f[::-1] for f in fs], velvet, 80)))
    for sx in (-1, 1):
        torna_ayak(p, sx * 0.185, -0.172, 0.408, wood_dark, brass, 0.029, 10, 0.055)
        rear = [(0.026, 0.028, 0.004, 0.050, 0.200), (0.034, 0.036, 0.005, 0.22, 0.182), (0.040, 0.040, 0.006, 0.43, 0.176), (0.036, 0.034, 0.006, 0.52, 0.180), (0.030, 0.028, 0.006, 0.640, 0.188)]
        p.append(mw.rr("post", (0, 0, 0), [(a, b, r, z, sx * (0.186 - 0.012 * (z > 0.5)), y) for a, b, r, z, y in rear], wood_dark, s=1))
        p.append(mw.rr("foot", (0, 0, 0), [(0.026, 0.028, 0.005, 0, sx * 0.186, 0.205), (0.031, 0.033, 0.006, 0.048, sx * 0.186, 0.2005), (0.034, 0.036, 0.006, 0.050, sx * 0.186, 0.2005), (0.034, 0.036, 0.006, 0.058, sx * 0.186, 0.200), (0.028, 0.030, 0.005, 0.061, sx * 0.186, 0.200)], brass, s=1))

    return "Chair_Cozy", p


# Köhne gazino (1): çıplak ampul (kökeni tavan) ve damlayan tavanın altındaki kova.
bulb_on = mw.emit("Kit_EmitBulb", (1.0, 0.80, 0.50), 5.0)
bucket_m = M("Kit_BucketTin", (0.55, 0.57, 0.58), rough=0.5, metal=0.6)
puddle = M("Kit_DirtyWater", (0.30, 0.27, 0.20), rough=0.08)


@asset
def bare_bulb():
    # Köhne: burulmuş kablo, bantlı ek, bakalit duy, çıplak ampul.
    p = [mw.spin("rose", (0, 0, 0), [(0.012, -0.030), (0.034, -0.028), (0.046, -0.020), (0.050, -0.008), (0.050, 0)], old_white, 18)]
    for s_ in (0, 1):
        pts = []
        for k in range(29):
            a, z = k * 1.25 + s_ * math.pi, -0.025 - 0.945 * k / 28
            pts.append((0.0034 * math.cos(a), 0.0034 * math.sin(a), z))
        p.append(mw.rod("cable", pts, 0.0036, rubber, n=5, caps=False))
    p.append(mw.spin("tape", (0.0, 0, -0.62), [(0.0085, -0.034), (0.0115, -0.030), (0.0105, -0.008), (0.0125, 0.004), (0.0110, 0.028), (0.0080, 0.032)], tape, 9))
    p.append(mw.spin("socket", (0, 0, 0), [(0.0, -1.040), (0.0235, -1.040), (0.0245, -1.034), (0.0245, -1.012), (0.0215, -1.009), (0.0215, -1.004), (0.0245, -1.001), (0.0245, -0.984), (0.018, -0.968), (0.010, -0.955), (0, -0.953)], rubber, 14))
    ampul(p, 0, 0, -1.034, 0.0415, 0.1035, bulb_on, 16)
    return "BareBulb", p


@asset
def leak_bucket():
    # Damlayan tavanın altına konan boğumlu çinko kova: kıvrık ağız, kulak, tel sap, içinde ve yerde su.
    prof = [(0, 0.006), (0.104, 0.006), (0.108, 0.002), (0.113, 0.004), (0.115, 0.014), (0.1145, 0.022)]
    for z, k in ((0.070, 1), (0.120, 1), (0.215, 1)):
        r = 0.115 + (z - 0.02) * 0.140
        prof += [(r - 0.0015, z - 0.009), (r + 0.0035, z - 0.004), (r + 0.0035, z + 0.004), (r - 0.0010, z + 0.009)]
    prof += [(0.1500, 0.266), (0.1560, 0.268), (0.1600, 0.275), (0.1570, 0.282), (0.1500, 0.283), (0.1465, 0.276), (0.1430, 0.246)]
    p = [mw.spin("bucket", (0, 0, 0), prof, bucket_m, 28, ang=50)]
    p.append(mw.spin("water", (0, 0, 0), [(0.1450, 0.258), (0.050, 0.258), (0.044, 0.2600), (0.038, 0.258), (0.022, 0.258), (0.016, 0.2605), (0.0, 0.2570)], puddle, 24, ang=70))
    for s_ in (-1, 1):
        p.append(mw.puck("ear", (s_ * 0.150, 0, 0.236), 0.040, 0.046, 0.006, 0.012, bucket_m, 0.002, 2, "y", (0, 0, 90 * s_), steps=1))
        p.append(mw.spin("rivet", (s_ * 0.1555, 0, 0.226), [(0.0050, 0), (0.0040, 0.0022), (0, 0.0028)], bucket_m, 8, "y", (0, 0, 90 * s_)))
    yay_ = [(0.160 * math.cos(t), -0.168 * math.sin(t), 0.246 + 0.0702 * math.sin(t)) for t in (math.pi * k / 14 for k in range(15))]
    p.append(mw.rod("handle", yay_, 0.0032, bucket_m, n=6))
    p.append(mw.rod("grip", yay_[6:9], 0.0080, rubber, n=8))

    def su(cx, cy, r, sd, n=56):
        pts = []
        for k in range(n):
            a = 2 * math.pi * k / n
            q = r * (1 + 0.16 * math.sin(2 * a + sd) + 0.09 * math.sin(3 * a + 2 * sd) + 0.05 * math.sin(5 * a))
            pts.append((cx + q * math.cos(a), cy + q * math.sin(a)))
        return pts

    pts = su(0.09, -0.07, 0.27, 0.6)
    x0, x1, y0, y1 = min(a for a, _ in pts), max(a for a, _ in pts), min(b for _, b in pts), max(b for _, b in pts)
    pts = [(-0.20 + 0.62 * (a - x0) / (x1 - x0), -0.38 + 0.60 * (b - y0) / (y1 - y0)) for a, b in pts]
    p.append(mw.slab("puddle", pts, 0.0032, puddle, 0.0045, loc=(0, 0, 0.0005), bottom=False, ang=80))
    for cx, cy, r, sd in ((-0.265, -0.180, 0.052, 1.5), (-0.225, 0.090, 0.024, 0.3), (0.300, 0.175, 0.018, 2.0), (-0.190, -0.300, 0.017, 1.0)):
        q = su(cx, cy, r, sd, 14)
        if r > 0.05:
            d = -0.33 - min(a for a, _ in q)
            q = [(a + d, b) for a, b in q]
        p.append(mw.slab("drop", q, 0.0030, puddle, 0.0035, loc=(0, 0, 0.0005), bottom=False, ang=80))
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
    # Gazino avizesi: torna gövde, S kollar, mum çanakları, boncuk dizileri ve kesme kristaller.
    p = [mw.spin("rose", (0, 0, 0), [(0.014, -0.052), (0.030, -0.048), (0.040, -0.034), (0.072, -0.026), (0.086, -0.014), (0.090, -0.006), (0.090, 0)], brass, 24, ang=50)]
    p.append(mw.spin("stem", (0, 0, 0), [(0, -0.700), (0.012, -0.692), (0.022, -0.672), (0.014, -0.652), (0.030, -0.640), (0.060, -0.610), (0.064, -0.580), (0.044, -0.556), (0.024, -0.546), (0.034, -0.530), (0.050, -0.505), (0.046, -0.478), (0.022, -0.452), (0.016, -0.440), (0.028, -0.426), (0.028, -0.414), (0.013, -0.402), (0.011, -0.300), (0.022, -0.286), (0.022, -0.274), (0.011, -0.260), (0.011, -0.050)], brass, 18, ang=60))
    for r, z, t in ((0.418, -0.622, 0.0105), (0.200, -0.722, 0.0085)):
        p.append(mw.spin("ring", (0, 0, z), [(r + t * math.cos(a), t * 1.5 * math.sin(a)) for a in (2 * math.pi * k / 6 for k in range(7))], brass, 40, ang=80))

    def kristal(x, y, z, r, h, n=6):
        # Kesme damla: üstte kısa, altta uzun piramit; yüzler keskin
        p.append(mw.spin("drop", (x, y, z), [(0, -h * 0.62), (r, 0), (r * 0.45, h * 0.30), (0, h * 0.38)], crystal, n, ang=10))

    kristal(0, 0, -0.808, 0.046, 0.148, 8)
    p.append(mw.rod("wire", [(0, 0, -0.70), (0, 0, -0.76)], 0.003, brass, n=4))
    for k in range(8):
        a = k * math.pi / 4
        c, s = math.cos(a), math.sin(a)
        arm = [(0.045, -0.500), (0.120, -0.462), (0.200, -0.480), (0.270, -0.560), (0.350, -0.632), (0.408, -0.626), (0.420, -0.602)]
        p.append(mw.rod("arm", [(c * r, s * r, z) for r, z in arm], [0.0090, 0.0075, 0.0070, 0.0070, 0.0070, 0.0070, 0.0075], brass, n=6, sub=2, caps=False))
        p.append(mw.spin("cup", (c * 0.42, s * 0.42, 0), [(0.007, -0.612), (0.012, -0.602), (0.028, -0.594), (0.030, -0.588), (0.027, -0.586), (0.014, -0.590), (0.015, -0.574), (0.012, -0.572)], brass, 12, ang=50))
        p.append(mw.spin("candle", (c * 0.42, s * 0.42, 0), [(0.0112, -0.582), (0.0112, -0.514), (0.0085, -0.508), (0, -0.508)], old_white, 8))
        p.append(mw.spin("flame", (c * 0.42, s * 0.42, 0), [(0.006, -0.510), (0.0155, -0.496), (0.0155, -0.482), (0.008, -0.462), (0, -0.446)], warm, 8, ang=80))
        kristal(c * 0.42, s * 0.42, -0.664, 0.0135, 0.058)
        kristal(c * 0.2, s * 0.2, -0.762, 0.0125, 0.056)
        b = a + math.pi / 4
        for q in range(1, 8):
            # Kollar arası boncuk dizisi
            t = q / 8
            x, y = 0.42 * (c * (1 - t) + math.cos(b) * t), 0.42 * (s * (1 - t) + math.sin(b) * t)
            p.append(mw.spin("bead", (x, y, -0.640 - 0.16 * t * (1 - t) * 1.6), [(0, -0.0085), (0.0085, 0), (0, 0.0085)], crystal, 5, ang=10))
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
    # Kadife ip ve iki pirinç dikme: kademeli taban, bilezikler, topuz, kancalı uçlar.
    p = []
    for sx in (-0.6, 0.6):
        p.append(mw.spin("post", (sx, 0, 0), [(0.147, 0), (0.150, 0.004), (0.150, 0.014), (0.143, 0.021), (0.120, 0.027), (0.070, 0.034), (0.052, 0.040), (0.046, 0.052), (0.034, 0.062), (0.026, 0.082), (0.0200, 0.100), (0.0200, 0.800), (0.027, 0.806), (0.027, 0.816), (0.0225, 0.822), (0.0225, 0.836), (0.034, 0.842), (0.036, 0.850), (0.036, 0.886), (0.034, 0.894), (0.024, 0.900), (0.017, 0.912), (0.017, 0.920), (0.030, 0.930), (0.0375, 0.948), (0.0385, 0.962), (0.034, 0.980), (0.020, 0.9935), (0, 0.9975)], brass, 24, ang=42))
        g = -1 if sx > 0 else 1
        p.append(mw.rod("hook", [(sx + g * 0.034, 0, 0.868), (sx + g * 0.052, 0, 0.872), (sx + g * 0.060, 0, 0.862), (sx + g * 0.054, 0, 0.850), (sx + g * 0.044, 0, 0.852)], 0.0050, brass, n=6, sub=2))
    pts = [(x / 10 * 0.52, 0, 0.60 + 0.235 * (x / 10) ** 2) for x in range(-10, 11)]
    p.append(mw.rod("rope", pts, 0.0225, velvet, n=12, sub=0))
    for s_ in (-1, 1):
        a, b = Vector(pts[0 if s_ < 0 else -1]), Vector(pts[1 if s_ < 0 else -2])
        d = (a - b).normalized()
        q = [a - d * 0.030, a - d * 0.028, a + d * 0.004, a + d * 0.014, a + d * 0.022, a + d * 0.026]
        p.append(mw.rod("ferrule", q, [0.0235, 0.0265, 0.0265, 0.0200, 0.0090, 0.0060], brass, n=12))
    return "VelvetRope", p


@asset
def drink_cart():
    # Pirinç içki arabası: köşesi yuvarlak tepsiler, küpeşte, tekerler, şişeler, kesme bardaklar, buz kovası.
    p = []
    for z in (0.28, 0.78):
        path = mw.rrect(0.836, 0.446, 0.045, 4)
        p.append(mw.puck("shelf", (0, 0, z - 0.0125), 0.826, 0.436, 0.025, 0.042, wood_dark, 0.002, 4, steps=1, bottom=True))
        p.append(mw.sweep("edge", path, [(0.004, -0.016), (0.004, 0.014), (-0.002, 0.017), (-0.006, 0.014), (-0.006, -0.016)], brass, at=z))
        p.append(mw.rod("rail", [(x, y, z + 0.062) for x, y, _, _ in mw.rrect(0.830, 0.440, 0.045, 3)], 0.0055, brass, n=6, closed=True))
        for x in (-0.2, 0.0, 0.2):
            for sy in (-0.220, 0.220):
                p.append(mw.rod("pin", [(x, sy, z + 0.010), (x, sy, z + 0.062)], 0.0042, brass, n=5, caps=False))
    for sx in (-0.405, 0.405):
        for sy in (-0.210, 0.210):
            p.append(mw.spin("leg", (sx, sy, 0), [(0.0, 0.082), (0.015, 0.084), (0.015, 0.096), (0.0115, 0.102), (0.0115, 0.255), (0.016, 0.260), (0.016, 0.300), (0.0115, 0.305), (0.0115, 0.755), (0.016, 0.760), (0.016, 0.800), (0.0115, 0.805), (0.0115, 0.898), (0.0075, 0.905), (0.0150, 0.915), (0.0165, 0.926), (0.0110, 0.938), (0, 0.942)], brass, 10, ang=45))
            p.append(mw.spin("wheel", (sx, sy, 0.045), [(0.030, -0.011), (0.041, -0.011), (0.045, -0.007), (0.045, 0.007), (0.041, 0.011), (0.030, 0.011)], wood_dark, 18, "y"))
            p.append(mw.spin("rim", (sx, sy, 0.045), [(0, -0.009), (0.031, -0.009), (0.031, 0.009), (0.012, 0.009), (0.010, 0.014), (0, 0.015)], brass, 14, "y"))
            for g in (-1, 1):
                p.append(mw.cb("fork", (sx, sy + g * 0.0165, 0.066), (0.013, 0.003, 0.050), brass, 0.001))
            p.append(mw.cb("yoke", (sx, sy, 0.088), (0.015, 0.036, 0.006), brass, 0.0015))
    # İtme kolu
    p.append(mw.rod("handle", [(0.405, -0.150, 0.842), (0.432, -0.135, 0.880), (0.437, -0.080, 0.890), (0.437, 0.080, 0.890), (0.432, 0.135, 0.880), (0.405, 0.150, 0.842)], 0.0075, brass, n=8, sub=2))

    def bottle(x, y, z, m, h=0.2, r=0.036, omuz=0.045):
        t = h + 0.09
        p.append(mw.spin("bottle", (x, y, z), [(0, 0), (r * 0.88, 0), (r, 0.006), (r, h * 0.20), (r, h - omuz * 0.4), (r * 0.80, h), (r * 0.44, h + omuz * 0.5), (r * 0.36, h + omuz), (r * 0.36, t - 0.012), (r * 0.44, t - 0.010), (r * 0.44, t), (0, t)], m, 14, ang=50))
        p.append(mw.spin("cork", (x, y, z + t - 0.002), [(r * 0.40, 0), (r * 0.46, 0.006), (r * 0.46, 0.019), (r * 0.34, 0.0245), (0, 0.0245)], brass, 10))
        p.append(mw.spin("label", (x, y, z), [(r, h * 0.26), (r + 0.0007, h * 0.265), (r + 0.0007, h * 0.68), (r, h * 0.685)], crystal, 14))
        p.append(mw.spin("stripe", (x, y, z), [(r + 0.0006, h * 0.56), (r + 0.0012, h * 0.565), (r + 0.0012, h * 0.60), (r + 0.0006, h * 0.605)], brass, 14))

    top, alt = 0.7925, 0.2925
    bottle(-0.3, 0.09, top, bottle_a)
    bottle(-0.2, 0.12, top, bottle_g, 0.2325, 0.033)
    bottle(-0.1, 0.09, top, bottle_a, 0.15, 0.044, 0.03)
    bottle(-0.28, 0.05, alt, bottle_g, 0.23, 0.033)
    bottle(-0.16, 0.05, alt, bottle_a)
    bottle(-0.04, 0.05, alt, bottle_g, 0.2)
    # Buz kovası: kulplu, içi boş, buzlu
    p.append(mw.spin("bucket", (0.22, 0.06, top), [(0, 0), (0.060, 0), (0.064, 0.005), (0.070, 0.045), (0.073, 0.047), (0.073, 0.053), (0.071, 0.055), (0.081, 0.140), (0.086, 0.146), (0.086, 0.152), (0.080, 0.154), (0.075, 0.148), (0.071, 0.110)], brass, 24, ang=45))
    p.append(mw.spin("ice_bed", (0.22, 0.06, top), [(0.073, 0.118), (0, 0.130)], crystal, 12))
    for s_ in (-1, 1):
        p.append(mw.rod("ear", [(0.22 + s_ * 0.080, 0.06, top + 0.125), (0.22 + s_ * 0.100, 0.06, top + 0.118), (0.22 + s_ * 0.098, 0.06, top + 0.085), (0.22 + s_ * 0.076, 0.06, top + 0.080)], 0.0045, brass, n=6, sub=2, caps=False))
    for k, (x, y) in enumerate(((0.195, 0.045), (0.25, 0.04), (0.225, 0.092), (0.18, 0.085))):
        p.append(mw.cb("ice", (x, y, top + 0.142 + 0.004 * (k % 2)), (0.040, 0.040, 0.040), crystal, 0.005, rot=(20 * k, 30, 15 * k)))
    # Kesme kristal bardaklar; içinde içki
    for x in (-0.22, -0.08, 0.06):
        p.append(mw.spin("glass", (x, -0.1, top), [(0, 0), (0.024, 0), (0.026, 0.006), (0.0285, 0.050), (0.0300, 0.056), (0.0310, 0.090), (0.0290, 0.090), (0.0278, 0.066)], crystal, 10, ang=25))
        p.append(mw.spin("drink", (x, -0.1, top), [(0.0282, 0.070), (0, 0.070)], bottle_a, 10))
    # Alt rafta tepside iki ters bardak ve havlu
    p.append(mw.spin("tray", (0.20, 0.0, alt), [(0.120, 0), (0.128, 0.004), (0.130, 0.014), (0.126, 0.015), (0.120, 0.006), (0, 0.005)], brass, 24, ang=50))
    for x, y in ((0.155, 0.03), (0.235, 0.045), (0.205, -0.045)):
        p.append(mw.spin("glass2", (x, y, alt + 0.005), [(0.0310, 0), (0.0300, 0.036), (0.0285, 0.042), (0.0260, 0.080), (0.0240, 0.086), (0, 0.086)], crystal, 10, ang=25))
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
    # 0,6 x 0,45 x 0,4 sipariş paketi, köken ortada
    f = -0.225
    p = koli(0.602, 0.45, 0.403, butter, 9)
    p.append(mw.puck("label", (0.140, f, 0.030), 0.20, 0.145, 0.0014, 0.007, paper, bev=0.0005, s=2, axis="y", steps=1))
    p.append(mw.tile("head", (0.140, f - 0.0016, 0.087), 0.176, 0.014, coral))
    for u, v, a in ((-0.030, 0.062, 0.116), (-0.040, 0.050, 0.096), (-0.034, 0.038, 0.108)):
        p.append(mw.tile("txt", (0.140 + u, f - 0.0016, 0.030 + v - 0.012), a, 0.0055, ink))
    for k in range(17):
        p.append(mw.tile("bar", (0.140 - 0.080 + k * 0.0100, f - 0.0016, -0.012), 0.0024 + 0.0026 * ((k * 5) % 3), 0.036, ink))
    # Kırılır mührü: yuvarlak halka içinde yıldız
    o = mw.sweep("stamp", mw.rrect(0.094, 0.094, 0.047, 5), [(-0.0045, 0), (-0.0045, 0.0009), (0.0045, 0.0009), (0.0045, 0)], coral, plane="xz")
    o.location, o.rotation_euler = (-0.190, f, 0.075), (0, math.radians(8), 0)
    p.append(o)
    st = [((0.030 if k % 2 == 0 else 0.0125) * math.sin(-k * math.pi / 5), (0.030 if k % 2 == 0 else 0.0125) * math.cos(-k * math.pi / 5)) for k in range(10)]
    p.append(mw.slab("star", st, 0.0009, coral, 0, "y", (-0.190, f, 0.075), (0, 8, 0), bottom=False))
    # Sicim: iki tur ve düğüm
    for x in (-0.062, -0.052):
        path = [(-0.2275, -0.2015 + 0.006), (0.2275, -0.2015 + 0.006), (0.2275, 0.2025), (-0.2275, 0.2025)]
        p.append(mw.rod("twine", [(x, a, b) for a, b in path], 0.0024, paper, n=5, closed=True))
    p.append(mw.sphere("knot", (-0.057, -0.2285, 0.06), (0.018, 0.009, 0.014), paper, segs=8))
    for s_ in (-1, 1):
        p.append(mw.rod("bow", [(-0.057, -0.2290, 0.060), (-0.057 + s_ * 0.022, -0.2300, 0.078), (-0.057 + s_ * 0.040, -0.2295, 0.066), (-0.057 + s_ * 0.022, -0.2300, 0.054), (-0.057, -0.2290, 0.060)], 0.0021, paper, n=5, sub=3))
        p.append(mw.rod("end", [(-0.057, -0.2290, 0.060), (-0.057 + s_ * 0.012, -0.2295, 0.030), (-0.057 + s_ * 0.020, -0.2285, 0.006)], 0.0021, paper, n=5, sub=2))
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


def chip(p, x, y, z, m, seed, top=True):
    """Kil fiş: yuvarlak kenar, yana ve üste dönen sekiz krem leke; en üsttekinde iç halka oluğu."""
    R_, H, spot = 0.0206, 0.0087, 9.0
    ang, sp = [], []
    for k in range(8):
        c = k * 45
        for a, s_ in ((c - spot, True), (c, True), (c + spot, False), (c + 22.5, False)):
            ang.append(math.radians(a) + seed)
            sp.append(s_)
    prof = [(R_ - 0.0011, 0.0), (R_, 0.0013), (R_, H - 0.0015), (R_ - 0.0012, H)]
    spots = 3
    if top:
        prof += [(0.0150, H), (0.0146, H - 0.0006), (0.0139, H - 0.0006), (0.0135, H - 0.0001)]
        spots = 4
    else:
        prof.append((R_ - 0.0042, H))
    n = len(ang)
    vs = [(r * math.cos(a), r * math.sin(a), h) for r, h in prof for a in ang]
    fs, fm = [], []
    for i in range(len(prof) - 1):
        for j in range(n):
            fs.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
            fm.append(1 if sp[j] and i < spots + (0 if top else 1) else 0)
    if top:
        fs.append(tuple(range((len(prof) - 1) * n, len(prof) * n)))
        fm.append(0)
    p.append(mw.raw("chip", vs, fs, [m, cream], 40, (x, y, z - H / 2 - 0.0001), fm=fm))


@asset
def dev_chips():
    p = []
    random.seed(2)
    for i, (x, y, n, m) in enumerate(((0, 0, 6, chip_r), (0.045, 0.012, 4, chip_b), (0.018, -0.042, 3, chip_g))):
        for k in range(n):
            chip(p, x + random.uniform(-0.0012, 0.0012), y + random.uniform(-0.0012, 0.0012), 0.0045 + k * 0.0088, m, random.uniform(0, 1), top=k == n - 1)
    return "Dev_Chips", p


def pip(name, x, y, z, s, m, kind, up=True):
    """Kart işareti (kupa ya da karo): 0,25 mm kabartma, yazı yok."""
    if kind == "karo":
        pts = [(0, -1.25), (0.33, -0.55), (0.9, 0), (0.33, 0.55), (0, 1.25), (-0.33, 0.55), (-0.9, 0), (-0.33, -0.55)]
    else:
        pts = []
        for k in range(16):
            t = -2 * math.pi * (k + 0.5) / 16 + math.pi
            pts.append((math.sin(t) ** 3, (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 15))
        pts = pts if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(pts, pts[1:] + pts[:1])) > 0 else pts[::-1]
    o = mw.slab(name, [(a * s, b * s) for a, b in pts], 0.00025, m, 0, bottom=False)
    o.location = (x, y, z)
    if not up:
        o.rotation_euler = (math.pi, 0, 0)
    return o


def card_back(p, x, y, z, w, h, m, rot=0.0):
    """Kart sırtı: ince çerçeve ve baklava örgü; örgü araları renkli, çizgiler kağıt renginde."""
    c, s_ = math.cos(math.radians(rot)), math.sin(math.radians(rot))

    def at(o, dx=0.0, dy=0.0):
        o.location = (x + dx * c - dy * s_, y + dx * s_ + dy * c, z)
        o.rotation_euler = (0, 0, math.radians(rot))
        p.append(o)

    sec = [(-0.0006, 0.0), (-0.0006, 0.0003), (0.0006, 0.0003), (0.0006, 0.0)]
    at(mw.sweep("line", mw.rrect(w, h, 0.003, 2), [(a * 1.3, b) for a, b in sec], m))
    iw, ih, nx, ny = w - 0.006, h - 0.006, 4, 6
    gx, gy = iw / nx, ih / ny
    for j in range(-ny, ny + 1):
        for i in range(-nx, nx + 1):
            if (i + j) % 2:
                continue
            cx, cy = i * gx / 2, j * gy / 2
            q = [(cx + a * gx * 0.43, cy + b * gy * 0.43) for a, b in ((0, -1), (1, 0), (0, 1), (-1, 0))]
            q = [(min(iw / 2, max(-iw / 2, a)), min(ih / 2, max(-ih / 2, b))) for a, b in q]
            q = [v for k, v in enumerate(q) if v != q[k - 1]]
            if len(q) > 2 and abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1]))) > 1e-7:
                at(mw.raw("dia", [(a, b, 0.00025) for a, b in q], [tuple(range(len(q)))], m))


@asset
def dev_deck():
    # Deste: kenarı kart kart okunan, hafif kaymış yığın; yanında yüzü açık tek kart.
    p, H, n = [], 0.0185, 4
    random.seed(5)
    vs, fs = [], []
    path = mw.rrect(0.062, 0.088, 0.0045, 3)
    c = len(path)
    rows = []
    for k in range(n):
        dx, dy = random.uniform(-0.0008, 0.0008), random.uniform(-0.0008, 0.0008)
        a, b = k * H / n, (k + 1) * H / n
        rows += [(dx, dy, -0.0006, a), (dx, dy, 0, a + 0.0006), (dx, dy, 0, b - 0.0006), (dx, dy, -0.0006, b)]
    for dx, dy, off, h in rows:
        vs += [(x + dx + nx * off, y + dy + ny * off, h) for x, y, nx, ny in path]
    fs = [(k * c + j, k * c + (j + 1) % c, (k + 1) * c + (j + 1) % c, (k + 1) * c + j) for k in range(len(rows) - 1) for j in range(c)]
    fs.append(tuple(range((len(rows) - 1) * c, len(rows) * c)))
    p.append(mw.raw("deck", vs, fs, paper, 30))
    card_back(p, rows[-1][0], rows[-1][1], H, 0.055, 0.081, chip_r)
    p.append(mw.puck("loose", (0.030, -0.045, 0), 0.062, 0.088, 0.0013, 0.0045, paper, bev=0.0004, s=3, rot=(0, 0, 24), steps=1))
    a = math.radians(24)
    for u, v, s_, k in ((0, 0, 0.0125, "kupa"), (-0.0225, 0.034, 0.0040, "kupa"), (0.0225, -0.034, 0.0040, "kupa")):
        o = pip("pip", 0.030 + u * math.cos(a) - v * math.sin(a), -0.045 + u * math.sin(a) + v * math.cos(a), 0.0013, s_, chip_r, k)
        o.rotation_euler = (0, 0, a + (math.pi if v < -0.01 else 0))
        p.append(o)
    p.append(mw.cb("dia", (0, 0, H + 0.0005), (0.017, 0.017, 0.0010), paper, 0.0003, rot=(0, 0, 45)))
    p.append(mw.cb("dia2", (0, 0, H + 0.0010), (0.010, 0.010, 0.0008), chip_r, 0.0002, rot=(0, 0, 45)))
    return "Dev_CardDeck", p


@asset
def dev_plate():
    # Obur misafirin tabağı: seramik tabak (bordo halka), susamlı börekler, katlı peçete, çay.
    prof = [(0.066, 0.0), (0.072, 0.0015), (0.098, 0.0085), (0.1135, 0.0135), (0.1150, 0.0160), (0.1125, 0.0175), (0.098, 0.0140), (0.074, 0.0085), (0.066, 0.0070), (0, 0.0070)]
    p = [mw.spin("plate", (0, 0, 0), prof, stoneware, 36, ang=50)]
    p.append(mw.spin("band", (0, 0, 0.0008), [(0.1050, 0.01580), (0.1010, 0.01475)], chip_r, 36))
    random.seed(8)

    def borek(x, y, z, rot, tilt=0.0):
        L, w, h = 0.076, 0.040, 0.030
        rings = []
        for k in range(8):
            t = k / 7 * 2 - 1
            s_ = max(0.30, (1 - abs(t) ** 3.2) ** 0.5)
            rings.append((h * s_ * (1 + 0.05 * (k % 2)), w * s_ * (1 + 0.04 * ((k + 1) % 2)), 0.5 * min(h, w) * s_ * 0.95, t * L / 2))
        o = mw.rr("borek", (0, 0, 0), rings, pastry, s=2, ang=60)
        o.rotation_euler = (math.radians(tilt), math.radians(90), math.radians(rot))
        o.location = (x, y, z)
        p.append(o)
        c, s2 = math.cos(math.radians(rot)), math.sin(math.radians(rot))
        for q in range(4):
            u, v = random.uniform(-0.024, 0.024), random.uniform(-0.009, 0.009)
            p.append(mw.raw("susam", [(-0.0026, 0, 0), (0, -0.0014, 0.0005), (0.0026, 0, 0), (0, 0.0014, 0.0005), (0, 0, 0.0016)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], stoneware, 80, (x + u * c - v * s2, y + u * s2 + v * c, z + 0.0146), (0, 0, random.uniform(0, 180))))

    for k in range(6):
        a = math.radians(k * 60 + 8)
        borek(0.056 * math.cos(a), 0.056 * math.sin(a), 0.0225, k * 60 + 98)
    borek(0.004, -0.002, 0.0505, 28)
    p.append(mw.puck("nap", (-0.171, -0.020, 0), 0.090, 0.120, 0.0032, 0.004, cloth_w, bev=0.0012, s=2, rot=(0, 0, 8), steps=1))
    p.append(mw.puck("nap2", (-0.1735, -0.018, 0.0030), 0.080, 0.112, 0.0030, 0.004, cloth_w, bev=0.0012, s=2, rot=(0, 0, 5), steps=1))
    p.append(mw.spin("saucer", (0.17, 0.03, 0), [(0.024, 0), (0.030, 0.0012), (0.0425, 0.0062), (0.0450, 0.0080), (0.0425, 0.0088), (0.030, 0.0050), (0, 0.0046)], stoneware, 24, ang=50))
    p.append(mw.spin("sband", (0.17, 0.03, 0.0006), [(0.0400, 0.0080), (0.0378, 0.0073)], chip_r, 24))
    tea = [(0, 0.0046), (0.0150, 0.0046), (0.0185, 0.0075), (0.0215, 0.022), (0.0185, 0.045), (0.0205, 0.070), (0.0232, 0.0835), (0.0224, 0.0840), (0.0195, 0.070)]
    p.append(mw.spin("tea", (0.17, 0.03, 0), tea, chip_r, 20, ang=60))
    p.append(mw.disc("teatop", (0.17, 0.03, 0.0735), 0.0203, wood_dark, 20))
    return "Dev_Plate", p


@asset
def dev_borek():
    # Oburun elindeki kol böreği: köken alt ucu, 0,15 m; ısırdıkça kısalır (Unity y ölçeği), kağıdı ayrı model.
    rings = []
    for k in range(15):
        t = k / 14
        e = max(0.45, min(1, math.sin(math.pi * min(1, max(0, t * 0.94 + 0.03))) * 3.2))
        r = 0.0225 * e * (1 + 0.045 * (k % 2))
        rings.append((2 * r, 2 * r * 0.92, r * 0.90, 0.004 + t * 0.146))
    p = [mw.rr("borek", (0, 0, 0), rings, pastry, s=3, ang=70)]
    random.seed(4)
    for q in range(16):
        a, z = random.uniform(0, 360), random.uniform(0.07, 0.138)
        c, s2 = math.cos(math.radians(a)), math.sin(math.radians(a))
        p.append(mw.raw("susam", [(-0.0026, 0, 0), (0, -0.0014, 0.0005), (0.0026, 0, 0), (0, 0.0014, 0.0005), (0, 0, 0.0016)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], stoneware, 80, (0.0222 * c, 0.0212 * s2, z), (90, 0, a + 90)))
    return "Dev_Borek", p


@asset
def dev_borek_paper():
    # Böreğin alt yarısını saran yağlı kağıt: ağzı dalgalı, bir köşesi kıvrık.
    v, f, n = [], [], 28
    for i, (r, z) in enumerate(((0.0215, 0.0), (0.0250, 0.012), (0.0258, 0.045), (0.0268, 0.080), (0.0292, 0.092))):
        for k in range(n):
            a = 2 * math.pi * k / n
            wave = (0.0016 * math.sin(a * 5 + i) + 0.0010 * math.sin(a * 9)) * (0.3 + i * 0.25)
            top = (0.010 * math.sin(a * 2 + 0.6) + 0.004 * math.sin(a * 5)) if i == 4 else 0
            v.append(((r + wave) * math.cos(a), (r + wave) * math.sin(a), z + top))
    for i in range(4):
        for k in range(n):
            a, b = i * n + k, i * n + (k + 1) % n
            f += [(a, b, b + n, a + n), (a + n, b + n, b, a)]
    f.append(tuple(range(n))[::-1])
    return "Dev_BorekPaper", [mw.raw("kagit", v, f, paper, 60)]


@asset
def dev_card():
    # Tek kart: üst yüz desenli arka, alt yüz sayı tarafı (kart açılınca 180 döner)
    p = [mw.puck("card", (0, 0, -0.0012), 0.09, 0.128, 0.0024, 0.0062, paper, bev=0.0007, s=4, steps=1, bottom=True)]
    card_back(p, 0, 0, 0.0012, 0.080, 0.118, chip_b)
    p.append(mw.cb("dia", (0, 0, 0.0016), (0.024, 0.024, 0.0010), paper, 0.0003, rot=(0, 0, 45)))
    p.append(mw.cb("dia2", (0, 0, 0.0019), (0.015, 0.015, 0.0008), chip_b, 0.0003, rot=(0, 0, 45)))
    for x, y, s_ in ((0, 0, 0.0195), (-0.033, 0.050, 0.0062), (0.033, -0.050, 0.0062)):
        p.append(pip("pip", x, y, -0.0012, s_, chip_r, "karo", up=False))
    o = mw.sweep("fline", mw.rrect(0.060, 0.098, 0.004, 2), [(-0.0004, 0.0), (-0.0004, 0.0003), (0.0004, 0.0003), (0.0004, 0.0)], chip_r)
    o.location, o.rotation_euler = (0, 0, -0.0012), (math.pi, 0, 0)
    p.append(o)
    return "Dev_Card", p


@asset
def dev_money():
    # Sepetteki para: kağıt bantlı, kenarı tabaka tabaka desteler
    p = []
    random.seed(11)
    for i, (x, y, z, a) in enumerate(((-0.12, -0.06, 0.02, 8), (0.05, -0.07, 0.02, -12), (0.13, 0.06, 0.02, 80), (-0.06, 0.07, 0.02, -4), (0.0, 0.0, 0.06, 25), (-0.11, 0.03, 0.06, 95), (0.1, -0.01, 0.06, -20))):
        L, W, H, n = 0.158, 0.0735, 0.0365, 5
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        path = [(-L / 2, -W / 2), (L / 2, -W / 2), (L / 2, W / 2), (-L / 2, W / 2)]
        rows = []
        for k in range(n):
            dx, dy = (random.uniform(-0.0022, 0.0022), random.uniform(-0.0012, 0.0012))
            b, t = k * H / n, (k + 1) * H / n
            rows += [(dx, dy, 0.0011, b), (dx, dy, 0, b + 0.0014), (dx, dy, 0, t - 0.0014), (dx, dy, 0.0011, t)]
        vs = [(px * (1 - 2 * o / L) + dx, py * (1 - 2 * o / W) + dy, h - H / 2) for dx, dy, o, h in rows for px, py in path]
        # Uçlar hafif kabarık: bant ortayı sıkıyor
        vs = [(vx, vy, vz * (1 + 0.05 * (abs(vx) > 0.05))) for vx, vy, vz in vs]
        fs = [(k * 4 + j, k * 4 + (j + 1) % 4, (k + 1) * 4 + (j + 1) % 4, (k + 1) * 4 + j) for k in range(len(rows) - 1) for j in range(4)] + [(3, 2, 1, 0), tuple(range(len(vs) - 4, len(vs)))]
        p.append(mw.raw("wad", vs, fs, money, 25, (x, y, z), (0, 0, a)))
        p.append(mw.cb("band", (x, y, z), (0.024, 0.0775, 0.0392), paper, 0.0022, rot=(0, 0, a)))
        # Üst banknotun baskısı: çerçeve ve iki madalyon
        top = z + H / 2 * 1.05 + 0.0002
        o = mw.sweep("frame", mw.mitre([(-0.070, -0.028), (0.070, -0.028), (0.070, 0.028), (-0.070, 0.028)]), [(-0.0012, 0), (-0.0012, 0.0006), (0.0012, 0.0006), (0.0012, 0)], chip_g)
        o.location, o.rotation_euler = (x + rows[-1][0] * ca, y + rows[-1][0] * sa, top), (0, 0, math.radians(a))
        p.append(o)
        for u in (-0.040, 0.040):
            d = mw.disc("med", (x + u * ca, y + u * sa, top + 0.0005), 0.0145, chip_g, 14)
            d.scale = (0.8, 1.0, 1)
            d.rotation_euler = (0, 0, math.radians(a))
            p.append(d)
            d = mw.disc("med2", (x + u * ca, y + u * sa, top + 0.0009), 0.0095, money, 12)
            d.scale = (0.8, 1.0, 1)
            d.rotation_euler = (0, 0, math.radians(a))
            p.append(d)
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


def koli(w, d, h, tp, seed):
    """Oluklu mukavva koli: kapakları yarıktan ayrık, ağız çizgisi görünen, bandı ucundan yırtık gövde. Köken ortada."""
    random.seed(seed)
    p = [mw.gbox("box", (0, 0, 0), (w, d, h - 0.004), karton, r=0.007, steps=1, cuts=(3, 3, 3))]

    def sag(c):
        # Taşınmış koli: yüzler hafif şişkin, köşeler ezik
        u, v, t = c.x / (w / 2), c.y / (d / 2), c.z / (h / 2)
        k = 1 - 0.010 * (abs(u) * abs(v) * abs(t)) ** 3
        return Vector((c.x * k, c.y * k, c.z * k))

    mw.warp(p[0], sag)
    g = 0.0035
    for sy in (-1, 1):
        p.append(mw.cb("flap", (0, sy * (d / 4 + g / 4 - 0.001), h / 2 - 0.0012), (w - 0.012, d / 2 - g - 0.006, 0.0038), karton, 0.0014))
    # Bant: üstte boydan boya, yanlarda aşağı kıvrılıp zikzak biter
    bw, drop = 0.058, 0.105
    p.append(mw.cb("tape", (0, 0, h / 2 + 0.0008), (w + 0.0012, bw, 0.0012), tp, 0.0004))
    for sx in (-1, 1):
        zig = [(-bw / 2, 0), (-bw / 2, -drop)]
        for k in range(1, 6):
            zig.append((-bw / 2 + bw * k / 6, -drop + (0.007 if k % 2 else -0.002) + random.uniform(-0.002, 0.002)))
        zig += [(bw / 2, -drop + 0.004), (bw / 2, 0)]
        p.append(mw.raw("tapeend", [(sx * (w / 2 + 0.0009), y * sx, h / 2 + 0.0012 + z) for y, z in zig], [tuple(range(len(zig)))], tp))
    return p


@asset
def dev_carton():
    # 0,5 m karton koli, köken ortada
    w = 0.5
    f = -w / 2
    p = koli(0.502, 0.500, 0.503, butter, 3)
    p.append(mw.puck("label", (0.100, f, 0.080), 0.17, 0.12, 0.0014, 0.006, paper, bev=0.0005, s=2, axis="y", steps=1))
    for k, (u, v, a, b) in enumerate(((-0.028, 0.034, 0.080, 0.012), (-0.008, 0.012, 0.120, 0.005), (-0.018, 0.000, 0.100, 0.005), (-0.030, -0.012, 0.076, 0.005))):
        p.append(mw.tile("txt", (0.100 + u, f - 0.0016, 0.080 + v), a, b, ink))
    for k in range(11):
        p.append(mw.tile("bar", (0.100 - 0.066 + k * 0.0085, f - 0.0016, 0.080 - 0.038), 0.0022 + 0.0022 * ((k * 7) % 3), 0.022, ink))
    # "Bu taraf yukarı" okları ve yer çizgisi, bardak işareti
    for x in (-0.165, -0.115):
        p.append(mw.slab("arrow", [(x - 0.007, -0.165), (x + 0.007, -0.165), (x + 0.007, -0.105), (x + 0.021, -0.105), (x, -0.075), (x - 0.021, -0.105), (x - 0.007, -0.105)], 0.0008, coral, 0, "y", (0, f - 0.0002, 0), bottom=False))
    p.append(mw.tile("line", (-0.140, f - 0.0010, -0.178), 0.085, 0.007, coral))
    # Taşıma deliği: kabartma çerçeve ve koyu yarık
    for sx in (-1, 1):
        pts = mw.rrect(0.096, 0.030, 0.015, 3)
        o = mw.sweep("grip", pts, [(-0.0035, 0), (-0.0035, 0.0012), (0.0035, 0.0012), (0.0035, 0)], karton, plane="xz")
        o.location, o.rotation_euler = (sx * (w / 2 + 0.0016), 0.0, 0.055), (0, 0, math.radians(90 * sx))
        p.append(o)
        o = mw.raw("griphole", [(x, -0.0006, y) for x, y, _, _ in pts], [tuple(range(len(pts)))], ink)
        o.location, o.rotation_euler = (sx * (w / 2 + 0.0016), 0.0, 0.055), (0, 0, math.radians(90 * sx))
        p.append(o)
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
    # Bar taburesi, oturak 0,76 m; oturak hafif yamuk. Kademeli taban, perçinli pirinç çember, fitilli minder.
    p = [mw.spin("base", (0, 0, 0), [(0.196, 0), (0.200, 0.004), (0.200, 0.014), (0.192, 0.022), (0.150, 0.029), (0.086, 0.038), (0.060, 0.050), (0.044, 0.070), (0.034, 0.090), (0.0265, 0.100), (0.0265, 0.455), (0.031, 0.458)], chrome, 32, ang=42)]
    p.append(mw.spin("collar", (0, 0, 0), [(0.026, 0.448), (0.036, 0.452), (0.037, 0.460), (0.033, 0.468), (0.033, 0.552), (0.037, 0.560), (0.036, 0.568), (0.024, 0.574)], brass, 18, ang=42))
    p.append(mw.spin("post2", (0, 0, 0), [(0.020, 0.570), (0.020, 0.655), (0.060, 0.668), (0.075, 0.690)], chrome, 16))
    p.append(mw.rod("ring", [(0.160 * math.cos(2 * math.pi * k / 28), 0.160 * math.sin(2 * math.pi * k / 28), 0.27) for k in range(28)], 0.0115, brass, n=8, closed=True))
    p.append(mw.spin("ringhub", (0, 0, 0.27), [(0.026, -0.022), (0.034, -0.018), (0.034, 0.018), (0.026, 0.022)], brass, 16))
    for t in (0, 120, 240):
        a = math.radians(t)
        p.append(mw.rod("spoke", [(0.030 * math.cos(a), 0.030 * math.sin(a), 0.27), (0.152 * math.cos(a), 0.152 * math.sin(a), 0.27)], 0.0075, brass, n=6, caps=False))
    seat = []
    seat.append(mw.spin("pan", (0, 0, 0.735), [(0, -0.060), (0.150, -0.060), (0.168, -0.052), (0.176, -0.048), (0.178, -0.044), (0.178, -0.024), (0.174, -0.020)], brass, 32, ang=42))
    for k in range(12):
        a = 30 * k
        o = mw.spin("rivet", (0, 0, 0.735), [(0.0055, 0.1775), (0.0040, 0.1805), (0, 0.1812)], brass, 6, "y")
        for v in o.data.vertices:
            v.co.z -= 0.034
        o.data.transform(mw.Matrix.Rotation(math.radians(a), 4, "Z"))
        seat.append(o)
    seat.append(mw.spin("cushion", (0, 0, 0.735), [(0.170, -0.022), (0.184, -0.014), (0.1895, 0.0), (0.1885, 0.014), (0.1845, 0.0215), (0.1805, 0.0235), (0.181, 0.0275), (0.172, 0.0345), (0.145, 0.0395), (0.090, 0.0418), (0.030, 0.0395), (0.0, 0.0370)], bar_velvet, 36, ang=80))
    seat.append(mw.rod("piping", [(0.1840 * math.cos(2 * math.pi * k / 36), 0.1840 * math.sin(2 * math.pi * k / 36), 0.735 + 0.0245) for k in range(36)], 0.0038, bar_velvet, n=5, closed=True))
    seat.append(mw.spin("btn", (0, 0, 0.735), [(0.016, 0.0375), (0.0165, 0.0415), (0.010, 0.0460), (0, 0.0475)], brass, 12, ang=60))
    q = [(0.035 * a, 0.024 * b) for a, b in ((-1, -1), (0.4, -1.05), (1, -0.9), (1.02, 0.2), (0.95, 1), (-0.3, 0.95), (-1.05, 1.02))]
    seat.append(mw.slab("patch", q, 0.0026, tape, 0.0008, loc=(0.092, -0.070, 0.7752), rot=(1.5, 1.5, 28)))
    tilt = mw.Matrix.Translation((0, 0, 0.735)) @ mw.Matrix.Rotation(math.radians(-3), 4, "Y") @ mw.Matrix.Rotation(math.radians(2.5), 4, "X") @ mw.Matrix.Translation((0, 0, -0.735))
    for o in seat:
        bpy.context.view_layer.update()
        o.matrix_world = tilt @ o.matrix_world
    return "Bar_Stool", p + seat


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
    # Tavandan sarkan lamba: abajuru makine tamburu (delikleri ışır). Köken tavan bağlantısı, 0,85 m aşağı.
    p = [mw.spin("rose", (0, 0, 0), [(0.010, -0.034), (0.030, -0.028), (0.046, -0.014), (0.050, -0.008), (0.050, 0)], brass, 18)]
    p.append(mw.rod("cord", [(0, 0, -0.03), (0, 0, -0.585)], 0.0055, rubber, n=6))
    p.append(mw.spin("neck", (0, 0, 0), [(0.056, -0.662), (0.056, -0.650), (0.044, -0.644), (0.034, -0.636), (0.034, -0.612), (0.027, -0.604), (0.027, -0.590), (0.012, -0.580), (0, -0.580)], brass, 18))
    abajur(p, [(0.153, -0.838), (0.153, -0.722), (0.156, -0.718), (0.156, -0.708), (0.150, -0.702), (0.128, -0.680), (0.092, -0.664), (0.050, -0.656), (0.0, -0.656)], brass, chrome, 28)
    p.append(mw.spin("lip", (0, 0, 0), [(0.148, -0.838), (0.150, -0.846), (0.156, -0.848), (0.160, -0.842), (0.160, -0.834), (0.155, -0.828)], chrome, 28, ang=60))
    for row in range(3):
        for k in range(14):
            # Tambur delikleri, düz yüzlerin ortasında
            a = 360 / 28 * (2 * k + 0.5 + (row % 2))
            o = mw.disc("hole", (0, 0, 0), 0.0068, warm, 6, "y")
            for v in o.data.vertices:
                v.co.y -= 0.153 * math.cos(math.pi / 28) + 0.0006
                v.co.z += -0.812 + 0.034 * row
            o.data.transform(mw.Matrix.Rotation(math.radians(a), 4, "Z"))
            p.append(o)
    p.append(mw.spin("sock", (0, 0, 0), [(0.024, -0.765), (0.026, -0.662)], chrome, 12))
    ampul(p, 0, 0, -0.757, 0.062, 0.138, warm, 14)
    return "Bar_Pendant", p


@asset
def bar_glass():
    # Kalın çeperli seramik kupa, 0,146 m; köken taban ortası, kulp -X. İçkisi ayrı model (Bar_Drink): boşaldıkça kısalır.
    prof = [(0, 0.0022), (0.0335, 0.0022), (0.0350, 0), (0.0385, 0), (0.0425, 0.0045), (0.0446, 0.013), (0.0460, 0.06), (0.0474, 0.132),
            (0.0478, 0.1395), (0.0473, 0.1438), (0.0452, 0.1457), (0.0428, 0.1448), (0.0414, 0.1410), (0.0408, 0.130), (0.0388, 0.024), (0.0345, 0.0125), (0, 0.0115)]
    p = [mw.spin("wall", (0, 0, 0), prof, stoneware, 32, ang=60)]
    pts = [(-0.0440, 0, 0.1180), (-0.0560, 0, 0.1240), (-0.0780, 0, 0.1210), (-0.0905, 0, 0.1010), (-0.0890, 0, 0.0740), (-0.0760, 0, 0.0500), (-0.0580, 0, 0.0380), (-0.0430, 0, 0.0350)]
    p.append(mw.rod("handle", pts, [0.0105, 0.0082, 0.0074, 0.0070, 0.0070, 0.0072, 0.0082, 0.0110], stoneware, n=10, sub=3, caps=False, flat=(1.25, 0.95)))
    return "Bar_Glass", p


@asset
def bar_drink():
    # Kupanın içi: üstte ağızdan hafif taşan köpük. Köken kupanın tabanı; y ölçeğiyle azalır.
    beer = M("Kit_Beer", (0.98, 0.66, 0.14), rough=0.15)
    foam = M("Kit_Foam", (1.0, 0.97, 0.88), rough=0.9)
    p = [mw.spin("beer", (0, 0, 0), [(0, 0.012), (0.0340, 0.0125), (0.0386, 0.024), (0.0404, 0.120), (0.0404, 0.1335), (0, 0.1345)], beer, 24, ang=50)]
    # Köpük: kenarda kabarık, ağızdan hafif taşan yastık
    n, rows = 24, [(0.0408, 0.1300), (0.0404, 0.1375), (0.0380, 0.1440), (0.0310, 0.1490), (0.0200, 0.1515), (0.0095, 0.1522)]
    vs, fs = [], []
    for i, (r, h) in enumerate(rows):
        for j in range(n):
            a = 2 * math.pi * j / n
            q = mw.fbm((math.cos(a) * r, math.sin(a) * r, 0), 75, 3.0, 2)
            vs.append((r * math.cos(a), r * math.sin(a), h + (0.0016 * q if i > 1 else 0)))
    vs.append((0, 0, 0.1512))
    for i in range(len(rows) - 1):
        for j in range(n):
            fs.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
    fs += [((len(rows) - 1) * n + j, (len(rows) - 1) * n + (j + 1) % n, len(vs) - 1) for j in range(n)]
    p.append(mw.raw("foam", vs, fs, foam, 80))
    for k, (x, y, r) in enumerate(((0.014, 0.017, 0.0105), (-0.019, 0.010, 0.0085), (0.021, -0.012, 0.0090), (-0.007, -0.022, 0.0110), (-0.002, 0.002, 0.0070))):
        p.append(mw.sphere("bub", (x, y, 0.1475), (2 * r, 2 * r, 0.0100), foam, segs=10))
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
    p = [mw.spin("rug", (0, 0, 0), [(1.344, 0), (1.350, 0.004), (1.344, 0.010), (1.196, 0.011)], bohca, 56)]
    p.append(mw.spin("rug2", (0, 0, 0), [(1.200, 0.010), (1.196, 0.0145), (1.186, 0.0145), (1.182, 0.012), (0.70, 0.012)], cloth_w, 56))
    # Meşe kaide: süpürgelik, dikmeler, gömme panolar
    p.append(mw.spin("base", (0, 0, 0), [(0.765, 0.0), (0.770, 0.004), (0.770, 0.070), (0.760, 0.080), (0.742, 0.082), (0.742, 0.268), (0.770, 0.270), (0.770, 0.300)], grain_honey, 48))
    p.append(mw.spin("kick", (0, 0, 0.082), [(0.756, -0.004), (0.768, -0.002), (0.772, 0.004), (0.768, 0.010), (0.744, 0.012)], brass, 48, ang=60))
    for k in range(16):
        a = 22.5 * k
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        p.append(mw.cb("stile", (0.750 * c, 0.750 * s, 0.180), (0.034, 0.050, 0.178), grain_honey, 0.005, rot=(0, 0, a)))
    # Minder: dilimli döşeme
    o = mw.spin("seat", (0, 0, 0.28), [(0.770, 0), (0.815, 0.006), (0.842, 0.030), (0.855, 0.075), (0.850, 0.112), (0.828, 0.148), (0.780, 0.168), (0.700, 0.174), (0.560, 0.172), (0.440, 0.162), (0.400, 0.150)], isle_cushion, 64, ang=80)
    for v in o.data.vertices:
        r, a = math.hypot(v.co.x, v.co.y), math.atan2(v.co.y, v.co.x)
        d = (1 - abs(math.sin(4 * (a - math.radians(22.5))))) ** 5 * min(1, max(0, (r - 0.445) / 0.1))
        if v.co.z > 0.02:
            v.co.x, v.co.y = v.co.x * (1 - 0.016 * d * (r > 0.8)), v.co.y * (1 - 0.016 * d * (r > 0.8))
            v.co.z -= 0.016 * d * min(1, max(0, (v.co.z - 0.10) / 0.06))
    p.append(mw.soft(o, 80))
    p.append(mw.rod("piping", [(0.848 * math.cos(2 * math.pi * k / 48), 0.848 * math.sin(2 * math.pi * k / 48), 0.318) for k in range(48)], 0.0075, cloth_w, n=5, closed=True))
    for k in range(8):
        b = math.radians(k * 45)
        p.append(mw.spin("btn", (0.62 * math.cos(b), 0.62 * math.sin(b), 0.450), [(0.021, 0), (0.019, 0.006), (0.010, 0.0095), (0, 0.0105)], duck_y, 10, ang=60))
    # Tambur: sırt dayanağı
    p.append(mw.spin("drum", (0, 0, 0.42), [(0.402, 0), (0.402, 0.066), (0.412, 0.074), (0.412, 0.086), (0.402, 0.094), (0.402, 0.500), (0.412, 0.508), (0.412, 0.520), (0.402, 0.528), (0.402, 0.594), (0.420, 0.608), (0.430, 0.622), (0.430, 0.662), (0.422, 0.670), (0.368, 0.670), (0.360, 0.660), (0.352, 0.560)], drum, 40, ang=42))
    for z in (0.500, 0.934):
        p.append(mw.spin("rib", (0, 0, z), [(0.411, -0.007), (0.417, -0.005), (0.417, 0.005), (0.411, 0.007)], brass, 40))
    for row in range(4):
        for k in range(20):
            a = 360 / 40 * (2 * k + 0.5 + (row % 2))
            o = mw.disc("hole", (0, 0, 0), 0.0165, rubber, 10, "y")
            for v in o.data.vertices:
                v.co.y -= 0.402 * math.cos(math.pi / 40) + 0.0008
                v.co.z += 0.570 + row * 0.098
            o.data.transform(mw.Matrix.Rotation(math.radians(a), 4, "Z"))
            p.append(o)
    # Taşan çamaşır
    core = mw.sphere("core", (0, 0, 1.06), (0.70, 0.70, 0.34), white, segs=24)
    wall = mw.cyl("wall", (0, 0, 0.75), 0.45, 0.68, white, verts=32)
    cl = []
    for k, (m, size, rot) in enumerate(((cloth_s, (1.10, 1.0), 10), (cloth_y, (0.62, 0.55), 50), (cloth_p, (0.55, 0.62), -35))):
        c = R.cloth("spill%d" % k, ((0, 0), (0.17, -0.13), (-0.17, 0.12))[k] + (1.24 + 0.05 * k,), size, m, [core, wall] + cl, frames=44, height=0.03, res=22, stiffness=3, bend=0.03, rot=(0, 0, rot), seed=182 + k)
        cl.append(c)
    R.remove_colliders()
    drop([core, wall])
    # Üstteki bezler alttakinin içinden çıkmasın: çizgili bezin dış yüzüne oturtulur
    from mathutils.bvhtree import BVHTree

    bpy.context.view_layer.update()
    for o in cl:
        mw.apply_mods(o)
    orta = Vector((0, 0, 0.90))
    alt = BVHTree.FromPolygons([cl[0].matrix_world @ v.co for v in cl[0].data.vertices], [f.vertices[:] for f in cl[0].data.polygons])
    for k, o in enumerate(cl[1:]):
        mi, dis = o.matrix_world.inverted(), [(o.matrix_world.to_3x3() @ v.normal).dot(o.matrix_world @ v.co - orta) > 0 for v in o.data.vertices]
        for v, d in zip(o.data.vertices, dis):
            g = o.matrix_world @ v.co
            yon = (g - orta).normalized()
            hit = alt.ray_cast(orta + yon * 1.2, -yon)[0]
            if hit:
                r = (hit - orta).length + 0.006 + 0.003 * k + (0.006 if d else 0)
                v.co = mi @ (orta + yon * max(r, min((g - orta).length, r + 0.012)))
    p += cl
    # Nöbetçi ördek: ön -Y
    z, q = 1.235, 2.0

    def govde(v):
        # Göğüs dolgun, kuyruk kalkık
        t = max(0, v.y / (0.085 * q))
        return Vector((v.x * (1 - 0.45 * t * t), v.y * (1 + 0.10 * t), v.z + 0.075 * t ** 2.2 - 0.10 * t * max(0, v.z)))

    o = mw.sphere("d_body", (0, 0, 0), (0.135 * q, 0.17 * q, 0.105 * q), duck_y, segs=22)
    mw.warp(o, govde).location = (0, 0.02, z + 0.075)
    p.append(o)
    p.append(mw.sphere("d_head", (0, -0.09, z + 0.225), (0.088 * q, 0.09 * q, 0.086 * q), duck_y, segs=20))
    for s_ in (-1, 1):
        o = mw.sphere("d_beak", (0, 0, 0), (0.054 * q, 0.056 * q, 0.014 * q), duck_o, segs=12)
        mw.warp(o, lambda v: Vector((v.x, v.y, v.z + s_ * 0.004 + 2.2 * max(0, -v.y - 0.02) ** 2 * (1 if s_ > 0 else -0.6)))).location = (0, -0.192, z + 0.208)
        p.append(o)
        o = mw.sphere("d_wing", (0, 0, 0), (0.030 * q, 0.10 * q, 0.060 * q), duck_y, segs=14)
        mw.warp(o, lambda v: Vector((v.x, v.y, v.z + 0.9 * max(0, v.y) ** 1.6))).location = (s_ * 0.120, 0.045, z + 0.075)
        p.append(o)
        p.append(mw.sphere("d_eye", (s_ * 0.054, -0.156, z + 0.257), (0.04, 0.028, 0.048), cloth_w, segs=10))
        p.append(mw.sphere("d_pupil", (s_ * 0.052, -0.170, z + 0.255), (0.022, 0.016, 0.026), rubber, segs=8))
    # Minderde unutulanlar: katlı havlular
    p += folded(0.60, -0.20, 0.45, 0.24, 0.20, (cloth_w, cloth_s, cloth_p), 9)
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


fuse_red = mw.emit("Kit_EmitFuse", (1.0, 0.10, 0.04), 2.5)


@asset
def fuse_box():
    # Duvara asılı eski sigorta kutusu (docs/30): 0,46 x 0,14 x 0,62 m, arka yüz y=0, köken alt orta. Şalter ayrı model.
    p = [B("back", (0, -0.045, 0.31), (0.46, 0.09, 0.62), steel, bevel=0.018)]
    p.append(B("face", (0, -0.094, 0.31), (0.39, 0.012, 0.54), rubber, bevel=0.006))
    p.append(B("plate", (0, -0.103, 0.38), (0.16, 0.010, 0.30), steel, bevel=0.005))
    for x in (-0.055, 0.055):
        p.append(B("cheek", (x, -0.120, 0.38), (0.022, 0.040, 0.12), steel, bevel=0.005))
    for z, m in ((0.52, mint), (0.24, coral)):
        p.append(B("tag", (0, -0.110, z), (0.09, 0.006, 0.026), m, bevel=0.002))
    for i in range(6):
        x = (-1, 1)[i % 2] * 0.140
        z = 0.44 - (i // 2) * 0.115
        p.append(mw.cyl("seat", (x, -0.106, z), 0.034, 0.022, white, rot=(90, 0, 0), verts=20, bevel=0.004))
        p.append(mw.cyl("fuse", (x, -0.124, z), 0.019, 0.020, brass, rot=(90, 0, 0), verts=16, bevel=0.003))
    p.append(mw.cyl("lampbase", (0, -0.112, 0.125), 0.036, 0.020, chrome, rot=(90, 0, 0), verts=24, bevel=0.004))
    p.append(mw.sphere("lamp", (0, -0.124, 0.125), (0.050, 0.034, 0.050), fuse_red, segs=20))
    for x in (-0.12, 0.12):
        p.append(mw.cyl("conduit", (x, -0.045, 0.92), 0.018, 0.62, steel, verts=14))
        p.append(mw.cyl("nut", (x, -0.045, 0.635), 0.027, 0.030, brass, verts=6))
    for x in (-0.195, 0.195):
        for z in (0.045, 0.575):
            p.append(mw.cyl("screw", (x, -0.092, z), 0.010, 0.006, brass, rot=(90, 0, 0), verts=10))
    return "Power_FuseBox", p


@asset
def fuse_lever():
    # Kutunun şalteri: köken dönme ekseni, kol öne bakar.
    p = [mw.cyl("axle", (0, 0, 0), 0.016, 0.10, steel, rot=(0, 90, 0), verts=16, bevel=0.003)]
    p.append(B("arm", (0, -0.070, 0), (0.028, 0.14, 0.018), steel, bevel=0.005))
    p.append(mw.cyl("grip", (0, -0.150, 0), 0.022, 0.13, coral, rot=(0, 90, 0), verts=20, bevel=0.008))
    return "Power_FuseLever", p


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
        (mw.uv_pro if fn.__name__ in ISCILIK else mw.uv_meters)(o)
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
