# E2 (#194): çamaşırhanenin küçük eşyaları (grup 5-20). kit_yeni.py'den sonra aynı ad alanında çalışır.


# ---------------- Ortak yardımcılar ----------------
def resim_mal(ad, puruz=0.55, **ek):
    im = bpy.data.images.load(os.path.join(HERE, "resim", ad + ".png"), check_existing=True)
    return T("T_Resim_" + ad, (1, 1, 1), "resim", resim=im, puruz=puruz, kir=ek.pop("kir", 0.03), oynak=0.03, **ek)


def kabuk(ad, sat, m, kal=0.010, fm=None, ang=70, uv_yon=False, uvk=None):
    """Nokta ızgarasından (satır satır) kalınlığı olan kumaş ya da levha. fm(satır, sütun) -> m listesindeki sıra.
    Desen: u satır içinde, v satırlar boyunca, metre (uv_yon: yer değiştirir). uvk(i, j): resim UV'si."""
    G = [[Vector(q) for q in r] for r in sat]
    n, k = len(G), len(G[0])
    ust, alt = [], []
    for i in range(n):
        for j in range(k):
            du = G[i][min(k - 1, j + 1)] - G[i][max(0, j - 1)]
            dv = G[min(n - 1, i + 1)][j] - G[max(0, i - 1)][j]
            nr = du.cross(dv)
            nr = nr.normalized() if nr.length > 1e-12 else Vector((0, 0, 1))
            ust.append(G[i][j] + nr * kal / 2)
            alt.append(G[i][j] - nr * kal / 2)
    N = n * k
    oi, oj = n // 2, k // 2
    U, V = [0.0], [0.0]
    for j in range(1, k):
        U.append(U[-1] + (G[oi][j] - G[oi][j - 1]).length)
    for i in range(1, n):
        V.append(V[-1] + (G[i][oj] - G[i - 1][oj]).length)
    koor = (lambda i, j: uvk(i, j)) if uvk else ((lambda i, j: (V[i], U[j])) if uv_yon else (lambda i, j: (U[j], V[i])))
    fs, uv, mi = [], [], []

    def ekle(f, ij, q):
        fs.append(f)
        uv.extend(koor(*c) for c in ij)
        mi.append(q)

    for i in range(n - 1):
        for j in range(k - 1):
            a, c, ij = i * k + j, fm(i, j) if fm else 0, [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]
            f = (a, a + 1, a + k + 1, a + k)
            ekle(f, ij, c)
            ekle(tuple(N + q for q in f[::-1]), ij[::-1], c)
    cev = [(0, j) for j in range(k)] + [(i, k - 1) for i in range(1, n)] + [(n - 1, j) for j in range(k - 2, -1, -1)] + [(i, 0) for i in range(n - 2, 0, -1)]
    for a, b in zip(cev, cev[1:] + cev[:1]):
        p, q = a[0] * k + a[1], b[0] * k + b[1]
        ekle((p, N + p, N + q, q), [a, a, b, b], fm(min(a[0], b[0], n - 2), min(a[1], b[1], k - 2)) if fm else 0)
    return mw.raw(ad, ust + alt, fs, m, ang, fix=True, uv=uv, fm=mi if fm else None)


def halkalar(ad, rings, m, fm=None, ang=60, caps=(True, True), uv_yon=False, enk=None):
    """Aynı sayıda noktalı kapalı halkalardan gövde (torba, oyuncak, şişe); desen koordinatı metre. enk: çevre ölçüsü (u=enk*j/n)."""
    R_ = [[Vector(q) for q in r] for r in rings]
    n, k = len(R_), len(R_[0])
    cevre = enk or max(sum((r[j] - r[j - 1]).length for j in range(k)) for r in R_)
    V = [0.0]
    for i in range(1, n):
        V.append(V[-1] + sum((R_[i][j] - R_[i - 1][j]).length for j in range(k)) / k)
    vs = [q for r in R_ for q in r]
    fs, uv, mi = [], [], []
    for i in range(n - 1):
        for j in range(k):
            q = (j + 1) % k
            fs.append((i * k + j, i * k + q, (i + 1) * k + q, (i + 1) * k + j))
            c = [(cevre * j / k, V[i]), (cevre * (j + 1) / k, V[i]), (cevre * (j + 1) / k, V[i + 1]), (cevre * j / k, V[i + 1])]
            uv += [(b, a) for a, b in c] if uv_yon else c
            mi.append(fm(i, j) if fm else 0)
    for e, var in ((0, caps[0]), (n - 1, caps[1])):
        if var:
            f = [e * k + j for j in range(k)]
            fs.append(tuple(f[::-1] if e == 0 else f))
            uv += [(cevre * j / k, V[e]) for j in range(k)]
            mi.append(fm(min(e, n - 2), 0) if fm else 0)
    return mw.raw(ad, vs, fs, m, ang, fix=True, uv=uv, fm=mi if fm else None)


def dilim(o, z, ust=True):
    """Gövdeyi z yüksekliğinden keser; ust: üst parça kalır."""
    mw.apply_mods(o)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, z - o.location.z), plane_no=(0, 0, 1), clear_outer=not ust, clear_inner=ust)
    bmesh.ops.contextual_create(bm, geom=[e for e in r["geom_cut"] if isinstance(e, bmesh.types.BMEdge)])
    bm.to_mesh(o.data)
    bm.free()
    return mw.soft(o, 40)


def dikis(p, pts, nrm, m, L=0.010, bos=0.007, w=0.0020, h=0.0007):
    """Kesik kesik dikiş: çizgi boyunca, nrm yönüne h kadar kalkık küçük yamalar."""
    pts, nrm = [Vector(q) for q in pts], Vector(nrm).normalized()
    vs, fs, kalan = [], [], bos / 2
    for a, b in zip(pts, pts[1:]):
        d = b - a
        T_ = d.length
        if T_ < 1e-9:
            continue
        t = d / T_
        s = t.cross(nrm).normalized() * w / 2
        x = kalan
        while x + L * 0.5 < T_:
            q0, q1 = a + t * x + nrm * h, a + t * min(T_, x + L) + nrm * h
            i = len(vs)
            vs += [q0 - s, q0 + s, q1 + s, q1 - s]
            fs.append((i, i + 1, i + 2, i + 3))
            x += L + bos
        kalan = max(0.0, x - T_)
    if fs:
        o = mw.raw("dikis", vs, fs, m, 30)
        n = o.data.polygons[0].normal
        if n.dot(nrm) < 0:
            o.data.flip_normals()
        p.append(o)


def dikdortgen(x, z, w, h, y, r=0.0):
    """Ön yüzde (−Y) kapalı dikdörtgen yol (dikiş için)."""
    q = [(a, b) for a, b, _, _ in mw.rrect(w, h, r, 3)] if r else [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]
    return [(x + a, y, z + b) for a, b in q + q[:1]]


def nakis_cicek(p, loc, r, renk, yaprak_m, eksen="y", rot=(0, 0, 0), n=5):
    """Nakış ya da boya çiçek: beş yaprak, göbek, iki yaprakçık; ince kabartma."""
    M_ = Matrix.Translation(Vector(loc)) @ Matrix.Rotation(math.radians(rot[2]), 4, "Z") @ Matrix.Rotation(math.radians(rot[1]), 4, "Y") @ Matrix.Rotation(math.radians(rot[0]), 4, "X")

    def nokta(cx, cz, rr, m, h, oval=1.0, don=0.0, k=8):
        q = [(rr * math.cos(a), rr * oval * math.sin(a)) for a in (2 * math.pi * i / k for i in range(k))]
        c, s = math.cos(don), math.sin(don)
        o = mw.raw("cicek", [mw._map(eksen, cx + a * c - b * s, cz + a * s + b * c, h) for a, b in q], [tuple(range(k))], m, 35)
        o.data.transform(M_)
        p.append(o)

    for s_ in (-1, 1):
        nokta(s_ * r * 1.05, -r * 0.75, r * 0.50, yaprak_m, 0.0005, 0.45, s_ * 0.6)
    for i in range(n):
        a = math.pi / 2 + 2 * math.pi * i / n
        nokta(r * 0.60 * math.cos(a), r * 0.60 * math.sin(a), r * 0.46, renk, 0.0008 + 0.0002 * (i % 2))
    nokta(0, 0, r * 0.28, t_yag, 0.0014)


def mandal(p, x, y, z, h=0.055, m=None):
    p.append(mw.cb("mandal", (x, y, z), (0.012, 0.024, h), m or t_mandal, 0.003))


def cekim(ad, pts, r, m, n=6, sub=2, **ek):
    return mw.rod(ad, pts, r, m, n=n, sub=sub, **ek)


def topak(ad, loc, size, m, seed, nu=18, nv=10, g=0.11, uv_yon=False):
    """Buruşuk kumaş topağı."""
    rnd = random.Random(seed)
    f = [rnd.uniform(0, 6.28) for _ in range(6)]
    rings = []
    for i in range(nv + 1):
        t = math.pi * (0.02 + 0.96 * i / nv)
        r_ = []
        for j in range(nu):
            a = 2 * math.pi * j / nu
            d = Vector((math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), -math.cos(t)))
            k = 1 + g * math.sin(3 * a + 2.2 * t + f[0]) * math.sin(t) + g * 0.7 * math.sin(5 * a - 3 * t + f[1]) * math.sin(t) + g * mw.fbm(d, 2.4, seed)
            r_.append((loc[0] + d.x * size[0] / 2 * k, loc[1] + d.y * size[1] / 2 * k, loc[2] + d.z * size[2] / 2 * k))
        rings.append(r_)
    return halkalar(ad, rings, m, ang=80, uv_yon=uv_yon)


def katli(p, x, y, z, w, d, h, m, rz=0.0, serit_m=None):
    """Katlanmış havlu: önü kıvrım, arası iki kat çizgisi."""
    kat = 2
    hh = h / kat
    for k in range(kat):
        i = hh * 0.48
        o = mw.rr("katli", (0, 0, 0), [(w - i, d - i, 0.012, 0), (w - i * 0.35, d - i * 0.35, 0.018, hh * 0.16), (w, d, 0.022, hh * 0.50), (w - i * 0.35, d - i * 0.35, 0.018, hh * 0.84), (w - i, d - i, 0.012, hh)], m, s=2, ang=80)
        o.location, o.rotation_euler = (x, y, z + k * hh), (0, 0, math.radians(rz))
        p.append(o)
    if serit_m:
        for q in (0.24, 0.31):
            o = mw.cb("serit", (0, 0, 0), (0.012, d - hh * 0.55, 0.0016), serit_m, 0)
            c, s = math.cos(math.radians(rz)), math.sin(math.radians(rz))
            o.location, o.rotation_euler = (x + (q * w) * c, y + (q * w) * s, z + h + 0.0004), (0, 0, math.radians(rz))
            p.append(o)


t_kum = T("T_Kum", rgb(232, 210, 170), puruz=0.36, kir=0.05)
t_kirmizi = T("T_Kirmizi", rgb(214, 48, 44), puruz=0.22, kir=0.03)
t_mavi = T("T_Mavi", rgb(44, 112, 206), puruz=0.25, kir=0.03)
t_bordo = T("T_Bordo", rgb(158, 40, 48), puruz=0.30, kir=0.06)
t_deri = T("T_Deri", rgb(138, 78, 48), "tas", rgb(112, 58, 34), puruz=0.55, kabart=0.2, kir=0.1, olcek=2.0)
t_izgara_bezi = T("T_IzgaraBezi", rgb(104, 76, 60), "orgu", rgb(56, 38, 30), puruz=0.85, olcek=170, kabart=0.5, kir=0.0)
t_ekran = T("T_Ekran", rgb(30, 60, 50), puruz=0.10, kir=0.0, oynak=0.10)
t_bant_pembe = T("T_BantPembe", rgb(240, 138, 164), "kumas", rgb(228, 116, 146), puruz=0.7, kir=0.05)
t_sari_boya = T("T_SariBoya", rgb(248, 188, 40), puruz=0.32, kenar=0.10, kenar_renk=rgb(200, 190, 176), kir=0.08)
t_bal = T("T_Bal", rgb(226, 146, 70), "ahsap", rgb(180, 100, 38), puruz=0.40, kabart=0.2, kenar=0.08, kir=0.10)
t_keten = T("T_Keten", rgb(246, 234, 208), "kumas", rgb(232, 214, 182), puruz=0.92, kabart=0.5, kir=0.10)
t_bez_kirmizi = T("T_BezKirmizi", rgb(214, 74, 76), "kumas", rgb(194, 56, 62), puruz=0.92, kabart=0.5, kir=0.10)
t_kot = T("T_Kot", rgb(92, 128, 176), "kumas", rgb(70, 102, 150), puruz=0.92, kabart=0.6, kir=0.10)
t_kot_koyu = T("T_KotKoyu", rgb(62, 92, 142), "kumas", rgb(48, 74, 120), puruz=0.92, kabart=0.6, kir=0.10)
t_orgu_pembe = T("T_OrguPembe", rgb(228, 120, 128), "orgu", rgb(186, 78, 90), puruz=0.95, olcek=55, kabart=0.9, kir=0.10)
t_havlu = T("T_Havlu", rgb(250, 240, 220), "kece", rgb(236, 222, 196), puruz=0.95, kabart=0.7, kir=0.08)
t_havlu_mavi = T("T_HavluMavi", rgb(168, 206, 240), "kece", rgb(144, 186, 226), puruz=0.95, kabart=0.7, kir=0.08)
t_havlu_pembe = T("T_HavluPembe", rgb(248, 180, 192), "kece", rgb(236, 158, 174), puruz=0.95, kabart=0.7, kir=0.08)
t_havlu_sari = T("T_HavluSari", rgb(252, 220, 130), "kece", rgb(244, 204, 104), puruz=0.95, kabart=0.7, kir=0.08)
t_potikare = T("T_Potikare", rgb(250, 238, 224), "potikare", rgb(216, 72, 80), puruz=0.92, olcek=26, kabart=0.4, kir=0.08)
t_gomlek_mavi = T("T_GomlekMavi", rgb(150, 184, 222), "kumas", rgb(140, 180, 222), puruz=0.92, kabart=0.4, kir=0.10)
t_gomlek_pembe = T("T_GomlekPembe", rgb(240, 146, 158), "kumas", rgb(226, 126, 142), puruz=0.92, kabart=0.4, kir=0.10)
t_ip = T("T_Ip", rgb(238, 220, 182), "kumas", rgb(214, 192, 148), puruz=0.95, kabart=0.6, kir=0.15)
t_mandal = T("T_Mandal", rgb(214, 150, 84), "ahsap", rgb(176, 112, 56), puruz=0.6, kir=0.05)
t_yaprak = T("T_Yaprak", rgb(124, 180, 70), "tas", rgb(82, 148, 58), puruz=0.42, olcek=1.6, kir=0.18, oynak=0.12)
t_yaprak_koyu = T("T_YaprakKoyu", rgb(90, 150, 56), "tas", rgb(54, 116, 54), puruz=0.42, olcek=1.6, kir=0.18, oynak=0.12)
t_toprak = T("T_Toprak", rgb(92, 60, 42), "tas", rgb(58, 36, 26), puruz=1.0, olcek=8, kabart=1.0, kir=0.2)
t_kiremit = T("T_Kiremit", rgb(222, 122, 80), "tas", rgb(204, 102, 62), puruz=0.8, olcek=0.8, kabart=0.2, kir=0.12)
t_karton = T("T_Karton", rgb(214, 160, 100), "tas", rgb(198, 142, 84), puruz=0.92, olcek=0.5, kabart=0.15, kir=0.15)
t_karton_bant = T("T_KartonBant", rgb(232, 200, 146), "kumas", rgb(222, 188, 132), puruz=0.55, kir=0.05)
t_cinko = T("T_Cinko", rgb(200, 202, 202), "tas", rgb(172, 176, 178), puruz=0.40, metal=0.85, olcek=2.6, kir=0.18)
glass_mavi = M("Kit_GlassBlue", (0.30, 0.62, 0.90), rough=0.06)
mw.SPEC["Kit_GlassBlue"]["kind"] = "glass"


# ---------------- E2.5 Su sebili ----------------
@yeni(boy=1024)
def water_cooler():
    # Gövde solda, bardaklık sağda: toplam en eskisiyle aynı (0,32 m).
    p, W, cx = [], 0.262, -0.029
    f, a = -0.150, 0.160
    cy, D = (f + a) / 2, a - f
    o = mw.rr("govde", (cx, cy, 0), [(W - 0.030, D - 0.030, 0.026, 0.040), (W - 0.006, D - 0.006, 0.034, 0.046), (W, D, 0.036, 0.060), (W, D, 0.036, 0.930), (W - 0.008, D - 0.008, 0.032, 0.946), (W - 0.030, D - 0.030, 0.024, 0.954)], t_kum, s=3, ang=50)
    p.append(mw.hole(o, mw.rr("kes", (cx, f, 0.735), [(0.176, 0.300, 0.030, -0.062), (0.176, 0.300, 0.030, 0.050)], t_kum, s=3, axis="y")))
    # Üst pano ve niş çerçevesi
    p.append(mw.sweep("pano", mw.rrect(W - 0.030, 0.470, 0.020, 3), [(0, 0), (0, 0.005), (-0.003, 0.007), (-0.0135, 0.007), (-0.016, 0.005), (-0.016, 0)], t_kum, plane="xz", loc=(cx, f, 0.695)))
    p.append(mw.sweep("nis", mw.rrect(0.196, 0.320, 0.038, 4), [(0, 0), (0, 0.005), (-0.004, 0.0095), (-0.009, 0.008), (-0.012, -0.004)], t_kum, plane="xz", loc=(cx, f, 0.735), ang=55))
    p.append(mw.puck("alt", (cx, f + 0.001, 0.262), W - 0.030, 0.330, 0.007, 0.016, t_kum, 0.003, 3, "y"))
    for k in range(5):
        z = 0.345 - k * 0.036
        p.append(mw.rod("panjur", [(cx - 0.072, f - 0.005, z), (cx - 0.066, f - 0.008, z), (cx + 0.066, f - 0.008, z), (cx + 0.072, f - 0.005, z)], [0.004, 0.0085, 0.0085, 0.004], t_kum, n=8, flat=(1, 1)))
        p.append(mw.cb("p_golge", (cx, f - 0.0063, z - 0.010), (0.134, 0.002, 0.004), t_ceviz, 0))
    for x in (cx - 0.104, cx + 0.104):
        for z in (0.118, 0.406, 0.480, 0.912):
            vida(p, x, f - 0.006, z, t_krom, 0.007)
    # Musluklar: soğuk mavi, sıcak kırmızı
    for s_, m in ((-1, t_kirmizi), (1, t_mavi)):
        x = cx + s_ * 0.043
        p.append(mw.spin("m_dip", (x, f + 0.058, 0.800), [(0.017, 0), (0.017, 0.008), (0.012, 0.011)], t_krom, 14, "y"))
        p.append(mw.spin("m_boru", (x, f + 0.055, 0.800), [(0.011, 0), (0.011, 0.052), (0.008, 0.056), (0, 0.056)], t_krem, 12, "y"))
        p.append(mw.spin("m_govde", (x, f + 0.018, 0.762), [(0.007, 0), (0.0095, 0.002), (0.0105, 0.018), (0.016, 0.030), (0.0165, 0.050), (0.012, 0.058), (0.007, 0.060), (0.006, 0.070)], t_krem, 12, ang=50))
        p.append(mw.rr("m_kol", (x, f + 0.012, 0.832), [(0.030, 0.034, 0.010, 0), (0.036, 0.040, 0.013, 0.004), (0.036, 0.040, 0.013, 0.010), (0.028, 0.032, 0.010, 0.014)], m, s=3))
    # Damlalık: krom tepsi, ızgara
    p.append(mw.rr("tepsi", (cx, -0.146, 0.585), [(0.180, 0.080, 0.014, 0), (0.194, 0.094, 0.020, 0.006), (0.196, 0.098, 0.022, 0.034), (0.186, 0.088, 0.018, 0.036), (0.180, 0.082, 0.014, 0.028)], t_krom, s=3, ang=50))
    for k in range(9):
        p.append(mw.cb("t_yarik", (cx - 0.072 + k * 0.018, -0.146, 0.6135), (0.007, 0.062, 0.002), t_siyah, 0))
    # Boyun ve damacana
    p.append(mw.spin("bilezik", (cx, cy, 0.950), [(0.094, 0), (0.096, 0.005), (0.092, 0.022), (0.084, 0.030), (0.070, 0.032)], t_kum, 24, ang=50))
    R0 = 0.124
    prof = [(0.052, 0.978), (0.074, 0.990), (R0 - 0.014, 1.004), (R0 - 0.002, 1.022)]
    for z in (1.085, 1.210, 1.325):
        prof += [(R0 - 0.002, z - 0.020), (R0 + 0.003, z - 0.012), (R0 + 0.003, z + 0.012), (R0 - 0.002, z + 0.020)]
    prof += [(R0 - 0.004, 1.392), (R0 - 0.014, 1.418), (R0 - 0.034, 1.434), (R0 - 0.060, 1.440), (0, 1.436)]
    p.append(mw.spin("damacana", (cx, cy, 0), prof, glass_mavi, 28, ang=60))
    t_su = T("T_Su", rgb(112, 176, 220), puruz=0.10, kir=0.0, oynak=0.12)
    t_bogum = T("T_Bogum", rgb(132, 190, 232), puruz=0.12, kir=0.0)
    for z in (1.085, 1.210, 1.325):
        p.append(mw.spin("bogum", (cx, cy, z), [(R0 - 0.001, -0.017), (R0 + 0.0045, -0.009), (R0 + 0.0045, 0.009), (R0 - 0.001, 0.017)], t_bogum, 28, ang=70))
    p.append(mw.spin("dip", (cx, cy, 0), [(0.050, 0.978), (0.074, 0.989), (R0 - 0.013, 1.003), (R0 - 0.0005, 1.024)], t_bogum, 28, ang=70))
    p.append(mw.spin("su", (cx, cy, 0), [(0.050, 0.984), (R0 - 0.022, 1.010), (R0 - 0.010, 1.030), (R0 - 0.010, 1.262), (0, 1.262)], t_su, 20, ang=60))
    # Bardaklık (sağ yan)
    bx, by = 0.1365, -0.055
    p.append(mw.spin("tup", (bx, by, 0.560), [(0.0205, 0), (0.0205, 0.330)], glass, 14))
    for k in range(13):
        p.append(mw.spin("bardak", (bx, by, 0.500 + k * 0.0275), [(0.0125, 0), (0.0185, 0.036), (0.0195, 0.037), (0.0165, 0.034)], t_kagit if k % 3 else t_havlu_pembe, 10, ang=60))
    p.append(mw.spin("b_kapak", (bx, by, 0.884), [(0.0232, 0), (0.0235, 0.012), (0.018, 0.019), (0.008, 0.023), (0.006, 0.030), (0.007, 0.034), (0, 0.037)], t_pirinc, 14, ang=45))
    p.append(mw.spin("b_dip", (bx, by, 0.545), [(0.0205, 0), (0.0235, 0.003), (0.0235, 0.022), (0.0205, 0.025)], t_pirinc, 14, ang=45))
    for z in (0.556, 0.840):
        p.append(mw.cb("b_lama", (cx + W / 2 + 0.004, by, z), (0.010, 0.050, 0.018), t_pirinc, 0.002))
    p.append(mw.spin("b_halka", (bx, by, 0.832), [(0.0205, 0), (0.0232, 0.002), (0.0232, 0.016), (0.0205, 0.018)], t_pirinc, 14, ang=45))
    # Ayaklar
    for x in (cx - 0.095, cx + 0.095):
        for y in (f + 0.040, a - 0.040):
            p.append(mw.spin("ayak", (x, y, 0), [(0.020, 0), (0.027, 0.004), (0.029, 0.014), (0.022, 0.024), (0.015, 0.028), (0.020, 0.036), (0.020, 0.044)], t_pirinc, 14, ang=55))
    # Arka panjur
    for k in range(5):
        p.append(mw.cb("arka_yarik", (cx, a + 0.0003, 0.330 - k * 0.030), (0.120, 0.0016, 0.010), t_ceviz, 0))
    return "WaterCooler", sigdir_kutu(p, "WaterCooler")


# ---------------- E2.6 Tezgah radyosu ----------------
@yeni(boy=1024)
def audio_radio():
    # Köken taban ortası; ışıklı kadran ayrı yuvada (Kit_EmitAmber).
    p, W, H, z0 = [], 0.292, 0.262, 0.030
    f, a = -0.056, 0.056

    def kasa(m, g=0.0):
        h = [(W - 0.016, H - 0.016, 0.046, a - 0.001), (W - 0.004, H - 0.004, 0.052, a - 0.007), (W, H, 0.054, a - 0.018), (W, H, 0.054, f + 0.018), (W - 0.004, H - 0.004, 0.052, f + 0.007), (W - 0.016, H - 0.016, 0.046, f + 0.001)]
        return mw.rr("kasa", (0, 0, z0 + H / 2), [(w + g, b + g, r, -y) for w, b, r, y in h], m, s=5, axis="y", ang=50)

    zc = z0 + 0.078
    p.append(dilim(kasa(t_kum), zc, True))
    p.append(dilim(kasa(t_bordo, 0.002), zc + 0.0008, False))
    # Izgara
    gz = 0.212
    p.append(mw.puck("bez", (0, f + 0.0015, gz), 0.212, 0.094, 0.004, 0.020, t_izgara_bezi, 0.001, 3, "y"))
    p.append(mw.sweep("g_cerceve", mw.rrect(0.226, 0.108, 0.026, 4), [(0, 0), (0.001, 0.006), (-0.003, 0.010), (-0.008, 0.009), (-0.010, 0.003)], t_krom, plane="xz", loc=(0, f, gz), ang=60))
    for x in (-0.104, 0.104):
        for z in (gz - 0.045, gz + 0.045):
            vida(p, x, f - 0.008, z, t_krom, 0.005)
    # Kadran
    kz = 0.132
    p.append(mw.puck("kadran", (0, f + 0.001, kz), 0.196, 0.034, 0.0035, 0.010, amber, 0.001, 3, "y"))
    p.append(mw.sweep("k_cerceve", mw.rrect(0.208, 0.046, 0.016, 4), [(0, 0), (0.001, 0.005), (-0.003, 0.008), (-0.0065, 0.007), (-0.008, 0.002)], t_krom, plane="xz", loc=(0, f, kz), ang=60))
    for k in range(17):
        p.append(mw.cb("cizik", (-0.080 + k * 0.010, f - 0.0032, kz - 0.002), (0.0012, 0.001, 0.014 if k % 4 == 0 else 0.007), t_ceviz, 0))
    p.append(mw.cb("ibre", (0.012, f - 0.0045, kz), (0.0036, 0.002, 0.030), t_kirmizi, 0))
    # Düğmeler ve üç yarık
    for x in (-0.092, 0.092):
        n = 18
        p.append(mw.spin("d_dip", (x, f, 0.072), [(0.0255, 0), (0.0255, 0.003), (0.022, 0.005)], t_krem, 18, "y"))
        vs = []
        for h, r in ((0.004, 0.0235), (0.018, 0.0225), (0.0215, 0.0195)):
            vs += [mw._map("y", r * (1 - 0.055 * (j % 2)) * math.cos(math.pi * j / n), r * (1 - 0.055 * (j % 2)) * math.sin(math.pi * j / n), h) for j in range(2 * n)]
        N = 2 * n
        fs = [(k * N + j, k * N + (j + 1) % N, (k + 1) * N + (j + 1) % N, (k + 1) * N + j) for k in range(2) for j in range(N)] + [tuple(range(2 * N, 3 * N))]
        p.append(mw.raw("dugme", vs, fs, t_krem, 30, (x, f, 0.072), fix=True))
        p.append(mw.spin("d_yuz", (x, f - 0.0210, 0.072), [(0.0150, 0), (0.0145, 0.0022), (0, 0.0030)], t_krom, 16, "y"))
    for k in range(3):
        p.append(mw.rod("yarik", [(-0.034, f - 0.002, 0.086 - k * 0.012), (0.034, f - 0.002, 0.086 - k * 0.012)], 0.0032, t_krom, n=6))
        p.append(mw.cb("y_koyu", (0, f - 0.0052, 0.086 - k * 0.012), (0.064, 0.0012, 0.0024), t_siyah, 0))
    # Deri sap: iki yandaki saplamadan kavis
    yol = [(-0.1535, 0.248), (-0.150, 0.285), (-0.128, 0.328), (-0.085, 0.352), (0, 0.362), (0.085, 0.352), (0.128, 0.328), (0.150, 0.285), (0.1535, 0.248)]
    c = curve2(yol, 3)
    w = 0.015
    p.append(kabuk("sap", [[(x, -w, z), (x, -w * 0.5, z + 0.0014), (x, w * 0.5, z + 0.0014), (x, w, z)] for x, z in c], t_deri, 0.007))
    for s_ in (-1, 1):
        d = []
        for i in range(2, len(c) - 3):
            (x0, z0_), (x1, z1) = c[i], c[i + 1]
            nx, nz = -(z1 - z0_), (x1 - x0)
            L = math.hypot(nx, nz)
            nx, nz = nx / L * 0.0048, nz / L * 0.0048
            y = s_ * w * 0.70
            d.append((Vector((x0 * 0.85 + x1 * 0.15 + nx, y, z0_ * 0.85 + z1 * 0.15 + nz)), Vector((x0 * 0.35 + x1 * 0.65 + nx, y, z0_ * 0.35 + z1 * 0.65 + nz))))
        vs, fs = [], []
        for a0, a1 in d:
            i = len(vs)
            vs += [a0 + Vector((0, -0.0009, 0)), a0 + Vector((0, 0.0009, 0)), a1 + Vector((0, 0.0009, 0)), a1 + Vector((0, -0.0009, 0))]
            fs.append((i, i + 3, i + 2, i + 1))
        o = mw.raw("sap_dikis", vs, fs, t_keten, 30)
        p.append(o)
        x = s_ * 0.1535
        p.append(mw.spin("saplama", (s_ * 0.1500, 0, 0.246), [(0.016, 0), (0.016, 0.004), (0.010, 0.008), (0.0095, 0.0115), (0, 0.0130)], t_pirinc, 14, "y", rot=(0, 0, 90 * s_), ang=45))
    # Anten (sağ arka)
    ax, ay = 0.118, 0.036
    p.append(mw.spin("a_dip", (ax, ay, 0.272), [(0.012, 0), (0.012, 0.012), (0.008, 0.016), (0.008, 0.024), (0.005, 0.026)], t_krom, 12, ang=45))
    for z1, z2, r in ((0.290, 0.350, 0.0042), (0.346, 0.402, 0.0032), (0.398, 0.448, 0.0022)):
        p.append(mw.rod("anten", [(ax, ay, z1), (ax, ay, z2)], r, t_krom, n=8))
    p.append(mw.sphere("a_top", (ax, ay, 0.451), (0.010, 0.010, 0.010), t_krom, segs=8))
    # Ayaklar, arka yarıklar
    for x in (-0.095, 0.095):
        for y in (-0.030, 0.030):
            p.append(mw.spin("ayak", (x, y, 0.015), [(0.012, 0), (0.016, 0.003), (0.016, 0.010), (0.011, 0.016)], t_pirinc, 12))
    for x in (-0.040, 0.040):
        for k in range(4):
            p.append(mw.cb("arka", (x, a - 0.0008, 0.215 - k * 0.018), (0.056, 0.002, 0.0070), t_siyah, 0))
    for x in (-0.118, 0.118):
        for z in (0.125, 0.262):
            o = vida(p, x, a - 0.002, z, t_krom, 0.006)
            o.rotation_euler = (0, 0, math.pi)
    return "Audio_Radio", sigdir_kutu(p, "Audio_Radio")


# ---------------- E2.7 Tezgah bilgisayarı ----------------
def tuslar(p, x0, y0, z0, egim):
    """Klavye tuşları: konik kapaklar; dördüncü sıranın sonundaki iki tuş kırmızı."""
    ad = {0: t_krem, 1: t_kum, 2: t_kirmizi}
    sira = [([1.0] * 13, 3), ([1.4] + [1.0] * 11 + [1.6], 2), ([1.7] + [1.0] * 10 + [2.3], 1), ([1.3, 1.3, 7.4, 1.3, 1.3, 1.4], 0)]
    P = 0.0292
    for w_, r in sira:
        x = x0
        top = sum(w_)
        for i, u in enumerate(w_):
            L = u * P * 14.0 / top - 0.0035
            cx = x + (u * P * 14.0 / top) / 2
            x += u * P * 14.0 / top
            y = y0 + r * 0.0290
            z = z0 + r * 0.0290 * egim
            m = ad[2] if (r == 2 and i == 12) or (r == 1 and i == 11) else ad[1] if (i in (0, len(w_) - 1) or (r == 0 and i != 2)) else ad[0]
            vs = [(cx + a * L / 2 * k, y + b * 0.0128 * k + (0.001 if h else 0), z + h) for k, h in ((1.0, 0), (1.0, 0.004), (0.80, 0.0125)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            fs = [(k * 4 + j, k * 4 + (j + 1) % 4, k * 4 + 4 + (j + 1) % 4, k * 4 + 4 + j) for k in range(2) for j in range(4)] + [(8, 9, 10, 11)]
            p.append(mw.raw("tus", vs, fs, m, 30, fix=True))


@yeni(boy=1024)
def dev_terminal():
    # Oyunun ekran yüzeyi (0; −0,115; 0,28) noktasında 0,41 x 0,29: çerçeve onun önüne taşar, cam arkasında kalır.
    p, Z = [], 0.285
    h = 0.422
    # Ön kasa: ağız içe döner
    halka = [(0.520, h - 0.020, 0.040, 0.020), (0.536, h - 0.004, 0.046, 0.026), (0.540, h, 0.048, 0.036), (0.540, h, 0.048, 0.112), (0.534, h - 0.006, 0.045, 0.121), (0.520, h - 0.020, 0.038, 0.1255), (0.436, 0.318, 0.030, 0.1265, 0, -0.005), (0.424, 0.306, 0.036, 0.1235, 0, -0.005), (0.410, 0.292, 0.040, 0.104, 0, -0.005)]
    p.append(mw.rr("kasa", (0, 0, Z), halka, t_kum, s=4, axis="y", caps=(True, False), ang=45))
    p.append(mw.rr("cam", (0, 0, Z - 0.005), [(0.412, 0.294, 0.040, 0.100), (0.396, 0.278, 0.040, 0.1045), (0.330, 0.220, 0.040, 0.1090), (0.200, 0.120, 0.030, 0.1115)], t_ekran, s=4, axis="y", caps=(False, True), ang=80))
    p.append(mw.sweep("derz", mw.rrect(0.5402, h + 0.0002, 0.048, 4), [(0.0004, 0.052), (0.0004, 0.055)], t_ceviz, plane="xz", loc=(0, 0, Z)))
    # Arka: daralan tüp kutusu
    p.append(mw.rr("tup", (0, 0, Z), [(0.300, 0.236, 0.040, -0.262, 0, 0.0), (0.330, 0.266, 0.050, -0.256, 0, 0.0), (0.346, 0.282, 0.054, -0.240, 0, 0.0), (0.470, 0.372, 0.056, -0.060, 0, 0.0), (0.500, 0.392, 0.050, 0.024)], t_kum, s=4, axis="y", caps=(True, False), ang=45))
    for x in (-0.070, 0.070):
        for k in range(6):
            p.append(mw.cb("arka_y", (x, 0.2618, Z + 0.075 - k * 0.018), (0.090, 0.002, 0.0080), t_siyah, 0))
    for s_ in (-1, 1):
        for k in range(7):
            o = mw.cb("yan_y", (s_ * 0.2135, 0.125, Z + 0.055 - k * 0.018), (0.003, 0.080, 0.0080), t_siyah, 0, rot=(0, 0, s_ * 19))
            p.append(o)
    for k in range(9):
        o = mw.cb("ust_y", (-0.112 + k * 0.028, 0.115, Z + 0.1725), (0.009, 0.090, 0.003), t_siyah, 0, rot=(-14.5, 0, 0))
        p.append(o)
    for x in (-0.215, 0.215):
        for z in (Z - 0.160, Z + 0.160):
            o = vida(p, x, -0.018, z, t_krom, 0.008)
            o.rotation_euler = (0, 0, math.pi)
    # Alt çerçeve: yarıklar, ışık, düğme
    for k in range(3):
        p.append(mw.cb("on_y", (-0.170, -0.1262, 0.115 - k * 0.0095), (0.090, 0.0022, 0.0045), t_siyah, 0))
    p.append(mw.spin("isik", (0.140, -0.1255, 0.104), [(0.0055, 0), (0.0050, 0.003), (0, 0.004)], glow_g, 10, "y"))
    p.append(mw.spin("d_dip", (0.190, -0.1250, 0.104), [(0.0185, 0), (0.0185, 0.003), (0.0150, 0.0045), (0.0145, 0.0025)], t_kum, 18, "y", ang=50))
    p.append(mw.spin("dugme", (0.190, -0.1270, 0.104), [(0.0125, 0), (0.0120, 0.0045), (0, 0.0055)], t_krem, 16, "y"))
    bant(p, (0.214, -0.1275, 0.455), 0.115, 0.036, t_bant_pembe, (0, 38, 0), 4, 7)
    # Döner taban
    p.append(mw.spin("taban", (0, 0.060, 0), [(0.150, 0), (0.158, 0.004), (0.158, 0.022), (0.150, 0.032), (0.118, 0.040), (0.112, 0.042)], t_kum, 30, ang=40))
    p.append(mw.spin("bilezik", (0, 0.060, 0.040), [(0.112, 0), (0.112, 0.010), (0.104, 0.012)], t_krom, 28))
    p.append(mw.spin("boyun", (0, 0.060, 0.050), [(0.100, 0), (0.128, 0.018), (0.140, 0.036)], t_kum, 28))
    for q in (-55, 0, 55):
        r = math.radians(q)
        o = vida(p, 0.157 * math.sin(r), 0.060 - 0.157 * math.cos(r), 0.014, t_krom, 0.006)
        o.rotation_euler = (0, 0, r)
    # Klavye
    kx, W = -0.045, 0.450
    y0, y1 = -0.332, -0.172
    p.append(mw.rr("klavye", (kx, (y0 + y1) / 2, 0), [(W - 0.010, y1 - y0 - 0.010, 0.012, 0.000), (W, y1 - y0, 0.016, 0.005), (W, y1 - y0, 0.016, 0.016), (W - 0.008, y1 - y0 - 0.008, 0.013, 0.021)], t_kum, s=3))
    eg = 0.13
    for v in p[-1].data.vertices:
        if v.co.z > 0.012:
            v.co.z += (v.co.y - (y0 - y1) / 2) * eg
    p.append(mw.cb("k_yatak", (kx, (y0 + y1) / 2 + 0.002, 0.0335), (W - 0.030, 0.128, 0.004), t_ceviz, 0, rot=(math.degrees(math.atan(eg)), 0, 0)))
    tuslar(p, kx - 0.2044, y0 + 0.0345, 0.0285, eg)
    # Kıvırcık kablo: arkadan sağa dolanır, klavyenin arkasına girer
    yol = mw.curve([(0.150, 0.235, 0.150), (0.225, 0.262, 0.070), (0.300, 0.200, 0.022), (0.326, 0.080, 0.018), (0.330, -0.060, 0.018), (0.300, -0.170, 0.018), (0.215, -0.215, 0.018), (0.176, -0.222, 0.018)], 10)
    uz = [0.0]
    for a, b in zip(yol, yol[1:]):
        uz.append(uz[-1] + (b - a).length)
    sar, pts, n = 34, [], 34 * 7
    R_ = 0.0095
    j = 0
    for i in range(n + 1):
        s = uz[-1] * i / n
        while j < len(uz) - 2 and uz[j + 1] < s:
            j += 1
        q = yol[j].lerp(yol[j + 1], (s - uz[j]) / max(1e-9, uz[j + 1] - uz[j]))
        t = (yol[min(len(yol) - 1, j + 1)] - yol[j]).normalized()
        yan = t.cross(Vector((0, 0, 1))).normalized()
        up = yan.cross(t)
        a = 2 * math.pi * sar * i / n
        e = min(1.0, i / 10, (n - i) / 10)
        pts.append(q + (yan * math.cos(a) + up * math.sin(a)) * R_ * e)
    p.append(mw.rod("kablo", pts, 0.0034, t_kum, n=4))
    return "Dev_Terminal", sigdir_kutu(p, "Dev_Terminal")


# ---------------- E2.8 Tezgah düğmeleri ----------------
def kubbe(p, r, z, h, m, n=30):
    p.append(mw.spin("kubbe", (0, 0, z), [(r, 0), (r, h * 0.16)] + [(r * math.cos(a), h * 0.16 + h * 0.84 * math.sin(a)) for a in (math.pi / 2 * k / 7 for k in range(1, 7))] + [(0, h)], m, n, ang=60))


@yeni(boy=512)
def dev_route_button():
    # Kubbenin rengi Unity'de düğmeye göre (makine / gazino / dışarı) değişir: Kit_DeviceRed yuvası.
    p, W = [], 0.160
    p.append(mw.rr("taban", (0, 0, 0), [(W - 0.012, W - 0.012, 0.020, 0.013), (W - 0.002, W - 0.002, 0.025, 0.017), (W, W, 0.026, 0.022), (W, W, 0.026, 0.040), (W - 0.004, W - 0.004, 0.024, 0.046), (W - 0.014, W - 0.014, 0.019, 0.049)], t_ceviz, s=4, ang=60))
    for x in (-1, 1):
        for y in (-1, 1):
            p.append(mw.spin("ayak", (x * 0.056, y * 0.056, 0), [(0.007, 0), (0.0115, 0.003), (0.0115, 0.008), (0.007, 0.014)], t_pirinc, 12))
            p.append(mw.spin("vida", (x * 0.0605, y * 0.0605, 0.0485), [(0.0095, 0), (0.0090, 0.0025), (0.006, 0.0045), (0, 0.0050)], t_pirinc, 12, ang=60))
            p.append(mw.cb("yarik", (x * 0.0605, y * 0.0605, 0.0532), (0.013, 0.0022, 0.0012), t_ceviz, 0, rot=(0, 0, 40 * x + 20 * y)))
    p.append(mw.spin("halka", (0, 0, 0.0475), [(0.064, 0), (0.065, 0.004), (0.063, 0.014), (0.059, 0.0185), (0.054, 0.0185), (0.0515, 0.014), (0.0515, 0.004)], t_krom, 32, ang=50))
    kubbe(p, 0.0505, 0.056, 0.051, red_b)
    return "Dev_RouteButton", sigdir_kutu(p, "Dev_RouteButton")


@yeni(boy=512)
def dev_day_button():
    p, W = [], 0.180
    p.append(mw.rr("kutu", (0, 0, 0), [(W, W, 0.020, 0.000), (W, W, 0.020, 0.004), (W - 0.010, W - 0.010, 0.020, 0.056), (W - 0.016, W - 0.016, 0.018, 0.063), (W - 0.028, W - 0.028, 0.012, 0.0655)], t_sari_boya, s=3, ang=45))
    for x in (-1, 1):
        for y in (-1, 1):
            o = mw.puck("kulak", (x * 0.0825, y * 0.0825, 0), 0.052, 0.052, 0.018, 0.025, t_sari_boya, 0.004, 4)
            p.append(o)
            for cx, cy, z, r in ((x * 0.0885, y * 0.0885, 0.018, 0.0105), (x * 0.066, y * 0.066, 0.065, 0.0095)):
                p.append(mw.spin("pul", (cx, cy, z), [(r * 1.45, 0), (r * 1.40, 0.002), (r, 0.0022)], t_celik, 14))
                p.append(mw.spin("civata", (cx, cy, z + 0.002), [(r, 0), (r, 0.0055), (r * 0.84, 0.0078), (0, 0.0080)], t_celik, 6, ang=25))
    # Yan kapaklar
    for k in range(4):
        r = Matrix.Rotation(math.radians(90 * k), 4, "Z")
        parts = [mw.puck("kapak", (0, -W / 2 + 0.0015, 0.032), 0.104, 0.040, 0.0045, 0.008, t_sari_boya, 0.0015, 2, "y", steps=1), mw.puck("golge", (0, -W / 2 + 0.0022, 0.032), 0.108, 0.044, 0.003, 0.010, t_ceviz, 0.0005, 2, "y", steps=1)]
        for x in (-0.042, 0.042):
            parts.append(mw.spin("vida", (x, -W / 2 - 0.0030, 0.032), [(0.0062, 0), (0.0055, 0.0020), (0, 0.0028)], t_krom, 8, "y"))
        for o in parts:
            mw.apply_mods(o)
            o.data.transform(r @ Matrix.Translation(o.location))
            o.location = (0, 0, 0)
            p.append(o)
    p.append(mw.spin("halka", (0, 0, 0.0640), [(0.084, 0), (0.085, 0.004), (0.081, 0.017), (0.076, 0.0215), (0.071, 0.0215), (0.068, 0.017), (0.068, 0.005)], t_krom, 36, ang=50))
    kubbe(p, 0.0665, 0.074, 0.057, red_b, 32)
    return "Dev_DayButton", sigdir_kutu(p, "Dev_DayButton")


# ---------------- E2.9 Katlama masası ve bohça ----------------
@yeni(boy=1024)
def folding_table():
    L, D, H = 1.40, 0.75, 0.825
    p = []
    p.append(mw.rr("tabla", (0, 0, 0), [(L - 0.020, D - 0.020, 0.052, H - 0.046), (L - 0.010, D - 0.010, 0.056, H - 0.044), (L - 0.010, D - 0.010, 0.056, H - 0.012), (L - 0.016, D - 0.016, 0.053, H - 0.004), (L - 0.034, D - 0.034, 0.046, H)], t_lam, s=5, ang=60))
    p.append(mw.sweep("bant_m", mw.rrect(L - 0.010, D - 0.010, 0.056, 5), [(0, 0.000), (0.0045, 0.001), (0.005, 0.004), (0.005, 0.026), (0.0045, 0.029), (0, 0.030)], t_celik, at=H - 0.044))
    for x in (-0.58, -0.29, 0.0, 0.29, 0.58):
        for s_ in (-1, 1):
            o = vida(p, x, s_ * D / 2, H - 0.029, t_krom, 0.009)
            o.rotation_euler = (0, 0, 0 if s_ < 0 else math.pi)
    for y in (-0.20, 0.20):
        for s_ in (-1, 1):
            o = vida(p, s_ * L / 2, y, H - 0.029, t_krom, 0.009)
            o.rotation_euler = (0, 0, math.radians(90 * s_))
    X, Y, B = 0.600, 0.285, 0.070
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mw.cb("bacak", (sx * X, sy * Y, 0.415), (B, B, 0.730), t_bal, 0.007, segs=2))
            p.append(mw.spin("ayak", (sx * X, sy * Y, 0), [(0.030, 0), (0.038, 0.004), (0.040, 0.016), (0.030, 0.028), (0.024, 0.032), (0.031, 0.040), (0.031, 0.054)], t_pirinc, 16, ang=50))
            for z in (0.690, 0.745):
                vida(p, sx * X, sy * Y + (-B / 2 if sy < 0 else B / 2), z, t_pirinc, 0.0085).rotation_euler = (0, 0, 0 if sy < 0 else math.pi)
                vida(p, sx * (X + B / 2), sy * Y, z, t_pirinc, 0.0085).rotation_euler = (0, 0, math.radians(90 * sx))
    for s_ in (-1, 1):
        p.append(mw.cb("kusak", (0, s_ * (Y + 0.004), 0.715), (2 * X - B, 0.036, 0.120), t_bal, 0.005))
        p.append(mw.cb("kusak", (s_ * (X + 0.004), 0, 0.715), (0.036, 2 * Y - B, 0.120), t_bal, 0.005))
        p.append(mw.cb("alt_kusak", (0, s_ * (Y + 0.002), 0.235), (2 * X - B, 0.036, 0.062), t_bal, 0.005))
        p.append(mw.cb("alt_kusak", (s_ * (X + 0.002), 0, 0.235), (0.036, 2 * Y - B, 0.062), t_bal, 0.005))
    n = 13
    for k in range(n):
        p.append(mw.cb("lata", (-X + 0.075 + (2 * X - 0.15) * k / (n - 1), 0, 0.258), (0.056, 2 * Y - 0.030, 0.018), t_bal, 0.005))
    # Katlanmış çamaşır (eski modelin en yüksek parçası)
    for k, (m, rz) in enumerate(((t_havlu, 3), (t_havlu_mavi, -4), (t_havlu_pembe, 2), (t_havlu_sari, -2))):
        katli(p, -0.38, -0.02, H + k * 0.0635, 0.35, 0.27, 0.063, m, rz, t_bez_kirmizi if k == 0 else None)
    for k, (m, rz) in enumerate(((t_havlu_mavi, 5), (t_havlu, -3))):
        katli(p, 0.12, 0.13, H + k * 0.0635, 0.35, 0.27, 0.063, m, rz)
    # Serili bir gömlek kumaşı: kenarları hafif dalgalı
    sat = []
    for i in range(9):
        v = i / 8
        sat.append([(0.42 + (u - 0.5) * 0.36 + 0.02 * (v - 0.5), -0.10 + (v - 0.5) * 0.30 + 0.012 * math.sin(u * 9), H + 0.0075 + 0.007 * abs(math.sin(u * 6 + v * 5)) + 0.004 * math.sin(v * 11 + u * 4)) for u in (j / 10 for j in range(11))])
    p.append(kabuk("ortu", sat, t_potikare, 0.007))
    return "FoldingTable", sigdir_kutu(p, "FoldingTable")


@yeni(boy=1024)
def bundle():
    # Çizgili bohça: düğümden aşağı yayılan pileler, iki yaprak kulak.
    p, m = [], [t_keten, t_bez_kirmizi]
    dizi = [(0.36, 0), (0.05, 1), (0.05, 0), (0.05, 1), (0.05, 0), (0.44, 1), (0.05, 0), (0.05, 1)]
    top = sum(a for a, _ in dizi)
    tekrar, aci, renk = 6, [], []
    for t in range(tekrar):
        x = 0.0
        for g, c in dizi:
            parca = 2 if g > 0.3 else 1
            for q in range(parca):
                aci.append(2 * math.pi * (t + (x + g * q / parca) / top) / tekrar)
                renk.append(c)
            x += g
    n = len(aci)
    prof = [(0.12, 0.000), (0.215, 0.006), (0.270, 0.036), (0.292, 0.086), (0.286, 0.136), (0.256, 0.184), (0.204, 0.222), (0.140, 0.248), (0.078, 0.264), (0.040, 0.274), (0.030, 0.290)]
    rings = []
    for i, (r, z) in enumerate(prof):
        w = max(0, (i - 3) / 7)
        r_ = []
        for a in aci:
            pil = 1 + 0.085 * w * math.cos(a * 15) + 0.05 * w * math.cos(a * 9 + 1.0) + 0.018 * math.sin(a * 3 + 0.7)
            r_.append((r * pil * math.cos(a), r * pil * 0.97 * math.sin(a), z + 0.010 * w * math.cos(a * 15) * (1 - w)))
        rings.append(r_)
    p.append(halkalar("govde", rings, m, fm=lambda i, j: renk[j], ang=80, uv_yon=True))
    # Düğüm
    p.append(topak("dugum", (0.004, 0, 0.302), (0.082, 0.074, 0.070), t_keten, 5, 12, 7, 0.06))
    for k, (r, z, e) in enumerate(((0.042, 0.290, 8), (0.040, 0.310, -14))):
        o = mw.rod("sarim", [(r * math.cos(a), r * 0.92 * math.sin(a), 0.006 * math.sin(2 * a)) for a in (2 * math.pi * q / 14 for q in range(14))], 0.0125, m[k], n=6, closed=True)
        o.location, o.rotation_euler = (0.004, 0, z), (math.radians(e), math.radians(10 - 24 * k), 0)
        p.append(o)
    # Kulaklar
    for s_, L, yuk, yon in ((-1, 0.155, 0.088, 12), (1, 0.150, 0.082, -8)):
        sat, nb = [], 9
        for i in range(nb + 1):
            t = i / nb
            gen = 0.050 * math.sin(math.pi * min(1, 0.10 + 0.90 * t ** 0.85)) ** 0.8 * (1 if t < 1 else 0.02) + 0.004
            x = s_ * (0.030 + L * t)
            z = 0.300 + yuk * math.sin(t * 1.9) - 0.018 * t
            r_ = []
            for j in range(7):
                v = -1 + j / 3
                r_.append((x, v * gen + 0.05 * t * math.sin(math.radians(yon)), z + 0.016 * v * v * (1 - t * 0.6) + 0.004 * math.sin(v * 4 + t * 6)))
            sat.append(r_)
        o = kabuk("kulak", sat, m, 0.010, fm=lambda i, j: 1 if j in (0, 1, 4) else 0, uv_yon=True)
        p.append(o)
    return "ClothBundle", sigdir_kutu(p, "ClothBundle")


# ---------------- E2.10 Çamaşır sepetleri ----------------
def stadyum(ad, w, h, L, m, n=5):
    """Uçları yuvarlak dikey delik kesicisi; L boyunca -Y/+Y yönünde."""
    r = w / 2
    q = [(r * math.cos(a), (h / 2 - r) + r * math.sin(a)) for a in (math.pi * k / n for k in range(n + 1))]
    q += [(-x, -z) for x, z in q]
    N = len(q)
    vs = [(x, -L / 2, z) for x, z in q] + [(x, L / 2, z) for x, z in q]
    fs = [tuple(range(N)), tuple(range(2 * N - 1, N - 1, -1))] + [(j, N + j, N + (j + 1) % N, (j + 1) % N) for j in range(N)]
    return mw.raw(ad, vs, fs, m, 40, fix=True)


def sepet(m):
    """Kalın plastik sepet: dikey oval delikler, yuvarlak ağız, iki uçta kulp, dört ayak."""
    p = []
    zt = 0.300
    h = [(0.360, 0.250, 0.040, 0.016), (0.386, 0.276, 0.052, 0.020), (0.396, 0.286, 0.056, 0.030), (0.480, 0.352, 0.064, zt - 0.034), (0.482, 0.354, 0.064, zt - 0.030), (0.512, 0.382, 0.076, zt - 0.028), (0.520, 0.390, 0.080, zt - 0.020), (0.520, 0.390, 0.080, zt - 0.008), (0.512, 0.382, 0.076, zt), (0.482, 0.352, 0.062, zt), (0.474, 0.344, 0.058, zt - 0.006), (0.456, 0.328, 0.052, zt - 0.040), (0.376, 0.266, 0.046, 0.040), (0.360, 0.250, 0.040, 0.034)]
    o = mw.rr("sepet", (0, 0, 0), h, m, s=4, ang=40)
    mw.apply_mods(o)
    kes = []
    for k in range(6):
        q = stadyum("k", 0.030, 0.165, 0.60, m)
        t = (k - 2.5) / 2.5
        q.location = (t * 0.150, 0, 0.152)
        q.rotation_euler = (0, math.radians(t * 5.5), 0)
        kes.append(q)
    for k in range(4):
        q = stadyum("k", 0.030, 0.165, 0.70, m)
        t = (k - 1.5) / 1.5
        q.location = (0, t * 0.084, 0.152)
        q.rotation_euler = (math.radians(-t * 4.0), 0, math.radians(90))
        kes.append(q)
    for q in kes:
        mw.hole(o, q)
    mw.soft(o, 40)
    p.append(o)
    for s_ in (-1, 1):
        x = s_ * 0.248
        yol = [(x, -0.088, zt - 0.020), (x + s_ * 0.004, -0.088, zt + 0.040), (x + s_ * 0.008, -0.074, zt + 0.074), (x + s_ * 0.009, -0.050, zt + 0.0835), (x + s_ * 0.009, 0.050, zt + 0.0835), (x + s_ * 0.008, 0.074, zt + 0.074), (x + s_ * 0.004, 0.088, zt + 0.040), (x, 0.088, zt - 0.020)]
        p.append(mw.rod("kulp", yol, 0.0150, m, n=8, sub=2, flat=(1, 0.95)))
        for y in (-0.088, 0.088):
            p.append(mw.puck("dip", (x + s_ * 0.012, y, zt + 0.004), 0.034, 0.052, 0.007, 0.010, m, 0.002, 2, "y", rot=(0, 0, 90 * s_), steps=1))
            o = vida(p, x + s_ * 0.0185, y, zt + 0.006, t_krom, 0.0075)
            o.rotation_euler = (0, 0, math.radians(90 * s_))
    for x in (-0.145, 0.145):
        for y in (-0.095, 0.095):
            p.append(mw.spin("ayak", (x, y, 0), [(0.018, 0), (0.023, 0.004), (0.025, 0.022)], m, 10))
    return p


def sarkan_havlu(p, x, w, m, serit_m, dis=0.150, ic=0.10):
    """Ön ağızdan dışarı sarkan havlu."""
    zt = 0.300
    yol = curve2([(-0.060, zt + ic * 0.35), (-0.120, zt + 0.040), (-0.176, zt + 0.018), (-0.202, zt - 0.004), (-0.2045, zt - 0.050), (-0.2000, zt - dis)], 3)
    n = len(yol)
    sat = [[(x + (u - 0.5) * w * (1 + 0.05 * math.sin(i * 0.5)) + 0.004 * i / n, y - 0.004 * math.sin(u * 14 + i * 0.4) * (1 if i > n * 0.55 else 0.4), z + 0.006 * math.sin(u * 7) * (i < n * 0.6)) for u in (j / 8 for j in range(9))] for i, (y, z) in enumerate(yol)]
    p.append(kabuk("sarkan", sat, [m, serit_m], 0.009, fm=lambda i, j: 1 if i in (n - 4, n - 6) else 0))


def dolu(p, renkler, bosluk=False):
    """Sepetin içi: deliklerden de görünen çamaşır yığını; bosluk: ortada para destesi için çukur."""
    k1, k2, k3, alt = renkler
    z = 0.150 if bosluk else 0.262
    k = 0.080 * (z - 0.060) / 0.222
    p.append(mw.rr("yigin", (0, 0, 0), [(0.350, 0.242, 0.040, 0.040), (0.360, 0.252, 0.046, 0.044), (0.362 + k, 0.252 + k * 0.78, 0.050, z - 0.02), (0.330 + k, 0.220 + k * 0.78, 0.05, z)], alt, s=3, ang=60))
    if bosluk:
        p.append(topak("kot", (-0.150, 0.060, 0.262), (0.190, 0.210, 0.130), k1, 3))
        p.append(topak("orgu", (0.080, 0.118, 0.270), (0.300, 0.130, 0.120), k2, 7))
        p.append(topak("beyaz", (0.176, -0.030, 0.260), (0.130, 0.170, 0.110), k3, 11))
    else:
        p.append(topak("kot", (-0.120, 0.050, 0.292), (0.250, 0.230, 0.150), k1, 3))
        p.append(topak("orgu", (0.095, 0.078, 0.300), (0.270, 0.190, 0.140), k2, 7))
        p.append(topak("beyaz", (0.130, -0.075, 0.285), (0.200, 0.160, 0.130), k3, 11))
        p.append(topak("on", (-0.060, -0.090, 0.262), (0.260, 0.150, 0.090), k3, 13))


@yeni(boy=1024)
def basket_butter():
    p = sepet(t_yag)
    dolu(p, (t_kot, t_orgu_pembe, t_havlu, t_potikare))
    sarkan_havlu(p, -0.020, 0.150, t_havlu, t_bez_kirmizi)
    return "LaundryBasket_Butter", sigdir_kutu(p, "LaundryBasket_Butter")


@yeni(boy=1024)
def basket_mint():
    p = sepet(t_nane)
    dolu(p, (t_havlu_sari, t_gomlek_mavi, t_havlu_pembe, t_havlu))
    sarkan_havlu(p, 0.060, 0.140, t_havlu, t_mavi)
    return "LaundryBasket_Mint", sigdir_kutu(p, "LaundryBasket_Mint")


@yeni(boy=1024)
def dev_basket():
    # İçinden para çıkan sepet: çamaşırlar kenarda, orta para destelerine (Dev_Money, 0,16 m yukarıda) boş.
    p = sepet(t_yag)
    dolu(p, (t_kot, t_orgu_pembe, t_havlu, t_potikare), True)
    sarkan_havlu(p, -0.110, 0.120, t_havlu, t_bez_kirmizi, 0.150, 0.0)
    return "Dev_Basket", sigdir_kutu(p, "Dev_Basket")


t_para = resim_mal("banknot", 0.85)
t_para_yan = T("T_ParaYan", rgb(240, 218, 206), puruz=0.9, kir=0.10)
t_para_koyu = T("T_ParaKoyu", rgb(206, 170, 164), puruz=0.9, kir=0.10)
t_kagit_bant = T("T_KagitBant", rgb(236, 206, 150), puruz=0.8, kir=0.06)


@yeni(boy=1024)
def dev_money():
    # Kağıt bantlı uydurma desteler: çiçek rozet, yazı ve portre yok.
    p = []
    rnd = random.Random(11)
    L, W, H, n = 0.158, 0.0735, 0.0365, 6
    for x, y, z, a in ((-0.12, -0.06, 0.0, 8), (0.05, -0.07, 0.0, -12), (0.13, 0.06, 0.0, 80), (-0.06, 0.07, 0.0, -4), (0.0, 0.0, 0.040, 25), (-0.11, 0.03, 0.040, 95), (0.1, -0.01, 0.040, -20)):
        R_ = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(a), 4, "Z")
        for k in range(n):
            dx, dy = rnd.uniform(-0.0024, 0.0024), rnd.uniform(-0.0014, 0.0014)
            b, t = k * H / n, (k + 1) * H / n
            q = [(-L / 2, -W / 2), (L / 2, -W / 2), (L / 2, W / 2), (-L / 2, W / 2)]
            kab = lambda u: 1 + 0.05 * (abs(u) > 0.05)
            vs = [R_ @ Vector((u + dx, v + dy, h * kab(u))) for h in (b, t) for u, v in q]
            fs = [(j, (j + 1) % 4, 4 + (j + 1) % 4, 4 + j) for j in range(4)]
            p.append(mw.raw("kat", vs, fs, t_para_yan if k % 2 else t_para_koyu, 30))
            if k == n - 1:
                p.append(mw.raw("ust", vs[4:], [(0, 1, 2, 3)], t_para, 30, uv=[(0, 0), (1, 0), (1, 1), (0, 1)]))
        o = mw.cb("bant", (0, 0, 0), (0.030, W + 0.0045, H + 0.0022), t_kagit_bant, 0.0022)
        o.data.transform(R_ @ Matrix.Translation((0, 0, H / 2 + 0.0004)))
        o.location = (0, 0, 0)
        p.append(o)
    return "Dev_Money", sigdir_kutu(p, "Dev_Money")


# ---------------- E2.11 Torbalar ve kutular ----------------
def torba(p, x, y, z0, r, h, m, bantlar, seed, don=0.0, r2=None):
    """Büzgü ipli çuval: şişkin gövde, boğulmuş ağız, fırfır, ip ve püskül. bantlar: [(z0, z1, malzeme)] 0..1 yükseklikte."""
    r2 = r2 or r * 0.88
    rnd = random.Random(seed)
    f = [rnd.uniform(0, 6.28) for _ in range(4)]
    prof = [(0.78, 0.0), (0.94, 0.025), (1.0, 0.12), (1.0, 0.20)]
    kes = sorted({q for a, b, _ in bantlar for q in (a, b)})
    prof += [(1.0 - 0.10 * max(0, (t - 0.2) / 0.3) ** 1.5, t) for t in kes]
    prof += [(0.80, 0.58), (0.62, 0.69), (0.42, 0.775), (0.27, 0.83), (0.25, 0.855), (0.36, 0.90), (0.47, 0.955), (0.49, 1.0), (0.40, 0.985), (0.22, 0.90)]
    ms, sinir = [m] + [q for _, _, q in bantlar], []
    n = 40
    rings = []
    for k, t in prof:
        w = min(1, max(0, (t - 0.45) / 0.35))
        r_ = []
        for j in range(n):
            a = 2 * math.pi * j / n
            pil = 1 + 0.085 * w * math.cos(a * 8 + f[0]) + 0.035 * math.sin(3 * a + f[1] + t * 2) * (1 - w) + 0.02 * math.sin(5 * a + f[2] - t * 3)
            zz = z0 + h * t + (0.006 * math.cos(a * 8 + f[0]) if t > 0.94 else 0) - (0.006 * math.sin(3 * a + f[3]) * (0.2 < t < 0.6))
            r_.append((x + r * k * pil * math.cos(a), y + r2 * k * pil * math.sin(a), zz))
        rings.append(r_)

    def fm(i, j):
        t = (prof[i][1] + prof[i + 1][1]) / 2
        for q, (a, b, _) in enumerate(bantlar):
            if a < t < b and i < len(prof) - 5:
                return q + 1
        return 0

    p.append(halkalar("cuval", rings, ms, fm=fm, ang=80, caps=(True, True)))
    zb = z0 + h * 0.842
    kr = r * 0.27
    p.append(mw.rod("ip", [(x + kr * 1.04 * math.cos(a), y + kr * r2 / r * 1.04 * math.sin(a), zb) for a in (2 * math.pi * q / 14 for q in range(14))], 0.0065, t_ip, n=6, closed=True))
    a0 = math.radians(don - 90)
    ox, oy = x + kr * math.cos(a0), y + kr * r2 / r * math.sin(a0)
    c, s_ = math.cos(a0), math.sin(a0)
    p.append(mw.sphere("dugum", (ox + 0.006 * c, oy + 0.006 * s_, zb), (0.024, 0.024, 0.022), t_ip, segs=10))
    for q in (-1, 1):
        ux, uy = -s_ * q, c * q
        g = 0.070 + 0.012 * q
        pts = [(ox + 0.008 * c, oy + 0.008 * s_, zb), (ox + 0.045 * c + ux * 0.018, oy + 0.045 * s_ + uy * 0.018, zb - 0.030), (ox + g * c * 1.0 + ux * 0.026, oy + g * s_ * 1.0 + uy * 0.026, zb - 0.075 - 0.012 * q)]
        p.append(mw.rod("ip_uc", pts, 0.0052, t_ip, n=6, sub=3))
        e = pts[-1]
        p.append(mw.spin("puskul", (e[0], e[1], e[2] - 0.028), [(0.0095, 0), (0.0075, 0.014), (0.0050, 0.018), (0.0085, 0.024), (0.0070, 0.031), (0, 0.034)], t_ip, 8, ang=60))


@yeni(boy=1024)
def laundry_sacks():
    p = []
    z0, h = 0.260, 0.350
    torba(p, -0.265, 0.040, z0, 0.222, h * 0.97, t_kot, [(0.30, 0.345, t_keten), (0.385, 0.43, t_keten)], 2, -14, 0.205)
    torba(p, 0.250, -0.075, z0, 0.215, h * 0.90, t_keten, [(0.30, 0.345, t_bez_kirmizi), (0.385, 0.43, t_bez_kirmizi)], 5, 12, 0.200)
    torba(p, 0.030, 0.270, z0, 0.205, h, t_havlu_sari, [(0.30, 0.345, t_yaprak), (0.385, 0.43, t_yaprak)], 8, 4, 0.196)
    return "LaundrySacks", sigdir_kutu(p, "LaundrySacks")


def koli(p, x, y, z, w, d, h, rz, etiket=None, seed=0):
    """Kapalı karton koli: kapak çizgisi, bant, boş renkli etiket."""
    c, s_ = math.cos(math.radians(rz)), math.sin(math.radians(rz))
    q = []
    q.append(mw.cb("koli", (0, 0, h / 2), (w, d, h), t_karton, 0.007, segs=2))
    q.append(mw.cb("kapak", (0, 0, h + 0.0004), (w - 0.010, 0.0030, 0.0016), t_ceviz, 0))
    q.append(mw.cb("bant_u", (0, 0, h + 0.0012), (0.058, d - 0.004, 0.0020), t_karton_bant, 0.0006))
    for s in (-1, 1):
        q.append(mw.cb("bant_y", (0, s * (d / 2 + 0.0006), h - 0.040), (0.058, 0.0022, 0.080), t_karton_bant, 0.0006))
    if etiket:
        ew, eh = w * 0.66, h * 0.60
        q.append(mw.puck("et_dis", (0, -d / 2 + 0.0004, h * 0.45), ew, eh, 0.0016, 0.018, t_kagit, 0.0004, 3, "y", steps=1))
        q.append(mw.puck("et_ic", (0, -d / 2 - 0.0008, h * 0.45), ew - 0.022, eh - 0.022, 0.0014, 0.012, etiket, 0.0004, 3, "y", steps=1))
    R_ = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rz), 4, "Z")
    for o in q:
        mw.apply_mods(o)
        o.data.transform(R_ @ Matrix.Translation(o.location))
        o.location = (0, 0, 0)
        p.append(o)


@yeni(boy=1024)
def box_stack():
    p = []
    koli(p, 0, 0, 0, 0.600, 0.450, 0.400, 0, t_mavi_et)
    koli(p, 0.045, 0.012, 0.402, 0.500, 0.400, 0.360, 8, t_kirmizi_et)
    koli(p, -0.015, 0.004, 0.764, 0.400, 0.320, 0.275, -6, t_yesil_et)
    return "BoxStack", sigdir_kutu(p, "BoxStack")


t_mavi_et = T("T_EtiketMavi", rgb(86, 134, 188), puruz=0.8, kir=0.05)
t_kirmizi_et = T("T_EtiketKirmizi", rgb(206, 84, 80), puruz=0.8, kir=0.05)
t_yesil_et = T("T_EtiketYesil", rgb(92, 158, 96), puruz=0.8, kir=0.05)
t_ayi = T("T_Ayi", rgb(206, 140, 80), "kece", rgb(176, 110, 56), puruz=1.0, kabart=1.0, kir=0.25)
t_ayi_acik = T("T_AyiAcik", rgb(240, 200, 146), "kece", rgb(226, 180, 122), puruz=1.0, kabart=0.8, kir=0.15)
t_eldiven = T("T_Eldiven", rgb(132, 88, 64), "kece", rgb(108, 68, 48), puruz=1.0, kabart=0.7, kir=0.2)
t_corap = T("T_Corap", rgb(250, 240, 218), "cizgi", rgb(232, 218, 190), puruz=0.95, olcek=110, kabart=0.3, kir=0.12)


@yeni(boy=1024)
def lost_box():
    # Kayıp eşya kutusu: şemsiye, oyuncak ayı, çorap, eldiven. Üst sınır eski modelle aynı (0,38 m).
    p = []
    W, D, H, t = 0.420, 0.320, 0.205, 0.008
    for x, y, a, b in ((0, -D / 2 + t / 2, W, t), (0, D / 2 - t / 2, W, t), (-W / 2 + t / 2, 0, t, D), (W / 2 - t / 2, 0, t, D)):
        p.append(mw.cb("duvar", (x, y, H / 2), (a, b, H), t_karton, 0.002))
    p.append(mw.cb("dip", (0, 0, 0.004), (W - 0.004, D - 0.004, 0.008), t_karton, 0))
    p.append(mw.cb("golge", (0, 0, 0.120), (W - 0.020, D - 0.020, 0.004), t_toprak, 0))
    for s_, e in ((-1, 54), (1, 47)):
        o = mw.cb("kanat", (0, 0, 0), (0.066, D - 0.006, t), t_karton, 0.002)
        o.data.transform(Matrix.Translation((s_ * W / 2, 0, H)) @ Matrix.Rotation(math.radians(s_ * e), 4, "Y") @ Matrix.Translation((s_ * 0.033, 0, 0)))
        p.append(o)
    o = mw.cb("kanat_on", (0, 0, 0), (W - 0.090, 0.075, t), t_karton, 0.002)
    o.data.transform(Matrix.Translation((0.030, -D / 2, H)) @ Matrix.Rotation(math.radians(74), 4, "X") @ Matrix.Translation((0, -0.0375, 0)))
    p.append(o)
    for x in (-W / 2 + 0.030, W / 2 - 0.030):
        p.append(mw.cb("bant", (x, -D / 2 - 0.0006, 0.024), (0.062, 0.002, 0.048), t_karton_bant, 0.0006))
    # Ayı
    bx, by = 0.055, 0.010
    p.append(mw.sphere("a_govde", (bx, by, 0.180), (0.150, 0.125, 0.160), t_ayi, segs=16))
    p.append(mw.sphere("a_karin", (bx, by - 0.030, 0.186), (0.100, 0.080, 0.110), t_ayi_acik, segs=12))
    p.append(mw.sphere("a_bas", (bx, by - 0.006, 0.292), (0.138, 0.122, 0.124), t_ayi, segs=18))
    p.append(mw.sphere("a_burun", (bx, by - 0.060, 0.276), (0.062, 0.050, 0.048), t_ayi_acik, segs=12))
    p.append(mw.sphere("a_uc", (bx, by - 0.084, 0.287), (0.021, 0.013, 0.014), t_siyah, segs=8))
    for s_ in (-1, 1):
        p.append(mw.sphere("a_goz", (bx + s_ * 0.028, by - 0.062, 0.304), (0.0125, 0.010, 0.0135), t_siyah, segs=8))
        p.append(mw.sphere("a_kulak", (bx + s_ * 0.052, by + 0.004, 0.345), (0.052, 0.032, 0.052), t_ayi, segs=12))
        p.append(mw.sphere("a_kulak_ic", (bx + s_ * 0.052, by - 0.010, 0.344), (0.031, 0.014, 0.031), t_ayi_acik, segs=10))
        p.append(mw.rod("a_kol", [(bx + s_ * 0.060, by - 0.010, 0.225), (bx + s_ * 0.092, by - 0.045, 0.205), (bx + s_ * 0.090, by - 0.085, 0.206)], [0.020, 0.023, 0.018], t_ayi, n=8, sub=2))
        p.append(mw.puck("fiyonk", (bx + s_ * 0.022, by - 0.054, 0.236), 0.036, 0.028, 0.012, 0.010, t_kirmizi_et, 0.004, 2, "y", rot=(0, s_ * 14, 0)))
    p.append(mw.sphere("f_dugum", (bx, by - 0.066, 0.236), (0.015, 0.014, 0.017), t_kirmizi_et, segs=8))
    # Şemsiye: kapalı, eğik; kıvrık ahşap sap yukarıda
    sx, sy = -0.110, 0.055
    e0 = Vector((-0.075, 0.070, 0.030))
    e1 = Vector((-0.142, 0.045, 0.262))
    ek = (e1 - e0).normalized()
    n, rings = 16, []
    u = ek.cross(Vector((0, 1, 0))).normalized()
    v = ek.cross(u)
    for i in range(7):
        q = i / 6
        r = 0.014 + 0.034 * math.sin(math.pi * min(1, 0.12 + 0.80 * q)) * (0.7 + 0.5 * q)
        rings.append([e0.lerp(e1, q) + (u * math.cos(a) + v * math.sin(a)) * r * (1 + 0.16 * math.cos(8 * a + q * 3)) for a in (2 * math.pi * j / n for j in range(n))])
    p.append(halkalar("semsiye", rings, t_kot_koyu, ang=50))
    for j in range(8):
        a = 2 * math.pi * j / 8
        q = e1 + (u * math.cos(a) + v * math.sin(a)) * 0.036
        p.append(mw.rod("tel_uc", [q - ek * 0.006, q + ek * 0.014], 0.0024, t_pirinc, n=5))
    p.append(mw.rod("bag", [e0.lerp(e1, 0.56) + (u * math.cos(a) + v * math.sin(a)) * 0.050 for a in (2 * math.pi * j / 12 for j in range(12))], 0.0055, t_kot, n=5, closed=True))
    p.append(mw.rod("sap_boy", [e1 - ek * 0.010, e1 + ek * 0.030], 0.0085, t_pirinc, n=8))
    a0 = e1 + ek * 0.028
    R_ = 0.024
    dis = Vector((-1, 0, 0)) - ek * Vector((-1, 0, 0)).dot(ek)
    dis.normalize()
    kiv = [a0, a0 + ek * 0.036] + [a0 + ek * 0.036 + dis * R_ * (1 - math.cos(a)) + ek * R_ * math.sin(a) for a in (math.pi * k / 6 for k in range(1, 7))] + [a0 + ek * 0.022 + dis * 2 * R_]
    p.append(mw.rod("sap", kiv, 0.0088, t_kizil_ahsap, n=8))
    # Çorap: önde sarkıyor
    cx = -0.140
    y = -D / 2 - 0.013
    sat = []
    boy = [(0.190, 0.036, 0), (0.160, 0.036, 0), (0.120, 0.035, 0.001), (0.090, 0.036, 0.003), (0.066, 0.043, 0.010), (0.044, 0.050, 0.020), (0.026, 0.040, 0.030), (0.018, 0.022, 0.036)]
    for z, g, k in boy:
        sat.append([(cx + k * 1.0 + g * math.cos(a), y + 0.0135 * math.sin(a), z + (0.012 * math.cos(a) if z < 0.1 else 0)) for a in (2 * math.pi * j / 12 for j in range(12))])
    ust = [[(cx + 0.036 * math.cos(a), -D / 2 + 0.004 + 0.018 * math.sin(a), 0.213) for a in (2 * math.pi * j / 12 for j in range(12))]]
    p.append(halkalar("corap", ust + sat, [t_corap, t_kirmizi_et], fm=lambda i, j: 1 if i in (1, 6, 7) else 0, ang=80))
    # Eldiven: sağ önde
    gx = 0.150
    p.append(mw.rr("eldiven", (gx, -D / 2 - 0.012, 0), [(0.050, 0.018, 0.009, 0.108), (0.066, 0.022, 0.011, 0.122), (0.068, 0.022, 0.011, 0.165), (0.056, 0.022, 0.011, 0.190), (0.058, 0.026, 0.012, 0.212, 0, 0.012)], t_eldiven, s=3, ang=80))
    for k, (dx, L) in enumerate(((-0.025, 0.050), (-0.0085, 0.062), (0.0085, 0.060), (0.025, 0.046))):
        p.append(mw.rod("parmak", [(gx + dx, -D / 2 - 0.012, 0.120), (gx + dx * 1.12, -D / 2 - 0.013, 0.120 - L)], [0.0095, 0.0080], t_eldiven, n=8))
    p.append(mw.rod("bas_parmak", [(gx - 0.028, -D / 2 - 0.012, 0.160), (gx - 0.046, -D / 2 - 0.014, 0.142), (gx - 0.052, -D / 2 - 0.014, 0.118)], [0.011, 0.010, 0.008], t_eldiven, n=8, sub=2))
    for dx in (-0.017, 0.0, 0.017):
        dikis(p, [(gx + dx, -D / 2 - 0.0235, 0.182), (gx + dx, -D / 2 - 0.0235, 0.130)], (0, -1, 0), t_keten, 0.006, 0.005, 0.0016, 0.0008)
    return "LostBox", sigdir_kutu(p, "LostBox")


# ---------------- E2.12 Tel çamaşır arabası ----------------
@yeni(boy=1024)
def wire_cart():
    p = []
    X, Y = 0.288, 0.200
    zt, zb, za = 0.800, 0.450, 0.215
    kr = t_celik

    def halka(x, y, z, r, k=0.045, m=kr, n=8):
        yol = [(a, b, z) for a, b, _, _ in mw.rrect(2 * x, 2 * y, k, 3)]
        p.append(mw.rod("halka", yol, r, m, n=n, closed=True))

    # Şase: alt çerçeve, tekerlek yatakları, iki uç dikme ve üst boru
    halka(X, Y, za, 0.0135, 0.030)
    for y in (-Y,  Y):
        pass
    ux = 0.310
    boru = [(-ux, 0, za), (-ux, 0, 1.262), (-ux + 0.010, 0, 1.298), (-ux + 0.046, 0, 1.318), (ux - 0.046, 0, 1.318), (ux - 0.010, 0, 1.298), (ux, 0, 1.262), (ux, 0, za)]
    p.append(mw.rod("dikme", boru, 0.0155, t_krom, n=10))
    for s_ in (-1, 1):
        p.append(mw.rod("alt_kol", [(s_ * X, 0, za), (s_ * ux, 0, za)], 0.0155, kr, n=8))
        for z in (za + 0.012, zt - 0.035, 1.235):
            p.append(mw.spin("bilezik", (s_ * ux, 0, z), [(0.0165, 0), (0.0205, 0.003), (0.0205, 0.030), (0.0165, 0.033)], t_krom, 12, ang=45))
            vida(p, s_ * ux, -0.0200, z + 0.016, t_pirinc, 0.006)
        p.append(mw.spin("dirsek", (s_ * (ux - 0.052), 0, 1.318), [(0.0165, 0), (0.0195, 0.003), (0.0195, 0.024), (0.0165, 0.027)], t_krom, 12, "z", rot=(0, 90, 0), ang=45))
    # Tel sepet: kalın ağız, daralan teller
    oran = 0.84
    halka(X, Y, zt, 0.0125, 0.055, t_krom)
    kat = 5
    for k in range(kat):
        t = (k + 1) / kat
        g = 1 - (1 - oran) * t
        halka(X * g, Y * g, zt - (zt - zb) * t, 0.0048 if k < kat - 1 else 0.0065, 0.050, kr, 5)
    def tel(q):
        p.append(mw.rod("tel", q, 0.0040, kr, n=5))
    nx, ny = 10, 6
    for i in range(nx):
        t = -1 + 2 * (i + 0.5) / nx
        x0, x1 = t * (X - 0.02), t * (X - 0.02) * oran
        tel([(x0, -Y, zt), (x1, -Y * oran, zb), (x1, Y * oran, zb), (x0, Y, zt)])
    for i in range(ny):
        t = -1 + 2 * (i + 0.5) / ny
        y0, y1 = t * (Y - 0.02), t * (Y - 0.02) * oran
        tel([(-X, y0, zt), (-X * oran, y1, zb), (X * oran, y1, zb), (X, y0, zt)])
    # Sepeti taşıyan dört eğik ayak
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mw.rod("ayak", [(sx * X * 0.98, sy * Y * 0.98, za), (sx * X * 0.985, sy * Y * 0.985, zt - 0.01)], 0.0105, kr, n=8))
            # Tekerlek
            x, y = sx * (X + 0.004), sy * (Y + 0.004)
            p.append(mw.spin("mil", (x, y, 0.128), [(0.021, 0), (0.021, 0.018), (0.013, 0.024), (0.013, 0.078)], t_krom, 12, ang=45))
            p.append(mw.spin("somun", (x, y, 0.158), [(0.0165, 0), (0.0165, 0.012), (0.012, 0.015)], t_pirinc, 6, ang=25))
            a = 12 * sx * sy
            for q in (-1, 1):
                p.append(mw.puck("catal", (x + q * 0.019 * math.sin(math.radians(a)), y + q * 0.019 * math.cos(math.radians(a)), 0.100), 0.036, 0.082, 0.004, 0.015, t_krom, 0.001, 3, "y", rot=(0, 0, -a), steps=1))
            p.append(mw.spin("teker", (x, y, 0.0545), [(0.018, -0.0135), (0.042, -0.0135), (0.050, -0.010), (0.0545, -0.004), (0.0545, 0.004), (0.050, 0.010), (0.042, 0.0135), (0.018, 0.0135)], t_lastik, 20, "y", rot=(0, 0, -a), ang=45))
            p.append(mw.spin("gobek", (x, y, 0.0545), [(0, -0.0165), (0.020, -0.0165), (0.026, -0.0125), (0.026, 0.0125), (0.020, 0.0165), (0, 0.0165)], t_celik, 14, "y", rot=(0, 0, -a), ang=45))
            p.append(mw.spin("aks", (x, y, 0.0545), [(0, -0.026), (0.008, -0.026), (0.008, 0.026), (0, 0.026)], t_krom, 8, "y", rot=(0, 0, -a), ang=45))
    # Pirinç kancalar
    for k in range(4):
        x = -0.165 + 0.110 * k
        p.append(mw.spin("k_halka", (x - 0.007, 0, 1.318), [(0.0165, 0), (0.0190, 0.002), (0.0190, 0.012), (0.0165, 0.014)], t_pirinc, 12, "z", rot=(0, 90, 0), ang=45))
        p.append(mw.rod("kanca", [(x, 0, 1.302), (x, 0, 1.258), (x, -0.004, 1.236), (x, -0.020, 1.222), (x, -0.036, 1.234), (x, -0.038, 1.250)], [0.0045, 0.0050, 0.0055, 0.0060, 0.0055, 0.0045], t_pirinc, n=7, sub=2))
        p.append(mw.sphere("k_uc", (x, -0.038, 1.252), (0.014, 0.014, 0.014), t_pirinc, segs=8))
    return "WireCart", sigdir_kutu(p, "WireCart")


# ---------------- E2.13 Deterjan otomatı ve raf ----------------
@yeni(boy=1024)
def dispenser():
    # Arka yüz y=0 (duvar).
    p = [mw.puck("levha", (0.0, 0, 0.030), 0.300, 0.440, 0.012, 0.030, t_krem, 0.004, 4, "y")]
    for x in (-0.130, 0.130):
        for z in (-0.165, 0.225):
            vida(p, x, -0.011, z, t_pirinc, 0.009)
    p.append(mw.rr("govde", (0, 0, 0.045), [(0.236, 0.340, 0.050, 0.006), (0.240, 0.344, 0.052, 0.060), (0.232, 0.336, 0.052, 0.080), (0.214, 0.318, 0.046, 0.092), (0.186, 0.290, 0.036, 0.097)], t_krem, s=5, axis="y", ang=60))
    p.append(mw.puck("yuz", (0, -0.0955, 0.036), 0.164, 0.248, 0.006, 0.022, t_mercan, 0.002, 4, "y"))
    for x in (-0.066, 0.066):
        for z in (-0.072, 0.144):
            vida(p, x, -0.1008, z, t_krom, 0.0085)
    p.append(mw.puck("para", (0, -0.1005, 0.098), 0.052, 0.084, 0.006, 0.006, t_celik, 0.0015, 2, "y"))
    p.append(mw.cb("yarik", (0, -0.1065, 0.098), (0.0075, 0.003, 0.050), t_siyah, 0.001))
    for x in (-0.018, 0.018):
        for z in (0.064, 0.132):
            vida(p, x, -0.1062, z, t_krom, 0.0042)
    # Kol
    p.append(mw.spin("k_yatak", (0, -0.1005, 0.004), [(0.040, 0), (0.040, 0.004), (0.034, 0.008), (0.029, 0.013), (0.019, 0.019), (0, 0.0215)], t_krom, 20, "y", ang=50))
    p.append(mw.rod("kol", [(0.0, -0.118, 0.004), (0.010, -0.1205, -0.026), (0.022, -0.1175, -0.062)], [0.0095, 0.0080, 0.0070], t_krom, n=8, sub=2))
    p.append(mw.sphere("k_top", (0.024, -0.1165, -0.070), (0.027, 0.0265, 0.027), t_krom, segs=14))
    # Üst topuz
    p.append(mw.spin("topuz", (0, -0.052, 0.214), [(0.026, 0), (0.026, 0.005), (0.013, 0.010), (0.012, 0.014), (0.0195, 0.021), (0.0195, 0.027), (0.012, 0.034), (0, 0.036)], t_pirinc, 16, ang=45))
    # Boşaltma ağzı ve kap
    p.append(mw.rr("bogaz", (0, -0.034, -0.215), [(0.150, 0.060, 0.016, 0), (0.156, 0.062, 0.018, 0.110)], t_krem, s=3, ang=60))
    p.append(mw.rr("kap", (0, -0.070, -0.250), [(0.130, 0.080, 0.028, 0), (0.150, 0.094, 0.034, 0.006), (0.172, 0.112, 0.036, 0.062), (0.160, 0.100, 0.031, 0.062), (0.138, 0.082, 0.026, 0.016), (0.120, 0.070, 0.022, 0.014)], t_krem, s=4, ang=50))
    p.append(mw.rod("k_agiz", [(a, b - 0.070, -0.187) for a, b, _, _ in mw.rrect(0.168, 0.108, 0.036, 4)], 0.0058, t_krom, n=6, closed=True))
    return "SoapDispenser", sigdir_kutu(p, "SoapDispenser")


def etiket_bez(p, x, y, z, w, h, r=0.012):
    """Boş bez etiket: dikişli."""
    p.append(mw.puck("etiket", (x, y, z), w, h, 0.0022, r, t_keten, 0.0008, 3, "y", steps=1))
    dikis(p, dikdortgen(x, z, w - 0.010, h - 0.010, y - 0.0022, r * 0.7), (0, -1, 0), t_bal, 0.0055, 0.0040, 0.0013, 0.0004)


def bidon(p, x, y, z, w, d, h, m, kapak_m):
    """Kulplu deterjan bidonu: kulp sağda, ağız solda."""
    ox = -w * 0.14
    k = h * 0.80
    p.append(mw.rr("bidon", (x, y, z), [(w - 0.014, d - 0.014, 0.022, 0), (w - 0.002, d - 0.002, 0.030, 0.006), (w, d, 0.032, 0.020), (w, d, 0.032, k * 0.56), (w * 0.86, d * 0.95, 0.032, k * 0.70, -w * 0.06, 0), (w * 0.60, d * 0.82, 0.028, k * 0.86, ox, 0), (0.046, 0.046, 0.0225, k * 0.97, ox, 0), (0.042, 0.042, 0.0205, k, ox, 0)], m, s=4, ang=60))
    p.append(mw.rod("b_kulp", [(x + ox + 0.012, y, z + k * 0.93), (x + w * 0.24, y, z + k * 0.92), (x + w * 0.44, y, z + k * 0.80), (x + w * 0.45, y, z + k * 0.60), (x + w * 0.38, y, z + k * 0.50)], [0.012, 0.0125, 0.013, 0.013, 0.014], m, n=8, sub=2, flat=(1.0, 1.15)))
    n = 14
    p.append(mw.spin("b_bilezik", (x + ox, y, z + k), [(0.0235, 0), (0.0245, 0.002), (0.0245, 0.008), (0.021, 0.010)], kapak_m, 14))
    vs = []
    hh = h - k
    for q, r in ((0.008, 0.0225), (hh - 0.004, 0.0215), (hh, 0.0185)):
        vs += [(r * (1 - 0.05 * (j % 2)) * math.cos(math.pi * j / n), r * (1 - 0.05 * (j % 2)) * math.sin(math.pi * j / n), q) for j in range(2 * n)]
    N = 2 * n
    fs = [(a * N + j, a * N + (j + 1) % N, (a + 1) * N + (j + 1) % N, (a + 1) * N + j) for a in range(2) for j in range(N)] + [tuple(range(2 * N, 3 * N))]
    p.append(mw.raw("b_kapak", vs, fs, kapak_m, 30, (x + ox, y, z + k), fix=True))
    etiket_bez(p, x - w * 0.03, y - d / 2 + 0.0004, z + k * 0.32, w * 0.62, k * 0.46)


def toz_kutu(p, x, y, z, w, d, h, m):
    p.append(mw.cb("toz", (x, y, z + h / 2), (w, d, h), m, 0.004))
    p.append(mw.slab("dil", [(-w / 2 + 0.004, 0), (-w * 0.22, -h * 0.14), (w * 0.22, -h * 0.14), (w / 2 - 0.004, 0)], 0.0018, m, 0.0006, "y", (x, y - d / 2 + 0.0004, z + h - 0.002)))
    etiket_bez(p, x, y - d / 2 + 0.0004, z + h * 0.42, w * 0.68, h * 0.50, 0.006)


t_seker_yesil = T("T_SekerYesil", rgb(150, 206, 122), puruz=0.30, kir=0.05)


@yeni(boy=1024)
def shelf_bottles():
    # İki raf (z=0 ve 0,40); arka yüz y=0.
    p = []
    D = 0.280
    for z in (0.0, 0.400):
        p.append(mw.rr("raf", (0, -D / 2, z - 0.018), [(1.590, D - 0.010, 0.020, 0), (1.600, D, 0.026, 0.006), (1.600, D, 0.026, 0.028), (1.588, D - 0.012, 0.020, 0.036)], t_kizil_ahsap, s=3, ang=60))
        for x in (-0.600, 0.600):
            p.append(mw.puck("k_levha", (x, 0, z - 0.084), 0.036, 0.130, 0.008, 0.008, t_pirinc, 0.002, 2, "y"))
            p.append(mw.cb("k_ust", (x, -0.100, z - 0.024), (0.030, 0.190, 0.010), t_pirinc, 0.003))
            p.append(serit("k_kavis", [(-0.006, z - 0.128), (-0.030, z - 0.122), (-0.074, z - 0.100), (-0.112, z - 0.064), (-0.132, z - 0.030)], 0.016, 0.012, t_pirinc, x))
            p.append(mw.spin("k_uc", (x, -0.192, z - 0.030), [(0, -0.017), (0.010, -0.017), (0.010, 0.017), (0, 0.017)], t_pirinc, 12, "z", rot=(0, 90, 0)))
            for q in (-0.128, -0.050):
                vida(p, x, -0.0075, z + q, t_pirinc, 0.0075)
    z = 0.018
    y = -0.150
    bidon(p, -0.660, y, z, 0.150, 0.100, 0.270, t_krem, t_mercan)
    bidon(p, -0.495, y, z, 0.140, 0.096, 0.245, t_gok, t_krem)
    bidon(p, -0.340, y, z, 0.132, 0.092, 0.230, t_pembe, t_mavi_et)
    # Boğumlu küçük şişe
    p.append(mw.spin("sise", (-0.215, y, z), [(0.036, 0), (0.044, 0.004), (0.046, 0.016), (0.046, 0.078), (0.040, 0.090), (0.043, 0.102), (0.036, 0.114), (0.038, 0.126), (0.028, 0.142), (0.017, 0.150), (0.017, 0.158)], t_seker_yesil, 20, ang=60))
    p.append(mw.spin("s_kapak", (-0.215, y, z + 0.158), [(0.021, 0), (0.021, 0.014), (0.015, 0.018), (0.013, 0.036), (0, 0.037)], t_yag, 14, ang=40))
    etiket_bez(p, -0.215, y - 0.0452, z + 0.046, 0.050, 0.056)
    toz_kutu(p, -0.085, y, z, 0.128, 0.092, 0.168, t_yag)
    toz_kutu(p, 0.060, y, z, 0.128, 0.092, 0.160, t_gok)
    bidon(p, 0.250, y, z, 0.150, 0.100, 0.262, t_nane, t_krem)
    for k, m in enumerate((t_havlu, t_havlu_mavi, t_havlu_pembe)):
        katli(p, 0.570, -0.145, z + k * 0.058, 0.300, 0.220, 0.058, m, 2 - 2 * k)
    # Üst raf
    z = 0.418
    for k, m in enumerate((t_havlu_sari, t_havlu, t_havlu_mavi)):
        katli(p, -0.520, -0.145, z + k * 0.0605, 0.330, 0.230, 0.060, m, 3 - 2 * k)
    toz_kutu(p, -0.240, y, z, 0.120, 0.090, 0.150, t_pembe)
    toz_kutu(p, -0.105, y, z, 0.120, 0.090, 0.140, t_nane)
    for x, m in ((0.045, t_gok), (0.150, t_mercan)):
        p.append(mw.spin("teneke", (x, y, z), [(0.040, 0), (0.044, 0.002), (0.0425, 0.006), (0.0425, 0.106), (0.044, 0.110), (0.040, 0.112), (0.037, 0.108), (0, 0.108)], m, 18, ang=45))
        etiket_bez(p, x, y - 0.0420, z + 0.054, 0.046, 0.052)
    for k, m in enumerate((t_havlu_pembe, t_havlu_sari)):
        katli(p, 0.500, -0.145, z + k * 0.0605, 0.330, 0.230, 0.060, m, -2 + 3 * k)
    return "ShelfBottles", sigdir_kutu(p, "ShelfBottles")


# ---------------- E2.14 Çöp kovası, uyarı levhası, damla kovası, paspas ----------------
@yeni(boy=512)
def trash_bin():
    p = [mw.spin("taban", (0, 0, 0), [(0.138, 0), (0.1445, 0.004), (0.1445, 0.022), (0.137, 0.027)], t_lastik, 28)]
    p.append(mw.spin("govde", (0, 0, 0), [(0.134, 0.026), (0.1355, 0.034), (0.1355, 0.325), (0.139, 0.329), (0.139, 0.340), (0.1355, 0.344), (0.134, 0.350)], t_nane, 32, ang=40))
    p.append(mw.spin("fitil", (0, 0, 0), [(0.132, 0.346), (0.132, 0.356)], t_siyah, 28))
    p.append(mw.spin("kapak", (0, 0, 0), [(0.136, 0.352), (0.1425, 0.354), (0.1440, 0.360), (0.1440, 0.370), (0.139, 0.374), (0.136, 0.384), (0.126, 0.402), (0.108, 0.416), (0.080, 0.426), (0.045, 0.4315), (0, 0.4325)], t_nane, 32, ang=40))
    p.append(mw.spin("topuz", (0, 0, 0.430), [(0.019, 0), (0.019, 0.004), (0.010, 0.008), (0.010, 0.011), (0.0185, 0.0155), (0.0185, 0.020), (0.012, 0.0245), (0, 0.025)], t_pirinc, 16, ang=45))
    # Pedal
    p.append(mw.puck("p_yuva", (0, -0.1310, 0.052), 0.082, 0.056, 0.008, 0.010, t_celik, 0.002, 3, "y"))
    p.append(mw.cb("p_delik", (0, -0.1395, 0.052), (0.056, 0.002, 0.030), t_siyah, 0))
    o = mw.rr("pedal", (0, 0, 0), [(0.062, 0.052, 0.010, 0), (0.070, 0.060, 0.013, 0.003), (0.070, 0.060, 0.013, 0.009), (0.064, 0.054, 0.010, 0.012)], t_celik, s=3)
    o.location, o.rotation_euler = (0, -0.1440, 0.034), (math.radians(10), 0, 0)
    p.append(o)
    for k in range(5):
        q = mw.cb("tirtik", (0, 0, 0), (0.052, 0.0045, 0.003), t_celik, 0.001)
        q.location, q.rotation_euler = (0, -0.126 - 0.0092 * k, 0.0490 - 0.0016 * k), (math.radians(10), 0, 0)
        p.append(q)
    # Menteşe arkada
    p.append(mw.cb("m1", (0, 0.140, 0.312), (0.046, 0.009, 0.058), t_celik, 0.003))
    p.append(mw.cb("m2", (0, 0.1425, 0.372), (0.046, 0.006, 0.036), t_celik, 0.002))
    p.append(mw.spin("mil", (-0.027, 0.1445, 0.345), [(0, 0), (0.0065, 0), (0.0065, 0.054), (0, 0.054)], t_krom, 10, "z", rot=(0, 90, 0)))
    for x in (-0.013, 0.013):
        o = vida(p, x, 0.1445, 0.302, t_krom, 0.005)
        o.rotation_euler = (0, 0, math.pi)
    return "TrashBin", sigdir_kutu(p, "TrashBin")


t_kaygan = resim_mal("kaygan", 0.35)
t_levha = T("T_Levha", rgb(250, 196, 44), puruz=0.35, kir=0.08)


@yeni(boy=1024)
def wet_floor_sign():
    p = []
    e = 12.0
    for s_ in (-1, 1):
        q = []
        dis = [(-0.150, 0.030), (-0.135, 0.030), (-0.118, 0.052), (0.118, 0.052), (0.135, 0.030), (0.150, 0.030), (0.122, 0.565), (0.106, 0.590), (0.075, 0.598), (-0.075, 0.598), (-0.106, 0.590), (-0.122, 0.565)]
        o = mw.slab("yaprak", dis, 0.016, t_levha, 0.004, "y", ang=40)
        mw.hole(o, mw.rr("sap", (0, 0.03, 0.553), [(0.096, 0.030, 0.0145, 0.0), (0.096, 0.030, 0.0145, 0.08)], t_levha, s=4, axis="y"))
        q.append(o)
        q.append(mw.sweep("cerceve", mw.rrect(0.192, 0.420, 0.024, 3), [(0, -0.001), (0, 0.002), (-0.004, 0.004), (-0.008, 0.002), (-0.008, -0.001)], t_levha, plane="xz", loc=(0, -0.016, 0.300)))
        q.append(mw.raw("resim", [(-0.088, -0.0168, 0.098), (0.088, -0.0168, 0.098), (0.088, -0.0168, 0.502), (-0.088, -0.0168, 0.502)], [(0, 1, 2, 3)], t_kaygan, 30, uv=[(0.06, 0.06), (0.94, 0.06), (0.94, 0.94), (0.06, 0.94)]))
        for x in (-0.140, 0.140):
            q.append(mw.rr("pabuc", (x, -0.007, 0.0), [(0.034, 0.030, 0.007, 0.006), (0.038, 0.034, 0.008, 0.010), (0.036, 0.030, 0.008, 0.034), (0.028, 0.022, 0.006, 0.040)], t_lastik, s=2))
        yon = 0 if s_ < 0 else 180
        R_ = Matrix.Rotation(math.radians(yon), 4, "Z") @ Matrix.Translation((0, -0.012, 0.595)) @ Matrix.Rotation(math.radians(-e), 4, "X") @ Matrix.Translation((0, 0.012, -0.595))
        for o in q:
            mw.apply_mods(o)
            o.data.transform(R_ @ Matrix.Translation(o.location))
            o.location = (0, 0, 0)
            p.append(o)
    for x in (-0.117, 0.117):
        p.append(mw.spin("mafsal", (x - 0.008, 0, 0.560), [(0, 0), (0.017, 0), (0.017, 0.016), (0, 0.016)], t_celik, 14, "z", rot=(0, 90, 0)))
        p.append(mw.rod("kol", [(x * 0.98, -0.066, 0.300), (x * 0.98, 0.066, 0.300)], 0.0045, t_celik, n=6))
    return "WetFloorSign", sigdir_kutu(p, "WetFloorSign")


t_su_birikinti = T("T_SuBirikinti", rgb(150, 178, 194), puruz=0.08, kir=0.0, oynak=0.10)
t_kova_su = T("T_KovaSu", rgb(126, 160, 180), puruz=0.06, kir=0.0, oynak=0.14)


@yeni(boy=1024)
def leak_bucket():
    # Damlayan tavanın altındaki çinko kova: bantlı gövde, tel kulp, ahşap tutamak, halka halka su, birikinti.
    r = lambda z: 0.112 + (z - 0.02) * 0.155
    prof = [(0, 0.012), (0.100, 0.012), (0.104, 0.004), (0.110, 0.004), (0.113, 0.012), (0.1125, 0.026)]
    for z in (0.052, 0.200):
        prof += [(r(z) - 0.001, z - 0.010), (r(z) + 0.0035, z - 0.005), (r(z) + 0.0035, z + 0.005), (r(z) - 0.001, z + 0.010)]
    prof += [(0.1505, 0.264), (0.1575, 0.266), (0.1615, 0.273), (0.1590, 0.281), (0.1510, 0.283), (0.1465, 0.276), (0.1420, 0.240)]
    p = [mw.spin("kova", (0, 0, 0), prof, t_cinko, 32, ang=50)]
    dal = [(0.1435, 0.250)]
    for k in range(9):
        a = 0.128 - 0.0155 * k
        dal += [(a, 0.250 + (0.0022 if k % 2 else -0.0010))]
    p.append(mw.spin("su", (0, 0, 0), dal + [(0, 0.2500)], t_kova_su, 28, ang=80))
    # Sıçrama tacı
    p.append(mw.spin("tac", (0, 0, 0.250), [(0.016, 0), (0.012, 0.004), (0.013, 0.012), (0.009, 0.006), (0, 0.003)], t_su_birikinti, 12, ang=80))
    for k in range(5):
        a = 2 * math.pi * k / 5 + 0.4
        p.append(mw.sphere("damla", (0.018 * math.cos(a), 0.018 * math.sin(a), 0.266 + 0.004 * (k % 2)), (0.007, 0.007, 0.008), t_su_birikinti, segs=8))
    p.append(mw.sphere("damla", (0, 0, 0.290), (0.009, 0.009, 0.012), t_su_birikinti, segs=8))
    p.append(mw.sphere("damla", (0, 0, 0.3165), (0.0105, 0.0105, 0.015), t_su_birikinti, segs=8))
    for s_ in (-1, 1):
        p.append(mw.puck("kulak", (s_ * 0.149, 0, 0.236), 0.052, 0.056, 0.007, 0.018, t_cinko, 0.002, 3, "y", (0, 0, 90 * s_), steps=1))
        p.append(mw.spin("percin", (s_ * 0.1565, 0, 0.244), [(0.013, 0), (0.012, 0.003), (0.006, 0.006), (0, 0.0065)], t_krom, 12, "y", (0, 0, 90 * s_)))
    yay_ = [(0.163 * math.cos(t), -0.178 * math.sin(t), 0.244 - 0.030 * math.sin(t)) for t in (math.pi * k / 16 for k in range(17))]
    p.append(mw.rod("sap", yay_, 0.0042, t_krom, n=6))
    p.append(mw.rod("tutamak", [yay_[6], yay_[7], yay_[8], yay_[9], yay_[10]], [0.0105, 0.0135, 0.0140, 0.0135, 0.0105], t_kizil_ahsap, n=10))

    def su(cx, cy, r_, sd, n=56):
        return [(cx + r_ * (1 + 0.16 * math.sin(2 * a + sd) + 0.09 * math.sin(3 * a + 2 * sd) + 0.05 * math.sin(5 * a)) * math.cos(a), cy + r_ * (1 + 0.16 * math.sin(2 * a + sd) + 0.09 * math.sin(3 * a + 2 * sd) + 0.05 * math.sin(5 * a)) * math.sin(a)) for a in (2 * math.pi * k / n for k in range(n))]

    pts = su(0.09, -0.07, 0.27, 0.6)
    x0, x1, y0, y1 = min(a for a, _ in pts), max(a for a, _ in pts), min(b for _, b in pts), max(b for _, b in pts)
    pts = [(-0.20 + 0.62 * (a - x0) / (x1 - x0), -0.38 + 0.60 * (b - y0) / (y1 - y0)) for a, b in pts]
    p.append(mw.slab("birikinti", pts, 0.0040, t_su_birikinti, 0.0045, loc=(0, 0, -0.0005), bottom=False, ang=80))
    for cx, cy, r_, sd in ((-0.275, -0.180, 0.050, 1.5), (-0.225, 0.090, 0.024, 0.3), (0.300, 0.175, 0.018, 2.0), (-0.190, -0.300, 0.017, 1.0)):
        q = su(cx, cy, r_, sd, 16)
        if r_ > 0.04:
            d = -0.33 - min(a for a, _ in q)
            q = [(a + d, b) for a, b in q]
        p.append(mw.slab("damlacik", q, 0.0036, t_su_birikinti, 0.0035, loc=(0, 0, -0.0005), bottom=False, ang=80))
    return "LeakBucket", sigdir_kutu(p, "LeakBucket")


t_koko = T("T_Koko", rgb(190, 122, 58), "kece", rgb(140, 82, 34), puruz=1.0, kabart=1.0, kir=0.15)
t_koko_acik = T("T_KokoAcik", rgb(244, 214, 158), "kece", rgb(226, 188, 126), puruz=1.0, kabart=1.0, kir=0.10)


@yeni(boy=1024)
def doormat():
    # Hindistan cevizi lifi paspas: ördek ve dikişli kenar.
    p = []
    rnd = random.Random(2)
    cev = [(a + rnd.uniform(-0.002, 0.002), b + rnd.uniform(-0.002, 0.002)) for a, b, _, _ in mw.rrect(1.196, 0.696, 0.050, 6)]
    p.append(mw.slab("paspas", cev, 0.0105, t_koko, 0.0035))
    ordek = [(-0.195, 0.062), (-0.172, -0.015), (-0.132, -0.082), (-0.070, -0.122), (0.010, -0.132), (0.080, -0.116), (0.124, -0.072), (0.134, -0.018), (0.116, 0.028), (0.112, 0.052), (0.138, 0.066), (0.188, 0.078), (0.182, 0.098), (0.140, 0.110), (0.126, 0.146), (0.092, 0.172), (0.050, 0.172), (0.014, 0.146), (0.004, 0.106), (0.016, 0.066), (0.006, 0.036), (-0.036, 0.022), (-0.092, 0.026), (-0.145, 0.052)]
    q = [(v.x * 1.15, v.y * 1.15 - 0.022) for v in mw.curve([(a, b, 0) for a, b in ordek], 2, True)]
    p.append(mw.slab("ordek", q, 0.0016, t_koko_acik, 0.0006, loc=(0, 0, 0.0102), bottom=False))
    p.append(mw.disc("goz", (0.094, 0.130, 0.0121), 0.0105, t_koko, 12))
    kat = [(-0.100, -0.030), (-0.050, -0.062), (0.010, -0.066), (0.052, -0.040)]
    dikis(p, [(a, b, 0.0119) for a, b in kat], (0, 0, 1), t_koko, 0.030, 0.010, 0.007, 0.0002)
    yol = [(a, b, 0.0105) for a, b, _, _ in mw.rrect(1.110, 0.610, 0.030, 4)]
    dikis(p, yol + yol[:1], (0, 0, 1), t_koko_acik, 0.034, 0.020, 0.010, 0.0012)
    return "Doormat", sigdir_kutu(p, "Doormat")


# ---------------- E2.15 Duvar panoları ve tabelalar ----------------
def resim_yuz(p, m, w, h, y, x=0.0, z=0.0, uv=(0, 0, 1, 1), kivrim=None, nx=1, nz=1):
    """Ön yüze (−Y) resimli düzlem. kivrim(u, v) -> öne çıkma."""
    vs, fs, us = [], [], []
    for i in range(nz + 1):
        for j in range(nx + 1):
            u, v = j / nx, i / nz
            vs.append((x + (u - 0.5) * w, y - (kivrim(u, v) if kivrim else 0), z + (v - 0.5) * h))
    k = lambda i, j: (uv[0] + (uv[2] - uv[0]) * j / nx, uv[1] + (uv[3] - uv[1]) * i / nz)
    for i in range(nz):
        for j in range(nx):
            a = i * (nx + 1) + j
            fs.append((a, a + 1, a + nx + 2, a + nx + 1))
            us += [k(i, j), k(i, j + 1), k(i + 1, j + 1), k(i + 1, j)]
    o = mw.raw("resim", vs, fs, m, 60, uv=us)
    p.append(o)
    return o


t_fiyat = resim_mal("fiyat", 0.6)
t_afis = resim_mal("afis", 0.75)
t_tabela = resim_mal("tabela", 0.45)
t_yesil_cerceve = T("T_YesilCerceve", rgb(92, 140, 96), "ahsap", rgb(74, 118, 80), puruz=0.45, kenar=0.12, kir=0.12)
t_mantar = T("T_Mantar", rgb(222, 162, 98), "tas", rgb(178, 112, 58), puruz=0.98, olcek=26, kabart=0.8, kir=0.12)


@yeni(boy=1024)
def price_board():
    # Köken duvarda; 0,50 x 0,60 x 0,018 m.
    W, H = 0.50, 0.60
    yol = mw.rrect(W, H, 0.022, 4)
    p = [mw.sweep("cerceve", yol, [(0, 0), (0, 0.0125), (-0.004, 0.0160), (-0.012, 0.0172), (-0.030, 0.0172), (-0.036, 0.0150), (-0.038, 0.0085), (-0.038, 0)], t_yesil_cerceve, plane="xz", ang=45)]
    resim_yuz(p, t_fiyat, W - 0.070, H - 0.070, -0.0085)
    p.append(mw.cb("arka", (0, -0.003, 0), (W - 0.05, 0.006, H - 0.05), t_yesil_cerceve, 0))
    for x in (-1, 1):
        for z in (-1, 1):
            p.append(mw.spin("vida", (x * (W / 2 - 0.020), -0.0166, z * (H / 2 - 0.020)), [(0.0085, 0), (0.0080, 0.0008), (0, 0.0014)], t_pirinc, 12, "y"))
    return "PriceBoard", sigdir_kutu(p, "PriceBoard")


@yeni(boy=1024)
def corkboard():
    W, H = 0.76, 0.56
    p = [mw.sweep("cerceve", mw.rrect(W, H, 0.020, 4), [(0, 0), (0, 0.022), (-0.005, 0.028), (-0.014, 0.030), (-0.032, 0.029), (-0.040, 0.024), (-0.043, 0.014), (-0.043, 0)], t_kizil_ahsap, plane="xz", ang=45)]
    p.append(mw.puck("mantar", (0, 0, 0), W - 0.070, H - 0.070, 0.0140, 0.004, t_mantar, 0, 1, "y", steps=1))
    for x in (-1, 1):
        for z in (-1, 1):
            vida(p, x * (W / 2 - 0.021), -0.029, z * (H / 2 - 0.021), t_pirinc, 0.0095)
    notlar = ((-0.205, 0.070, 0.165, 0.200, -4, t_kirmizi, 1), (0.055, 0.115, 0.160, 0.115, 5, t_mavi, 2), (-0.010, -0.115, 0.125, 0.130, -3, t_yaprak, 3), (0.225, -0.045, 0.150, 0.215, 4, t_yag, 4), (-0.235, -0.150, 0.110, 0.085, 6, t_mavi, 5))
    for x, z, w, h, rot, pim, sd in notlar:
        a = math.radians(rot)
        sat = []
        for i in range(8):
            v = i / 7
            r_ = []
            for j in range(6):
                u = j / 5
                kiv = 0.017 * max(0, (u - 0.45) / 0.55) ** 2 * max(0, (0.45 - v) / 0.45) ** 1.5 * (1 if sd % 2 else 0.7) + 0.0025 * (0.5 + 0.5 * math.sin(3 * u + 4 * v + sd))
                dx, dz = (u - 0.5) * w, (v - 0.5) * h
                r_.append((x + dx * math.cos(a) + dz * math.sin(a), -0.0152 - kiv, z - dx * math.sin(a) + dz * math.cos(a)))
            sat.append(r_)
        p.append(kabuk("not", sat, t_kagit, 0.0012))
        q = h * 0.40
        p.append(mw.spin("igne", (x + math.sin(a) * q, -0.0160, z + math.cos(a) * q), [(0.0050, 0), (0.0050, 0.006), (0.0095, 0.010), (0.0125, 0.015), (0.0110, 0.021), (0.006, 0.0245), (0, 0.0255)], pim, 12, "y", ang=60))
    return "Corkboard", sigdir_kutu(p, "Corkboard")


@yeni(boy=1024)
def poster_sun():
    # Duvara bantla asılı afiş; köşeleri hafif kabarık.
    W, H = 0.528, 0.742
    kiv = lambda u, v: 0.004 + 0.0045 * (abs(u - 0.5) * 2) ** 3 * (abs(v - 0.5) * 2) ** 3 + 0.0018 * math.sin(u * 5 + 1) * math.sin(v * 4)
    p = []
    resim_yuz(p, t_afis, W, H, 0.0, uv=(0, 0, 1, 1), kivrim=kiv, nx=8, nz=10)
    p.append(mw.cb("arka", (0, -0.0006, 0), (W - 0.03, 0.0012, H - 0.03), t_kagit, 0))
    cev = [(u - 0.5, v - 0.5) for u, v in [(j / 8, 0) for j in range(9)] + [(1, i / 10) for i in range(1, 11)] + [(1 - j / 8, 1) for j in range(1, 9)] + [(0, 1 - i / 10) for i in range(1, 10)]]
    N = len(cev)
    vs = [(a * W, -kiv(a + 0.5, b + 0.5), b * H) for a, b in cev] + [(a * W, 0, b * H) for a, b in cev]
    p.append(mw.raw("kenar", vs, [(j, N + j, N + (j + 1) % N, (j + 1) % N) for j in range(N)], t_kagit, 60, fix=True))
    for x in (-1, 1):
        for z in (-1, 1):
            bant(p, (x * (W / 2 - 0.018), -0.0100, z * (H / 2 - 0.018)), 0.125, 0.044, t_bant, (0, 45 * x * z, 0), 3 + x + 2 * z, 6)
    return "PosterSun", sigdir_kutu(p, "PosterSun")


def zincir(p, a, b, m, r=0.0022, L=0.020, w=0.0125):
    """İki nokta arasında zincir; baklalar sırayla 90 derece döner."""
    a, b = Vector(a), Vector(b)
    n = max(1, round((b - a).length / (L - 2.6 * r)))
    d = (b - a) / n
    t = d.normalized()
    u0 = t.orthogonal().normalized()
    v0 = t.cross(u0)
    for k in range(n):
        c = a + d * (k + 0.5)
        yan = u0 if k % 2 else v0
        yol = [c + t * (L / 2 - w / 2) * (1 if math.sin(q) >= 0 else -1) + t * (w / 2) * math.sin(q) + yan * (w / 2) * math.cos(q) for q in (math.pi * 2 * (i + 0.5) / 8 for i in range(8))]
        p.append(mw.rod("bakla", yol, r, m, n=5, closed=True))


@yeni(boy=1024)
def open_sign():
    # Pirinç koldan iki zincirle sarkan tabela; yazı yok, gülen makine. 0,60 x 0,30 x 0,036 m, arka yüz y=0.
    p = []
    yc = -0.018
    p.append(mw.spin("flans", (-0.262, -0.0005, 0.112), [(0.038, 0), (0.038, 0.004), (0.032, 0.009), (0.020, 0.013), (0.0145, 0.018), (0.0145, 0.026), (0, 0.030)], t_pirinc, 20, "y", ang=45))
    p.append(mw.rod("kol", [(-0.262, yc, 0.112), (0.255, yc, 0.130)], 0.0085, t_pirinc, n=10))
    p.append(mw.sphere("top", (0.262, yc, 0.1305), (0.036, 0.034, 0.036), t_pirinc, segs=14))
    zt = 0.072
    for x in (-0.170, 0.170):
        zk = 0.112 + (x + 0.262) / 0.517 * 0.018
        p.append(mw.rod("halka", [(x, yc + 0.0115 * math.cos(a), zk + 0.0115 * math.sin(a)) for a in (2 * math.pi * k / 10 for k in range(10))], 0.0026, t_pirinc, n=5, closed=True))
        zincir(p, (x, yc, zk - 0.008), (x, yc, zt - 0.004), t_pirinc)
    # Gövde hattı: köşeleri içe oyuk levha
    L, H_, zc = 0.600, 0.222, -0.039
    q = []
    for sx, sz, d in ((1, -1, 0), (1, 1, 1), (-1, 1, 2), (-1, -1, 3)):
        c = (sx * (L / 2 - 0.048), sz * (H_ / 2 - 0.036))
        kose = [(sx * (L / 2 - 0.090), sz * H_ / 2), (sx * (L / 2 - 0.070), sz * (H_ / 2 - 0.018)), (sx * (L / 2 - 0.040), sz * (H_ / 2 - 0.030)), (sx * (L / 2 - 0.012), sz * (H_ / 2 - 0.040)), (sx * L / 2, sz * (H_ / 2 - 0.070))]
        q += kose if sx * sz < 0 else kose[::-1]
    pts = [(v.x, v.y) for v in mw.curve([(a, b, 0) for a, b in q], 2, True)]
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(pts, pts[1:] + pts[:1])) < 0:
        pts = pts[::-1]
    p.append(mw.slab("levha", pts, 0.022, t_mavi_et, 0.004, "y", (0, -0.008, zc), ang=45))
    ic = [(a * 0.945, b * 0.880) for a, b in pts]
    o = mw.slab("yuz", ic, 0.0025, t_kagit, 0.0008, "y", (0, -0.0295, zc), bottom=False)
    p.append(o)
    # Resim: yüzün içine sığan dikdörtgen
    resim_yuz(p, t_tabela, 0.470, 0.166, -0.0326, z=zc)
    for x in (-0.170, 0.170):
        p.append(mw.puck("kulp", (x, yc + 0.006, zt - 0.010), 0.022, 0.026, 0.012, 0.009, t_pirinc, 0.002, 3, "y"))
    return "OpenSign", sigdir_kutu(p, "OpenSign")


# ---------------- E2.16 Askı, ip ve flamalar ----------------
def asili(p, x, y, z, w, h, m, seritler=(), sm=None, kal=0.018, faz=0.0, dalga=0.007, dantel=False):
    """İpin üstünden katlanıp sarkan havlu. seritler: [(üstten oran0, oran1)] sm malzemesiyle."""
    n = 9
    kes = sorted({0.0, 0.03, 0.12, 0.30, 0.50, 0.70, 0.86, 1.0} | {q for a in seritler for q in a})
    rings = [[(x + (u - 0.5) * w * 0.98, y + s_ * 0.001, z + 0.006) for s_, rng in ((-1, range(n)), (1, range(n - 1, -1, -1))) for u in (j / (n - 1) for j in rng)]]
    for t in kes:
        r_ = []
        for s_, rng in ((-1, range(n)), (1, range(n - 1, -1, -1))):
            for j in rng:
                u = j / (n - 1)
                d = dalga * min(1, t * 3) * math.sin(u * 11 + faz + t * 1.3)
                gg = kal / 2 * (0.55 + 0.45 * min(1, t * 4)) * (0.55 + 0.45 * math.sin(math.pi * u) ** 0.5)
                r_.append((x + (u - 0.5) * w * (1 + 0.03 * t * math.sin(faz)), y + d + s_ * gg, z - h * t - (0.006 * math.sin(u * 5 + faz) if t == 1.0 else 0)))
        rings.append(r_)
    ms = [m, sm] if sm else m
    p.append(halkalar("havlu", rings, ms, fm=(lambda i, j: 1 if i > 0 and any(a - 1e-6 <= kes[i - 1] and kes[i] <= b + 1e-6 for a, b in seritler) else 0) if sm else None, ang=80))
    if dantel:
        k = max(4, round(w / 0.045))
        g = w / k
        for i in range(k):
            cx = x - w / 2 + (i + 0.5) * g
            pts = [(cx - g * 0.52, z - h + 0.004)] + [(cx + g * 0.52 * math.cos(a), z - h - 0.030 * math.sin(a) - 0.004) for a in (math.pi + math.pi * q / 6 for q in range(7))][::1]
            pts = [(cx + g * 0.52 * math.cos(math.pi + math.pi * q / 6), z - h + 0.002 + 0.036 * math.sin(math.pi + math.pi * q / 6)) for q in range(7)]
            p.append(mw.slab("dantel", pts, 0.0035, m, 0.0008, "y", (0, y + 0.0018, 0)))
            for dx, dz, r in ((0, -0.016, 0.0062), (-g * 0.26, -0.009, 0.0038), (g * 0.26, -0.009, 0.0038)):
                for yy, rot in ((y - 0.0022, 0), (y + 0.0024, 180)):
                    p.append(mw.disc("delik", (cx + dx, yy, z - h + dz), r, t_dantel_golge, 8, "y", (0, 0, rot)))


t_dantel_golge = T("T_DantelGolge", rgb(202, 176, 138), puruz=0.95, kir=0.0)


def gomlek(p, x, y, z, W, H, m, cep=True, kal=0.045, dugme_m=None):
    """Omuzdan mandallı gömlek: hacimli gövde, sarkan kısa kollar, yaka, düğme şeridi. Ön −Y."""
    k = 16
    hw = W / 2
    prof = [(0.34, 0.45, 0.0), (0.62, 0.70, -0.022), (0.88, 0.95, -0.050), (0.94, 1.0, -0.090), (0.86, 1.0, -0.20), (0.90, 1.0, -0.62), (0.96, 0.95, -0.94), (0.95, 0.80, -1.0)]
    rings = []
    for i, (a, d, t) in enumerate(prof):
        zz = z + (t if i < 4 else t * H)
        rings.append([(x + hw * a * math.copysign(abs(math.cos(q)) ** 0.75, math.cos(q)), y + kal / 2 * d * math.copysign(abs(math.sin(q)) ** 0.8, math.sin(q)) * (1 + 0.16 * math.sin(3 * q + i)), zz + (0.008 * math.cos(2 * q) if i == len(prof) - 1 else 0)) for q in (2 * math.pi * j / k for j in range(k))])
    p.append(halkalar("gomlek", rings, m, ang=80))
    for s_ in (-1, 1):
        a = Vector((x + s_ * hw * 0.78, y, z - 0.062))
        b = Vector((x + s_ * hw * 1.27, y - 0.004, z - 0.062 - H * 0.31))
        d = (b - a).normalized()
        yan = Vector((-d.z, 0, d.x)) * -s_
        rr_ = []
        for t, g, kk in ((0.0, H * 0.105, 0.42), (0.5, H * 0.125, 0.48), (0.80, H * 0.132, 0.50), (0.81, H * 0.144, 0.57), (1.0, H * 0.146, 0.55), (0.98, H * 0.122, 0.40)):
            c = a.lerp(b, t)
            rr_.append([c + yan * g * math.cos(q) + Vector((0, 1, 0)) * kal * kk * math.sin(q) for q in (2 * math.pi * j / 12 for j in range(12))])
        p.append(halkalar("kol", rr_, m, ang=80))
        # Yaka
        yk = y - kal * 0.40
        q = [(x, z - 0.036), (x + s_ * hw * 0.34, z + 0.003), (x + s_ * hw * 0.50, z - 0.022), (x + s_ * hw * 0.26, z - 0.072)]
        q = q if s_ > 0 else q[::-1]
        if sum(e[0] * f_[1] - f_[0] * e[1] for e, f_ in zip(q, q[1:] + q[:1])) < 0:
            q = q[::-1]
        p.append(mw.slab("yaka", q, 0.007, m, 0.002, "y", (0, yk, 0), bottom=False))
    yo = y - kal / 2 * 1.10
    p.append(mw.cb("pat", (x, yo + 0.001, z - 0.045 - (H - 0.060) / 2), (W * 0.085, 0.005, H - 0.075), m, 0.0015))
    for i in range(4):
        p.append(mw.spin("dugme", (x, yo - 0.0012, z - 0.085 - (H - 0.15) * i / 3), [(0.0065, 0), (0.0060, 0.0018), (0, 0.0014)], dugme_m or t_kagit, 8, "y"))
    if cep:
        p.append(mw.puck("cep", (x + W * 0.22, yo + 0.0035, z - H * 0.36), W * 0.20, H * 0.17, 0.0045, 0.006, m, 0.001, 2, "y", steps=1))


def corap(p, x, y, z, s, m, uc, yon=1):
    """Tek çorap: (x, z) lastiğin üstü; burnu yon tarafına bakar."""
    k = 10
    orta = [(0.0, 0.0, 0.026), (0.0, -0.030, 0.026), (0.0, -0.045, 0.0265), (0.0, -0.060, 0.026), (0.0, -0.105, 0.024), (0.002, -0.140, 0.026), (0.014, -0.166, 0.029), (0.036, -0.182, 0.026), (0.062, -0.190, 0.022), (0.078, -0.193, 0.012)]
    egim = [0, 0, 0, 0, 5, 28, 55, 72, 80, 82]
    rings = []
    for (dx, dz, r), e in zip(orta, egim):
        c, sn = math.cos(math.radians(e)), math.sin(math.radians(e))
        rings.append([(x + yon * s * (dx + r * math.cos(q) * c), y + s * r * 0.62 * math.sin(q), z + s * (dz + r * math.cos(q) * sn)) for q in (2 * math.pi * j / k for j in range(k))])
    p.append(halkalar("corap", rings, [m, uc], fm=lambda i, j: 1 if i in (1, 3, 8) else 0, ang=80))


def pirinc_kanca(p, x, z):
    """Çift kollu askı kancası."""
    p.append(mw.puck("levha", (x, -0.028, z - 0.006), 0.026, 0.056, 0.005, 0.0125, t_pirinc, 0.0015, 4, "y"))
    p.append(mw.rod("ust", [(x, -0.030, z + 0.002), (x, -0.058, z - 0.002), (x, -0.086, z + 0.010), (x, -0.100, z + 0.030)], [0.0060, 0.0062, 0.0056, 0.0048], t_pirinc, n=8, sub=2))
    p.append(mw.sphere("u_top", (x, -0.1035, z + 0.032), (0.0165, 0.0165, 0.0165), t_pirinc, segs=10))
    p.append(mw.rod("alt", [(x, -0.030, z - 0.018), (x, -0.048, z - 0.036), (x, -0.068, z - 0.036), (x, -0.078, z - 0.018)], [0.0056, 0.0060, 0.0054, 0.0046], t_pirinc, n=8, sub=2))
    p.append(mw.sphere("a_top", (x, -0.0790, z - 0.015), (0.0135, 0.0135, 0.0135), t_pirinc, segs=8))
    vida(p, x, -0.0325, z + 0.014, t_pirinc, 0.0045)


@yeni(boy=1024)
def hook_rail():
    # Ceviz askılık: beş pirinç kanca; önlük, kasket, anahtarlar. Üst z=0,04; arka yüz y=0.
    p = [mw.rr("ray", (0, 0, -0.006), [(0.792, 0.076, 0.020, 0), (0.800, 0.084, 0.024, 0.005), (0.800, 0.084, 0.024, 0.021), (0.794, 0.078, 0.021, 0.026), (0.784, 0.068, 0.016, 0.028)], t_ceviz, s=4, axis="y", ang=60)]
    for x in (-0.372, 0.372):
        vida(p, x, -0.027, -0.006, t_pirinc, 0.0095)
    for x in (-0.300, -0.150, 0.0, 0.150, 0.300):
        pirinc_kanca(p, x, 0.0)
    # Önlük (ikinci kancada)
    cx, y0 = -0.180, -0.060
    sat, kn = [], 13
    for z, w in ((-0.190, 0.140), (-0.202, 0.146), (-0.26, 0.156), (-0.32, 0.180), (-0.365, 0.262), (-0.40, 0.296), (-0.50, 0.310), (-0.62, 0.326), (-0.74, 0.342), (-0.778, 0.346), (-0.790, 0.346)):
        t = (-0.19 - z) / 0.60
        sat.append([(cx + (u - 0.5) * w, y0 - 0.013 * math.sin(math.pi * u) - 0.012 * t * math.sin(u * 13 + 0.6), z) for u in ([0.0, 0.045] + [0.045 + 0.91 * j / (kn - 3) for j in range(1, kn - 3)] + [0.955, 1.0])])
    n = len(sat)
    k = len(sat[0])
    p.append(kabuk("onluk", sat, [t_keten, t_bez_kirmizi], 0.007, fm=lambda i, j: 1 if j in (0, k - 2) or i in (0, n - 2) else 0))
    p.append(mw.rod("boyun", [(cx - 0.062, y0 - 0.004, -0.196), (cx - 0.030, y0 - 0.012, -0.110), (cx + 0.026, y0 - 0.010, -0.040), (cx + 0.034, y0 - 0.010, -0.034), (cx + 0.044, y0 - 0.010, -0.044), (cx + 0.058, y0 - 0.012, -0.110), (cx + 0.062, y0 - 0.004, -0.196)], 0.0052, t_keten, n=6, sub=2, flat=(1, 1.6)))
    p.append(mw.rod("kusak", [(cx - 0.146, y0 - 0.006, -0.384), (cx - 0.07, y0 - 0.022, -0.386), (cx, y0 - 0.026, -0.386), (cx + 0.07, y0 - 0.022, -0.386), (cx + 0.146, y0 - 0.006, -0.384)], 0.0125, t_keten, n=8, sub=2, flat=(1.0, 0.36)))
    for s_ in (-1, 1):
        o = Vector((cx + s_ * 0.150, y0 - 0.006, -0.384))
        p.append(mw.sphere("dugum", o, (0.026, 0.024, 0.024), t_keten, segs=8))
        for d, L in ((0.020, 0.150), (0.034, 0.112)):
            p.append(mw.rod("bag", [o, o + Vector((s_ * d, -0.006, -0.050)), o + Vector((s_ * d * 0.8, -0.004, -L))], 0.0085, t_keten, n=6, sub=3, flat=(1.0, 0.35)))
        p.append(mw.rod("fiyonk", [o, o + Vector((s_ * 0.026, -0.004, 0.018)), o + Vector((s_ * 0.040, -0.004, 0.002)), o + Vector((s_ * 0.022, -0.004, -0.008)), o], 0.0055, t_keten, n=6, sub=2))
    p.append(mw.puck("cep", (cx, y0 - 0.0215, -0.555), 0.155, 0.150, 0.009, 0.022, t_potikare, 0.003, 4, "y"))
    p.append(mw.rod("cep_agiz", [(cx - 0.074, y0 - 0.026, -0.484), (cx + 0.074, y0 - 0.026, -0.484)], 0.0058, t_bez_kirmizi, n=6))
    nakis_cicek(p, (cx, y0 - 0.0225, -0.268), 0.030, t_bez_kirmizi, t_yaprak)
    for dx in (-0.040, 0.040):
        nakis_cicek(p, (cx + dx, y0 - 0.0195, -0.300), 0.015, t_havlu_pembe, t_yaprak)
    # Kasket (dördüncü kancada)
    hx, hy, hz = 0.150, -0.066, -0.128
    rings, N = [], 24
    for i in range(9):
        t = math.pi * i / 8
        r = math.sin(t) ** 0.8 if 0 < i < 8 else 0.05
        rings.append([(hx + 0.096 * r * math.cos(a) * (1 + 0.035 * math.cos(8 * a)), hy + 0.050 * math.cos(t) * -1, hz + 0.082 * r * math.sin(a) * (1 + 0.035 * math.cos(8 * a)) + 0.010) for a in (2 * math.pi * j / N for j in range(N))])
    p.append(halkalar("kasket", rings, t_kot, ang=70))
    p.append(mw.spin("k_dugme", (hx, hy - 0.048, hz + 0.012), [(0.011, 0), (0.009, 0.005), (0, 0.007)], t_kot_koyu, 10, "y"))
    p.append(mw.rod("k_bant", [(hx + 0.086 * math.cos(a), hy - 0.004, hz - 0.004 + 0.080 * math.sin(a)) for a in (math.pi * (1.08 + 0.84 * q / 10) for q in range(11))], 0.013, t_kot_koyu, n=8, flat=(0.8, 1.2)))
    sat = []
    for i in range(5):
        v = i / 4
        sat.append([(hx + (0.078 + 0.004 * v) * math.cos(a) * (1 - 0.10 * v), hy - 0.012 - 0.016 * v * math.sin(math.pi * q / 10), hz - 0.004 + (0.078 + 0.040 * v * math.sin(math.pi * q / 10)) * math.sin(a)) for q in range(11) for a in (math.pi * (1.10 + 0.80 * q / 10),)])
    p.append(kabuk("siper", sat, t_kot, 0.008))
    p.append(mw.rod("k_aski", [(hx - 0.008, -0.075, hz + 0.090), (hx - 0.004, -0.074, -0.028), (hx + 0.004, -0.074, -0.028), (hx + 0.008, -0.075, hz + 0.090)], 0.0028, t_kot_koyu, n=5))
    # Anahtarlar (beşinci kancada)
    ax, ay, az = 0.300, -0.070, -0.058
    p.append(mw.rod("halka", [(ax + 0.024 * math.cos(a), ay, az + 0.026 * math.sin(a)) for a in (2 * math.pi * q / 16 for q in range(16))], 0.0026, t_celik, n=5, closed=True))
    for q, (e, m) in enumerate(((-20, t_celik), (2, t_pirinc), (22, t_pirinc))):
        R_ = Matrix.Translation((ax + 0.004 * (q - 1), ay - 0.005 * (q - 1), az - 0.024)) @ Matrix.Rotation(math.radians(-e), 4, "Y")
        parca = [mw.spin("a_bas", (0, 0, -0.014), [(0.0075, 0), (0.0165, 0), (0.0165, 0.004), (0.0075, 0.004)], m, 14, "y"), mw.cb("a_govde", (0, -0.002, -0.060), (0.0065, 0.004, 0.064), m, 0.001)]
        for zz, gg in ((-0.076, 0.011), (-0.087, 0.013)):
            parca.append(mw.cb("a_dis", (0.0065, -0.002, zz), (gg, 0.0035, 0.006), m, 0))
        for o in parca:
            mw.apply_mods(o)
            o.data.transform(R_ @ Matrix.Translation(o.location))
            o.location = (0, 0, 0)
            p.append(o)
    return "HookRail", sigdir_kutu(p, "HookRail")


@yeni(boy=2048)
def clothesline():
    # 3 m ip, köken ortası; iki uçta krem levha ve pirinç kanca.
    p = []
    ip = lambda x: -0.022 * (1 - (x / 1.44) ** 2)
    pts = [(x, 0, ip(x)) for x in (-1.44 + 2.88 * i / 16 for i in range(17))]
    p.append(mw.rod("ip", pts, 0.0046, t_ip, n=6))
    for s_ in (-1, 1):
        o = mw.rr("levha", (0, 0, 0), [(0.056, 0.086, 0.024, 0), (0.060, 0.090, 0.026, 0.004), (0.060, 0.090, 0.026, 0.010), (0.052, 0.082, 0.022, 0.014)], t_krem, s=4, axis="y")
        o.data.transform(Matrix.Rotation(math.radians(-90 * s_), 4, "Z"))
        o.location = (s_ * 1.515, 0, 0)
        p.append(o)
        for z in (-0.030, 0.030):
            v = vida(p, s_ * 1.502, 0, z, t_pirinc, 0.006)
            v.rotation_euler = (0, 0, math.radians(-90 * s_))
        p.append(mw.spin("boyun", (s_ * 1.503, 0, 0), [(0.016, 0), (0.014, 0.004), (0.0075, 0.010), (0.0070, 0.034), (0.013, 0.040), (0.0165, 0.048), (0.014, 0.057), (0, 0.062)], t_pirinc, 12, "y", rot=(0, 0, -90 * s_), ang=50))
        p.append(mw.sphere("dugum", (s_ * 1.430, 0, 0.0), (0.024, 0.020, 0.022), t_ip, segs=8))
    def mnd(*xs):
        for x in xs:
            mandal(p, x, 0, ip(x) + 0.006, 0.058)
    gomlek(p, -1.06, 0, ip(-1.06) - 0.004, 0.290, 0.400, t_keten, dugme_m=t_mandal)
    mnd(-1.125, -0.995)
    gomlek(p, -0.52, 0, ip(-0.52) - 0.004, 0.275, 0.375, t_gomlek_pembe)
    mnd(-0.582, -0.458)
    for x, yn in ((-0.130, -1), (0.010, -1)):
        corap(p, x, 0, ip(x) - 0.002, 1.25, t_corap, t_bez_kirmizi, yn)
        mnd(x)
    asili(p, 0.400, 0, ip(0.40), 0.340, 0.385, t_havlu, ((0.76, 0.79), (0.82, 0.85), (0.88, 0.91)), t_bez_kirmizi, 0.030, 0.4, 0.008)
    mnd(0.275, 0.525)
    asili(p, 0.830, 0, ip(0.83), 0.300, 0.300, t_potikare, (), None, 0.026, 1.9, 0.009)
    mnd(0.725, 0.935)
    asili(p, 1.180, 0, ip(1.18), 0.240, 0.360, t_havlu_mavi, (), None, 0.030, 3.0, 0.008)
    mnd(1.095, 1.265)
    return "Clothesline", sigdir_kutu(p, "Clothesline")


t_kece_nane = T("T_KeceNane", rgb(120, 204, 170), "kumas", rgb(98, 184, 150), puruz=0.95, kabart=0.4, kir=0.05)
t_kece_mercan = T("T_KeceMercan", rgb(232, 104, 104), "kumas", rgb(214, 82, 86), puruz=0.95, kabart=0.4, kir=0.05)
t_kece_sari = T("T_KeceSari", rgb(252, 206, 96), "kumas", rgb(240, 188, 72), puruz=0.95, kabart=0.4, kir=0.05)
t_kece_mavi = T("T_KeceMavi", rgb(120, 180, 236), "kumas", rgb(96, 158, 220), puruz=0.95, kabart=0.4, kir=0.05)


@yeni(boy=1024)
def bunting():
    # 4 m flama; köken ipin ortası, ip iki sarkım yapar. Uç kelepçeler eski kalınlığa (6 mm) sığacak kadar ince.
    ip = lambda x: -0.086 * (1 - (2 * abs(abs(x) / 2 - 0.5)) ** 2)
    p = [mw.rod("ip", [(-1.985 + 3.97 * k / 28, 0, ip(-1.985 + 3.97 * k / 28)) for k in range(29)], 0.0029, t_ip, n=5)]
    renk = [t_kece_nane, t_kece_mercan, t_kece_sari, t_kece_mavi]
    for k in range(17):
        x = -1.92 + k * 0.24
        e = math.degrees(math.atan2(ip(x + 0.05) - ip(x - 0.05), 0.1))
        q = [(-0.078, 0.005), (-0.0785, -0.012), (-0.042, -0.072), (-0.009, -0.126), (0.0, -0.131), (0.009, -0.126), (0.042, -0.072), (0.0785, -0.012), (0.078, 0.005)]
        m = renk[k % 4]
        p.append(mw.slab("flama", q, 0.0030, m, 0.0006, "y", (x, 0.0015, ip(x)), (0, -e, 0)))
        p.append(mw.slab("kivrim", [(-0.0790, -0.012), (0.0790, -0.012), (0.0785, 0.0052), (-0.0785, 0.0052)], 0.0056, m, 0.0012, "y", (x, 0.0028, ip(x)), (0, -e, 0)))
        ic = [(-0.064, -0.018), (-0.034, -0.068), (0.0, -0.116), (0.034, -0.068), (0.064, -0.018)]
        c, s = math.cos(math.radians(e)), math.sin(math.radians(e))
        for yy, nr in ((-0.0015, -1), (0.0015, 1)):
            dikis(p, [(x + a * c - b * s, yy, ip(x) + a * s + b * c) for a, b in ic], (0, nr, 0), t_keten, 0.010, 0.007, 0.0022, 0.0004)
    for s_ in (-1, 1):
        p.append(mw.puck("kelepce", (s_ * 1.988, 0.0028, 0.0 - 0.012), 0.024, 0.034, 0.0050, 0.010, t_pirinc, 0.001, 3, "y"))
    return "Bunting", sigdir_kutu(p, "Bunting")


# ---------------- E2.17 Tavan çamaşır askısı ----------------
@yeni(boy=2048)
def ceiling_airer():
    # Köken tavanda. Pirinç kupa ve makaralar, V ip, uçları pirinç altı çıtalı ızgara, mandallı çamaşırlar.
    p = []
    zr = -0.520
    ys = [-0.270 + 0.108 * k for k in range(6)]
    for y in ys:
        p.append(mw.rod("cita", [(-0.925, y, zr), (0.925, y, zr)], 0.0155, t_bal, n=10))
    for s_ in (-1, 1):
        x = s_ * 0.925
        o = mw.puck("uc", (0, 0, 0), 0.620, 0.062, 0.022, 0.030, t_pirinc, 0.006, 4, "y")
        o.data.transform(Matrix.Rotation(math.radians(90 * s_), 4, "Z"))
        o.location = (x - s_ * 0.002 + (0.0 if s_ < 0 else 0.0), 0, zr)
        p.append(o)
        for y in (-0.255, 0.255):
            v = vida(p, x + s_ * 0.0195, y, zr, t_pirinc, 0.014)
            v.rotation_euler = (0, 0, math.radians(90 * s_))
        xt = s_ * 0.750
        # Tavan kupası, halka, makara
        p.append(mw.spin("kupa", (xt, 0, 0), [(0, -0.062), (0.016, -0.060), (0.020, -0.050), (0.026, -0.044), (0.058, -0.030), (0.070, -0.014), (0.070, 0.0)], t_pirinc, 22, ang=45))
        p.append(mw.rod("halka", [(xt + 0.016 * math.cos(a), 0, -0.074 + 0.018 * math.sin(a)) for a in (2 * math.pi * k / 12 for k in range(12))], 0.0042, t_pirinc, n=6, closed=True))
        for y in (-0.015, 0.015):
            p.append(mw.puck("m_yanak", (xt, y + (0.002 if y > 0 else 0.002), -0.132), 0.040, 0.092, 0.004, 0.019, t_pirinc, 0.001, 4, "y", steps=1))
        p.append(mw.spin("makara", (xt, 0, -0.142), [(0, -0.012), (0.036, -0.012), (0.038, -0.010), (0.030, -0.003), (0.030, 0.003), (0.038, 0.010), (0.036, 0.012), (0, 0.012)], t_pirinc, 20, "y", ang=40))
        p.append(mw.spin("m_mil", (xt, 0, -0.142), [(0, -0.022), (0.009, -0.022), (0.009, 0.022), (0, 0.022)], t_celik, 10, "y"))
        # İpler: makaradan aşağı, düğümden iki uca V
        zd = -0.385
        p.append(mw.rod("ip", [(xt + s_ * 0.033, 0, -0.142), (xt + s_ * 0.040, 0, -0.24), (xt + s_ * 0.060, 0, zd)], 0.0065, t_ip, n=6))
        p.append(mw.sphere("dugum", (xt + s_ * 0.060, 0, zd), (0.030, 0.030, 0.034), t_ip, segs=10))
        for y in (-0.235, 0.235):
            p.append(mw.rod("ip_v", [(xt + s_ * 0.060, 0, zd), (x - s_ * 0.030, y, zr + 0.052)], 0.0058, t_ip, n=6))
            p.append(mw.rod("v_halka", [(x - s_ * 0.022, y + 0.016 * math.cos(a), zr + 0.042 + 0.018 * math.sin(a)) for a in (2 * math.pi * k / 10 for k in range(10))], 0.0040, t_pirinc, n=5, closed=True))
    p.append(mw.rod("ip_yatay", [(-0.750, 0, -0.112), (-0.35, 0, -0.118), (0.0, 0, -0.121), (0.35, 0, -0.118), (0.750, 0, -0.112)], 0.0065, t_ip, n=6))
    # Çamaşırlar
    zt = zr - 0.010
    on, ar = ys[0], ys[4]
    def mnd(y, *xs):
        for x in xs:
            mandal(p, x, y, zr + 0.002, 0.066)
    asili(p, -0.640, on, zt, 0.400, 0.440, t_havlu, (), None, 0.028, 0.2, 0.012, True)
    mnd(on, -0.79, -0.49)
    asili(p, -0.225, on, zt, 0.330, 0.480, t_potikare, (), None, 0.026, 1.2, 0.013)
    mnd(on, -0.345, -0.105)
    asili(p, 0.150, on, zt, 0.300, 0.455, t_havlu, ((0.80, 0.83), (0.86, 0.89)), t_bez_kirmizi, 0.028, 2.6, 0.012)
    mnd(on, 0.045, 0.255)
    gomlek(p, 0.610, on, zt, 0.300, 0.470, t_gomlek_mavi)
    mnd(on, 0.545, 0.675)
    asili(p, -0.480, ar, zt, 0.440, 0.420, t_havlu_mavi, (), None, 0.028, 0.9, 0.012)
    mnd(ar, -0.64, -0.32)
    gomlek(p, 0.080, ar, zt, 0.280, 0.420, t_gomlek_pembe)
    mnd(ar, 0.02, 0.14)
    asili(p, 0.560, ar, zt, 0.400, 0.380, t_havlu_sari, ((0.80, 0.84),), t_havlu, 0.028, 2.0, 0.012)
    mnd(ar, 0.42, 0.70)
    return "CeilingAirer", sigdir_kutu(p, "CeilingAirer")


# ---------------- E2.18 Tavan vantilatörü ----------------
@yeni(boy=1024)
def ceiling_fan():
    # Dönme ekseni z (köken); dört kanat eski açılarda ve yükseklikte (−0,325 m).
    p = []
    p.append(mw.spin("tavan", (0, 0, 0), [(0.014, -0.062), (0.022, -0.056), (0.026, -0.046), (0.046, -0.042), (0.066, -0.028), (0.076, -0.012), (0.078, -0.004), (0.078, 0)], t_pirinc, 26, ang=50))
    for k in range(3):
        a = 2 * math.pi * k / 3
        o = vida(p, 0.0705 * math.cos(a), 0.0705 * math.sin(a), -0.020, t_pirinc, 0.007)
        o.rotation_euler = (0, 0, a + math.pi / 2)
    p.append(mw.rod("boru", [(0, 0, -0.050), (0, 0, -0.232)], 0.0140, t_pirinc, n=12))
    p.append(mw.spin("bilezik", (0, 0, -0.226), [(0.018, 0.022), (0.022, 0.018), (0.022, 0.004), (0.030, 0), (0.036, -0.012), (0.036, -0.020)][::-1], t_pirinc, 18, ang=45))
    prof = [(0, -0.446), (0.016, -0.445), (0.020, -0.436), (0.034, -0.430), (0.062, -0.418), (0.086, -0.398), (0.100, -0.374), (0.106, -0.356), (0.112, -0.352), (0.112, -0.340), (0.106, -0.336), (0.110, -0.318), (0.110, -0.296), (0.106, -0.290), (0.112, -0.286), (0.112, -0.276), (0.100, -0.266), (0.080, -0.252), (0.050, -0.244), (0.034, -0.242)]
    prof = [(a * 1.20, b) for a, b in prof]
    p.append(mw.spin("motor", (0, 0, 0), prof, t_pirinc, 32, ang=40))
    for k in range(20):
        a = 2 * math.pi * k / 20
        o = mw.puck("yarik", (0, 0, 0), 0.0135, 0.034, 0.0015, 0.006, t_siyah, 0, 3, "y", steps=1)
        o.location, o.rotation_euler = (0.1310 * math.cos(a), 0.1310 * math.sin(a), -0.307), (0, 0, a + math.pi / 2)
        p.append(o)
    # Kanatlar
    for k in range(4):
        a = math.radians(k * 90 + 20)
        R_ = Matrix.Rotation(a, 4, "Z")
        ic, dis_ = 0.190, 0.738
        hat = [(ic, -0.062), (ic + 0.05, -0.074), (dis_ - 0.14, -0.098), (dis_ - 0.05, -0.096), (dis_ - 0.014, -0.070), (dis_, -0.026), (dis_, 0.026), (dis_ - 0.014, 0.070), (dis_ - 0.05, 0.096), (dis_ - 0.14, 0.098), (ic + 0.05, 0.074), (ic, 0.062)]
        o = mw.slab("kanat", hat, 0.014, t_bal, 0.004)
        mw.apply_mods(o)
        egim = Matrix.Rotation(math.radians(9), 4, "X")
        o.data.transform(R_ @ Matrix.Translation((0, 0, -0.334)) @ egim)
        p.append(o)
        parca = [mw.slab("kol", [(0.092, -0.024), (0.150, -0.020), (0.185, -0.046), (0.232, -0.050), (0.262, -0.024), (0.262, 0.024), (0.232, 0.050), (0.185, 0.046), (0.150, 0.020), (0.092, 0.024)], 0.006, t_pirinc, 0.002, loc=(0, 0, 0))]
        for x, y in ((0.208, -0.028), (0.208, 0.028), (0.244, 0.0)):
            parca.append(mw.spin("civata", (x, y, 0.006), [(0.0085, 0), (0.0075, 0.003), (0, 0.0045)], t_pirinc, 10))
        for o in parca:
            mw.apply_mods(o)
            q = Matrix.Translation(o.location)
            for alt in (0,):
                o.data.transform(R_ @ Matrix.Translation((0, 0, -0.3205)) @ egim @ q)
                o.location = (0, 0, 0)
            p.append(o)
        # Altta görünen kelepçe
        o = mw.slab("kol_alt", [(0.092, -0.022), (0.150, -0.018), (0.185, -0.042), (0.230, -0.046), (0.256, -0.022), (0.256, 0.022), (0.230, 0.046), (0.185, 0.042), (0.150, 0.018), (0.092, 0.022)], 0.005, t_pirinc, 0.0)
        mw.apply_mods(o)
        o.data.transform(R_ @ Matrix.Translation((0, 0, -0.3385)) @ egim)
        p.append(o)
    # Çekme zinciri
    for k in range(6):
        p.append(mw.sphere("boncuk", (0, 0, -0.4485 - k * 0.0068), (0.0062, 0.0062, 0.0062), t_pirinc, segs=8))
    p.append(mw.spin("damla", (0, 0, -0.510), [(0, 0), (0.007, 0.002), (0.0095, 0.008), (0.0080, 0.015), (0.004, 0.022), (0, 0.023)], t_kizil_ahsap, 10, ang=70))
    return "CeilingFan", sigdir_kutu(p, "CeilingFan")


# ---------------- E2.19 Çamaşırhane lambaları ----------------
t_sari_emaye = T("T_SariEmaye", rgb(252, 220, 126), puruz=0.18, kir=0.04)


@yeni(boy=1024)
def pendant():
    # Köken tavanda; ampul (Kit_EmitWarm) eski yerinde, ışık noktası değişmedi.
    p = [mw.spin("tavan", (0, 0, 0), [(0.012, -0.044), (0.016, -0.040), (0.018, -0.030), (0.030, -0.026), (0.052, -0.018), (0.058, -0.010), (0.058, 0)], t_pirinc, 22, ang=45)]
    for s_ in (-1, 1):
        p.append(mw.spin("vida", (s_ * 0.040, 0, -0.0235), [(0, -0.003), (0.006, -0.0015), (0.006, 0.002)], t_pirinc, 8))
    # Burgulu kordon
    n = 60
    for k in range(3):
        f = 2 * math.pi * k / 3
        p.append(mw.rod("kordon", [(0.0036 * math.cos(f + i * 0.75), 0.0036 * math.sin(f + i * 0.75), -0.040 - 0.560 * i / n) for i in range(n + 1)], 0.0036, t_ip, n=4, caps=False))
    p.append(mw.spin("duy", (0, 0, 0), [(0.064, -0.708), (0.066, -0.700), (0.060, -0.690), (0.054, -0.676), (0.042, -0.662), (0.036, -0.656), (0.036, -0.646), (0.030, -0.640), (0.030, -0.622), (0.021, -0.616), (0.018, -0.604), (0.010, -0.598), (0, -0.597)], t_pirinc, 24, ang=40))
    for k in range(4):
        a = math.pi / 4 + math.pi / 2 * k
        o = vida(p, 0.0585 * math.cos(a), 0.0585 * math.sin(a), -0.684, t_pirinc, 0.0055)
        o.rotation_euler = (0, 0, a + math.pi / 2)
    dis = [(0.166, -0.848), (0.170, -0.843), (0.1695, -0.836), (0.164, -0.832), (0.160, -0.818), (0.150, -0.784), (0.132, -0.750), (0.106, -0.722), (0.074, -0.704), (0.045, -0.697), (0.0, -0.696)]
    p.append(mw.spin("abajur", (0, 0, 0), dis, t_sari_emaye, 36, ang=60))
    p.append(mw.spin("ic", (0, 0, 0), [(max(0.0, r - 0.004), z - 0.0016) for r, z in reversed(dis)] + [dis[0]], t_krem, 36, ang=70))
    ampul(p, 0, 0, -0.745, 0.046, 0.125, warm, 16)
    p.append(mw.spin("yatak", (0, 0, 0), [(0.020, -0.754), (0.023, -0.750), (0.023, -0.700)], t_pirinc, 14))
    return "PendantLamp", sigdir_kutu(p, "PendantLamp")


@yeni(boy=1024)
def fluorescent():
    # Krem sac davlumbaz, iki tüp (Kit_EmitTube), duylar, pirinç zincir; tavana yaslı (z=0).
    lamba = bpy.data.materials["Kit_EmitTube"]
    p = []
    dis = [(-0.130, -0.074), (-0.130, -0.066), (-0.074, -0.006), (-0.066, 0.0), (0.066, 0.0), (0.074, -0.006), (0.130, -0.066), (0.130, -0.074)]
    ic = [(0.1275, -0.074), (0.1265, -0.067), (0.071, -0.0095), (0.064, -0.0045), (-0.064, -0.0045), (-0.071, -0.0095), (-0.1265, -0.067), (-0.1275, -0.074)]
    kesit = dis + ic
    vs = [(x, y, z) for x in (-0.638, 0.638) for y, z in kesit]
    N = len(kesit)
    fs = [(j, (j + 1) % N, N + (j + 1) % N, N + j) for j in range(N)]
    k = len(dis)
    fs += [f for e in (0, N) for j in range(k - 1) for f in [(e + j, e + j + 1, e + N - 2 - j, e + N - 1 - j)]]
    p.append(mw.raw("davlumbaz", vs, fs, t_beyaz, 30, fix=True))
    for s_ in (-1, 1):
        q = [(-0.1300, -0.076), (0.1300, -0.076), (0.1300, -0.066), (0.074, -0.004), (0.066, 0.0), (-0.066, 0.0), (-0.074, -0.004), (-0.1300, -0.066)]
        o = mw.slab("uc", q, 0.014, t_beyaz, 0.004, "y", ang=40)
        mw.apply_mods(o)
        o.data.transform(Matrix.Rotation(math.radians(90 * s_), 4, "Z"))
        o.location = (s_ * 0.636, 0, 0)
        p.append(o)
        for y in (-0.050, 0.050):
            v = vida(p, s_ * 0.6495, y, -0.030, t_celik, 0.0065)
            v.rotation_euler = (0, 0, math.radians(90 * s_))
            p.append(mw.cb("duy", (s_ * 0.612, y, -0.052), (0.040, 0.044, 0.050), t_krem, 0.006, segs=2))
            p.append(mw.spin("bilezik", (s_ * 0.594, y, -0.062), [(0.0205, 0), (0.0215, 0.002), (0.0215, 0.026), (0.0195, 0.028)], t_celik, 16, rot=(0, -90 * s_, 0)))
    for y in (-0.050, 0.050):
        p.append(mw.rod("tup", [(-0.570, y, -0.062), (0.570, y, -0.062)], 0.0185, lamba, n=14, caps=False))
    for i in range(5):
        p.append(mw.sphere("boncuk", (0.520, 0.0, -0.050 - i * 0.0068), (0.0062, 0.0062, 0.0062), t_pirinc, segs=8))
    p.append(mw.spin("damla", (0.520, 0, -0.0925), [(0, 0), (0.0055, 0.001), (0.0060, 0.006), (0.003, 0.012), (0, 0.013)], t_pirinc, 10, ang=70))
    return "FluorescentLight", sigdir_kutu(p, "FluorescentLight")


# ---------------- E2.20 Bitkiler ----------------
KALP5 = ((0.0, 0.10, 0.0), (0.03, 0.56, -0.135), (0.11, 0.88, -0.115), (0.24, 1.0, -0.05), (0.40, 0.95, 0.0), (0.58, 0.74, 0.0), (0.76, 0.44, 0.0), (0.91, 0.16, 0.0), (1.0, 0.015, 0.0))
t_damar = T("T_Damar", rgb(170, 212, 110), puruz=0.45, kir=0.05)


def yaprak5(taban, yaw, pitch, L, W, m, sekil=KALP5, sark=60.0, kat=0.22, roll=0.0, kal=0.0030):
    """Kalın, ortası damarlı, kenarı kıvrık yaprak."""
    R_ = Matrix.Translation(Vector(taban)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Rotation(math.radians(roll), 4, "X")
    sutun = (-1.0, -0.55, -0.075, 0.075, 0.55, 1.0)
    sat, x, z, t0 = [], 0.0, 0.0, 0.0
    for t, w, geri in sekil:
        a = math.radians(pitch - sark * (t + t0) / 2)
        x, z, t0 = x + (t - t0) * L * math.cos(a), z + (t - t0) * L * math.sin(a), t
        r_ = []
        for c in sutun:
            y = c * w * W / 2
            u = (abs(c) ** 1.5) * w * W / 2 * kat * (1 - 0.55 * abs(c) ** 2)
            b = geri * L * abs(c)
            r_.append(R_ @ Vector((x + b * math.cos(a) - u * math.sin(a), y, z + b * math.sin(a) + u * math.cos(a))))
        sat.append(r_)
    return kabuk("yaprak", sat, [m, t_damar], kal, fm=lambda i, j: 1 if j == 2 and i > 0 else 0, ang=75)


@yeni(boy=2048)
def plant():
    rnd = random.Random(7)
    p, tac = [], []
    p.append(mw.spin("tabak", (0, 0, 0), [(0, 0.0), (0.150, 0), (0.178, 0.010), (0.200, 0.040), (0.204, 0.046), (0.200, 0.050), (0.190, 0.046), (0.166, 0.020), (0, 0.018)], t_kiremit, 28, ang=45))
    p.append(mw.spin("saksi", (0, 0, 0), [(0.128, 0.018), (0.134, 0.022), (0.172, 0.292), (0.173, 0.300), (0.192, 0.304), (0.196, 0.312), (0.200, 0.384), (0.196, 0.394), (0.186, 0.398), (0.176, 0.392), (0.172, 0.360)], t_kiremit, 32, ang=45))
    p.append(mw.spin("toprak", (0, 0, 0), [(0.174, 0.366), (0.10, 0.376), (0, 0.384)], t_toprak, 18, ang=60))
    for k in range(9):
        a, r = k * 2.4, 0.05 + 0.10 * (k % 3) / 3
        p.append(mw.sphere("topak", (r * math.cos(a), r * math.sin(a), 0.378), (0.034, 0.030, 0.020), t_toprak, segs=8))
    n = 19
    for k in range(n):
        yaw, u = k * 137.5, (k + 0.5) / n
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        out, z = 0.215 - 0.165 * u + 0.03 * rnd.random(), 0.50 + 0.76 * u ** 0.85
        b = 0.030 + 0.050 * (1 - u)
        uc = ((b + out) * c * 0.8, (b + out) * s * 0.8, z)
        tac.append(mw.rod("sap", [(b * c, b * s, 0.37), ((b + out * 0.25) * c, (b + out * 0.25) * s, 0.37 + (z - 0.37) * 0.55), uc], [0.0085, 0.0072, 0.0052], t_yaprak, n=6, sub=3, caps=False))
        L = 0.37 - 0.08 * u + rnd.uniform(-0.02, 0.02)
        tac.append(yaprak5(uc, yaw + rnd.uniform(-22, 22), -6 + 26 * u, L, L * 1.06, t_yaprak if k % 3 else t_yaprak_koyu, sark=78, kat=0.12, roll=rnd.uniform(-20, 20)))
    for o in tac:
        mw.apply_mods(o)
    sigdir(tac, (-0.3268, -0.365), (0.3433, 0.2415), 0.40, 1.3864)
    return "PottedPlant", p + tac


SARMASIK = ((0.0, -0.02), (0.10, -0.30), (0.34, -0.50), (0.42, -0.26), (0.66, -0.34), (0.74, -0.14), (1.0, 0.0), (0.74, 0.14), (0.66, 0.34), (0.42, 0.26), (0.34, 0.50), (0.10, 0.30), (0.0, 0.02))


def sarmasik_yaprak(vs, fs, taban, yaw, pitch, L, roll=0.0):
    """Beş loplu sarmaşık yaprağı; orta kabarık, iki yüzlü."""
    R_ = Matrix.Translation(Vector(taban)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Rotation(math.radians(-pitch), 4, "Y") @ Matrix.Rotation(math.radians(roll), 4, "X")
    for yz in (0, 1):
        k = len(vs)
        d = -0.0016 * yz
        vs.append(tuple(R_ @ Vector((0.40 * L, 0, 0.075 * L + d))))
        vs += [tuple(R_ @ Vector((x * L, y * L, -0.10 * L * x * x - 0.10 * L * abs(y) + d))) for x, y in SARMASIK]
        n = len(SARMASIK)
        for j in range(n):
            f = (k, k + 1 + j, k + 1 + (j + 1) % n)
            fs.append(f if yz == 0 else f[::-1])


@yeni(boy=1024)
def hanging_plant():
    rnd = random.Random(4)
    p, tac = [], []
    p.append(mw.spin("tavan", (0, 0, 0), [(0, -0.034), (0.012, -0.033), (0.016, -0.024), (0.044, -0.018), (0.052, -0.010), (0.052, 0)], t_pirinc, 20, ang=45))
    p.append(mw.rod("halka", [(0.017 * math.cos(a), 0, -0.052 + 0.020 * math.sin(a)) for a in (2 * math.pi * k / 12 for k in range(12))], 0.0048, t_pirinc, n=6, closed=True))
    p.append(mw.sphere("dugum", (0, 0, -0.082), (0.034, 0.032, 0.036), t_ip, segs=10))
    # Saksı: krem emaye, mavi ağız, çiçek
    p.append(mw.spin("saksi", (0, 0, 0), [(0, -0.802), (0.070, -0.802), (0.082, -0.796), (0.104, -0.760), (0.122, -0.700), (0.130, -0.640), (0.131, -0.624)], t_krem, 28, ang=50))
    p.append(mw.spin("agiz", (0, 0, 0), [(0.131, -0.628), (0.139, -0.624), (0.142, -0.616), (0.140, -0.606), (0.134, -0.602), (0.127, -0.606), (0.122, -0.628)], t_mavi_et, 28, ang=60))
    p.append(mw.spin("toprak", (0, 0, 0), [(0.126, -0.624), (0, -0.612)], t_toprak, 14))
    for k in range(3):
        a = 2 * math.pi * k / 3 - math.pi / 2 + math.pi / 3 * 0
        nakis_cicek(p, (0.1215 * math.cos(a), 0.1215 * math.sin(a), -0.706), 0.030, t_havlu_pembe, t_yaprak, rot=(-15, 0, math.degrees(a) + 90))
    for k in range(3):
        a = 2 * math.pi * k / 3 + math.pi / 6
        c, s = math.cos(a), math.sin(a)
        yol = [(0.004 * c, 0.004 * s, -0.090), (0.075 * c, 0.075 * s, -0.355), (0.146 * c, 0.146 * s, -0.612), (0.137 * c, 0.137 * s, -0.690), (0.098 * c, 0.098 * s, -0.785), (0.0, 0.0, -0.818)]
        p.append(mw.rod("ip", yol, 0.0085, t_ip, n=6))
        p.append(mw.sphere("ip_dugum", (0.146 * c, 0.146 * s, -0.626), (0.022, 0.022, 0.026), t_ip, segs=8))
    vs, fs, vk, fk = [], [], [], []
    for k in range(9):
        a0 = 40 * k + rnd.uniform(-8, 8)
        L = (0.62, 0.36, 0.50, 0.28, 0.58, 0.33, 0.46, 0.30, 0.54)[k]
        a = math.radians(a0)
        pts = [(0.07 * math.cos(a), 0.07 * math.sin(a), -0.615), (0.125 * math.cos(a), 0.125 * math.sin(a), -0.580)]
        for q in range(1, 5):
            b = a + 0.10 * math.sin(q * 1.9 + k)
            r = 0.160 + 0.010 * math.sin(q * 2.3 + k)
            pts.append((r * math.cos(b), r * math.sin(b), -0.60 - L * q / 4))
        cv = mw.curve(pts, 2)
        tac.append(mw.rod("dal", cv, 0.0030, t_yaprak_koyu, n=4, caps=False))
        for i, v in enumerate(cv[2:]):
            yan = 62 if i % 2 else -62
            h = (vs, fs) if (i + k) % 3 else (vk, fk)
            sarmasik_yaprak(*h, v, a0 + yan * rnd.uniform(0.5, 1), rnd.uniform(-65, -30), rnd.uniform(0.078, 0.104), rnd.uniform(-20, 20))
    for k in range(26):
        a = math.radians(k * 137.5)
        r = 0.02 + 0.125 * math.sqrt(k / 26)
        h = (vs, fs) if k % 3 else (vk, fk)
        sarmasik_yaprak(*h, (r * math.cos(a), r * math.sin(a), -0.585 + 0.055 * (1 - r / 0.145) + rnd.uniform(-0.008, 0.012)), math.degrees(a) + rnd.uniform(-30, 30), 38 - 60 * r / 0.145, rnd.uniform(0.080, 0.100), rnd.uniform(-20, 20))
    tac.append(mw.raw("yaprak_a", vs, fs, t_yaprak, 40))
    tac.append(mw.raw("yaprak_k", vk, fk, t_yaprak_koyu, 40))
    for o in tac:
        mw.apply_mods(o)
    sigdir(tac, (-0.19, -0.1827), (0.19, 0.1827), -0.60, -1.265)
    return "HangingPlant", p + tac


t_govde = T("T_PalmiyeGovde", rgb(168, 118, 74), "ahsap", rgb(112, 72, 44), puruz=0.9, kabart=0.6, kir=0.35)


@yeni(boy=2048)
def palm():
    rnd = random.Random(12)
    p, tac = [], []
    # Pirinç küp saksı: bilezik, perçinler, dört top ayak
    prof = [(0, 0.052), (0.120, 0.052), (0.160, 0.062), (0.204, 0.120), (0.228, 0.200), (0.234, 0.262), (0.238, 0.268), (0.238, 0.296), (0.232, 0.302), (0.224, 0.350), (0.208, 0.396), (0.204, 0.410), (0.226, 0.418), (0.240, 0.430), (0.242, 0.444), (0.236, 0.456), (0.220, 0.458), (0.206, 0.450), (0.198, 0.420)]
    p.append(mw.spin("saksi", (0, 0, 0), prof, t_pirinc, 36, ang=45))
    for k in range(12):
        a = 2 * math.pi * k / 12
        o = mw.spin("percin", (0.2375 * math.cos(a), 0.2375 * math.sin(a), 0.282), [(0.0100, 0), (0.0080, 0.0045), (0, 0.0060)], t_pirinc, 10, "y")
        o.rotation_euler = (0, 0, a + math.pi / 2)
        p.append(o)
    for k in range(4):
        a = math.pi / 4 + math.pi / 2 * k
        p.append(mw.spin("ayak", (0.142 * math.cos(a), 0.142 * math.sin(a), 0), [(0, 0), (0.022, 0.002), (0.038, 0.018), (0.040, 0.034), (0.030, 0.052), (0.022, 0.062)], t_pirinc, 14, ang=70))
    p.append(mw.spin("toprak", (0, 0, 0), [(0.200, 0.428), (0.10, 0.442), (0, 0.448)], t_toprak, 18, ang=60))
    # Pullu gövde
    kat, N = 9, 14
    for k in range(kat):
        z = 0.440 + 0.084 * k
        r = 0.052 - 0.0022 * k + (0.012 if k == 0 else 0)
        rings = [[(r * a_ * math.cos(q), r * a_ * math.sin(q), z + h) for q in (2 * math.pi * (j + 0.5 * (k % 2)) / N for j in range(N)) for _ in (0,)] for a_, h in ((0.84, 0.0), (0.98, 0.040), (1.16, 0.080))]
        rings.append([(r * (1.20 if j % 2 else 1.02) * math.cos(q), r * (1.20 if j % 2 else 1.02) * math.sin(q), z + (0.100 if j % 2 else 0.082)) for j in range(N) for q in (2 * math.pi * (j + 0.5 * (k % 2)) / N,)])
        rings.append([(r * 0.80 * math.cos(q), r * 0.80 * math.sin(q), z + 0.080) for q in (2 * math.pi * (j + 0.5 * (k % 2)) / N for j in range(N))])
        p.append(halkalar("govde", rings, t_govde, ang=30, caps=(False, False)))
    vs, fs, vk, fk = [], [], [], []
    dal = 13
    for k in range(dal):
        yaw, u = k * 137.5, (k + 0.5) / dal
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        L, a0 = 0.84 - 0.14 * u, 52 + 34 * u
        x, z, pts = 0.012, 1.17, []
        n = 11
        for i in range(n + 1):
            pts.append((x * c, x * s, z))
            a = math.radians(a0 - 112 * (i / n) ** 1.15)
            x, z = x + L / n * math.cos(a), z + L / n * math.sin(a)
        tac.append(mw.rod("damar", pts, [0.0085 - 0.0062 * i / n for i in range(n + 1)], t_yaprak, n=4, caps=False))
        h = (vs, fs) if k % 3 else (vk, fk)
        for i in range(2, n + 1):
            t = i / n
            ll = 0.255 * math.sin(math.pi * (0.18 + 0.74 * t)) + 0.02
            for sd in (-1, 1):
                yaprak(*h, pts[i], yaw + sd * (62 - 34 * t), 16 - 40 * t + rnd.uniform(-6, 6), ll, 0.052, SERIT, 55, 0.25, sd * 20)
        yaprak(*h, pts[-1], yaw, -58, 0.14, 0.038, SERIT, 30, 0.25)
    tac.append(mw.raw("yaprak_a", vs, fs, t_yaprak, 70))
    tac.append(mw.raw("yaprak_k", vk, fk, t_yaprak_koyu, 70))
    for o in tac:
        mw.apply_mods(o)
    sigdir(tac, (-0.6656, -0.6646), (0.691, 0.6718), 1.17, 1.4873)
    return "PalmPlant", p + tac
