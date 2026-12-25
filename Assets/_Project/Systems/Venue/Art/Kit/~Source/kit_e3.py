# E3 (#194): gazino ve bar eşyaları (grup 21-34). kit_e2.py'den sonra aynı ad alanında çalışır.


t_cuha = T("T_Cuha", rgb(34, 90, 52), "kece", rgb(26, 74, 42), puruz=0.97, kabart=0.5, kir=0.06, oynak=0.05)
t_cuha_eski = T("T_CuhaEski", rgb(44, 92, 54), "kece", rgb(86, 104, 66), puruz=0.97, kabart=0.8, kir=0.45, oynak=0.14)
t_plastik_eski = T("T_PlastikEski", rgb(232, 222, 196), "tas", rgb(214, 196, 158), puruz=0.55, kenar=0.45, kenar_renk=rgb(150, 104, 66), pas=0.30, kir=0.6, olcek=1.4)
t_boru_krem = T("T_BoruKrem", rgb(222, 210, 180), puruz=0.45, kenar=0.40, kenar_renk=rgb(150, 92, 56), pas=0.85, kir=0.5)
t_maun = T("T_Maun", rgb(112, 56, 36), "ahsap", rgb(66, 28, 16), puruz=0.26, kabart=0.15, kenar=0.06, kir=0.12)
t_pirinc_antik = T("T_PirincAntik", rgb(214, 164, 78), puruz=0.32, metal=1.0, kir=0.30, oynak=0.06)
t_mese_koyu = T("T_MeseKoyu", rgb(172, 114, 64), "ahsap", rgb(118, 70, 34), puruz=0.40, kabart=0.3, kenar=0.18, kenar_renk=rgb(214, 164, 108), kir=0.15)
t_mese_kizil = T("T_MeseKizil", rgb(158, 92, 48), "ahsap", rgb(106, 54, 24), puruz=0.34, kabart=0.25, kenar=0.20, kenar_renk=rgb(206, 146, 90), kir=0.14)
t_kadife = T("T_Kadife", rgb(140, 18, 34), puruz=0.90, kenar=0.35, kenar_renk=rgb(186, 52, 64), kir=0.30, oynak=0.10)
t_kadife_fitil = T("T_KadifeFitil", rgb(206, 128, 62), "kumas", rgb(176, 100, 44), puruz=0.7, kabart=0.3, kir=0.05)
t_deri_yesil = T("T_DeriYesil", rgb(48, 88, 76), "tas", rgb(34, 68, 58), puruz=0.38, kenar=0.55, kenar_renk=rgb(196, 168, 118), pas=0.22, kir=0.35, olcek=1.2, kabart=0.2)
t_sunger = T("T_Sunger", rgb(232, 188, 92), "tas", rgb(206, 156, 64), puruz=1.0, olcek=9, kabart=0.8, kir=0.2)
t_slot_krem = T("T_SlotKrem", rgb(238, 220, 184), "tas", rgb(228, 206, 166), puruz=0.34, kenar=0.28, kenar_renk=rgb(150, 92, 58), kir=0.18, olcek=0.7)
t_slot_kirmizi = T("T_SlotKirmizi", rgb(168, 34, 38), puruz=0.28, kenar=0.10, kenar_renk=rgb(206, 120, 90), kir=0.12)
t_sac_yama = T("T_SacYama", rgb(172, 176, 178), "tas", rgb(142, 146, 150), puruz=0.42, metal=0.8, olcek=2.2, kir=0.2)
t_kadife_bordo = T("T_KadifeBordo", rgb(128, 24, 42), "kumas", rgb(102, 14, 30), puruz=0.95, kabart=0.4, kir=0.12)
t_sacak = T("T_Sacak", rgb(232, 206, 150), "kumas", rgb(200, 168, 108), puruz=0.95, kabart=0.5, kir=0.15)
t_mandal_yesil = T("T_MasaYesil", rgb(92, 108, 82), puruz=0.42, kenar=0.30, kenar_renk=rgb(170, 130, 96), kir=0.18)
t_monitor = T("T_Monitor", rgb(206, 190, 160), puruz=0.45, kir=0.12)
t_monitor_koyu = T("T_MonitorKoyu", rgb(178, 160, 130), puruz=0.5, kir=0.12)
t_pano_gri = T("T_PanoGri", rgb(112, 118, 110), puruz=0.45, kenar=0.12, kir=0.12)


def masa_ayak_x(p, x, m, dis_m, top=0.700, r=0.0190):
    """Katlanır masanın kısa kenar düzlemindeki çapraz iki borusu, mafsalı ve lastik uçları."""
    for s_ in (-1, 1):
        X = x + s_ * 0.021
        p.append(mw.rod("boru", [(X, -s_ * 0.392, 0.022), (X, -s_ * 0.372, 0.060), (X, -s_ * 0.325, 0.112), (X, s_ * 0.262, top - 0.055), (X, s_ * 0.300, top)], r, m, n=10, sub=2))
        p.append(mw.spin("uc", (X, -s_ * 0.392, 0), [(r + 0.0030, 0), (r + 0.0055, 0.005), (r + 0.0050, 0.040), (r + 0.0010, 0.047)], dis_m, 12, ang=50))
        o = mw.spin("mafsal", (X + s_ * r * 0.8, -0.020, 0.375), [(0.0250, 0), (0.0245, 0.006), (0.0140, 0.012), (0.0130, 0.016), (0, 0.018)], m, 14, "y", ang=45)
        dondur(o, 90 * s_)
        p.append(o)


# ---------------- E3.21 Oyun masaları ----------------
@yeni(boy=1024)
def table_plastic():
    # Köhne: çatlak plastik tabla, köşesinden vidalı yıpranmış çuha, çapraz paslı ayak. Üst yüzey eski yerinde.
    p = [mw.rr("tabla", (0, 0, 0), [(1.45, 0.80, 0.075, 0.684), (1.488, 0.838, 0.092, 0.690), (1.50, 0.85, 0.096, 0.704), (1.50, 0.85, 0.096, 0.742), (1.490, 0.840, 0.092, 0.752), (1.462, 0.812, 0.078, 0.7568), (1.42, 0.77, 0.060, 0.7572)], t_plastik_eski, s=6, ang=60)]
    rnd = random.Random(5)
    # Çuha: kenarı lif lif, köşeleri yuvarlak
    kenar = []
    yol = mw.rrect(1.32, 0.67, 0.045, 5)
    for a, b in zip(yol, yol[1:] + yol[:1]):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / 0.030))
        for k in range(n):
            t = k / n
            q = rnd.uniform(-0.006, 0.004) * (1 if k % 2 else -0.6)
            kenar.append((a[0] + (b[0] - a[0]) * t + a[2] * q, a[1] + (b[1] - a[1]) * t + a[3] * q))
    p.append(mw.slab("cuha", kenar, 0.0030, t_cuha_eski, 0.0010, loc=(0, 0, 0.7572), bottom=False))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mw.spin("vida", (sx * 0.632, sy * 0.306, 0.7598), [(0.0150, 0), (0.0145, 0.0012), (0.006, 0.0016), (0, 0.0016)], t_celik_eski, 12))
            p.append(mw.cb("yarik", (sx * 0.632, sy * 0.306, 0.7612), (0.0160, 0.0026, 0.0006), t_siyah, 0, rot=(0, 0, 40 * sx)))

    def catlak(pts, w, z=None, on=False):
        q = mw.mitre(pts, closed=False)
        n = len(q)
        ws = [w * (1 - 0.85 * i / (n - 1)) for i in range(n)]
        vs = [((x + s_ * nx * g, -0.4255, y + s_ * ny * g) if on else (x + s_ * nx * g, y + s_ * ny * g, z)) for (x, y, nx, ny), g in zip(q, ws) for s_ in (1, -1)]
        p.append(mw.raw("catlak", vs, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(n - 1)], t_siyah, 35, fix=True))

    catlak([(0.300, -0.412), (0.292, -0.372), (0.312, -0.338), (0.300, -0.300), (0.322, -0.262)], 0.0030, 0.7606)
    catlak([(0.300, 0.752), (0.292, 0.738), (0.306, 0.722), (0.299, 0.700)], 0.0030, on=True)
    catlak([(-0.735, 0.10), (-0.700, 0.088), (-0.676, 0.112)], 0.0024, 0.7578)
    # Alttaki sac kuşak ve ayaklar
    p.append(mw.sweep("kusak", mw.rrect(1.36, 0.71, 0.05, 4), [(0, 0.672), (0, 0.700), (-0.010, 0.700), (-0.010, 0.672)], t_boru_krem))
    for x in (-0.50, 0.50):
        masa_ayak_x(p, x, t_boru_krem, t_lastik)
    p.append(mw.rod("destek", [(-0.50, -0.020, 0.375), (0.50, -0.020, 0.375)], 0.0125, t_boru_krem, n=8))
    return "CasinoTable_Plastic", sigdir_kutu(p, "CasinoTable_Plastic")


def pirinc_kose(p, x, y, z, h, w, m, sx, sy, dis=0.0):
    """Masa köşesindeki kıvrık pirinç lama, dört vida."""
    for ek, yon in ((0, 0), (1, 1)):
        if yon == 0:
            p.append(mw.puck("lama", (x - sx * w / 2, y + sy * dis, z), w, h, 0.004, 0.006, m, 0.0015, 2, "y", rot=(0, 0, 0 if sy < 0 else 180), steps=1))
        else:
            p.append(mw.puck("lama", (x + sx * dis, y - sy * w / 2, z), w, h, 0.004, 0.006, m, 0.0015, 2, "y", rot=(0, 0, 90 if sx > 0 else -90), steps=1))
        for q in (-1, 1):
            o = mw.spin("vida", (0, 0, 0), [(0.0080, 0.0035), (0.0078, 0.0055), (0.004, 0.0075), (0, 0.0078)], m, 8, "y", ang=60)
            if yon == 0:
                o.location, o.rotation_euler = (x - sx * w / 2, y + sy * dis, z + q * h * 0.26), (0, 0, 0 if sy < 0 else math.pi)
            else:
                o.location, o.rotation_euler = (x + sx * dis, y - sy * w / 2, z + q * h * 0.26), (0, 0, math.pi / 2 if sx > 0 else -math.pi / 2)
            p.append(o)


@yeni(boy=1024)
def table_wood():
    # Düzgün: gönye köşeli meşe çerçeve, gömme çuha, incelen kare ayak, pirinç köşe lamaları.
    L, D, H = 1.6, 0.9, 0.781
    p = []
    yol = mw.mitre([(-L / 2, -D / 2), (L / 2, -D / 2), (L / 2, D / 2), (-L / 2, D / 2)])
    p.append(mw.sweep("cerceve", yol, [(-0.004, 0.722), (0, 0.728), (0, H - 0.010), (-0.003, H - 0.003), (-0.010, H), (-0.094, H), (-0.098, H - 0.004), (-0.098, 0.722)], t_mese_koyu, ang=40))
    p.append(mw.puck("cuha", (0, 0, 0.755), L - 0.194, D - 0.194, 0.0238, 0.002, t_cuha, 0.001, 1, steps=1))
    for sy in (-1, 1):
        p.append(mw.cb("etek", (0, sy * 0.392, 0.668), (1.34, 0.030, 0.112), t_mese_koyu, 0.004))
    for sx in (-1, 1):
        p.append(mw.cb("etek", (sx * 0.742, 0, 0.668), (0.030, 0.64, 0.112), t_mese_koyu, 0.004))
        for sy in (-1, 1):
            x, y = sx * 0.712, sy * 0.362
            p.append(mw.rr("ayak", (x, y, 0), [(0.064, 0.064, 0.006, 0, sx * 0.012, sy * 0.012), (0.070, 0.070, 0.008, 0.006, sx * 0.012, sy * 0.012), (0.106, 0.106, 0.010, 0.560), (0.112, 0.112, 0.010, 0.600), (0.112, 0.112, 0.010, 0.724)], t_mese_koyu, s=2, ang=40))
            pirinc_kose(p, sx * 0.768, sy * 0.418, 0.662, 0.088, 0.050, t_pirinc, sx, sy)
    p.append(mw.puck("alt", (0, 0, 0.716), L - 0.10, D - 0.10, 0.012, 0.004, t_mese_koyu, 0.001, 1, steps=1, bottom=True))
    return "CasinoTable_Wood", sigdir_kutu(p, "CasinoTable_Wood")


def tornali(p, x, y, h, r=0.056, n=18, agac=None):
    """Kabartmalı torna ayak: pirinç pabuç, incelen yivli gövde, soğan ve pirinç bilezik; h: üst."""
    agac = agac or t_maun
    k = r / 0.056
    p.append(mw.spin("pabuc", (x, y, 0), [(0.026 * k, 0), (0.031 * k, 0.003), (0.0335 * k, 0.010), (0.0330 * k, 0.058), (0.0365 * k, 0.062), (0.0370 * k, 0.074), (0.031 * k, 0.080)], t_pirinc_antik, n, ang=45))
    prof = [(0.0270, 0.078), (0.0300, 0.092), (0.0285, 0.104), (0.0340, 0.150), (0.0430, 0.330), (0.0440, 0.352), (0.0380, 0.366), (0.0360, 0.374), (0.0470, 0.388), (0.0520, 0.404), (0.0490, 0.424), (0.0400, 0.436), (0.0400, 0.446), (0.0530, 0.468), (0.0580, 0.500), (0.0560, 0.532), (0.0440, 0.556), (0.0400, 0.566)]
    f = (h - 0.150 - 0.078) / (0.566 - 0.078)
    p.append(mw.spin("govde", (x, y, 0), [(a * k, 0.078 + (b - 0.078) * f) for a, b in prof], agac, n, ang=42))
    z = 0.078 + (0.370 - 0.078) * f
    p.append(mw.spin("bilezik", (x, y, z), [(0.037 * k, -0.010), (0.0425 * k, -0.007), (0.0425 * k, 0.005), (0.037 * k, 0.008)], t_pirinc_antik, n, ang=50))
    z = 0.078 + (0.560 - 0.078) * f
    p.append(mw.spin("bilezik2", (x, y, z), [(0.040 * k, -0.008), (0.0480 * k, -0.005), (0.0480 * k, 0.007), (0.040 * k, 0.010)], t_pirinc_antik, n, ang=50))
    w = 0.108 * k
    p.append(mw.rr("blok", (x, y, 0), [(w - 0.010, w - 0.010, 0.010, h - 0.152), (w, w, 0.012, h - 0.146), (w, w, 0.012, h)], agac, s=2, ang=45))


@yeni(boy=1024)
def table_cozy():
    # Cozy: yuvarlak köşeli profilli maun kenar, pirinç fitil, gömme çuha, kabartmalı torna ayak.
    L, D = 1.6, 0.9
    yol = mw.rrect(L, D, 0.150, 8)
    kenar = [(-0.020, 0.700), (-0.004, 0.706), (0.0, 0.718), (-0.004, 0.730), (-0.013, 0.738), (-0.008, 0.746), (0.0, 0.760), (0.0, 0.782), (-0.008, 0.798), (-0.022, 0.8075), (-0.040, 0.8080), (-0.066, 0.8055), (-0.074, 0.796), (-0.076, 0.700)]
    p = [mw.sweep("kenar", yol, kenar, t_maun, ang=50)]
    p.append(mw.sweep("fitil", yol, [(-0.0735, 0.790), (-0.0735, 0.8035), (-0.0765, 0.8052), (-0.0815, 0.8042), (-0.0830, 0.8015), (-0.0830, 0.790)], t_pirinc, ang=60))
    p.append(mw.puck("cuha", (0, 0, 0.775), L - 0.160, D - 0.160, 0.0258, 0.072, t_cuha, 0.002, 7, steps=1))
    p.append(mw.puck("alt", (0, 0, 0.700), L - 0.10, D - 0.10, 0.010, 0.098, t_maun, 0.001, 4, steps=1, bottom=True))
    for sy in (-1, 1):
        p.append(mw.cb("etek", (0, sy * 0.355, 0.650), (1.28, 0.028, 0.110), t_maun, 0.004))
        p.append(mw.rod("cita", [(-0.62, sy * 0.370, 0.602), (0.62, sy * 0.370, 0.602)], 0.0080, t_maun, n=6))
        p.append(mw.puck("pano", (0, sy * 0.369, 0.655), 1.10, 0.060, 0.005, 0.012, t_maun, 0.002, 3, "y", rot=(0, 0, 0 if sy < 0 else 180), steps=1))
    for sx in (-1, 1):
        p.append(mw.cb("etek", (sx * 0.705, 0, 0.650), (0.028, 0.60, 0.110), t_maun, 0.004))
        p.append(mw.rod("cita", [(sx * 0.720, -0.28, 0.602), (sx * 0.720, 0.28, 0.602)], 0.0080, t_maun, n=6))
        p.append(mw.puck("pano", (sx * 0.719, 0, 0.655), 0.42, 0.060, 0.005, 0.012, t_maun, 0.002, 3, "y", rot=(0, 0, 90 * sx), steps=1))
        for sy in (-1, 1):
            x, y = sx * 0.672, sy * 0.322
            tornali(p, x, y, 0.705, 0.068)
            pirinc_kose(p, x + sx * 0.0655, y + sy * 0.0655, 0.648, 0.086, 0.078, t_pirinc_antik, sx, sy)
    return "CasinoTable_Cozy", sigdir_kutu(p, "CasinoTable_Cozy")


@yeni(boy=512)
def table_rim():
    # Cozy masanın kenarıyla aynı profil; köken masa üstü.
    p = [mw.sweep("kenar", mw.rrect(1.7, 1.0, 0.100, 8), [(-0.012, -0.025), (-0.001, -0.019), (0.0, -0.011), (-0.005, -0.004), (-0.001, 0.003), (0.0, 0.012), (-0.008, 0.021), (-0.022, 0.025), (-0.036, 0.0235), (-0.043, 0.018), (-0.050, 0.010), (-0.050, -0.025)], t_maun, ang=50)]
    p.append(mw.sweep("fitil", mw.rrect(1.7, 1.0, 0.100, 8), [(-0.0405, 0.0165), (-0.0405, 0.0215), (-0.0435, 0.0225), (-0.0475, 0.0205), (-0.0485, 0.0145)], t_pirinc, ang=60))
    return "CasinoTableRim", sigdir_kutu(p, "CasinoTableRim")


def damarli(o):
    """Halkalı gövdede damarı uzun eksene verir (dönen UV yerine düz tahta)."""
    if o.data.attributes.get("uvkeep"):
        o.data.attributes.remove(o.data.attributes["uvkeep"])
    return o


# ---------------- E3.22 Sandalyeler ----------------
def minder(p, w, d, z0, h, r, m, kub=0.012, dy=0.0, s=6):
    """Kabarık oturak: kenarı yuvarlak, üstü bombeli."""
    hk = [(w - 0.030, d - 0.030, r - 0.010, z0), (w - 0.006, d - 0.006, r, z0 + h * 0.18), (w, d, r, z0 + h * 0.42), (w - 0.006, d - 0.006, r, z0 + h * 0.68), (w - 0.028, d - 0.028, r - 0.008, z0 + h * 0.90), (w * 0.72, d * 0.72, r * 0.72, z0 + h + kub * 0.55), (w * 0.36, d * 0.36, r * 0.36, z0 + h + kub)]
    o = mw.rr("minder", (0, dy, 0), hk, m, s=s, ang=80)
    p.append(o)
    return o


@yeni(boy=1024)
def chair_folding():
    # Köhne: boyası dökülmüş boru iskelet, yeşil muşamba sırt ve yırtık oturak. Ön -Y, oturak eski yükseklikte.
    p, R = [], 0.0142
    m = t_boru_krem
    for sx in (-1, 1):
        x = sx * 0.192
        # Ön ayaktan sırta giden uzun boru
        p.append(mw.rod("uzun", [(x, -0.186, 0.030), (x, -0.176, 0.060), (x, 0.060, 0.440), (x, 0.150, 0.640), (x, 0.190, 0.830), (x * 0.93, 0.196, 0.878), (x * 0.74, 0.198, 0.896), (0, 0.199, 0.8965)], R, m, n=10, sub=3))
        x2 = sx * 0.164
        p.append(mw.rod("arka", [(x2, 0.200, 0.030), (x2, 0.190, 0.056), (x2, -0.130, 0.425)], R, m, n=10, sub=2))
        for a, y in ((x, -0.187), (x2, 0.201)):
            p.append(mw.spin("uc", (a, y, 0), [(0.0165, 0), (0.0190, 0.004), (0.0188, 0.044), (0.0150, 0.050)], t_lastik, 12, ang=50))
        p.append(mw.spin("mafsal", (x + sx * 0.012, -0.030, 0.298), [(0.013, -0.006), (0.0145, -0.002), (0.0145, 0.004), (0.008, 0.008), (0, 0.009)], t_celik_eski, 12, "y", rot=(0, 0, 90 * sx)))
        p.append(mw.cb("kulak", (sx * 0.188, 0.052, 0.425), (0.012, 0.066, 0.044), m, 0.004))
        vida(p, 0, 0, 0, t_celik_eski, 0.0085)
        dondur(p[-1], 90 * sx, loc=(sx * 0.2055, 0.055, 0.428))
    p.append(mw.rod("on_ara", [(-0.192, -0.142, 0.118), (0.192, -0.142, 0.118)], 0.0118, m, n=8))
    p.append(mw.rod("arka_ara", [(-0.164, 0.128, 0.128), (0.164, 0.128, 0.128)], 0.0118, m, n=8))
    # Oturak kasası, muşamba, yırtıktan görünen sünger
    p.append(mw.rr("kasa", (0, -0.020, 0), [(0.344, 0.328, 0.050, 0.392), (0.362, 0.348, 0.058, 0.396), (0.362, 0.348, 0.058, 0.418), (0.346, 0.332, 0.050, 0.422)], m, s=5, ang=50))
    minder(p, 0.356, 0.340, 0.416, 0.039, 0.056, t_deri_yesil, 0.009, -0.020)
    yirtik = [(0.012, -0.158), (0.040, -0.134), (0.066, -0.146), (0.096, -0.116), (0.122, -0.124), (0.150, -0.092), (0.118, -0.082), (0.100, -0.058), (0.080, -0.082), (0.052, -0.076), (0.040, -0.110), (0.016, -0.122)]
    p.append(mw.slab("sunger", yirtik, 0.0018, t_sunger, 0.0006, loc=(0, 0, 0.4600), rot=(-1.6, 2.0, 0), bottom=False))
    for a, b, c in (((0.008, -0.160), (0.050, -0.124), (0.026, -0.112)), ((0.100, -0.116), (0.156, -0.090), (0.124, -0.132)), ((0.074, -0.084), (0.102, -0.050), (0.092, -0.092)), ((0.040, -0.080), (0.060, -0.070), (0.056, -0.100))):
        p.append(mw.raw("dil", [(*a, 0.4618), (*b, 0.4615), (*c, 0.4650), ((a[0] + c[0]) / 2, (a[1] + c[1]) / 2, 0.4600)], [(0, 1, 2), (0, 2, 3)], t_deri_yesil, 80, fix=True))
    # Sırt: kavisli yastık, dört vida
    egim = math.radians(-11)

    def sirt(u, v, h):
        x = u * 0.180
        y, z = 0.166 + 0.012 * (1 - u * u) * 1.0 - h, v * 0.104
        return (x, y * math.cos(0) - z * math.sin(egim) * 1.0, 0.772 + z * math.cos(egim))

    n, k = 14, 10
    for h0, h1, mm in ((0.0, 0.020, t_deri_yesil),):
        yolu = mw.rrect(2.0, 2.0, 0.42, 5)
        halka = []
        for f, h in ((0.955, -0.010), (1.0, 0.000), (1.0, 0.012), (0.955, 0.0205), (0.60, 0.0250), (0.25, 0.0262)):
            halka.append([sirt(a * f, b * f, h) for a, b, _, _ in yolu])
        p.append(halkalar("sirt", halka, mm, ang=70))
    for sx in (-1, 1):
        for q in (-1, 1):
            vida(p, sx * 0.142, 0, 0, t_celik, 0.0135)
            c = sirt(sx * 0.80, q * 0.66, 0.0215)
            dondur(p[-1], 0, x=-11, loc=c)
            p.append(mw.cb("yarik", (0, 0, 0), (0.017, 0.001, 0.0028), t_siyah, 0))
            dondur(p[-1], 0, x=-11, y=35 * q, loc=(c[0], c[1] - 0.0085, c[2]))
    return "Chair_Folding", sigdir_kutu(p, "Chair_Folding")


def yay_tahta(ad, w, y0, sehim, z, h, t, m, ust=0.0, n=12, egim=0.0):
    """Arkaya bombeli sırt tahtası; ust: üst kenar kavisi."""
    halka = []
    for i in range(n + 1):
        u = i / n * 2 - 1
        x, y = u * w / 2, y0 + sehim * (1 - u * u)
        d = ust * (1 - u * u)
        b = 0.004
        kes = [(-t / 2 + b, -h / 2), (t / 2 - b, -h / 2), (t / 2, -h / 2 + b), (t / 2, h / 2 + d - b), (t / 2 - b, h / 2 + d), (-t / 2 + b, h / 2 + d), (-t / 2, h / 2 + d - b), (-t / 2, -h / 2 + b)]
        halka.append([(x, y + a + (z + c) * 0 + c * egim, z + c) for a, c in kes])
    return halkalar(ad, halka, m, ang=40, uv_yon=False)


@yeni(boy=1024)
def chair_wood():
    # Düzgün: dört sırt tahtalı meşe sandalye, oyuk oturak, yaylanan ayaklar, pirinç vidalar.
    p, m = [], t_mese_kizil
    for sx in (-1, 1):
        # Arka ayak + sırt dikmesi tek parça
        q = [(0.188, 0.196, 0.0, 0.034), (0.186, 0.182, 0.10, 0.034), (0.180, 0.158, 0.30, 0.036), (0.178, 0.150, 0.45, 0.038), (0.182, 0.158, 0.62, 0.036), (0.190, 0.178, 0.80, 0.034), (0.196, 0.190, 0.925, 0.032), (0.196, 0.192, 0.943, 0.028), (0.192, 0.190, 0.950, 0.018)]
        rings = [[(sx * x + a, y + b, z) for a, b, _, _ in mw.rrect(w * 1.22, w * 1.30, 0.009, 2)] for x, y, z, w in q]
        p.append(halkalar("dikme", rings, m, ang=45, uv_yon=False))
        q = [(0.196, -0.190, 0.0, 0.033), (0.192, -0.176, 0.12, 0.035), (0.184, -0.160, 0.30, 0.040), (0.178, -0.150, 0.435, 0.044)]
        rings = [[(sx * x + a, y + b, z) for a, b, _, _ in mw.rrect(w * 1.22, w * 1.22, 0.010, 2)] for x, y, z, w in q]
        p.append(halkalar("on", rings, m, ang=45))
        p.append(mw.cb("yan_ara", (sx * 0.187, 0.000, 0.205), (0.022, 0.330, 0.034), m, 0.004))
        p.append(mw.cb("kusak_y", (sx * 0.172, 0.0, 0.412), (0.020, 0.290, 0.046), m, 0.003))
        for z, y in ((0.602, 0.137), (0.722, 0.150), (0.862, 0.166)):
            vida(p, sx * 0.189, y - 0.004, z, t_pirinc, 0.0085)
    for y, z in ((-0.168, 0.255), (0.172, 0.255)):
        p.append(mw.cb("ara", (0, y, z), (0.350, 0.022, 0.034), m, 0.004))
    for y in (-0.148, 0.148):
        p.append(mw.cb("kusak", (0, y, 0.412), (0.330, 0.020, 0.046), m, 0.003))
    # Oturak: önü geniş, üstü oyuk
    n, k = 9, 28
    halka = []
    for f, z in ((0.955, 0.434), (0.99, 0.438), (1.0, 0.446), (1.0, 0.460), (0.985, 0.4690), (0.945, 0.4725), (0.80, 0.4690), (0.55, 0.4635), (0.25, 0.4615)):
        r_ = []
        for a, b, _, _ in mw.rrect(2, 2, 0.34, 6):
            gen = 0.205 - 0.014 * (b + 1) / 2 + 0.010 * (1 - b * b)
            r_.append((a * f * gen, -0.012 + b * f * 0.190 - 0.010 * (1 - a * a) * (b < 0), z))
        halka.append(r_)
    p.append(damarli(halkalar("oturak", halka, m, ang=60)))
    for z, y, h, u in ((0.598, 0.152, 0.060, 0.004), (0.718, 0.166, 0.062, 0.005), (0.852, 0.180, 0.082, 0.022)):
        p.append(yay_tahta("sirt", 0.366, y, 0.018, z, h, 0.020, m, u, egim=0.10))
    return "Chair_Wood", sigdir_kutu(p, "Chair_Wood")


@yeni(boy=1024)
def chair_cozy():
    # Cozy: istiridye yivli kadife sırt, fitilli minder, çivili maun kasnak, torna ön ayak, pirinç pabuç.
    p, m = [], t_maun
    W, D, zt = 0.446, 0.400, 0.510
    # Kasnak: önü yuvarlak
    p.append(mw.rr("kasnak", (0, -0.012, 0), [(W - 0.030, D - 0.030, 0.085, 0.318), (W - 0.012, D - 0.012, 0.094, 0.322), (W - 0.010, D - 0.010, 0.095, 0.332), (W - 0.014, D - 0.014, 0.093, 0.366), (W - 0.006, D - 0.006, 0.097, 0.372), (W - 0.006, D - 0.006, 0.097, 0.378), (W - 0.030, D - 0.030, 0.085, 0.382)], m, s=7, ang=45))
    yol = mw.rrect(W - 0.013, D - 0.013, 0.0935, 7)
    # Eşit aralıklı çiviler
    acik = [0.0]
    for a, b in zip(yol, yol[1:] + yol[:1]):
        acik.append(acik[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    N = 34
    for i in range(N):
        s_ = acik[-1] * i / N
        j = max(q for q in range(len(yol)) if acik[q] <= s_)
        a, b = yol[j], yol[(j + 1) % len(yol)]
        t = (s_ - acik[j]) / max(1e-9, acik[j + 1] - acik[j])
        x, y, nx, ny = [a[q] + (b[q] - a[q]) * t for q in range(4)]
        o = mw.spin("civi", (x, y - 0.012, 0.349), [(0.0082, 0), (0.0070, 0.0034), (0.0035, 0.0056), (0, 0.0060)], t_pirinc, 8, "y", ang=70)
        dondur(o, math.degrees(math.atan2(ny, nx)) + 90)
        p.append(o)
    # Minder: iki kat, aralarında fitil
    p.append(mw.rr("minder", (0, -0.014, 0), [(W - 0.034, D - 0.034, 0.083, 0.378), (W - 0.004, D - 0.004, 0.096, 0.394), (W + 0.006, D + 0.006, 0.101, 0.420), (W + 0.002, D + 0.002, 0.099, 0.446), (W - 0.010, D - 0.010, 0.094, 0.460), (W - 0.030, D - 0.030, 0.084, 0.480), (W - 0.110, D - 0.110, 0.060, 0.503), (W - 0.24, D - 0.24, 0.030, zt - 0.001), (W - 0.36, D - 0.33, 0.012, zt)], t_kadife, s=7, ang=80))
    p.append(boru_kapali("fitil", [(x, y - 0.014, 0.4530) for x, y, _, _ in mw.rrect(W + 0.001, D + 0.001, 0.099, 6)], 0.0052, t_kadife_fitil, 6))
    # Sırt: oturağı saran kabuk; yivler alttan yelpaze gibi açılır
    n, k = 72, 14
    H0, H1 = 0.380, 0.998

    def omuz(u):
        """Sırtın üst çizgisi; u -1..1"""
        return H0 + (H1 - H0) * (0.60 + 0.40 * max(0.0, 1 - abs(u) ** 2.5) ** 0.5)

    def yuzey(u, v, kalin):
        gen = 0.196 + 0.020 * min(1, v * 1.6)
        x = u * gen
        y = 0.176 - 0.075 * abs(u) ** 2.6 * (1 - 0.30 * v) + 0.034 * v
        z = H0 + (omuz(u) - H0) * v
        return Vector((x, y - kalin, z))

    ic, dis = [], []
    for i in range(k + 1):
        v = i / k
        r1, r2 = [], []
        for j in range(n + 1):
            u = j / n * 2 - 1
            yiv = abs(math.sin(math.pi * (u + 1) / 2 * 6)) ** 0.62
            bom = 0.040 * math.sin(math.pi * min(1, v * 0.90 + 0.10)) ** 0.5 * (1 - abs(u) ** 8)
            kal = 0.006 + (0.006 + 0.027 * yiv * min(1, v * 3 + 0.25)) * (1 - max(0, v - 0.92) / 0.08 * 0.85) * (1 - max(0, abs(u) - 0.93) / 0.07 * 0.8) + bom * 0.35
            r1.append(yuzey(u, v * 0.975 + 0.0, kal))
            r2.append(yuzey(u, v, -0.006))
        ic.append(r1)
        dis.append(r2)
    cev = lambda g: [tuple(q) for q in g]
    p.append(kabuk("kadife", [cev(r) for r in ic], t_kadife, 0.006, ang=60))
    p.append(kabuk("arka", [cev(r[::4]) for r in dis], m, 0.014, ang=60))
    # Ahşap çerçeve sırtın kenarında döner
    kc = [yuzey(-1, v / 10, 0.004) for v in range(0, 10)] + [yuzey(j / 24 * 2 - 1, 1.0, 0.004) for j in range(25)] + [yuzey(1, v / 10, 0.004) for v in range(9, -1, -1)]
    p.append(mw.rod("cerceve", [tuple(q) for q in kc], 0.0125, m, n=8, flat=(1.0, 1.25)))
    ks = [yuzey(-1, v / 10, 0.018) * 1.0 for v in range(0, 10)] + [yuzey(j / 24 * 2 - 1, 1.0, 0.018) for j in range(25)] + [yuzey(1, v / 10, 0.018) for v in range(9, -1, -1)]
    p.append(mw.rod("sirt_fitil", [(q.x * 0.955, q.y, H0 + (q.z - H0) * 0.978) for q in ks], 0.0048, t_kadife_fitil, n=6))
    # Ayaklar
    for sx in (-1, 1):
        tornali_kisa(p, sx * 0.170, -0.158, 0.326)
        q = [(0.186, 0.212, 0.0, 0.026), (0.182, 0.198, 0.045, 0.028), (0.172, 0.170, 0.16, 0.034), (0.166, 0.152, 0.28, 0.040), (0.166, 0.150, 0.330, 0.042)]
        rings = [[(sx * x + a, y + b, z) for a, b, _, _ in mw.rrect(w, w, 0.010, 2)] for x, y, z, w in q]
        p.append(halkalar("arka_ayak", rings[1:], m, ang=45))
        rings = [[(sx * x + a, y + b, z) for a, b, _, _ in mw.rrect(w, w, 0.011, 2)] for x, y, z, w in ((0.186, 0.212, 0.0, 0.028), (0.1855, 0.210, 0.006, 0.032), (0.1815, 0.196, 0.048, 0.034), (0.181, 0.194, 0.054, 0.029))]
        p.append(halkalar("arka_pabuc", rings, t_pirinc_antik, ang=45))
    return "Chair_Cozy", sigdir_kutu(p, "Chair_Cozy")


def tornali_kisa(p, x, y, h):
    p.append(mw.spin("pabuc", (x, y, 0), [(0.015, 0), (0.0185, 0.003), (0.0190, 0.040), (0.0220, 0.043), (0.0220, 0.051), (0.0175, 0.055)], t_pirinc_antik, 14, ang=45))
    prof = [(0.0160, 0.053), (0.0190, 0.066), (0.0178, 0.074), (0.0215, 0.100), (0.0275, 0.215), (0.0270, 0.228), (0.0215, 0.236), (0.0215, 0.242), (0.0300, 0.252), (0.0330, 0.266), (0.0300, 0.280), (0.0235, 0.288), (0.0235, 0.294), (0.0320, 0.300), (0.0340, 0.308), (0.0340, h)]
    p.append(mw.spin("ayak", (x, y, 0), prof, t_maun, 16, ang=42))


# ---------------- E3.23-26 ----------------
t_makara, t_lale_y, t_lale_d = resim_mal("makara", 0.5), resim_mal("lale_yatay", 0.45, metal=0.35), resim_mal("lale_dikey", 0.45, metal=0.35)
t_perde_siyah = T("T_CamKoyu", rgb(30, 34, 34), puruz=0.12, kir=0.05)
t_buton_k, t_buton_s, t_buton_y = T("T_ButonK", rgb(204, 48, 40), puruz=0.3), T("T_ButonS", rgb(240, 180, 52), puruz=0.3), T("T_ButonY", rgb(66, 150, 84), puruz=0.3)


def yana(o, yan, x, y=0.0, z=0.0):
    """Öne (−Y) bakan parçayı +X (yan=1) ya da −X (yan=-1) yüzüne çevirir. Yerel x, dünyada y*yan olur."""
    return dondur(o, 90 * yan, loc=(x, y, z))


def civi(p, x, y, z, m, r=0.008):
    """Hafif vida başı (öne bakar, 18 üçgen)."""
    p.append(mw.spin("civi", (x, y, z), [(r, 0), (r * 0.72, r * 0.50), (0, r * 0.62)], m, 6, "y", ang=70))


def vida_yan(p, x, y, z, m, r, yan):
    civi(p, 0, 0, 0, m, r)
    yana(p[-1], yan, x, y, z)


def yama(p, pts, y, m, vm, yan=0, x=0.0, kal=0.003, r=0.006):
    """Perçinli sac yama; pts (x, z) saat yönünün tersine, köşelerinde vida."""
    o = mw.slab("yama", pts, kal, m, 0.001, "y", (0, y, 0), bottom=False)
    cx, cz = sum(q[0] for q in pts) / len(pts), sum(q[1] for q in pts) / len(pts)
    if yan:
        o.location = (0, 0, 0)
        yana(o, yan, x)
    p.append(o)
    for a, b in pts:
        L = math.hypot(cx - a, cz - b)
        a, b = a + (cx - a) / L * 0.026, b + (cz - b) / L * 0.026
        if yan:
            vida_yan(p, x + yan * kal, a * yan, b, vm, r, yan)
        else:
            civi(p, a, y - kal, b, vm, r)


def sacak(p, yol, z, h, m, adim=0.027):
    """Kapalı (x, y, nx, ny) çizgisi boyunca püskül sırası: üst bant ve sivrilen tutamlar."""
    vs, fs = [], []
    p.append(mw.sweep("sacak_bant", yol, [(0.0, z - 0.012), (0.004, z - 0.010), (0.004, z), (0.0, z + 0.002)], m))
    for a, b in zip(yol, yol[1:] + yol[:1]):
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        n = max(1, round(L / adim)) if L > adim * 0.5 else 0
        for k in range(n):
            t = (k + 0.5) / n
            x, y, nx, ny = [a[q] + (b[q] - a[q]) * t for q in range(4)]
            tx, ty = -ny, nx
            i = len(vs)
            for zz, w, d in ((z - 0.008, 0.0052, 0.0030), (z - 0.018, 0.0044, 0.0026), (z - h, 0.0116, 0.0050)):
                for sa, sb in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    vs.append((x + tx * w * sa + nx * (0.003 + d * sb), y + ty * w * sa + ny * (0.003 + d * sb), zz))
            fs += [(i + q * 4 + j, i + q * 4 + (j + 1) % 4, i + q * 4 + 4 + (j + 1) % 4, i + q * 4 + 4 + j) for q in range(2) for j in range(4)] + [(i + 8, i + 9, i + 10, i + 11)]
    p.append(mw.raw("sacak", vs, fs, m, 60, fix=True))


def top_ayak(p, x, y, r, h, m, taban=None):
    """Pirinç top ayak: bilezik, küre, altta lastik."""
    p.append(mw.spin("ayak", (x, y, 0), [(r * 0.55, 0.004 if taban else 0), (r * 0.86, h * 0.10), (r, h * 0.32), (r * 0.94, h * 0.52), (r * 0.62, h * 0.70), (r * 0.52, h * 0.76), (r * 0.66, h * 0.82), (r * 0.66, h * 0.92), (r * 0.50, h)], m, 14, ang=50))
    if taban:
        p.append(mw.spin("lastik", (x, y, 0), [(r * 0.86, 0), (r * 0.92, 0.003), (r * 0.92, h * 0.10), (r * 0.80, h * 0.14)], taban, 14, ang=50))


@yeni(boy=2048)
def casino_slot():
    # Çamaşır makinesinden bozma tek kollu: kapağın içinde üç makara, kırmızı kubbe, kadife etek. Ön -Y; kol ve topuz eski yerinde.
    p = []
    W, Y0, Y1, Z0, Z1 = 0.700, -0.285, 0.300, 0.285, 1.395
    D, yc = Y1 - Y0, (Y0 + Y1) / 2
    p.append(mw.rr("govde", (0, yc, 0), [(W, D, 0.020, Z0), (W, D, 0.020, Z1)], t_slot_krem, s=3, ang=45))
    # Ahşap dikmeler ve üst silme
    for sx in (-1, 1):
        p.append(mw.cb("dikme", (sx * (W / 2 + 0.002), Y1 - 0.045, (Z0 + Z1) / 2), (0.020, 0.092, Z1 - Z0), t_maun, 0.005))
        for z in (0.36, 0.70, 1.04, 1.34):
            vida_yan(p, sx * (W / 2 + 0.012), Y1 - 0.045, z, t_pirinc_antik, 0.0085, sx)
        p.append(mw.cb("kose", (sx * (W / 2 - 0.006), Y0 + 0.004, (Z0 + Z1) / 2), (0.022, 0.020, Z1 - Z0), t_maun, 0.006))
    p.append(mw.rr("silme", (0, yc, 0), [(W + 0.010, D + 0.012, 0.022, 1.383), (W + 0.028, D + 0.030, 0.028, 1.388), (W + 0.028, D + 0.030, 0.028, 1.408), (W + 0.010, D + 0.012, 0.022, 1.415)], t_maun, s=3, ang=50))
    # Kubbe: kemer kesitli, arkaya doğru yuvarlanır
    A, B_, zk = 0.338, 0.248, 1.412

    def kemer(kx, kz, y, n=26):
        return [(A * kx * math.cos(math.pi * i / n), y, zk + B_ * kz * abs(math.sin(math.pi * i / n)) ** 0.86) for i in range(n + 1)]

    p.append(halkalar("kubbe", [kemer(0.985, 0.985, Y0 + 0.030), kemer(1, 1, Y0 + 0.034), kemer(1, 1, 0.060), kemer(0.995, 0.985, 0.130), kemer(0.975, 0.93, 0.200), kemer(0.945, 0.84, 0.250), kemer(0.90, 0.70, 0.280)], t_slot_kirmizi, ang=50))
    p.append(mw.rod("kemer_on", [(x, Y0 + 0.018, z) for x, _, z in kemer(1.0, 1.0, 0)], 0.0165, t_pirinc_antik, n=6, ang=70))
    p.append(mw.rod("kemer_alt", [(-0.350, Y0 + 0.018, zk + 0.008), (0.350, Y0 + 0.018, zk + 0.008)], 0.0125, t_pirinc_antik, n=8))
    p.append(mw.rod("kemer_arka", [(x, 0.284, z) for x, _, z in kemer(0.91, 0.715, 0, 14)], 0.0100, t_pirinc_antik, n=5, ang=80))
    for k in range(6):
        a = math.radians(24 + k * 26.4)
        x, z = 0.258 * math.cos(a), zk + 0.030 + 0.158 * math.sin(a)
        p.append(mw.spin("duy", (x, Y0 + 0.030, z), [(0.030, 0), (0.030, 0.008), (0.024, 0.013), (0.019, 0.013)], t_pirinc_antik, 14, "y", ang=50))
        p.append(mw.sphere("ampul", (x, Y0 + 0.004, z), (0.047, 0.047, 0.047), warm, segs=10))
    for sx in (-1, 1):
        civi(p, sx * 0.290, Y0 + 0.030, zk + 0.036, t_celik, 0.0085)
    zt = zk + B_
    p.append(mw.spin("tepelik", (0, -0.020, zt - 0.006), [(0.058, 0), (0.058, 0.008), (0.042, 0.014), (0.026, 0.022), (0.020, 0.034), (0.030, 0.042), (0.030, 0.050), (0.018, 0.056), (0.020, 0.062), (0.034, 0.074), (0.041, 0.092), (0.036, 0.112), (0.022, 0.124), (0, 0.128)], t_pirinc_antik, 20, ang=55))
    # Kumanda paneli
    p.append(mw.puck("panel", (0.035, Y0, 1.318), 0.540, 0.100, 0.012, 0.010, t_celik, 0.003, 3, "y", steps=1))
    p.append(mw.puck("panel2", (-0.185, Y0, 1.318), 0.160, 0.148, 0.018, 0.016, t_celik, 0.004, 3, "y", steps=1))
    for sx in (-1, 1):
        for sz in (-1, 1):
            civi(p, -0.185 + sx * 0.062, Y0 - 0.018, 1.318 + sz * 0.056, t_krom, 0.0065)
    p.append(mw.spin("dugme", (-0.185, Y0 - 0.018, 1.318), [(0.056, 0), (0.056, 0.007), (0.050, 0.011), (0.044, 0.011), (0.042, 0.030), (0.038, 0.034), (0, 0.035)], t_krom, 26, "y", ang=40))
    p.append(mw.cb("dugme_kol", (-0.185, Y0 - 0.058, 1.318), (0.016, 0.018, 0.082), t_celik, 0.005))
    for x in (0.150, 0.245):
        p.append(mw.spin("basma", (x, Y0 - 0.012, 1.318), [(0.034, 0), (0.034, 0.006), (0.028, 0.009), (0.025, 0.009), (0.024, 0.015), (0.018, 0.018), (0, 0.019)], t_krom, 20, "y", ang=45))
    # Kapak: krom çember, makaralar, cam
    zc = 0.925
    p.append(mw.spin("cember", (0, Y0, zc), [(0.312, 0), (0.314, 0.012), (0.306, 0.026), (0.286, 0.036), (0.262, 0.036), (0.246, 0.026), (0.240, 0.018), (0.232, 0.024), (0.222, 0.022), (0.216, 0.006), (0.216, -0.010)], t_celik, 36, "y", ang=40))
    p.append(mw.disc("ic", (0, Y0 - 0.0015, zc), 0.218, t_siyah, 40, "y"))
    p.append(mw.cb("ic_ust", (0, Y0 - 0.004, zc + 0.160), (0.260, 0.004, 0.036), t_maun, 0))
    p.append(mw.cb("ic_alt", (0, Y0 - 0.004, zc - 0.160), (0.260, 0.004, 0.036), t_maun, 0))
    for i in range(3):
        resim_yuz(p, t_makara, 0.120, 0.270, Y0 - 0.004, (i - 1) * 0.1290, zc, uv=(i / 3 + 0.003, 0.0, (i + 1) / 3 - 0.003, 1.0), kivrim=lambda u, v: 0.030 * math.sin(math.pi * v) ** 0.5, nz=8)
    for x in (-0.0645, 0.0645, -0.196, 0.196):
        q = [(0.002, -0.141)] + [(0.034 * math.sin(math.pi * k / 10) ** 0.5 + 0.002, -0.141 + 0.282 * k / 10) for k in range(1, 10)] + [(0.002, 0.141)]
        p.append(serit("ara", [(Y0 - a, zc + b) for a, b in q], 0.0085, 0.004, t_siyah, x))
    for k in range(4):
        a = math.radians(90 * k)
        civi(p, 0.274 * math.sin(a), Y0 - 0.036, zc + 0.274 * math.cos(a), t_krom, 0.0100)
    p.append(mw.cb("mentese", (-0.312, Y0 - 0.012, zc), (0.040, 0.024, 0.230), t_celik, 0.004))
    for z in (-0.082, 0.082):
        p.append(mw.spin("m_mil", (-0.300, Y0 - 0.028, zc + z - 0.036), [(0, 0), (0.0165, 0.002), (0.0165, 0.070), (0, 0.072)], t_krom, 12, ang=45))
        civi(p, -0.322, Y0 - 0.024, zc + z, t_krom, 0.0075)
    p.append(mw.puck("mandal", (0.292, Y0 - 0.030, zc), 0.088, 0.108, 0.018, 0.016, t_celik, 0.004, 3, "y", steps=1))
    p.append(mw.spin("kilit", (0.300, Y0 - 0.047, zc), [(0.020, 0), (0.020, 0.008), (0.015, 0.012), (0, 0.012)], t_krom, 14, "y", ang=45))
    # Anahtar deliği, para haznesi, yamalar
    p.append(mw.puck("anahtar", (-0.232, Y0, 0.565), 0.096, 0.150, 0.007, 0.012, t_pirinc_antik, 0.002, 3, "y", steps=1))
    p.append(mw.disc("delik", (-0.232, Y0 - 0.0075, 0.580), 0.0165, t_siyah, 16, "y"))
    p.append(mw.slab("delik2", [(-0.012, -0.046), (0.012, -0.046), (0.0070, 0.006), (-0.0070, 0.006)], 0.0004, t_siyah, 0, "y", (-0.232, Y0 - 0.0072, 0.575)))
    for sx in (-1, 1):
        for sz in (-1, 1):
            civi(p, -0.232 + sx * 0.036, Y0 - 0.007, 0.565 + sz * 0.062, t_pirinc, 0.0060)
    hx, hz, hw = 0.035, 0.470, 0.350
    p.append(mw.puck("hazne_arka", (hx, Y0, hz), hw, 0.196, 0.008, 0.012, t_pirinc_antik, 0.002, 3, "y", steps=1))
    kes = [(Y0 - 0.008, 0.024), (Y0 - 0.050, -0.074), (Y0 - 0.092, -0.066), (Y0 - 0.128, -0.034), (Y0 - 0.143, 0.004), (Y0 - 0.136, 0.006), (Y0 - 0.121, -0.028), (Y0 - 0.088, -0.056), (Y0 - 0.054, -0.062), (Y0 - 0.014, -0.040)]
    dis, ic = [(Y0 - 0.006, -0.078), (Y0 - 0.052, -0.078), (Y0 - 0.096, -0.062), (Y0 - 0.128, -0.030), (Y0 - 0.145, 0.006)], [(Y0 - 0.139, 0.008), (Y0 - 0.121, -0.026), (Y0 - 0.092, -0.054), (Y0 - 0.052, -0.068), (Y0 - 0.008, -0.068)]
    for a, b in zip(dis + ic, (dis + ic)[1:]):
        w = (hw - 0.030) / 2
        p.append(mw.raw("hazne", [(hx - w, a[0], hz + a[1]), (hx + w, a[0], hz + a[1]), (hx + w, b[0], hz + b[1]), (hx - w, b[0], hz + b[1])], [(0, 1, 2, 3)], t_pirinc_antik, 80))
    for sx in (-1, 1):
        q = [(-(Y0 - 0.006), 0.034), (-(Y0 - 0.006), -0.078), (-(Y0 - 0.052), -0.078), (-(Y0 - 0.096), -0.062), (-(Y0 - 0.128), -0.030), (-(Y0 - 0.145), 0.010)]
        # yerel x = -y (yan=-1 dönüşü), dışa kalınlık
        o = mw.slab("hazne_yan", q, 0.012, t_pirinc_antik, 0.003, "y")
        p.append(yana(o, -1, hx + sx * (hw / 2 - 0.016) + 0.006, 0, hz))
        for sz in (-1, 1):
            civi(p, hx + sx * (hw / 2 - 0.016), Y0 - 0.008, hz + 0.066 * sz + 0.010, t_pirinc, 0.0060)
    p.append(mw.rod("hazne_agiz", [(hx - hw / 2 + 0.012, Y0 - 0.142, hz + 0.009), (hx + hw / 2 - 0.012, Y0 - 0.142, hz + 0.009)], 0.0065, t_pirinc_antik, n=8))
    yama(p, [(-0.335, 0.300), (-0.170, 0.300), (-0.166, 0.410), (-0.206, 0.424), (-0.335, 0.418)], Y0, t_sac_yama, t_celik, r=0.0065)
    yama(p, [(0.262, 0.300), (0.337, 0.300), (0.337, 0.420), (0.262, 0.414)], Y0, t_sac_yama, t_celik, r=0.0060)
    # Yanlar: sağda kol, sac ve pirinç yamalar
    yama(p, [(-0.130, 0.420), (0.100, 0.400), (0.112, 0.748), (-0.010, 0.735), (-0.120, 0.650)], 0, t_sac_yama, t_celik, 1, W / 2, r=0.0070)
    yama(p, [(-0.020, 1.180), (0.110, 1.180), (0.110, 1.345), (-0.020, 1.345)], 0, t_pirinc_antik, t_pirinc, 1, W / 2, r=0.0065)
    yama(p, [(-0.090, 0.950), (0.190, 0.960), (0.184, 1.230), (-0.070, 1.215)], 0, t_sac_yama, t_celik, -1, -W / 2, r=0.0070)
    yama(p, [(0.060, 0.440), (0.200, 0.440), (0.200, 0.600), (0.060, 0.600)], 0, t_pirinc_antik, t_pirinc, -1, -W / 2, r=0.0065)
    o = mw.spin("gobek", (0, 0, 0), [(0.092, 0), (0.092, 0.010), (0.082, 0.020), (0.060, 0.026), (0.056, 0.036), (0.040, 0.048), (0.034, 0.066), (0.020, 0.074), (0, 0.076)], t_celik, 28, "y", ang=42)
    p.append(yana(o, 1, W / 2, -0.020, 1.10))
    for k in range(6):
        a = math.radians(60 * k + 30)
        vida_yan(p, W / 2 + 0.018, -0.020 + 0.072 * math.cos(a), 1.10 + 0.072 * math.sin(a), t_krom, 0.0070, 1)
    p.append(mw.rod("kol", [(0.408, -0.020, 1.10), (0.432, -0.026, 1.150), (0.447, -0.044, 1.250), (0.450, -0.068, 1.370), (0.450, -0.088, 1.510)], [0.019, 0.0165, 0.0145, 0.0130, 0.0120], t_krom, n=12, sub=2))
    p.append(mw.sphere("topuz", (0.450, -0.092, 1.540), (0.094, 0.094, 0.094), t_slot_kirmizi, segs=16))
    # Arka: menteşe, panjur, pres izli kapak, kablo
    ar = []
    ar.append(mw.puck("arka", (0, 0, 0.835), 0.600, 0.900, 0.006, 0.020, t_slot_krem, 0.002, 3, "y", steps=1))
    for w, h in ((0.500, 0.560), (0.420, 0.480), (0.250, 0.380)):
        ar.append(mw.sweep("pres", mw.rrect(w, h, 0.08 if w > 0.3 else 0.120, 5), halka_boru(0, 0.0055, 4), t_slot_krem, plane="xz"))
        ar[-1].location = (0, -0.006, 0.835)
    for sx in (-1, 1):
        for k in range(3):
            ar.append(mw.cb("panjur", (sx * 0.190, -0.010, 1.205 + k * 0.034), (0.150, 0.014, 0.012), t_slot_krem, 0.004))
        ar.append(mw.puck("mentese", (sx * 0.170, 0.0, 1.372), 0.104, 0.096, 0.010, 0.008, t_pirinc_antik, 0.002, 2, "y", steps=1))
        for z in (0.42, 0.72, 1.02, 1.25):
            civi(ar, sx * 0.282, -0.006, z, t_celik, 0.0075)
    ar.append(mw.puck("yama", (0.170, -0.006, 0.420), 0.190, 0.140, 0.003, 0.010, t_sac_yama, 0.001, 2, "y", steps=1))
    ar.append(mw.spin("rakor", (-0.190, -0.006, 0.430), [(0.040, 0), (0.040, 0.010), (0.028, 0.016), (0.022, 0.016)], t_pirinc_antik, 16, "y", ang=45))
    ar.append(mw.rod("kablo", [(-0.190, -0.004, 0.430), (-0.192, -0.028, 0.418), (-0.196, -0.030, 0.360), (-0.215, -0.022, 0.300), (-0.260, -0.020, 0.262)], 0.0105, t_siyah, n=8, sub=2))
    for o in ar:
        o.location = (-o.location.x, Y1 - o.location.y, o.location.z)
        o.rotation_euler.z += math.pi
    p += ar
    # Kadife etek: dikiş, çivili köşe, saçak
    ew, ed = 0.738, 0.622
    yol = mw.mitre([(a, b + yc) for a, b, _, _ in mw.rrect(ew, ed, 0.018, 2)])
    p.append(mw.rr("etek", (0, yc, 0), [(ew - 0.02, ed - 0.02, 0.012, 0.118), (ew, ed, 0.018, 0.122), (ew + 0.004, ed + 0.004, 0.020, 0.200), (ew, ed, 0.018, 0.278), (ew - 0.012, ed - 0.012, 0.014, 0.290), (ew - 0.05, ed - 0.05, 0.010, 0.292)], t_kadife_bordo, s=2, ang=60))
    sacak(p, yol, 0.168, 0.064, t_sacak)
    f = [(x, -0.316 + 0.0, 0.266) for x in (-0.345, 0.345)]
    dikis(p, [(-0.345, yc - ed / 2 - 0.0018, 0.262), (0.345, yc - ed / 2 - 0.0018, 0.262)], (0, -1, 0), t_sacak, 0.022, 0.014, 0.0036, 0.0012)
    for sx in (-1, 1):
        dikis(p, [(sx * (ew / 2 + 0.0018), yc - 0.29, 0.262), (sx * (ew / 2 + 0.0018), yc + 0.29, 0.262)], (sx, 0, 0), t_sacak, 0.022, 0.014, 0.0036, 0.0012)
        for z in (0.186, 0.212, 0.238, 0.264):
            civi(p, sx * (ew / 2 - 0.024), yc - ed / 2 - 0.0015, z, t_pirinc, 0.0085)
            vida_yan(p, sx * (ew / 2 + 0.0015), yc - ed / 2 + 0.024, z, t_pirinc, 0.0085, sx)
        for y in (yc - 0.235, yc + 0.235):
            top_ayak(p, sx * 0.290, y, 0.058, 0.124, t_pirinc_antik, t_lastik)
    return "Casino_Slot", sigdir_kutu(butce(p, 11900), "Casino_Slot")


def resim_cokgen(p, m, pts, kutu, d=0.0):
    """Öne bakan düz çokgen, resmin kutu=(x0, z0, x1, z1) alanına oturan parçasıyla."""
    x0, z0, x1, z1 = kutu
    o = mw.raw("resim", [(a, -d, b) for a, b in pts], [tuple(range(len(pts)))], m, 60, uv=[((a - x0) / (x1 - x0), (b - z0) / (z1 - z0)) for a, b in pts])
    p.append(o)
    return o


def ic_ofset(pts, d):
    return [(x - nx * d, y - ny * d) for x, y, nx, ny in mw.mitre(pts)]


@yeni(boy=2048)
def dev_register():
    # Antika yazar kasa: pirinç süslü gövde, bordo lale panolar, krem yuvarlak tuşlar, yan kol; dalgalı etekli ahşap sehpa.
    p = []
    H = 0.757
    # Sehpa
    p.append(mw.rr("tabla", (0, 0, 0), [(0.790, 0.570, 0.030, H - 0.052), (0.826, 0.606, 0.042, H - 0.046), (0.840, 0.620, 0.046, H - 0.032), (0.840, 0.620, 0.046, H - 0.018), (0.828, 0.608, 0.042, H - 0.006), (0.806, 0.586, 0.034, H)], t_maun, s=5, ang=55))
    dal = lambda w: [(-w / 2, 0.0), (-w / 2, -0.118)] + [(-w / 2 + w * i / 20, -0.118 + 0.050 * math.sin(math.pi * i / 20) ** 0.7 + 0.014 * math.cos(math.pi * 6 * i / 20) * math.sin(math.pi * i / 20)) for i in range(1, 20)] + [(w / 2, -0.118), (w / 2, 0.0)]
    for sy in (-1, 1):
        o = mw.slab("etek", dal(0.640), 0.022, t_maun, 0.003, "y")
        p.append(dondur(o, 0 if sy < 0 else 180, loc=(0, sy * 0.238, H - 0.050)))
    for sx in (-1, 1):
        o = mw.slab("etek", dal(0.420), 0.022, t_maun, 0.003, "y")
        p.append(yana(o, sx, sx * 0.338, 0, H - 0.050))
        for sy in (-1, 1):
            x, y = sx * 0.338, sy * 0.238
            p.append(mw.rr("ayak", (x, y, 0), [(0.050, 0.050, 0.008, 0.074), (0.066, 0.066, 0.010, 0.080), (0.066, 0.066, 0.010, 0.156), (0.056, 0.056, 0.009, 0.162), (0.060, 0.060, 0.009, 0.200), (0.078, 0.078, 0.010, 0.540), (0.084, 0.084, 0.010, 0.560), (0.084, 0.084, 0.010, H - 0.048)], t_maun, s=2, ang=42))
            top_ayak(p, x, y, 0.041, 0.080, t_pirinc_antik)
            pirinc_kose(p, x + sx * 0.0425, y + sy * 0.0425, H - 0.104, 0.078, 0.084, t_pirinc_antik, sx, sy)
    p.append(mw.puck("alt_raf", (0, 0, 0.112), 0.680, 0.480, 0.026, 0.006, t_maun, 0.004, 2, steps=1, bottom=True))
    # Kasa: ahşap taban ve az açık çekmece
    BW, y0, y1 = 0.560, -0.236, 0.226
    yc = (y0 + y1) / 2
    p.append(mw.rr("taban", (0, yc, 0), [(BW + 0.020, y1 - y0 + 0.020, 0.012, H - 0.002), (BW + 0.020, y1 - y0 + 0.020, 0.012, H + 0.012), (BW, y1 - y0, 0.010, H + 0.020), (BW, y1 - y0, 0.010, H + 0.106)], t_maun, s=2, ang=45))
    zc = 0.815
    cy = y0 - 0.029
    p.append(mw.cb("yuva", (0, y0 - 0.0006, zc), (0.452, 0.002, 0.084), t_siyah, 0))
    p.append(mw.puck("cekmece", (0, cy + 0.020, zc), 0.440, 0.074, 0.024, 0.004, t_maun, 0.004, 2, "y", steps=1))
    p.append(mw.puck("cekmece_ic", (0, cy + 0.0205 - 0.024, zc), 0.404, 0.046, 0.0025, 0.004, t_maun, 0.0018, 2, "y", steps=1))
    p.append(mw.cb("c_taban", (0, y0 - 0.014, zc - 0.030), (0.410, 0.040, 0.006), t_maun, 0))
    for sx in (-1, 1):
        p.append(mw.cb("c_yan", (sx * 0.210, y0 - 0.014, zc), (0.010, 0.040, 0.064), t_maun, 0))
    for x, dz, a, m in ((-0.060, 0.0, 6, t_kagit), (0.050, 0.004, -8, t_kagit), (0.115, 0.007, 11, t_kagit)):
        o = mw.cb("para", (x, y0 - 0.012, zc + 0.020 + dz), (0.130, 0.062, 0.003), m, 0)
        p.append(dondur(o, a, x=-14))
    p.append(mw.spin("topuz", (0, cy - 0.006, zc), [(0.016, 0), (0.016, 0.004), (0.008, 0.008), (0.008, 0.014), (0.017, 0.020), (0.019, 0.028), (0.014, 0.036), (0, 0.039)], t_pirinc_antik, 16, "y", ang=55))
    # Pirinç yanaklar: önden arkaya kıvrılan profil (y, z)
    zb = H + 0.106
    prof = [(y1, zb), (y1, 1.118), (y1 - 0.016, 1.146), (y1 - 0.044, 1.156), (0.010, 1.156), (-0.030, 1.150), (-0.064, 1.130), (-0.098, 1.096), (-0.130, 1.052), (-0.156, 1.006), (-0.180, 0.968), (-0.210, 0.946), (-0.236, 0.936), (-0.244, 0.922), (-0.244, zb)]
    for sx in (-1, 1):
        q = [(y * sx, z) for y, z in prof]
        if sx > 0:
            q = q[::-1]
        q = q if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1])) > 0 else q[::-1]
        p.append(yana(mw.slab("yanak", q, 0.050, t_pirinc_antik, 0.010, "y", ang=30), sx, sx * (BW / 2 - 0.044)))
        ic = ic_ofset(q, 0.030)
        x_ = sx * (BW / 2 + 0.0062)
        xs, zs = [a for a, _ in ic], [b for _, b in ic]
        # Lale panosu: arka üstte, kolun arkasında
        ku = (min(xs), min(zs), max(xs), max(zs)) if sx > 0 else (max(xs), min(zs), min(xs), max(zs))
        p.append(yana(resim_cokgen([], t_lale_d, ic, ku), sx, x_ + sx * 0.0004))
        p.append(yana(mw.sweep("cita", mw.mitre(ic), [(-0.004, 0), (-0.002, 0.004), (0.003, 0.004), (0.006, 0)], t_pirinc_antik, plane="xz"), sx, x_))
        for y, z in ((y1 - 0.018, zb + 0.020), (y1 - 0.018, 1.110), (-0.224, zb + 0.020)):
            vida_yan(p, sx * (BW / 2 + 0.006), y, z, t_pirinc, 0.0065, sx)
    # Gövde dolgusu, arka kapak
    p.append(mw.cb("govde", (0, 0.090, (zb + 1.150) / 2), (BW - 0.080, 0.268, 1.150 - zb), t_pirinc_antik, 0.004))
    p.append(mw.puck("arka", (0, y1 - 0.002, 1.000), 0.440, 0.220, 0.006, 0.006, t_pirinc_antik, 0.002, 2, "y", rot=(0, 0, 180), steps=1))
    for sx in (-1, 1):
        o = mw.puck("mentese", (sx * 0.130, y1 + 0.004, 1.112), 0.060, 0.040, 0.008, 0.003, t_pirinc, 0.002, 2, "y", rot=(0, 0, 180), steps=1)
        p.append(o)
    # Ön: lale panosu
    p.append(mw.puck("on", (0, y0 + 0.016, 0.901), BW - 0.076, 0.076, 0.016, 0.004, t_pirinc_antik, 0.004, 2, "y", steps=1))
    resim_yuz(p, t_lale_y, 0.432, 0.052, y0 - 0.0004, 0, 0.901, uv=(0.02, 0.26, 0.98, 0.98) if False else (0.0, 0.0, 1.0, 1.0))
    p.append(mw.sweep("cita", mw.rrect(0.436, 0.056, 0.005, 2), [(-0.004, 0), (-0.002, 0.004), (0.003, 0.004), (0.006, 0)], t_pirinc_antik, plane="xz"))
    p[-1].location = (0, y0, 0.901)
    for sx in (-1, 1):
        vida(p, sx * 0.230, y0, 0.901, t_pirinc, 0.0060)
    p.append(mw.rod("on_boru", [(-BW / 2 + 0.040, y0 + 0.004, 0.944), (BW / 2 - 0.040, y0 + 0.004, 0.944)], 0.0095, t_pirinc_antik, n=8))
    # Tuş yatağı: eğimli koyu ağaç, dört sıra tuş
    a0, a1 = Vector((0, -0.222, 0.944)), Vector((0, -0.046, 1.128))
    egim = math.degrees(math.atan2(a1.z - a0.z, a1.y - a0.y))
    w = BW - 0.084
    p.append(mw.raw("yatak", [(-w / 2, a0.y, a0.z), (w / 2, a0.y, a0.z), (w / 2, a1.y, a1.z), (-w / 2, a1.y, a1.z)], [(0, 1, 2, 3)], t_maun, 40))
    nv = Vector((0, -(a1.z - a0.z), a1.y - a0.y)).normalized()
    dik = math.degrees(math.atan2(-nv.y, nv.z)) * 0.55
    for r_ in range(4):
        c = a0.lerp(a1, 0.13 + r_ * 0.245)
        p.append(mw.rod("sira", [(-w / 2, c.y + nv.y * 0.003, c.z + nv.z * 0.003 - 0.020), (w / 2, c.y + nv.y * 0.003, c.z + nv.z * 0.003 - 0.020)], 0.0050, t_pirinc_antik, n=6))
        for k in range(5):
            x = (k - 2) * 0.0890
            for ad, pr, m, n in (("sap", [(0.0085, -0.010), (0.0075, 0.018), (0.0125, 0.022)], t_pirinc_antik, 8), ("halka", [(0.0150, 0.020), (0.0250, 0.024), (0.0270, 0.029), (0.0265, 0.034), (0.0225, 0.035)], t_pirinc_antik, 12), ("tus", [(0.0222, 0.033), (0.0200, 0.0378), (0, 0.0400)], t_kagit_krem, 12)):
                p.append(mw.spin(ad, (x, c.y, c.z), pr, m, n, rot=(dik, 0, 0), ang=50))
    # Gösterge ve tepelik
    yg = -0.030
    p.append(mw.rr("kule", (0, 0.070, 0), [(0.500, 0.190, 0.018, 1.146), (0.508, 0.198, 0.020, 1.152), (0.508, 0.198, 0.020, 1.160), (0.470, 0.180, 0.016, 1.166), (0.470, 0.180, 0.016, 1.246), (0.488, 0.198, 0.020, 1.252), (0.488, 0.198, 0.020, 1.260), (0.460, 0.176, 0.016, 1.266)], t_pirinc_antik, s=3, ang=45))
    yk = 0.070 - 0.090
    p.append(mw.puck("cam", (0, yk + 0.004, 1.206), 0.386, 0.050, 0.005, 0.008, t_perde_siyah, 0.001, 3, "y", steps=1))
    p.append(mw.sweep("cam_cerceve", mw.rrect(0.394, 0.058, 0.012, 3), [(-0.006, 0), (-0.004, 0.008), (0.004, 0.009), (0.011, 0.005), (0.012, 0)], t_pirinc_antik, plane="xz"))
    p[-1].location = (0, yk, 1.206)
    for sx in (-1, 1):
        vida(p, sx * 0.221, yk, 1.206, t_pirinc, 0.0065)
    tac = [(-0.215, 0)] + [(-0.215 + 0.010 * k, z) for k, z in ((0, 0.022), (1, 0.030), (3, 0.033))] + [(-0.172 + 0.344 * i / 16, 0.034 + 0.026 * math.sin(math.pi * i / 16) ** 0.8) for i in range(17)] + [(0.185, 0.033), (0.205, 0.030), (0.215, 0.022), (0.215, 0)]
    p.append(mw.slab("tac", tac[::-1], 0.130, t_pirinc_antik, 0.006, "y", (0, 0.114, 1.250), ang=30))
    ic = ic_ofset(tac[::-1], 0.012)
    p.append(resim_cokgen([], t_lale_y, ic, (-0.180, 0.004, 0.180, 0.058)))
    p[-1].location = (0, -0.0166, 1.250)
    p.append(mw.sweep("tac_cita", mw.mitre(ic), [(-0.003, 0), (-0.001, 0.003), (0.002, 0.003), (0.004, 0)], t_pirinc_antik, plane="xz"))
    p[-1].location = (0, -0.016, 1.250)
    p.append(mw.spin("tepelik", (0, 0.050, 1.300), [(0.030, 0), (0.030, 0.010), (0.016, 0.014), (0.010, 0.017), (0.0145, 0.021), (0.009, 0.025), (0.0150, 0.030), (0.0160, 0.036), (0.0110, 0.043), (0, 0.045)], t_pirinc_antik, 16, ang=55))
    # Yan kol
    o = mw.spin("flans", (0, 0, 0), [(0.052, 0), (0.052, 0.006), (0.040, 0.012), (0.026, 0.016), (0.022, 0.034), (0, 0.036)], t_pirinc_antik, 22, "y", ang=45)
    kx, ky, kz = BW / 2 + 0.006, -0.030, 0.985
    p.append(yana(o, 1, kx, ky, kz))
    for k in range(4):
        a = math.radians(45 + 90 * k)
        vida_yan(p, kx + 0.008, ky + 0.040 * math.cos(a), kz + 0.040 * math.sin(a), t_pirinc, 0.0055, 1)
    p.append(mw.rod("kol", [(kx + 0.010, ky, kz), (kx + 0.040, ky, kz), (kx + 0.052, ky - 0.006, kz - 0.010), (kx + 0.054, ky - 0.030, kz - 0.046), (kx + 0.054, ky - 0.052, kz - 0.078), (kx + 0.060, ky - 0.058, kz - 0.086), (kx + 0.072, ky - 0.058, kz - 0.086)], [0.0125, 0.0120, 0.0110, 0.0105, 0.0105, 0.0100, 0.0095], t_pirinc_antik, n=10, sub=2))
    o = mw.spin("tutamak", (0, 0, 0), [(0.008, 0), (0.0135, 0.004), (0.0120, 0.012), (0.0185, 0.030), (0.0200, 0.046), (0.0150, 0.062), (0, 0.068)], t_ahsap_kirmizi, 16, "y", ang=60)
    p.append(yana(o, 1, kx + 0.066, ky - 0.058, kz - 0.086))
    return "Dev_CashRegister", sigdir_kutu(p, "Dev_CashRegister")


@yeni(boy=2048)
def dev_cctv():
    # Güvenlik masası: tüplü bej monitör, kollu kumanda, direkte kamera, laleli kupa; yeşil sac masa. Ekran eski yerinde ve boyunda.
    p = []
    Z = 0.760
    # Masa üstü: üç tahta, aşınmış
    p.append(mw.rr("tabla", (0, 0, 0), [(1.200, 0.600, 0.020, Z - 0.046), (1.236, 0.636, 0.030, Z - 0.040), (1.240, 0.640, 0.032, Z - 0.030), (1.240, 0.640, 0.032, Z - 0.012), (1.228, 0.628, 0.028, Z - 0.003), (1.212, 0.612, 0.022, Z)], t_mese_kizil, s=4, ang=55))
    for y in (-0.105, 0.105):
        p.append(mw.cb("derz", (0, y, Z + 0.0002), (1.200, 0.0035, 0.0008), t_maun, 0))
    # Köşebent ayaklar
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * 0.555, sy * 0.255
            p.append(mw.rr("ayak", (x, y, 0), [(0.076, 0.076, 0.008, 0.072), (0.080, 0.080, 0.010, 0.076), (0.080, 0.080, 0.010, Z - 0.044)], t_mandal_yesil, s=2, ang=45))
            top_ayak(p, x, y, 0.044, 0.078, t_pirinc_antik, t_lastik)
            for z in (0.130, 0.400, 0.660):
                vida(p, x, y - 0.040 if sy < 0 else 0, z, t_pirinc_antik, 0.0090) if sy < 0 else None
                vida_yan(p, x + sx * 0.040, y, z, t_pirinc_antik, 0.0090, sx)
        p.append(mw.cb("yan", (sx * 0.560, 0, 0.500), (0.020, 0.440, 0.430), t_mandal_yesil, 0.003))
        p.append(mw.cb("yan_alt", (sx * 0.555, 0, 0.190), (0.034, 0.440, 0.040), t_mandal_yesil, 0.004))
    p.append(mw.cb("on", (-0.140, -0.262, 0.622), (0.760, 0.022, 0.186), t_mandal_yesil, 0.004))
    p.append(mw.cb("arka", (0, 0.262, 0.570), (1.040, 0.022, 0.290), t_mandal_yesil, 0.004))
    p.append(mw.cb("arka_alt", (0, 0.255, 0.190), (1.040, 0.034, 0.040), t_mandal_yesil, 0.004))
    # Çekmece kutusu
    p.append(mw.cb("kutu", (0.335, -0.150, 0.590), (0.390, 0.240, 0.250), t_mandal_yesil, 0.006))
    p.append(mw.puck("cekmece", (0.335, -0.270, 0.596), 0.350, 0.200, 0.018, 0.014, t_mandal_yesil, 0.005, 3, "y", steps=2))
    p.append(mw.sweep("c_cita", mw.rrect(0.300, 0.150, 0.010, 3), halka_boru(0, 0.0030, 4), t_mandal_yesil, plane="xz"))
    p[-1].location = (0.335, -0.288, 0.596)
    p.append(mw.puck("kulp_taban", (0.335, -0.288, 0.590), 0.150, 0.046, 0.005, 0.010, t_pirinc_antik, 0.002, 3, "y", steps=1))
    p.append(mw.rod("kulp", [(0.274, -0.292, 0.598), (0.280, -0.312, 0.590), (0.300, -0.318, 0.586), (0.370, -0.318, 0.586), (0.390, -0.312, 0.590), (0.396, -0.292, 0.598)], 0.0095, t_pirinc_antik, n=8, sub=2, flat=(1.3, 0.8)))
    p.append(mw.spin("kilit", (0.480, -0.288, 0.660), [(0.013, 0), (0.013, 0.004), (0.009, 0.006), (0, 0.006)], t_pirinc_antik, 14, "y", ang=45))
    # Monitör
    mz, sy_ = 1.050, -0.036
    p.append(mw.spin("doner", (0, 0.090, Z), [(0.200, 0), (0.204, 0.006), (0.196, 0.016), (0.150, 0.022), (0.130, 0.036)], t_monitor, 32, ang=50))
    bw, bh = 0.744, 0.500
    on = [(bw - 0.030, bh - 0.030, 0.070, 0.092), (bw - 0.008, bh - 0.008, 0.078, 0.086), (bw, bh, 0.080, 0.072), (bw, bh, 0.080, 0.010), (bw - 0.010, bh - 0.010, 0.076, 0.0), (bw - 0.024, bh - 0.024, 0.070, -0.004), (bw - 0.030, bh - 0.030, 0.068, -0.030), (bw - 0.060, bh - 0.040, 0.050, -0.070), (bw - 0.170, bh - 0.130, 0.070, -0.170), (bw - 0.260, bh - 0.210, 0.070, -0.290), (bw - 0.290, bh - 0.240, 0.060, -0.310)]
    kasa = mw.rr("kasa", (0, 0, 0), on[::-1], t_monitor, s=5, axis="y", ang=50, caps=(True, False))
    kasa.location = (0, 0.012, 1.045)
    p.append(kasa)
    # Ön çerçeve ekranın çevresinde içe eğimli; koyu cam oyunun ekran düzleminin arkasında
    yf = 0.012 - 0.092
    cer = mw.sweep("cerceve", mw.rrect(0.636, 0.386, 0.030, 5), [(0.0395, -0.002), (0.030, 0.010), (0.010, 0.010), (0.0, 0.004), (-0.006, -0.040), (-0.006, -0.062)], t_monitor, plane="xz", ang=50)
    cer.location = (0, yf, mz)
    p.append(cer)
    p.append(mw.sweep("golge", mw.rrect(0.640, 0.390, 0.032, 5), [(0.0, -0.030), (-0.004, -0.046), (-0.012, -0.050)], t_siyah, plane="xz", ang=50))
    p[-1].location = (0, yf, mz)
    p.append(mw.puck("cam", (0, yf + 0.0535, mz), 0.644, 0.394, 0.002, 0.034, t_perde_siyah, 0.001, 5, "y", steps=1))
    for k in range(3):
        p.append(mw.spin("dugme", (0.070 + k * 0.042, yf - 0.002, 0.826), [(0.0125, 0), (0.0125, 0.007), (0.010, 0.010), (0, 0.010)], t_monitor_koyu, 14, "y", ang=45))
    p.append(mw.cb("marka", (-0.230, yf - 0.001, 0.826), (0.110, 0.004, 0.014), t_monitor_koyu, 0.002))
    for k in range(6):
        p.append(mw.cb("izgara", (0.232 + k * 0.012, yf - 0.0006, 0.826), (0.005, 0.003, 0.020), t_siyah, 0))
    for sx in (-1, 1):
        for k in range(7):
            o = mw.cb("panjur", (sx * (0.318 - 0.006), 0.110, 1.150 - k * 0.030), (0.008, 0.110, 0.010), t_monitor_koyu, 0.002)
            p.append(dondur(o, sx * 24))
    for k in range(7):
        p.append(mw.cb("arka_panjur", (0, 0.322, 1.130 - k * 0.022), (0.240, 0.006, 0.009), t_siyah, 0))
    for k in range(3):
        x = -0.060 + k * 0.060
        p.append(mw.rod("kablo", [(x, 0.318, 0.930), (x, 0.350 - 0.044, 0.900), (x * 0.9, 0.300, 0.820), (x + 0.16, 0.296, 0.772), (x + 0.30, 0.306, 0.700), (x + 0.34, 0.300, 0.560)], 0.0085, t_siyah, n=7, sub=2))
    # Kumanda kutusu: eğimli, dört renkli tuş, kırmızı kol
    kx, ky = 0.452, -0.172
    vs = [(-0.142, -0.120, 0), (0.142, -0.120, 0), (0.142, 0.110, 0), (-0.142, 0.110, 0), (-0.142, -0.120, 0.038), (0.142, -0.120, 0.038), (0.142, 0.110, 0.074), (-0.142, 0.110, 0.074)]
    o = mw.raw("kumanda", vs, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], t_pano_gri, 30, (kx, ky, Z))
    md = o.modifiers.new("b", "BEVEL")
    md.width, md.segments = 0.008, 2
    p.append(o)
    eg = math.degrees(math.atan2(0.036, 0.230))
    zu = lambda y: Z + 0.038 + (y + 0.120) * 0.036 / 0.230
    for k, m in enumerate((t_buton_k, t_buton_s, t_buton_y, t_buton_k)):
        x = -0.102 + k * 0.052
        p.append(mw.cb("yuva", (kx + x, ky - 0.056, zu(-0.056) + 0.001), (0.046, 0.054, 0.006), t_siyah, 0.002, rot=(eg, 0, 0)))
        p.append(mw.cb("tus", (kx + x, ky - 0.056, zu(-0.056) + 0.008), (0.037, 0.045, 0.014), m, 0.004, rot=(eg, 0, 0)))
    p.append(mw.spin("koruk", (kx + 0.066, ky + 0.046, zu(0.046) - 0.002), [(0.040, 0), (0.040, 0.006), (0.030, 0.010), (0.032, 0.016), (0.022, 0.022), (0.022, 0.028), (0.012, 0.034)], t_siyah, 18, rot=(eg, 0, 0), ang=50))
    p.append(mw.rod("cubuk", [(kx + 0.066, ky + 0.044, zu(0.046) + 0.020), (kx + 0.066, ky + 0.036, zu(0.046) + 0.082)], 0.0070, t_krom, n=8))
    p.append(mw.sphere("kol_top", (kx + 0.066, ky + 0.034, zu(0.046) + 0.098), (0.046, 0.046, 0.046), t_slot_kirmizi, segs=16))
    for sx in (-1, 1):
        for sy in (-0.106, 0.094):
            vida(p, 0, 0, 0, t_celik, 0.0060)
            dondur(p[-1], 0, x=-90 + eg, loc=(kx + sx * 0.128, ky + sy, zu(sy) + 0.0005))
    # Kamera: pirinç direk, mafsal, güneşlikli gövde
    dx, dy = 0.520, 0.060
    p.append(mw.spin("direk_taban", (dx, dy, Z), [(0.046, 0), (0.046, 0.008), (0.036, 0.014), (0.022, 0.022), (0.020, 0.030)], t_pirinc_antik, 20, ang=50))
    p.append(mw.cyl("direk", (dx, dy, Z + 0.180), 0.0170, 0.320, t_pirinc_antik, verts=14))
    p.append(mw.spin("bilezik", (dx, dy, Z + 0.300), [(0.017, 0), (0.024, 0.004), (0.024, 0.032), (0.017, 0.038)], t_pirinc_antik, 16, ang=50))
    p.append(mw.rod("kol", [(dx, dy, Z + 0.335), (dx, dy - 0.004, Z + 0.375), (dx - 0.006, dy - 0.022, Z + 0.420), (dx - 0.014, dy - 0.046, Z + 0.452)], 0.0165, t_monitor, n=12, sub=2))
    p.append(mw.sphere("mafsal", (dx - 0.012, dy - 0.040, Z + 0.440), (0.052, 0.052, 0.052), t_monitor_koyu, segs=14))
    km = []
    km.append(mw.rr("govde", (0, 0, 0), [(0.084, 0.076, 0.010, 0.0), (0.092, 0.084, 0.014, 0.006), (0.092, 0.084, 0.014, 0.196), (0.084, 0.076, 0.010, 0.204)], t_monitor, s=3, axis="y", ang=45))
    km.append(mw.rr("siper", (0, 0, 0.044), [(0.098, 0.012, 0.004, -0.010), (0.106, 0.016, 0.006, -0.004), (0.106, 0.016, 0.006, 0.238), (0.098, 0.012, 0.004, 0.244)], t_monitor, s=2, axis="y", ang=45))
    for sx in (-1, 1):
        km.append(mw.cb("siper_yan", (sx * 0.0505, -0.117, 0.030), (0.005, 0.240, 0.030), t_monitor, 0.001))
        vida_yan(km, sx * 0.053, -0.040, 0.026, t_pirinc_antik, 0.0065, sx)
        vida_yan(km, sx * 0.053, -0.190, 0.026, t_pirinc_antik, 0.0065, sx)
    km.append(mw.puck("on_cam", (0, -0.203, 0), 0.076, 0.068, 0.004, 0.010, t_siyah, 0.001, 2, "y", steps=1))
    km.append(mw.spin("mercek", (0, -0.204, -0.002), [(0.030, 0), (0.030, 0.010), (0.025, 0.013), (0.021, 0.006), (0.014, 0.008), (0, 0.011)], t_perde_siyah, 22, "y", ang=45))
    km.append(mw.spin("rakor", (0, 0.0, 0.0), [(0, -0.018), (0.012, -0.016), (0.014, 0.0)], t_siyah, 12, "y", ang=50))
    R = Matrix.Translation((dx + 0.020, dy + 0.020, Z + 0.487)) @ Matrix.Rotation(math.radians(-24), 4, "Z") @ Matrix.Rotation(math.radians(7), 4, "X")
    for o in km:
        mw.apply_mods(o) if o.modifiers else None
    bpy.context.view_layer.update()
    for o in km:
        o.data.transform(R @ o.matrix_world)
        o.matrix_world = Matrix()
    p += km
    p.append(mw.rod("k_kablo", [(dx + 0.022, dy + 0.034, Z + 0.486), (dx + 0.040, dy + 0.066, Z + 0.460), (dx + 0.046, dy + 0.062, Z + 0.360), (dx + 0.028, dy + 0.014, Z + 0.280), (dx + 0.030, dy + 0.012, Z + 0.160), (dx + 0.048, dy + 0.030, Z + 0.050), (dx + 0.056, dy + 0.070, Z + 0.012), (dx + 0.040, dy + 0.104, Z - 0.010), (dx + 0.030, dy + 0.104, Z - 0.200)], 0.0080, t_siyah, n=7, sub=3))
    for z in (0.170, 0.275):
        p.append(mw.torus("kelepce", (dx + 0.012, dy + 0.006, Z + z), 0.026, 0.0045, t_pirinc_antik))
    # Masanın altından sarkan kablolar
    for k in range(3):
        p.append(mw.rod("sarkan", [(-0.260 + k * 0.016, -0.236, 0.560), (-0.240 + k * 0.014, -0.232, 0.490 - k * 0.012), (-0.130, -0.230, 0.440 - k * 0.016), (-0.010 - k * 0.010, -0.232, 0.480 - k * 0.010), (0.140, -0.236, 0.545)], 0.0075, t_siyah, n=6, sub=3))
    # Laleli kupa ve tabağı
    cx, cy = -0.462, -0.180
    p.append(mw.spin("tabak", (cx, cy, Z), [(0.030, 0), (0.046, 0.004), (0.074, 0.013), (0.077, 0.016), (0.072, 0.0165), (0.044, 0.008), (0, 0.007)], t_porselen, 28, ang=70))
    p.append(mw.torus("tabak_bant", (cx, cy, Z + 0.0158), 0.0735, 0.0022, t_cini_kirmizi))
    lale_kupa_govde(p, cx, cy, Z + 0.007, 0.046, 0.078, 6)
    p.append(mw.disc("kahve", (cx, cy, Z + 0.007 + 0.066), 0.0405, t_kahve, 20))
    p.append(mw.rod("kulp", [(cx - 0.044, cy - 0.006, Z + 0.068), (cx - 0.066, cy - 0.012, Z + 0.070), (cx - 0.076, cy - 0.014, Z + 0.050), (cx - 0.066, cy - 0.012, Z + 0.028), (cx - 0.041, cy - 0.006, Z + 0.024)], 0.0060, t_porselen, n=8, sub=2))
    return "Dev_CctvDesk", sigdir_kutu(p, "Dev_CctvDesk")


def lale_kupa_govde(p, x, y, z, r, h, lale_n=6):
    """Porselen fincan: kırmızı kuşaklı, çevresinde kabartma laleler."""
    p.append(mw.spin("kupa", (x, y, z), [(r * 0.62, 0), (r * 0.68, h * 0.03), (r * 0.84, h * 0.16), (r * 0.97, h * 0.50), (r, h * 0.96), (r * 0.98, h), (r * 0.92, h * 0.985), (r * 0.90, h * 0.60), (r * 0.70, h * 0.12), (0, h * 0.10)], t_porselen, 28, ang=70))
    p.append(mw.torus("bant", (x, y, z + h * 0.94), r * 0.995, 0.0016, t_cini_kirmizi))
    for k in range(lale_n):
        a = 2 * math.pi * (k + 0.5) / lale_n
        ch = [(0, -0.013), (0.0080, -0.006), (0.0068, 0.006), (0.0098, 0.014), (0.0040, 0.007), (0, 0.016), (-0.0040, 0.007), (-0.0098, 0.014), (-0.0068, 0.006), (-0.0080, -0.006)]
        for q, m, dz in ((ch, t_cini_kirmizi, 0.012), ([(0, -0.016), (0.0013, -0.013), (0.0105, 0.004), (0.0060, 0.006), (0.0012, -0.004), (0.0012, 0.004), (-0.0012, 0.004), (-0.0012, -0.004), (-0.0060, 0.006), (-0.0105, 0.004), (-0.0013, -0.013)], t_cini_yesil, -0.010)):
            vs = []
            for px, pz in q:
                zz = h * 0.56 + dz + pz
                t = zz / h
                rr_ = r * (0.84 + (t - 0.16) / 0.34 * 0.13 if t < 0.5 else 0.97 + (t - 0.5) / 0.46 * 0.03) + 0.0006
                an = a + px / r
                vs.append((x + rr_ * math.cos(an), y + rr_ * math.sin(an), z + zz))
            p.append(mw.raw("lale", vs, [tuple(range(len(vs)))], m, 80))


t_porselen = T("T_Porselen", rgb(244, 238, 224), puruz=0.16, kir=0.08)
t_cini_kirmizi, t_cini_yesil = T("T_CiniKirmizi", rgb(190, 44, 40), puruz=0.2), T("T_CiniYesil", rgb(58, 122, 74), puruz=0.25)
t_kahve = T("T_Kahve", rgb(52, 28, 18), puruz=0.10)
t_kagit_krem = T("T_TusKrem", rgb(244, 234, 208), puruz=0.28, kir=0.12)
t_ahsap_kirmizi = T("T_AhsapKirmizi", rgb(142, 44, 26), "ahsap", rgb(96, 24, 14), puruz=0.22, kabart=0.08)


t_deri_bordo = T("T_DeriBordo", rgb(150, 26, 38), "tas", rgb(118, 14, 26), puruz=0.30, kenar=0.22, kenar_renk=rgb(196, 76, 76), kir=0.30, olcek=1.6, kabart=0.10)
t_kristal, t_buz = glass, T("T_Buz", rgb(226, 238, 244), puruz=0.10)
t_emaye_yesil = T("T_EmayeYesil", rgb(30, 98, 58), puruz=0.16, kir=0.10)
t_kablo_kirmizi = T("T_KabloKirmizi", rgb(150, 34, 32), "orgu", rgb(110, 18, 20), puruz=0.8, kabart=0.3, olcek=1.0)
t_kablo_kahve = T("T_KabloKahve", rgb(104, 58, 42), "kumas", rgb(74, 38, 28), puruz=0.8, kabart=0.3)


def pinpon(p, x, y, z, m1, m2, n, r=0.020, h=0.0062):
    """Kumar fişi sütunu."""
    for k in range(n):
        dx, dy = 0.0022 * math.sin(k * 2.3), 0.0022 * math.cos(k * 3.1)
        p.append(mw.spin("fis", (x + dx, y + dy, z + k * h), [(r * 0.94, 0), (r, h * 0.2), (r, h * 0.8), (r * 0.94, h), (0, h)], m1 if k % 2 else m2, 14, ang=45))


def butce(p, hedef):
    """Parçaları büyükten başlayarak seyreltir; toplam üçgen hedefi aşmaz. Küçük parçalar olduğu gibi kalır."""
    say = lambda o: sum(len(q.vertices) - 2 for q in o.data.polygons)
    T_ = [say(o) for o in p]
    top = sum(T_)
    if top <= hedef:
        return p
    buyuk = [(o, t) for o, t in zip(p, T_) if t >= 90]
    kalan = top - sum(t for _, t in buyuk)
    k = max(0.2, (hedef - kalan) / max(1, sum(t for _, t in buyuk)))
    for o, t in buyuk:
        d = o.modifiers.new("seyrelt", "DECIMATE")
        d.ratio = k
        dg = bpy.context.evaluated_depsgraph_get()
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        o.modifiers.clear()
        o.data = me
    print("BUTCE", top, ">", sum(say(o) for o in p), "oran", round(k, 2))
    return p


def kapitone(p, x, z, w, h, y, m, dm, nx=3, nz=3, der=0.030, yan=0, x_=0.0):
    """Baklava kapitone deri pano; düğümlerde düğme. nx, nz: baklava sayısı."""
    N, M_ = nx * 6, nz * 6
    vs, fs = [], []
    for i in range(M_ + 1):
        for j in range(N + 1):
            u, v = j / N, i / M_
            a, b = u * nx, v * nz
            q = abs(math.sin(math.pi * (a + b) / 2 * 1.0) * math.sin(math.pi * (a - b) / 2 * 1.0))
            k = min(1.0, min(u, 1 - u) * 9, min(v, 1 - v) * 9) ** 0.5
            dug = min(math.hypot(a - A_, (b - B_)) for A_ in range(nx + 1) for B_ in range(nz + 1) if (A_ + B_) % 2 == 0)
            d = der * k * (0.26 + 0.74 * q ** 0.42) * min(1.0, 0.45 + dug * 1.5)
            vs.append(((u - 0.5) * w, -d, (v - 0.5) * h))
    for i in range(M_):
        for j in range(N):
            a = i * (N + 1) + j
            fs.append((a, a + 1, a + N + 2, a + N + 1))
    pr = [mw.raw("kapitone", vs, fs, m, 80)]
    for A_ in range(nx + 1):
        for B_ in range(nz + 1):
            if (A_ + B_) % 2 == 0 and 0 < A_ < nx and 0 < B_ < nz:
                pr.append(mw.spin("dugme", ((A_ / nx - 0.5) * w, -der * 0.10, (B_ / nz - 0.5) * h), [(0.013, 0), (0.0125, 0.005), (0.007, 0.0095), (0, 0.0105)], dm, 10, "y", ang=70))
    pr.append(mw.sweep("cita", mw.mitre([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]), [(-0.006, 0.0), (-0.004, 0.012), (0.004, 0.016), (0.014, 0.010), (0.020, 0.0)], t_maun, plane="xz", ang=50))
    for o in pr:
        lx, ly, lz = o.location
        if yan:
            o.rotation_euler = (0, 0, math.radians(90 * yan))
            o.location = (x_ - ly * yan, y + lx * yan, z + lz)
        else:
            o.location = (x + lx, y + ly, z + lz)
    p += pr


@yeni(boy=2048)
def bar_front():
    # Ahşap bar: kapitone deri panolar, pirinç ayak borusu ve top ayaklar. Üst yüzey ve musluk kulesi eski yerinde; raf görüşü kapattığı için yok.
    p = []
    f, yb = -0.215, 0.275
    ZT = 1.1155
    yc, D = (f + yb) / 2, yb - f
    for x in (-1.22, 0.0, 1.22):
        for y in (f + 0.050, yb - 0.050):
            top_ayak(p, x, y, 0.050, 0.092, t_pirinc_antik)
    p.append(mw.rr("supurgelik", (0, yc, 0), [(2.800, D + 0.060, 0.050, 0.086), (2.816, D + 0.076, 0.058, 0.092), (2.816, D + 0.076, 0.058, 0.176), (2.796, D + 0.056, 0.050, 0.190), (2.780, D + 0.040, 0.044, 0.206), (2.764, D + 0.024, 0.040, 0.210)], t_maun, s=4, ang=45))
    p.append(mw.rr("govde", (0, yc, 0), [(2.740, D, 0.030, 0.200), (2.740, D, 0.030, 1.020)], t_maun, s=4, ang=45, caps=(False, False)))
    p.append(mw.rr("sacak", (0, yc, 0), [(2.750, D + 0.010, 0.034, 0.968), (2.780, D + 0.040, 0.044, 0.976), (2.780, D + 0.040, 0.044, 0.992), (2.800, D + 0.060, 0.050, 1.008), (2.836, D + 0.096, 0.060, 1.030), (2.836, D + 0.096, 0.060, 1.046)], t_maun, s=4, ang=50))
    p.append(mw.rr("tabla", (0, 0, 0), [(2.830, 0.680, 0.070, 1.040), (2.884, 0.734, 0.094, 1.046), (2.900, 0.750, 0.100, 1.060), (2.900, 0.750, 0.100, 1.088), (2.888, 0.738, 0.095, 1.104), (2.862, 0.712, 0.084, 1.1125), (2.830, 0.680, 0.070, ZT)], t_maun, s=6, ang=60))
    # Ön: üç kapitone pano, aralarında yivli ahşap; uçlarda sütunce
    for k in (-1, 0, 1):
        kapitone(p, k * 0.840, 0.590, 0.690, 0.640, f - 0.004, t_deri_bordo, t_pirinc, 4, 4)
    for x in (-1.300, -0.420, 0.420, 1.300):
        w = 0.104 if abs(x) < 1 else 0.112
        p.append(mw.cb("dikme", (x, f - 0.008, 0.590), (w, 0.022, 0.750), t_maun, 0.005))
        for q in (-1, 0, 1):
            p.append(mw.rod("yiv", [(x + q * 0.026, f - 0.019, 0.290), (x + q * 0.026, f - 0.019, 0.890)], 0.0085, t_maun, n=6, ang=80))
    for sx in (-1, 1):
        kapitone(p, 0, 0.590, 0.340, 0.640, yc, t_deri_bordo, t_pirinc, 2, 4, yan=sx, x_=sx * 1.374)
    # Arka: dört kapak
    for k in range(4):
        x = -0.990 + k * 0.660
        o = [mw.puck("kapak", (0, 0, 0), 0.630, 0.700, 0.014, 0.006, t_maun, 0.004, 2, "y", steps=1), mw.sweep("k_cita", mw.mitre([(-0.235, -0.270), (0.235, -0.270), (0.235, 0.270), (-0.235, 0.270)]), [(-0.004, 0), (-0.002, 0.006), (0.010, 0.004), (0.020, 0)], t_maun, plane="xz")]
        o[1].location.y = -0.014
        kx = 0.270 * (1 if k % 2 else -1)
        o.append(mw.spin("topuz", (kx, -0.014, 0.0), [(0.012, 0), (0.007, 0.006), (0.007, 0.012), (0.016, 0.020), (0.017, 0.027), (0.010, 0.034), (0, 0.036)], t_pirinc, 12, "y", ang=60))
        for z in (-0.260, 0.260):
            o.append(mw.cb("mentese", (-kx * 1.15, -0.014, z), (0.016, 0.012, 0.070), t_pirinc, 0.003))
        for q in o:
            q.rotation_euler.z += math.pi
            q.location = (x - q.location.x, yb - q.location.y, 0.590 + q.location.z)
        p += o
    # Ayak borusu: uçları gövdeye döner
    zr = 0.260
    p.append(mw.rod("boru", [(-1.418, -0.060, zr), (-1.420, -0.240, zr), (-1.416, -0.350, zr), (-1.376, -0.402, zr), (-1.300, -0.409, zr), (0, -0.409, zr), (1.300, -0.409, zr), (1.376, -0.402, zr), (1.416, -0.350, zr), (1.420, -0.240, zr), (1.418, -0.060, zr)], 0.0215, t_pirinc_antik, n=12, sub=2))
    for x in (-1.300, -0.420, 0.420, 1.300):
        p.append(mw.spin("bilezik", (x - 0.020, -0.409, zr), [(0.0215, 0), (0.0285, 0.004), (0.0285, 0.036), (0.0215, 0.040)], t_pirinc_antik, 14, "z", rot=(0, 90, 0), ang=50))
        p.append(mw.rod("kol", [(x, -0.405, zr), (x, -0.330, zr - 0.004), (x, f - 0.004, zr - 0.010)], 0.0125, t_pirinc_antik, n=8))
        p.append(mw.spin("rozet", (x, f - 0.014, zr - 0.010), [(0.034, 0), (0.034, 0.006), (0.024, 0.012), (0.014, 0.014)], t_pirinc_antik, 14, "y", ang=50))
    for sx in (-1, 1):
        p.append(yana(mw.spin("rozet", (0, 0, 0), [(0.034, 0), (0.034, 0.010), (0.024, 0.024), (0.0215, 0.046)], t_pirinc_antik, 14, "y", ang=50), sx, sx * 1.374, -0.080, zr))
    # Musluk kulesi (eski yerinde), pirinç; üç krem topuzlu kol
    tx, tz = -0.25, ZT
    p.append(mw.puck("tepsi", (tx, -0.04, tz - 0.001), 0.560, 0.240, 0.022, 0.030, t_pirinc_antik, 0.005, 4, steps=1))
    p.append(mw.puck("tepsi_ic", (tx, -0.04, tz + 0.0206), 0.516, 0.196, 0.0010, 0.016, t_siyah, 0.0005, 3, steps=1))
    for q in range(13):
        p.append(mw.cb("izgara", (tx - 0.234 + 0.039 * q, -0.04, tz + 0.0225), (0.013, 0.192, 0.005), t_celik, 0))
    for x in (tx - 0.170, tx + 0.170):
        p.append(mw.spin("direk", (x, 0.090, tz), [(0.052, 0), (0.052, 0.010), (0.040, 0.018), (0.032, 0.030), (0.027, 0.044), (0.027, 0.210), (0.034, 0.216), (0.034, 0.232), (0.027, 0.240), (0.027, 0.270)], t_pirinc_antik, 18, ang=48))
    p.append(mw.spin("govde2", (tx - 0.272, 0.090, tz + 0.300), [(0, -0.026), (0.018, -0.022), (0.026, -0.008), (0.040, 0.0), (0.047, 0.010), (0.047, 0.534), (0.040, 0.544), (0.026, 0.552), (0.018, 0.566), (0, 0.570)], t_pirinc_antik, 20, "z", rot=(0, 90, 0), ang=48))
    for q, m in enumerate((t_kirmizi, t_kagit_krem, t_mandal_yesil)):
        x = tx - 0.170 + 0.170 * q
        p.append(mw.rod("musluk", [(x, 0.050, tz + 0.300), (x, 0.000, tz + 0.298), (x, -0.036, tz + 0.284), (x, -0.045, tz + 0.250), (x, -0.045, tz + 0.205)], [0.017, 0.015, 0.0135, 0.013, 0.0115], t_pirinc_antik, n=10, sub=2))
        p.append(mw.spin("rozet", (x, 0.046, tz + 0.300), [(0.026, 0), (0.026, 0.006), (0.018, 0.010)], t_pirinc_antik, 14, "y", ang=50))
        e = (-7, 5, -11)[q]
        p.append(mw.spin("kol", (x, 0.060, tz + 0.340), [(0.017, -0.006), (0.017, 0.010), (0.010, 0.016), (0.010, 0.040), (0.016, 0.046), (0.018, 0.056), (0.0255, 0.110), (0.0275, 0.150), (0.0235, 0.180), (0.0120, 0.196), (0, 0.200)], [t_pirinc_antik], 14, rot=(e, 0, 0), ang=50))
        ko = p[-1].data
        ko.materials.append(m)
        for pl in ko.polygons:
            if sum(ko.vertices[v].co.z for v in pl.vertices) / len(pl.vertices) > 0.050:
                pl.material_index = 1
    # Sol: kapaklı kase ve fişler; sağ: buz kovası, sürahi, kristal bardaklar
    p.append(mw.spin("kase", (-1.180, 0.090, ZT), [(0.042, 0), (0.048, 0.004), (0.028, 0.012), (0.034, 0.018), (0.078, 0.034), (0.096, 0.056), (0.098, 0.064), (0.100, 0.066), (0.098, 0.070), (0.084, 0.086), (0.054, 0.104), (0.022, 0.114), (0.010, 0.120), (0.016, 0.128), (0.012, 0.138), (0, 0.142)], t_pirinc_antik, 24, ang=48))
    for x, y, n, a, b in ((-1.030, 0.020, 5, t_kirmizi, t_kagit), (-0.985, 0.040, 7, t_mavi, t_kagit), (-0.940, 0.010, 4, t_siyah, t_kagit), (-0.990, -0.010, 3, t_kirmizi, t_kagit)):
        pinpon(p, x, y, ZT, a, b, n)
    kx, ky = 1.200, 0.130
    p.append(mw.spin("kova", (kx, ky, ZT), [(0.062, 0), (0.066, 0.003), (0.070, 0.012), (0.068, 0.018), (0.084, 0.150), (0.092, 0.154), (0.094, 0.162), (0.090, 0.168), (0.082, 0.164), (0.078, 0.140), (0, 0.136)], t_pirinc_antik, 26, ang=48))
    for a in (-90, 30, 160):
        a = math.radians(a)
        p.append(mw.torus("halka", (kx + 0.083 * math.cos(a), ky + 0.083 * math.sin(a), ZT + 0.092), 0.020, 0.0035, t_pirinc, rot=(90, 0, math.degrees(a) + 90)))
    rnd = random.Random(8)
    for k in range(9):
        a, r_ = k * 2.4, 0.052 * (k / 9) ** 0.5
        p.append(mw.cb("buz", (kx + r_ * math.cos(a), ky + r_ * math.sin(a), ZT + 0.158 + 0.012 * (k < 3)), (0.036, 0.036, 0.034), t_buz, 0.005, rot=(rnd.uniform(-30, 30), rnd.uniform(-30, 30), rnd.uniform(0, 90))))
    p.append(mw.spin("surahi", (1.020, 0.110, ZT), [(0.040, 0), (0.044, 0.004), (0.045, 0.110), (0.036, 0.128), (0.018, 0.140), (0.016, 0.170), (0.024, 0.176), (0.012, 0.180), (0.010, 0.188), (0.024, 0.204), (0.022, 0.222), (0, 0.232)], t_kristal, 12, ang=30))
    for x, y in ((0.920, 0.060), (0.955, 0.170)):
        p.append(mw.spin("bardak", (x, y, ZT), [(0.028, 0), (0.031, 0.004), (0.036, 0.082), (0.033, 0.082), (0.028, 0.012), (0, 0.010)], t_kristal, 12, ang=30))
    return "Bar_Front", sigdir_kutu(butce(p, 11900), "Bar_Front")


@yeni(boy=1024)
def bar_stool():
    # Bordo kadife minder, perçinli çelik çember, çelik direk, pirinç ayak halkası, basamaklı pirinç taban. Oturak yüksekliği aynı.
    p = []
    for k in range(4):
        a = math.radians(45 + 90 * k)
        p.append(mw.spin("ayak", (0.140 * math.cos(a), 0.140 * math.sin(a), 0), [(0.017, 0), (0.019, 0.003), (0.019, 0.010), (0.012, 0.014), (0.012, 0.024)], t_pirinc_antik, 10, ang=50))
    p.append(mw.spin("taban", (0, 0, 0), [(0, 0.020), (0.180, 0.020), (0.194, 0.024), (0.200, 0.034), (0.200, 0.054), (0.194, 0.064), (0.180, 0.069), (0.150, 0.073), (0.147, 0.077), (0.147, 0.085), (0.141, 0.092), (0.112, 0.097), (0.109, 0.101), (0.109, 0.108), (0.103, 0.115), (0.082, 0.119), (0.079, 0.123), (0.079, 0.134), (0.073, 0.141), (0.050, 0.145), (0.046, 0.150)], t_pirinc_antik, 36, ang=42))
    p.append(mw.spin("direk", (0, 0, 0), [(0.0385, 0.142), (0.0385, 0.612)], t_celik, 22))
    p.append(mw.spin("boyun", (0, 0, 0), [(0.0385, 0.590), (0.052, 0.594), (0.054, 0.602), (0.054, 0.612), (0.074, 0.616), (0.078, 0.622), (0.078, 0.634)], t_pirinc_antik, 24, ang=45))
    zr = 0.292
    p.append(mw.rod("halka", [(0.172 * math.cos(2 * math.pi * k / 30), 0.172 * math.sin(2 * math.pi * k / 30), zr) for k in range(30)], 0.0125, t_pirinc_antik, n=9, closed=True))
    p.append(mw.spin("gobek", (0, 0, zr), [(0.0385, -0.024), (0.048, -0.022), (0.050, -0.016), (0.050, 0.016), (0.048, 0.022), (0.0385, 0.024)], t_pirinc_antik, 22, ang=42))
    for t in (-90, 30, 150):
        a = math.radians(t)
        p.append(mw.rod("kol", [(0.042 * math.cos(a), 0.042 * math.sin(a), zr), (0.170 * math.cos(a), 0.170 * math.sin(a), zr)], [0.0115, 0.0095], t_pirinc_antik, n=8, caps=False))
        o = mw.spin("vida", (0, 0, 0), [(0.0100, 0), (0.0090, 0.003), (0, 0.0045)], t_pirinc, 8, "y", ang=60)
        b = a + math.radians(60)
        dondur(o, math.degrees(b) + 90, loc=(0.0495 * math.cos(b), 0.0495 * math.sin(b), zr))
        p.append(o)
    p.append(mw.spin("cember", (0, 0, 0), [(0, 0.630), (0.170, 0.630), (0.183, 0.633), (0.186, 0.638), (0.187, 0.668), (0.192, 0.671), (0.193, 0.678), (0.188, 0.682)], t_celik, 40, ang=42))
    for k in range(18):
        a = 2 * math.pi * k / 18
        o = mw.spin("percin", (0, 0, 0), [(0.0062, 0), (0.0046, 0.0030), (0, 0.0042)], t_pirinc, 7, "y", ang=70)
        p.append(dondur(o, math.degrees(a) + 90, loc=(0.1862 * math.cos(a), 0.1862 * math.sin(a), 0.6535)))
    p.append(mw.spin("minder", (0, 0, 0), [(0.186, 0.678), (0.196, 0.684), (0.200, 0.698), (0.200, 0.738), (0.197, 0.750), (0.1925, 0.7545), (0.188, 0.759), (0.170, 0.768), (0.135, 0.7765), (0.080, 0.7825), (0.030, 0.7838), (0, 0.784)], t_kadife, 40, ang=80))
    p.append(boru_kapali("fitil", [(0.1945 * math.cos(2 * math.pi * k / 40), 0.1945 * math.sin(2 * math.pi * k / 40), 0.7545) for k in range(40)], 0.0036, t_kadife, 5))
    for d in (-0.004, 0.004):
        dikis(p, [(d, 0.2003, 0.686), (d, 0.2003, 0.750)], (0, 1, 0), t_kadife_fitil, 0.0065, 0.0045, 0.0016, 0.0006)
    return "Bar_Stool", sigdir_kutu(p, "Bar_Stool")


@yeni(boy=1024)
def bar_pendant():
    # Delikli makine tamburu abajur: çelik gövde, iki pres kaburga, arkada menteşe; pirinç havalandırmalı başlık, kırmızı örgü kordon.
    p = [mw.spin("tavan", (0, 0, 0), [(0.010, -0.066), (0.0135, -0.064), (0.0135, -0.050), (0.018, -0.047), (0.018, -0.034), (0.030, -0.030), (0.058, -0.028), (0.064, -0.024), (0.066, -0.018), (0.066, 0)], t_pirinc_antik, 28, ang=45)]
    for k in range(4):
        a = math.radians(90 * k + 30)
        p.append(mw.spin("vida", (0.050 * math.cos(a), 0.050 * math.sin(a), -0.030), [(0, -0.003), (0.005, -0.0015), (0.005, 0.003)], t_pirinc, 7))
    p.append(mw.rod("kordon", [(0, 0, -0.060), (0, 0, -0.440)], 0.0062, t_kablo_kirmizi, n=8))
    p.append(mw.spin("baslik", (0, 0, 0), [(0.088, -0.604), (0.088, -0.596), (0.080, -0.590), (0.076, -0.584), (0.076, -0.548), (0.072, -0.540), (0.060, -0.534), (0.056, -0.528), (0.054, -0.518), (0.044, -0.506), (0.034, -0.500), (0.031, -0.494), (0.030, -0.482), (0.022, -0.474), (0.015, -0.470), (0.015, -0.446), (0.012, -0.440), (0, -0.440)], t_pirinc_antik, 30, ang=45))
    for k in range(14):
        a = 2 * math.pi * k / 14
        o = mw.slab("yarik", [(-0.0045, -0.009), (0.0045, -0.009), (0.0045, 0.009), (0.0025, 0.012), (-0.0025, 0.012), (-0.0045, 0.009)], 0.0004, t_siyah, 0, "y", bottom=False)
        p.append(dondur(o, math.degrees(a) + 90, loc=(0.0757 * math.cos(a), 0.0757 * math.sin(a), -0.568)))
    R, z0, z1 = 0.1525, -0.876, -0.630
    dis = [(0.1540, -0.889), (0.1580, -0.893), (0.1600, -0.887), (0.1600, -0.876), (0.1570, -0.870), (R, -0.866), (R, -0.642), (0.1570, -0.638), (0.1600, -0.632), (0.1590, -0.620), (0.1540, -0.612), (0.1440, -0.606), (0.088, -0.600), (0, -0.598)]
    p.append(mw.spin("tambur", (0, 0, 0), dis, t_celik, 40, ang=45))
    ic = [(0, -0.604), (0.1430, -0.612), (0.1490, -0.640), (0.1490, -0.880), (0.1540, -0.889)]
    p.append(mw.spin("ic", (0, 0, 0), ic, t_pirinc, 40, ang=50))
    # Delikler: kaburga ve menteşe yerleri boş
    for row in range(8):
        for k in range(40):
            a = 360 / 40 * (k + 0.5 * (row % 2))
            fark = lambda b: abs((a - b + 180) % 360 - 180)
            if fark(0) < 13 or fark(180) < 13 or fark(90) < 8:
                continue
            o = mw.disc("delik", (0, 0, 0), 0.0072, warm, 6, "y")
            o.data.transform(Matrix.Rotation(math.radians(a), 4, "Z") @ Matrix.Translation((0, -(R * math.cos(math.pi / 40) + 0.0010), -0.848 + 0.0268 * row)))
            p.append(o)
    # Kaburgalar (yanlarda) ve menteşe (arkada)
    for a in (0, 180):
        k = []
        k.append(mw.puck("kaburga", (0, 0, 0), 0.040, 0.186, 0.006, 0.019, t_celik, 0.0025, 4, "y", steps=1))
        for z in (-0.070, 0.070):
            civi(k, 0, -0.006, z, t_pirinc, 0.0075)
        for o in k:
            y, z = o.location.y, o.location.z
            aa = math.radians(a)
            o.rotation_euler = (0, 0, aa)
            o.location = ((-(R - 0.0015) + y) * -math.sin(aa), (-(R - 0.0015) + y) * math.cos(aa), -0.754 + z)
            p.append(o)
    for z in (-0.690, -0.820):
        p.append(yana(mw.puck("mentese", (0, 0, 0), 0.034, 0.038, 0.005, 0.004, t_pirinc_antik, 0.0015, 2, "y", steps=1), 1, R - 0.001, 0, z))
        p.append(mw.cyl("mil", (R + 0.006, 0, z), 0.0050, 0.040, t_pirinc_antik, verts=8))
    p.append(mw.spin("duy", (0, 0, 0), [(0.024, -0.780), (0.027, -0.774), (0.027, -0.604)], t_pirinc_antik, 14, ang=45))
    ampul(p, 0, 0, -0.775, 0.050, 0.108, warm, 14)
    return "Bar_Pendant", sigdir_kutu(p, "Bar_Pendant")


@yeni(boy=512)
def bar_neon_duck():
    # Silindir şapkalı neon ördek: saydam levha, pirinç ayaklar, yeşil kutu, kahverengi kablo. Köken alt orta.
    p = []
    X, Z = lambda a: (a - 324) * 0.00112, lambda b: (1232 - b) * 0.001075

    def yol(ad, pts, m, kapali=False, r=0.0100, y=0.0):
        p.append(mw.rod(ad, [(X(a), y, Z(b)) for a, b in pts], r, m, n=8, sub=2 if len(pts) > 14 else 3, closed=kapali))

    dis = [(-0.300, 0.010), (0.296, 0.010), (0.318, 0.018), (0.330, 0.038), (0.330, 0.462), (0.320, 0.484), (0.298, 0.494), (0.176, 0.496), (0.142, 0.510), (0.112, 0.540), (0.072, 0.558), (0.010, 0.5635), (-0.052, 0.560), (-0.092, 0.542), (-0.120, 0.512), (-0.152, 0.496), (-0.300, 0.494), (-0.324, 0.484), (-0.336, 0.462), (-0.336, 0.038), (-0.324, 0.018)]
    p.append(mw.slab("levha", dis, 0.010, glass, 0.0025, "y", (0, 0.030, 0)))
    for x, z in ((-0.292, 0.052), (0.286, 0.052), (-0.292, 0.452), (0.286, 0.452)):
        p.append(mw.spin("ayak", (x, 0.051, z), [(0.0150, 0), (0.0150, 0.0215)], t_pirinc_antik, 14, "y"))
        p.append(mw.spin("bas", (x, 0.020, z), [(0.0225, 0), (0.0225, 0.004), (0.0170, 0.008), (0, 0.010)], t_pirinc_antik, 16, "y", ang=50))
        for a in (0, 90):
            p.append(mw.cb("yarik", (x, 0.0105, z), (0.018, 0.001, 0.0035), t_siyah, 0, rot=(0, a, 0)))
    yol("sapka", [(258, 826), (268, 780), (278, 748), (292, 740), (340, 750), (382, 760), (392, 772), (384, 808), (372, 842)], neon_y)
    yol("siper", [(214, 806), (240, 806), (300, 828), (358, 848), (386, 862), (392, 880), (370, 888), (310, 870), (240, 846), (208, 828)], neon_y, True)
    yol("bas_on", [(232, 852), (208, 876), (192, 902), (186, 926)], neon_y)
    yol("bas_arka", [(356, 888), (370, 922), (364, 962), (344, 988), (322, 1002)], neon_y)
    yol("govde", [(204, 984), (212, 1000), (206, 1016), (176, 1040), (154, 1080), (158, 1126), (194, 1166), (274, 1184), (376, 1180), (448, 1150), (488, 1100), (500, 1042), (492, 1002), (468, 990), (438, 1004), (390, 1008), (346, 1002), (320, 1006)], neon_y)
    yol("kanat", [(262, 1078), (274, 1056), (312, 1043), (370, 1048), (424, 1048), (440, 1058), (430, 1080), (404, 1092), (388, 1098), (408, 1106), (386, 1122), (362, 1122), (374, 1134), (332, 1142), (290, 1130), (266, 1106)], neon_y, True)
    yol("gaga", [(110, 922), (122, 908), (146, 922), (176, 926), (206, 930), (220, 946), (216, 966), (196, 984), (158, 988), (128, 984), (120, 966), (134, 956), (114, 938)], amber, True, 0.0095)
    yol("agiz", [(138, 958), (166, 968), (198, 962)], amber, False, 0.0070)
    p.append(mw.sphere("goz", (X(245), 0.004, Z(914)), (0.026, 0.014, 0.044), neon_y, segs=12))
    # Kelepçeler
    for a, b, rz in ((258, 822, 12), (350, 846, 12), (190, 924, 0), (208, 1012, -40), (322, 1002, 30), (317, 1184, 0)):
        p.append(mw.cb("kelepce", (X(a), 0.002, Z(b)), (0.0150, 0.026, 0.0245), t_pirinc_antik, 0.004, rot=(0, rz, 0)))
        civi(p, X(a), -0.0108, Z(b), t_pirinc, 0.0045)
    # Bağlantı kutusu ve kablo
    kx, kz = X(476) + 0.045, Z(908)
    p.append(mw.puck("kutu", (kx, 0.021, kz), 0.078, 0.086, 0.026, 0.008, t_emaye_yesil, 0.004, 3, "y", steps=1))
    for sx in (-1, 1):
        for sz in (-1, 1):
            civi(p, kx + sx * 0.028, -0.005, kz + sz * 0.032, t_pirinc, 0.0060)
    p.append(mw.rod("kablo", [(X(396), 0.008, Z(822)), (X(430), 0.010, Z(806)), (kx - 0.020, 0.012, Z(816)), (kx, 0.012, kz + 0.040)], 0.0060, t_kablo_kahve, n=7, sub=3))
    p.append(mw.rod("kablo", [(kx, 0.012, kz - 0.040), (kx + 0.022, 0.012, kz - 0.090), (kx + 0.024, 0.012, kz - 0.180), (kx - 0.030, 0.012, Z(1178)), (X(380), 0.012, Z(1212)), (X(280), 0.012, Z(1214)), (X(200), 0.012, Z(1192)), (X(168), 0.010, Z(1156))], 0.0060, t_kablo_kahve, n=7, sub=3))
    p.append(mw.spin("rakor", (0, 0.024, 0), [(0.008, -0.011), (0.013, -0.008), (0.013, 0.002), (0.018, 0.004), (0.018, 0.014), (0.012, 0.018)], t_pirinc_antik, 12, ang=45))
    return "Bar_NeonDuck", sigdir_kutu(p, "Bar_NeonDuck")


def tavan_gulu(p, m, r=0.060, alt=-0.070):
    p.append(mw.spin("tavan", (0, 0, 0), [(0.009, alt), (0.013, alt + 0.002), (0.013, alt + 0.014), (0.018, alt + 0.017), (0.022, -0.040), (0.034, -0.030), (r * 0.80, -0.026), (r * 0.96, -0.021), (r, -0.014), (r, 0)], m, 26, ang=45))
    for k in range(3):
        a = math.radians(120 * k - 60)
        p.append(mw.spin("vida", (r * 0.74 * math.cos(a), r * 0.74 * math.sin(a), -0.027), [(0, -0.0032), (0.0055, -0.0016), (0.0055, 0.003)], t_pirinc, 8))


@yeni(boy=1024)
def casino_lamp():
    # Yeşil emaye kubbe, pirinç başlık ve yanında askı kancası; kahverengi örgü kordon. Işık noktası aynı.
    p = []
    tavan_gulu(p, t_pirinc_antik, 0.066)
    p.append(mw.rod("kordon", [(0, 0, -0.066), (0, 0, -0.700)], 0.0062, t_kablo_kahve, n=8))
    p.append(mw.spin("baslik", (0, 0, 0), [(0.108, -0.916), (0.110, -0.906), (0.108, -0.890), (0.096, -0.884), (0.076, -0.880), (0.054, -0.868), (0.044, -0.850), (0.040, -0.820), (0.048, -0.814), (0.052, -0.804), (0.050, -0.792), (0.038, -0.776), (0.026, -0.768), (0.018, -0.762), (0.018, -0.750), (0.023, -0.746), (0.023, -0.726), (0.016, -0.720), (0.014, -0.704), (0.008, -0.698), (0, -0.698)], t_pirinc_antik, 28, ang=45))
    for k in range(4):
        a = math.radians(90 * k + 45)
        p.append(dondur(mw.spin("vida", (0, 0, 0), [(0.0075, 0), (0.0060, 0.0030), (0, 0.0045)], t_pirinc, 8, "y", ang=60), math.degrees(a) + 90, loc=(0.1090 * math.cos(a), 0.1090 * math.sin(a), -0.898)))
    p.append(mw.rod("kanca", [(0.040, 0, -0.822), (0.070, 0, -0.812), (0.096, 0, -0.828), (0.104, 0, -0.856), (0.098, 0, -0.884)], 0.0070, t_pirinc_antik, n=8, sub=3))
    p.append(mw.sphere("kanca_top", (0.097, 0, -0.886), (0.022, 0.022, 0.022), t_pirinc_antik, segs=10))
    dis = [(0.296, -1.062), (0.294, -1.046), (0.284, -1.012), (0.262, -0.976), (0.226, -0.944), (0.180, -0.922), (0.130, -0.910), (0.090, -0.905), (0, -0.904)]
    p.append(mw.spin("kubbe", (0, 0, 0), dis, t_emaye_yesil, 44, ang=70))
    p.append(mw.spin("ic", (0, 0, 0), [(max(0.0, a - 0.005), z - 0.003) for a, z in reversed(dis)] + [dis[0]], t_krem, 44, ang=70))
    p.append(mw.spin("kenar", (0, 0, 0), [(0.290, -1.062), (0.291, -1.074), (0.298, -1.080), (0.304, -1.076), (0.305, -1.066), (0.301, -1.056), (0.295, -1.052)], t_pirinc_antik, 44, ang=70))
    p.append(mw.spin("duy", (0, 0, 0), [(0.026, -0.982), (0.029, -0.976), (0.029, -0.906)], t_pirinc_antik, 14, ang=45))
    ampul(p, 0, 0, -0.965, 0.054, 0.108, warm, 16)
    return "CasinoLamp", sigdir_kutu(p, "CasinoLamp")


@yeni(boy=512)
def bare_bulb():
    # Köhne: burulu kumaş kablo, bantlı ek, tırtıllı çelik duy, telli çıplak ampul.
    p = []
    tavan_gulu(p, t_pirinc_antik, 0.050, -0.062)
    for s_ in (0, 1):
        p.append(mw.rod("kablo", [(0.0046 * math.cos(k * 0.95 + s_ * math.pi), 0.0046 * math.sin(k * 0.95 + s_ * math.pi), -0.058 - 0.890 * k / 48) for k in range(49)], 0.0046, t_kablo_kirmizi, n=5, caps=False))
    p.append(mw.spin("bant", (0, 0, -0.560), [(0.0095, -0.046), (0.0130, -0.042), (0.0120, -0.022), (0.0135, -0.016), (0.0125, 0.006), (0.0140, 0.012), (0.0125, 0.034), (0.0090, 0.040)], t_lastik, 9, ang=30))
    p.append(mw.spin("duy", (0, 0, 0), [(0.0185, -1.044), (0.0245, -1.042), (0.0265, -1.036), (0.0265, -1.030), (0.0285, -1.028), (0.0285, -1.010), (0.0265, -1.008), (0.0250, -1.004), (0.0250, -0.978), (0.0225, -0.968), (0.0150, -0.962), (0.0135, -0.956), (0.0135, -0.944), (0.0090, -0.940), (0, -0.940)], t_celik_eski, 20, ang=40))
    for k in range(20):
        a = 2 * math.pi * k / 20
        p.append(mw.cb("tirtil", (0.0286 * math.cos(a), 0.0286 * math.sin(a), -1.019), (0.0022, 0.0030, 0.0160), t_celik_eski, 0, rot=(0, 0, math.degrees(a))))
    ampul(p, 0, 0, -1.034, 0.0415, 0.1035, bulb_on, 18)
    return "BareBulb", sigdir_kutu(p, "BareBulb")


@yeni(boy=512)
def wall_sconce():
    # Oval pirinç levha, S kol, dikişli bordo kadife abajur, topuz. Duvar y=0.
    p = [mw.rr("levha", (0, 0, 0), [(0.094, 0.250, 0.0465, 0), (0.094, 0.250, 0.0465, 0.010), (0.088, 0.244, 0.0435, 0.015), (0.074, 0.230, 0.0365, 0.0165), (0.070, 0.226, 0.0345, 0.0135), (0.060, 0.216, 0.0295, 0.0135)], t_pirinc_antik, s=7, axis="y", ang=40)]
    p[-1].location.z = 0.0235
    for z in (-0.070, 0.117):
        p.append(mw.spin("vida", (0, -0.0132, z), [(0.0095, 0), (0.0085, 0.0030), (0, 0.0045)], t_pirinc, 12, "y", ang=60))
    p.append(mw.spin("gobek", (0, -0.013, 0.000), [(0.030, 0), (0.030, 0.006), (0.024, 0.012), (0.014, 0.018), (0.010, 0.026)], t_pirinc_antik, 20, "y", ang=45))
    p.append(mw.rod("kol", [(0, -0.030, 0.0), (0, -0.062, 0.002), (0, -0.092, -0.024), (0, -0.124, -0.044), (0, -0.156, -0.034), (0, -0.170, -0.004), (0, -0.170, 0.014)], 0.0085, t_pirinc_antik, n=10, sub=3))
    p.append(mw.spin("duy", (0, -0.170, 0), [(0.009, 0.006), (0.0155, 0.010), (0.0155, 0.018), (0.0225, 0.022), (0.0235, 0.028), (0.0235, 0.042), (0.0200, 0.046), (0, 0.046)], t_pirinc_antik, 18, ang=45))
    d = [(0.080, 0.036), (0.0795, 0.040), (0.0460, 0.132), (0.0450, 0.1345), (0.0420, 0.1355)]
    p.append(mw.spin("abajur", (0, -0.170, 0), d, t_kadife, 28, ang=60))
    p.append(mw.spin("ic", (0, -0.170, 0), [(0.0420, 0.1330), (0.0775, 0.0362), (0.080, 0.036)], t_keten, 28, ang=60))
    p.append(mw.spin("kapak", (0, -0.170, 0), [(0.0425, 0.1335), (0.0300, 0.1360), (0.0140, 0.1370), (0.0060, 0.1390), (0.0060, 0.1410), (0.0098, 0.1440), (0.0098, 0.1470), (0.0055, 0.1500), (0, 0.1505)], t_pirinc_antik, 16, ang=55))
    for rr_, z in ((0.0775, 0.0480), (0.0482, 0.1290)):
        n = 26
        for k in range(n):
            a = 2 * math.pi * k / n
            o = mw.cb("dikis", (0, 0, 0), (0.0085, 0.0010, 0.0018), t_kadife_fitil, 0)
            p.append(dondur(o, math.degrees(a) + 90, x=0, loc=(rr_ * math.cos(a), -0.170 + rr_ * math.sin(a), z)))
    dikis(p, [(-0.020, -0.170 - 0.0772, 0.046), (-0.0125, -0.170 - 0.0466, 0.130)], (0, -1, 0), t_kadife_fitil, 0.0075, 0.0050, 0.0018, 0.0008)
    p.append(mw.spin("ampul", (0, -0.170, 0), [(0.013, 0.044), (0.020, 0.052), (0.0265, 0.068), (0.0265, 0.082), (0.018, 0.100), (0.008, 0.109), (0, 0.110)], warm, 14, ang=80))
    return "WallSconce", sigdir_kutu(p, "WallSconce")


def puskul(p, x, y, z, s=1.0):
    """Pirinç başlıklı saçak püskül; z: üstü."""
    p.append(mw.spin("p_bas", (x, y, z), [(0.0135 * s, -0.046 * s), (0.0165 * s, -0.042 * s), (0.0190 * s, -0.030 * s), (0.0165 * s, -0.018 * s), (0.0090 * s, -0.011 * s), (0.0110 * s, -0.007 * s), (0.0080 * s, -0.001 * s), (0, 0)], t_pirinc_antik, 14, ang=55))
    n = 18
    rings = []
    for rr_, dz in ((0.0150, -0.044), (0.0180, -0.054), (0.0235, -0.100), (0.0250, -0.140), (0.0235, -0.142)):
        rings.append([(x + s * rr_ * (1 + 0.10 * (k % 2)) * math.cos(2 * math.pi * k / n), y + s * rr_ * (1 + 0.10 * (k % 2)) * math.sin(2 * math.pi * k / n), z + s * dz) for k in range(n)])
    p.append(halkalar("p_sacak", rings[::-1], t_sacak, ang=25))


@yeni(boy=2048)
def curtain_door():
    # İki yana bağlanmış kadife perde; vidalı ahşap çerçeve, pirinç boru, halat ve püsküller. Geçit eskisi kadar açık.
    p, H = [], 2.317
    # Çerçeve
    for sx in (-1, 1):
        p.append(mw.rr("dikme", (sx * 0.750, -0.0625, 0), [(0.100, 0.105, 0.012, 0.100), (0.100, 0.105, 0.012, H - 0.110)], t_mese_kizil, s=3, ang=45))
        p.append(mw.rr("ayak", (sx * 0.750, -0.0625, 0), [(0.126, 0.113, 0.014, 0.0), (0.134, 0.115, 0.018, 0.006), (0.134, 0.115, 0.018, 0.150), (0.124, 0.111, 0.014, 0.166), (0.108, 0.108, 0.012, 0.170)], t_mese_kizil, s=3, ang=45))
        vida(p, sx * 0.750, -0.120, 0.080, t_pirinc_antik, 0.017)
        vida(p, sx * 0.755, -0.115, H - 0.056, t_pirinc_antik, 0.015)
    p.append(mw.rr("kiris", (0, -0.0625, H - 0.0585), [(0.105, 0.117, 0.030, -0.815), (0.105, 0.117, 0.030, 0.815)], t_mese_kizil, s=4, ang=45, rot=(0, 90, 0)))
    p.append(mw.cb("ic_cita", (0, -0.0625, H - 0.122), (1.400, 0.060, 0.012), t_mese_kizil, 0.004))
    zr, yr = 2.150, -0.062
    p.append(mw.cyl("boru", (0, yr, zr), 0.0165, 1.400, t_pirinc_antik, rot=(0, 90, 0), verts=14))
    for sx in (-1, 1):
        p.append(mw.spin("boru_uc", (sx * 0.700, yr, zr), [(0.036, 0), (0.036, 0.010), (0.026, 0.018), (0.022, 0.030), (0.034, 0.044), (0.037, 0.058), (0.030, 0.074), (0.0165, 0.082)], t_pirinc_antik, 18, rot=(0, -90 * sx, 0), ang=50))

    # Perde: üstte 0,42 m, bağda toplanır, altta yine açılır
    zb = 1.120
    Z0, Z1 = 0.0487, 2.108

    def kenar(z):
        """İç kenarın direkten uzaklığı."""
        if z >= zb:
            t = (z - zb) / (Z1 - zb)
            return 0.112 + 0.318 * t ** 1.45
        t = (zb - z) / (zb - Z0)
        return 0.112 + 0.130 * (1 - (1 - t) ** 2.2)

    n, k = 60, 26
    kat = 6
    for sx in (-1, 1):
        zs = [Z1, Z1 - 0.012] + [Z1 - 0.012 - (Z1 - 0.012 - Z0) * (i / k) for i in range(1, k + 1)]
        sat = []
        for z in zs:
            w = kenar(z)
            q = []
            for j in range(n + 1):
                u = j / n
                dal = math.sin(2 * math.pi * kat * u + 0.5)
                sikma = max(0.0, 1 - abs(z - zb) / 0.30)
                amp = 0.034 * (1 - 0.35 * sikma) * (0.75 + 0.25 * math.sin(kat * u * 3 + 1))
                kay = 0.012 * math.sin(2 * math.pi * kat * u * 2) * (1 - sikma * 0.7) * (w / 0.42)
                x = 0.698 - w * u + kay * (u > 0) * (u < 1)
                y = -0.060 - 0.010 * sikma + amp * (abs(dal) ** 0.75 * (1 if dal > 0 else -1))
                q.append((sx * x, max(-0.106, min(-0.012, y)), z))
            sat.append(q if sx < 0 else q[::-1])
        o = kabuk("perde", sat[::-1], t_perde, 0.006, ang=75)
        p.append(o)
        # Üst ve alt dikiş: kumaşın ön yüzünde kısa çizgiler
        for z in (Z1 - 0.055, Z0 + 0.075):
            w = kenar(z)
            for j in range(0, n, 2):
                u0, u1 = (j + 0.2) / n, (j + 1.3) / n
                P = []
                for u in (u0, u1):
                    dal = math.sin(2 * math.pi * kat * u + 0.5)
                    amp = 0.034 * (0.75 + 0.25 * math.sin(kat * u * 3 + 1))
                    kay = 0.012 * math.sin(2 * math.pi * kat * u * 2) * (w / 0.42)
                    P.append((sx * (0.698 - w * u + kay), max(-0.106, min(-0.012, -0.060 + amp * (abs(dal) ** 0.75 * (1 if dal > 0 else -1)))) - 0.0062))
                (xa, ya), (xb, yb) = P if sx < 0 else P[::-1]
                p.append(mw.raw("dikis", [(xa, ya, z - 0.0016), (xb, yb, z - 0.0016), (xb, yb, z + 0.0016), (xa, ya, z + 0.0016)], [(0, 1, 2, 3)], t_sacak, 60))
        # Halkalar
        for j in range(kat + 1):
            x = sx * (0.690 - 0.424 * (j + 0.15) / (kat + 0.3))
            p.append(mw.torus("halka", (x, yr, zr - 0.010), 0.029, 0.0068, t_ahsap_kirmizi, rot=(0, 90, 0)))
            p.append(mw.cb("kanca", (x, yr, zr - 0.046), (0.004, 0.012, 0.024), t_pirinc, 0))
        # Bağ: halat rozetten perdeyi sarar, iki püskül
        rx, rz = sx * 0.750, 1.300
        p.append(mw.spin("rozet", (rx, -0.115, rz), [(0.036, 0), (0.036, 0.004), (0.028, 0.0045), (0.012, 0.005)], t_pirinc_antik, 20, "y", ang=45))
        x1 = sx * (0.698 - kenar(zb) - 0.012)
        ana = mw.curve([(rx, -0.118, rz), (sx * 0.706, -0.119, rz - 0.055), (sx * 0.650, -0.119, zb + 0.050), (sx * 0.605, -0.119, zb + 0.020), (x1, -0.108, zb + 0.004), (x1 - sx * 0.010, -0.075, zb)], 4)
        for f in (0, 1):
            pts = []
            for i, c in enumerate(ana):
                a = i * 0.95 + f * math.pi
                pts.append((c.x + 0.0052 * math.cos(a) * 0.6, min(-0.003, max(-0.1195, c.y)) + 0.0 * a, c.z + 0.0062 * math.sin(a)))
            p.append(mw.rod("halat", pts, 0.0072, t_kadife if f else t_sacak, n=6, ang=80))
        for dx, dz in ((0.018, -0.090), (0.056, -0.130)):
            xx = x1 + sx * dx
            p.append(mw.rod("ip", [(xx, -0.112, zb + 0.012), (xx, -0.1125, zb + dz + 0.002)], 0.0052, t_sacak, n=6))
            puskul(p, xx, -0.0945, zb + dz, 0.98)
    for o in p:
        for v in o.data.vertices:
            pass
    return "CurtainDoor", butce(p, 11900)


t_perde = T("T_Perde", rgb(164, 24, 34), "kumas", rgb(140, 14, 24), puruz=0.92, kabart=0.35, kir=0.22, oynak=0.10)


# --- 32: tablolar ---
t_bogaz, t_ordek = resim_mal("bogaz", 0.75), resim_mal("fesli_ordek", 0.6)
t_yaldiz = T("T_Yaldiz", rgb(206, 150, 62), puruz=0.34, metal=0.55, kenar=0.35, kenar_renk=rgb(248, 206, 118), kir=0.55)
t_paspartu = T("T_Paspartu", rgb(240, 230, 208), "kumas", rgb(226, 214, 188), puruz=0.95, kabart=0.15)


def kivrik(p, x, y, z, a0, s, m, yon=1, r=0.0085, tur=1.35, uzun=0.085, egim=0.35):
    """Yaldız kıvrım: x, z noktasından a0 yönüne uzar, ucu içe sarılır. yon: sarılma tarafı."""
    pts, rr_ = [], []
    n1, n2 = 6, 13
    ca, sa = math.cos(math.radians(a0)), math.sin(math.radians(a0))
    ek = lambda u, v: (x + s * (u * ca - v * sa), y, z + s * (u * sa + v * ca))
    for i in range(n1):
        t = i / n1
        pts.append(ek(uzun * t, yon * egim * uzun * math.sin(math.pi * t) * 0.35))
        rr_.append(s * r * (0.55 + 0.75 * t))
    R0 = 0.021
    for i in range(n2):
        t = i / (n2 - 1)
        a = -90 + 360 * tur * t
        q = R0 * (1 - 0.78 * t)
        pts.append(ek(uzun + q * math.cos(math.radians(a)) * 1.0, yon * (R0 + q * math.sin(math.radians(a)))))
        rr_.append(s * r * (1.30 - 0.62 * t))
    p.append(mw.rod("kivrik", pts, rr_, m, n=6, ang=80))
    p.append(mw.sphere("goz", ek(uzun, yon * R0), (s * 0.017, s * 0.015, s * 0.017), m, segs=8))


def yaprak_oyma(p, x, y, z, a, L, w, m, kal=0.010):
    """Oyma damla yaprak: ortası kabarık."""
    n, vs, fs = 8, [], []
    ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
    for i in range(n + 1):
        t = i / n
        g = w * math.sin(math.pi * min(1, t * 0.93 + 0.05)) ** 0.8
        for q, h in ((-1, 0), (-0.55, 0.65), (0, 1), (0.55, 0.65), (1, 0)):
            u, v = L * t, g * q
            vs.append((x + u * ca - v * sa, y - kal * h * math.sin(math.pi * min(1, t * 0.9 + 0.08)) ** 0.6, z + u * sa + v * ca))
    for i in range(n):
        for j in range(4):
            b = i * 5 + j
            fs.append((b, b + 5, b + 6, b + 1))
    p.append(mw.raw("yaprak", vs, fs, m, 70))


@yeni(boy=1024)
def painting():
    # Oymalı yaldız çerçeve, krem paspartu, Boğaz'da gün batımı.
    p, W, H = [], 0.772, 0.572
    fr = mw.mitre([(-W / 2, -H / 2), (W / 2, -H / 2), (W / 2, H / 2), (-W / 2, H / 2)])
    p.append(mw.sweep("cerceve", fr, [(0, 0), (0, 0.016), (-0.006, 0.024), (-0.014, 0.0245), (-0.020, 0.020), (-0.030, 0.028), (-0.042, 0.0315), (-0.054, 0.028), (-0.062, 0.020), (-0.066, 0.0195), (-0.071, 0.024), (-0.077, 0.024), (-0.082, 0.017), (-0.082, 0.0)], t_yaldiz, plane="xz", ang=50))
    y = -0.0145
    p.append(mw.tile("paspartu", (0, y, 0), 0.625, 0.425, t_paspartu))
    w, h = 0.470, 0.340
    p.append(mw.sweep("pah", mw.mitre([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]), [(0.0075, 0), (0.0055, 0.0030), (0.0, 0.0030), (0.0, 0)], t_paspartu, plane="xz", at=0.0143))
    resim_yuz(p, t_bogaz, w, h, y - 0.0006, uv=(0.0, 0.035, 1.0, 0.965))
    yo = -0.030
    for sx in (-1, 1):
        for sz in (-1, 1):
            X, Z = sx * 0.352, sz * 0.252
            k0 = len(p)
            ax = 180 if sx > 0 else 0
            kivrik(p, X, yo, Z + sz * 0.012, ax, 1.0, t_yaldiz, yon=(1 if sx > 0 else -1) * sz, uzun=0.070)
            kivrik(p, X + sx * 0.012, yo, Z, -90 * sz, 1.0, t_yaldiz, yon=(-1 if sx > 0 else 1) * 1 * (1 if sz > 0 else -1), uzun=0.058)
            yaprak_oyma(p, X - sx * 0.018, yo + 0.004, Z - sz * 0.018, math.degrees(math.atan2(sz, sx)), 0.070, 0.017, t_yaldiz, 0.013)
    for sz in (-1, 1):
        z = sz * 0.246
        for sx in (-1, 1):
            kivrik(p, sx * 0.012, yo, z, 0 if sx > 0 else 180, 0.86, t_yaldiz, yon=sx * sz, uzun=0.062)
        for a in (-42, 0, 42):
            yaprak_oyma(p, 0, yo + 0.002, z - sz * 0.006, sz * 90 + a, 0.058 if a == 0 else 0.044, 0.011, t_yaldiz, 0.011)
    for sx in (-1, 1):
        x = sx * 0.346
        for sz in (-1, 1):
            kivrik(p, x, yo, sz * 0.010, 90 * sz, 0.72, t_yaldiz, yon=-sx * sz, uzun=0.052)
        for a in (-42, 0, 42):
            yaprak_oyma(p, x - sx * 0.006, yo + 0.002, 0, (0 if sx > 0 else 180) + a, 0.056 if a == 0 else 0.040, 0.010, t_yaldiz, 0.010)
    return "Painting", sigdir_kutu(p, "Painting")


@yeni(boy=1024)
def painting_duck():
    # Fesli ördek portresi: maun çerçeve, yaldız köşebentler, pirinç kelepçeler ve askı.
    p, W, H = [], 0.86, 0.68
    fr = mw.mitre([(-W / 2, -H / 2), (W / 2, -H / 2), (W / 2, H / 2), (-W / 2, H / 2)])
    p.append(mw.sweep("cerceve", fr, [(0, 0), (0, 0.022), (-0.008, 0.032), (-0.020, 0.036), (-0.040, 0.0365), (-0.056, 0.033), (-0.066, 0.026), (-0.080, 0.0245), (-0.092, 0.020), (-0.098, 0.018), (-0.098, 0.0)], t_maun, plane="xz", ang=45))
    w, h = 0.640, 0.448
    p.append(mw.sweep("ic_cita", mw.mitre([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]), [(0.016, 0.014), (0.016, 0.022), (0.010, 0.026), (0.004, 0.022), (0.002, 0.018), (0.0, 0.018), (-0.002, 0.012)], t_yaldiz, plane="xz", ang=50))
    resim_yuz(p, t_ordek, w, h, -0.0135, uv=(0, 0, 1, 1))
    p.append(mw.tile("arka", (0, -0.006, 0), 0.67, 0.48, t_maun))
    yo = -0.036
    for sx in (-1, 1):
        for sz in (-1, 1):
            X, Z = sx * 0.384, sz * 0.294
            ax = 180 if sx > 0 else 0
            # Köşebent levhası
            q = [(0.046, 0.046), (-0.040, 0.046), (-0.046, 0.030), (-0.030, 0.012), (-0.006, 0.004), (0.004, -0.006), (0.012, -0.030), (0.030, -0.046), (0.046, -0.040)]
            q = [(X + sx * a, Z + sz * b) for a, b in q]
            p.append(mw.slab("levha", q if sx * sz > 0 else q[::-1], 0.010, t_yaldiz, 0.003, "y", (0, -0.030, 0)))
            kivrik(p, X + sx * 0.024, yo - 0.004, Z + sz * 0.026, ax, 1.05, t_yaldiz, yon=(1 if sx > 0 else -1) * sz, uzun=0.090, r=0.0095)
            kivrik(p, X + sx * 0.026, yo - 0.004, Z + sz * 0.024, -90 * sz, 1.05, t_yaldiz, yon=(-1 if sx > 0 else 1) * sz, uzun=0.078, r=0.0095)
            yaprak_oyma(p, X - sx * 0.022, yo, Z - sz * 0.022, math.degrees(math.atan2(sz, sx)), 0.084, 0.020, t_yaldiz, 0.016)
    for x, z, rz in ((-0.405, 0, 90), (0.405, 0, 90), (0, -0.315, 0), (0, 0.315, 0)):
        d = (0.058, 0.044) if rz == 0 else (0.044, 0.072)
        p.append(mw.puck("kelepce", (x, -0.034, z), d[0], d[1], 0.008, 0.004, t_pirinc_antik, 0.0025, 3, "y", steps=1))
        for k in (-1, 1):
            vida(p, x + (k * 0.017 if rz == 0 else 0), -0.0425, z + (k * 0.022 if rz else 0), t_pirinc, 0.0072)
    p.append(mw.puck("aski", (0, -0.016, 0.352), 0.070, 0.030, 0.012, 0.006, t_pirinc_antik, 0.003, 3, "y", steps=1))
    p.append(mw.torus("halka", (0, -0.022, 0.383), 0.017, 0.0058, t_pirinc_antik, rot=(90, 0, 0)))
    return "Painting_Duck", p


# --- 33: kupa, içki, şişe ---
t_lale_kupa = resim_mal("lale_kupa", 0.30)
t_tas_kupa = T("T_TasKupa", rgb(222, 206, 176), "tas", rgb(206, 184, 148), puruz=0.38, olcek=9, kabart=0.05, kenar=0.25, kenar_renk=rgb(176, 134, 88), kir=0.10)
t_tas_dip = T("T_TasDip", rgb(158, 106, 62), "tas", rgb(126, 80, 44), puruz=0.7, olcek=20, kabart=0.15)
t_kobalt = T("T_Kobalt", rgb(38, 66, 160), "tas", rgb(28, 50, 132), puruz=0.28, olcek=12, kabart=0.05)
t_bira = T("T_Bira", rgb(230, 158, 34), puruz=0.10)
t_kopuk = T("T_Kopuk", rgb(252, 244, 224), "tas", rgb(238, 224, 192), puruz=0.92, olcek=30, kabart=0.5)
t_etiket = T("T_Etiket", rgb(240, 224, 186), "kumas", rgb(226, 206, 162), puruz=0.85, kir=0.25, kabart=0.10)
t_mantar_tipa = T("T_MantarTipa", rgb(206, 154, 98), "tas", rgb(142, 90, 48), puruz=0.95, olcek=34, kabart=0.5)
t_sise = T("T_Sise", rgb(16, 66, 26), "duz", puruz=0.07, kenar=0.35, kenar_renk=rgb(60, 140, 62), oynak=0.05)


def donel_resim(p, prof, m, n=32, a0=0.0, u=(0, 1)):
    """Dönel yüzey, resim çevreye bir kez sarılır; prof: (r, z, v)."""
    vs, fs, us = [], [], []
    for r, z, v in prof:
        for k in range(n + 1):
            a = a0 + 2 * math.pi * k / n
            vs.append((r * math.cos(a), r * math.sin(a), z))
    for i in range(len(prof) - 1):
        for k in range(n):
            a = i * (n + 1) + k
            fs.append((a, a + 1, a + n + 2, a + n + 1))
            q = lambda kk, ii: (u[0] + (u[1] - u[0]) * kk / n, prof[ii][2])
            us += [q(k, i), q(k + 1, i), q(k + 1, i + 1), q(k, i + 1)]
    p.append(mw.raw("sargi", vs, fs, m, 80, uv=us))


@yeni(boy=1024)
def bar_glass():
    # Lale desenli taş kupa. Kulp -X, köken taban ortası, iç ölçü ve ağız eskisiyle aynı (içki ayrı model).
    p = [mw.spin("dip", (0, 0, 0), [(0, 0.0022), (0.0335, 0.0022), (0.0350, 0), (0.0390, 0), (0.0418, 0.0035), (0.0426, 0.0080)], t_tas_dip, 32, ang=60),
         mw.spin("alt", (0, 0, 0), [(0.0426, 0.0080), (0.0440, 0.0125), (0.0444, 0.0160)], t_tas_kupa, 32, ang=60)]
    donel_resim(p, [(0.0444, 0.0160, 0.0), (0.0455, 0.050, 0.31), (0.0465, 0.090, 0.67), (0.0473, 0.1265, 1.0)], t_lale_kupa, 32, a0=math.pi)
    p.append(mw.spin("agiz", (0, 0, 0), [(0.0473, 0.1265), (0.0478, 0.1395), (0.0473, 0.1438), (0.0452, 0.1457), (0.0428, 0.1448), (0.0414, 0.1410), (0.0408, 0.130), (0.0388, 0.024), (0.0345, 0.0125), (0, 0.0115)], t_tas_kupa, 32, ang=60))
    pts = [(-0.0430, 0, 0.1165), (-0.0570, 0, 0.1235), (-0.0770, 0, 0.1205), (-0.0880, 0, 0.1010), (-0.0870, 0, 0.0740), (-0.0750, 0, 0.0500), (-0.0580, 0, 0.0375), (-0.0420, 0, 0.0345)]
    p.append(mw.rod("kulp", pts, [0.0125, 0.0102, 0.0092, 0.0090, 0.0090, 0.0092, 0.0100, 0.0125], t_tas_kupa, n=10, sub=3, caps=False, flat=(1.20, 0.98)))
    p.append(mw.rod("kulp_bant", [(-0.0590, 0, 0.1242), (-0.0670, 0, 0.1240), (-0.0745, 0, 0.1215)], [0.0103, 0.0099, 0.0096], t_kobalt, n=10, sub=2, caps=False, flat=(1.20, 0.98)))
    return "Bar_Glass", sigdir_kutu(p, "Bar_Glass")


@yeni(boy=512)
def bar_drink():
    # Kupanın içi: bira ve ağızdan kabaran köpük. y ölçeğiyle azalır, köken kupanın tabanı.
    p = [mw.spin("bira", (0, 0, 0), [(0, 0.012), (0.0340, 0.0125), (0.0386, 0.024), (0.0404, 0.120), (0.0406, 0.1345), (0, 0.1350)], t_bira, 24, ang=50)]
    n, rows = 32, [(0.0407, 0.1280), (0.0408, 0.1360), (0.0396, 0.1415), (0.0350, 0.1462), (0.0270, 0.1490), (0.0180, 0.1502), (0.0085, 0.1506)]
    vs, fs = [], []
    for i, (r, h) in enumerate(rows):
        for j in range(n):
            a = 2 * math.pi * j / n
            x, y = r * math.cos(a), r * math.sin(a)
            q = abs(mw.fbm((x, y, 0.3), 95, 7.0, 2)) ** 0.7
            b = 0.0034 * q - 0.0012 if i > 1 else 0
            rr_ = r + (min(0.0408 - r, 0.5 * b) if i < 3 else 0)
            vs.append((rr_ * math.cos(a), rr_ * math.sin(a), h + (b if i > 1 else 0.4 * b)))
    vs.append((0, 0, 0.1512))
    for i in range(len(rows) - 1):
        for j in range(n):
            fs.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
    fs += [((len(rows) - 1) * n + j, (len(rows) - 1) * n + (j + 1) % n, len(vs) - 1) for j in range(n)]
    p.append(mw.raw("kopuk", vs, fs, t_kopuk, 80))
    rnd = random.Random(5)
    for k in range(9):
        a, r = k * 2.4, 0.032 * ((k + 0.5) / 9) ** 0.5
        q = rnd.uniform(0.009, 0.014)
        p.append(mw.sphere("kabarcik", (r * math.cos(a), r * math.sin(a), 0.1468), (2 * q, 2 * q, 0.0090), t_kopuk, segs=8))
    return "Bar_Drink", sigdir_kutu(p, "Bar_Drink")


@yeni(boy=1024)
def dev_bottle():
    # Yeşil şişe: pirinç halka, mantar tıpa, köşeleri oyuk altın çizgili krem etiket (yazısız).
    p = [mw.spin("cam", (0, 0, 0), [(0, 0.0040), (0.028, 0.0030), (0.032, 0), (0.0350, 0), (0.0378, 0.0025), (0.0384, 0.0065), (0.0376, 0.0100), (0.0382, 0.0130), (0.0384, 0.0180), (0.0384, 0.1300), (0.0376, 0.1420), (0.0350, 0.1530), (0.0300, 0.1625), (0.0235, 0.1700), (0.0180, 0.1770), (0.0155, 0.1850), (0.0147, 0.1960), (0.0144, 0.2140)], t_sise, 32, ang=70),
         mw.spin("halka", (0, 0, 0), [(0.0140, 0.2120), (0.0172, 0.2130), (0.0188, 0.2160), (0.0190, 0.2190), (0.0178, 0.2220), (0.0140, 0.2235)], t_pirinc_antik, 24, ang=70),
         mw.spin("tipa", (0, 0, 0), [(0.0128, 0.2210), (0.0132, 0.2260), (0.0144, 0.2280), (0.0148, 0.2300), (0.0148, 0.2370), (0.0138, 0.2394), (0, 0.2400)], t_mantar_tipa, 18, ang=50)]
    zc, W0, H0 = 0.0790, 0.0700, 0.0560
    for ic, dr, m in ((0.0, 0.0002, t_yaldiz), (0.0014, 0.00035, t_etiket), (0.0040, 0.0005, t_yaldiz), (0.0050, 0.00065, t_etiket)):
        w, h, R, q = W0 / 2 - ic, H0 / 2 - ic, 0.0385 + dr, 0.0085
        xs = sorted(set([-w, w] + [s * (w - q * k / 4) for s in (-1, 1) for k in range(1, 5)] + [(w - q) * (k / 4 - 1) for k in range(1, 8)]))
        vs, fs = [], []
        for x in xs:
            d = w - abs(x)
            hh = h - (math.sqrt(max(0, q * q - d * d)) if d < q else 0)
            a = -math.pi / 2 + x / R
            for s in (-1, 1):
                vs.append((R * math.cos(a), R * math.sin(a), zc + s * hh))
        for i in range(len(xs) - 1):
            fs.append((2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1))
        p.append(mw.raw("etiket", vs, fs, m, 80))
    return "Dev_Bottle", sigdir_kutu(p, "Dev_Bottle")


# --- 34: yiyecek ---
t_tabak = resim_mal("tabak", 0.32)
t_simit = T("T_Simit", rgb(206, 124, 48), "tas", rgb(150, 72, 24), puruz=0.42, olcek=9, kabart=0.25, kenar=0.20, kenar_renk=rgb(222, 150, 74), kir=0.55)
t_susam = T("T_Susam", rgb(244, 216, 160), puruz=0.7)
t_cay = T("T_Cay", rgb(150, 30, 8), puruz=0.05, kenar=0.25, kenar_renk=rgb(214, 74, 22))
t_pecete = T("T_Pecete", rgb(240, 230, 210), "kumas", rgb(222, 208, 182), puruz=0.95, kabart=0.4, kir=0.15)
t_yufka = T("T_Yufka", rgb(240, 186, 100), "tas", rgb(176, 88, 26), puruz=0.40, olcek=30, kabart=0.35, kenar=0.45, kenar_renk=rgb(164, 82, 28), kir=0.35)
t_peynir = T("T_Peynir", rgb(250, 242, 222), "tas", rgb(232, 218, 184), puruz=0.75, olcek=16, kabart=0.4)
t_maydanoz = T("T_Maydanoz", rgb(62, 122, 44), puruz=0.7)
t_yagli = T("T_YagliKagit", rgb(230, 214, 186), "tas", rgb(204, 162, 104), puruz=0.7, olcek=16, kabart=0.15, kir=0.25)


def susam_tanesi(p, loc, n, rz, m):
    """Yüzeye yatık tek tane (4 üçgen)."""
    n = Vector(n).normalized()
    t = n.orthogonal().normalized()
    t = Matrix.Rotation(rz, 3, n) @ t
    b = n.cross(t)
    c = Vector(loc)
    vs = [c + t * 0.0030, c + b * 0.0015, c - t * 0.0030, c - b * 0.0015, c + n * 0.0016]
    p.append(mw.raw("susam", [tuple(v) for v in vs], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], m, 80))


@yeni(boy=1024)
def dev_plate():
    # Oval lale tabağı: susamlı simit, ince belli çay, kırmızı çizgili keten peçete.
    p, cx = [], -0.0042
    A_, B_ = 0.2190, 0.1150
    ov = lambda k, z, m, ad="tabak", uv=False: None
    prof = [(0.62, 0.0), (0.68, 0.0010), (0.86, 0.0068), (0.975, 0.0135), (1.0, 0.0168), (0.992, 0.0186), (0.965, 0.0180)]
    n = 44
    el = lambda k, z: [(cx + A_ * (1 - (1 - k) * (B_ / A_) * 1.15 if k < 1 else 1) * math.cos(2 * math.pi * j / n), B_ * k * math.sin(2 * math.pi * j / n), z) for j in range(n)]
    p.append(halkalar("tabak", [el(k, z) for k, z in prof], t_porselen, ang=70, caps=(True, False)))
    p.append(halkalar("kenar", [el(k, z + 0.0002) for k, z in ((1.0, 0.0168), (0.992, 0.0187), (0.955, 0.0181))], t_cini_kirmizi, ang=70, caps=(False, False)))
    # İç yüz: resim yukarıdan izdüşer
    vs, fs, us = [], [], []
    hal = [(0.965, 0.0180), (0.86, 0.0120), (0.70, 0.0082), (0.40, 0.0072)]
    for k, z in hal:
        vs += el(k, z)
    vs.append((cx, 0, 0.0070))
    uv = lambda v: (0.5 + (v[0] - cx) / (2 * A_), 0.5 + v[1] / (2 * B_))
    for i in range(len(hal) - 1):
        for j in range(n):
            a, b = i * n + j, i * n + (j + 1) % n
            f = (a, b, b + n, a + n)
            fs.append(f)
            us += [uv(vs[q]) for q in f]
    for j in range(n):
        f = ((len(hal) - 1) * n + j, (len(hal) - 1) * n + (j + 1) % n, len(vs) - 1)
        fs.append(f)
        us += [uv(vs[q]) for q in f]
    p.append(mw.raw("ic", vs, fs, t_tabak, 80, uv=us))
    # Simit: iki tel birbirine burulu
    sx, sy, sz, R = -0.108, -0.010, 0.0290, 0.0490
    rnd = random.Random(2)
    N = 56
    for f in (0, math.pi):
        pts = []
        for i in range(N):
            a = 2 * math.pi * i / N
            q = 4 * a + f
            rr_ = R + 0.0088 * math.cos(q)
            pts.append((sx + rr_ * math.cos(a), sy + rr_ * math.sin(a), sz + 0.0070 * math.sin(q)))
        p.append(mw.rod("simit", pts, 0.0128, t_simit, n=9, closed=True, sub=1, ang=80))
        for i in range(78):
            a = rnd.uniform(0, 2 * math.pi)
            q = 4 * a + f
            rr_ = R + 0.0088 * math.cos(q)
            c = Vector((sx + rr_ * math.cos(a), sy + rr_ * math.sin(a), sz + 0.0070 * math.sin(q)))
            e = rnd.uniform(-1.35, 1.35)
            d = Vector((math.cos(a) * math.sin(e), math.sin(a) * math.sin(e), math.cos(e)))
            ic = Vector((sx + R * math.cos(a), sy + R * math.sin(a), sz))
            if (c - ic).dot(d) < -0.002:
                continue
            susam_tanesi(p, c + d * 0.0127, d, rnd.uniform(0, 3), t_susam)
    # Çay tabağı ve bardak
    tx, ty, tz = 0.045, 0.040, 0.0090
    p.append(mw.spin("cay_tabagi", (tx, ty, tz), [(0.022, 0), (0.027, 0.0006), (0.043, 0.0060), (0.0470, 0.0086), (0.0462, 0.0098), (0.042, 0.0078), (0.027, 0.0030), (0, 0.0028)], t_porselen, 30, ang=70))
    p.append(mw.torus("yaldiz", (tx, ty, tz + 0.0094), 0.0466, 0.0008, t_yaldiz))
    for k in range(9):
        a = 2 * math.pi * k / 9
        c, s = math.cos(a), math.sin(a)
        q = [(0.0290, -0.0030, 0.0040), (0.0425, -0.0062, 0.00835), (0.0425, 0.0062, 0.00835), (0.0290, 0.0030, 0.0040)]
        p.append(mw.raw("dilim", [(tx + u * c - v * s, ty + u * s + v * c, tz + z + 0.0004) for u, v, z in q], [(0, 1, 2, 3)], t_cini_kirmizi, 60))
    b0 = tz + 0.0030
    p.append(mw.spin("cay", (tx, ty, b0), [(0, 0.0030), (0.0165, 0.0030), (0.0205, 0.0090), (0.0212, 0.0170), (0.0180, 0.0310), (0.0172, 0.0380), (0.0192, 0.0500), (0.0214, 0.0580), (0, 0.0580)], t_cay, 20, ang=60))
    p.append(mw.spin("bardak", (tx, ty, b0), [(0.0150, 0.0), (0.0190, 0.0010), (0.0222, 0.0080), (0.0230, 0.0170), (0.0196, 0.0310), (0.0188, 0.0380), (0.0208, 0.0500), (0.0240, 0.0660), (0.0252, 0.0715)], glass, 20, ang=70))
    p.append(mw.torus("agiz", (tx, ty, b0 + 0.0715), 0.0250, 0.0010, t_yaldiz))
    # Peçete: iki kat, kenarda çift kırmızı dikiş
    k0 = len(p)
    for i, (w, d, h) in enumerate(((0.082, 0.068, 0.0036), (0.078, 0.064, 0.0036))):
        p.append(mw.puck("pecete", (0.0, 0.001 * i, 0.0032 * i), w, d, h, 0.005, t_pecete, 0.0014, 2, steps=1))
    for e in (0.0055, 0.0085):
        for a, b in (((-0.036, -0.032 + e), (0.036, -0.032 + e)), ((0.0385 - e, -0.030), (0.0385 - e, 0.030))):
            L = math.dist(a, b)
            nn = int(L / 0.0045)
            for i in range(nn):
                t0, t1 = (i + 0.1) / nn, (i + 0.75) / nn
                P, Q = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for t in (t0, t1)]
                ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L
                nx, ny = -uy * 0.0006, ux * 0.0006
                p.append(mw.raw("dikis", [(P[0] - nx, P[1] - ny, 0.00705), (Q[0] - nx, Q[1] - ny, 0.00705), (Q[0] + nx, Q[1] + ny, 0.00705), (P[0] + nx, P[1] + ny, 0.00705)], [(0, 1, 2, 3)], t_cini_kirmizi, 60))
    M_ = Matrix.Translation((0.112, -0.034, 0.0092)) @ Matrix.Rotation(math.radians(14), 4, "Z") @ Matrix.Rotation(math.radians(-3), 4, "Y")
    for o in p[k0:]:
        o.data.transform(M_ @ o.matrix_basis)
        o.matrix_basis = Matrix.Identity(4)
    return "Dev_Plate", sigdir_kutu(butce(p, 3950), "Dev_Plate")


@yeni(boy=512)
def dev_borek():
    # Elde yenen kol böreği: kat kat yufka, ısırık ucunda peynir ve maydanoz. Köken alt ucu; ısırdıkça kısalır.
    p, n, k = [], 26, 34
    vs, fs = [], []
    for i in range(k + 1):
        t = i / k
        z = 0.004 + 0.1445 * t
        uc = min(1.0, 0.55 + 0.45 * math.sin(min(1, t / 0.10) * math.pi / 2))
        for j in range(n):
            a = 2 * math.pi * j / n
            f = (t * 6.2 - j / n + 0.05 * math.sin(3 * a)) % 1.0
            r = 0.0192 + 0.0030 * (1 - f) ** 1.3 + 0.0007 * math.sin(5 * a + 9 * t)
            zz = z
            if i >= k - 1:
                zz -= 0.0042 * max(0, math.sin(a - 0.6)) ** 1.5 + 0.0012 * math.sin(7 * a)
            vs.append((r * uc * math.cos(a), r * uc * 0.97 * math.sin(a), zz))
    for i in range(k):
        for j in range(n):
            fs.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
    fs.append(tuple(range(n - 1, -1, -1)))
    top = k * n
    for h, q, dz in ((1, 0.86, 0.0002), (2, 0.80, -0.0060)):
        b = len(vs)
        for j in range(n):
            v = vs[top + j]
            vs.append((v[0] * q, v[1] * q, v[2] + dz))
        prev = top if h == 1 else b - n
        for j in range(n):
            fs.append((prev + j, prev + (j + 1) % n, b + (j + 1) % n, b + j))
    p.append(mw.raw("yufka", vs, fs, t_yufka, 55))
    # Yufka katları: içeride ikinci ince halka
    p.append(mw.spin("kat", (0, 0, 0), [(0.0150, 0.1380), (0.0150, 0.1450), (0.0138, 0.1455), (0.0134, 0.1380)], t_yufka, 20, ang=50))
    p.append(mw.disc("ic", (0, 0, 0.1408), 0.0165, t_peynir, 16))
    rnd = random.Random(6)
    for i in range(11):
        a, r = i * 2.4, 0.0112 * ((i + 0.3) / 11) ** 0.5
        q = rnd.uniform(0.0034, 0.0050)
        p.append(topak("peynir", (r * math.cos(a), r * math.sin(a), 0.1422), (q * 2, q * 2, q * 1.7), t_peynir, i))
    for i in range(8):
        a, r = i * 2.1 + 0.6, 0.0115 * ((i + 0.6) / 8) ** 0.5
        p.append(mw.cb("maydanoz", (r * math.cos(a), r * math.sin(a), 0.1452), (0.0042, 0.0026, 0.0012), t_maydanoz, 0, rot=(rnd.uniform(-30, 30), rnd.uniform(-30, 30), rnd.uniform(0, 180))))
    return "Dev_Borek", sigdir_kutu(p, "Dev_Borek")


@yeni(boy=512)
def dev_borek_paper():
    # Böreği saran buruşuk yağlı kâğıt: kırıklı yüz, bir yanı yüksek ağız.
    n, sat = 26, [(0.0215, 0.0), (0.0246, 0.010), (0.0252, 0.024), (0.0250, 0.038), (0.0258, 0.052), (0.0256, 0.066), (0.0268, 0.080), (0.0288, 0.093)]
    rnd = random.Random(11)
    dis, ic, fs = [], [], []
    for i, (r, z) in enumerate(sat):
        for j in range(n):
            a = 2 * math.pi * (j + 0.5 * (i % 2)) / n
            q = rnd.uniform(-1, 1) * (0.0004 + 0.0002 * i)
            ust = (0.0095 * math.sin(a + 0.6) + 0.0030 * math.sin(a * 4 + 1)) if i == len(sat) - 1 else (0.0045 * math.sin(a + 0.6) if i == len(sat) - 2 else 0)
            zz = z + ust + (rnd.uniform(-1, 1) * 0.0018 if 0 < i < len(sat) - 1 else 0)
            dis.append(((r + q + 0.0008) * math.cos(a), (r + q + 0.0008) * math.sin(a), zz))
            ic.append(((r + q) * math.cos(a), (r + q) * math.sin(a), zz))
    m = len(dis)
    for i in range(len(sat) - 1):
        for j in range(n):
            a, b = i * n + j, i * n + (j + 1) % n
            c, d = b + n, a + n
            tri = [(a, b, d), (b, c, d)] if i % 2 == 0 else [(a, b, c), (a, c, d)]
            fs += tri + [tuple(m + v for v in t[::-1]) for t in tri]
    t0 = (len(sat) - 1) * n
    for j in range(n):
        a, b = t0 + j, t0 + (j + 1) % n
        fs.append((a, b, m + b, m + a))
    fs.append(tuple(range(n))[::-1])
    return "Dev_BorekPaper", sigdir_kutu([mw.raw("kagit", dis + ic, fs, t_yagli, 14)], "Dev_BorekPaper")
