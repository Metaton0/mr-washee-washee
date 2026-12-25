"""Karakterlerin fotoğraftan ölçülmüş yüzleri (#194). Her fonksiyon Head parçalarının listesini kurar.

Photo: referans resimdeki pikseli (derinliği verilerek) baş koordinatına çevirir; saç ve kaş noktaları doğrudan resimden okunur.
"""
from portrait import *

def flat_(c, vary=0.):
    c = np.array(c, float); return lambda x, f, z: clamp(np.tile(c, (len(x), 1)) * (1 + vary * wob(x, f, z, 3., 2))[:, None], 0, 1)
def hx(s): return tuple(int(s[i:i + 2], 16) / 255 for i in (0, 2, 4))

class Photo:
    def __init__(self, cx, cy, s, yaw, roll, zp=.1): self.cx, self.cy, self.s, self.zp = cx, cy, s, zp; a, b = math.radians(yaw), math.radians(roll); self.cy_, self.sy, self.cr, self.sr = math.cos(a), math.sin(a), math.cos(b), math.sin(b)
    def __call__(self, px, py, f):
        X, Z = (px - self.cx) * self.s, (self.cy - py) * self.s; X, Z = X * self.cr + Z * self.sr, -X * self.sr + Z * self.cr; return V((X - f * self.sy) / self.cy_, f, Z + self.zp)
    def px(self, p): x, f, z = p; X, Z = x * self.cy_ + f * self.sy, z - self.zp; return self.cx + (X * self.cr - Z * self.sr) / self.s, self.cy - (X * self.sr + Z * self.cr) / self.s
    def axes(self):
        """Kameranın sağ, ileri (bakan), yukarı eksenleri baş koordinatında."""
        r0, f0, u0 = V(self.cy_, self.sy, 0), V(-self.sy, self.cy_, 0), V(0, 0, 1); return r0 * self.cr - u0 * self.sr, f0, u0 * self.cr + r0 * self.sr

class Kit:
    """Parça listesi."""
    def __init__(self): self.parts = []
    def add(self, name, hi, paint, weave='none', gloss=.3, rule='headall', tris=400, uv=1., lo=None, tone=None, relief=None): self.parts.append(dict(relief=relief, name=name, hi=hi, paint=paint, weave=weave, gloss=gloss, rule=rule, tris=tris, uv=uv, lo=lo, tone=tone))
    def lock(self, name, lk, col, gloss=.36, rule='headall', uv=1.15):
        hi, lo, tone = lk.objects(name); self.add(name, hi, col if callable(col) else flat_(col), 'none', gloss, rule, 0, uv, lo, tone)

def head_base(K, P, E, skin, lips, look=(0, 0), **ink):
    C, P, R, lp = face(P, E); o = to_object('baş', C); K.add('baş', o, skin_paint(P, E, lp, skin, lips, **ink), 'skin', .34, 'head', 7000, 2.7); K.P, K.R, K.skin, K.eyes = P, R, Skin(o), E
    for e, side in zip(E, 'LR'):
        F, pt = eyeball(e, P, look); K.add('göz' + side, to_object('göz', F), pt, 'none', .85, 'Eye.' + side, 300, 3.4); K.add('kapak' + side, to_object('kapak', lid(e)), lambda x, f, z: np.tile(np.array(skin) * (.95, .82, .78), (len(x), 1)), 'none', .3, 'Lid.' + side, 220, 1.)

def liner(K, e, col, t=.0011, wing=.006, rise=.35, t0=.35, name='lash'):
    """Üst kapağın kenarı boyunca kalın kalem çizgisi, dışta sivri kuyruk."""
    us = np.linspace(e.a + .0004, e.b - .0002, 11); pts = [e.on(u, float(e.top(u)) + t * .35, .0002) for u in us]; k = len(pts); d = pts[-1] - pts[-2]; d /= np.linalg.norm(d); out = V(e.s * .80, -.35, rise); out /= np.linalg.norm(out)
    if wing: pts += [pts[-1] + out * wing * .5 + V(0, .0006, 0), pts[-1] + out * wing + V(0, -.0002, wing * .10)]
    w = [t * (t0 + (1 - t0) * sstep(0, .75, i / (k - 1))) for i in range(k)] + ([t * .85, t * .25] if wing else []); K.lock(name, Lock(pts, w, [q * .75 for q in w], [p - e.c for p in pts], seed=3, pitch=.0010, amp=.00008, camp=0, tip=.4, root=.5, lo=(6, 14), q=2), col, .30, 'headall', 1.4)

def brow(K, pts, w, h, col, seed=1, lift=.0004, pitch=.0011, amp=.00030, f=.3):
    """pts: (x, z); yüzün üstüne oturur."""
    q = [K.skin.at(x, z, lift, f) for x, z in pts]; K.lock('brows', Lock([a for a, _ in q], w, h, [n for _, n in q], seed=seed, pitch=pitch, amp=amp, camp=.00025, clump=4, tip=.25, root=.75, lo=(8, 9), wander=.3), col, .25, 'head', 1.5)

def spiral(c, r0, r1, a0, a1, ax, ay, n=7, drift=(0, 0, 0)):
    """c çevresinde ax, ay düzleminde a0'dan a1'e (derece) kapanan yay."""
    t = np.linspace(0, 1, n); a = np.radians(a0 + (a1 - a0) * t); r = r0 + (r1 - r0) * t; return [c + ax * (r[i] * math.cos(a[i])) + ay * (r[i] * math.sin(a[i])) + V(*drift) * t[i] for i in range(n)]

def bundle(K, col, O, I, n, w, h, nrm=None, seed=0, jit=.0012, name='hair', k0=0., k1=1., lo=(8, 18), shade=0., flat=None, **kw):
    """O ve I kılavuz eğrilerinin arasını n tutamla doldurur; aynı düğüm sayısı. h: derinlik."""
    R = random.Random(seed); O, I = np.array(O, float), np.array(I, float); m = len(O)
    for i in range(n):
        k = k0 + (k1 - k0) * (i + .5) / n; pts = O + (I - O) * k; d = np.array([[R.gauss(0, 1) for _ in range(3)] for _ in range(m)]); d = (d + np.roll(d, 1, 0) + np.roll(d, -1, 0)) / 3; pts = pts + d * jit; q = nrm if nrm is not None else [p - V(0, -.01, .09) for p in pts]; c = np.array(col) * (1 + shade * (k - .5) + R.gauss(0, .05)); K.lock(name, Lock(pts, w, h, q, seed=seed * 50 + i, lo=lo, **kw), c)

def hug(K, az, z, out=0., drop=0.):
    """Kafatasının üstünde nokta ve dışa yön; az 0 ön, 90 karakterin solu, 180 ense."""
    R, a = K.R, math.radians(az); s, c = math.sin(a), math.cos(a); p = float(R.pf(z) if c > 0 else R.pb(z)); k = (abs(s) ** p + abs(c) ** p) ** (-1 / p); cf = float(R.cf(z)); r = float(R.fr(z)) - cf if c > 0 else cf - float(R.bk(z)); n = V(s, c, 0); return V(float(R.w(z)) * s * k, cf + r * c * k, z - drop) + n * out, n

def path(K, spec, **kw):
    """spec: (az, z, dışa pay) dizisi -> (noktalar, normaller)."""
    q = [hug(K, *s) for s in spec]; return [a for a, _ in q], [b for _, b in q]

def plate(pts, f0, t, r=.0015, k=.0014, mirror=False):
    """(x, z) çokgeninden önde duran levha (gözlük, maske); f0(x, z): orta yüzey."""
    P = poly(pts); lo, hi = P.lo - r, P.hi + r
    if mirror: lo = np.array((-hi[0], lo[1]))
    x = np.linspace(lo[0], hi[0], 9); q = [float(f0(np.array(a), np.array(b))) for a in x for b in (lo[1], hi[1])]; return Shape(lambda x, f, z: smax(P(np.abs(x) if mirror else x, z) - r, np.abs(f - f0(x, z)) - t, k), (lo[0], min(q) - t, lo[1]), (hi[0], max(q) + t, hi[1]))

def tweed(base, dark, light, s=.0062):
    """Balıksırtı yün."""
    b, d, l = (np.array(c, float) for c in (base, dark, light))
    def p(x, f, z):
        u, v = np.arctan2(x, f + .01) * .09 + .3 * x, z + .7 * f; a = np.abs((u / (s * 2)) % 1 - .5) * 2; q = np.sin((v / s + a) * 2 * math.pi * 1.6); n = wob(x, f, z, 14., 4); return clamp(b * (1 + .10 * n)[:, None] + (l - b) * (.55 * sstep(.35, .8, q + .3 * n))[:, None] + (d - b) * (.50 * sstep(-.35, -.8, q + .3 * n))[:, None], 0, 1)
    return p
def wdots(base, dot, s, r):
    """Elle boyanmış, boyu değişen benekler; başın çevresini sarar."""
    import wardrobe as w
    def p(x, f, z): b = np.array(base) * (1 + .07 * wob(x, f, z, 2., 1))[:, None]; u = np.where(np.abs(x) + np.maximum(z - .13, 0) * 0 < 9, np.arctan2(x, f + .004) * .100, 0); v = np.where(z > .13, .13 + .108 * np.arctan2(z - .13, np.hypot(x, f + .004)), z); du, dv, q = w.cells(u, v, s, 5); return clamp(w.mixc(b, dot, .96 * sstep(1.10, .90, np.hypot(du / (r * (.75 + .25 * q)), dv / (r * (1.15 + .3 * q))))), 0, 1)
    return p

def scalp(K, col, line, thick=.005, v=.0016, relief=None, tris=900, gloss=.25, vary=.12, name='hair', top=None):
    """Saç tabanı: kafatasının üstünde ince kabuk; line(açı) -> en alt z. Açı 0 ön, 180 ense."""
    P_, T = K.R.polygons(); C = Clay(v, (-.10, -.12, -.03), (.10, .10, .262)); D = C.solid(P_, T) - thick; x, f, z = np.meshgrid(*C.ax, indexing='ij', sparse=True); az = np.degrees(np.arctan2(np.abs(x), f + .02)); C.D = smax(D, (line(az) - z).astype(np.float32), .005); C.D = C.D if top is None else smax(C.D, (z - top(az)).astype(np.float32), .008); K.add(name, to_object('taban', C), lambda x, f, z: np.tile(np.array(col), (len(x), 1)) * (1 + vary * np.sin(np.arctan2(x, f + .02) * 90 + 2 * wob(x, f, z, 1.)))[:, None], 'none', gloss, 'headall', tris, .8 if relief is None else 1.2, relief=relief)

def neighbour(look=(0, 0)):
    K = Kit(); ph = Photo(201., 201., .00076, 11., 3.8); K.photo = ph
    rows = [(-.0065, .003, .062, .046, .054, 2.0, 2), (-.0045, .0095, .069, .040, .053, 2.1, 2), (.0005, .0175, .0725, .030, .050, 2.2, 2), (.0085, .0262, .0735, .016, .043, 2.3, 2), (.0235, .0362, .0725, -.008, .030, 2.4, 2), (.041, .0438, .0750, -.034, .016, 2.5, 2), (.060, .0510, .0755, -.062, .006, 2.7, 2.1), (.080, .0575, .0745, -.082, .004, 3.0, 2.1), (.100, .0615, .0715, -.092, .004, 3.2, 2.2), (.125, .0620, .0690, -.096, .002, 3.3, 2.2), (.150, .0600, .0700, -.096, .000, 3.0, 2.2), (.175, .0585, .0680, -.092, -.002, 2.7, 2.2), (.200, .0540, .0590, -.080, -.004, 2.4, 2.2), (.220, .0430, .0430, -.060, -.006, 2.2, 2.1), (.234, .0250, .0220, -.036, -.008, 2, 2), (.240, .0060, .0000, -.014, -.008, 2, 2)]
    nose = [(.0660, .0060, .092, .052, .070, 2, 2, .0022), (.0690, .0080, .102, .050, .070, 2, 2, .0022), (.0745, .0084, .1065, .050, .068, 1.9, 2, .0022), (.082, .0072, .1045, .050, .066, 1.8, 2, .0020), (.098, .0062, .0955, .048, .064, 1.7, 2, .0014), (.115, .0058, .0865, .046, .060, 1.7, 2, .0006), (.130, .0066, .0775, .044, .056, 1.8, 2, .0), (.146, .0090, .0695, .040, .052, 2, 2, .0), (.156, .0100, .0600, .036, .046, 2, 2, .0)]
    E = (Eye(1, .0344, .0365, .1318, .0268, a=-.0212, b=.0205, tilt=17, up=.0078, lo=.0108, crease=.0145), Eye(-1, .0344, .0365, .1272, .0268, a=-.0212, b=.0205, tilt=15, up=.0055, lo=.0115, crease=.0130))
    P = dict(rows=rows, nose=nose, tip=(.0022, .1000, .0735, .0078), wings=(.0078, .0915, .0708, .0042, .0076, .0042), nostril=(.0052, .0950, .0660, .0026, .0050, .0026), socket=.0110, socket_r=(.0265, .0215), mouth=(0, .0405), mouth_w=.0146, lip=(.0078, .0080), bumps=[((.047, .060, .094), (.020, .040, .016), .0030), ((.043, .062, .062), (.016, .040, .020), -.0040), ((0, .07, .004), (.012, .03, .010), .0015)],
        creases=[([(.0165, .066), (.0195, .056), (.0205, .048)], .0022, .0007), ([(-.0165, .066), (-.0195, .056), (-.0205, .048)], .0022, .0007)], ear=dict(x=.0560, f=-.008, z=.0900, h=.0225, w=.0140, out=40, tilt=-6, lobe=.0066), neck=.0255, iris=.262, sclera=(.90, .865, .81), iris_col=hx('4a2c1c'))
    head_base(K, P, E, hx('ca9572'), hx('86322c'), look, blush=.55, lash=.0, nose_red=.45, lid_tint=.30, freckles=16, mole=(ph(204, 268, .076)[0], ph(204, 268, .076)[2]))
    for e in E: liner(K, e, hx('2a1a16'), .00135, .0085, .30)
    br = hx('3e2620'); brow(K, [tuple(ph(x, y, .068)[[0, 2]]) for x, y in ((228, 134), (236, 118), (248, 105), (262, 99), (271, 103), (276, 111))], [.0024, .0036, .0037, .0030, .0020, .0010], [.0014, .0022, .0022, .0018, .0014, .0008], br, 1); brow(K, [tuple(ph(x, y, .068)[[0, 2]]) for x, y in ((196, 139), (188, 130), (176, 123), (161, 118), (148, 120), (138, 127))], [.0024, .0036, .0037, .0032, .0022, .0010], [.0014, .0022, .0022, .0018, .0014, .0008], br, 2)
    co = np.array(hx('7a4226')); cam = ph.axes()[1]; H = lambda *q: [ph(182 + (a - 182) * .962, 190 + (b - 190) * .97, f) for a, b, f in q]
    scalp(K, co * .72, pchip([0, 25, 45, 60, 75, 90, 110, 180], [.192, .189, .176, .152, .115, .085, .055, .020]))
    # alnın üstünden sola savrulup yanda yukarı kıvrılan ana dalga
    O = H((246, 50, .040), (226, 24, .030), (185, 10, .012), (140, 22, .005), (104, 52, .005), (84, 86, .012), (77, 112, .025), (72, 130, .032), (60, 133, .036), (54, 122, .036), (60, 114, .030), (68, 121, .020), (64, 128, .008)); I = H((244, 70, .064), (224, 52, .074), (195, 42, .080), (168, 52, .082), (154, 78, .078), (146, 105, .072), (137, 135, .064), (112, 166, .054), (66, 184, .042), (20, 168, .032), (9, 140, .026), (28, 112, .020), (56, 110, .006))
    bundle(K, co, O, I, 8, [.0045, .0063, .0070, .0070, .0067, .0055], [.006, .010, .011, .013, .015, .008], cam, 1, lo=(8, 24), tip=.35)
    bundle(K, co * .85, O - cam * .030, I - cam * .030, 4, [.009, .013, .013, .013, .012, .008], [.010, .016, .018, .020, .018, .012], cam, 2, lo=(6, 14), tip=.35)
    K.lock('hair', Lock(H((84, 118, .020), (80, 134, .022), (64, 138, .022), (52, 126, .020), (60, 114, .018), (70, 122, .016)), [.005, .007, .007, .006], [.012, .016, .014, .010], cam, seed=91, lo=(6, 9), tip=.6), co * .62)
    K.lock('hair', Lock(H((78, 268, .004), (78, 292, .006), (62, 304, .006), (48, 294, .004), (56, 282, .002), (66, 290, .0)), [.005, .008, .008, .006], [.012, .016, .014, .010], cam, seed=92, lo=(6, 9), tip=.6), co * .60)
    # öbür yan: ayrımdan omuza inip içe kıvrılan
    O = H((248, 50, .040), (272, 54, .030), (300, 84, .018), (324, 124, .005), (340, 162, -.005), (349, 200, -.010), (342, 238, -.010), (326, 262, -.006), (337, 290, -.002), (336, 322, .004), (308, 347, .010), (276, 350, .014), (256, 332, .016), (260, 310, .016)); I = H((248, 72, .062), (268, 84, .058), (283, 108, .050), (291, 140, .035), (298, 178, .010), (306, 212, -.005), (308, 240, -.008), (306, 260, -.004), (312, 282, .002), (308, 302, .008), (292, 312, .012), (276, 306, .014), (276, 292, .014), (288, 290, .014))
    bundle(K, co, O, I, 7, [.0045, .0063, .0063, .0063, .0063, .0055], [.006, .010, .012, .014, .014, .008], cam, 3, lo=(7, 22), tip=.35)
    bundle(K, co * .85, O - cam * .030, I - cam * .030, 3, [.009, .014, .014, .014, .013, .009], [.010, .016, .018, .020, .018, .012], cam, 4, lo=(6, 14), tip=.35)
    # sol altta S dalga ve alt kıvrım
    bundle(K, co * .95, H((112, 178, -.005), (62, 186, 0), (24, 200, .002), (11, 218, .002), (24, 244, .004), (52, 264, .008), (90, 280, .010)), H((122, 186, -.012), (84, 204, -.002), (56, 218, .006), (46, 234, .010), (56, 252, .012), (82, 264, .014), (106, 276, .014)), 5, .0052, [.010, .014, .014, .010], cam, 5, lo=(6, 12), tip=.4)
    bundle(K, co, H((118, 200, -.020), (92, 220, -.005), (84, 238, .004), (100, 258, .012), (122, 278, .016), (130, 304, .016), (120, 338, .014), (86, 356, .012), (50, 346, .010), (34, 318, .008), (40, 292, .008), (62, 282, .010)), H((108, 196, -.020), (66, 216, 0), (50, 238, .012), (62, 256, .018), (88, 268, .022), (102, 288, .024), (96, 312, .022), (74, 322, .020), (54, 312, .018), (48, 296, .016), (58, 288, .016), (68, 294, .016)), 5, .0062, [.010, .014, .015, .008], cam, 6, lo=(7, 22), tip=.35)
    bundle(K, co * .85, H((140, 300, -.030), (142, 340, -.022), (120, 370, -.014), (80, 370, -.010), (44, 348, -.006), (30, 316, -.004), (36, 292, -.002)), H((130, 290, -.015), (128, 325, -.005), (108, 350, 0), (80, 356, .002), (52, 342, .002), (38, 316, .002), (42, 296, .002)), 4, .0060, [.012, .016, .016, .010], cam, 7, lo=(6, 12), tip=.4)
    # saç çizgisinden kalkıp dalganın altına giren kökler: ana dalgayla aynı akışta
    bundle(K, co * .86, H((246, 66, .064), (222, 47, .073), (194, 38, .078), (168, 50, .078), (152, 78, .074), (144, 104, .066)), H((248, 86, .068), (226, 71, .0755), (201, 64, .079), (180, 75, .0785), (167, 99, .074), (158, 124, .066)), 4, [.0050, .0066, .0072, .0072, .0066, .0050], [.004, .007, .008, .008, .007, .005], cam, 8, lo=(7, 12), tip=.5)
    for i in range(5):  # tepeden sola inen, ayrımın arkasını örten
        f0 = .046 - .015 * i; K.lock('hair', Lock([V(.022, f0, .230 + .001 * i), V(.040, f0 - .008, .228), V(.060, f0 - .022, .198), V(.074, f0 - .036, .155), V(.082, f0 - .048, .110), V(.084, f0 - .054, .065), V(.078, f0 - .052, .020)], [.007, .011, .013, .013, .012, .009], [.005, .008, .010, .011, .011, .008], [V(.3, 0, 1), V(.6, 0, .8), V(1, 0, .4), V(1, 0, .1), V(1, 0, 0)], seed=120 + i, lo=(8, 11), tip=.5), co * (.86 if i % 2 else .95))
    # arka: ayrımın ardından yayılıp dalgalanan, ucu içe yuvarlanan; her üçüncüsü dışa kıvrılan
    n = 10
    for i in range(n):
        az = 100 + 164 * i / (n - 1); a = math.radians(az); lay = i % 2; d = V(math.sin(a), math.cos(a), 0); side = V(math.cos(a), -math.sin(a), 0); flip = False; pts = [V(.030, .016 - .004 * abs(i - 6), .236 + .003 * lay)]; nr = [V(.2, 0, 1)]
        end = ((.004, .034), (-.016, .044), (-.020, .060), (-.004, .066), (.004, .056)) if flip else ((.006, .034), (-.016, .032), (-.031, .018), (-.034, .002), (-.028, -.010))
        for j, (z, o) in enumerate(((.222, .014), (.185, .019), (.145, .020), (.105, .026), (.068, .034), (.034, .032)) + end):
            up = math.sqrt(max(0, 1 - max(0, (z - .14) / .102) ** 2)); r = V(math.sin(a) * .058 * up, math.cos(a) * (.084 if z > .06 else .070) * up - .010, 0); pts.append(r + d * (o + .006 * lay) + side * .010 * math.sin(j * 1.15 + (0 if lay else 1.6)) * (z < .2) + V(0, 0, z - .008 * lay * (z < .05))); nr.append(d + V(0, 0, .9 * (j == 0)) if j < 8 else (d * .2 - V(0, 0, 1) if not flip else -d * .4 - V(0, 0, 1)) if j == 8 else (-d if j > 9 or flip else -d - V(0, 0, .6)))
        K.lock('hair', Lock(pts, [.008, .018, .023, .024, .024, .023, .016], [.005, .009, .011, .012, .013, .012, .008], nr, seed=300 + i, lo=(8, 13), tip=.45), co * (.84 if lay else .94))
    # küpeler
    for s_, (x, y) in ((1, (287, 234)), (-1, (134, 253))):
        c = ph(x, y, .002); F = Clay(.0010, c - .02, c + .02); F.add(ring(c, .0084, .0056, (s_ * .92, .5, 0))); K.add('frame', to_object('küpe', F), lambda x, f, z: np.tile(np.array(hx('e0a636')), (len(x), 1)), 'metal', .75, 'headall', 260, 1.)
    return K

def rowsp(ph, tab, half=.5):
    """Pikselden ölçü tablosu: (y, sol x, sağ x, ön, arka, en geniş f, ön köşe, arka köşe)."""
    return [(ph.zp + (ph.cy - y) * ph.s, (b - a) / 2 * ph.s, fr, bk, cf, pf, pb, ((a + b) / 2 - ph.cx) * ph.s * half) for y, a, b, fr, bk, cf, pf, pb in tab]
def nosep(ph, tab): return rowsp(ph, [(y, a, b, fr, .055, .55 * fr + .030, 2, 2) for y, a, b, fr in tab], 1.)
def eyep(ph, s, x, y, f, r, w, up, lo, **kw):
    """Göz: merkez pikseli, küre yarıçapı, açıklığın yarı eni (px)."""
    p = ph(x, y, f); return Eye(s, s * p[0], f, p[2], r, a=-w * ph.s, b=w * ph.s, up=up * ph.s, lo=lo * ph.s, **kw)
def sup(cx, cz, a, b, e=.62, n=28, top=0.):
    """Köşeleri yuvarlak dörtgen; top: üst kenar ne kadar düz."""
    out = []
    for t in np.linspace(0, 2 * math.pi, n, endpoint=False): c, s = math.cos(t), math.sin(t); out.append((cx + a * np.sign(c) * abs(c) ** e, cz + b * np.sign(s) * abs(s) ** (e * (1 - top) if s > 0 else e)))
    return out
def tooth(K, items, col=(.86, .80, .66), gloss=.55, name='diş'):
    """items: (x, f, z, yarı en, yarı boy)."""
    F = Clay(.0007, (-.06, .02, .0), (.06, .13, .13)); [F.add(rbox((x, f, z), (a, .0028, b), .0016)) for x, f, z, a, b in items]; K.add(name, to_object('diş', F), flat_(col, .04), 'none', gloss, 'headall', 60 * len(items) + 40, 1.)
def shaved(K, pts, col, tris, relief, base=None, back=-.02, grow=.007, holes=(), gloss=.12, name='beard', push=None, v=.0011, k=.003, cut=None):
    """Yüzün üstüne oturan kısa sakal kütlesi: (x, z) çokgeni içinde kalan kabuk."""
    R = Rows(base) if base else K.R; C = Clay(v, (-.110, back - .012, -.06), (.110, .150, .19)); D = C.solid(*R.polygons()) - grow; x, f, z = np.meshgrid(*C.ax, indexing='ij', sparse=True); G = poly(pts); D = smax(D, G(x, z).astype(np.float32) * np.ones_like(D), k); D = smax(D, (back - f) * np.ones_like(D), k)
    for h in holes: D = smax(D, -poly(h)(x, z).astype(np.float32) * np.ones_like(D), k)
    if cut: D = smax(D, cut(x, f, z) * np.ones_like(D), k)
    C.D = D.astype(np.float32)
    if push: C.push(push, (-.110, back - .012, -.06), (.110, .150, .19))
    K.add(name, to_object('sakal', C), flat_(col, .10), 'none', gloss, 'head', tris, 1.3, relief=relief); return C

import portraits_tur1
import portraits_tur2
import portraits_tur3
MADE = {'neighbour': neighbour} | portraits_tur1.MADE | portraits_tur2.MADE | portraits_tur3.MADE
