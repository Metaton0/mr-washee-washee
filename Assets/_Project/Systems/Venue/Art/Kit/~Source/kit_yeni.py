# Yenilenen eşyalar (#194). kit_build.py bunu kendi ad alanında çalıştırır; aynı adlı eski fonksiyonun yerine geçer.
# T(...) malzemeleri pişer (pisir.py), modelde tek "Kit_B_<Ad>" yuvası olur; ışıyan ve cam malzemeler ayrı yuvada kalır.
# Referans: docs/uretim/referans/yenileme/esyalar/. Ölçü, pivot ve etkileşim yükseklikleri eski modelle aynı.


from mathutils import Matrix


class _TumDamar(dict):
    def get(self, k, d=None):
        return (1.0, 1.0, True)


def DESEN_UV(o):
    """Desen koordinatı: metre, damar parçanın uzun ekseninde; resimli yüzün kendi UV'si korunur."""
    me = o.data
    resim = [m is not None and TARIF.get(m.name, {}).get("tur") == "resim" for m in me.materials]
    katman = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    sakla = {li: tuple(katman.data[li].uv) for p in me.polygons if resim[p.material_index] for li in p.loop_indices}
    eski, mw.UV_K = mw.UV_K, _TumDamar()
    mw.uv_pro(o)
    mw.UV_K = eski
    for li, uv in sakla.items():
        me.uv_layers["UVMap"].data[li].uv = uv


def yeni(boy=512, **ek):
    """Eşyayı pişirme listesine alır. boy: renk dokusunun kenarı (piksel)."""

    def sar(fn):
        fn.pis = dict(boy=boy, **ek)
        return asset(fn)

    return sar


def sigdir_kutu(p, ad, eksen="xyz"):
    """Parçaların toplam kutusunu eski modelin kutusuna oturtur (yalnızca küçük fark için)."""
    lo, hi = KUTU[ad]
    bpy.context.view_layer.update()
    for o in p:
        if o.modifiers:
            mw.apply_mods(o)
    bpy.context.view_layer.update()
    ko = [o.matrix_world @ v.co for o in p for v in o.data.vertices]
    a, b = [min(c[i] for c in ko) for i in range(3)], [max(c[i] for c in ko) for i in range(3)]
    for i, e in enumerate("xyz"):
        k = (hi[i] - lo[i]) / max(1e-6, b[i] - a[i])
        print("KUTU", ad, e, "%.3f..%.3f > %.3f..%.3f (x%.3f)" % (a[i], b[i], lo[i], hi[i], k))
        if e not in eksen:
            lo[i], hi[i] = a[i], b[i]
    for o in p:
        mi = o.matrix_world.inverted()
        for v in o.data.vertices:
            c = o.matrix_world @ v.co
            v.co = mi @ Vector([lo[i] + (c[i] - a[i]) * (hi[i] - lo[i]) / max(1e-6, b[i] - a[i]) for i in range(3)])
        o.data.update()
    return p


# Eski modellerin kutusu (olcu.py ile ölçüldü, #194 öncesi): yeni model buna oturur.
with open(os.path.join(HERE, "kit_kutular.json"), encoding="utf-8") as _f:
    KUTU = {k: (list(v[0]), list(v[1])) for k, v in json.load(_f).items()}


def rgb(r, g, b):
    return (r / 255, g / 255, b / 255)


def cevir(p, z=180):
    """Parçaları köken çevresinde döndürür (eşyanın yönü eski modelle aynı kalsın diye)."""
    r = Matrix.Rotation(math.radians(z), 4, "Z")
    for o in p:
        if o.modifiers:
            mw.apply_mods(o)
    bpy.context.view_layer.update()
    for o in p:
        o.data.transform(r @ o.matrix_world)
        o.matrix_world = Matrix()
    bpy.context.view_layer.update()
    return p


def dondur(o, z=0, x=0, y=0, loc=None):
    o.rotation_euler = [math.radians(a) for a in (x, y, z)]
    if loc:
        o.location = loc
    return o


# ---------------- Ortak palet: temiz ve canlı; yıpranma yalnızca köhnede ----------------
t_krem = T("T_Krem", rgb(246, 228, 186), puruz=0.32, kir=0.05)
t_beyaz = T("T_Beyaz", rgb(240, 235, 226), puruz=0.35, kir=0.05)
t_emaye_eski = T("T_EmayeEski", rgb(236, 207, 146), "tas", rgb(226, 190, 122), puruz=0.45, pas=0.62, kir=0.5, olcek=0.6)
t_nane = T("T_Nane", rgb(138, 216, 184), puruz=0.30, kir=0.05)
t_gok = T("T_Gok", rgb(140, 191, 242), puruz=0.30, kir=0.05)
t_yag = T("T_Yag", rgb(255, 214, 102), puruz=0.30, kir=0.05)
t_pembe = T("T_Pembe", rgb(250, 173, 189), puruz=0.30, kir=0.05)
t_mercan = T("T_Mercan", rgb(232, 112, 98), puruz=0.38, kir=0.06)
t_krom = T("T_Krom", rgb(222, 224, 226), puruz=0.18, metal=1.0, kir=0.08, oynak=0.02)
t_celik = T("T_Celik", rgb(172, 174, 178), puruz=0.34, metal=1.0, kir=0.10, oynak=0.03)
t_celik_eski = T("T_CelikEski", rgb(150, 148, 146), puruz=0.45, metal=0.9, pas=0.55, kir=0.4)
t_pirinc = T("T_Pirinc", rgb(238, 190, 92), puruz=0.26, metal=1.0, kir=0.12, oynak=0.03)
t_tambur = T("T_Tambur", rgb(188, 190, 194), "puan", rgb(28, 28, 32), puruz=0.32, metal=0.75, olcek=42, kir=0.1)
t_siyah = T("T_Siyah", rgb(34, 33, 35), puruz=0.6, kir=0.0)
t_lastik = T("T_Lastik", rgb(48, 46, 46), puruz=0.8, kir=0.0)
t_bant = T("T_Bant", rgb(206, 182, 128), "kumas", rgb(186, 160, 106), puruz=0.8, kabart=0.4, kir=0.2)
t_mese = T("T_Mese", rgb(208, 142, 74), "ahsap", rgb(158, 92, 40), puruz=0.42, kabart=0.25, kenar=0.12, kir=0.12)
t_ceviz = T("T_Ceviz", rgb(128, 70, 40), "ahsap", rgb(78, 38, 20), puruz=0.38, kabart=0.25, kenar=0.10, kir=0.12)
t_kizil_ahsap = T("T_KizilAhsap", rgb(190, 104, 52), "ahsap", rgb(140, 66, 28), puruz=0.36, kabart=0.2, kenar=0.10, kir=0.12)
t_masif = T("T_Masif", rgb(172, 104, 58), "ahsap", rgb(118, 64, 32), puruz=0.40, kabart=0.3, kenar=0.35, kenar_renk=rgb(214, 156, 100), kir=0.15)
t_mavi_boya = T("T_MaviBoya", rgb(108, 138, 164), puruz=0.5, kenar=0.30, kenar_renk=rgb(196, 150, 104), kir=0.12)
t_sac_mavi = T("T_SacMavi", rgb(96, 146, 172), puruz=0.42, kenar=0.12, kir=0.12)
t_kagit = T("T_Kagit", rgb(248, 240, 220), puruz=0.9, kir=0.06)
CANLI = {"Mint": t_nane, "Sky": t_gok, "Butter": t_yag, "Pink": t_pembe}


def serit(ad, pts, w, t, m, x=0.0):
    """Bükülmüş lama: (y, z) çizgisini w genişliğinde, t kalınlığında uzatır."""
    vs, fs = [], []
    for i, (y, z) in enumerate(pts):
        a, b = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        ny, nz = -(b[1] - a[1]) / L * t / 2, (b[0] - a[0]) / L * t / 2
        for sx, s_ in ((-1, 1), (1, 1), (1, -1), (-1, -1)):
            vs.append((x + sx * w / 2, y + s_ * ny, z + s_ * nz))
    for i in range(len(pts) - 1):
        for j in range(4):
            fs.append((i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j))
    n = len(pts) - 1
    fs += [(0, 1, 2, 3), (n * 4 + 3, n * 4 + 2, n * 4 + 1, n * 4)]
    return mw.raw(ad, vs, fs, m, 35, fix=True)


def boru_kapali(ad, pts, r, m, n=8):
    """Kapalı çizgi boyunca boru (kıvrık dudak, conta)."""
    pts = [Vector(q) for q in pts]
    N, vs, fs = len(pts), [], []
    nrm = None
    for i in range(N):
        t = (pts[(i + 1) % N] - pts[i - 1]).normalized()
        if nrm is None:
            nrm = t.orthogonal().normalized()
        nrm = (nrm - t * nrm.dot(t)).normalized()
        bi = t.cross(nrm)
        vs += [pts[i] + (nrm * math.cos(2 * math.pi * k / n) + bi * math.sin(2 * math.pi * k / n)) * r for k in range(n)]
    # Kapanışta en az burulan eşleşme
    kay = min(range(n), key=lambda k: (vs[(N - 1) * n] - vs[k]).length)
    for i in range(N):
        for k in range(n):
            j, e = (i + 1) % N, kay if i == N - 1 else 0
            fs.append((i * n + k, i * n + (k + 1) % n, j * n + (k + 1 + e) % n, j * n + (k + e) % n))
    return mw.raw(ad, vs, fs, m, 80, fix=True)


def vida(p, x, y, z, m, r=0.008, yuz="y"):
    o = mw.spin("vida", (x, y, z), [(r, 0), (r, r * 0.25), (r * 0.6, r * 0.55), (0, r * 0.62)], m, 8, yuz, ang=60)
    p.append(o)
    return o


def mentese(p, x, y, z, m, h=0.075, w=0.036):
    """Kapak menteşesi: iki yaprak ve ortada boğumlu mil."""
    p.append(mw.puck("m_yaprak", (x, y, z), w, h, 0.004, 0.005, m, 0.0015, 2, "y", steps=1))
    p.append(mw.spin("m_mil", (x, y - 0.006, z - h * 0.52), [(0, 0), (0.007, 0), (0.0085, 0.003), (0.0085, h * 0.33), (0.0070, h * 0.34), (0.0070, h * 0.36), (0.0085, h * 0.37), (0.0085, h * 0.67), (0.0070, h * 0.68), (0.0070, h * 0.70), (0.0085, h * 0.71), (0.0085, h * 1.03), (0.006, h * 1.05), (0, h * 1.05)], m, 10, ang=40))


def halka_boru(path_r, r, n=6):
    """Kabartma çizgisi kesiti (dışa ofset, yükseklik)."""
    return [(r * math.cos(math.pi * k / n), r * 0.8 * math.sin(math.pi * k / n)) for k in range(n + 1)]


def kabartma(p, x, w, h, z, m, yan, r=0.0045, kose=0.03, y=0.0):
    """Sac yan yüzde pres izi: yuvarlak köşeli çerçeve."""
    o = mw.sweep("pres", mw.rrect(w, h, kose, 3), halka_boru(0, r, 4), m, plane="xz")
    dondur(o, 90 * yan, loc=(x, y, z))
    p.append(o)


# ---------------- E1.1 Kurutma makinesi ----------------
def kurutucu(level, renk=None):
    """Çamaşır makinesinin üstünde duran kurutucu: 0,64 x 0,71 x 0,90 m. Solda menteşeli geniş kapak, sağda kol, altta geniş ızgara."""
    p, W, H, f = [], 0.632, 0.90, -0.316
    govde = {1: t_emaye_eski, 2: t_beyaz, 3: t_krem}[level]
    metal = {1: t_celik_eski, 2: t_celik, 3: t_krom}[level]
    halka = renk or metal
    dx, dz, Ro = 0.022, 0.545, 0.205
    ri = Ro - 0.050
    if level == 3:
        o = mw.gbox("govde", (0, 0, H / 2), (W, W, H), govde, 0.070, 4)
        p.append(mw.hole(o, mw.spin("kes", (dx, f, dz), [(0, -0.30), (ri + 0.006, -0.30), (ri + 0.006, 0.06), (0, 0.06)], govde, 32, "y")))
        for s_ in (-1, 1):
            kabartma(p, s_ * W / 2, 0.42, 0.66, 0.45, govde, s_, 0.004, 0.05)
    else:
        def ezik(c):
            if level == 1:
                for q, s_, v in (((-0.18, f, 0.335), (0.09, 0.1, 0.07), (0, 0.016, 0)), ((0.02, f, 0.275), (0.10, 0.1, 0.05), (0, 0.010, 0)), ((-0.316, -0.05, 0.60), (0.1, 0.16, 0.15), (0.022, 0, 0)), ((-0.316, 0.12, 0.30), (0.1, 0.10, 0.10), (0.016, 0, 0)), ((0.316, 0.0, 0.42), (0.1, 0.16, 0.18), (-0.022, 0, 0)), ((-0.20, f, 0.80), (0.08, 0.1, 0.05), (0, 0.008, 0))):
                    e = sum(((c[i] - q[i]) / s_[i]) ** 2 for i in range(3))
                    if e < 1:
                        c = c + Vector(v) * (1 - e) ** 0.9
            return c

        o = mw.gbox("govde", (0, 0, 0), (W, W, 0.848), govde, 0.022, 2, (7, 7, 9) if level == 1 else (0, 0, 0))
        for v in o.data.vertices:
            v.co = ezik(v.co + Vector((0, 0, 0.424)))
        p.append(mw.hole(o, mw.spin("kes", (dx, f, dz), [(0, -0.30), (ri + 0.006, -0.30), (ri + 0.006, 0.06), (0, 0.06)], govde, 32, "y")))
        p.append(mw.gbox("ust", (0, 0, 0.876), (0.64, 0.64, 0.048), govde, 0.018, 2))
        p.append(mw.rr("fitil", (0, 0, 0.845), [(W - 0.012, W - 0.012, 0.02, 0), (W - 0.012, W - 0.012, 0.02, 0.010)], t_siyah, s=2, caps=(False, False)))
        for s_ in (-1, 1):
            for y in (-0.125, 0.125):
                kabartma(p, s_ * W / 2, 0.19, 0.60, 0.44, govde, s_, 0.004, 0.035, y)
        # Arka panel
        p.append(mw.puck("arka", (0, -f, 0.43), 0.52, 0.70, 0.003, 0.02, metal, 0.001, 2, "y", rot=(0, 0, 180), steps=1))
    # Kapak sacı ve altındaki ızgara sacı: gölge çizgisi veren koyu fitil, üstünde sac
    pw, ph, pz = 0.560, 0.590, 0.545
    gw, gh, gz = 0.560, 0.150, 0.150
    if level == 3:
        pw, gw = 0.520, 0.520
        pz, ph, gz, gh = 0.548, 0.560, 0.160, 0.140
    kose = 0.045 if level == 3 else 0.018
    px = 0.006
    for w, h, z, ad in ((pw, ph, pz, "kapak"), (gw, gh, gz, "alt")):
        o = mw.puck(ad + "_fitil", (px, f + 0.001, z), w + 0.008, h + 0.008, 0.0028, kose + 0.003, t_siyah, 0.0005, 3, "y", steps=1)
        if ad == "kapak":
            mw.hole(o, mw.spin("kes4", (dx, f, dz), [(0, -0.05), (ri + 0.006, -0.05), (ri + 0.006, 0.06), (0, 0.06)], t_siyah, 32, "y"))
        p.append(o)
        o = mw.puck(ad, (px, f + 0.001, z), w, h, 0.0095, kose, govde, 0.0035, 3, "y")
        if ad == "kapak":
            mw.hole(o, mw.spin("kes2", (dx, f, dz), [(0, -0.05), (ri + 0.006, -0.05), (ri + 0.006, 0.06), (0, 0.06)], govde, 32, "y"))
        else:
            mw.hole(o, mw.cb("kes3", (px, f, gz), (0.424, 0.06, 0.086), govde, 0))
            o.data.materials.clear()
            o.data.materials.append(govde)
        if level == 1:
            mw.warp(o, lambda c: c)
        p.append(o)
    yf = f - 0.0085
    # Izgara: çukur ve eğik lameller (köhnede yamulmuş)
    p.append(mw.cb("iz_dip", (px, f + 0.0005, gz), (0.440, 0.004, 0.100), t_siyah, 0))
    n = 5
    for k in range(n):
        z = gz + (k - (n - 1) / 2) * 0.0165
        L = 0.424
        vs, fs, m_ = [], [], 10
        for i in range(m_ + 1):
            u = i / m_
            x = px + (u - 0.5) * L
            bz = (0.012 * math.sin(u * 7 + k * 1.3) * math.sin(u * math.pi) * (1 if k != 2 else -1.1)) if level == 1 else 0.0
            by = (0.004 * math.sin(u * 9 + k * 2)) if level == 1 else 0.0
            for a, b in ((0.002, -0.0062), (-0.0068, -0.0030), (-0.0074, 0.0018), (0.001, -0.0020)):
                vs.append((x, f + a + by * 0.6, z + b + 0.002 + bz))
        for i in range(m_ if level == 1 else m_):
            for j in range(4):
                fs.append((i * 4 + j, i * 4 + (j + 1) % 4, (i + 1) * 4 + (j + 1) % 4, (i + 1) * 4 + j))
        if level != 1:
            vs = vs[:4] + vs[-4:]
            fs = [(j, (j + 1) % 4, 4 + (j + 1) % 4, 4 + j) for j in range(4)]
        p.append(mw.raw("lamel", vs, fs, metal if level == 1 else govde, 40, fix=True))
    # Kapak halkası, cam, tambur
    c = (dx, yf + 0.0005, dz)
    if level == 3:
        prof = [(Ro + 0.002, -0.006)] + [(Ro - 0.0235 + 0.0255 * math.cos(a), 0.006 + 0.026 * math.sin(a)) for a in (math.pi * k / 9 for k in range(10))]
        p.append(mw.spin("halka", c, prof, halka, 40, "y", ang=60))
        p.append(mw.spin("bilezik", c, [(ri + 0.008, 0.004), (ri + 0.006, 0.014), (ri - 0.001, 0.017), (ri - 0.008, 0.010), (ri - 0.009, -0.020)], metal, 36, "y", ang=50))
    else:
        prof = [(Ro + 0.002, -0.004), (Ro + 0.002, 0.012), (Ro - 0.003, 0.019), (Ro - 0.010, 0.021), (Ro - 0.032, 0.021), (Ro - 0.038, 0.017), (Ro - 0.042, 0.006)]
        p.append(mw.spin("halka", c, prof, metal, 40, "y", ang=38))
        p.append(mw.spin("bilezik", c, [(ri + 0.012, 0.002), (ri + 0.009, 0.011), (ri + 0.001, 0.013), (ri - 0.008, 0.006), (ri - 0.009, -0.020)], t_lastik, 36, "y", ang=50))
    p.append(mw.spin("cam", c, [(ri - 0.007, 0.002), (ri * 0.80, 0.010), (ri * 0.45, 0.016), (0, 0.018)], glass, 24, "y", ang=80))
    g = (dx, f, dz)
    p.append(mw.spin("tambur", g, [(ri - 0.004, 0.0), (ri + 0.010, -0.022), (ri + 0.010, -0.230), (ri - 0.006, -0.250)], t_tambur, 28, "y", ang=40))
    p.append(mw.spin("t_arka", g, [(ri - 0.006, -0.250), (ri * 0.45, -0.262), (ri * 0.40, -0.250), (0.030, -0.246), (0, -0.246)], t_tambur, 28, "y", ang=40))
    p.append(mw.spin("t_gobek", g, [(0.034, -0.250), (0.034, -0.240), (0.024, -0.234), (0, -0.232)], metal, 16, "y"))
    for q in range(3):
        a = math.radians(30 + 120 * q)
        o = mw.rr("kanat", (0, 0, 0), [(0.050, 0.200, 0.010, 0), (0.024, 0.190, 0.010, 0.030), (0.010, 0.18, 0.004, 0.036)], metal, s=2)
        o.rotation_euler = (0, a, 0)
        o.location = (dx - (ri + 0.012) * math.sin(a), f + 0.130, dz - (ri + 0.012) * math.cos(a))
        p.append(o)
    # Kol: yuvarlak köşeli kelepçe (ön uç eski modelle aynı: -0,3865)
    kx, yb, yo = dx + Ro + 0.020, yf + 0.002, -0.3865 + 0.0115
    hh = 0.062
    pts = [(kx - 0.030, yb, dz + hh), (kx - 0.016, yo + 0.012, dz + hh), (kx - 0.004, yo + 0.002, dz + hh - 0.002), (kx + 0.004, yo, dz + hh - 0.016), (kx + 0.004, yo, dz - hh + 0.016), (kx - 0.004, yo + 0.002, dz - hh + 0.002), (kx - 0.016, yo + 0.012, dz - hh), (kx - 0.030, yb, dz - hh)]
    p.append(mw.rod("kol", pts, 0.0115, metal, n=10, sub=2))
    for s_ in (-1, 1):
        p.append(mw.spin("kol_dip", (kx - 0.030, yb, dz + s_ * hh), [(0.018, -0.004), (0.018, 0.004), (0.014, 0.007), (0, 0.007)], metal, 12, "y"))
    # Menteşeler (solda) ve birkaç vida
    mx = px - pw / 2 + (0.004 if level == 3 else 0.0)
    for s_ in (-1, 1):
        mentese(p, mx, yf + 0.002, pz + s_ * ph * 0.34, metal, 0.080, 0.040)
    if level < 3:
        for x, z in ((px + pw / 2 - 0.022, pz + ph / 2 - 0.022), (px + pw / 2 - 0.022, pz - ph / 2 + 0.022), (px - pw / 2 + 0.022, pz + ph / 2 - 0.022), (px - gw / 2 + 0.022, gz), (px + gw / 2 - 0.022, gz)):
            vida(p, x, yf, z, metal)
    if level == 1:
        # Sağ üst köşede çapraz bant
        bant(p, (0.225, yf - 0.0005, 0.775), 0.170, 0.040, t_bant, (0, 28, 0), 3, 7)
        bant(p, (0.228, yf - 0.0020, 0.772), 0.150, 0.038, t_bant, (0, -52, 0), 5, 7)
    return p


@yeni(boy=1024)
def dryer_old():
    return "Dryer_Old", kurutucu(1)


@yeni(boy=1024)
def dryer_plain():
    return "Dryer_Plain", kurutucu(2)


for _n, _m in CANLI.items():

    def _k(n=_n, a=_m):
        return "Dryer_" + n, kurutucu(3, a)

    _k.__name__ = "dryer_" + _n.lower()
    yeni(boy=1024, ortak="Dryer_Cozy", ortak_var=_n != "Mint")(_k)


# ---------------- E1.2 Tezgah ----------------
def cerceveli(p, x, y, z, w, h, m, kasa=0.060, der=0.016, don=0.0, ic=None):
    """Çerçeve ve göbekli pano (dolap kapağı); ön yüz -Y, don: z ekseninde dönüş (derece)."""
    parts = []
    yol = mw.mitre([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)])
    parts.append(mw.sweep("cerceve", yol, [(0, -0.002), (0, der - 0.003), (-0.003, der), (-kasa + 0.010, der), (-kasa + 0.004, der - 0.003), (-kasa, der - 0.011), (-kasa, -0.002)], m, plane="xz"))
    iw, ih = w - 2 * kasa, h - 2 * kasa
    parts.append(mw.rr("gobek", (0, 0, 0), [(iw + 0.004, ih + 0.004, 0.001, 0.0015), (iw - 0.008, ih - 0.008, 0.001, 0.0035), (iw - 0.055, ih - 0.055, 0.001, der - 0.004), (iw - 0.062, ih - 0.062, 0.001, der - 0.003)], ic or m, s=1, axis="y", caps=(False, True), ang=20))
    for o in parts:
        o.rotation_euler = (0, 0, math.radians(don))
        o.location = (x, y, z)
        p.append(o)


def masa_zili(p, x, y, z):
    """Pirinç kubbe, ceviz taban."""
    p.append(mw.spin("z_taban", (x, y, z), [(0.058, 0), (0.060, 0.004), (0.058, 0.012), (0.050, 0.018), (0.046, 0.020), (0, 0.020)], t_ceviz, 22, ang=50))
    p.append(mw.spin("zil", (x, y, z + 0.021), [(0.046, 0), (0.049, 0.002), (0.0475, 0.006), (0.045, 0.012), (0.038, 0.026), (0.026, 0.036), (0.012, 0.041), (0.006, 0.042), (0.005, 0.050), (0.011, 0.052), (0.012, 0.057), (0.008, 0.0615), (0, 0.0625)], t_pirinc, 22, ang=45))


def cicekli_kupa(p, x, y, z, m, serit, yaw=0, r=0.044, h=0.100):
    """Emaye kupa: renkli ağız bandı ve kulp."""
    kupa(p, x, y, z, m, r, h, yaw)
    p[-1].data.materials.clear()
    p[-1].data.materials.append(serit)
    p.append(mw.spin("k_agiz", (x, y, z + h - 0.004), [(r + 0.0002, -0.004), (r + 0.0016, -0.001), (r + 0.0012, 0.003), (r - 0.003, 0.004), (r - 0.0055, 0.001)], serit, 20, ang=70))


t_lam = T("T_Laminat", rgb(244, 234, 214), "tas", rgb(230, 214, 188), puruz=0.28, olcek=0.35, kir=0.05)
t_lam_eski = T("T_LaminatEski", rgb(232, 215, 184), "tas", rgb(210, 184, 142), puruz=0.5, olcek=0.7, kenar=0.35, kenar_renk=rgb(180, 140, 96), kir=0.55)
t_panel_eski = T("T_PanelEski", rgb(222, 206, 178), "ahsap", rgb(202, 180, 146), puruz=0.6, kenar=0.45, kenar_renk=rgb(170, 122, 78), kir=0.6)
t_yonga = T("T_Yonga", rgb(196, 146, 88), "tas", rgb(140, 92, 48), puruz=0.95, olcek=7, kabart=1.0, kir=0.2)
t_yesil_eski = T("T_YesilEski", rgb(118, 134, 100), puruz=0.5, kenar=0.7, kenar_renk=rgb(176, 128, 88), kir=0.5, pas=0.12)


@yeni(boy=2048)
def counter_old():
    # Köhne: bardak izli, önü sıyrılmış laminat; metal kenar bandı, dikmeli lambri gövde, yongası çıkmış köşe, yeşil süpürgelik.
    L, D, H = 2.52, 0.70, 1.06
    p = []
    n = 5
    w = L / n
    for k in range(n):
        # Dikey levhalar; ilk levhanın sol alt ve üst köşesi kopuk
        x = -L / 2 + (k + 0.5) * w
        p.append(mw.cb("levha", (x, -D / 2 + 0.012, 0.575), (w - 0.003, 0.024, 0.93), t_panel_eski, 0.003))
        p.append(mw.cb("levha", (x, D / 2 - 0.012, 0.575), (w - 0.003, 0.024, 0.93), t_panel_eski, 0.003))
    for s_ in (-1, 1):
        for y in (-0.175, 0.175):
            p.append(mw.cb("yan", (s_ * (L / 2 - 0.012), y, 0.575), (0.024, 0.347, 0.93), t_panel_eski, 0.003))
    p.append(mw.cb("ic", (0, 0, 0.575), (L - 0.040, D - 0.040, 0.93), t_siyah, 0))
    # Süpürgelik: aşınmış yeşil, yuvarlak köşe
    p.append(mw.rr("supurge", (0, 0, 0), [(L + 0.036, D + 0.036, 0.050, 0.0), (L + 0.040, D + 0.040, 0.052, 0.006), (L + 0.040, D + 0.040, 0.052, 0.122), (L + 0.028, D + 0.028, 0.046, 0.134), (L - 0.01, D - 0.01, 0.030, 0.136)], t_yesil_eski, s=4))
    for x in (-1.10, 1.10):
        vida(p, x, -D / 2 - 0.020, 0.066, t_celik_eski, 0.013)
    # Kopmuş köşe (müşteri yönü, sağ ön): laminat tırtıklı kopmuş, altında yonga
    rnd = random.Random(4)
    for yuz in (0, 1):
        sag = [(0.0, 0.14)]
        for k in range(12):
            z = 0.14 + 0.90 * k / 11
            gen = 0.030 + 0.105 * max(0, (z - 0.55) / 0.50) ** 1.4 + rnd.uniform(-0.012, 0.014)
            sag.append((gen, z))
        sag.append((0.0, 1.04))
        q = [(-a, z) for a, z in sag] if yuz == 0 else sag
        q = q[::-1] if yuz == 0 else q
        o = mw.slab("yonga", q, 0.0035, t_yonga, 0.001, "y")
        if yuz == 0:
            o.location = (L / 2 + 0.001, -D / 2 - 0.0002, 0)
        else:
            o.rotation_euler = (0, 0, math.radians(90))
            o.location = (L / 2 + 0.0002, -D / 2 - 0.001, 0)
        p.append(o)
    # Tabla: yonga çekirdek, metal bant, üstte bombeli eski laminat
    tw, td, ty = 2.60, 0.765, -0.0225
    p.append(mw.rr("cekirdek", (0, ty, H - 0.022), [(tw - 0.020, td - 0.020, 0.060, 0), (tw - 0.012, td - 0.012, 0.062, 0.004), (tw - 0.012, td - 0.012, 0.062, 0.056)], t_yonga, s=5))
    p.append(mw.sweep("bant_m", mw.rrect(tw - 0.012, td - 0.012, 0.062, 5), [(0, -0.020), (0.005, -0.019), (0.006, -0.016), (0.006, 0.030), (0.005, 0.033), (0, 0.034)], t_celik_eski, at=H, loc=(0, ty, 0)))
    for x in (-1.12, -0.35, 0.42, 1.15):
        vida(p, x, ty - td / 2 + 0.001, H + 0.008, t_celik_eski, 0.011)
    # Laminat deri: ön kenarı dalgalı sıyrılmış, uçları aşağı sarkık
    vs, fs = [], []
    nx, ny = 56, 7
    yol = mw.rrect(tw + 0.0, td + 0.0, 0.066, 5)
    for i in range(nx + 1):
        x = -tw / 2 + tw * i / nx
        d = max(0, abs(x) - (tw / 2 - 0.066))
        yk = td / 2 - (0.066 - math.sqrt(max(0, 0.066 ** 2 - d * d)))
        yirtik = 0.030 * max(0, mw.fbm((x * 3.1, 0, 0), 1.6, 3.0, 3) + 0.25) + (0.085 * max(0, (x - 0.95) / 0.35) ** 1.5) + 0.02 * max(0, mw.fbm((x * 9, 0, 0), 1, 8.0, 2))
        y0, y1 = -yk + yirtik, yk
        for j in range(ny + 1):
            v = j / ny
            y = y0 + (y1 - y0) * v
            kalk = 0.006 * max(0, mw.fbm((x * 5, 1, 0), 1, 5.0, 2) + 0.1) * (1 - v) ** 8 if yirtik > 0.012 else 0
            sark = 0.012 if j == 0 and yirtik < 0.006 else 0
            vs.append((x, y + ty - sark * 0.15, H + 0.040 + kalk - sark))
    for i in range(nx):
        for j in range(ny):
            a = i * (ny + 1) + j
            fs.append((a, a + ny + 1, a + ny + 2, a + 1))
    o = mw.raw("deri", vs, fs, t_lam_eski, 50)
    md = o.modifiers.new("S", "SOLIDIFY")
    md.thickness, md.offset = 0.004, -1
    p.append(o)
    # Bardak izleri
    iz = T("T_BardakIzi", rgb(176, 128, 76), puruz=0.5, kir=0.0)
    for x, y, r in ((-0.86, -0.16, 0.050), (-0.78, -0.10, 0.047), (-0.22, 0.10, 0.052), (0.55, 0.16, 0.048), (0.62, 0.11, 0.050)):
        p.append(mw.spin("iz", (x, y, H + 0.0402), [(r, 0), (r - 0.002, 0.0006), (r - 0.006, 0.0006), (r - 0.007, 0)], iz, 24, ang=80))
    bant(p, (0.62, -D / 2 - 0.0008, 0.80), 0.26, 0.070, t_bant, (0, -7, 0), 1, 7)
    bant(p, (0.10, -D / 2 - 0.0008, 0.50), 0.24, 0.066, t_bant, (0, 9, 0), 2, 7)
    bant(p, (0.12, -D / 2 - 0.0022, 0.51), 0.15, 0.060, t_bant, (0, 76, 0), 6, 5)
    bant(p, (-0.95, -D / 2 - 0.0008, 0.42), 0.30, 0.070, t_bant, (0, 12, 0), 4, 7)
    T_ = H + 0.040
    masa_zili(p, -1.15, -0.15, T_)
    cicekli_kupa(p, -1.0, 0.12, T_, t_krem, t_mavi_boya, -35)
    return "Counter_Old", sigdir_kutu(p, "Counter_Old")


@yeni(boy=2048)
def counter_plain():
    # Düzgün: mavi boyalı üç kapaklı dolap, pirinç menteşe ve topuz, yuvarlak kenarlı masif tabla.
    L, D, H = 2.6, 0.7, 1.06
    p = [mw.rr("govde", (0, 0, 0), [(L, D, 0.020, 0.10), (L, D, 0.020, H)], t_mavi_boya, s=2, caps=(False, False))]
    p.append(mw.rr("supurge", (0, 0, 0), [(L + 0.040, D + 0.040, 0.034, 0.0), (L + 0.044, D + 0.044, 0.036, 0.006), (L + 0.044, D + 0.044, 0.036, 0.110), (L + 0.030, D + 0.030, 0.030, 0.128), (L - 0.01, D - 0.01, 0.02, 0.131)], t_mavi_boya, s=3))
    for yon, n in ((-1, 3), (1, 3)):
        w = (L - 0.10) / n
        for k in range(n):
            x = -L / 2 + 0.05 + (k + 0.5) * w
            cerceveli(p, x, yon * D / 2, 0.60, w - 0.045, 0.80, t_mavi_boya, 0.085, 0.020, 0 if yon < 0 else 180)
            if yon < 0:
                sol = k != 1
                hx = x + (-1 if sol else 1) * (w / 2 - 0.020)
                for z in (0.32, 0.88):
                    mentese(p, hx, -D / 2 - 0.014, z, t_pirinc, 0.080, 0.030)
                kx = x - (-1 if sol else 1) * (w / 2 - 0.070)
                p.append(mw.spin("topuz", (kx, -D / 2 - 0.019, 0.62), [(0.016, 0), (0.016, 0.003), (0.008, 0.006), (0.007, 0.014), (0.016, 0.020), (0.0195, 0.028), (0.016, 0.036), (0, 0.039)], t_pirinc, 14, "y", ang=50))
    for s_ in (-1, 1):
        cerceveli(p, s_ * L / 2, 0, 0.60, D - 0.10, 0.80, t_mavi_boya, 0.085, 0.012, 90 * s_)
    # Tabla: dört kalas, tek gövde gibi yuvarlak köşe
    tw, td, ty = 2.68, 0.80, -0.03
    prof = [(tw - 0.030, td - 0.030, 0.050, -0.002), (tw - 0.006, td - 0.006, 0.062, 0.005), (tw, td, 0.065, 0.016), (tw, td, 0.065, 0.034), (tw - 0.008, td - 0.008, 0.061, 0.045), (tw - 0.026, td - 0.026, 0.052, 0.050)]
    o = mw.rr("tabla", (0, ty, H), prof, t_masif, s=5, ang=60)
    p.append(o)
    for y in (-0.20, 0.0, 0.20):
        p.append(mw.cb("derz", (0, ty + y, H + 0.0498), (tw - 0.03, 0.0022, 0.0012), t_ceviz, 0))
    masa_zili(p, -1.15, -0.15, H + 0.05)
    cicekli_kupa(p, -1.0, 0.12, H + 0.05, t_krem, t_mavi_boya, -35, 0.040, 0.088)
    return "Counter_Plain", sigdir_kutu(p, "Counter_Plain")


@yeni(boy=2048)
def counter():
    # Cozy: beş panolu bal rengi meşe gövde, torna köşe sütunları, kalın krem tabla, mercan süpürgelik, pirinç top ayak.
    L, D, H = 2.6, 0.7, 1.06
    p = []
    p.append(mw.cb("govde", (0, 0, 0.60), (L - 0.05, D - 0.05, 0.92), t_mese, 0.004))
    # Süpürgelik ve ayaklar
    p.append(mw.rr("supurge", (0, 0, 0), [(L + 0.030, D + 0.030, 0.040, 0.050), (L + 0.044, D + 0.044, 0.046, 0.056), (L + 0.044, D + 0.044, 0.046, 0.178), (L + 0.030, D + 0.030, 0.040, 0.192), (L - 0.02, D - 0.02, 0.03, 0.194)], t_mercan, s=4))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mw.spin("ayak", (sx * (L / 2 - 0.05), sy * (D / 2 - 0.05), 0), [(0.024, 0), (0.040, 0.006), (0.046, 0.022), (0.040, 0.040), (0.026, 0.050)], t_pirinc, 16, ang=60))
    # Torna sütunlar
    pro = [(0.052, 0.190), (0.054, 0.200), (0.054, 0.235), (0.040, 0.246), (0.050, 0.262), (0.036, 0.278), (0.030, 0.330), (0.034, 0.46), (0.046, 0.62), (0.052, 0.70), (0.050, 0.76), (0.036, 0.815), (0.050, 0.835), (0.040, 0.852), (0.054, 0.866), (0.054, 1.05), (0.050, 1.06)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mw.spin("sutun", (sx * (L / 2 - 0.045), sy * (D / 2 - 0.045), 0), pro, t_mese, 16, ang=38))
    def cephe(n, yon):
        w = (L - 0.215) / n
        for k in range(n):
            cerceveli(p, -L / 2 + 0.1075 + (k + 0.5) * w, yon * (D / 2 - 0.028), 0.595, w - 0.004, 0.80, t_mese, 0.062, 0.022, 0 if yon < 0 else 180)
        p.append(mw.cb("friz", (0, yon * (D / 2 - 0.018), 1.030), (L - 0.20, 0.030, 0.060), t_mese, 0.004))
        if yon < 0:
            for k in range(n + 1):
                vida(p, -L / 2 + 0.1075 + k * w + (0.02 if k == 0 else -0.02 if k == n else 0), -D / 2 + 0.003, 1.030, t_pirinc, 0.010)
    cephe(5, -1)
    cephe(4, 1)
    for s_ in (-1, 1):
        cerceveli(p, s_ * (L / 2 - 0.028), 0, 0.595, D - 0.215, 0.80, t_mese, 0.062, 0.022, 90 * s_)
        p.append(mw.cb("friz", (s_ * (L / 2 - 0.018), 0, 1.030), (0.030, D - 0.20, 0.060), t_mese, 0.004))
    # Tabla: yarım yuvarlak burunlu krem laminat
    tw, td, ty = 2.75, 0.85, -0.03
    prof = []
    for k in range(9):
        a = -math.pi / 2 + math.pi * k / 8
        i = 0.0305 * (1 - math.cos(a))
        prof.append((tw - 2 * i, td - 2 * i, 0.085 - i, 0.0245 + 0.0305 * math.sin(a)))
    p.append(mw.rr("tabla", (0, ty, H), prof, t_lam, s=6, ang=70))
    T_ = H + 0.055
    masa_zili(p, -1.15, -0.15, T_)
    cicekli_kupa(p, -1.0, 0.12, T_, t_krem, t_nane, -30)
    # Bozuk para kavanozu: eski modelin en yüksek parçası
    p.append(mw.spin("kavanoz", (1.15, -0.1, T_), [(0.048, 0), (0.058, 0.005), (0.061, 0.016), (0.061, 0.112), (0.054, 0.130), (0.047, 0.138), (0.047, 0.148)], glass, 20, ang=60))
    p.append(mw.spin("k_kapak", (1.15, -0.1, T_ + 0.144), [(0.050, 0), (0.0535, 0.003), (0.0535, 0.018), (0.050, 0.0235), (0, 0.026)], t_mercan, 20, ang=45))
    p.append(mw.spin("k_dolu", (1.15, -0.1, T_ + 0.003), [(0.046, 0), (0.054, 0.010), (0.055, 0.045), (0.040, 0.062), (0, 0.070)], t_pirinc, 14))
    rnd = random.Random(6)
    for q in range(20):
        a, up = q * 2.4, q >= 13
        r, h = (0.012 + 0.011 * (q % 3), 0.0685 - 0.0035 * (q % 3)) if up else (0.0555, 0.012 + 0.012 * (q % 5))
        rot = (rnd.uniform(-14, 14), rnd.uniform(-14, 14), 0) if up else (90, 0, math.degrees(a) + 90)
        p.append(mw.spin("para", (1.15 + r * math.cos(a), -0.1 + r * math.sin(a), T_ + h + 0.010), [(0.0125, 0), (0.0125, 0.003), (0, 0.003)], t_krom if q % 3 else t_pirinc, 9, rot=rot))
    return "Counter", sigdir_kutu(p, "Counter")


# ---------------- E1.3 Bekleme sandalyeleri ----------------
def plastik_koltuk(x, m, nu=10):
    """Tek parça kabuk oturak: yanları kalkık, sırtı yuvarlak; oturak üstü z=0,455, sırt +Y."""
    profil = curve2([(-0.292, 0.432), (-0.275, 0.449), (-0.235, 0.456), (-0.10, 0.450), (0.04, 0.449), (0.10, 0.462), (0.140, 0.510), (0.160, 0.600), (0.182, 0.730), (0.198, 0.820), (0.208, 0.862)], 2)
    n = len(profil)
    uz = [0.0]
    for a, b in zip(profil, profil[1:]):
        uz.append(uz[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    top = uz[-1]
    ust, alt = [], []
    for i, (y, z) in enumerate(profil):
        s = uz[i] / top
        a, b = profil[max(0, i - 1)], profil[min(n - 1, i + 1)]
        t = Vector((0, b[0] - a[0], b[1] - a[1])).normalized()
        nrm = Vector((0, -t.z, t.y))
        w = 0.248 - 0.022 * s
        # Köşeler: ön dudakta ve sırtın tepesinde yuvarlanır
        for e, r in ((s, 0.10), (1 - s, 0.20)):
            if e < r:
                w -= 0.085 * (1 - math.sqrt(max(0, 1 - (1 - e / r) ** 2)))
        # Oturakta kenar alçak kalır (kedi burada uyuyor, CatSpotsTests), sırtta öne kıvrılır
        kanat = 0.010 + 0.030 * min(1, max(0, (s - 0.42) / 0.2)) * (1 - 0.5 * max(0, (s - 0.8) / 0.2))
        for j in range(nu + 1):
            u = -1 + 2 * j / nu
            e = abs(u) ** 2.6
            q = Vector((x + u * w, y, z)) + nrm * (kanat * e)
            ust.append(q)
            alt.append(q - nrm * 0.013 - Vector((math.copysign(0.004 * abs(u) ** 8, u), 0, 0)))
    N = nu + 1
    vs = ust + alt
    K = len(ust)
    fs = []
    for i in range(n - 1):
        for j in range(nu):
            a = i * N + j
            fs.append((a, a + 1, a + N + 1, a + N))
            fs.append((K + a, K + a + N, K + a + N + 1, K + a + 1))
    # Kenar: kalın, kıvrık dudak
    cevre = [j for j in range(N)] + [i * N + nu for i in range(1, n)] + [(n - 1) * N + j for j in range(nu - 1, -1, -1)] + [i * N for i in range(n - 2, 0, -1)]
    return [mw.raw("koltuk", vs, fs, m, 70, fix=True), boru_kapali("dudak", [(ust[k] + alt[k]) / 2 for k in cevre], 0.0125, m)]


def curve2(pts, sub):
    return [(q.x, q.y) for q in mw.curve([(a, b, 0) for a, b in pts], sub)]


@yeni(boy=1024)
def waiting_chairs():
    p, n, pitch = [], 4, 0.52
    xs = [(-(n - 1) / 2 + i) * pitch for i in range(n)]
    for i, x in enumerate(xs):
        p += plastik_koltuk(x, (t_yag, t_pembe, t_nane, t_yag)[i])
        for s_ in (-1, 1):
            p.append(mw.spin("civata", (x + s_ * 0.115, -0.130, 0.4515), [(0.020, 0), (0.019, 0.005), (0.012, 0.0095), (0, 0.011)], t_krom, 12, ang=60))
            # Sırttaki güçlendirme çıtası
            p.append(mw.rod("cita", [(x + s_ * 0.045, 0.160, 0.530), (x + s_ * 0.045, 0.176, 0.620), (x + s_ * 0.045, 0.199, 0.760)], [0.004, 0.0075, 0.003], (t_yag, t_pembe, t_nane, t_yag)[i], n=6, sub=2))
        p.append(mw.rr("bilek", (x, 0.02, 0.385), [(0.10, 0.22, 0.012, 0), (0.10, 0.22, 0.012, 0.050)], t_sac_mavi, s=2))
        # Kirişten sırtın arkasına bükülen lama
        p.append(serit("lama", [(0.040, 0.325), (0.040, 0.385), (0.052, 0.405), (0.105, 0.430), (0.140, 0.462), (0.163, 0.520), (0.172, 0.560)], 0.085, 0.007, t_sac_mavi, x))
        for y, z, e in ((0.046, 0.352, 0), (0.176, 0.535, 12)):
            q = vida(p, x, y, z, t_krom, 0.012)
            q.rotation_euler = (math.radians(e), 0, math.pi)
    # Kiriş, uç kutuları ve ters V ayaklar
    p.append(mw.cb("kiris", (0, 0, 0.360), (1.86, 0.070, 0.070), t_sac_mavi, 0.006))
    for s_ in (-1, 1):
        x = s_ * 0.88
        p.append(mw.cb("uc", (x, 0, 0.356), (0.085, 0.150, 0.092), t_sac_mavi, 0.008))
        for y in (-0.040, 0.040):
            o = vida(p, x + s_ * 0.0425, y, 0.356, t_krom, 0.012)
            o.rotation_euler = (0, 0, math.radians(90 * s_))
        vida(p, x, -0.075, 0.356, t_krom, 0.012)
        for t_ in (-1, 1):
            p.append(mw.rod("ayak", [(x, t_ * 0.018, 0.318), (x + s_ * 0.003, t_ * 0.060, 0.285), (x + s_ * 0.012, t_ * 0.125, 0.160), (x + s_ * 0.022, t_ * 0.180, 0.016)], [0.030, 0.029, 0.024, 0.022], t_krom, n=12, sub=2))
            p.append(mw.spin("pabuc", (x + s_ * 0.022, t_ * 0.182, 0), [(0.034, 0), (0.036, 0.004), (0.036, 0.016), (0.028, 0.022), (0.020, 0.023)], t_lastik, 14))
    # Duvara yaslanan taraf (sırt) -Y
    return "WaitingChairs", sigdir_kutu(cevir(p), "WaitingChairs")


# ---------------- E1.4 Eski televizyon ----------------
@yeni(boy=1024)
def retro_tv():
    # Duvar konsolunda ahşap kasalı tüplü televizyon. Arka yüz y=0 (duvar), ekran ayrı yuva (Kit_EmitScreen).
    p = []
    sac = t_sac_mavi
    # Konsol: duvar levhası, tabla, iki payanda
    p.append(mw.puck("levha", (0, 0, 0.070), 0.120, 0.170, 0.012, 0.010, sac, 0.003, 3, "y"))
    for x in (-0.036, 0.036):
        for z in (0.020, 0.112):
            vida(p, x, -0.012, z, t_pirinc, 0.011)
    p.append(mw.puck("raf", (0, -0.180, 0.150), 0.340, 0.330, 0.018, 0.018, sac, 0.004, 3))
    for s_ in (-1, 1):
        p.append(mw.rod("payanda", [(s_ * 0.045, -0.010, 0.045), (s_ * 0.110, -0.215, 0.152)], 0.0095, sac, n=4))
        for y in (-0.03, -0.330):
            p.append(mw.spin("r_vida", (s_ * 0.150, y, 0.168), [(0.009, 0), (0.008, 0.003), (0, 0.004)], t_pirinc, 8))
    # Kasa
    kz, kh, kw, kd = 0.330, 0.290, 0.420, 0.300
    ky = -0.205
    p.append(mw.rr("kasa", (0, ky + kd / 2, kz), [(kw - 0.030, kh - 0.030, 0.030, 0), (kw - 0.008, kh - 0.008, 0.042, 0.006), (kw, kh, 0.046, 0.020), (kw, kh, 0.046, kd - 0.014), (kw - 0.006, kh - 0.006, 0.043, kd - 0.004), (kw - 0.018, kh - 0.018, 0.037, kd), (kw - 0.034, kh - 0.034, 0.030, kd - 0.002), (kw - 0.040, kh - 0.040, 0.028, kd - 0.012)], t_kizil_ahsap, s=4, axis="y", ang=50))
    f = ky - kd / 2
    p.append(mw.cb("dikis", (0, ky + 0.085, kz), (kw + 0.0008, 0.0018, kh - 0.09), t_ceviz, 0))
    for x in (-0.13, 0.13):
        for y in (-0.30, -0.11):
            p.append(mw.spin("ayak", (x, y, 0.166), [(0.017, 0), (0.021, 0.004), (0.019, 0.022)], t_ceviz, 12))
    # Ön panel: ekran çerçevesi + kumanda sütunu
    p.append(mw.puck("on", (0, f + 0.012, kz), kw - 0.040, kh - 0.040, 0.010, 0.028, t_krem, 0.003, 4, "y"))
    ew, eh, ex = 0.272, 0.236, -0.050
    p.append(mw.sweep("cerceve", mw.rrect(ew, eh, 0.052, 6), [(0, -0.002), (0.0, 0.012), (-0.004, 0.017), (-0.010, 0.016), (-0.022, 0.004), (-0.024, -0.004)], t_krem, plane="xz", loc=(ex, f + 0.002, kz), ang=50))
    p.append(mw.rr("ekran", (ex, f + 0.002, kz), [(ew - 0.040, eh - 0.040, 0.034, 0.0), (ew - 0.056, eh - 0.056, 0.034, 0.006), (ew - 0.110, eh - 0.100, 0.034, 0.012), (ew - 0.18, eh - 0.16, 0.02, 0.015)], tv_screen, s=5, axis="y", caps=(False, True), ang=80))
    sx = 0.140
    p.append(mw.cb("ayrac", (0.096, f + 0.0015, kz), (0.0018, 0.002, kh - 0.052), t_ceviz, 0))
    for z, r in ((kz + 0.075, 0.0255), (kz + 0.020, 0.019), (kz - 0.026, 0.017)):
        p.append(mw.spin("d_yatak", (sx, f + 0.002, z), [(r + 0.005, 0), (r + 0.005, 0.003), (r, 0.004)], t_ceviz, 18, "y"))
        p.append(mw.spin("dugme", (sx, f + 0.002, z), [(r, 0.002), (r, 0.014), (r - 0.002, 0.017), (r - 0.005, 0.0175), (r - 0.007, 0.0155), (0, 0.0160)], t_celik, 18, "y", ang=35))
    for k in range(6):
        p.append(mw.cb("yarik", (sx, f + 0.0018, kz - 0.062 - 0.0105 * k), (0.058, 0.0022, 0.0055), t_siyah, 0))
    # Arka kapak ve yan yarıklar
    p.append(mw.puck("arka", (0, ky + kd / 2 - 0.001, kz), 0.32, 0.20, 0.006, 0.014, t_krem, 0.002, 3, "y", rot=(0, 0, 180), steps=1))
    for s_ in (-1, 1):
        for k in range(5):
            p.append(mw.cb("yan_yarik", (s_ * kw / 2, ky + 0.045, kz + 0.060 - 0.016 * k), (0.0016, 0.060, 0.006), t_siyah, 0))
    # Anten: kubbe ve iki teleskop çubuk
    z0 = kz + kh / 2 - 0.001
    p.append(mw.spin("kubbe", (0, ky, z0), [(0.048, 0), (0.048, 0.004), (0.041, 0.007), (0.037, 0.018), (0.026, 0.030), (0.012, 0.036), (0, 0.037)], t_celik, 20, ang=45))
    for s_ in (-1, 1):
        a, b = Vector((s_ * 0.014, ky, z0 + 0.026)), Vector((s_ * 0.118, ky, 0.653))
        for t0, t1, r in ((0, 0.16, 0.0062), (0.14, 0.58, 0.0042), (0.56, 1.0, 0.0027)):
            p.append(mw.rod("anten", [a.lerp(b, t0), a.lerp(b, t1)], r, t_krom, n=8))
        p.append(mw.sphere("top", b, (0.016, 0.016, 0.016), t_krom, segs=10))
    return "RetroTV", sigdir_kutu(p, "RetroTV")
