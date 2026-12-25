# E4 (#194): depo ve alarm eşyaları (grup 35-44). kit_e3.py'den sonra aynı ad alanında çalışır.


t_dolap = T("T_DolapYesil", rgb(92, 120, 72), "ahsap", rgb(74, 100, 58), puruz=0.45, kabart=0.35, kenar=0.45, kenar_renk=rgb(186, 156, 104), kir=0.25)
t_dolap_ic = T("T_DolapIc", rgb(66, 82, 52), "ahsap", rgb(52, 66, 40), puruz=0.6, kabart=0.2, kir=0.35)
t_raf = T("T_Raf", rgb(206, 156, 100), "ahsap", rgb(168, 116, 66), puruz=0.45, kabart=0.2, kenar=0.15, kir=0.10)
t_dantel = T("T_DantelKrem", rgb(242, 226, 196), "kumas", rgb(222, 200, 164), puruz=0.95, kabart=0.5, kir=0.12)
t_hasir = T("T_Hasir", rgb(196, 136, 74), "orgu", rgb(130, 78, 36), puruz=0.8, olcek=55, kabart=0.9, kir=0.25)
t_emaye_beyaz = T("T_EmayeBeyaz", rgb(246, 240, 226), puruz=0.20, kenar=0.10, kenar_renk=rgb(120, 110, 100), kir=0.08)
t_tuz, t_tuz_mavi = T("T_Tuz", rgb(248, 246, 240), "tas", rgb(232, 230, 226), puruz=0.95, olcek=30, kabart=0.3), T("T_TuzMavi", rgb(104, 164, 214), "tas", rgb(74, 136, 194), puruz=0.95, olcek=30, kabart=0.3)
t_isik_sizi = T("T_IsikSizi", rgb(240, 106, 62), puruz=0.4, kir=0.0)
t_sardunya = T("T_Sardunya", rgb(226, 48, 98), puruz=0.7, oynak=0.14)


def dantel_kenar(p, x0, x1, y, z, h=0.034, m=None):
    """Raf ucundan sarkan dişli dantel şerit."""
    n = max(4, round((x1 - x0) / 0.040))
    g = (x1 - x0) / n
    vs, fs = [], []
    for i in range(n):
        for k in range(5):
            u = k / 4
            vs += [(x0 + (i + u) * g, y, z), (x0 + (i + u) * g, y - 0.0015, z - h * (0.55 + 0.45 * math.sin(math.pi * u)))]
        b = i * 10
        fs += [(b + 2 * k + 1, b + 2 * k + 3, b + 2 * k + 2, b + 2 * k) for k in range(4)]
    p.append(mw.raw("dantel", vs, fs, m or t_dantel, 60))
    for i in range(n):
        p.append(mw.disc("delik", (x0 + (i + 0.5) * g, y - 0.0026, z - h * 0.62), 0.0058, t_dantel_golge, 6, "y"))


def kavanoz(p, x, y, z, r, h, ic, kapak=None):
    """Kapaklı cam kavanoz, içi dolu."""
    p.append(mw.spin("dolgu", (x, y, z), [(0, 0.003), (r * 0.88, 0.004), (r * 0.90, h * 0.62), (0, h * 0.66)], ic, 14, ang=50))
    p.append(mw.spin("cam", (x, y, z), [(r * 0.90, 0), (r, 0.006), (r, h * 0.78), (r * 0.80, h * 0.88), (r * 0.80, h * 0.92)], glass, 16, ang=60))
    p.append(mw.spin("kapak", (x, y, z), [(r * 0.86, h * 0.89), (r * 0.88, h * 0.90), (r * 0.88, h * 0.97), (r * 0.80, h), (0, h * 1.01)], kapak or t_pirinc, 16, ang=45))


def tencere(p, x, y, z, r, h):
    p.append(mw.spin("tencere", (x, y, z), [(r * 0.94, 0), (r, 0.008), (r, h * 0.72), (r * 1.05, h * 0.74), (r * 1.05, h * 0.77), (r * 0.95, h * 0.82), (r * 0.5, h * 0.92), (r * 0.10, h * 0.94), (r * 0.10, h * 0.97), (r * 0.17, h * 1.0), (r * 0.10, h * 1.04), (0, h * 1.05)], t_emaye_beyaz, 24, ang=45))
    p.append(mw.torus("serit", (x, y, z + h * 0.755), r * 1.05, 0.0035, t_kobalt))
    for s_ in (-1, 1):
        p.append(mw.rod("kulp", [(x + s_ * r * 0.98, y - 0.022, z + h * 0.58), (x + s_ * r * 1.22, y - 0.018, z + h * 0.60), (x + s_ * r * 1.22, y + 0.018, z + h * 0.60), (x + s_ * r * 0.98, y + 0.022, z + h * 0.58)], 0.0055, t_emaye_beyaz, n=6, sub=2))


def hasir_sepet(p, x, y, z, w, d, h, bez=False):
    p.append(mw.rr("sepet", (x, y, z), [(w * 0.84, d * 0.84, 0.030, 0), (w * 0.93, d * 0.93, 0.036, h * 0.5), (w, d, 0.040, h), (w * 0.93, d * 0.92, 0.034, h), (w * 0.86, d * 0.84, 0.030, h * 0.55)], t_hasir, s=4, ang=60))
    for q in (0.03, 0.97):
        a, b, r = w * (0.85 + 0.15 * q), d * (0.85 + 0.15 * q), 0.038
        p.append(mw.rod("fitil", [(x + c[0], y + c[1], z + h * q) for c in mw.rrect(a, b, r, 3)], 0.0085, t_hasir, n=6, closed=True, sub=1))
    if bez:
        kes = [(-d * 0.30, h + 0.020), (-d * 0.44, h + 0.018), (-d * 0.55, h + 0.004), (-d * 0.555, h * 0.80), (-d * 0.545, h * 0.55), (-d * 0.54, h * 0.36)]
        sat = [[(x + (u - 0.45) * w * 0.66 + 0.004 * math.sin(5 * k), y + yy - 0.004 * math.sin(u * 9 + k * 0.4), z + zz - 0.010 * (k == 5) * math.sin(u * 3)) for u in (i / 8 for i in range(9))] for k, (yy, zz) in enumerate(kes)]
        p.append(kabuk("bez", sat, t_potikare, 0.004))


@yeni(boy=2048)
def dev_cabinet():
    # Gizli geçit dolabı: menteşe x=0 kenarında, raflar önde (-Y) dolu; kapanınca altındaki geçidi örten arka yüz düz kalır.
    p = []
    x0, x1, yo, ya, H = 0.010, 1.590, -0.330, 0.125, 2.345
    cx, cy, W, D = (x0 + x1) / 2, (yo + ya) / 2, x1 - x0, ya - yo
    for x in (x0 + 0.090, x1 - 0.090):
        for y in (yo + 0.060, ya - 0.055):
            p.append(mw.spin("ayak", (x, y, 0), [(0.030, 0), (0.050, 0.010), (0.062, 0.030), (0.056, 0.048), (0.036, 0.056)], t_pirinc_antik, 14, ang=60))
    p.append(mw.rr("kaide", (cx, cy, 0), [(W + 0.010, D + 0.040, 0.036, 0.052), (W + 0.036, D + 0.052, 0.042, 0.066), (W + 0.036, D + 0.052, 0.042, 0.120), (W + 0.010, D + 0.026, 0.034, 0.140), (W - 0.01, D, 0.02, 0.142)], t_dolap, s=4, ang=50))
    p.append(mw.rr("tac", (cx, cy, 0), [(W, D, 0.020, H - 0.110), (W + 0.010, D + 0.020, 0.034, H - 0.106), (W + 0.052, D + 0.054, 0.046, H - 0.080), (W + 0.060, D + 0.060, 0.050, H - 0.046), (W + 0.050, D + 0.050, 0.046, H - 0.014), (W + 0.018, D + 0.018, 0.034, H)], t_dolap, s=5, ang=60))
    zb, zt = 0.140, H - 0.108
    # Yan dikmeler ve çökük yan panolar
    for s_, x in ((-1, x0 + 0.028), (1, x1 - 0.028)):
        p.append(mw.cb("yan", (x, cy, (zb + zt) / 2), (0.040, D - 0.010, zt - zb), t_dolap, 0.004))
        dx = x + s_ * 0.021
        for y in (yo + 0.034, ya - 0.034):
            p.append(mw.cb("seren", (dx, y, (zb + zt) / 2), (0.014, 0.068, zt - zb), t_dolap, 0.004))
        for z, h in ((zb + 0.045, 0.090), (1.16, 0.080), (zt - 0.045, 0.090)):
            p.append(mw.cb("kayit", (dx, cy, z), (0.013, D - 0.120, h), t_dolap, 0.004))
    # Arka: dik tahtalar, üç kuşak, pirinç vida
    p.append(mw.cb("arka", (cx, ya - 0.028, (zb + zt) / 2), (W - 0.02, 0.018, zt - zb), t_dolap_ic, 0.002))
    n = 9
    for k in range(n):
        w = (W - 0.010) / n
        p.append(mw.cb("tahta", (x0 + 0.005 + (k + 0.5) * w, ya - 0.012, (zb + zt) / 2), (w - 0.004, 0.018, zt - zb), t_dolap, 0.004))
    for z in (0.300, 1.240, 2.080):
        p.append(mw.cb("kusak", (cx, ya + 0.006, z), (W - 0.060, 0.020, 0.090), t_dolap, 0.006))
        for x in (x0 + 0.10, cx, x1 - 0.10):
            p.append(cevir([mw.spin("vida", (0, 0, 0), [(0.013, 0), (0.011, 0.0045), (0, 0.006)], t_pirinc, 10, "y", ang=70)], 180)[0])
            p[-1].location = (x, ya + 0.016, z)
    # Ön çerçeve
    for x, w in ((x0 + 0.045, 0.090), (x1 - 0.045, 0.090)):
        p.append(mw.cb("on_dikme", (x, yo + 0.010, (zb + zt) / 2), (w, 0.030, zt - zb), t_dolap, 0.006))
    p.append(mw.cb("on_ust", (cx, yo + 0.012, zt - 0.030), (W - 0.18, 0.026, 0.062), t_dolap, 0.005))
    # Açılan kenardaki sızan ışık çizgisi
    p.append(mw.cb("sizi", (x1 - 0.024, yo - 0.0065, (zb + zt) / 2), (0.009, 0.004, zt - zb - 0.03), t_isik_sizi, 0))
    # Menteşeler (x=0 tarafı)
    for z in (0.330, 0.900, 1.470, 2.030):
        p.append(mw.cb("mentese", (x0 + 0.030, yo - 0.007, z), (0.046, 0.006, 0.130), t_pirinc_antik, 0.002))
        p.append(mw.cyl("pim", (x0 + 0.004, yo - 0.010, z), 0.0095, 0.138, t_pirinc_antik, verts=10, bevel=0.002))
        for q in (-0.040, 0.040):
            p.append(mw.spin("vida", (x0 + 0.034, yo - 0.010, z + q), [(0.007, 0), (0.005, 0.003), (0, 0.0035)], t_pirinc, 8, "y", ang=70))
    # Alt kapaklar
    ya0 = yo + 0.004
    p.append(mw.cb("alt_ic", (cx, yo + 0.030, 0.385), (W - 0.18, 0.02, 0.48), t_dolap_ic, 0))
    for s_ in (-1, 1):
        x = cx + s_ * 0.350
        p.append(mw.cb("kapak", (x, ya0, 0.385), (0.690, 0.026, 0.480), t_dolap, 0.005))
        p.append(mw.sweep("cita", mw.mitre([(-0.255, -0.155), (0.255, -0.155), (0.255, 0.155), (-0.255, 0.155)]), [(-0.012, 0), (-0.008, 0.010), (0.006, 0.010), (0.018, 0.001)], t_dolap, plane="xz", loc=(x, ya0 - 0.012, 0.385), ang=40))
        p.append(mw.spin("topuz", (cx + s_ * 0.052, ya0 - 0.012, 0.400), [(0.016, 0), (0.009, 0.006), (0.009, 0.010), (0.020, 0.020), (0.021, 0.030), (0.012, 0.037), (0, 0.039)], t_pirinc, 14, "y", ang=60))
    # Raflar
    ix0, ix1 = x0 + 0.092, x1 - 0.092
    R = (0.645, 1.030, 1.440, 1.850)
    for k, z in enumerate(R):
        p.append(mw.cb("raf", (cx, cy - 0.020, z), (ix1 - ix0 + 0.03, D - 0.060, 0.028), t_raf, 0.005))
        if k:
            dantel_kenar(p, ix0, ix1, yo + 0.0005, z + 0.004, 0.046)
    y = -0.165
    # 1: ekose bezli sepet, tuz, mavi toz, mandal kavanozu
    z = R[0] + 0.014
    hasir_sepet(p, ix0 + 0.250, y, z, 0.440, 0.240, 0.190, True)
    kavanoz(p, ix0 + 0.640, y, z, 0.082, 0.250, t_tuz)
    kavanoz(p, ix0 + 0.870, y, z, 0.082, 0.250, t_tuz_mavi)
    kx = ix0 + 1.130
    kavanoz(p, kx, y, z, 0.086, 0.250, t_mandal)
    for k in range(9):
        a = k * 2.4
        p.append(mw.cb("mandal", (kx + 0.050 * math.cos(a), y + 0.050 * math.sin(a), z + 0.110 + 0.006 * (k % 3)), (0.012, 0.012, 0.100), t_mandal, 0.002, rot=(12 * math.sin(a), 14 * math.cos(a), a * 57)))
    # 2: havlular, çiçekli sürahi
    z = R[1] + 0.014
    for k, m in enumerate((t_gomlek_mavi, t_havlu_pembe, t_havlu)):
        katli(p, ix0 + 0.270, y, z + k * 0.086, 0.440, 0.250, 0.085, m, 0.8 * (k - 1))
    for k in range(2):
        katli(p, ix0 + 0.750, y, z + k * 0.095, 0.390, 0.245, 0.094, t_havlu, 1.5 - 3 * k)
        for q in (0.030, 0.052, 0.120):
            p.append(mw.rod("cizgi", [(ix0 + 0.750 + q, y - 0.1245, z + 0.002 + k * 0.095 + 0.090 * t) for t in (0.10, 0.25, 0.42)], 0.0032, t_kirmizi_et, n=4))
            p.append(mw.rod("cizgi", [(ix0 + 0.750 + q, y - 0.1245, z + 0.002 + k * 0.095 + 0.090 * t) for t in (0.58, 0.75, 0.92)], 0.0032, t_kirmizi_et, n=4))
    sx = ix1 - 0.140
    p.append(mw.spin("surahi", (sx, y, z), [(0, 0.002), (0.048, 0), (0.066, 0.030), (0.070, 0.070), (0.056, 0.120), (0.046, 0.150), (0.056, 0.178), (0.050, 0.176), (0.040, 0.150), (0, 0.140)], t_emaye_beyaz, 20, ang=60))
    p.append(mw.rod("kulp", [(sx + 0.046, y, z + 0.155), (sx + 0.096, y, z + 0.150), (sx + 0.100, y, z + 0.090), (sx + 0.066, y, z + 0.055)], 0.008, t_emaye_beyaz, n=7, sub=2))
    nakis_cicek(p, (sx, y - 0.0695, z + 0.078), 0.020, t_kirmizi, t_yaprak)
    rnd = random.Random(5)
    for k in range(9):
        a = k * 0.9
        L = 0.070 + 0.02 * (k % 2)
        yaprak5((sx + 0.02 * math.cos(a), y + 0.02 * math.sin(a), z + 0.175), a * 57.3, 28, L, L * 0.85, t_yaprak_koyu if k % 2 else t_yaprak) if False else p.append(mw.sphere("yaprak", (sx + 0.075 * math.cos(a), y + 0.055 * math.sin(a), z + 0.198 + 0.010 * (k % 3)), (0.066, 0.052, 0.020), t_yaprak_koyu if k % 2 else t_yaprak, segs=8))
    for k in range(16):
        a, r = k * 2.4, 0.078 * ((k + 0.5) / 16) ** 0.5
        p.append(topak("sardunya", (sx + r * math.cos(a), y + 0.75 * r * math.sin(a), z + 0.262 + 0.045 * (1 - r / 0.08)), (0.052, 0.048, 0.044), t_sardunya, k, 7, 4, 0.16))
    # 3: toz kutuları, tencere
    z = R[2] + 0.014
    for k in range(3):
        x = ix0 + 0.110 + k * 0.182
        p.append(mw.cb("kutu", (x, y, z + 0.130), (0.166, 0.150, 0.260), t_kagit, 0.004))
        for m, a, b, c in ((t_kirmizi_et, 0.175, 0.235, 0.036), (t_mavi_et, 0.070, 0.150, 0.080)):
            N = 6
            vs = [(x + (i / N - 0.5) * 0.162, y - 0.0756, z + a + (b - a) * i / N + 0.012 * math.sin(i / N * 6.28) + q * c) for i in range(N + 1) for q in (0, 1)]
            p.append(mw.raw("serit", vs, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(N)], m, 60))
    for k in range(2):
        x = ix0 + 0.690 + k * 0.160
        p.append(mw.cb("kutu", (x, y, z + 0.095), (0.146, 0.130, 0.190), t_sari_boya, 0.004))
        vs = [(x, y - 0.0656, z + 0.052)] + [(x + 0.052 * math.cos(math.pi * i / 10), y - 0.0656, z + 0.052 + 0.052 * math.sin(math.pi * i / 10)) for i in range(11)]
        p.append(mw.raw("gunes", vs, [(0, i, i + 1) for i in range(1, 11)], t_kagit, 60))
    tencere(p, ix1 - 0.170, y, z, 0.108, 0.230)
    # 4: tencere, sepet, kavanozlar
    z = R[3] + 0.014
    tencere(p, ix0 + 0.180, y, z, 0.112, 0.235)
    hasir_sepet(p, ix0 + 0.560, y, z, 0.370, 0.230, 0.170)
    kavanoz(p, ix1 - 0.330, y, z, 0.080, 0.240, t_tuz, t_celik)
    kavanoz(p, ix1 - 0.120, y, z, 0.080, 0.240, t_tuz_mavi, t_celik)
    return "Dev_Cabinet", sigdir_kutu(butce(p, 11900), "Dev_Cabinet")


# --- 36: suratlı kazan ---
t_kazan = T("T_KazanMavi", rgb(86, 116, 134), "tas", rgb(72, 100, 120), puruz=0.42, kenar=0.45, kenar_renk=rgb(142, 100, 72), pas=0.20, kir=0.45, olcek=1.6, kabart=0.10)
t_kazan_demir = T("T_KazanDemir", rgb(92, 88, 86), "tas", rgb(74, 66, 62), puruz=0.50, metal=0.5, kenar=0.40, kenar_renk=rgb(150, 112, 88), pas=0.45, kir=0.45, olcek=2.4, kabart=0.2)
t_bakir = T("T_Bakir", rgb(206, 118, 78), "tas", rgb(176, 88, 54), puruz=0.32, metal=1.0, kir=0.35, olcek=1.8, oynak=0.10)
t_vana = T("T_VanaKirmizi", rgb(178, 50, 42), puruz=0.36, kenar=0.35, kenar_renk=rgb(210, 130, 100), kir=0.25)
t_kadran = T("T_Kadran", rgb(246, 234, 206), puruz=0.35, kir=0.15)


def percin(p, x, y, z, m, r=0.010, eksen="y", rot=(0, 0, 0)):
    p.append(mw.spin("percin", (x, y, z), [(r, 0), (r * 0.80, r * 0.55), (0, r * 0.75)], m, 6, eksen, rot, ang=80))


@yeni(boy=2048)
def depot_boiler():
    # Suratlı kazan: göstergeler göz, vana burun, ızgaralı ocak ağız. Ana boru (0,0) ve yan boru (0,58; 0,05) 3,2 m'de tavana girer.
    p, zc, A, Bz = [], 0.900, 0.385, 0.475
    def cizgi(kx, kz, y, n=40, e=2.35):
        q = []
        for j in range(n):
            a = 2 * math.pi * j / n
            c, s = math.cos(a), math.sin(a)
            q.append((kx * abs(c) ** (2 / e) * (1 if c > 0 else -1), y, zc + kz * abs(s) ** (2 / e) * (1 if s > 0 else -1)))
        return q
    prof = [(0.300, -0.318), (0.322, -0.322), (0.330, -0.314), (0.330, -0.290), (0.350, -0.286), (0.368, -0.200), (0.377, -0.080), (0.377, 0.080), (0.368, 0.200), (0.350, 0.290), (0.330, 0.296), (0.330, 0.330), (0.310, 0.336)]
    p.append(halkalar("govde", [cizgi(a, a + Bz - A, y) for a, y in prof], t_kazan, ang=38))
    for y0, y1 in ((-0.334, -0.306), (0.304, 0.340)):
        p.append(halkalar("flans", [cizgi(k, k + Bz - A, y) for k, y in ((0.296, y0), (0.352, y0), (0.358, y0 + 0.006), (0.358, y1 - 0.006), (0.352, y1), (0.296, y1))], t_kazan, ang=38, caps=(False, False)))
    for j, q in enumerate(cizgi(0.327, 0.327 + Bz - A, -0.334, 22)):
        percin(p, *q, t_kazan_demir, 0.0125)
    for q in cizgi(0.327, 0.327 + Bz - A, 0.340, 16):
        p.append(mw.sphere("percin", q, (0.024, 0.016, 0.024), t_kazan_demir, segs=6))
    # Kaide ve dört pençe ayak
    p.append(mw.spin("kaide", (0, 0, 0), [(0.200, 0.560), (0.230, 0.440), (0.250, 0.330), (0.292, 0.322), (0.298, 0.312), (0.298, 0.270), (0.290, 0.262), (0.240, 0.258), (0.0, 0.256)][::-1], t_kazan, 28, ang=40))
    for j in range(12):
        a = 2 * math.pi * (j + 0.5) / 12
        p.append(mw.sphere("percin", (0.274 * math.cos(a), 0.274 * math.sin(a), 0.322), (0.022, 0.022, 0.016), t_kazan_demir, segs=6))
    for a in (45, 135, 225, 315):
        o = [mw.sweep("ayak", [(0.190, 0.262), (0.232, 0.180), (0.262, 0.090), (0.276, 0.030)], [(-0.034, -0.040), (0.034, -0.030), (0.034, 0.030), (-0.034, 0.040)], t_kazan_demir, False, "xz", 0.0, ang=50)] if False else []
        vs = []
        for x_, z_, w, k in ((0.150, 0.264, 0.066, 0.110), (0.176, 0.200, 0.052, 0.090), (0.222, 0.110, 0.044, 0.070), (0.236, 0.040, 0.052, 0.076)):
            vs += [(x_, -w, z_), (x_ + k, -w, z_), (x_ + k, w, z_), (x_, w, z_)]
        fs = [(4 * i + j, 4 * i + (j + 1) % 4, 4 * i + 4 + (j + 1) % 4, 4 * i + 4 + j) for i in range(3) for j in range(4)]
        o.append(mw.raw("ayak", vs, fs, t_kazan_demir, 40, fix=True))
        o.append(mw.puck("pabuc", (0.276, 0, 0), 0.130, 0.140, 0.044, 0.028, t_kazan_demir, 0.008, 3, steps=1))
        o.append(mw.cyl("somun", (0.292, 0, 0.050), 0.018, 0.016, t_kazan_demir, verts=6))
        for q in o:
            q.data.transform(Matrix.Rotation(math.radians(a), 4, "Z") @ q.matrix_basis)
            q.matrix_basis = Matrix.Identity(4)
        p += o
    # Boyun, kubbe
    p.append(mw.spin("boyun", (0, 0, 0), [(0.250, 1.235), (0.262, 1.365), (0.300, 1.377), (0.304, 1.385), (0.304, 1.407), (0.300, 1.415), (0.304, 1.421), (0.304, 1.443), (0.298, 1.451), (0.262, 1.455), (0.252, 1.505), (0.215, 1.575), (0.150, 1.623), (0.110, 1.637), (0.110, 1.655), (0, 1.657)], t_kazan, 30, ang=38))
    for j in range(16):
        a = 2 * math.pi * j / 16
        p.append(mw.sphere("percin", (0.282 * math.cos(a), 0.282 * math.sin(a), 1.452), (0.022, 0.022, 0.018), t_kazan_demir, segs=6))
    # Göz: göstergeler
    yo = -0.334
    for s_, ig in ((-1, 50), (1, 40)):
        x, z = s_ * 0.150, 1.090
        p.append(mw.spin("cerceve", (x, yo, z), [(0.106, 0), (0.106, 0.040), (0.101, 0.050), (0.092, 0.052), (0.087, 0.044)], t_pirinc_antik, 28, "y", ang=45))
        p.append(mw.disc("kadran", (x, yo - 0.040, z), 0.090, t_kadran, 28, "y"))
        for k in range(9):
            a = math.radians(225 - k * 33.75)
            c, s = math.cos(a), math.sin(a)
            r0, r1, w = 0.066 if k % 2 == 0 else 0.072, 0.083, 0.0022
            p.append(mw.raw("cizgi", [(x + r0 * c - w * s, yo - 0.0408, z + r0 * s + w * c), (x + r0 * c + w * s, yo - 0.0408, z + r0 * s - w * c), (x + r1 * c + w * s, yo - 0.0408, z + r1 * s - w * c), (x + r1 * c - w * s, yo - 0.0408, z + r1 * s + w * c)], [(0, 1, 2, 3)], t_siyah, 60))
        a = math.radians(ig)
        c, s = math.cos(a), math.sin(a)
        p.append(mw.raw("ibre", [(x - 0.030 * c - 0.006 * s, yo - 0.0425, z - 0.030 * s + 0.006 * c), (x - 0.030 * c + 0.006 * s, yo - 0.0425, z - 0.030 * s - 0.006 * c), (x + 0.066 * c, yo - 0.0425, z + 0.066 * s)], [(0, 1, 2)], t_kirmizi, 60))
        p.append(mw.spin("gobek", (x, yo - 0.041, z), [(0.011, 0), (0.009, 0.005), (0, 0.006)], t_kirmizi, 10, "y"))
    # Burun: vana
    vz, vy = 0.915, -0.396
    p.append(mw.spin("mil", (0, yo, vz), [(0.034, 0), (0.034, 0.012), (0.018, 0.020), (0.018, 0.062)], t_kazan_demir, 12, "y", ang=45))
    p.append(mw.torus("vana", (0, vy, vz), 0.098, 0.0165, t_vana, rot=(90, 0, 0)))
    for k in range(5):
        a = math.radians(90 + 72 * k)
        p.append(mw.rod("kol", [(0.018 * math.cos(a), vy, vz + 0.018 * math.sin(a)), (0.092 * math.cos(a), vy, vz + 0.092 * math.sin(a))], [0.012, 0.0095], t_vana, n=6))
    p.append(mw.spin("somun", (0, vy + 0.012, vz), [(0.030, 0), (0.030, 0.018), (0.022, 0.024), (0.016, 0.025), (0.016, 0.033), (0, 0.035)], t_pirinc_antik, 12, "y", ang=45))
    # Ağız: ızgaralı ocak kapağı
    dz = 0.655
    kemer = [(-0.185, -0.115), (0.185, -0.115), (0.185, 0.050)] + [(0.185 * math.cos(math.pi * k / 10), 0.050 + 0.072 * math.sin(math.pi * k / 10)) for k in range(1, 10)] + [(-0.185, 0.050)]
    p.append(mw.slab("ocak", [(x, dz + z) for x, z in kemer], 0.026, t_kazan_demir, 0.006, "y", (0, yo, 0)))
    p.append(mw.slab("kapak", [(x * 0.86, dz + z * 0.84 + 0.002) for x, z in kemer], 0.018, t_kazan_demir, 0.005, "y", (0, yo - 0.024, 0)))
    for k in range(5):
        x = -0.104 + 0.052 * k
        p.append(mw.puck("yuva", (x, yo - 0.0415, dz + 0.002), 0.038, 0.142, 0.0025, 0.018, t_siyah, 0.0008, 3, "y", steps=1))
        p.append(mw.puck("ates", (x, yo - 0.0432, dz + 0.002), 0.028, 0.130, 0.0025, 0.013, amber, 0.0008, 3, "y", steps=1))
    for z in (-0.060, 0.045):
        p.append(mw.cyl("mentese", (0.176, yo - 0.040, dz + z), 0.014, 0.056, t_kazan_demir, verts=10, bevel=0.003))
        p.append(mw.cb("kol", (0.146, yo - 0.044, dz + z), (0.070, 0.010, 0.030), t_kazan_demir, 0.003))
    p.append(mw.spin("tokmak", (-0.172, yo - 0.026, dz - 0.004), [(0.014, 0), (0.010, 0.010), (0.022, 0.020), (0.024, 0.032), (0.014, 0.041), (0, 0.043)], t_pirinc_antik, 14, "y", ang=60))
    # Yan kulplar
    for s_ in (-1, 1):
        p.append(mw.rod("kulp", [(s_ * 0.330, -0.075, 1.130), (s_ * 0.382, -0.075, 1.140), (s_ * 0.382, 0.075, 1.140), (s_ * 0.330, 0.075, 1.130)], 0.0125, t_kazan_demir, n=8, sub=2))
    # Ana bakır boru tavana
    p.append(mw.cyl("boru", (0, 0, (1.645 + 3.200) / 2), 0.075, 3.200 - 1.645, t_bakir, verts=22))
    for z, r in ((1.665, 0.096), (2.430, 0.092), (2.960, 0.092)):
        p.append(mw.spin("bilezik", (0, 0, z), [(0.075, -0.034), (r, -0.030), (r, -0.012), (r - 0.010, -0.006), (r - 0.010, 0.006), (r, 0.012), (r, 0.030), (0.075, 0.034)], t_pirinc_antik, 22, ang=40))
        p.append(mw.cb("kulak", (0, -r - 0.004, z), (0.030, 0.022, 0.044), t_pirinc_antik, 0.004))
    # Yan boru: gövdeden dirsekle çıkar, sızıntıya bağlı bezle tavana
    bx, by = 0.580, 0.050
    p.append(mw.rod("yan_boru", [(0.330, by, 0.760), (0.470, by, 0.760), (0.550, by, 0.775), (bx, by, 0.850), (bx, by, 1.000)], 0.036, t_bakir, n=14, sub=3))
    p.append(mw.cyl("yan_dik", (bx, by, 2.095), 0.036, 2.210, t_bakir, verts=14))
    for z in (1.060, 1.640, 2.300, 2.960):
        p.append(mw.spin("bilezik", (bx, by, z), [(0.036, -0.026), (0.049, -0.022), (0.049, 0.022), (0.036, 0.026)], t_pirinc_antik, 14, ang=40))
    p.append(yana(mw.spin("rozet", (0, 0, 0), [(0.060, 0), (0.060, 0.012), (0.046, 0.020), (0.036, 0.022)], t_pirinc_antik, 16, "y", ang=45), 1, 0.366, by, 0.760))
    # Pirinç düdük
    p.append(mw.rod("duduk_boru", [(bx, by - 0.030, 1.640), (bx, by - 0.075, 1.645), (bx, by - 0.085, 1.700), (bx, by - 0.085, 1.750)], 0.013, t_bakir, n=8, sub=2))
    p.append(mw.spin("duduk", (bx, by - 0.085, 1.745), [(0.016, 0), (0.024, 0.006), (0.020, 0.016), (0.040, 0.034), (0.046, 0.060), (0.050, 0.066), (0.050, 0.074), (0.034, 0.090), (0.014, 0.100), (0.017, 0.110), (0.010, 0.122), (0, 0.124)], t_pirinc_antik, 18, ang=50))
    # Bez ve kova
    p.append(topak("bez", (bx, by, 0.905), (0.128, 0.128, 0.080), t_keten, 3, 16, 7, 0.10))
    p.append(kabuk("bez_uc", [[(bx + 0.010 + (u - 0.5) * 0.055 + 0.004 * k, by - 0.062 - 0.004 * math.sin(3 * u + k), 0.905 - 0.040 * k) for u in (0, 0.33, 0.66, 1)] for k in range(5)], t_keten, 0.005))
    kx, ky = 0.600, 0.0
    p.append(mw.spin("kova", (kx, ky, 0), [(0, 0.004), (0.084, 0), (0.088, 0.006), (0.112, 0.196), (0.119, 0.200), (0.119, 0.207), (0.110, 0.206), (0.103, 0.150), (0, 0.148)], [t_cinko], 22, ang=45))
    p.append(mw.disc("su", (kx, ky, 0.152), 0.103, t_kova_su, 20))
    return "Depot_Boiler", sigdir_kutu(butce(p, 11900), "Depot_Boiler")


# --- 37: sigorta kutusu ---
t_pano_sac = T("T_PanoSac", rgb(134, 138, 138), puruz=0.45, metal=0.15, kenar=0.45, kenar_renk=rgb(206, 192, 170), kir=0.35, pas=0.10)
t_pano_ic = T("T_PanoIc", rgb(92, 94, 94), puruz=0.6, kir=0.35)


@yeni(boy=1024)
def fuse_box():
    # Kapağı sola açık sigorta kutusu; köken alt orta, arka yüz y=0. Şalter (Power_FuseLever) ayrı model: ekseni (0; -0,125; 0,38).
    p = []
    W, H, D = 0.460, 0.620, 0.085
    cx = 0.0
    zc = H / 2
    p.append(mw.puck("kasa", (cx, 0, zc), W, H, D * 0.55, 0.030, t_pano_sac, 0.004, 4, "y", steps=1))
    p.append(mw.sweep("cerceve", [(a, zc + b) for a, b in ((cx - W / 2 + 0.018, -H / 2 + 0.018), (cx + W / 2 - 0.018, -H / 2 + 0.018), (cx + W / 2 - 0.018, H / 2 - 0.018), (cx - W / 2 + 0.018, H / 2 - 0.018))] and mw.mitre([(-W / 2, -H / 2), (W / 2, -H / 2), (W / 2, H / 2), (-W / 2, H / 2)]), [(0.0, 0.040), (0.0, D - 0.008), (-0.0 + 0.008, D), (0.034, D), (0.040, D - 0.006), (0.040, 0.044)], t_pano_sac, plane="xz", loc=(cx, 0, zc), ang=45))
    p.append(mw.tile("ic", (cx, -0.050, zc), W - 0.07, H - 0.07, t_pano_ic))
    for x in (cx - W / 2 + 0.020, cx + W / 2 - 0.020):
        for z in (0.022, H - 0.022):
            vida(p, x, -D, z, t_celik, 0.0095)
    # Sekiz porselen sigorta: iki sıra
    for r_, z in enumerate((0.200, 0.430)):
        p.append(mw.puck("levha", (-0.128, -0.050, z), 0.120, 0.178, 0.004, 0.008, t_pano_sac, 0.0015, 2, "y", steps=1))
        for k in range(3):
            x = -0.128 + (k - 1) * 0.040
            p.append(mw.spin("sigorta", (x, -0.070, z), [(0, -0.074), (0.009, -0.072), (0.0135, -0.062), (0.0145, -0.050), (0.0145, 0.050), (0.0135, 0.062), (0.009, 0.072), (0, 0.074)], t_porselen, 12, ang=60))
            for q in (-0.048, 0.048):
                p.append(mw.cyl("kelepce", (x, -0.070, z + q), 0.0165, 0.017, t_pirinc_antik, verts=12, bevel=0.002))
                p.append(mw.cb("dil", (x, -0.056, z + q * 1.42), (0.017, 0.010, 0.020), t_pirinc_antik, 0.002))
    # İkaz lambası
    lx, lz = 0.132, 0.500
    p.append(mw.spin("lamba_yuva", (lx, -0.050, lz), [(0.036, 0), (0.036, 0.012), (0.030, 0.020), (0.025, 0.021)], t_pirinc_antik, 20, "y", ang=45))
    p.append(mw.spin("lamba", (lx, -0.066, lz), [(0.026, 0), (0.024, 0.010), (0.015, 0.018), (0, 0.021)], fuse_red, 18, "y", ang=70))
    # Sağda iki yuvarlak porselen yuva
    for z in (0.350, 0.200):
        p.append(mw.spin("yuva", (lx, -0.050, z), [(0.040, 0), (0.040, 0.012), (0.034, 0.018), (0.024, 0.019), (0.022, 0.030), (0.017, 0.034), (0, 0.034)], t_porselen, 20, "y", ang=45))
        p.append(mw.torus("bilezik", (lx, -0.069, z), 0.0235, 0.003, t_pirinc_antik, rot=(90, 0, 0)))
    # Şalter yuvası: eksen (0, -0.125, 0.38)
    p.append(mw.puck("salter", (0.0, -0.050, 0.38), 0.120, 0.150, 0.014, 0.010, t_celik_eski, 0.003, 3, "y", steps=1)) if False else None
    for x in (-0.043, 0.043):
        q = [(math.cos(math.radians(a)) * 0.040, math.sin(math.radians(a)) * 0.046) for a in range(-90, 271, 30)][:-1]
        vs = [(x + s_ * 0.005, -0.118 + (b if False else a), 0.38 + b) for s_ in (-1, 1) for a, b in q]
        n = len(q)
        fs = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
        p.append(mw.raw("yanak", vs, fs, t_celik_eski, 40, fix=True))
        p.append(mw.cb("yanak_kok", (x, -0.072, 0.38), (0.010, 0.046, 0.082), t_celik_eski, 0.002))
    p.append(mw.puck("yuva", (0, -0.050, 0.38), 0.112, 0.128, 0.010, 0.008, t_celik_eski, 0.002, 3, "y", steps=1))
    # Kapak: sola açık, duvara yakın yatar
    kx, kw, kh = -0.200, 0.0, 0.0
    # Borular ve kelepçe
    for x in (cx - 0.045, cx + 0.045):
        p.append(mw.cyl("boru", (x, -0.045, 0.930), 0.019, 0.600, t_celik_eski, verts=14))
        p.append(mw.cyl("somun", (x, -0.045, 0.637), 0.029, 0.032, t_celik_eski, verts=6, bevel=0.003))
    for z in (0.800, 1.090):
        p.append(mw.puck("kelepce", (cx, -0.050, z), 0.176, 0.036, 0.018, 0.006, t_celik_eski, 0.003, 2, "y", steps=1))
        for x in (cx - 0.076, cx, cx + 0.076):
            vida(p, x, -0.068, z, t_celik, 0.0075)
    # Açık kapak: menteşeden öne ve dışa döner (arkası duvara değmez)
    K = []
    w, h = 0.150, 0.560
    K.append(mw.puck("kapak", (-w / 2, 0, 0), w, h, 0.012, 0.022, t_pano_sac, 0.003, 4, "y", steps=1))
    K.append(mw.sweep("kapak_ic", mw.mitre([(-w / 2 + 0.006, -h / 2 + 0.006), (w / 2 - 0.006, -h / 2 + 0.006), (w / 2 - 0.006, h / 2 - 0.006), (-w / 2 + 0.006, h / 2 - 0.006)]), [(0, 0), (0, 0.010), (0.010, 0.010), (0.014, 0)], t_pano_sac, plane="xz", loc=(-w / 2, -0.011, 0), ang=45))
    K.append(mw.puck("cep", (-w / 2, -0.012, -0.120), 0.096, 0.180, 0.008, 0.008, t_keten, 0.002, 2, "y", steps=1))
    K.append(mw.puck("bez", (-w / 2, -0.019, -0.060), 0.070, 0.088, 0.005, 0.003, t_havlu, 0.0015, 1, "y", steps=1))
    for q in (-0.074, -0.082, -0.090):
        K.append(mw.cb("cizgi", (-w / 2, -0.0245, q), (0.071, 0.0012, 0.0040), t_kirmizi_et, 0))
    K.append(mw.puck("mandal", (-w + 0.016, -0.010, 0.020), 0.022, 0.066, 0.018, 0.006, t_pirinc_antik, 0.003, 2, "y", steps=1))
    M_ = Matrix.Translation((cx - W / 2 - 0.004, -0.078, zc)) @ Matrix.Rotation(math.radians(66), 4, "Z") if False else Matrix.Translation((cx - W / 2 + 0.004, -0.070, zc)) @ Matrix.Rotation(math.radians(17), 4, "Z")
    for o in K:
        o.data.transform(M_ @ o.matrix_basis)
        o.matrix_basis = Matrix.Identity(4)
    p += K
    for z in (0.150, 0.470):
        p.append(mw.cyl("mentese", (cx - W / 2 + 0.002, -0.088, z), 0.009, 0.066, t_pirinc_antik, verts=10, bevel=0.002))
        p.append(mw.cb("mentese_l", (cx - W / 2 + 0.020, -0.0865, z), (0.030, 0.005, 0.058), t_pirinc_antik, 0.001))
    return "Power_FuseBox", [o for o in p if o]


@yeni(boy=512)
def fuse_lever():
    # Şalter kolu: köken dönme ekseni, kol öne (-Y) bakar; ucunda kırmızı armut topuz.
    p = [mw.cyl("mil", (0, 0, 0), 0.016, 0.130, t_celik_eski, rot=(0, 90, 0), verts=16, bevel=0.003),
         mw.cyl("gobek", (0, 0, 0), 0.0215, 0.052, t_pirinc_antik, rot=(0, 90, 0), verts=16, bevel=0.003),
         mw.spin("kol", (0, -0.012, 0), [(0.010, 0), (0.0095, 0.062), (0.014, 0.066), (0.014, 0.074)], t_pirinc_antik, 12, "y", ang=50),
         mw.spin("topuz", (0, -0.084, 0), [(0.012, 0), (0.0145, 0.010), (0.0195, 0.044), (0.0215, 0.064), (0.0185, 0.080), (0.010, 0.087), (0, 0.088)], t_kirmizi, 18, "y", ang=70)]
    return "Power_FuseLever", sigdir_kutu(p, "Power_FuseLever")


# --- 38: koliler ---
t_kraft = T("T_Kraft", rgb(190, 130, 80), "tas", rgb(172, 112, 66), puruz=0.82, olcek=3, kabart=0.20, kenar=0.25, kenar_renk=rgb(218, 164, 112), kir=0.25)
t_sicim = T("T_Sicim", rgb(236, 214, 170), "kumas", rgb(204, 172, 118), puruz=0.95, kabart=0.6, kir=0.25)
t_cicekli = resim_mal("cicekli_kagit", 0.75)
t_puanli = T("T_Puanli", rgb(226, 168, 58), "puan", rgb(250, 238, 206), puruz=0.7, olcek=22, kir=0.12)
t_muhur = T("T_Muhur", rgb(172, 28, 34), puruz=0.28, kenar=0.25, kenar_renk=rgb(214, 80, 76), kir=0.25)
t_kasa_tahta = T("T_KasaTahta", rgb(182, 118, 66), "ahsap", rgb(132, 78, 38), puruz=0.6, kabart=0.5, kenar=0.40, kenar_renk=rgb(220, 168, 112), kir=0.28)
t_oluk = T("T_Oluk", rgb(176, 122, 70), "cizgi", rgb(110, 70, 36), puruz=0.95, olcek=120, kir=0.10)


def paket(w, d, h, m, sicim=True, ek=(0.5,), kat=True, fiyonk=False, uv=None):
    """Kağıda sarılı paket; taban ortası kökende. ek: kısa kenara koşut sicimlerin yeri (0-1)."""
    p = []
    g = mw.rr("paket", (0, 0, 0), [(w - 0.026, d - 0.026, 0.012, 0), (w - 0.006, d - 0.006, 0.016, 0.008), (w, d, 0.018, h * 0.30), (w * 0.996, d * 0.996, 0.018, h * 0.70), (w - 0.006, d - 0.006, 0.016, h - 0.009), (w - 0.028, d - 0.028, 0.012, h)], m, s=3, ang=48)
    if uv:
        me = g.data
        ul = me.uv_layers.active or me.uv_layers.new(name="UVMap")
        for f in me.polygons:
            n = f.normal
            e = max(range(3), key=lambda i: abs(n[i]))
            for li in f.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co
                a = (v.y, v.z) if e == 0 else (v.x, v.z) if e == 1 else (v.x, v.y)
                ul.data[li].uv = (a[0] / uv + 0.5, a[1] / uv + 0.5)
    p.append(g)
    if kat:
        # Zarf katı: kısa yüzlerde üçgen kapak
        for s_ in (-1, 1):
            q = [(-d * 0.46, h * 0.985), (d * 0.46, h * 0.985), (d * 0.06, h * 0.46), (-d * 0.06, h * 0.46)]
            vs = [(s_ * (w / 2 + 0.0016), y, z) for y, z in q]
            p.append(mw.raw("kat", vs + [(s_ * (w / 2 - 0.004), v[1], v[2]) for v in vs], [(0, 1, 2, 3), (1, 0, 4, 5), (2, 1, 5, 6), (3, 2, 6, 7), (0, 3, 7, 4)], m, 30, fix=True))
    if sicim:
        r = 0.0052
        o = 0.0035
        for e in ek:
            x = (e - 0.5) * w
            p.append(mw.rod("sicim", [(x, -d / 2 - o, 0.012), (x, -d / 2 - o, h - 0.010), (x, -d / 2 + 0.012, h + o), (x, d / 2 - 0.012, h + o), (x, d / 2 + o, h - 0.010), (x, d / 2 + o, 0.012)], r, t_sicim, n=6))
        p.append(mw.rod("sicim", [(-w / 2 - o, 0, 0.012), (-w / 2 - o, 0, h - 0.010), (-w / 2 + 0.012, 0, h + o), (w / 2 - 0.012, 0, h + o), (w / 2 + o, 0, h - 0.010), (w / 2 + o, 0, 0.012)], r, t_sicim, n=6))
    if fiyonk:
        x, s = (ek[0] - 0.5) * w, fiyonk
        z = h + 0.010
        for q in (-1, 1):
            p.append(mw.rod("fiyonk", [(x, 0, z), (x + q * 0.040 * s, -0.012 * s, z + 0.028 * s), (x + q * 0.090 * s, -0.018 * s, z + 0.030 * s), (x + q * 0.098 * s, 0.006 * s, z + 0.010 * s), (x + q * 0.050 * s, 0.014 * s, z + 0.004 * s), (x, 0, z)], r, t_sicim, n=6, sub=3))
            p.append(mw.rod("uc", [(x, 0, z), (x + q * 0.030 * s, -0.040 * s, z), (x + q * 0.052 * s, -0.082 * s, z - 0.003), (x + q * 0.050 * s, -0.110 * s, z - 0.003)], r * 0.95, t_sicim, n=6, sub=2))
        p.append(mw.sphere("dugum", (x, 0, z + 0.004), (0.026 * s, 0.024 * s, 0.022 * s), t_sicim, segs=8))
    return p


def koy(p, o, x, y, z, rz):
    M_ = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rz), 4, "Z")
    for q in o:
        q.data.transform(M_ @ q.matrix_basis)
        q.matrix_basis = Matrix.Identity(4)
    p += o


@yeni(boy=1024)
def depot_parcels():
    # Sicimli paket yığını: büyük kraft, keten bohça, puanlı, çiçekli, tepede fiyonklu.
    p = []
    koy(p, paket(0.360, 0.460, 0.330, t_kraft, ek=(0.30,)), -0.138, 0.000, 0, 2)
    b = paket(0.250, 0.440, 0.290, t_keten, sicim=False, kat=False)
    for e in (0.42, 0.56, 0.70):
        y = (e - 0.5) * 0.440
        b.append(mw.rod("cizgi", [(-0.1265, y, 0.010), (-0.1265, y, 0.280), (-0.112, y, 0.2915), (0.112, y, 0.2915), (0.1265, y, 0.280), (0.1265, y, 0.010)], 0.0045, t_kirmizi_et, n=4, flat=(2.6, 0.4)) if False else mw.cb("cizgi", (0, y, 0.145), (0.2535, 0.022, 0.2925), t_kirmizi_et, 0.010))
    koy(p, b, 0.190, 0.005, 0, -3)
    koy(p, paket(0.300, 0.330, 0.250, t_puanli), -0.150, 0.020, 0.330, -6)
    koy(p, paket(0.300, 0.360, 0.270, t_cicekli, uv=0.36), 0.155, -0.005, 0.290, 5)
    koy(p, paket(0.310, 0.300, 0.300, t_kraft, fiyonk=0.9), 0.020, 0.010, 0.600, -12)
    return "Depot_Parcels", sigdir_kutu(p, "Depot_Parcels")


@yeni(boy=1024)
def dev_package():
    # Kargo paketi: sicim, fiyonk, mühür ve boş etiket. Köken gövde ortası.
    p = paket(0.596, 0.440, 0.360, t_kraft, ek=(0.60,), fiyonk=1.25)
    x = 0.060
    p.append(mw.spin("muhur", (x, -0.224, 0.190), [(0.044, 0), (0.046, 0.004), (0.040, 0.009), (0.030, 0.007), (0.028, 0.0055), (0, 0.0055)], t_muhur, 18, "y", ang=60))
    for k in range(9):
        a = 2 * math.pi * k / 9
        p.append(mw.sphere("damla", (x + 0.041 * math.cos(a), -0.2265, 0.190 + 0.041 * math.sin(a)), (0.022, 0.010, 0.022), t_muhur, segs=8))
    q = [(0.110, 0.246), (0.142, 0.262), (0.224, 0.142), (0.166, 0.104), (0.092, 0.216)]
    p.append(mw.slab("etiket", q[::-1], 0.003, t_kagit, 0.0008, "y", (0, -0.2255, 0)))
    p.append(mw.torus("halka", (0.1185, -0.2295, 0.234), 0.008, 0.0026, t_pirinc, rot=(90, 0, 0)))
    p.append(mw.rod("ip", [(x, -0.226, 0.330), (x + 0.030, -0.232, 0.300), (0.118, -0.232, 0.236)], 0.0028, t_sicim, n=5, sub=2))
    for o in p:
        o.location.z -= 0.180
    return "Dev_Package", sigdir_kutu(p, "Dev_Package")


@yeni(boy=1024)
def dev_carton():
    # Ağzı açık karton kutu: el delikleri, oluklu kenarlı kanatlar, bant. Köken gövde ortası.
    p, w, d, h, k = [], 0.400, 0.360, 0.420, 0.007
    z0 = -0.2495
    p.append(mw.cb("dip", (0, 0, z0 + k / 2), (w, d, k), t_karton, 0))
    for s_ in (-1, 1):
        p.append(mw.cb("uzun", (0, s_ * (d / 2 - k / 2), z0 + h / 2), (w, k, h), t_karton, 0.0015))
        o = mw.cb("kisa", (s_ * (w / 2 - k / 2), 0, z0 + h / 2), (k, d - 2 * k, h), t_karton, 0)
        p.append(mw.hole(o, mw.cb("kes", (s_ * w / 2, 0, z0 + h * 0.74), (0.10, 0.110, 0.040), t_karton, 0.018)) or o)
    def kanat(L, B, ac):
        """x boyunca L, menteşesi kökende, B boyu +y'ye uzar."""
        o = [mw.cb("kanat", (0, B / 2, 0), (L, B, k * 0.9), t_karton, 0.001), mw.cb("oluk", (0, B, 0), (L - 0.004, 0.0016, k * 0.62), t_oluk, 0)]
        for q in o:
            q.data.transform(Matrix.Rotation(math.radians(ac), 4, "X") @ q.matrix_basis)
            q.matrix_basis = Matrix.Identity(4)
        return o
    for L, B, ac, yy, rz in ((w, 0.100, 26, d / 2, 0), (w, 0.100, -18, d / 2, 180), (d, 0.078, 30, w / 2, 90), (d, 0.078, 22, w / 2, -90)):
        o = kanat(L - 0.004, B, ac)
        for q in o:
            q.data.transform(Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Translation((0, yy - 0.002, z0 + h)))
        p += o
    # Bantlar
    p.append(mw.cb("bant", (0, -d / 2 - 0.0008, z0 + 0.030), (0.052, 0.0016, 0.060), t_karton_bant, 0))
    c, s = math.cos(math.radians(-18)), math.sin(math.radians(-18))
    y1, z1 = -d / 2, z0 + h
    vs = []
    for y, z in ((y1 - 0.098 * c, z1 + 0.098 * s + 0.0042), (y1 - 0.002, z1 + 0.0042)):
        vs += [(-0.025, y, z), (0.025, y, z)]
    yk, zk = y1 - 0.101 * c, z1 + 0.101 * s
    vs += [(-0.025, yk, zk - 0.004), (0.025, yk, zk - 0.004), (-0.025, yk + 0.004, zk - 0.050), (0.004, yk + 0.004, zk - 0.040), (0.025, yk + 0.004, zk - 0.054)]
    p.append(mw.raw("bant", vs, [(0, 1, 3, 2), (4, 5, 1, 0), (6, 7, 4), (7, 5, 4), (7, 8, 5)], t_karton_bant, 40))
    return "Dev_Carton", sigdir_kutu(p, "Dev_Carton")


@yeni(boy=1024)
def dev_crate():
    # Çıtalı ahşap kasa, halat kulplu. Köken orta, 1 m küp.
    p, w, d, h = [], 0.930, 0.900, 0.980
    z0 = -0.500
    for x in (-1, 1):
        for y in (-1, 1):
            p.append(mw.cb("dikme", (x * (w / 2 - 0.045), y * (d / 2 - 0.045), z0 + h / 2 + 0.010), (0.090, 0.090, h), t_kasa_tahta, 0.012))
    for k in range(3):
        z = z0 + 0.150 + k * 0.330
        for s_ in (-1, 1):
            p.append(mw.cb("cita", (0, s_ * (d / 2 + 0.018), z), (w + 0.06, 0.036, 0.205), t_kasa_tahta, 0.010, rot=(0, 0.6 * (k - 1) * s_, 0)))
            p.append(mw.cb("cita", (s_ * (w / 2 + 0.010), 0, z), (0.034, d - 0.030, 0.205), t_kasa_tahta, 0.010, rot=(0.5 * (1 - k) * s_, 0, 0)))
            for x in (-w / 2 + 0.045, w / 2 - 0.045):
                for q in (-0.050, 0.050):
                    if s_ < 0:
                        vida(p, x, -d / 2 - 0.036, z + q, t_celik_eski, 0.014)
    for k in range(6):
        p.append(mw.cb("taban", (-w / 2 + 0.075 + k * (w - 0.15) / 5, 0, z0 + 0.075), (0.130, d - 0.04, 0.026), t_kasa_tahta, 0.005))
    for s_ in (-1, 1):
        x = s_ * (w / 2 + 0.024)
        for y in (-0.130, 0.130):
            p.append(yana(mw.torus("pul", (0, 0, 0), 0.030, 0.0085, t_pirinc_antik, rot=(90, 0, 0)), s_, x + s_ * 0.003, y, z0 + 0.810))
        for f in (0, math.pi):
            ana = mw.curve([(x - s_ * 0.030, -0.130, z0 + 0.810), (x + s_ * 0.008, -0.132, z0 + 0.800), (x + s_ * 0.013, -0.090, z0 + 0.690), (x + s_ * 0.013, 0, z0 + 0.650), (x + s_ * 0.013, 0.090, z0 + 0.690), (x + s_ * 0.008, 0.132, z0 + 0.800), (x - s_ * 0.030, 0.130, z0 + 0.810)], 5)
            p.append(mw.rod("halat", [(c.x + 0.007 * math.cos(i * 0.9 + f), c.y + 0.006 * math.sin(i * 0.9 + f), c.z + 0.007 * math.sin(i * 0.9 + f)) for i, c in enumerate(ana)], 0.0115, t_sicim, n=6))
    return "Dev_Crate", sigdir_kutu(butce(p, 5900), "Dev_Crate")


# --- 39: para yığını ve çamaşır yığını ---
t_para_yesil = T("T_ParaYesil", rgb(150, 178, 128), puruz=0.9, kir=0.12)
t_orgu_yesil = T("T_OrguYesil", rgb(110, 138, 72), "orgu", rgb(74, 100, 46), puruz=0.95, olcek=42, kabart=0.9, kir=0.15)
t_orgu_mor = T("T_OrguMor", rgb(176, 148, 194), "orgu", rgb(140, 110, 164), puruz=0.95, olcek=42, kabart=0.9, kir=0.15)
t_orgu_mavi = T("T_OrguMavi", rgb(108, 146, 188), "orgu", rgb(74, 110, 156), puruz=0.95, olcek=48, kabart=0.9, kir=0.15)
t_orgu_kiremit = T("T_OrguKiremit", rgb(204, 88, 58), "orgu", rgb(164, 60, 38), puruz=0.95, olcek=48, kabart=0.9, kir=0.15)
t_hardal = T("T_Hardal", rgb(228, 172, 52), "kumas", rgb(208, 150, 36), puruz=0.92, kabart=0.4, kir=0.12)


def deste(p, M_, L=0.170, W=0.082, H=0.040, n=5, seed=0):
    """Kağıt bantlı uydurma para destesi (portre ve yazı yok)."""
    rnd = random.Random(seed)
    q = [(-L / 2, -W / 2), (L / 2, -W / 2), (L / 2, W / 2), (-L / 2, W / 2)]
    for k in range(n):
        dx, dy, b, t = rnd.uniform(-0.003, 0.003), rnd.uniform(-0.002, 0.002), k * H / n, (k + 1) * H / n
        vs = [tuple(M_ @ Vector((u + dx, v + dy, h))) for h in (b, t) for u, v in q]
        p.append(mw.raw("kat", vs, [(j, (j + 1) % 4, 4 + (j + 1) % 4, 4 + j) for j in range(4)], t_para_yan if k % 2 else t_para_koyu, 30))
        if k == n - 1:
            p.append(mw.raw("ust", vs[4:], [(0, 1, 2, 3)], t_para, 30, uv=[(0, 0), (1, 0), (1, 1), (0, 1)]))
    o = mw.cb("bant", (0, 0, 0), (0.030, W + 0.006, H + 0.003), t_kagit_bant, 0)
    o.data.transform(M_ @ Matrix.Translation((0, 0, H / 2 + 0.0008)))
    p.append(o)


def tek_kagit(p, x, y, z, a, egim, yon, seed):
    """Kıvrılmış tek banknot."""
    vs, us, fs = [], [], []
    M_ = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yon), 4, "Z") @ Matrix.Rotation(math.radians(egim), 4, "Y") @ Matrix.Rotation(math.radians(a), 4, "Z")
    for i in range(6):
        u = i / 5
        for v in (0, 1):
            vs.append(tuple(M_ @ Vector(((u - 0.5) * 0.160, (v - 0.5) * 0.076, 0.012 * math.sin(u * 5 + seed) + 0.004))))
    for i in range(5):
        f = (2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1)
        fs += [f, f[::-1]]
        k = [(i / 5, 0), ((i + 1) / 5, 0), ((i + 1) / 5, 1), (i / 5, 1)]
        us += k + k[::-1]
    p.append(mw.raw("kagit", vs, fs, t_para, 80, uv=us))


@yeni(boy=1024)
def alarm_money():
    # Ortada kalmış para tepesi: desteler, tek kağıtlar, kumar fişleri. Köken zemin; çamaşır yığını tamamını örter.
    p, rnd = [], random.Random(7)
    k = 0
    for z, r, n in ((0.0, 0.290, 9), (0.0, 0.120, 4), (0.080, 0.255, 8), (0.160, 0.205, 7), (0.240, 0.170, 6), (0.320, 0.130, 5), (0.400, 0.095, 4), (0.480, 0.055, 2), (0.555, 0.0, 1)):
        for i in range(n):
            a = 2 * math.pi * i / n + z * 9
            for kat in range(2 if z < 0.5 else 1):
                M_ = Matrix.Translation((r * 1.12 * math.cos(a), r * 0.92 * math.sin(a) - 0.05, z + kat * 0.040)) @ Matrix.Rotation(a + math.pi / 2 + rnd.uniform(-0.35, 0.35), 4, "Z") @ Matrix.Rotation(rnd.uniform(-0.05, 0.05), 4, "Y")
                deste(p, M_, n=3, seed=k)
                k += 1
    p.append(mw.spin("dolgu", (0, -0.05, 0), [(0.27, 0), (0.24, 0.12), (0.15, 0.34), (0.05, 0.52), (0, 0.55)], t_para_koyu, 12, ang=60))
    for i in range(16):
        a = i * 2.4
        t = (i % 5) / 5
        r = 0.355 - 0.27 * t
        tek_kagit(p, r * 1.05 * math.cos(a), r * 0.9 * math.sin(a) - 0.05, 0.030 + 0.52 * t, rnd.uniform(-30, 30), 40 if t else 6, math.degrees(a), i)
    for x, y, z, m, n in ((-0.330, -0.250, 0, t_mavi, 5), (0.300, -0.300, 0, t_kirmizi, 2), (0.370, -0.120, 0, t_yesil_et, 2), (-0.150, -0.390, 0, t_yesil_et, 2), (0.120, -0.400, 0, t_mavi, 2), (-0.120, -0.235, 0.330, t_kirmizi, 4), (0.255, -0.215, 0.165, t_mavi, 4)):
        pinpon(p, x, y, z, m, t_kagit, n, 0.034, 0.012)
    return "Alarm_Money", sigdir_kutu(p, "Alarm_Money")


def tepe(a, s, d=0.0):
    """Yığının yüzeyi: a açı (derece), s yerden tepeye 0-1, d dışa kalkma."""
    a = math.radians(a)
    t = s * math.pi / 2
    r, z = 0.640 * math.cos(t) ** 0.80, 0.735 * math.sin(t) ** 0.95
    k = 1 + 0.045 * math.sin(3 * a + 5 * s) + 0.030 * math.sin(7 * a - 3 * s)
    c = Vector((0.04 + r * k * math.cos(a), 0.04 + 1.02 * r * k * math.sin(a), z + 0.01))
    n = Vector((math.cos(a) * math.cos(t), math.sin(a) * math.cos(t), 0.25 + math.sin(t))).normalized()
    return c + n * d


def serili(p, a, s, w, h, m, d=0.02, kal=0.014, don=0.0, seed=0, sekil=None, ms=None, fm=None):
    """Yığına serilmiş kumaş: w derece yönünde (m), h yukarı (m)."""
    nu, nv = 11, 8
    c, q = math.cos(math.radians(don)), math.sin(math.radians(don))
    r0 = max(0.12, 0.640 * math.cos(s * math.pi / 2) ** 0.8)
    sat = []
    for i in range(nv + 1):
        r_ = []
        for j in range(nu + 1):
            u, v = (j / nu - 0.5) * w, (i / nv - 0.5) * h
            if sekil:
                u *= sekil(i / nv)
            u, v = u * c - v * q, u * q + v * c
            sis = (math.sin(math.pi * j / nu) * math.sin(math.pi * i / nv)) ** 0.45
            dd = d - 0.050 + 0.105 * sis + 0.4 * 0.013 * 0 + 0.016 * sis * math.sin(u * 26 + seed) * math.cos(v * 17 + seed * 2) + 0.013 * sis * math.sin(v * 38 + u * 14 + seed)
            r_.append(tepe(a + math.degrees(u / r0), min(1.0, max(0.03, s + v / 1.05)), dd))
        sat.append(r_)
    p.append(kabuk("bez", sat, ms or m, kal, fm=fm, ang=80))


def kol_boyu(p, pts, r, m, uc=None, d=0.045):
    """Yığına yatmış kol/paça: [(açı, s)], ucunda lastikli manşet."""
    P = [tepe(a, s, d + 0.030) for a, s in pts]
    p.append(mw.rod("kol", P, [r * (0.92 + 0.10 * math.sin(i * 1.9)) for i in range(len(P))], m, n=10, sub=3, flat=(1.25, 0.72)))
    e = (P[-1] - P[-2]).normalized()
    p.append(mw.rod("manset", [P[-1] - e * 0.010, P[-1] + e * 0.012, P[-1] + e * 0.045], [r * 0.80, r * 0.92, r * 0.86], uc or m, n=12, flat=(1.25, 0.72)))


@yeni(boy=2048)
def alarm_laundry_heap():
    # Paranın üstüne devrilen çamaşır yığını: içteki kapalı tepe parayı tümüyle gizler, üstüne giysiler serilir. Köken zemin.
    p = []
    n = 40
    p.append(halkalar("tepe", [[tepe(360 * j / n, s, 0.012 * math.sin(j * 1.7 + s * 9)) for j in range(n)] for s in (0.0, 0.05, 0.14, 0.26, 0.40, 0.55, 0.70, 0.84, 0.95)], t_havlu, ang=80, caps=(False, True)))
    # Alt sıra kalın örgüler
    for a, w, h, m, sd in ((248, 0.62, 0.34, t_orgu_yesil, 1), (312, 0.60, 0.32, t_orgu_mor, 2), (12, 0.56, 0.36, t_orgu_kiremit, 3), (62, 0.60, 0.34, t_kot_koyu, 4), (118, 0.62, 0.36, t_orgu_mavi, 5), (180, 0.60, 0.32, t_havlu_pembe, 6)):
        serili(p, a, 0.15, w, h, m, 0.030, 0.022, seed=sd)
    kol_boyu(p, [(262, 0.36), (246, 0.24), (236, 0.13), (228, 0.05)], 0.060, t_orgu_yesil)
    kol_boyu(p, [(288, 0.34), (282, 0.22), (276, 0.12), (270, 0.05)], 0.058, t_orgu_yesil)
    kol_boyu(p, [(330, 0.32), (324, 0.20), (318, 0.10), (312, 0.045)], 0.060, t_orgu_mor)
    kol_boyu(p, [(30, 0.34), (22, 0.22), (12, 0.12), (4, 0.05)], 0.056, t_orgu_kiremit)
    kol_boyu(p, [(140, 0.36), (134, 0.24), (128, 0.12), (122, 0.05)], 0.056, t_orgu_mavi)
    # Orta sıra
    serili(p, 292, 0.43, 0.50, 0.30, t_kot, 0.050, 0.016, 6, 7)
    serili(p, 242, 0.42, 0.46, 0.34, t_cicekli_bez, 0.054, 0.012, -8, 8)
    serili(p, 338, 0.46, 0.44, 0.36, t_havlu, 0.046, 0.016, -5, 9)
    serili(p, 28, 0.46, 0.50, 0.34, t_gomlek_mavi, 0.046, 0.014, 5, 10)
    serili(p, 88, 0.45, 0.52, 0.36, t_hardal, 0.046, 0.014, -6, 11)
    serili(p, 146, 0.45, 0.50, 0.36, t_potikare, 0.046, 0.014, 6, 12)
    serili(p, 200, 0.44, 0.44, 0.36, t_orgu_mavi, 0.048, 0.018, 0, 13)
    kol_boyu(p, [(216, 0.62), (212, 0.48), (210, 0.34), (209, 0.24)], 0.050, t_orgu_mavi, t_havlu)
    # Çorap: iki kırmızı halka
    kol_boyu(p, [(328, 0.62), (327, 0.48), (326, 0.34), (318, 0.25)], 0.040, t_havlu, t_havlu, 0.070)
    for a, s in ((327.3, 0.52), (326.8, 0.45)):
        c, e = tepe(a, s, 0.100), (tepe(a, s + 0.02, 0.100) - tepe(a, s - 0.02, 0.100)).normalized()
        p.append(mw.rod("halka", [c - e * 0.008, c + e * 0.008], 0.0425, t_kirmizi, n=10, flat=(1.25, 0.74)))
    # Üst sıra
    serili(p, 258, 0.66, 0.44, 0.28, t_hardal, 0.070, 0.014, 10, 14)
    kol_boyu(p, [(244, 0.70), (238, 0.60), (232, 0.50)], 0.052, t_hardal)
    serili(p, 316, 0.68, 0.44, 0.32, t_potikare, 0.072, 0.014, -10, 15)
    kol_boyu(p, [(334, 0.72), (342, 0.60), (346, 0.48)], 0.048, t_potikare)
    serili(p, 150, 0.68, 0.46, 0.30, t_orgu_kiremit, 0.060, 0.018, 8, 16)
    serili(p, 60, 0.68, 0.46, 0.30, t_havlu_pembe, 0.060, 0.016, 0, 17)
    for k in range(3):
        c = tepe(316 + 1.5 * k, 0.74 - 0.060 * k, 0.135)
        p.append(mw.sphere("dugme", c, (0.024, 0.024, 0.020), t_kagit, segs=8))
    # Tepedeki havlu: iki kırmızı çizgi
    nn, sat = 14, []
    for i in range(nn + 1):
        r_ = []
        for j in range(nn + 1):
            x, y = (j / nn - 0.5) * 0.66, (i / nn - 0.5) * 0.58
            d = (x * x + (y * 1.1) ** 2) ** 0.5
            z = 0.050 + 0.735 * max(0.0, 1 - min(1, d / 0.62) ** 2.5) ** 0.475 + 0.034 * math.exp(-(d / 0.2) ** 2) + 0.012 * math.sin(x * 21 + y * 9) + 0.008 * math.sin(y * 31)
            r_.append((0.05 + x * 0.94, 0.03 + y * 0.94, z))
        sat.append(r_)
    p.append(kabuk("havlu", sat, [t_havlu, t_kirmizi_et], 0.018, fm=lambda i, j: 1 if i in (1, 3) else 0, ang=80))
    return "Alarm_LaundryHeap", sigdir_kutu(butce(p, 11900), "Alarm_LaundryHeap")


# --- 40: alarm örtüleri ---
t_ortu = resim_mal("ortu", 0.92)


@yeni(boy=2048)
def alarm_table_cover():
    # Masaya atılan sardunyalı örtü, dantel kenar; üstünde katlı gömlek ve ütü. Köken masanın zemin merkezi; altındaki masa ve fişler görünmez.
    p, n = [], 72
    hx, hy, R0 = 0.850, 0.525, 0.045
    tum = (0.88 * 2, 0.56 * 2)
    def cev(e, r):
        """Yuvarlak köşeli dikdörtgenin çevresi, eşit adım."""
        a, b = hx + e, hy + e
        P = [(x, y) for x, y, _, _ in mw.rrect(2 * a, 2 * b, r, 6)]
        L = [0]
        for q, w in zip(P, P[1:] + P[:1]):
            L.append(L[-1] + math.dist(q, w))
        out, i = [], 0
        for k in range(n):
            t = L[-1] * k / n
            while L[i + 1] < t:
                i += 1
            u = (t - L[i]) / max(1e-9, L[i + 1] - L[i])
            q, w = P[i], P[(i + 1) % len(P)]
            out.append((q[0] + (w[0] - q[0]) * u, q[1] + (w[1] - q[1]) * u))
        return out
    fis = [(-0.42, 0.18, 0.095), (0.36, -0.16, 0.115), (0.05, 0.22, 0.065)]
    kab = lambda x, y: sum(h * math.exp(-(((x - a) ** 2 + (y - b) ** 2) / 0.0150) ** 1.4) for a, b, h in fis)
    vs, us, fs = [], [], []
    S_ = (hx + 0.52, hy + 0.52)
    duz = lambda x, y, s_: (0.5 + (x * (1 + 0)) / (2 * S_[0]), 0.5 + y / (2 * S_[1]))
    Hal = []
    for k in (0.12, 0.30, 0.48, 0.66, 0.82, 0.94):
        Hal.append([(x * k, y * k, 0.838 + kab(x * k, y * k), x * k, y * k) for x, y in cev(0, R0)])
    for s_, e, z, am in ((0.0, 0.0, 0.838, 0), (0.018, 0.013, 0.832, 0), (0.045, 0.026, 0.806, 0.003), (0.13, 0.040, 0.720, 0.010), (0.24, 0.062, 0.615, 0.020), (0.36, 0.098, 0.500, 0.030), (0.50, 0.150, 0.372, 0.040)):
        r_ = []
        for k, (x, y) in enumerate(cev(e, R0 + e)):
            t = 2 * math.pi * k / n
            w = am * (math.sin(11 * t) + 0.45 * math.sin(17 * t + 1))
            kose = max(0, abs(x) - hx + 0.05) * max(0, abs(y) - hy + 0.05)
            L = math.hypot(x / (hx + e), y / (hy + e)) or 1
            nx, ny = (1 if abs(x) >= hx + e - R0 - e else 0) * (1 if x > 0 else -1), (1 if abs(y) >= hy + e - R0 - e else 0) * (1 if y > 0 else -1)
            nl = math.hypot(nx, ny) or 1
            X, Y = x + w * nx / nl, y + w * ny / nl
            if nx and ny:
                X, Y = X + nx * s_ * 0.10, Y + ny * s_ * 0.10
            zz = z - (0.045 * s_ * 2 if nx and ny else 0) + 0.012 * s_ * math.sin(5 * t)
            r_.append((X, Y, zz, max(-S_[0], min(S_[0], x - nx * e + nx * s_)), max(-S_[1], min(S_[1], y - ny * e + ny * s_))))
        Hal.append(r_)
    for r_ in Hal:
        vs += [q[:3] for q in r_]
    U = [duz(q[3], q[4], 0) for r_ in Hal for q in r_]
    vs.append((0, 0, 0.838 + kab(0, 0)))
    U.append((0.5, 0.5))
    m = len(vs) - 1
    for k in range(n):
        fs.append((m, k, (k + 1) % n))
    for i in range(len(Hal) - 1):
        for k in range(n):
            a, b = i * n + k, i * n + (k + 1) % n
            fs.append((a, a + n, b + n, b))
    # Altı da görünür: ters yüz
    fs2 = fs + [f[::-1] for f in fs[n * 7:]]
    for f in fs2:
        us += [U[i] for i in f]
    p.append(mw.raw("ortu", vs, fs2, t_ortu, 80, uv=us))
    # Dantel: etek ucunda dişler
    son = Hal[-1]
    vd, fd = [], []
    for k in range(n):
        A, B_ = Vector(son[k][:3]), Vector(son[(k + 1) % n][:3])
        b = len(vd)
        for q in range(5):
            t = q / 4
            c = A.lerp(B_, t)
            vd += [tuple(c + Vector((0, 0, 0.002))), tuple(c - Vector((0, 0, 0.014 + 0.028 * math.sin(math.pi * t))))]
        for q in range(4):
            f = (b + 2 * q, b + 2 * q + 1, b + 2 * q + 3, b + 2 * q + 2)
            fd += [f, f[::-1]]
    p.append(mw.raw("dantel", vd, fd, t_dantel, 80))
    # Katlı mavi gömlek
    gx, gy, gz = -0.420, -0.110, 0.845
    p.append(mw.rr("gomlek", (gx, gy, gz), [(0.300, 0.250, 0.03, 0), (0.320, 0.270, 0.036, 0.018), (0.320, 0.270, 0.036, 0.040), (0.296, 0.246, 0.030, 0.056)], t_gomlek_mavi, s=3, ang=70))
    p.append(mw.rr("gomlek", (gx, gy + 0.004, gz + 0.052), [(0.286, 0.240, 0.03, 0), (0.304, 0.256, 0.036, 0.016), (0.300, 0.252, 0.036, 0.034), (0.272, 0.226, 0.030, 0.044)], t_gomlek_mavi, s=3, ang=70))
    zt = gz + 0.096
    p.append(mw.cb("pat", (gx, gy - 0.030, zt + 0.001), (0.030, 0.185, 0.004), t_gomlek_pembe if False else t_gomlek_mavi, 0.001))
    for k in range(3):
        p.append(mw.sphere("dugme", (gx, gy + 0.030 - 0.055 * k, zt + 0.004), (0.012, 0.012, 0.006), t_kagit, segs=8))
    for q in (-1, 1):
        p.append(mw.slab("yaka", [(gx + q * a, gy + b) for a, b in ([(0.004, 0.040), (0.066, 0.056), (0.058, 0.102), (0.006, 0.098)] if q > 0 else [(0.006, 0.098), (0.058, 0.102), (0.066, 0.056), (0.004, 0.040)])], 0.013, t_gomlek_mavi, 0.004, "z", (0, 0, zt)))
    # Ütü
    ux, uy, uz = 0.110, -0.060, 0.846
    tab = [(-0.150, 0.000), (-0.095, -0.046), (-0.020, -0.062), (0.080, -0.062), (0.105, -0.050), (0.105, 0.050), (0.080, 0.062), (-0.020, 0.062), (-0.095, 0.046)]
    ol = lambda k: [(ux + x * k, uy + y * k) for x, y in tab]
    p.append(mw.slab("taban", ol(1.0), 0.018, t_krom, 0.004, "z", (0, 0, uz)))
    for k, z0, h, m in ((0.94, 0.018, 0.030, t_krom), (0.84, 0.048, 0.022, t_krem), (0.66, 0.070, 0.016, t_krem)):
        p.append(mw.slab("govde", ol(k), h, m, 0.008, "z", (0, 0, uz + z0)))
    p.append(mw.rod("kulp", [(ux - 0.070, uy, uz + 0.080), (ux - 0.062, uy, uz + 0.135), (ux - 0.020, uy, uz + 0.152), (ux + 0.050, uy, uz + 0.150), (ux + 0.074, uy, uz + 0.125), (ux + 0.070, uy, uz + 0.080)], [0.013, 0.014, 0.0175, 0.0175, 0.014, 0.013], t_slot_kirmizi, n=10, sub=3))
    p.append(mw.spin("dugme", (ux - 0.005, uy, uz + 0.086), [(0.026, 0), (0.026, 0.010), (0.018, 0.016), (0, 0.017)], t_pirinc, 16, ang=50))
    p.append(mw.rod("kablo", [(ux + 0.078, uy, uz + 0.115), (ux + 0.130, uy + 0.010, uz + 0.120), (ux + 0.180, uy + 0.050, uz + 0.060), (ux + 0.250, uy + 0.060, uz + 0.010), (ux + 0.310, uy + 0.140, uz + 0.012), (ux + 0.230, uy + 0.200, uz + 0.010), (ux + 0.140, uy + 0.170, uz + 0.010)], 0.0072, t_sicim, n=6, sub=3))
    return "Alarm_TableCover", sigdir_kutu(p, "Alarm_TableCover", "xy")


@yeni(boy=2048)
def alarm_bar_sheet():
    # Barın raflarını örten çamaşır ipi: iki krem çarşaf, birleşim yerinde üç havlu. Köken ipin ortası; aşağı sarkar.
    p = []
    ip = lambda x: 0.004 - 0.016 * (1 - (x / 1.46) ** 2)
    p.append(mw.rod("ip", [(x, 0, ip(x)) for x in (-1.460 + 2.92 * i / 12 for i in range(13))], 0.0060, t_ip, n=6))
    for s_ in (-1, 1):
        p.append(yana(mw.spin("rozet", (0, 0, 0), [(0.034, 0), (0.034, 0.006), (0.024, 0.012), (0.012, 0.014), (0.010, 0.030), (0.017, 0.036), (0.013, 0.046), (0, 0.048)], t_pirinc_antik, 16, "y", ang=50), -s_, s_ * 1.500, 0, 0.001))
    for k, (x0, x1, H) in enumerate(((-1.455, 0.030, 1.440), (-0.030, 1.455, 1.420))):
        nx, sat = 44, []
        for j, v in enumerate((0, 0.02, 0.08, 0.20, 0.36, 0.54, 0.72, 0.88, 1.0)):
            r_ = []
            for i in range(nx + 1):
                u = i / nx
                sark = 0.050 * math.sin(math.pi * u * 3) ** 2 * (1 - v) ** 2
                kiv = (0.010 + 0.045 * v) * (0.7 * math.sin(u * 25 + k * 2 + v * 0.8) + 0.3 * math.sin(u * 47 + k))
                r_.append((x0 + (x1 - x0) * u, max(-0.060, min(0.088, 0.012 + kiv)), ip(x0 + (x1 - x0) * u) + 0.006 - sark - v * H - 0.030 * v * math.sin(u * 6 + k * 3) ** 2))
            sat.append(r_)
        p.append(kabuk("carsaf", sat[::-1], t_carsaf, 0.008, ang=80))
        for u in (0.03, 0.335, 0.665, 0.97):
            x = x0 + (x1 - x0) * u
            mandal(p, x, -0.004, ip(x) + 0.012, 0.075)
    for x, w, h, m, sr, sm in ((-0.300, 0.300, 0.520, t_havlu, [(0.80, 0.84), (0.88, 0.92)], t_kirmizi_et), (0.0, 0.270, 0.480, t_potikare, (), None), (0.290, 0.290, 0.520, t_havlu, [(0.80, 0.84), (0.88, 0.92)], t_mavi_et)):
        asili(p, x, -0.090, ip(x) + 0.004, w, h, m, sr, sm, 0.020, x * 7, 0.010)
        for q in (-0.40, 0.40):
            p.append(mw.cb("kopru", (x + q * w, -0.048, ip(x) + 0.004), (0.010, 0.095, 0.012), t_mandal, 0.002))
            mandal(p, x + q * w, -0.094, ip(x) + 0.012, 0.070)
    return "Alarm_BarSheet", sigdir_kutu(butce(p, 9000), "Alarm_BarSheet")


@yeni(boy=512)
def alarm_shirt():
    # Katlıyormuş gibi yapan müşterinin elindeki çizgili gömlek: önü açık, yakalı, düğmeli. Köken ortası, ince.
    p = []
    def yarim(s_):
        q = [(0.030, -0.170), (0.150, -0.165), (0.140, -0.030), (0.142, 0.060), (0.190, 0.018), (0.236, 0.078), (0.140, 0.172), (0.066, 0.186), (0.052, 0.150)]
        q = [(s_ * a, b) for a, b in q]
        return q if s_ > 0 else q[::-1]
    arka = [(-0.146, -0.150), (0.146, -0.150), (0.136, 0.060), (0.130, 0.170), (0.050, 0.182), (-0.050, 0.182), (-0.130, 0.170), (-0.136, 0.060)]
    p.append(mw.slab("arka", arka, 0.006, t_cizgili, 0.002, "y", (0, 0.010, 0)))
    for s_ in (-1, 1):
        p.append(mw.slab("on", yarim(s_), 0.009, t_cizgili, 0.003, "y", (0, 0.002, 0)))
        a, b = Vector((s_ * 0.190, 0, 0.018)), Vector((s_ * 0.236, 0, 0.078))
        p.append(mw.rod("manset", [(a.x, -0.003, a.z), (b.x, -0.003, b.z)], 0.012, t_cizgili, n=8, flat=(1, 1)))
        y = [(s_ * 0.050, 0.146), (s_ * 0.092, 0.124), (s_ * 0.104, 0.170), (s_ * 0.044, 0.190), (s_ * 0.030, 0.180)]
        p.append(mw.slab("yaka", y if s_ > 0 else y[::-1], 0.007, t_cizgili, 0.002, "y", (0, -0.007, 0)))
        for z in (-0.135, -0.080, -0.025, 0.030, 0.085):
            p.append(mw.sphere("dugme", (s_ * (0.042 + 0.010 * (z + 0.13)), -0.0075, z), (0.011, 0.005, 0.011), t_kagit, segs=8)) if s_ < 0 else None
    p.append(mw.rod("ense", [(-0.050, 0.004, 0.186), (0, 0.006, 0.180), (0.050, 0.004, 0.186)], 0.008, t_cizgili, n=6, sub=2))
    p.append(mw.puck("cep", (0.098, -0.0070, 0.040), 0.050, 0.054, 0.003, 0.006, t_cizgili, 0.001, 2, "y", steps=1))
    return "Alarm_Shirt", sigdir_kutu([o for o in p if o], "Alarm_Shirt")


t_carsaf = T("T_Carsaf", rgb(244, 234, 216), "kumas", rgb(234, 220, 196), puruz=0.95, kabart=0.35, kir=0.15)
t_cizgili = T("T_GomlekCizgili", rgb(236, 220, 190), "cizgi", rgb(128, 150, 184), puruz=0.92, olcek=34, kabart=0.3, kir=0.12)
t_cicekli_bez = T("T_CicekliBez", rgb(246, 230, 204), "puan", rgb(218, 116, 104), puruz=0.92, olcek=26, kir=0.12)


# --- 41: ikaz lambası ---
t_ikaz_sac = T("T_IkazSac", rgb(70, 84, 102), "tas", rgb(60, 72, 90), puruz=0.45, kenar=0.45, kenar_renk=rgb(150, 112, 90), pas=0.12, kir=0.35, olcek=1.4)
t_ikaz_ekran = T("T_IkazEkran", rgb(48, 10, 14), puruz=0.12, kir=0.0)


@yeni(boy=1024)
def alarm_beacon():
    # Duvardaki ikaz kutusu: perçinli sac, kırmızı cam ekran (sayı Unity'de y=-0,079'a yazılır), kafesli lamba. Arka yüz y=0.
    p = []
    p.append(mw.puck("kasa", (0, 0, 0.0), 0.530, 0.330, 0.066, 0.030, t_ikaz_sac, 0.010, 4, "y", steps=2))
    for s_ in (-1, 1):
        p.append(mw.puck("kulak", (s_ * 0.262, 0, 0), 0.090, 0.300, 0.012, 0.030, t_ikaz_sac, 0.003, 4, "y", steps=1))
        for z in (-0.112, 0.112):
            vida(p, s_ * 0.287, -0.012, z, t_pirinc, 0.0125)
    p.append(mw.sweep("cerceve", mw.mitre([(-0.215, -0.085), (0.215, -0.085), (0.215, 0.085), (-0.215, 0.085)]), [(0.0, 0.0), (0.0, 0.009), (-0.006, 0.0125), (-0.022, 0.0125), (-0.028, 0.008), (-0.028, 0.0)], t_celik, plane="xz", loc=(0, -0.064, 0.012), ang=45))
    p.append(mw.puck("ekran", (0, -0.065, 0.012), 0.440, 0.180, 0.0035, 0.006, t_ikaz_ekran, 0.001, 2, "y", steps=1))
    for x in (-0.226, 0.226):
        for z in (-0.084, 0.108):
            vida(p, x, -0.076, z, t_celik, 0.0075)
    for x, z in [(-0.200 + 0.100 * k, 0.140) for k in range(5)] + [(-0.200, -0.140), (0.200, -0.140), (-0.248, 0.05), (0.248, 0.05), (-0.248, -0.04), (0.248, -0.04)]:
        p.append(mw.spin("percin", (x, -0.064, z), [(0.0095, 0), (0.007, 0.006), (0, 0.0075)], t_celik, 8, "y", ang=80))
    p.append(mw.puck("izgara", (0, -0.064, -0.126), 0.240, 0.050, 0.006, 0.010, t_krem, 0.002, 3, "y", steps=1))
    for q in (-0.014, 0.0, 0.014):
        p.append(mw.cb("yarik", (0, -0.071, -0.126 + q), (0.150, 0.004, 0.006), t_siyah, 0))
        p.append(mw.cb("dudak", (0, -0.073, -0.121 + q), (0.156, 0.007, 0.004), t_krem, 0.001))
    # Lamba
    cy = -0.100
    p.append(mw.cb("raf", (0, -0.075, 0.168), (0.250, 0.150, 0.018), t_ikaz_sac, 0.005))
    p.append(mw.spin("halka", (0, cy, 0.170), [(0.104, 0), (0.104, 0.036), (0.099, 0.042), (0.070, 0.043)], t_krem, 28, ang=45))
    for k in range(6):
        a = math.radians(-150 + 24 * k + 0)
        o = mw.spin("vida", (0, 0, 0), [(0.007, 0), (0.005, 0.003), (0, 0.0035)], t_pirinc, 8, "y")
        o.data.transform(Matrix.Translation((0.103 * math.cos(a), cy + 0.103 * math.sin(a), 0.190)) @ Matrix.Rotation(a + math.pi / 2, 4, "Z"))
        p.append(o)
    prof = [(0.076, 0.212), (0.078, 0.220), (0.076, 0.290), (0.068, 0.322), (0.046, 0.346), (0.020, 0.357), (0, 0.359)]
    n = 36
    p.append(halkalar("lamba", [[((r - (0.0022 if k % 2 and z < 0.30 else 0)) * math.cos(2 * math.pi * k / n), cy + (r - (0.0022 if k % 2 and z < 0.30 else 0)) * math.sin(2 * math.pi * k / n), z) for k in range(n)] for r, z in prof[:-1]], alarm_red, ang=70))
    for z in (0.228, 0.296):
        p.append(mw.torus("kafes", (0, cy, z), 0.097, 0.0050, t_celik_eski))
    for k in range(6):
        a = math.radians(30 + 60 * k)
        c, s = math.cos(a), math.sin(a)
        p.append(mw.rod("tel", [(0.097 * c, cy + 0.097 * s, 0.206), (0.097 * c, cy + 0.097 * s, 0.300), (0.078 * c, cy + 0.078 * s, 0.343), (0.040 * c, cy + 0.040 * s, 0.366), (0, cy, 0.371)], 0.0048, t_celik_eski, n=6, sub=2))
    p.append(mw.sphere("tepe", (0, cy, 0.370), (0.026, 0.026, 0.014), t_celik_eski, segs=8))
    return "Alarm_Beacon", sigdir_kutu(p, "Alarm_Beacon")


@asset
def alarm_marker():
    # Saklanmayı bekleyen şeyin üstünde zıplayan ok (bugünkü işaret korunur), kenarları tombul. Köken ucu.
    q = [(0, 0), (0.11, 0.13), (0.045, 0.13), (0.045, 0.26), (-0.045, 0.26), (-0.045, 0.13), (-0.11, 0.13)]
    return "Alarm_Marker", sigdir_kutu([mw.slab("ok", q, 0.050, alarm_red, 0.012, "y", (0, 0.025, 0))], "Alarm_Marker")


# --- 42: sivil polis ipuçları ---
t_kanvas = T("T_Kanvas", rgb(216, 192, 152), "kumas", rgb(188, 160, 118), puruz=0.95, kabart=0.6, kir=0.25)
t_deri_kizil = T("T_DeriKizil", rgb(160, 60, 48), "tas", rgb(132, 42, 34), puruz=0.5, kabart=0.2, kenar=0.25, kenar_renk=rgb(198, 110, 92), kir=0.2)
t_iplik = T("T_Iplik", rgb(244, 226, 186), puruz=0.9)
t_bot = T("T_BotSiyah", rgb(36, 34, 36), "tas", rgb(28, 26, 28), puruz=0.32, kenar=0.35, kenar_renk=rgb(92, 88, 88), kir=0.10, olcek=3, kabart=0.10)
t_gomlek_kum = T("T_GomlekKum", rgb(228, 212, 184), "kumas", rgb(214, 194, 162), puruz=0.92, kabart=0.4, kir=0.12)


@yeni(boy=1024)
def cop_bag():
    # Kanvas torba: içinde tek katlı gömlek, kızıl deri saplar ve taban. Köken sapın tepesi (elin tuttuğu yer).
    n, rings = 28, []
    prof = [(-0.170, 0.146, 0.047), (-0.200, 0.147, 0.048), (-0.260, 0.145, 0.044), (-0.330, 0.150, 0.041), (-0.400, 0.155, 0.046), (-0.470, 0.154, 0.050), (-0.520, 0.150, 0.050)]
    def hal(z, w, d, kr=1.0):
        r_ = []
        for j in range(n):
            t = 2 * math.pi * j / n
            c, s_ = math.cos(t), math.sin(t)
            r_.append((w * math.copysign(abs(c) ** 0.75, c), (d + kr * 0.006 * math.sin(5 * t + z * 34)) * math.copysign(abs(s_) ** 0.9, s_), z + 0.014 * (c * c) * (1 if z > -0.19 else 0)))
        return r_
    p = [halkalar("torba", [hal(*q) for q in prof], t_kanvas, ang=80, caps=(False, False)),
         halkalar("ic", [hal(z, w - 0.006, d - 0.006) for z, w, d in ((-0.280, 0.144, 0.043), (-0.200, 0.146, 0.047), (-0.170, 0.146, 0.047))], t_kanvas, ang=80, caps=(True, False)),
         halkalar("agiz", [hal(z, w, d) for z, w, d in ((-0.166, 0.142, 0.043), (-0.163, 0.146, 0.047), (-0.166, 0.150, 0.051), (-0.186, 0.1505, 0.0515), (-0.188, 0.147, 0.048))], t_kanvas, ang=80, caps=(False, False)),
         halkalar("taban", [hal(z, w, d, 0.4) for z, w, d in ((-0.512, 0.1515, 0.0515), (-0.514, 0.1545, 0.054), (-0.560, 0.150, 0.052), (-0.570, 0.140, 0.044))], t_deri_kizil, ang=60, caps=(False, True))]
    for q in p:
        pass
    # Saplar
    for y in (-0.050, 0.044):
        p.append(mw.rod("sap", [(-0.070, y, -0.222), (-0.068, y, -0.160), (-0.050, y * 0.6, -0.080), (-0.022, y * 0.22, -0.014), (0.022, y * 0.22, -0.014), (0.050, y * 0.6, -0.080), (0.068, y, -0.160), (0.070, y, -0.222)], 0.0095, t_deri_kizil, n=8, sub=2, flat=(1.5, 0.42)))
        for x in (-0.070, 0.070):
            yy = y - 0.004 if y < 0 else y + 0.004
            p.append(mw.sphere("percin", (x, yy, -0.206), (0.016, 0.008, 0.016), t_pirinc, segs=8))
    for z in (-0.180, -0.521):
        for k in range(26):
            t = math.pi + math.pi * (k + 0.5) / 26
            c, s_ = math.cos(t), math.sin(t)
            x, y = 0.151 * math.copysign(abs(c) ** 0.75, c), -0.0535 * abs(s_) ** 0.9
            if abs(x) < 0.125:
                p.append(mw.cb("dikis", (x, y - 0.002, z + (0.014 * c * c if z > -0.19 else 0)), (0.0062, 0.0014, 0.0016), t_iplik, 0))
    # İçinde tek gömlek: yakası görünür
    p.append(mw.rr("gomlek", (0.010, 0, -0.245), [(0.200, 0.070, 0.02, 0), (0.205, 0.074, 0.024, 0.050), (0.180, 0.056, 0.020, 0.072)], t_gomlek_mavi, s=3, ang=70))
    for s_ in (-1, 1):
        q = [(0.010 + s_ * a, b) for a, b in ((0.002, -0.180), (0.042, -0.196), (0.058, -0.160), (0.020, -0.148))]
        p.append(mw.slab("yaka", q if s_ > 0 else q[::-1], 0.006, t_gomlek_mavi, 0.002, "y", (0, -0.022, 0)))
    return "Cop_Bag", sigdir_kutu(p, "Cop_Bag")


@yeni(boy=512)
def cop_laundry():
    # Ütülü, dimdik katlı çamaşır: üstte yakalı krem gömlek. Köken altı, ortası.
    p, z = [], 0.0
    for k, (m, h, dw) in enumerate(((t_havlu_pembe, 0.024, 0.0), (t_orgu_yesil, 0.020, -0.004), (t_orgu_krem, 0.024, -0.002), (t_gomlek_mavi, 0.020, -0.006), (t_potikare_kizil, 0.024, -0.002))):
        katli(p, 0.002 * (-1) ** k, 0, z, 0.345 + dw, 0.262 + dw, h, m, 0.6 * (-1) ** k)
        z += h
    p.append(mw.rr("gomlek", (0, 0, z), [(0.316, 0.236, 0.024, 0), (0.336, 0.256, 0.030, 0.010), (0.332, 0.252, 0.030, 0.022), (0.300, 0.220, 0.024, 0.030)], t_gomlek_kum, s=3, ang=75))
    zt = z + 0.030
    p.append(mw.cb("pat", (0, -0.030, zt + 0.0004), (0.030, 0.160, 0.003), t_gomlek_kum, 0.001))
    for k in range(3):
        p.append(mw.sphere("dugme", (0, 0.020 - 0.050 * k, zt + 0.003), (0.011, 0.011, 0.005), t_kagit, segs=8))
    p.append(mw.puck("cep", (0.088, -0.020, zt - 0.001), 0.066, 0.070, 0.003, 0.006, t_gomlek_kum, 0.001, 2, steps=1))
    for s_ in (-1, 1):
        q = [(s_ * a, b) for a, b in ((0.002, 0.030), (0.064, 0.044), (0.066, 0.096), (0.004, 0.098))]
        p.append(mw.slab("yaka", q if s_ > 0 else q[::-1], 0.011, t_gomlek_kum, 0.003, "z", (0, 0, zt - 0.001)))
    p.append(mw.rod("yaka_ust", [(-0.060, 0.094, zt + 0.004), (0, 0.104, zt + 0.006), (0.060, 0.094, zt + 0.004)], 0.008, t_gomlek_kum, n=6, sub=2))
    return "Cop_Laundry", sigdir_kutu(p, "Cop_Laundry")


t_orgu_krem = T("T_OrguKrem", rgb(240, 226, 196), "orgu", rgb(206, 184, 146), puruz=0.95, olcek=60, kabart=0.9, kir=0.12)
t_potikare_kizil = T("T_PotikareKizil", rgb(240, 220, 200), "potikare", rgb(178, 58, 56), puruz=0.92, olcek=30, kabart=0.4, kir=0.10)


@yeni(boy=512)
def cop_boot():
    # Polis postalının ayağı: dişli kalın taban, dikişli burun. Köken yerde, bileğin altında; burnu -Y. İçinde karakterin ayakkabısı durur.
    ust = [_boot_ring(z, f, b, h, 20) for z, f, b, h in ((0.022, 0.222, 0.060, 0.064), (0.050, 0.226, 0.062, 0.067), (0.078, 0.212, 0.062, 0.066), (0.096, 0.172, 0.062, 0.063), (0.122, 0.112, 0.064, 0.062), (0.150, 0.092, 0.068, 0.064))]
    p = [halkalar("yuz", ust, t_bot, ang=70, caps=(True, True))]
    taban = [_boot_ring(z, f, b, h, 32) for z, f, b, h in ((0.010, 0.226, 0.064, 0.066), (0.012, 0.232, 0.069, 0.071), (0.028, 0.232, 0.069, 0.071), (0.031, 0.226, 0.064, 0.066))]
    p.append(halkalar("taban", taban, t_lastik, ang=40))
    for k, q in enumerate(_boot_ring(0.0, 0.226, 0.063, 0.065, 22)):
        a = math.degrees(math.atan2(q[1] + 0.08, q[0]))
        p.append(mw.cb("dis", (q[0] * 0.90, -0.0815 + (q[1] + 0.0815) * 0.95, 0.010), (0.022, 0.016, 0.020), t_lastik, 0, rot=(0, 0, a)))
    # Burun dikişi ve bağcık
    p.append(mw.rod("burun", [(-0.060, -0.128, 0.052), (-0.050, -0.150, 0.082), (0, -0.166, 0.0985), (0.050, -0.150, 0.082), (0.060, -0.128, 0.052)], 0.0034, t_bot, n=5, sub=3))
    for k in range(4):
        y, z = -0.146 + k * 0.016, 0.106 + k * 0.0115
        for s_ in (-1, 1):
            p.append(mw.rod("bag", [(-s_ * 0.030, y, z), (0, y - 0.005, z + 0.007), (s_ * 0.030, y + 0.014, z + 0.010)], 0.0036, t_siyah, n=5))
            p.append(mw.sphere("kus", (s_ * 0.034, y + 0.002, z - 0.001), (0.011, 0.008, 0.010), t_krom, segs=6))
    return "Cop_Boot", sigdir_kutu(p, "Cop_Boot")


@yeni(boy=512)
def cop_boot_shaft():
    # Postalın koncu: baldırla döner; kapitone bilek, bağcık, arkada çekme halkası. Köken yerde, bileğin altında; önü -Y.
    R_ = [_boot_ring(z, f, b, h, 22) for z, f, b, h in ((0.105, 0.084, 0.060, 0.058), (0.130, 0.090, 0.067, 0.064), (0.190, 0.092, 0.071, 0.066), (0.226, 0.093, 0.074, 0.068), (0.230, 0.098, 0.079, 0.0725), (0.246, 0.100, 0.080, 0.073), (0.262, 0.097, 0.078, 0.071), (0.266, 0.090, 0.072, 0.065))]
    p = [halkalar("konc", R_, t_bot, ang=60)]
    for s_ in (-1, 1):
        p.append(mw.rod("yan", [(s_ * 0.036, -0.076, 0.112), (s_ * 0.036, -0.084, 0.170), (s_ * 0.036, -0.086, 0.228)], 0.0045, t_bot, n=5, sub=2))
        for k in range(4):
            z = 0.128 + k * 0.027
            p.append(mw.sphere("kus", (s_ * 0.029, -0.0905, z), (0.011, 0.007, 0.011), t_krom, segs=6))
            p.append(mw.rod("bag", [(-s_ * 0.028, -0.093, z), (0, -0.0985, z + 0.013), (s_ * 0.028, -0.093, z + 0.026)], 0.0036, t_siyah, n=5))
    p.append(mw.rod("cekme", [(-0.008, 0.074, 0.226), (-0.008, 0.079, 0.262), (0.008, 0.079, 0.262), (0.008, 0.074, 0.226)], 0.0045, t_bot, n=5, sub=2))
    return "Cop_BootShaft", sigdir_kutu(p, "Cop_BootShaft")


# --- 43: haraç zarfı ve sopa ---
t_zarf = T("T_Zarf", rgb(188, 130, 74), "tas", rgb(162, 104, 54), puruz=0.72, olcek=5, kabart=0.20, kenar=0.35, kenar_renk=rgb(222, 172, 116), kir=0.30)
t_sopa = T("T_Sopa", rgb(170, 92, 44), "ahsap", rgb(112, 52, 20), puruz=0.30, kabart=0.2, kenar=0.20, kenar_renk=rgb(222, 168, 110), kir=0.30)


@yeni(boy=1024)
def dev_envelope():
    # Haraç zarfı: dikişli deri kapak, taçlı kırmızı mühür, içinden taşan uydurma paralar. Tutma noktası ortada.
    p = [mw.rr("zarf", (0, 0, 0), [(0.276, 0.180, 0.012, -0.0130), (0.296, 0.200, 0.018, -0.0070), (0.300, 0.204, 0.020, 0.0), (0.294, 0.198, 0.018, 0.0060), (0.276, 0.180, 0.012, 0.0095)], t_zarf, s=3, ang=60)]
    # Zarf katları
    for s_ in (-1, 1):
        q = [(s_ * 0.146, -0.098), (s_ * 0.146, 0.098), (s_ * 0.012, -0.004)]
        p.append(mw.slab("kat", q if s_ < 0 else q[::-1], 0.0016, t_zarf, 0.0005, "z", (0, 0, 0.0090))) if False else None
        p.append(mw.rod("kirik", [(s_ * 0.142, -0.094, 0.0085), (s_ * 0.080, -0.050, 0.0105), (s_ * 0.020, -0.010, 0.0112)], 0.0016, t_zarf, n=4))
    for k in range(5):
        a = -7 + 4 * k
        M_ = Matrix.Translation((0.010 * (k - 2), 0.080 + 0.007 * k, -0.004 + 0.0026 * k)) @ Matrix.Rotation(math.radians(a), 4, "Z") @ Matrix.Scale(1.50, 4)
        L, W = 0.158, 0.110
        q = [(-L / 2, -W / 2), (L / 2, -W / 2), (L / 2, W / 2), (-L / 2, W / 2)]
        vs = [tuple(M_ @ Vector((u, v, h))) for h in (0, 0.0011) for u, v in q]
        p.append(mw.raw("para", vs, [(3, 2, 1, 0), (4, 5, 6, 7)] , t_para, 30, uv=[(0, 1), (1, 1), (1, 0), (0, 0), (0, 0), (1, 0), (1, 1), (0, 1)]))
    # Kapak ve dikiş
    kp = [(-0.146, 0.098), (-0.140, 0.080), (-0.022, -0.022), (0.022, -0.022), (0.140, 0.080), (0.146, 0.098)]
    p.append(mw.slab("kapak", kp, 0.0042, t_zarf, 0.0014, "z", (0, 0, 0.0085)))
    dikis(p, [(-0.130, 0.080, 0.0128), (-0.020, -0.013, 0.0128)], (0, 0, 1), t_iplik, 0.008, 0.005, 0.0018, 0.0005)
    dikis(p, [(0.020, -0.013, 0.0128), (0.130, 0.080, 0.0128)], (0, 0, 1), t_iplik, 0.008, 0.005, 0.0018, 0.0005)
    # Mühür
    n = 28
    R_ = lambda r, z, k: [((r + k * 0.0028 * math.sin(7 * 2 * math.pi * j / n)) * math.cos(2 * math.pi * j / n), -0.016 + (r + k * 0.0028 * math.sin(7 * 2 * math.pi * j / n)) * math.sin(2 * math.pi * j / n), z) for j in range(n)]
    p.append(halkalar("muhur", [R_(0.034, 0.0120, 1), R_(0.036, 0.0140, 1), R_(0.032, 0.0166, 0.8), R_(0.025, 0.0162, 0), R_(0.024, 0.0148, 0)], t_muhur, ang=60, caps=(False, True)))
    tac = [(-0.013, -0.010), (0.013, -0.010), (0.016, 0.009), (0.007, 0.000), (0.0, 0.012), (-0.007, 0.000), (-0.016, 0.009)]
    p.append(mw.slab("tac", tac, 0.0018, t_muhur, 0.0005, "z", (0, -0.017, 0.0147)))
    return "Dev_Envelope", sigdir_kutu([o for o in p if o], "Dev_Envelope")


@yeni(boy=1024)
def dev_bat():
    # Sopa: boyu Y'de 0,8 m, köken ortada; keten sargılı sap, yıpranmış cilalı ahşap.
    prof = [(0, 0.400), (0.016, 0.398), (0.027, 0.390), (0.0325, 0.372), (0.0340, 0.335), (0.0330, 0.230), (0.0290, 0.110), (0.0225, -0.020), (0.0175, -0.130), (0.0155, -0.200), (0.0150, -0.360), (0.0180, -0.370), (0.0250, -0.376), (0.0270, -0.384), (0.0260, -0.394), (0.018, -0.399), (0, -0.400)]
    p = [mw.spin("sopa", (0, 0, 0), [(r, -y) for r, y in prof], t_sopa, 22, "y", ang=60)]
    for k in range(9):
        y = -0.350 + k * 0.0205
        p.append(mw.spin("sargi", (0, 0, 0), [(0.0152, -(y + 0.0215)), (0.0182, -(y + 0.019)), (0.0188, -(y + 0.006)), (0.0176, -(y - 0.001)), (0.0152, -(y - 0.002))], t_keten, 16, "y", ang=60))
    p.append(mw.rod("uc", [(0.016, -0.158, 0.006), (0.021, -0.150, 0.004), (0.022, -0.138, -0.004)], 0.0022, t_keten, n=4))
    return "Dev_Bat", sigdir_kutu(p, "Dev_Bat")
