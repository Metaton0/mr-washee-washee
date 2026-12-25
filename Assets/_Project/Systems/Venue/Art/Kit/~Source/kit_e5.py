# Sokak grubu (#194): dükkan cephesi, sokak mobilyası, yaya telefonu. Araçlar street_build.py'dedir (gövde rengi koddan gelir).
# kit_build.py yükler; ölçüler eski modellerle aynıdır. Dokular pisir.py'de tek atlasa pişer.
SAKLA |= {"Kit_ExtCream", "Kit_ExtWindow"}

t_yesil_boya = T("T_YesilBoya", rgb(72, 124, 76), "ahsap", rgb(56, 102, 62), puruz=0.45, kabart=0.35, kenar=0.40, kenar_renk=rgb(178, 160, 112), kir=0.25)
t_yesil_metal = T("T_YesilMetal", rgb(70, 122, 78), puruz=0.38, kenar=0.35, kenar_renk=rgb(166, 150, 104), kir=0.25)
t_yesil_konteyner = T("T_YesilKonteyner", rgb(84, 134, 72), "tas", rgb(74, 120, 64), puruz=0.48, kenar=0.45, kenar_renk=rgb(158, 122, 78), pas=0.10, kir=0.30, olcek=1.2)
t_dograma = T("T_Dograma", rgb(58, 106, 66), "ahsap", rgb(46, 90, 56), puruz=0.42, kabart=0.2, kenar=0.22, kenar_renk=rgb(134, 164, 116), kir=0.20)
t_bank_pirinc = T("T_BankPirinc", rgb(196, 152, 78), puruz=0.38, metal=0.9, kenar=0.3, kir=0.35)
t_posta = T("T_PostaSari", rgb(238, 178, 34), puruz=0.36, kenar=0.35, kenar_renk=rgb(160, 122, 60), kir=0.25)
t_musluk = T("T_Musluk", rgb(196, 44, 40), puruz=0.34, kenar=0.40, kenar_renk=rgb(176, 120, 92), kir=0.25)
t_dokum = T("T_Dokum", rgb(74, 78, 84), "tas", rgb(62, 66, 72), puruz=0.45, metal=0.35, kenar=0.40, kenar_renk=rgb(140, 138, 132), kir=0.25)
t_kaldirim = T("T_KaldirimTas", rgb(196, 180, 160), "tas", rgb(172, 154, 134), puruz=0.92, kabart=0.4, kenar=0.2, kir=0.35)
t_tente_nane = T("T_TenteNane", rgb(120, 198, 168), "kumas", rgb(104, 182, 152), puruz=0.9, kabart=0.3, kir=0.12)
t_tente_krem = T("T_TenteKrem", rgb(252, 238, 210), "kumas", rgb(242, 224, 190), puruz=0.9, kabart=0.3, kir=0.15)
t_cati = T("T_Cati", rgb(196, 92, 58), "tas", rgb(168, 70, 42), puruz=0.8, olcek=0.8, kabart=0.3, kenar=0.25, kenar_renk=rgb(226, 146, 108), kir=0.35, oynak=0.22)
t_silme = T("T_Silme", rgb(236, 218, 186), "tas", rgb(222, 200, 164), puruz=0.85, kabart=0.2, kir=0.25)
t_sardunya_cicek = T("T_SardunyaCicek", rgb(240, 116, 140), "tas", rgb(214, 70, 104), puruz=0.8, olcek=9, kabart=0.8, kir=0.2, oynak=0.15)
t_kopuk = T("T_Kopuk", rgb(150, 208, 236), puruz=0.10, kir=0.0)
t_saksi_ahsap = T("T_SaksiAhsap", rgb(162, 92, 50), "ahsap", rgb(116, 58, 28), puruz=0.5, kabart=0.3, kenar=0.25, kir=0.2)
t_cay = T("T_Cay", rgb(168, 40, 20), puruz=0.08, kir=0.0)
t_poset = T("T_Poset", rgb(40, 40, 46), puruz=0.25, kir=0.1)


def sardunya_oturt(p, x0, x1, y, z, seed, d=0.10, h=0.20, sik=0.085):
    """Saksıya sıralanan sardunya: yassı yapraklar, üstünde top top çiçek."""
    rnd = random.Random(seed)
    n = max(2, int((x1 - x0) / sik))
    vs, fs = [], []
    for k in range(n * 3):
        c = Vector((x0 + (x1 - x0) * (k + rnd.random()) / (n * 3), y + rnd.uniform(-d, d * 0.7), z + rnd.uniform(0.0, h * 0.55)))
        nr = Vector((rnd.uniform(-0.6, 0.6), rnd.uniform(-1.2, 0.0), 1)).normalized()
        u = nr.cross(Vector((0, 1, 0.2))).normalized()
        v = nr.cross(u)
        r = rnd.uniform(0.034, 0.050)
        b = len(vs)
        vs.append(tuple(c - nr * 0.010))
        vs += [tuple(c + (u * math.cos(a) + v * math.sin(a)) * r * (1 if i % 2 else 0.86)) for i, a in enumerate(2 * math.pi * i / 7 for i in range(7))]
        for i in range(7):
            f = (b, b + 1 + i, b + 1 + (i + 1) % 7)
            fs.append(f)
    nv = len(vs)
    vs += [(x, y, z - 0.004) for x, y, z in vs]
    fs += [tuple(nv + i for i in f[::-1]) for f in fs]
    p.append(mw.raw("yaprak", vs, fs, t_yaprak_koyu, 80))
    for k in range(n):
        c = (x0 + (x1 - x0) * (k + 0.5) / n + rnd.uniform(-0.02, 0.02), y + rnd.uniform(-d * 0.9, d * 0.3), z + h * rnd.uniform(0.62, 1.0))
        p.append(topak("cicek", c, (0.085, 0.080, 0.066), t_sardunya_cicek, seed * 31 + k, 9, 6, 0.16))


def ciceklik(p, x, y, z, w, seed):
    """Duvara bakan ahşap çiçeklik; z üst kenarı, y duvar yüzü."""
    p.append(mw.cb("kasa", (x, y - 0.115, z - 0.085), (w, 0.20, 0.17), t_saksi_ahsap, 0.010))
    p.append(mw.cb("agiz", (x, y - 0.115, z), (w + 0.030, 0.23, 0.030), t_saksi_ahsap, 0.006))
    for s_ in (-1, 1):
        p.append(mw.cb("destek", (x + s_ * w * 0.34, y - 0.085, z - 0.190), (0.050, 0.15, 0.050), t_saksi_ahsap, 0.008))
        for q in (-0.045, -0.125):
            vida(p, x + s_ * (w / 2 - 0.045), y - 0.2155, z + q, t_pirinc, 0.010)
    sardunya_oturt(p, x - w / 2 + 0.03, x + w / 2 - 0.03, y - 0.115, z + 0.010, seed)


def cubuk(ad, x0, x1, kesit, m, ang=35):
    """Kesiti (öne çıkma, z) olan düz silme."""
    n = len(kesit)
    vs = [(x, -d, z) for x in (x0, x1) for d, z in kesit]
    fs = [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)] + [tuple(range(n))[::-1], tuple(range(n, 2 * n))]
    return mw.raw(ad, vs, fs, m, ang, fix=True)


def arkaya(o, x):
    """Parçayı x'teki düşey eksende yarım tur çevirir (kapının iç yüzü)."""
    bpy.context.view_layer.update()
    if o.modifiers:
        mw.apply_mods(o)
    o.data.transform(Matrix.Translation((x, 0, 0)) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Translation((-x, 0, 0)) @ o.matrix_world)
    o.matrix_world = Matrix.Identity(4)


# --- 45: dükkan cephesi ---
@yeni(boy=2048)
def ext_facade():
    # Dükkanın üst katı: 12,4 m, köken zeminde, cephe y=0, 3,12 m'den başlar. Nane tente adın yazdığı tabelanın üstünde, simgeli pano ortada, kiremit saçak tepede.
    p = [B("up", (0, 2.02, 5.45), (12.4, 3.96, 4.62), ext_walls["Cream"], bevel=0.03, segs=1)]
    p.append(cubuk("silme", -6.30, 6.30, [(0.02, 3.12), (0.15, 3.12), (0.15, 3.20), (0.11, 3.24), (0.11, 3.36), (0.17, 3.40), (0.17, 3.46), (0.02, 3.48)], t_silme))
    # Pencereler: yeşil doğrama, kepenk, çiçeklik
    for k, x in enumerate((-4.8, -2.4, 2.4, 4.8)):
        z0, z1, w = 5.22, 6.80, 1.18
        for s_ in (-1, 1):
            p.append(mw.cb("dikme", (x + s_ * (w / 2 + 0.03), -0.04, (z0 + z1) / 2), (0.09, 0.14, z1 - z0 + 0.10), t_dograma, 0.012))
        for z in (z0 - 0.01, z1 + 0.01):
            p.append(mw.cb("yatay", (x, -0.04, z), (w + 0.15, 0.14, 0.09), t_dograma, 0.012))
        p.append(B("cam", (x, -0.012, (z0 + z1) / 2), (w, 0.03, z1 - z0), ext_lit if k in (1, 2) else ext_win, bevel=0.002, segs=1))
        p.append(mw.cb("kayit", (x, -0.045, (z0 + z1) / 2), (0.05, 0.06, z1 - z0), t_dograma, 0.008))
        p.append(mw.cb("kayit", (x, -0.045, z1 - 0.42), (w, 0.06, 0.05), t_dograma, 0.008))
        p.append(mw.cb("lento", (x, -0.05, z1 + 0.11), (w + 0.34, 0.16, 0.12), t_silme, 0.016))
        for s_ in (-1, 1):
            kx = x + s_ * 0.865
            p.append(mw.cb("kepenk", (kx, -0.030, (z0 + z1) / 2), (0.42, 0.050, z1 - z0 + 0.04), t_dograma, 0.010))
            for zz, hh in ((z0 + 0.42, 0.58), (z1 - 0.42, 0.58)):
                p.append(mw.cb("ayna", (kx, -0.058, zz), (0.29, 0.020, hh), t_dograma, 0.008))
            for zz in (z0 + 0.10, z1 - 0.10):
                vida(p, kx + s_ * -0.17, -0.057, zz, t_pirinc, 0.014)
        ciceklik(p, x, -0.02, z0 - 0.06, 1.24, 5 + k)
    # Kiremit saçak: üç sıra oluklu kiremit
    zt, yt, zb, yb = 8.130, 0.300, 7.560, -0.215
    L = math.hypot(zt - zb, yt - yb)
    ey = Vector((0, (yb - yt) / L, (zb - zt) / L))
    nr = Vector((0, ey.z, -ey.y))
    nr = nr if nr.z > 0 else -nr
    sut, sir = 52, 3
    vs, fs = [], []
    for r in range(sir):
        a, b = L * r / sir - (0.04 if r else 0), L * (r + 1) / sir
        for k in range(sut):
            x = -6.32 + 12.64 * (k + 0.5) / sut
            j = random.Random(r * 97 + k)
            kalk = j.uniform(0.0, 0.012)
            i0 = len(vs)
            for t, g in ((a, 0.0), (b, 0.030 + kalk), (b, 0.006 + kalk)):
                for q in range(6):
                    an = math.pi * q / 5
                    rr_ = 0.118 if g != 0.006 + kalk else 0.092
                    c = Vector((x - rr_ * math.cos(an), yt, zt)) + ey * t + nr * (g + 0.080 * math.sin(an) * (rr_ / 0.118))
                    vs.append(tuple(c))
            for s_ in range(2):
                for q in range(5):
                    fs.append((i0 + s_ * 6 + q, i0 + s_ * 6 + q + 1, i0 + s_ * 6 + q + 7, i0 + s_ * 6 + q + 6))
    o = mw.raw("kiremit", vs, fs, t_cati, 60)
    p.append(o)
    c0, c1 = Vector((0, yt, zt)), Vector((0, yb, zb))
    p.append(mw.raw("alt", [(-6.35, yt, zt), (6.35, yt, zt), (6.35, yb, zb), (-6.35, yb, zb), (-6.35, yt, zb - 0.02), (6.35, yt, zb - 0.02), (6.35, yb, zb - 0.02), (-6.35, yb, zb - 0.02)], [(0, 3, 2, 1), (4, 5, 6, 7), (3, 7, 6, 2), (0, 4, 7, 3), (1, 2, 6, 5)], t_cati, 30))
    p.append(mw.cyl("mahya", (0, yt + 0.02, zt - 0.03), 0.080, 12.70, t_cati, rot=(0, 90, 0), verts=12, bevel=0.01))
    p.append(mw.rod("oluk", [(-6.30, -0.200, 7.515), (6.30, -0.200, 7.515)], 0.050, t_yesil_metal, n=10))
    for s_ in (-1, 1):
        p.append(mw.rod("iniş", [(s_ * 6.10, -0.200, 7.50), (s_ * 6.10, -0.075, 7.34), (s_ * 6.10, -0.065, 7.20), (s_ * 6.10, -0.065, 3.60)], 0.045, t_yesil_metal, n=10))
        for z in (4.4, 5.7, 7.0):
            p.append(mw.cyl("kelepce", (s_ * 6.10, -0.065, z), 0.054, 0.05, t_pirinc, verts=12, bevel=0.006))
    p.append(mw.cb("sacak_alti", (0, -0.06, 7.42), (12.44, 0.14, 0.13), t_dograma, 0.015))
    # Tente: nane-krem çubuklu, dilimli etek
    n, ya, za, yb2, zb2 = 28, 0.0, 4.02, -1.02, 3.58
    x0, w = -5.88, 11.76 / 28
    vs, fs, fm = [], [], []
    for k in range(n):
        xa = x0 + k * w
        i0 = len(vs)
        for j in range(7):
            u = j / 6
            x = xa + w * u
            vs += [(x, ya, za), (x, (ya + yb2) / 2, (za + zb2) / 2 - 0.030), (x, yb2, zb2), (x, yb2 - 0.004, zb2 - 0.11 - 0.095 * math.sin(math.pi * u) ** 0.6)]
        for j in range(6):
            for q in range(3):
                f = (i0 + 4 * j + q, i0 + 4 * j + q + 1, i0 + 4 * j + q + 5, i0 + 4 * j + q + 4)
                fs.append(f)
                fm.append(k % 2)
    # Alt yüz 1,5 cm geride: üst üste duran yüzler pişerken kararmasın
    nv = len(vs)
    vs += [(x, y + 0.015, z - 0.015) for x, y, z in vs]
    fs += [tuple(nv + i for i in f[::-1]) for f in fs]
    p.append(mw.raw("tente", vs, fs, [t_tente_krem, t_tente_nane], 50, fm=fm + fm))
    p.append(mw.rod("on_boru", [(-5.88, yb2 + 0.02, zb2 - 0.012), (5.88, yb2 + 0.02, zb2 - 0.012)], 0.020, t_pirinc, n=8))
    for x in (-5.86, 5.86):
        p.append(mw.rod("kol", [(x, -0.02, 3.62), (x, -0.50, 3.60), (x, yb2 + 0.02, zb2 - 0.02)], 0.018, t_pirinc, n=8, sub=2))
        p.append(mw.puck("taban", (x, 0.0, 3.62), 0.10, 0.22, 0.03, 0.02, t_pirinc, 0.006, 3, "y", steps=1))
    # Simgeli pano: gömlek, köpük, makine (yazısız)
    def kemer(w, z0, zy, zt_, n=22):
        q = [(-w, z0), (w, z0), (w, zy)]
        return q + [(w * 0.90 * math.cos(math.pi * i / n), zy + 0.10 + (zt_ - zy - 0.10) * math.sin(math.pi * i / n)) for i in range(n + 1)] + [(-w, zy)]
    p.append(mw.slab("pano", kemer(1.62, 4.62, 5.45, 6.62), 0.10, t_tente_krem, 0.03, "y", (0, 0.0, 0)))
    p.append(mw.slab("pano_ic", kemer(1.50, 4.74, 5.42, 6.50), 0.03, t_nane, 0.008, "y", (0, -0.095, 0)))
    for x, z in ((-1.40, 4.84), (1.40, 4.84), (-1.36, 5.46), (1.36, 5.46)):
        p.append(mw.spin("vida", (x, -0.124, z), [(0.050, 0), (0.044, 0.018), (0, 0.030)], t_pirinc, 14, "y", ang=60))
    g = [(-0.27, 0.0), (0.27, 0.0), (0.27, 0.50), (0.42, 0.40), (0.54, 0.60), (0.30, 0.82), (0.12, 0.86), (0.0, 0.76), (-0.12, 0.86), (-0.30, 0.82), (-0.54, 0.60), (-0.42, 0.40), (-0.27, 0.50)]
    p.append(mw.slab("gomlek", [(a - 0.74, b + 4.98) for a, b in g], 0.06, t_silme, 0.022, "y", (0, -0.120, 0)))
    for s_ in (-1, 1):
        y_ = [(s_ * a - 0.74, b + 4.98) for a, b in ((0.0, 0.74), (0.13, 0.62), (0.22, 0.80), (0.12, 0.885))]
        p.append(mw.slab("yaka", y_ if s_ > 0 else y_[::-1], 0.03, t_silme, 0.010, "y", (0, -0.170, 0)))
    for z in (5.10, 5.25, 5.40, 5.55):
        p.append(mw.spin("dugme", (-0.74, -0.178, z), [(0.022, 0), (0.018, 0.010), (0, 0.012)], t_kum, 10, "y"))
    p.append(mw.puck("cep", (-0.58, -0.176, 5.48), 0.14, 0.15, 0.012, 0.02, t_silme, 0.004, 2, "y", steps=1))
    for x, z, r in ((-0.02, 5.16, 0.120), (0.13, 5.42, 0.085), (-0.03, 5.64, 0.100), (0.12, 5.78, 0.050), (0.15, 5.05, 0.048)):
        p.append(mw.sphere("kopuk", (x, -0.130, z), (2 * r, 0.12, 2 * r), t_kopuk, segs=16))
        p.append(mw.sphere("parlti", (x - r * 0.35, -0.185, z + r * 0.38), (r * 0.42, 0.03, r * 0.30), t_beyaz, segs=8))
    p.append(mw.puck("makine", (0.74, -0.120, 5.40), 0.84, 0.94, 0.09, 0.06, t_krem, 0.018, 4, "y", steps=1))
    p.append(mw.puck("panel", (0.74, -0.205, 5.785), 0.78, 0.13, 0.018, 0.03, t_sac_mavi, 0.005, 3, "y", steps=1))
    for x in (0.46, 0.60, 0.88, 1.02):
        p.append(mw.spin("dugme", (x, -0.222, 5.785), [(0.032, 0), (0.028, 0.022), (0, 0.025)], t_krom, 12, "y", ang=50))
    p.append(mw.spin("kapak", (0.74, -0.205, 5.330), [(0.290, 0), (0.290, 0.022), (0.265, 0.046), (0.225, 0.046), (0.205, 0.022), (0.205, 0.006), (0, 0.006)], t_krom, 32, "y", ang=45))
    p.append(mw.spin("cam", (0.74, -0.210, 5.330), [(0.205, 0), (0.170, 0.024), (0.090, 0.040), (0, 0.044)], t_ekran, 28, "y", ang=80))
    # Kuğu boyunlu tabela lambası
    p.append(mw.spin("rozet", (0, -0.095, 6.60), [(0.075, 0), (0.070, 0.02), (0.030, 0.035), (0, 0.036)], t_pirinc_antik, 18, "y", ang=50))
    p.append(mw.rod("boyun", [(0, -0.10, 6.60), (0, -0.22, 6.86), (0, -0.50, 6.92), (0, -0.66, 6.74)], 0.024, t_pirinc_antik, n=10, sub=4))
    p.append(mw.spin("sapka", (0, -0.66, 6.42), [(0.220, 0.0), (0.225, 0.012), (0.190, 0.075), (0.120, 0.150), (0.065, 0.190), (0.050, 0.290), (0.030, 0.330), (0, 0.332)], t_pirinc_antik, 24, ang=55))
    p.append(mw.spin("ic", (0, -0.66, 6.425), [(0, 0.10), (0.11, 0.09), (0.215, 0.0)][::-1], t_krem, 24, ang=80))
    p.append(mw.sphere("ampul", (0, -0.66, 6.455), (0.11, 0.11, 0.12), warm, segs=14))
    ten = [o for o in p if o.name.startswith("tente")]
    return "Ext_ShopFacade", ten + butce([o for o in p if o not in ten], 11000)


@yeni(boy=1024)
def ext_door():
    # Köken: kapı boşluğunun yerdeki ortası, duvarın dış yüzü y=0. Boşluk 1,4 x 2,3; aynalı ahşap kanat 100 derece dışa açık durur.
    p = []
    for x in (-0.67, 0.67):
        p.append(mw.cb("dikme", (x, 0.1, 1.15), (0.09, 0.28, 2.3), t_dograma, 0.012))
    p.append(mw.cb("lento", (0, 0.1, 2.27), (1.43, 0.28, 0.09), t_dograma, 0.012))
    p.append(mw.cb("esik", (0, 0.1, 0.008), (1.3, 0.28, 0.016), t_pirinc, 0.004))
    k = [mw.cb("kanat", (0.60, 0, 1.13), (1.20, 0.045, 2.20), t_dograma, 0.010)]
    def ayna(x, z, w, h):
        for s_ in (-1, 1):
            cer = mw.sweep("cita", mw.mitre([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]), [(0.0, 0.0), (0.0, 0.010), (-0.012, 0.014), (-0.030, 0.004), (-0.030, 0.0)], t_dograma, plane="xz", loc=(x, -0.022, z), ang=40)
            gob = mw.puck("gobek", (x, -0.022, z), w - 0.13, h - 0.13, 0.012, 0.012, t_dograma, 0.008, 2, "y", steps=1)
            for o in (cer, gob):
                if s_ > 0:
                    arkaya(o, x)
                k.append(o)
    ayna(0.60, 1.97, 0.94, 0.32)
    for x in (0.335, 0.865):
        ayna(x, 1.34, 0.41, 0.76)
        ayna(x, 0.52, 0.41, 0.66)
    for s_ in (-1, 1):
        q = [mw.puck("rozet", (1.085, -0.022, 1.06), 0.055, 0.21, 0.010, 0.020, t_pirinc, 0.003, 4, "y", steps=1),
             mw.rod("kol", [(1.085, -0.030, 1.10), (1.085, -0.075, 1.10), (1.06, -0.082, 1.10), (0.955, -0.080, 1.085)], 0.0115, t_pirinc, n=8, sub=2),
             mw.spin("anahtar", (1.085, -0.032, 1.01), [(0.012, 0), (0.010, 0.003), (0, 0.003)], t_siyah, 10, "y")]
        for o in q:
            if s_ > 0:
                arkaya(o, 1.085)
            k.append(o)
    for z in (0.30, 1.13, 1.96):
        k.append(mw.cyl("mentese", (-0.005, -0.012, z), 0.014, 0.12, t_pirinc, verts=10, bevel=0.003))
    M_ = Matrix.Translation((-0.64, -0.05, 0)) @ Matrix.Rotation(math.radians(-100), 4, "Z")
    bpy.context.view_layer.update()
    for o in k:
        if o.modifiers:
            mw.apply_mods(o)
        o.data.transform(M_ @ o.matrix_world)
        o.matrix_world = Matrix.Identity(4)
    return "Ext_Door", sigdir_kutu(p + k, "Ext_Door")


@yeni(boy=1024)
def ext_window():
    # Vitrin doğraması: köken boşluğun yerdeki ortası, dış yüz y=0; boşluk 2 x 1,5, alt kenar 0,5. Altında duvara asılı sardunya saksısı.
    p = []
    for x in (-0.97, 0.97):
        p.append(mw.cb("dikme", (x, 0.1, 1.25), (0.08, 0.26, 1.5), t_dograma, 0.012))
    for z in (0.53, 1.97):
        p.append(mw.cb("yatay", (0, 0.1, z), (2.0, 0.26, 0.08), t_dograma, 0.012))
    p.append(mw.cb("denizlik", (0, -0.04, 0.47), (2.16, 0.2, 0.05), t_dograma, 0.012))
    p.append(mw.cb("kayit", (0, 0.03, 1.66), (1.9, 0.045, 0.05), t_dograma, 0.008))
    for x in (-0.32, 0.32):
        p.append(mw.cb("ust_kayit", (x, 0.03, 1.80), (0.040, 0.040, 0.27), t_dograma, 0.008))
    ciceklik(p, 0, -0.06, 0.435, 1.50, 3)
    return "Ext_WindowFrame", p


# --- 48: sokak mobilyası ---
def somun(p, x, y, z, r=0.017, m=None):
    p.append(mw.spin("somun", (x, y, z), [(r, 0), (r * 0.92, r * 0.35), (r * 0.5, r * 0.62), (0, r * 0.66)], m or t_bank_pirinc, 12, "y", ang=70))


@yeni(boy=1024)
def bench():
    # Yeşil boyalı kalın tahta bank, pirinç ayaklıklı. Köken yerde ortada, ön yüz -Y.
    p = []
    for s_ in (-1, 1):
        x = s_ * 0.640
        for y in (-0.205, 0.175):
            p.append(mw.rr("ayak", (x, y, 0.0), [(0.100, 0.090, 0.014, 0), (0.108, 0.098, 0.016, 0.004), (0.108, 0.098, 0.016, 0.055), (0.100, 0.090, 0.014, 0.060)], t_bank_pirinc, s=2, ang=45))
            somun(p, x, y - 0.049, 0.030, 0.011)
            p.append(mw.cb("ayak", (x, y, 0.215), (0.085, 0.075, 0.33), t_yesil_boya, 0.012))
        p.append(mw.cb("kiris", (x, -0.015, 0.390), (0.085, 0.50, 0.060), t_yesil_boya, 0.012))
        p.append(mw.cb("dikme", (x, 0.232, 0.625), (0.075, 0.050, 0.50), t_yesil_boya, 0.012, rot=(-8, 0, 0)))
    for k in range(4):
        p.append(mw.cb("tahta", (0, -0.212 + k * 0.121, 0.445 + 0.004 * (k == 0)), (1.66, 0.112, 0.046), t_yesil_boya, 0.013))
    for k, z in enumerate((0.625, 0.800)):
        y = 0.180 + k * 0.026
        p.append(mw.cb("sirt", (0, y, z), (1.66, 0.044, 0.150), t_yesil_boya, 0.014, rot=(-8, 0, 0)))
        for s_ in (-1, 1):
            somun(p, s_ * 0.640, y - 0.021, z, 0.024)
    return "Str_Bench", sigdir_kutu(butce(p, 1150), "Str_Bench")


@yeni(boy=1024)
def trash_can():
    # Ahşap çıtalı çöp kovası, kubbe kapaklı. Köken yerde.
    p = [mw.spin("taban", (0, 0, 0.05), [(0.205, 0), (0.225, 0.010), (0.225, 0.060), (0.205, 0.070), (0, 0.070)], t_yesil_metal, 28, ang=45)]
    p.append(mw.spin("ic", (0, 0, 0.11), [(0.180, 0), (0.185, 0.66), (0.172, 0.66), (0.165, 0.30), (0, 0.30)], t_celik_eski, 24, ang=45))
    n = 20
    for k in range(n):
        a = 2 * math.pi * k / n
        o = mw.cb("cita", (0, 0, 0), (0.060, 0.022, 0.54), t_bal if k % 3 else t_mese_koyu, 0.005)
        o.data.transform(Matrix.Rotation(a, 4, "Z") @ Matrix.Translation((0, -0.200, 0.41)))
        p.append(o)
    for z, h in ((0.135, 0.045), (0.660, 0.060)):
        p.append(mw.spin("kusak", (0, 0, z), [(0.205, 0), (0.224, 0.004), (0.224, h - 0.004), (0.205, h)], t_yesil_metal, 28, ang=45))
    for k in range(4):
        a = math.radians(45 + 90 * k)
        x, y = 0.232 * math.cos(a), 0.232 * math.sin(a)
        p.append(mw.rr("dikme", (x, y, 0.05), [(0.048, 0.048, 0.010, 0), (0.048, 0.048, 0.010, 0.90)], t_yesil_metal, s=2, ang=45))
        p.append(mw.spin("ayak", (x, y, 0), [(0.040, 0), (0.043, 0.010), (0.040, 0.045), (0.028, 0.060), (0, 0.060)], t_bank_pirinc, 14, ang=50))
        p.append(mw.sphere("percin", (x * 1.09, y * 1.09, 0.69), (0.022, 0.022, 0.022), t_bank_pirinc, segs=8))
    p.append(mw.spin("kapak", (0, 0, 0.93), [(0.250, 0), (0.272, 0.006), (0.275, 0.028), (0.262, 0.036), (0.235, 0.070), (0.160, 0.115), (0.070, 0.138), (0.040, 0.142), (0, 0.143)], t_yesil_metal, 32, ang=40))
    p.append(mw.spin("topuz", (0, 0, 1.070), [(0.034, 0), (0.030, 0.012), (0.016, 0.018), (0.016, 0.026), (0.030, 0.040), (0.036, 0.058), (0.030, 0.078), (0, 0.090)], t_bank_pirinc, 16, ang=70))
    return "Str_TrashCan", sigdir_kutu(butce(p, 1400), "Str_TrashCan")


@yeni(boy=1024)
def post_box():
    # Sarı posta kutusu: yuvarlak sırt, kapaklı ağız, kilitli kapak (yazısız). Köken yerde, ön yüz -Y.
    n = 14
    def on(w, z0, zy, h):
        return [(-w, z0), (w, z0), (w, zy)] + [(w * math.cos(math.pi * i / n), zy + h * math.sin(math.pi * i / n)) for i in range(1, n)] + [(-w, zy)]
    p = [mw.rr("tas", (0, 0, 0), [(0.440, 0.440, 0.03, 0), (0.450, 0.450, 0.035, 0.010), (0.450, 0.450, 0.035, 0.060), (0.430, 0.430, 0.03, 0.075)], t_kaldirim, s=3, ang=45)]
    p.append(mw.rr("flans", (0, 0, 0.075), [(0.330, 0.310, 0.03, 0), (0.330, 0.310, 0.03, 0.022), (0.210, 0.180, 0.02, 0.040), (0.190, 0.160, 0.02, 0.060), (0.190, 0.160, 0.02, 0.36)], t_posta, s=3, ang=45))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mw.sphere("civata", (sx * 0.135, sy * 0.125, 0.100), (0.030, 0.030, 0.022), t_bank_pirinc, segs=8))
    p.append(mw.rr("alt", (0, 0, 0.395), [(0.300, 0.270, 0.04, 0), (0.400, 0.345, 0.05, 0.030), (0.410, 0.355, 0.05, 0.050)], t_posta, s=3, ang=45))
    p.append(mw.slab("govde", on(0.208, 0.430, 1.130, 0.095), 0.360, t_posta, 0.016, "y", (0, 0.180, 0)))
    p.append(mw.slab("catı", [(-0.222, 1.120)] + [(0.0, 1.120)] + [(0.222, 1.120)] + [(0.222 * math.cos(math.pi * i / n), 1.140 + 0.128 * math.sin(math.pi * i / n)) for i in range(0, n + 1)], 0.400, t_posta, 0.012, "y", (0, 0.200, 0)))
    p.append(mw.puck("agiz", (0, -0.176, 1.010), 0.300, 0.075, 0.006, 0.010, t_siyah, 0.002, 2, "y", steps=1))
    o = mw.cb("siperlik", (0, -0.202, 1.058), (0.330, 0.012, 0.085), t_posta, 0.004, rot=(-38, 0, 0))
    p.append(o)
    p.append(mw.rod("mil", [(-0.170, -0.182, 1.092), (0.170, -0.182, 1.092)], 0.008, t_posta, n=8))
    p.append(mw.puck("kapak", (0, -0.178, 0.690), 0.300, 0.400, 0.014, 0.020, t_posta, 0.005, 3, "y", steps=1))
    p.append(mw.spin("kilit", (-0.095, -0.191, 0.690), [(0.034, 0), (0.034, 0.006), (0.026, 0.010), (0, 0.010)], t_celik, 18, "y", ang=45))
    p.append(mw.cb("delik", (-0.095, -0.2015, 0.685), (0.007, 0.002, 0.026), t_siyah, 0))
    for z in (0.570, 0.810):
        p.append(mw.cyl("mentese", (0.158, -0.188, z), 0.011, 0.070, t_posta, verts=10, bevel=0.003))
    for x in (-0.180, 0.180):
        for z in (0.475, 1.115):
            somun(p, x, -0.178, z, 0.011)
    return "Str_PostBox", sigdir_kutu(p, "Str_PostBox")


@yeni(boy=1024)
def hydrant():
    # Kırmızı yangın musluğu: çan başlık, üç ağız, pirinç uçlar, zincir. Köken yerde, ön yüz -Y.
    p = [mw.spin("govde", (0, 0, 0), [(0.150, 0), (0.156, 0.008), (0.156, 0.042), (0.146, 0.052), (0.112, 0.056), (0.104, 0.070), (0.098, 0.100), (0.096, 0.440), (0.104, 0.452), (0.134, 0.458), (0.138, 0.468), (0.138, 0.496), (0.130, 0.506), (0.106, 0.512), (0.102, 0.550), (0.088, 0.596), (0.060, 0.632), (0.042, 0.644), (0.042, 0.664), (0.034, 0.670), (0, 0.670)], t_musluk, 28, ang=40)]
    p.append(mw.spin("somun", (0, 0, 0.668), [(0.028, 0), (0.030, 0.006), (0.030, 0.048), (0.022, 0.060), (0, 0.062)], t_bank_pirinc, 6, ang=30))
    for k in range(8):
        a = math.radians(22.5 + 45 * k)
        p.append(mw.sphere("civata", (0.130 * math.cos(a), 0.130 * math.sin(a), 0.056), (0.026, 0.026, 0.022), t_bank_pirinc, segs=8))
        p.append(mw.sphere("civata", (0.121 * math.cos(a), 0.121 * math.sin(a), 0.506), (0.020, 0.020, 0.014), t_bank_pirinc, segs=6))
    agiz = [(0.050, 0.075), (0.050, 0.118), (0.068, 0.122), (0.070, 0.132), (0.070, 0.166), (0.062, 0.176), (0.030, 0.180), (0, 0.180)]
    for s_ in (-1, 1):
        p.append(yana(mw.spin("agiz", (0, 0, 0), agiz, t_musluk, 20, "y", ang=40), s_, 0, 0, 0.360))
        p.append(yana(mw.spin("uc", (0, 0, 0), [(0.018, 0.176), (0.018, 0.200), (0.012, 0.207), (0, 0.207)], t_bank_pirinc, 6, "y", ang=30), s_, 0, 0, 0.360))
    p.append(mw.spin("on", (0, 0, 0.320), [(0.066, 0.075), (0.066, 0.115), (0.084, 0.119), (0.087, 0.130), (0.087, 0.160), (0.076, 0.172), (0.036, 0.178), (0, 0.178)], t_musluk, 24, "y", ang=40))
    p.append(mw.spin("uc", (0, 0, 0.320), [(0.020, 0.175), (0.020, 0.200), (0.014, 0.207), (0, 0.207)], t_bank_pirinc, 6, "y", ang=30))
    for s_ in (-1, 1):
        q = [Vector((s_ * 0.150, -0.050, 0.315)), Vector((s_ * 0.140, -0.095, 0.240)), Vector((s_ * 0.100, -0.125, 0.210)), Vector((s_ * 0.055, -0.140, 0.245))]
        for a, b in zip(q, q[1:]):
            zincir(p, a, b, t_bank_pirinc, 0.0036, 0.030, 0.018)
    return "Str_Hydrant", sigdir_kutu(butce(p, 1950), "Str_Hydrant")


@yeni(boy=512)
def bollard():
    # Dökme demir baba: top başlı, pirinç bilezikli. Köken yerde.
    p = [mw.spin("govde", (0, 0, 0), [(0.092, 0), (0.100, 0.008), (0.100, 0.040), (0.090, 0.050), (0.078, 0.056), (0.074, 0.085), (0.066, 0.110), (0.062, 0.300), (0.056, 0.560), (0.054, 0.640), (0.062, 0.652), (0.062, 0.672), (0.044, 0.684), (0.036, 0.700), (0.040, 0.712), (0.062, 0.728), (0.078, 0.758), (0.083, 0.792), (0.078, 0.826), (0.060, 0.856), (0.034, 0.871), (0, 0.875)], t_dokum, 24, ang=45)]
    for z, r in ((0.300, 0.066), (0.590, 0.060)):
        p.append(mw.spin("bilezik", (0, 0, z), [(r - 0.006, 0), (r + 0.006, 0.006), (r + 0.008, 0.016), (r + 0.006, 0.028), (r - 0.006, 0.034)], t_bank_pirinc, 20, ang=60))
    for k in range(6):
        a = math.radians(60 * k)
        p.append(mw.sphere("civata", (0.086 * math.cos(a), 0.086 * math.sin(a), 0.050), (0.020, 0.020, 0.018), t_bank_pirinc, segs=6))
    return "Str_Bollard", sigdir_kutu(butce(p, 800), "Str_Bollard")


@yeni(boy=1024)
def cafe_table():
    # Çay masası: ahşap tabla, dantel örtü, yeşil tornalı ayak; ekoseli iki tabure; iki çay, şekerlik. Köken yerde ortada.
    p = [mw.spin("tabla", (0, 0, 0.700), [(0.300, 0), (0.320, 0.004), (0.3266, 0.014), (0.3266, 0.028), (0.318, 0.036), (0, 0.036)], t_bal, 40, ang=45)]
    p.append(mw.spin("ayak", (0, 0, 0.150), [(0.040, 0), (0.050, 0.020), (0.036, 0.050), (0.030, 0.090), (0.040, 0.150), (0.044, 0.190), (0.030, 0.250), (0.024, 0.320), (0.024, 0.400), (0.036, 0.430), (0.030, 0.450), (0.052, 0.490), (0.120, 0.540), (0.125, 0.552)], t_yesil_metal, 18, ang=60))
    for k in range(3):
        a = math.radians(-90 + 120 * k)
        c, s_ = math.cos(a), math.sin(a)
        p.append(mw.rod("kol", [(0.030 * c, 0.030 * s_, 0.215), (0.105 * c, 0.105 * s_, 0.190), (0.175 * c, 0.175 * s_, 0.080), (0.240 * c, 0.240 * s_, 0.020)], [0.026, 0.024, 0.020, 0.022], t_yesil_metal, n=10, sub=3))
    n = 48
    dan = [(0, 0, 0.7385)] + [(r * (1 + (0.05 * abs(math.sin(8 * 2 * math.pi * k / n)) if r > 0.2 else 0)) * math.cos(2 * math.pi * k / n), r * (1 + (0.05 * abs(math.sin(8 * 2 * math.pi * k / n)) if r > 0.2 else 0)) * math.sin(2 * math.pi * k / n), 0.7385) for r in (0.12, 0.245) for k in range(n)]
    p.append(mw.raw("dantel", dan, [(0, 1 + k, 1 + (k + 1) % n) for k in range(n)] + [(1 + k, 1 + n + k, 1 + n + (k + 1) % n, 1 + (k + 1) % n) for k in range(n)], t_dantel, 80))
    for x, y in ((-0.125, -0.030), (0.130, -0.030)):
        p.append(mw.spin("tabak", (x, y, 0.739), [(0.030, 0), (0.056, 0.006), (0.058, 0.009), (0.036, 0.006), (0, 0.006)], t_porselen, 20, ang=60))
        p.append(mw.spin("cay", (x, y, 0.745), [(0.019, 0), (0.025, 0.008), (0.026, 0.020), (0.018, 0.036), (0.020, 0.050), (0.0255, 0.062), (0, 0.062)], t_cay, 16, ang=70))
        p.append(mw.spin("agiz", (x, y, 0.806), [(0.0262, 0), (0.0280, 0.010), (0.0262, 0.010), (0.0246, 0.001)], t_porselen, 16, ang=60))
        p.append(mw.rod("kasik", [(x - 0.012, y, 0.760), (x + 0.018, y + 0.006, 0.816)], 0.0022, t_celik, n=5))
    p.append(mw.spin("sekerlik", (0, 0.070, 0.739), [(0.026, 0), (0.040, 0.014), (0.042, 0.030), (0.034, 0.042), (0.036, 0.046), (0.024, 0.056), (0.006, 0.062), (0.008, 0.070), (0, 0.075)], t_celik, 20, ang=55))
    for s_ in (-1, 1):
        x = s_ * 0.620
        p.append(mw.spin("tabure", (x, 0, 0.372), [(0.140, 0), (0.158, 0.008), (0.160, 0.034), (0.150, 0.042), (0, 0.042)], t_bal, 28, ang=45))
        p.append(mw.spin("minder", (x, 0, 0.405), [(0.146, 0), (0.166, 0.012), (0.170, 0.028), (0.160, 0.046), (0.120, 0.058), (0, 0.062)], t_potikare, 28, ang=80))
        for k in range(4):
            a = math.pi / 4 + k * math.pi / 2
            c, q = math.cos(a), math.sin(a)
            p.append(mw.rod("bacak", [(x + 0.105 * c, 0.105 * q, 0.375), (x + 0.135 * c, 0.135 * q, 0.200), (x + 0.156 * c, 0.156 * q, 0.030), (x + 0.158 * c, 0.158 * q, 0.0)], [0.016, 0.020, 0.018, 0.022], t_bal, n=8, sub=2))
            d = a + math.pi / 2
            p.append(mw.rod("kayit", [(x + 0.137 * c, 0.137 * q, 0.180), (x + 0.137 * math.cos(d), 0.137 * math.sin(d), 0.180)], 0.010, t_bal, n=6))
    return "Str_CafeTable", sigdir_kutu(butce(p, 2400), "Str_CafeTable")


@yeni(boy=1024)
def dumpster():
    # Tekerlekli yeşil konteyner: oluklu sac, kubbeli kapak, tutamaklar; yanında poşetler, karton ve kediye kap. Köken yerde, ön yüz -Y.
    p = [mw.rr("tekne", (0, 0.02, 0.170), [(1.180, 0.700, 0.05, 0), (1.230, 0.740, 0.06, 0.030), (1.400, 0.860, 0.06, 0.800), (1.400, 0.860, 0.06, 0.815)], t_yesil_konteyner, s=3, ang=40)]
    p.append(mw.rr("dudak", (0, 0.02, 0.955), [(1.420, 0.880, 0.06, 0), (1.480, 0.930, 0.07, 0.010), (1.480, 0.930, 0.07, 0.055), (1.440, 0.890, 0.06, 0.065)], t_yesil_konteyner, s=3, ang=40))
    p.append(mw.rr("kapak", (0, 0.02, 1.015), [(1.470, 0.920, 0.07, 0), (1.480, 0.930, 0.07, 0.030), (1.420, 0.860, 0.09, 0.095), (1.200, 0.620, 0.12, 0.165), (0.900, 0.340, 0.12, 0.190)], t_yesil_konteyner, s=4, ang=50))
    for x in (-0.52, -0.26, 0.0, 0.26, 0.52):
        a = Vector((x * 0.91, -0.362, 0.250))
        b = Vector((x, -0.420, 0.900))
        p.append(mw.rod("oluk", [a + Vector((0, -0.002, 0)), b + Vector((0, -0.004, 0))], 0.040, t_yesil_konteyner, n=8, flat=(1.0, 0.5)))
        p.append(mw.rod("kabarti", [(x * 0.92, -0.385, 1.085), (x * 0.80, -0.235, 1.172)], 0.034, t_yesil_konteyner, n=8, flat=(1.0, 0.5)))
    for s_ in (-1, 1):
        for y in (-0.18, 0.18):
            p.append(mw.rod("oluk", [(s_ * 0.632, y * 0.9 + 0.02, 0.260), (s_ * 0.700, y + 0.02, 0.900)], 0.036, t_yesil_konteyner, n=8, flat=(0.5, 1.0)))
        p.append(mw.rod("tutamak", [(s_ * 0.690, -0.13, 0.870), (s_ * 0.755, -0.12, 0.860), (s_ * 0.765, 0.02, 0.855), (s_ * 0.755, 0.16, 0.860), (s_ * 0.690, 0.17, 0.870)], 0.016, t_yesil_konteyner, n=8, sub=2))
        p.append(mw.cyl("mentese", (s_ * 0.45, 0.470, 1.050), 0.024, 0.14, t_yesil_konteyner, rot=(0, 90, 0), verts=12, bevel=0.004))
        for y in (-0.26, 0.28):
            x = s_ * 0.500
            p.append(mw.cb("catal", (x, y, 0.180), (0.10, 0.10, 0.014), t_celik_eski, 0.003))
            for q in (-0.034, 0.034):
                p.append(mw.cb("catal", (x + q, y + 0.006, 0.125), (0.008, 0.060, 0.115), t_celik_eski, 0.002))
            p.append(yana(mw.spin("teker", (0, 0, 0), [(0.050, -0.022), (0.080, -0.022), (0.090, -0.012), (0.090, 0.012), (0.080, 0.022), (0.050, 0.022), (0.046, 0.014), (0, 0.014)], t_lastik, 20, "y", ang=45), 1, x, y + 0.006, 0.090))
            p.append(yana(mw.spin("gobek", (0, 0, 0), [(0.046, -0.024), (0.046, 0.024), (0.018, 0.030), (0, 0.030)], t_celik, 14, "y", ang=45), 1, x, y + 0.006, 0.090))
    for k, (x, y, s_) in enumerate(((1.06, -0.10, 0.54), (1.24, 0.24, 0.46), (-1.02, 0.08, 0.50))):
        p.append(topak("poset", (x, y, s_ * 0.40), (s_, s_ * 0.90, s_ * 0.82), t_poset, 11 + k, 16, 10, 0.10))
        p.append(mw.spin("dugum", (x, y, s_ * 0.76), [(0.060, 0), (0.026, 0.030), (0.030, 0.045), (0.070, 0.100), (0.050, 0.090), (0, 0.060)], t_poset, 9, ang=70))
    p.append(mw.cb("koli", (-1.25, -0.25, 0.16), (0.50, 0.40, 0.32), t_karton, 0.008, rot=(0, 0, 12)))
    p.append(mw.cb("bant", (-1.25, -0.25, 0.1615), (0.060, 0.404, 0.322), t_karton_bant, 0.004, rot=(0, 0, 12)))
    p.append(mw.spin("mama", (0.35, -0.75, 0), [(0.080, 0), (0.110, 0.006), (0.092, 0.048), (0.084, 0.050), (0.076, 0.020), (0, 0.018)], t_mercan, 20, ang=50))
    return "Str_Dumpster", sigdir_kutu(butce(p, 2400), "Str_Dumpster")


# --- 44: yayanın telefonu ---
t_tel_krem = T("T_TelKrem", rgb(244, 230, 200), puruz=0.32, kenar=0.12, kir=0.08)
t_tel_mavi = T("T_TelMavi", rgb(78, 118, 168), puruz=0.34, kenar=0.12, kir=0.08)


@yeni(boy=256)
def phone():
    # Tuşlu eski telefon: köken merkez, ekranı +Y'ye bakar.
    p = [mw.puck("govde", (0, 0.004, -0.004), 0.066, 0.130, 0.009, 0.014, t_tel_mavi, 0.0025, 4, "y", steps=1),
         mw.puck("yuz", (0, -0.0045, -0.004), 0.058, 0.121, 0.0018, 0.012, t_tel_krem, 0.0006, 4, "y", steps=1),
         mw.puck("ekran_cerceve", (0, -0.0060, 0.030), 0.048, 0.040, 0.0012, 0.004, t_siyah, 0.0004, 2, "y", steps=1),
         mw.cb("ekran", (0, -0.0073, 0.030), (0.040, 0.0008, 0.031), ext_lit, 0),
         mw.rod("anten", [(0.024, 0.0, 0.058), (0.024, 0.0, 0.0725)], 0.0042, t_tel_mavi, n=8)]
    p.append(mw.puck("tus", (0, -0.0060, -0.002), 0.020, 0.009, 0.0016, 0.004, t_tel_mavi, 0.0004, 3, "y", steps=1))
    for x, m in ((-0.018, t_yesil_et), (0.018, t_kirmizi_et)):
        p.append(mw.puck("tus", (x, -0.0060, -0.002), 0.011, 0.008, 0.0016, 0.003, m, 0.0004, 2, "y", steps=1))
    for r in range(4):
        for c in range(3):
            p.append(mw.puck("tus", (-0.017 + 0.017 * c, -0.0060, -0.0155 - 0.0125 * r), 0.0125, 0.0082, 0.0014, 0.003, t_tel_mavi, 0.0004, 2, "y", steps=1))
    return "Str_Phone", sigdir_kutu(cevir(p), "Str_Phone")
