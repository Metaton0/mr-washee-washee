# Yeni eşyalar (#194): kedi biblosu, ördekli kilim, püsküllü ayaklı lamba, defterler ve gazete.
# kit_build.py yükler; dokular pisir.py'de tek atlasa pişer. Kedinin tüyleri kodla boyanır (kedi_renk > resim/kedi.png).
t_kilim = resim_mal("kilim", 0.95)
t_kilim_kenar = T("T_KilimKenar", rgb(122, 18, 26), "kumas", rgb(96, 14, 22), puruz=0.95, kabart=0.4)
t_bordo_sacak = T("T_BordoSacak", rgb(134, 24, 34), "kumas", rgb(98, 14, 24), puruz=0.85, kabart=0.4)
t_pile = T("T_PileCizgi", rgb(214, 164, 104), "kumas", rgb(196, 144, 86), puruz=0.9)
abajur = mw.emit("Kit_EmitAbajur", (1.0, 0.74, 0.42), 1.1)
t_defter_yesil = T("T_DefterYesil", rgb(48, 78, 66), "tas", rgb(62, 92, 76), puruz=0.6, olcek=6, kabart=0.25, kenar=0.45, kenar_renk=rgb(168, 146, 104), kir=0.25)
t_defter_bez = T("T_DefterBez", rgb(156, 48, 48), "kumas", rgb(132, 36, 38), puruz=0.85, kabart=0.5, kenar=0.25, kenar_renk=rgb(196, 104, 92))
t_defter_kose = T("T_DefterKose", rgb(134, 74, 44), "tas", rgb(112, 58, 34), puruz=0.5, kabart=0.2, kenar=0.35, kenar_renk=rgb(186, 126, 84))
t_sayfa = T("T_Sayfa", rgb(236, 214, 172), "cizgi", rgb(212, 184, 138), puruz=0.95, olcek=1.0)
t_sayfa_duz = T("T_SayfaDuz", rgb(246, 230, 198), "kumas", rgb(238, 220, 186), puruz=0.95)
t_serit = T("T_Serit", rgb(196, 44, 44), "kumas", rgb(168, 32, 36), puruz=0.7, kabart=0.3)
t_not_sari = T("T_NotSari", rgb(226, 160, 44), "tas", rgb(210, 142, 34), puruz=0.55, olcek=6, kabart=0.25, kenar=0.35, kenar_renk=rgb(246, 206, 120), kir=0.15)
t_lastik_yesil = T("T_LastikYesil", rgb(40, 72, 54), "kumas", rgb(28, 54, 40), puruz=0.8, kabart=0.4)
t_kalem_ahsap = T("T_KalemAhsap", rgb(232, 186, 130), "ahsap", rgb(206, 154, 98), puruz=0.7)
t_kalem_uc = T("T_KalemUc", rgb(44, 44, 48), puruz=0.35)
t_silgi = T("T_Silgi", rgb(226, 128, 122), puruz=0.9, kenar=0.3)
t_defter_ic = resim_mal("defter_sayfa", 0.95)
t_gazete = resim_mal("gazete", 0.95)
t_gazete_kagit = T("T_GazeteKagit", rgb(226, 216, 198), "kumas", rgb(212, 200, 180), puruz=0.95, kabart=0.1)
t_kedi_burun = T("T_KediBurun", rgb(226, 128, 122), puruz=0.45)
t_kedi_agiz = T("T_KediAgiz", rgb(122, 66, 52), puruz=0.8)
t_kedi_biyik = T("T_KediBiyik", rgb(250, 244, 232), puruz=0.6)
t_kedi_goz = T("T_KediGoz", rgb(150, 164, 60), "duz", puruz=0.12, kir=0.0)
t_kedi_gozbebek = T("T_KediGozbebek", rgb(14, 14, 14), puruz=0.10, kir=0.0)
t_kedi_parilti = T("T_KediParilti", rgb(255, 255, 255), puruz=0.2, kir=0.0)
t_tasma = T("T_Tasma", rgb(52, 84, 118), "tas", rgb(42, 70, 102), puruz=0.6, kabart=0.2, kenar=0.35, kenar_renk=rgb(118, 146, 172))


# --- 49: kedi ---
def gurultu3(P, seed=0):
    """Numpy değer gürültüsü, 0..1."""
    i = np.floor(P).astype(np.int64)
    f = P - i
    f = f * f * (3 - 2 * f)
    def h(d):
        q = i + np.array(d)
        n = (q[..., 0] * 374761393 + q[..., 1] * 668265263 + q[..., 2] * 2147483647 + seed * 1274126177) & 0xFFFFFFFF
        n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
        return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0
    t = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (f[..., 0] if a else 1 - f[..., 0]) * (f[..., 1] if b else 1 - f[..., 1]) * (f[..., 2] if c else 1 - f[..., 2])
                t = t + w * h((a, b, c))
    return t


def yumusak(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def kedi_renk(P, N):
    """Yüzey noktasına tekir rengi: turuncu zemin, koyu şerit, krem ağız, göğüs, karın ve patiler."""
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    tur, koyu, krem = np.array([0.875, 0.500, 0.200]), np.array([0.690, 0.310, 0.100]), np.array([0.985, 0.925, 0.835])
    g = gurultu3(P * 38, 1) - 0.5
    g2 = gurultu3(P * 110, 2) - 0.5
    kuyruk = yumusak(0.088, 0.104, y) * yumusak(0.165, 0.185, z) + yumusak(0.250, 0.262, z) * yumusak(0.050, 0.060, y)
    kuyruk = np.clip(kuyruk, 0, 1)
    bas = yumusak(-0.022, -0.040, y) * yumusak(0.176, 0.190, z) * (1 - kuyruk)
    # Gövde şeritleri yanlarda dikey, sırtta birleşir
    s = np.sin((y + 0.25 * (z - 0.12) ** 2 * 10 + g * 0.012) * 2 * np.pi / 0.031)
    ser = yumusak(0.10, 0.55, s) * yumusak(0.075, 0.115, z + g * 0.02)
    # Bacak halkaları
    sb = np.sin((z + g * 0.008) * 2 * np.pi / 0.024)
    ser = np.maximum(ser * 0.95, yumusak(0.3, 0.7, sb) * yumusak(0.052, 0.062, z) * yumusak(0.110, 0.095, z))
    # Kuyruk halkaları
    sk = np.sin((z + 0.35 * y + g * 0.006) * 2 * np.pi / 0.030)
    ser = ser * (1 - kuyruk) + yumusak(0.05, 0.5, sk) * kuyruk
    # Baş: alında üç çizgi, yanaklarda iki kavis
    al = yumusak(0.0052, 0.0030, np.abs(np.abs(x) - 0.017 - 0.10 * (z - 0.25))) * yumusak(0.250, 0.258, z) + yumusak(0.0034, 0.0018, np.abs(x)) * yumusak(0.262, 0.268, z)
    ya = yumusak(0.2, 0.7, np.sin((z - 0.45 * np.abs(x) + g * 0.008) * 2 * np.pi / 0.026)) * yumusak(0.050, 0.060, np.abs(x)) * yumusak(-0.100, -0.070, y)
    ense = yumusak(0.1, 0.6, np.sin((y + g * 0.01) * 2 * np.pi / 0.026)) * yumusak(-0.075, -0.060, y)
    ser = ser * (1 - bas) + np.clip(al * yumusak(-0.03, -0.05, y) + ya + ense, 0, 1) * bas
    c = tur + (koyu - tur) * np.clip(ser, 0, 1)[:, None] * 0.92
    # Krem alanlar
    k = np.zeros(len(P))
    on = yumusak(-0.060, -0.085, y)
    ax = np.abs(x)
    agiz = yumusak(0.052, 0.040, np.sqrt(ax ** 2 + ((z - 0.200) * 1.25) ** 2) + g * 0.012) * on
    alev = yumusak(0.0105, 0.0065, ax - 0.10 * np.maximum(0.245 - z, 0) + g * 0.004 + np.maximum(z - 0.236, 0) * 0.32) * yumusak(0.272, 0.262, z) * on
    cene = yumusak(0.200, 0.186, z + g * 0.012) * yumusak(-0.035, -0.055, y) * (z > 0.15)
    gogus = yumusak(0.050, 0.036, ax + g * 0.020) * yumusak(-0.055, -0.078, y) * yumusak(0.215, 0.195, z)
    karin = yumusak(0.080, 0.064, z + g * 0.022)
    bacak = yumusak(0.068, 0.050, z + g * 0.022)
    popo = yumusak(0.030, 0.018, ax + g * 0.012) * yumusak(0.105, 0.120, y) * yumusak(0.150, 0.130, z)
    uc = kuyruk * yumusak(0.284, 0.293, z + g * 0.010)
    kas = yumusak(0.0070, 0.0040, np.sqrt(((ax - 0.026) * 0.8) ** 2 + (z - 0.256) ** 2)) * on * 0.8
    for q in (agiz, alev, cene, gogus, karin, bacak, popo, uc, kas):
        k = np.maximum(k, q)
    c = c + (krem - c) * k[:, None]
    # Kulak içi pembe
    ic = yumusak(0.262, 0.270, z) * yumusak(-0.35, -0.7, N[:, 1]) * yumusak(0.024, 0.030, ax) * bas
    c = c + (np.array([0.93, 0.66, 0.58]) - c) * np.clip(ic, 0, 1)[:, None] * 0.9
    # Tüy: gövdede boyuna, bacakta ve başta aşağı akan ince çizgiler
    e1 = np.stack([x * 420, y * 95, z * 420], 1)
    e2 = np.stack([x * 420, y * 420, z * 95], 1)
    w = np.clip(yumusak(0.085, 0.06, z) + kuyruk + bas * 0.5, 0, 1)
    t = (gurultu3(e1, 5) * (1 - w) + gurultu3(e2, 6) * w) - 0.5
    return np.clip(c * (1 + 0.30 * t + 0.10 * g2)[:, None], 0, 1)


def yuzey_boya(o, renk_fn, ad, boy=1024):
    """Modeli açar, her pikselin 3B yerini bulup rengini hesaplar ve resim/<ad>.png yazar (UV korunur)."""
    me = o.data
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name="UVMap")
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.012)
    bpy.ops.object.mode_set(mode="OBJECT")
    me = o.data
    me.calc_loop_triangles()
    uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2) * boy
    co = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    no = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get("normal", no); no = no.reshape(-1, 3)
    X, Q, R = [], [], []
    for t in me.loop_triangles:
        a, b, c = uv[list(t.loops)]
        x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 2
        x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 2
        gx, gy = np.meshgrid(np.arange(max(0, x0), min(boy, x1)), np.arange(max(0, y0), min(boy, y1)))
        gx, gy = gx.ravel(), gy.ravel()
        D = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(D) < 1e-9 or not len(gx):
            continue
        px, py = gx + 0.5 - a[0], gy + 0.5 - a[1]
        v = (px * (c[1] - a[1]) - (c[0] - a[0]) * py) / D
        w = ((b[0] - a[0]) * py - px * (b[1] - a[1])) / D
        dis = np.maximum(np.maximum(-v, -w), v + w - 1)
        m = dis < 2.5 / max(1.0, math.sqrt(abs(D)))
        if not m.any():
            continue
        v, w = np.clip(v[m], 0, 1), np.clip(w[m], 0, 1)
        P, N = co[list(t.vertices)], no[list(t.vertices)]
        u = (1 - v - w)
        X.append(np.stack([gy[m] * boy + gx[m], dis[m] > 0], 1))
        Q.append(u[:, None] * P[0] + v[:, None] * P[1] + w[:, None] * P[2])
        R.append(u[:, None] * N[0] + v[:, None] * N[1] + w[:, None] * N[2])
    X, Q, R = np.concatenate(X), np.concatenate(Q), np.concatenate(R)
    s = np.argsort(-X[:, 1], kind="stable")
    im = np.ones((boy * boy, 4), np.float32)
    im[:, :3] = (0.86, 0.50, 0.22)
    im[X[s, 0], :3] = renk_fn(Q[s], R[s])
    _png(os.path.join(HERE, "resim", ad + ".png"), im.reshape(boy, boy, 4))
    me.attributes.new("uvkeep", "INT", "FACE").data.foreach_set("value", [1] * len(me.polygons))
    return resim_mal(ad, 0.85)


def birlesik(parcalar, voksel, tur, guc=0.5):
    """Parçaları tek kabuğa kaynatıp yumuşatır."""
    bpy.context.view_layer.update()
    for o in parcalar:
        if o.modifiers:
            mw.apply_mods(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in parcalar:
        o.select_set(True)
    o = parcalar[0]
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.join()
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    r = o.modifiers.new("R", "REMESH")
    r.mode, r.voxel_size = "VOXEL", voksel
    s = o.modifiers.new("S", "SMOOTH")
    s.factor, s.iterations = guc, tur
    mw.apply_mods(o)
    return o


def elips(c, r, rot=(0, 0, 0), segs=24):
    o = mw.sphere("k", (0, 0, 0), tuple(2 * q for q in r), None, segs)
    o.rotation_euler = [math.radians(a) for a in rot]
    o.location = c
    return o


@yeni(boy=1024)
def shop_cat():
    # Mekan kedisi biblosu: turuncu tekir, krem ağız ve patiler, mavi tasma, pirinç çıngırak, kalkık kuyruk, kulakta çentik.
    b = [elips((0, -0.050, 0.120), (0.078, 0.060, 0.072)), elips((0, 0.015, 0.115), (0.086, 0.082, 0.067)), elips((0, 0.066, 0.122), (0.082, 0.058, 0.070)), elips((0, -0.046, 0.178), (0.056, 0.048, 0.030))]
    for sx in (-1, 1):
        b += [elips((sx * 0.040, -0.052, 0.062), (0.027, 0.028, 0.062)), elips((sx * 0.041, 0.072, 0.070), (0.032, 0.038, 0.066)), elips((sx * 0.040, 0.076, 0.030), (0.024, 0.026, 0.032))]
    g = birlesik(b, 0.0045, 16)
    h = [elips((0, -0.054, 0.224), (0.073, 0.060, 0.055))]
    for sx in (-1, 1):
        h += [elips((sx * 0.032, -0.066, 0.206), (0.044, 0.044, 0.038)), elips((sx * 0.0135, -0.108, 0.206), (0.019, 0.016, 0.0145)),
              elips((sx * 0.040, -0.066, 0.015), (0.027, 0.033, 0.0165)), elips((sx * 0.040, 0.058, 0.015), (0.026, 0.033, 0.0165))]
        for k in (-1, 0, 1):
            h += [elips((sx * 0.040 + k * 0.0155, -0.092 + abs(k) * 0.004, 0.0125), (0.0092, 0.012, 0.0120), segs=12), elips((sx * 0.040 + k * 0.0150, 0.032 + abs(k) * 0.004, 0.0120), (0.0090, 0.012, 0.0115), segs=12)]
    h += [elips((0, -0.104, 0.193), (0.017, 0.014, 0.011))]
    kuy = mw.rod("kuyruk", [(0, 0.095, 0.150), (0, 0.116, 0.176), (0, 0.128, 0.208), (0, 0.126, 0.244), (0, 0.112, 0.276), (0, 0.094, 0.296)], [0.020, 0.0215, 0.022, 0.022, 0.0225, 0.0210], None, n=16, sub=4)
    g = birlesik([g] + h + [kuy, elips((0, 0.093, 0.298), (0.021, 0.021, 0.021))], 0.0032, 6)
    # Kulaklar: içi oyuk üçgen; sağdakinde küçük çentik
    ku = []
    for sx in (-1, 1):
        vs, fs = [], []
        n, m = 13, 8
        for yuz in (0, 1):
            for i in range(m):
                t = i / (m - 1)
                for j in range(n):
                    a = 2 * j / (n - 1) - 1
                    w = 0.027 * (1 - t) ** 0.72 + 0.0040
                    q = a * w
                    oy = (1 - a * a) * (1 - t * 0.6)
                    X_ = sx * (0.043 + 0.012 * t) + q
                    Z_ = 0.250 + 0.053 * t - 0.012 * (1 - t) * a * sx
                    Y_ = -0.050 + 0.006 * t + (-0.0070 if yuz else 0.0070) + 0.0155 * oy - 0.004
                    if sx > 0 and a > 0.1 and 0.55 < t < 0.8:
                        X_ -= 0.0065 * (a - 0.1)
                    vs.append((X_, Y_, Z_))
        N = n * m
        for i in range(m - 1):
            for j in range(n - 1):
                q = i * n + j
                fs += [(q, q + 1, q + n + 1, q + n), (N + q, N + q + n, N + q + n + 1, N + q + 1)]
        kenar = [j for j in range(n)] + [i * n + n - 1 for i in range(1, m)] + [(m - 1) * n + j for j in range(n - 2, -1, -1)] + [i * n for i in range(m - 2, 0, -1)]
        for a, c in zip(kenar, kenar[1:] + kenar[:1]):
            fs.append((a, N + a, N + c, c))
        ku.append(mw.raw("kulak", vs, fs, None, 60, fix=True))
    g = birlesik([g] + ku, 0.0020, 7)
    d = g.modifiers.new("D", "DECIMATE")
    d.ratio = 7000 / max(1, sum(len(q.vertices) - 2 for q in g.data.polygons))
    mw.apply_mods(g)
    g.name = "kedi"
    m = yuzey_boya(g, kedi_renk, "kedi")
    g.data.materials.clear()
    g.data.materials.append(m)
    mw.soft(g, 180)
    p = [g]
    bvh = BVHTree.FromPolygons([v.co for v in g.data.vertices], [tuple(q.vertices) for q in g.data.polygons])
    print("KEDI", len(g.data.polygons), [round(q, 3) for v in g.bound_box for q in v][:3], [round(q, 3) for q in g.bound_box[6]])
    def on(x, z, d=0.0):
        q, n, _, _ = bvh.ray_cast(Vector((x, -0.4, z)), Vector((0, 1, 0)))
        return q + n * d
    for sx in (-1, 1):
        c = on(sx * 0.0270, 0.232)
        nr = Vector((sx * 0.30, -1, 0.02)).normalized()
        e = c - nr * 0.0065
        p.append(mw.sphere("goz", tuple(e), (0.0250, 0.0200, 0.0250), t_kedi_goz, segs=16))
        rot = (0, 0, math.degrees(math.atan2(nr.x, -nr.y)))
        f = e + nr * 0.0072
        p.append(mw.sphere("gozbebek", tuple(f), (0.0145, 0.0072, 0.0165), t_kedi_gozbebek, segs=14))
        p[-1].rotation_euler = [math.radians(a) for a in rot]
        p.append(mw.sphere("parilti", tuple(e + nr * 0.0098 + Vector((-0.0032, 0, 0.0042))), (0.0042, 0.0030, 0.0042), t_kedi_parilti, segs=8))
        # Göz kapağı çizgisi
        yol = []
        for k in range(9):
            a = math.pi * (0.04 + 0.92 * k / 8)
            yol.append(on(c.x + 0.0132 * math.cos(a), 0.2318 + 0.0128 * math.sin(a), 0.0002))
        p.append(mw.rod("kapak", yol, 0.0013, t_kedi_agiz, n=5))
        # Ağız
        yol = [on(sx * a, z, 0.0002) for a, z in ((0.0, 0.2010), (0.006, 0.1965), (0.013, 0.1955), (0.020, 0.1985), (0.025, 0.2040))]
        p.append(mw.rod("agiz", yol, [0.0011, 0.0012, 0.0012, 0.0011, 0.0006], t_kedi_agiz, n=5, sub=2))
        for k in range(3):
            a = on(sx * 0.020, 0.2065 - 0.0050 * k, -0.001)
            p.append(mw.rod("biyik", [a, a + Vector((sx * 0.028, -0.008, 0.006 - 0.005 * k)), a + Vector((sx * 0.056, -0.004, 0.009 - 0.010 * k))], [0.00075, 0.0006, 0.00025], t_kedi_biyik, n=3, sub=2))
    b_ = on(0, 0.2165)
    p.append(mw.sphere("burun", (0, b_.y + 0.0010, 0.2165), (0.0145, 0.0095, 0.0092), t_kedi_burun, segs=12))
    p.append(mw.rod("agiz_orta", [on(0, 0.2125, 0.0002), on(0, 0.2010, 0.0002)], 0.0011, t_kedi_agiz, n=5))
    # Tasma: boyun çevresinde gövdeye oturan bant
    c0 = Vector((0, -0.044, 0.172))
    ek, eu = Vector((1, 0, 0)), Vector((0, -0.94, -0.34)).normalized()
    nn = ek.cross(eu).normalized()
    nn = nn if nn.z > 0 else -nn
    n = 40
    sat = []
    R_ = []
    for k in range(n):
        a = 2 * math.pi * k / n
        d_ = ek * math.sin(a) + eu * math.cos(a)
        r = max((bvh.ray_cast(c0 + nn * h_ + d_ * 0.2, -d_)[0] - c0 - nn * h_).dot(d_) for h_ in (-0.007, 0, 0.007))
        R_.append(r)
    R_ = [sum(R_[(k + q) % n] for q in (-2, -1, 0, 1, 2)) / 5 + 0.0022 for k in range(n)]
    nok = lambda k, r, h_: c0 + (ek * math.sin(2 * math.pi * k / n) + eu * math.cos(2 * math.pi * k / n)) * (R_[k % n] + r) + nn * h_
    vs = [tuple(nok(k, r, h_)) for k in range(n) for r, h_ in ((-0.004, -0.0085), (0.0008, -0.0085), (0.0020, -0.0070), (0.0020, 0.0070), (0.0008, 0.0085), (-0.004, 0.0085))]
    fs = [(k * 6 + j, k * 6 + j + 1, ((k + 1) % n) * 6 + j + 1, ((k + 1) % n) * 6 + j) for k in range(n) for j in range(5)]
    p.append(mw.raw("tasma", vs, fs, t_tasma, 50, fix=True))
    for h_ in (-0.0060, 0.0060):
        for k in range(n):
            q = [nok(k + a, 0.0024, h_ + b) if a == int(a) else (nok(k, 0.0024, h_ + b) + (nok(k + 1, 0.0024, h_ + b) - nok(k, 0.0024, h_ + b)) * a) for a, b in ((0.2, -0.0006), (0.75, -0.0006), (0.75, 0.0006), (0.2, 0.0006))]
            f = (0, 1, 2, 3)
            nr = (q[1] - q[0]).cross(q[2] - q[0])
            p.append(mw.raw("dikis", [tuple(v) for v in q], [f if nr.dot(q[0] - c0) > 0 else f[::-1]], t_iplik, 60))
    # Toka yanda
    k0 = 10
    o_, dis = nok(k0, 0.0036, 0), (nok(k0, 1, 0) - nok(k0, 0, 0)).normalized()
    boyu = (nok(k0 + 1, 0, 0) - nok(k0 - 1, 0, 0)).normalized()
    q = [o_ + boyu * a + nn * b for a, b in ((-0.010, -0.0115), (0.010, -0.0115), (0.010, 0.0115), (-0.010, 0.0115))]
    p.append(mw.rod("toka", q, 0.0018, t_pirinc, n=6, closed=True))
    p.append(mw.rod("dil", [o_ - boyu * 0.010, o_ + boyu * 0.012 + dis * 0.001], 0.0013, t_pirinc, n=5))
    # Çıngırak
    z_ = nok(0, 0.0030, -0.004)
    c = z_ + Vector((0, -0.006, -0.018))
    p.append(mw.torus("halka", tuple(z_ + Vector((0, -0.003, -0.002))), 0.0052, 0.0014, t_pirinc, rot=(0, 90, 0)))
    p.append(mw.sphere("cingirak", tuple(c), (0.0270, 0.0270, 0.0260), t_pirinc, segs=18))
    p.append(mw.torus("kusak", tuple(c), 0.0136, 0.0015, t_pirinc))
    p.append(mw.sphere("delik", tuple(c + Vector((0, -0.0106, -0.0050))), (0.0060, 0.0050, 0.0060), t_kedi_gozbebek, segs=10))
    p.append(mw.cb("yarik", tuple(c + Vector((0, -0.0085, -0.0100))), (0.0020, 0.0080, 0.0060), t_kedi_gozbebek, 0))
    return "Shop_Cat", p


# --- 50: kilim ---
@yeni(boy=2048)
def decor_rug():
    # 2,0 × 1,4 m; saçak kısa kenarlarda. 10 mm kalınlık, kenarı pahlı: ayak takılmaz.
    W, D, H = 1.88, 1.40, 0.010
    p = []
    vs = [(-W / 2 + 0.006, -D / 2 + 0.006, H), (W / 2 - 0.006, -D / 2 + 0.006, H), (W / 2 - 0.006, D / 2 - 0.006, H), (-W / 2 + 0.006, D / 2 - 0.006, H)]
    p.append(mw.raw("yuz", vs, [(0, 1, 2, 3)], t_kilim, 30, uv=[(0, 0), (1, 0), (1, 1), (0, 1)]))
    p.append(mw.sweep("kenar", mw.mitre([(-W / 2, -D / 2), (W / 2, -D / 2), (W / 2, D / 2), (-W / 2, D / 2)]), [(0.0, 0.001), (0.0, 0.007), (-0.003, H), (-0.006, H)], t_kilim_kenar, ang=60))
    rnd = random.Random(4)
    n = 62
    for sx in (-1, 1):
        for k in range(n):
            y = -D / 2 + D * (k + 0.5) / n
            a, L = rnd.uniform(-0.004, 0.004), rnd.uniform(0.050, 0.060)
            x = sx * W / 2
            t = 0.0088
            q = [(x, y - t * 0.55), (x + sx * L * 0.30, y - t * 0.42 + a * 0.3), (x + sx * L, y - t * 0.85 + a), (x + sx * L, y + t * 0.85 + a), (x + sx * L * 0.30, y + t * 0.42 + a * 0.3), (x, y + t * 0.55)]
            p.append(mw.raw("sacak", [(u, v, 0.0062 if i in (0, 5, 1, 4) else 0.0035) for i, (u, v) in enumerate(q)], [(0, 1, 4, 5) if sx > 0 else (5, 4, 1, 0), (1, 2, 3, 4) if sx > 0 else (4, 3, 2, 1)], t_sacak, 80))
            p.append(mw.sphere("dugum", (x + sx * L * 0.28, y + a * 0.3, 0.0058), (0.011, 0.0135, 0.0100), t_sacak, segs=6))
    return "Decor_Rug", p


# --- 51: ayaklı lamba ---
@yeni(boy=1024)
def decor_lamp():
    # Ahşap kaide, pirinç kuşak ve top ayak, boğumlu direk, pileli abajur, bordo şerit, saçak, çekme zinciri. Işık kaynağı yok.
    p = []
    p.append(mw.spin("kaide", (0, 0, 0), [(0.0, 0.030), (0.186, 0.030), (0.196, 0.036), (0.198, 0.048), (0.192, 0.056), (0.190, 0.060)], t_maun, 40, ang=50))
    p.append(mw.spin("kusak", (0, 0, 0), [(0.190, 0.058), (0.199, 0.060), (0.200, 0.066), (0.200, 0.100), (0.199, 0.106), (0.190, 0.108)], t_pirinc_antik, 40, ang=50))
    p.append(mw.spin("kaide_ust", (0, 0, 0), [(0.190, 0.106), (0.194, 0.112), (0.190, 0.124), (0.176, 0.132), (0.164, 0.134), (0.160, 0.142), (0.146, 0.156), (0.110, 0.164), (0.0, 0.166)], t_maun, 40, ang=45))
    for k in range(8):
        a = math.radians(45 * k + 22.5)
        p.append(mw.sphere("percin", (0.2005 * math.cos(a), 0.2005 * math.sin(a), 0.083), (0.013, 0.013, 0.013), t_pirinc, segs=8))
    for k in range(4):
        a = math.radians(90 * k + 45)
        p.append(mw.sphere("ayak", (0.152 * math.cos(a), 0.152 * math.sin(a), 0.018), (0.040, 0.040, 0.036), t_pirinc_antik, segs=14))
    prof = [(0.064, 0.162), (0.066, 0.170), (0.056, 0.180), (0.040, 0.190), (0.028, 0.206), (0.020, 0.226), (0.018, 0.252), (0.024, 0.258), (0.024, 0.266), (0.017, 0.272), (0.018, 0.284), (0.030, 0.304), (0.036, 0.330), (0.033, 0.356), (0.022, 0.378), (0.018, 0.386), (0.030, 0.392), (0.030, 0.402), (0.020, 0.408), (0.0165, 0.424), (0.024, 0.436), (0.024, 0.446), (0.0165, 0.456), (0.0145, 0.476), (0.0135, 0.980), (0.0135, 0.988), (0.020, 0.992), (0.024, 1.000), (0.020, 1.008), (0.0155, 1.014), (0.0155, 1.034), (0.026, 1.044), (0.028, 1.054), (0.022, 1.066), (0.014, 1.072), (0.012, 1.500)]
    p.append(mw.spin("direk", (0, 0, 0), prof, t_pirinc_antik, 20, ang=40))
    # Abajur: pileli çan
    say, n = 24, 96
    kes = [(0.236, 1.150), (0.228, 1.170), (0.205, 1.220), (0.178, 1.285), (0.152, 1.350), (0.130, 1.410), (0.114, 1.465), (0.106, 1.495)]
    def cember(r, z, e):
        return [((r * (1 + e * (0.5 + 0.5 * math.cos(2 * math.pi * say * k / n)))) * math.cos(2 * math.pi * k / n), (r * (1 + e * (0.5 + 0.5 * math.cos(2 * math.pi * say * k / n)))) * math.sin(2 * math.pi * k / n), z) for k in range(n)]
    kumas = lambda ad, d, ters: mw.raw(ad, [v for r, z in kes for v in cember(r - d, z, 0.030)], [((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) if not ters else ((i + 1) * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n, i * n + j)) for i in range(len(kes) - 1) for j in range(n)], abajur, 70)
    p += [kumas("abajur", 0, False), kumas("abajur_ic", 0.003, True)]
    for k in range(say):
        a = 2 * math.pi * (k + 0.5) / say
        p.append(mw.rod("pile", [((r + 0.0004) * math.cos(a), (r + 0.0004) * math.sin(a), z) for r, z in kes], 0.0017, t_pile, n=3, caps=False))
    for r, z, w, kk in ((0.2435, 1.152, 0.0125, 40), (0.110, 1.496, 0.0085, 24)):
        for f in (0, 1):  # burma kordon
            p.append(mw.rod("kordon", [((r + 0.0035 * math.cos(q * 1.9 + f * math.pi)) * math.cos(2 * math.pi * q / (kk * 2)), (r + 0.0035 * math.cos(q * 1.9 + f * math.pi)) * math.sin(2 * math.pi * q / (kk * 2)), z + w * 0.45 * math.sin(q * 1.9 + f * math.pi)) for q in range(kk * 2)], w * 0.52, t_bordo_sacak, n=5, closed=True))
    p.append(mw.spin("bant", (0, 0, 0), [(0.238, 1.118), (0.2405, 1.120), (0.2405, 1.144), (0.236, 1.148)], t_bordo_sacak, 48, ang=60))
    p.append(mw.spin("bant_ic", (0, 0, 0), [(0.233, 1.150), (0.235, 1.118)], t_bordo_sacak, 48, ang=60))
    m = 88
    for k in range(m):
        a = 2 * math.pi * k / m
        c, s_ = math.cos(a), math.sin(a)
        r = 0.2375
        b = 0.0062
        L = 0.052 + 0.005 * (k % 2)
        P_ = lambda rr_, t, z: (rr_ * c - t * s_, rr_ * s_ + t * c, z)
        vs = [P_(r + 0.003, -b, 1.121), P_(r + 0.003, b, 1.121), P_(r - 0.004, 0, 1.121), P_(r + 0.004, -b, 1.121 - L), P_(r + 0.004, b, 1.121 - L), P_(r - 0.005, 0, 1.121 - L)]
        p.append(mw.raw("sacak", vs, [(0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0), (5, 4, 3)], t_bordo_sacak, 40, fix=True))
    # Üst kapak ve topuz
    p.append(mw.spin("ust", (0, 0, 0), [(0.012, 1.485), (0.104, 1.490), (0.104, 1.494), (0.030, 1.500), (0.026, 1.506), (0.026, 1.514), (0.014, 1.520), (0.012, 1.530), (0.022, 1.544), (0.024, 1.556), (0.017, 1.568), (0.009, 1.573), (0.010, 1.578), (0.0125, 1.586), (0.009, 1.596), (0, 1.600)], t_pirinc_antik, 18, ang=45))
    # Çekme zinciri
    for k in range(17):
        p.append(mw.sphere("boncuk", (0.082, 0, 1.140 - 0.0125 * k), (0.0068, 0.0068, 0.0080), t_pirinc, segs=6))
    p.append(mw.rod("tel", [(0.082, 0, 1.180), (0.082, 0, 0.935)], 0.0012, t_pirinc, n=3))
    p.append(mw.sphere("zincir_top", (0.082, 0, 0.930), (0.020, 0.020, 0.022), t_pirinc, segs=12))
    return "Decor_Lamp", butce(p, 9500)


# --- 52: defterler, kalem, gazete ---
def sayfa_blok(p, w, d, h, z, x=0.0, sirt=-1):
    """Sayfa yığını: üç yanında ince kâğıt çizgisi."""
    o = mw.cb("sayfa", (x, 0, z + h / 2), (w, d, h), t_sayfa, 0)
    me = o.data
    lay = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    for q in me.polygons:
        for li in q.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            lay.data[li].uv = (v.z / 0.0052, 0)
    if "uvkeep" not in me.attributes:
        me.attributes.new("uvkeep", "INT", "FACE")
    me.attributes["uvkeep"].data.foreach_set("value", [1] * len(me.polygons))
    p.append(o)


def serit(p, x, y, z, w=0.014, L=0.040):
    """Defterin altından sarkan ayraç kurdele; ucu çatallı."""
    q = [(x - w / 2, y, z), (x + w / 2, y, z), (x + w / 2, y - L * 0.5, z - 0.35 * z), (x + w / 2, y - L, 0.0016), (x, y - L * 0.80, 0.0030), (x - w / 2, y - L, 0.0016), (x - w / 2, y - L * 0.5, z - 0.35 * z)]
    f = [(6, 2, 1, 0), (6, 4, 2), (4, 3, 2), (6, 5, 4)]
    p.append(mw.raw("kurdele", q + [(a, b, c - 0.0010) for a, b, c in q], f + [tuple(i + 7 for i in t[::-1]) for t in f], t_serit, 60, fix=False))


def kose_deri(p, X, Y, sx, sy, z, s=0.042):
    pts = [(X, Y), (X - sx * s, Y), (X, Y - sy * s)]
    ccw = (pts[1][0] - pts[0][0]) * (pts[2][1] - pts[0][1]) - (pts[1][1] - pts[0][1]) * (pts[2][0] - pts[0][0]) > 0
    pts = pts if ccw else pts[::-1]
    p.append(mw.slab("kose", pts, 0.0016, t_defter_kose, 0.0006, loc=(0, 0, z)))
    p.append(mw.sphere("civi", (X - sx * s * 0.28, Y - sy * s * 0.28, z + 0.0018), (0.0085, 0.0085, 0.0050), t_pirinc, segs=10))
    a, b = (X - sx * (s - 0.006), Y - sy * 0.004), (X - sx * 0.004, Y - sy * (s - 0.006))
    dikis(p, [(a[0], a[1], z + 0.0016), (b[0], b[1], z + 0.0016)], (0, 0, 1), t_iplik, L=0.0045, bos=0.0030, w=0.0010, h=0.0003)


@yeni(boy=1024)
def ledger_closed():
    # Kalın muhasebe defteri: yeşil kapak, kırmızı bez sırt, deri köşe, pirinç çivi, kurdele. 0,20 × 0,27 × 0,055 m
    p, W, D, H = [], 0.200, 0.270, 0.055
    for z in (0.0, H - 0.005):
        p.append(mw.cb("kapak", (0.004, 0, z + 0.0025), (W - 0.008, D, 0.005), t_defter_yesil, 0.0014))
    sayfa_blok(p, W - 0.022, D - 0.012, H - 0.010, 0.005, 0.003)
    # Sırt: yuvarlak, üç boğumlu
    n = 10
    kes = [(-W / 2 + 0.046, 0.0)] + [(-W / 2 + 0.004 - 0.012 * math.sin(math.pi * k / n), H / 2 - (H / 2 + 0.0012) * math.cos(math.pi * k / n)) for k in range(n + 1)] + [(-W / 2 + 0.046, H + 0.0012)]
    ys = [-D / 2 - 0.0006, -D / 2 + 0.04, -D / 2 + 0.044, -D / 2 + 0.054, -D / 2 + 0.058, -0.007, -0.003, 0.007, 0.011, D / 2 - 0.058, D / 2 - 0.054, D / 2 - 0.044, D / 2 - 0.040, D / 2 + 0.0006]
    bo = {2, 3, 6, 7, 10, 11}
    vs = [((x - (0.0030 if i in bo and 0 < j < len(kes) - 1 else 0)), y, z + (0.0014 if i in bo and j >= len(kes) - 2 else 0)) for i, y in enumerate(ys) for j, (x, z) in enumerate(kes)]
    c = len(kes)
    p.append(mw.raw("sirt", vs, [(i * c + j, i * c + j + 1, (i + 1) * c + j + 1, (i + 1) * c + j) for i in range(len(ys) - 1) for j in range(c - 1)], t_defter_bez, 50, fix=False))
    dikis(p, [(-W / 2 + 0.041, -D / 2 + 0.006, H + 0.0013), (-W / 2 + 0.041, D / 2 - 0.006, H + 0.0013)], (0, 0, 1), t_iplik, L=0.0060, bos=0.0040, w=0.0012, h=0.0004)
    for y in (-D / 2 + 0.036, -D / 2 + 0.062, D / 2 - 0.062, D / 2 - 0.036):
        dikis(p, [(-W / 2 + 0.006, y, H + 0.0013), (-W / 2 + 0.040, y, H + 0.0013)], (0, 0, 1), t_iplik, L=0.0050, bos=0.0035, w=0.0011, h=0.0004)
    for sy in (-1, 1):
        kose_deri(p, W / 2 + 0.0008, sy * (D / 2 + 0.0008), 1, sy, H)
        p.append(mw.cb("kose_yan", (W / 2 - 0.018, sy * (D / 2 + 0.0002), H - 0.0025), (0.038, 0.0016, 0.0056), t_defter_kose, 0))
        p.append(mw.cb("kose_yan", (W / 2 + 0.0002, sy * (D / 2 - 0.018), H - 0.0025), (0.0016, 0.038, 0.0056), t_defter_kose, 0))
    serit(p, -0.030, -D / 2 + 0.004, 0.012)
    return "Ledger_Closed", p


@yeni(boy=1024)
def ledger_open():
    # Açık muhasebe defteri: çizgili iki sayfa, yeşil kapak, deri köşe, kurdele. 0,42 × 0,27 × 0,035 m
    p, W, D = [], 0.420, 0.270
    p.append(mw.cb("kapak", (0, 0, 0.0025), (W, D, 0.005), t_defter_yesil, 0.0014))
    p.append(mw.cb("sirt", (0, 0, 0.0027), (0.050, D + 0.001, 0.0058), t_defter_bez, 0.0014))
    n = 14
    w = W / 2 - 0.010
    yuk = lambda t: 0.0062 + 0.026 * (1 - (1 - min(1, t / 0.30)) ** 2.2) * (1 - 0.30 * max(0, (t - 0.30) / 0.70) ** 1.5)
    d = D - 0.014
    vs, fs, uv = [], [], []
    for sx in (-1, 1):
        b = len(vs)
        ts = [0.0, 0.03, 0.07, 0.12, 0.18, 0.25, 0.33, 0.43, 0.54, 0.66, 0.78, 0.89, 1.0]
        for t in ts:
            vs += [(sx * w * t, -d / 2, yuk(t)), (sx * w * t, d / 2, yuk(t))]
        for i in range(len(ts) - 1):
            q = [(b + 2 * i, 0), (b + 2 * i + 2, 0), (b + 2 * i + 3, 1), (b + 2 * i + 1, 1)]
            q = q if sx > 0 else q[::-1]
            fs.append(tuple(a for a, _ in q))
            uv += [(0.5 + vs[a][0] / (2 * w), v) for a, v in q]
        # Yan yüzler
        yan, yuv = [], []
        vb, yv = [], []
        for y, yn in ((-d / 2, -1), (d / 2, 1)):
            e = len(vb)
            for t in ts:
                vb += [(sx * w * t, y, 0.005), (sx * w * t, y, yuk(t))]
            for i in range(len(ts) - 1):
                q = [e + 2 * i, e + 2 * i + 2, e + 2 * i + 3, e + 2 * i + 1]
                q = q if sx * yn < 0 else q[::-1]
                yan.append(tuple(q))
                yuv += [((vb[a][2] - 0.005) / 0.0052, 0) for a in q]
        e = len(vb)
        vb += [(sx * w, -d / 2, 0.005), (sx * w, d / 2, 0.005), (sx * w, d / 2, yuk(1)), (sx * w, -d / 2, yuk(1))]
        q = [e, e + 1, e + 2, e + 3]
        q = q if sx > 0 else q[::-1]
        yan.append(tuple(q))
        yuv += [((vb[a][2] - 0.005) / 0.0052, 0) for a in q]
        p.append(mw.raw("sayfa_yan", vb, yan, t_sayfa, 60, uv=yuv, weld=False))
    p.append(mw.raw("sayfa", vs, fs, t_defter_ic, 60, uv=uv, weld=False))
    for sx in (-1, 1):
        for sy in (-1, 1):
            kose_deri(p, sx * (W / 2 + 0.0008), sy * (D / 2 + 0.0008), sx, sy, 0.0050, 0.036)
    serit(p, 0.020, -D / 2 + 0.012, 0.018)
    return "Ledger_Open", p


@yeni(boy=512)
def notebook():
    # Sarı not defteri, yeşil lastik, yanında silgili kısa kalem.
    p, W, D, H = [], 0.105, 0.150, 0.024
    for z in (0.0, H - 0.0035):
        p.append(mw.puck("kapak", (0, 0, z), W, D, 0.0035, 0.010, t_not_sari, 0.0012, 4, steps=1, bottom=True))
    p.append(mw.puck("sirt", (-W / 2 + 0.004, 0, 0), 0.009, D, H, 0.004, t_not_sari, 0.0015, 3, steps=1))
    sayfa_blok(p, W - 0.012, D - 0.008, H - 0.007, 0.0035, 0.0015)
    ic = 0.0055
    yol = [(-W / 2 + ic + 0.008, -D / 2 + ic), (W / 2 - ic - 0.004, -D / 2 + ic), (W / 2 - ic, -D / 2 + ic + 0.004), (W / 2 - ic, D / 2 - ic - 0.004), (W / 2 - ic - 0.004, D / 2 - ic), (-W / 2 + ic + 0.008, D / 2 - ic)]
    dikis(p, [(a, b, H + 0.0002) for a, b in yol], (0, 0, 1), t_iplik, L=0.0042, bos=0.0028, w=0.0010, h=0.0003)
    for k in range(3):
        p.append(mw.cb("lastik", (0.026 + 0.0034 * (k - 1), 0, H / 2), (0.0031, D + 0.0024, H + 0.0024), t_lastik_yesil, 0.0006))
    # Kalem, defterin sağında
    par = []
    c = 6
    par.append(mw.spin("govde", (0, 0, 0), [(0.0046, 0.018), (0.0046, 0.088)], t_not_sari, c, ang=30))
    par.append(mw.spin("ahsap", (0, 0, 0), [(0.0015, 0.0055), (0.0046, 0.0185)], t_kalem_ahsap, 12, ang=60))
    par.append(mw.spin("uc", (0, 0, 0), [(0, 0), (0.0016, 0.0058)], t_kalem_uc, 10, ang=60))
    par.append(mw.spin("bilezik", (0, 0, 0), [(0.0046, 0.0875), (0.0051, 0.088), (0.0051, 0.0905), (0.0046, 0.0912), (0.0051, 0.0920), (0.0051, 0.0945), (0.0046, 0.0952), (0.0051, 0.0960), (0.0051, 0.0985), (0.0046, 0.0990)], t_celik, 12, ang=35))
    par.append(mw.spin("silgi", (0, 0, 0), [(0.0045, 0.0985), (0.0046, 0.106), (0.0036, 0.1085), (0, 0.109)], t_silgi, 12, ang=45))
    for o in par:
        o.rotation_euler = (math.radians(90), 0, math.radians(148))
        o.location = (0.066, -0.052, 0.0047)
    p += par
    return "Notebook", p


@yeni(boy=1024)
def newspaper():
    # Katlı gazete: gri satırlar, okunur yazı yok. 0,29 × 0,20 × 0,03 m
    p, W, D = [], 0.290, 0.198
    kat = 5
    for k in range(kat):
        z0 = 0.0052 * k
        e = 0.0022 * ((k * 7) % 3)
        ust = k == kat - 1
        rows = []
        for i in range(9):
            t = i / 8
            x = -W / 2 + 0.004 * k * 0.4 + (W - e) * t
            rows.append([(x, -D / 2 + e * 0.6 + (D - e) * j / 6, z0 + 0.0022 + 0.0016 * math.sin(3.0 * t + 1.3 * j / 6 + k) + 0.0010 * math.sin(7 * t - 2 * j / 6)) for j in range(7)])
        if ust:
            vs = [(x, y, z + 0.0036) for r in rows for x, y, z in r]
            fs, uv = [], []
            for i in range(8):
                for j in range(6):
                    q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                    fs.append(tuple(a * 7 + b for a, b in q))
                    uv += [(a / 8, b / 6) for a, b in q]
            p.append(mw.raw("yuz", vs, fs, t_gazete, 80, uv=uv, weld=False))
        p.append(kabuk("tabaka", rows, t_gazete_kagit, 0.0030, ang=70))
    # Kıvrılan sırt
    n = 8
    H = 0.0052 * kat + 0.002
    for a, b in ((0.0, 0.0), (0.0065, 0.0060)):
        vs = []
        for y in [-D / 2 + a * 0.4 + (D - a * 0.8) * j / 6 for j in range(7)]:
            vs += [(-W / 2 + 0.006 + a - (0.012 - b * 0.6) * math.sin(math.pi * k / n), y, H / 2 - (H / 2 - b * 0.7) * math.cos(math.pi * k / n) + 0.0006 * math.sin(y * 60)) for k in range(n + 1)]
        c = n + 1
        p.append(mw.raw("sirt", vs, [(j * c + k, j * c + k + 1, (j + 1) * c + k + 1, (j + 1) * c + k) for j in range(6) for k in range(n)], t_gazete_kagit, 70, fix=False))
    return "Newspaper", p
