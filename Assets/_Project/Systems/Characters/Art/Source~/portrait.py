"""Fotoğrafa göre yüz ve saç (#194). heads.py'nin elipslerden kurduğu başın yerine geçer.

Yüz: z boyunca ölçü tablosu (genişlik, ön ve arka profil) + ayrı kurulan göz kapağı, burun, dudak, kulak.
Saç: eğri boyunca süpürülen tutamlar; her tutamın tel tel yüksek ayrıntılı hali ve sade oyun hali birlikte üretilir.
Koordinat: köken Head kemiği, x karakterin solu, f ön, z yukarı (metre).
"""
import math, random
import numpy as np
import openvdb, bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from sculpt import *

def pchip(xs, ys):
    """Taşma yapmayan yumuşak eğri (tablo -> fonksiyon)."""
    x, y = np.array(xs, float), np.array(ys, float); h = np.diff(x); d = np.diff(y) / h; m = np.zeros(len(x))
    for i in range(1, len(x) - 1):
        if d[i - 1] * d[i] > 0: a, b = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]; m[i] = (a + b) / (a / d[i - 1] + b / d[i])
    m[0], m[-1] = d[0], d[-1]
    def fn(q):
        q = np.clip(np.asarray(q, float), x[0], x[-1]); i = np.clip(np.searchsorted(x, q) - 1, 0, len(x) - 2); u = (q - x[i]) / h[i]
        return (2 * u ** 3 - 3 * u ** 2 + 1) * y[i] + (u ** 3 - 2 * u ** 2 + u) * h[i] * m[i] + (3 * u ** 2 - 2 * u ** 3) * y[i + 1] + (u ** 3 - u ** 2) * h[i] * m[i + 1]
    return fn

class Rows:
    """z boyunca kesit tablosu. Satır: (z, yarı genişlik, ön, arka, en geniş yerin f'si, ön köşelilik, arka köşelilik[, orta x])."""
    def __init__(self, rows):
        a = np.array([tuple(r) + ((0.,) if len(r) == 7 else ()) for r in sorted(rows)], float); self.z0, self.z1 = a[0, 0], a[-1, 0]; self.w, self.fr, self.bk, self.cf, self.pf, self.pb, self.cx = (pchip(a[:, 0], a[:, i]) for i in range(1, 8))
    def front(self, x, z):
        """Ön yüzeyin f'si."""
        w = np.maximum(self.w(z), 1e-4); q = np.clip(np.abs(np.asarray(x) - self.cx(z)) / w, 0, 1); p = self.pf(z); return self.cf(z) + (self.fr(z) - self.cf(z)) * (1 - q ** p) ** (1 / p)
    def polygons(self, nz=130, nt=144):
        s = np.linspace(0, 1, nz); z = self.z0 + (self.z1 - self.z0) * (.5 - .5 * np.cos(math.pi * s)); t = np.linspace(0, 2 * math.pi, nt, endpoint=False); Z, T = np.meshgrid(z, t, indexing='ij'); c, sn = np.cos(T), np.sin(T); p = np.where(sn > 0, self.pf(Z), self.pb(Z))
        x = self.cx(Z) + self.w(Z) * np.sign(c) * np.abs(c) ** (2 / p); r = np.where(sn > 0, self.fr(Z) - self.cf(Z), self.cf(Z) - self.bk(Z)); f = self.cf(Z) + r * np.sign(sn) * np.abs(sn) ** (2 / p)
        V_ = np.stack([x, f, Z], -1).reshape(-1, 3); i, j = np.meshgrid(np.arange(nz - 1), np.arange(nt), indexing='ij'); a, b = i * nt + j, i * nt + (j + 1) % nt; tri = [np.stack([a, b, b + nt], -1).reshape(-1, 3), np.stack([a, b + nt, a + nt], -1).reshape(-1, 3)]
        lo, hi = len(V_), len(V_) + 1; V_ = np.concatenate([V_, V_[:nt].mean(0)[None], V_[-nt:].mean(0)[None]]); k = np.arange(nt); tri += [np.stack([(k + 1) % nt, k, np.full(nt, lo)], -1), np.stack([(nz - 1) * nt + k, (nz - 1) * nt + (k + 1) % nt, np.full(nt, hi)], -1)]
        return V_, np.concatenate(tri)

class Clay:
    """Sabit kutulu ızgara: çokgen, şekil ve itmelerle yoğrulan yüzey."""
    def __init__(self, v, lo, hi):
        self.v, self.lo = v, np.array(lo, float); self.n = np.ceil((np.array(hi) - self.lo) / v).astype(int) + 1; self.ax = [(self.lo[i] + v * np.arange(self.n[i])).astype(np.float32) for i in range(3)]; self.D = np.full(self.n, FAR, np.float32)
    def solid(self, V_, T, band=.018):
        tr = openvdb.createLinearTransform(voxelSize=self.v); tr.postTranslate(tuple(self.lo)); g = openvdb.FloatGrid.createLevelSetFromPolygons(np.asarray(V_, np.float64), triangles=T.astype(np.uint32), transform=tr, halfWidth=band / self.v); a = np.empty(self.n, np.float32); g.copyToArray(a)
        if a[tuple(np.clip(np.round((np.asarray(V_).mean(0) - self.lo) / self.v).astype(int), 0, self.n - 1))] > 0: a = -a
        return a
    def put(self, a, k=0.): self.D = smin(self.D, a, k); return self
    def box(self, lo, hi, m=0.):
        a = np.clip(np.floor((np.array(lo) - m - self.lo) / self.v).astype(int), 0, self.n); b = np.clip(np.ceil((np.array(hi) + m - self.lo) / self.v).astype(int) + 1, 0, self.n); sl = tuple(slice(p, q) for p, q in zip(a, b)); return sl, np.meshgrid(*(self.ax[i][sl[i]] for i in range(3)), indexing='ij', sparse=True)
    def on(self, lo, hi, fn, m=0.):
        sl, g = self.box(lo, hi, m)
        if self.D[sl].size: self.D[sl] = fn(self.D[sl], *g)
        return self
    def add(self, s, k=0.):
        for q in s.parts or [s]: self.on(q.lo, q.hi, lambda d, x, f, z: smin(d, np.asarray(q.fn(x, f, z), np.float32), max(k, s.k)), max(k, s.k) + 4 * self.v)
        return self
    def sub(self, s, k=0.):
        for q in s.parts or [s]: self.on(q.lo, q.hi, lambda d, x, f, z: smax(d, -np.asarray(q.fn(x, f, z), np.float32), k), k + 4 * self.v)
        return self
    def push(self, disp, lo, hi): return self.on(lo, hi, lambda d, x, f, z: np.where(d < FAR * .5, d - np.asarray(disp(x, f, z), np.float32), d))
    def mesh(self):
        w = 3 * self.v; g = openvdb.FloatGrid(w); g.copyFromArray(np.clip(self.D, -w, w), tolerance=0.0); g.gridClass = openvdb.GridClass.LEVEL_SET; P, T, Q = g.convertToPolygons(isovalue=0.0, adaptivity=0.0); return np.asarray(P, float) * self.v + self.lo, np.asarray(Q, int), np.asarray(T, int)

class Skin:
    """Bitmiş yüzeyin üstünde yer bulma (kaş, kirpik, saç çizgisi)."""
    def __init__(self, o): me = o.data; self.b = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    def at(self, x, z, lift=0., f=.3):
        """Önden bakınca (x, z)'deki nokta ve normali."""
        h, n, _, _ = self.b.ray_cast(Vector((x, -f, z)), Vector((0, 1, 0)))
        if h is None: h, n, _, _ = self.b.find_nearest(Vector((x, -.05, z)))
        n = V(n.x, -n.y, n.z); return V(h.x, -h.y, h.z) + n * lift, n
    def near(self, p, lift=0.):
        h, n, _, _ = self.b.find_nearest(Vector((p[0], -p[1], p[2]))); n = V(n.x, -n.y, n.z); return V(h.x, -h.y, h.z) + n * lift, n

def gauss(d, w): return np.exp(-(d / w) ** 2)

# ---------------------------------------------------------------- yüz
class Eye:
    """Tek göz: küre, kapak kenar eğrileri. Yerel eksen: u dışa (şakağa), v yukarı; eğiklik derece."""
    def __init__(self, s, x, f, z, r, lid=.0032, a=-.0205, b=.0200, tilt=0., up=.008, lo=.011, pu=(.85, .85), pl=(.95, .85), crease=.0135, wing=0.):
        self.s, self.c, self.r, self.lid, self.a, self.b, self.up, self.lo, self.pu, self.pl, self.crease, self.wing = s, V(s * x, f, z), r, lid, a, b, up, lo, pu, pl, crease, wing; t = math.radians(tilt); self.ct, self.st = math.cos(t), math.sin(t)
    def uv(self, x, z): du, dz = (x - self.c[0]) * self.s, z - self.c[2]; return du * self.ct + dz * self.st, -du * self.st + dz * self.ct
    def xz(self, u, v): return self.c[0] + self.s * (u * self.ct - v * self.st), self.c[2] + u * self.st + v * self.ct
    @staticmethod
    def _hump(t, p): a, b = p; m = a / (a + b); return clamp(t) ** a * clamp(1 - t) ** b / (m ** a * (1 - m) ** b)
    def top(self, u): return self.up * self._hump((u - self.a) / (self.b - self.a), self.pu)
    def bot(self, u): return -self.lo * self._hump((u - self.a) / (self.b - self.a), self.pl)
    def gap(self, u, v):
        """Açıklığın işaretli uzaklığı (içeride eksi)."""
        e = 1e-4; q = np.clip(u, self.a + 1e-4, self.b - 1e-4); t, b = self.top(q), self.bot(q); gt, gb = (self.top(q + e) - self.top(q - e)) / (2 * e), (self.bot(q + e) - self.bot(q - e)) / (2 * e); d = np.maximum((v - t) / np.sqrt(1 + gt * gt), (b - v) / np.sqrt(1 + gb * gb)); return np.where((u < self.a) | (u > self.b), np.maximum(d, np.maximum(self.a - u, u - self.b)), d)
    def on(self, u, v, lift=0.):
        """Kapak kabuğunun üstünde nokta."""
        x, z = self.xz(u, v); R = self.r + self.lid + lift; return V(x, self.c[1] + math.sqrt(max(R * R - (x - self.c[0]) ** 2 - (z - self.c[2]) ** 2, 1e-8)), z)

FACE2 = dict(v=.0010, rows=None, nose=None, tip=(.0, .115, .073, .0085), wings=(.0095, .101, .071, .0052, .0075, .0050), nostril=(.0058, .106, .0665, .0030, .0055, .0032), nose_k=.006, wing_k=.0070, socket=.008, socket_r=(.026, .020), brow_ridge=.0,
    mouth=(0., .0405), mouth_w=.0145, lip=(.0080, .0078), lip_out=.0032, lip_curve=0., corner=0., cupid=(.70, 1., .82, .40), mound=.003, line=.0032,
    ear=dict(x=.060, f=-.012, z=.092, h=.026, w=.0165, out=38, tilt=-8, lobe=.0068), neck=.034, creases=(), bumps=(), extra=(), marks=(), gape=None, lips2=(), rough=None, crease_k=1.5, crease_ink=.36, lip_side=0., neck_low=-.150, hollow_ink=.35, blush_at=None, iris=.27, iris_col=(.33, .17, .10), sclera=(.94, .92, .88), glint=1.)

def face(p, E):
    """p: FACE2 üstüne yazılan ölçüler; E: (sol göz, sağ göz). Dönüş: Clay."""
    P = dict(FACE2); P.update(p); g = P.__getitem__; R = Rows(g('rows')); C = Clay(g('v'), (-.105, -.115, -.150), (.105, .160, .262)); C.put(C.solid(*R.polygons()))
    n = g('neck'); C.add(Shape(lambda x, f, z: np.sqrt(x * x + ((f - (-.008 + (z + .05) * -.10)) / 1.06) ** 2) - (n + .010 * sstep(-.085, -.150, z) + .004 * sstep(.0, .04, z)), (-.06, -.07, g('neck_low')), (.06, .06, .045)).keep(lambda x, f, z: z - .040, k=.01), .014)
    for (x, f, z), (rx, rf, rz), h in g('bumps'):  # elmacık, çukur, çene altı...: iki yana ya da (x'in işareti None ise) ortada
        for s in ((1, -1) if x else (1,)): C.push(lambda X, F, Z, s=s: h * np.exp(-((X - s * x) / rx) ** 2 - ((F - f) / rf) ** 2 - ((Z - z) / rz) ** 2), (-.1, -.1, z - 2.6 * rz), (.1, .15, z + 2.6 * rz))
    for e in E:  # göz çukuru
        sx, sz = g('socket_r'); c = e.c; C.push(lambda X, F, Z, c=c: -g('socket') * np.exp(-(((X - c[0]) / sx) ** 2 + ((Z - c[2] - .003) / sz) ** 2) ** 1.4) * (F > .0), (c[0] - 2 * sx, 0, c[2] - 2 * sz), (c[0] + 2 * sx, .13, c[2] + 2 * sz))
    N = Rows(g('nose')); C.put(C.solid(*N.polygons(90, 96)), g('nose_k')); t = g('tip'); C.add(ell(t[:3], (t[3], t[3] * 1.05, t[3] * .92)), .007)
    x, f, z, rx, rf, rz = g('wings')
    for s in (1, -1): C.add(ell((s * x, f, z), (rx, rf, rz)), g('wing_k')); C.push(lambda X, F, Z, s=s: -.0010 * gauss(np.hypot((X - s * x), (F - f + .004) * .6, ) - rx * 1.25, .0016) * gauss(Z - z - rz * .3, rz) * (F > f - .015), (s * x - .02, f - .02, z - .015), (s * x + .02, f + .01, z + .015))
    x, f, z, rx, rf, rz = g('nostril')
    for s in (1, -1): C.sub(ell((s * x, f, z), (rx, rf, rz), rot((0, 0, 1), s * 18)), .0015)
    for e in E:  # kapak kabuğu ve açıklık
        r = e.r + e.lid; c = e.c
        def join(d, X, F, Z):
            q = np.sqrt((X - c[0]) ** 2 + (F - c[1]) ** 2 + (Z - c[2]) ** 2) - r; u, v = e.uv(X, Z); return smin(d, q.astype(np.float32), .0012 + .006 * sstep(.002, -.014, v) + .006 * sstep(.013, .024, np.abs(u)))
        C.on(c - r, c + r, join, .012)
        C.on(c - r, c + r, lambda d, X, F, Z: smax(d, -np.maximum(np.maximum(e.gap(*e.uv(X, Z)), e.r - .0022 - np.sqrt((X - c[0]) ** 2 + (F - c[1]) ** 2 + (Z - c[2]) ** 2)), c[1] + .002 - F).astype(np.float32), .0011), .004)
        # alt kapağın altındaki ince torba çizgisi
        C.push(lambda X, F, Z: -.0007 * gauss(e.uv(X, Z)[1] - e.bot(e.uv(X, Z)[0]) * 1.10 + .0050, .0011) * sstep(e.b, e.b * .5, np.abs(e.uv(X, Z)[0])) * (F > c[1]), c - r, c + r)
        C.push(lambda X, F, Z: -.0011 * gauss(e.uv(X, Z)[1] - e.top(e.uv(X, Z)[0]) * .55 - e.crease + .0045 - .10 * np.abs(e.uv(X, Z)[0] + .004), .0010) * sstep(e.b * 1.05, e.b * .6, np.abs(e.uv(X, Z)[0])) * (F > c[1]), c - r * 1.1, c + r * 1.1)
    # ağız
    mx, mz = g('mouth'); mw = g('mouth_w'); hu, hl = g('lip'); C.push(lambda X, F, Z: g('mound') * np.exp(-((X - mx) / (mw * 1.25)) ** 2 - ((Z - mz) / .017) ** 2) * (F > .03), (mx - .05, .03, mz - .045), (mx + .05, .14, mz + .045))
    lip = Lips(P); C.push(lambda X, F, Z: lip.relief(X, Z) * (F > .03), (mx - mw * 1.3, .03, mz - hl - .006), (mx + mw * 1.3, .14, mz + hu + .006))
    C.push(lambda X, F, Z: -.0011 * gauss(X - mx, .0030) * sstep(mz + hu, mz + hu + .004, Z) * sstep(mz + hu + .017, mz + hu + .010, Z) * (F > .03), (mx - .012, .03, mz + hu - .002), (mx + .012, .14, mz + hu + .020))
    for pts, wd, dp in g('creases'):
        q = np.array(pts); C.push(lambda X, F, Z: g('crease_k') * dp * taper(q, X, Z) * (.35 * gauss(poly_dist(q, X, Z) - 2.1 * wd, wd) - gauss(poly_dist(q, X, Z), wd)) * (F > .02), (q[:, 0].min() - 4 * wd, .0, q[:, 1].min() - 4 * wd), (q[:, 0].max() + 4 * wd, .15, q[:, 1].max() + 4 * wd))
    fr = lambda X, Z: R.front(X, Z) + g('mound') * np.exp(-((X - mx) / (mw * 1.25)) ** 2 - ((Z - mz) / .017) ** 2); P['_front'] = fr
    if g('gape'):  # aralık ağız: (x, z) çokgeni ve derinlik
        G = poly(g('gape')[0]); dep = g('gape')[1]; C.sub(Shape(lambda X, F, Z: smax(G(X, Z), fr(X, Z) - dep - F, .003), (G.lo[0], .0, G.lo[1]), (G.hi[0], .15, G.hi[1])), .0015)
    for pts, r in g('lips2'): q = spline([V(a, float(fr(np.array(a), np.array(b))) - .0006, b) for a, b in pts], 21); C.add(tube(q, np.interp(np.linspace(0, 1, 21), np.linspace(0, 1, len(r)), r), .001), .0022)
    if g('rough'): z1, am = g('rough'); C.push(lambda X, F, Z: am * (grain(X, F, Z, 230, 4) + .5 * grain(X, F, Z, 420, 5)) * sstep(z1 + .010, z1 - .006, Z - .5 * np.maximum(np.abs(X) - .02, 0)) * (F > -.02), (-.1, -.03, -.02), (.1, .15, z1 + .05))
    if not g('ear').get('skip'): ear(C, **{k_: v_ for k_, v_ in g('ear').items() if k_ != 'skip'})
    for fn in g('extra'): fn(C, R)
    return C, P, R, lip

def poly_dist(q, X, Z):
    """(x, z) düzleminde kırık çizgiye uzaklık; uçlarda söner."""
    d = None
    for (a, b), (c, e) in zip(q, q[1:]): t = clamp(((X - a) * (c - a) + (Z - b) * (e - b)) / ((c - a) ** 2 + (e - b) ** 2)); k = np.hypot(X - a - t * (c - a), Z - b - t * (e - b)); d = k if d is None else np.minimum(d, k)
    return d

def taper(q, X, Z):
    """Kırışığın uçlarda sönmesi: çizgi boyunca 0..1..0."""
    L = np.linalg.norm(np.diff(q, axis=0), axis=1); S = np.concatenate([[0], np.cumsum(L)]) / L.sum(); best, t_ = None, None
    for i, ((a, b), (c, e)) in enumerate(zip(q, q[1:])): t = clamp(((X - a) * (c - a) + (Z - b) * (e - b)) / ((c - a) ** 2 + (e - b) ** 2)); d = np.hypot(X - a - t * (c - a), Z - b - t * (e - b)); w = S[i] + t * (S[i + 1] - S[i]); t_ = w if best is None else np.where(d < best, w, t_); best = d if best is None else np.minimum(best, d)
    return sstep(0, .30, t_) * sstep(1, .70, t_)

class Lips:
    def __init__(self, P):
        self.x, self.z = P['mouth']; self.w = P['mouth_w']; self.hu, self.hl = P['lip']; self.out, self.dp = P['lip_out'], P['line']; self.side = P['lip_side']; self.bend, self.corner = P['lip_curve'], P['corner']; c = P['cupid']; self.U = pchip([0, .24, .50, .78, 1], [c[0], c[1], c[2], c[3], 0]); self.L = pchip([0, .3, .62, .86, 1], [1, .97, .70, .30, 0])
    def mid(self, X): u = np.abs(X - self.x) / self.w; return self.z + self.bend * np.minimum(u, 1.3) ** 2 + self.corner * (X - self.x) / self.w + .0010 * gauss(u, .20) - .0005 * gauss(u - .42, .2)
    def bands(self, X, Z):
        """(üst dudak 0..1 yüksekliği, alt dudak, orta çizgiye uzaklık, u)."""
        u = np.abs(X - self.x) / self.w; m = self.mid(X); return (Z - m) / np.maximum(self.hu * self.U(u) * (1 + self.side * np.clip((X - self.x) / self.w, -1, 1)), 1e-5), (m - Z) / np.maximum(self.hl * self.L(u), 1e-5), Z - m, u
    def relief(self, X, Z):
        a, b, d, u = self.bands(X, Z); w = sstep(1.02, .72, u)
        up = np.where((a > 0) & (a < 1), (np.sin(math.pi * clamp(a) ** .72) ** .7 * .72 + .30 * (1 - clamp(a)) ** .5 * 0 + .22), 0) * sstep(1.0, .88, a); lo = np.where((b > 0) & (b < 1), np.sin(math.pi * clamp(b) ** .80) ** .75 * .95 + .12, 0) * sstep(1.0, .86, b)
        return self.out * w * (up + lo) - self.dp * gauss(d, .0011) * sstep(1.12, .92, u) - .0006 * gauss(np.hypot((u - 1.0) * self.w, d), .0022)
    def mask(self, X, Z): a, b, d, u = self.bands(X, Z); return np.maximum(sstep(1.05, .93, a) * (d >= 0), sstep(1.05, .93, b) * (d < 0)) * (u < 1), gauss(d, .0007) * sstep(1.06, .98, u)

def ear(C, x, f, z, h, w, out, tilt, lobe):
    """Kepçe: çanak, kıvrık kenar, iç kıvrım, meme."""
    for s in (1, -1):
        a = math.radians(out); e1 = V(s * math.sin(a), -math.cos(a), 0); t = math.radians(tilt); up = V(0, 0, 1) * math.cos(t) + e1 * math.sin(t); e1 = e1 * math.cos(t) - V(0, 0, 1) * math.sin(t); n = np.cross(up, e1) * (1 if s > 0 else -1); n = n if n[0] * s > 0 or n[1] > 0 else -n; c = V(s * x, f, z)
        def W(u, v, q=0.): return c + e1 * u + up * v + n * q
        rim = [W(-.10 * w, .30 * h, .001), W(.10 * w, .80 * h, .002), W(.70 * w, 1.0 * h, .0025), W(1.45 * w, .82 * h, .003), W(1.72 * w, .30 * h, .003), W(1.55 * w, -.25 * h, .002), W(1.05 * w, -.70 * h, .001), W(.55 * w, -.98 * h, .0005)]
        pts = spline(rim, 22); C.add(tube(pts, [.0026 + .0010 * math.sin(math.pi * i / 21) for i in range(22)], .001), .003)
        M = np.stack([e1, n, up], 1); C.add(ell(W(.80 * w, .10 * h, -.0005), (.95 * w, .0042, .92 * h), M), .004); C.add(ell(W(.62 * w, -.80 * h, .0005), (lobe, .0042, lobe * 1.15), M), .005)
        C.sub(ell(W(.92 * w, .16 * h, .0062), (.62 * w, .0062, .62 * h), M), .002); C.sub(ell(W(.50 * w, -.18 * h, .0050), (.42 * w, .0075, .34 * h), M), .002)
        C.add(tube(spline([W(1.02 * w, .62 * h, .001), W(1.12 * w, .15 * h, .0022), W(.88 * w, -.32 * h, .0015), W(.52 * w, -.52 * h, .001)], 12), .0021, .001), .0022); C.add(ell(W(.10 * w, -.12 * h, .003), (.0035, .0036, .0055), M), .003)

def skin_paint(P, E, lip, skin, lips, blush=.5, lash=.6, liner=(.13, .08, .07), nose_red=.35, lid_tint=.25, freckles=0, mole=None, stubble=None, pepper=None):
    skin, lips = np.array(skin, float), np.array(lips, float); fr = random.Random(7); spots = [(fr.gauss(0, .026), .088 + fr.gauss(0, .010), fr.uniform(.0005, .0010), fr.uniform(.25, .6)) for _ in range(int(freckles))]
    spots += [(fr.uniform(-1, 1) * pepper[3], fr.uniform(pepper[1], pepper[2]), fr.uniform(.0005, .0009), fr.uniform(.45, .85)) for _ in range(pepper[0])] if pepper else []  # çenede seyrek sakal noktaları: (sayı, z0, z1, yarı en)
    def paint(x, f, z):
        c = np.tile(skin, (len(x), 1)); ax = np.abs(x)
        def ink(m, k): c[:] = c * (1 - np.asarray(m)[:, None]) + np.array(k, float) * np.asarray(m)[:, None]
        n = wob(x, f, z, 1.1, 3) * .6 + wob(x, f, z, 3.7, 8) * .4; c *= (1 + .075 * n)[:, None]; c *= 1 - .055 * sstep(.05, .85, grain(x, f, z, 70, 5) * .6 + grain(x, f, z, 150, 9) * .5)[:, None] * np.array((.5, 1, 1.15)); m2 = wob(x, f, z, 7.5, 1); c *= 1 - .03 * clamp(m2)[:, None] * np.array((.4, 1, 1.1))  # elle yoğrulmuş kil lekesi
        warm = skin * (1.02, .80, .72); front = sstep(.0, .03, f); ez = E[0].c[2]; ex = E[0].c[0]; tx, tf, tz, tr = P['tip']
        bx, bz, brx, brz = P['blush_at'] or (ex * 1.02, ez - .044, .020, .018); ink(blush * .60 * np.exp(-((ax - bx) / brx) ** 2 - ((z - bz) / brz) ** 2) * front, warm); ink(nose_red * np.exp(-((x) / .016) ** 2 - ((z - tz - .006) / .020) ** 2) * sstep(tf - .030, tf - .008, f), skin * (1.02, .72, .62))
        q = P['ear']; ink(.40 * sstep(q['x'] + .001, q['x'] + .010, ax) * sstep(q['f'] + .012, q['f'] + .002, f) * (np.abs(z - q['z']) < q['h'] * 1.7), warm)
        for e in E:
            u, v = e.uv(x, z); d = e.gap(u, v); near = (np.sqrt((x - e.c[0]) ** 2 + (f - e.c[1]) ** 2 + (z - e.c[2]) ** 2) < e.r + e.lid + .004) & (f > e.c[1]); R_ = np.sqrt((x - e.c[0]) ** 2 + (f - e.c[1]) ** 2 + (z - e.c[2]) ** 2)
            ink(lid_tint * near * sstep(e.crease + .006, e.crease - .003, v) * (v > 0) * sstep(e.b + .003, e.b - .003, np.abs(u)), skin * (.93, .74, .68)); ink(.30 * gauss(v - e.bot(u) + .0055, .0032) * near * sstep(e.b, e.b * .6, np.abs(u)), skin * (.90, .66, .60))
            ink(.28 * gauss(v - e.top(u) * .55 - e.crease + .0045 - .10 * np.abs(u + .004), .0009) * near * (v > 0) * sstep(e.b * 1.05, e.b * .6, np.abs(u)), skin * (.72, .56, .50))
            ink(near * sstep(.0004, -.0004, d) * .8, skin * (.97, .66, .60)); ink(near * lash * sstep(.0022, .0010, d) * sstep(.0036, .0018, v - e.top(u)) * sstep(-.0010, .0008, v - e.top(u) * .55) * (R_ > e.r + .0006), liner)
        a, b = lip.mask(x, z); fm = f > .04; ink(a * fm * .96, lips * (1 + .06 * wob(x, f, z, 9))[:, None].mean()); ink(b * fm * .85, lips * (.34, .28, .28))
        ink(P['hollow_ink'] * np.exp(-((ax - .046 - .25 * (z - .062)) / .013) ** 2 - ((z - .062) / .022) ** 2) * front, skin * (.80, .70, .64))
        for X, Z, r, k in spots: ink(sstep(r * 1.4, r * .6, np.hypot(x - X, z - Z)) * k * (f > .04), skin * (.80, .60, .50))
        for pts, wd, dp in P['creases']: ink(P['crease_ink'] * min(1, dp / .0014) * gauss(poly_dist(np.array(pts), x, z), wd * .7) * taper(np.array(pts), x, z) * (f > .02), skin * (.62, .44, .38))
        for pts, wd, col, k_ in P['marks']: r_ = wd * (.15 + .85 * taper(np.array(pts), x, z)); ink(k_ * sstep(1.25, .75, poly_dist(np.array(pts), x, z) / r_) * (f > .02), np.array(col, float))
        for pts, r in P['lips2']: ink(sstep(1.25, .95, poly_dist(np.array(pts), x, z) / max(r)) * (f > P['_front'](x, z) - .004) * .92, lips)
        if P['gape']: G = poly(P['gape'][0]); ink(sstep(.0012, .0, G(x, z)) * sstep(-.0012, -.0030, f - P['_front'](x, z)) * (f > .02), (.10, .035, .035))
        if mole: ink(sstep(.0021, .0014, np.hypot(x - mole[0], z - mole[1]) / (mole[2] if len(mole) > 2 else 1)) * (f > .03), (.20, .10, .08))
        if stubble: s_ = stubble; ink(s_[0] * (.80 + .45 * grain(x * 1.6, f, z * .7, 420, 3)) * sstep(s_[2] + .012, s_[2] - .004, z - .5 * np.maximum(ax - .02, 0)) * sstep(.0, .02, f + .01) * sstep(-.03, .0, z + .5 * f) * (1 - a), s_[1])
        return clamp(c, 0, 1)
    return paint

def eyeball(e, P, look=(0., 0.)):
    """Göz küresi; look: deneme çiziminde bakış (derece: yana, yukarı)."""
    c, r = e.c, e.r; F = Clay(.0009, c - r - .003, c + r + .003); F.add(ell(c, (r,) * 3)); k = P['iris']; a, b = math.radians(look[0]), math.radians(look[1]); d = V(math.sin(a) * math.cos(b), math.cos(a) * math.cos(b), math.sin(b)); F.add(ell(c + d * r * (1 - k * .62), (r * k * .80,) * 3), .0015); F.push(lambda x, f, z: -.0016 * sstep(.0022, .0055, e.gap(*e.uv(x, z))), c - r - .003, c + r + .003); right = np.cross(d, (0, 0, 1.)); right /= np.linalg.norm(right); upv = np.cross(right, d); col0, scl = np.array(P['iris_col'], float), np.array(P['sclera'], float)
    def paint(x, f, z):
        q = np.stack([x - c[0], f - c[1], z - c[2]], 1); fr = q @ d > 0; h, v = q @ right, q @ upv; t = np.hypot(h, v) / (r * k); col = np.tile(scl, (len(x), 1))
        def ink(m, kk): col[:] = col * (1 - np.asarray(m, float)[:, None]) + np.array(kk, float) * np.asarray(m, float)[:, None]
        ang = np.arctan2(v, h); ink(.10 * sstep(.55, 1.0, np.abs(q[:, 0]) / r), (.80, .55, .48)); ink(fr * sstep(1.04, .97, t), col0 * .42); ink(fr * sstep(.93, .80, t), col0 * 1.0); ink(fr * sstep(.88, .60, t) * (.30 + .22 * np.sin(ang * 17 + 2 * np.sin(ang * 5))) * sstep(.5, -.9, v / (r * k)), clamp(col0 * 2.3, 0, 1)); ink(fr * sstep(.56, .50, t), (.030, .020, .020)); ink(fr * sstep(.17, .11, np.hypot(h / (r * k) + .34, v / (r * k) - .38)) * .95 * P['glint'], (1, 1, 1))
        return clamp(col, 0, 1)
    return F, paint

def lid(e):
    """Göz kırpınca inen kapak; açıkken üst kapağın içinde."""
    c, r = e.c, e.r; F = Clay(.0009, c - r - .003, c + r + .003); F.add(ell(c, (r + .0021,) * 3).cut(ell(c, (r + .0007,) * 3), k=.0003).keep(lambda x, f, z: e.up + .0008 - e.uv(x, z)[1] + .0 * f, k=.0004)); return F

# ---------------------------------------------------------------- saç
def smooth_path(pts, n, *extra, bend=0.):
    """Eşit aralıklı Catmull-Rom yolu; extra: aynı düğümlerdeki değerler (yarıçap, normal...)."""
    A = np.array(pts, float); m = len(A); t = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(A, axis=0), axis=1) ** .5)]); t /= t[-1]; fine = np.linspace(0, 1, 40 * m)
    def cr(B, q):
        B = np.array(B, float); B = B[:, None] if B.ndim == 1 else B; g = np.gradient(B, t, axis=0); i = np.clip(np.searchsorted(t, q) - 1, 0, m - 2); h = (t[i + 1] - t[i])[:, None]; u = ((q - t[i])[:, None]) / h
        return (2 * u ** 3 - 3 * u ** 2 + 1) * B[i] + (u ** 3 - 2 * u ** 2 + u) * h * g[i] + (3 * u ** 2 - 2 * u ** 3) * B[i + 1] + (u ** 3 - u ** 2) * h * g[i + 1]
    C = cr(A, fine); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]); S = L
    if bend:  # bükülen yere daha sık halka
        T = np.diff(C, axis=0); T /= np.maximum(np.linalg.norm(T, axis=1), 1e-9)[:, None]; k = np.concatenate([[0], np.arccos(np.clip((T[1:] * T[:-1]).sum(1), -1, 1)), [0]]); S = L / L[-1] + bend * np.concatenate([[0], np.cumsum(.5 * (k[1:] + k[:-1]))]) / (2 * math.pi)
    q = np.interp(np.linspace(0, S[-1], n), S, fine); out = [cr(A, q)]; smooth_path.t = np.interp(q, fine, L) / L[-1]
    for e in extra:
        e = np.array(e, float)
        out.append(np.stack([pchip(t, e[:, j])(q) for j in range(e.shape[1])], 1) if e.ndim == 2 else pchip(t, e)(q))
    return out, L[-1]

class Lock:
    """Eğri boyunca süpürülen tutam. w: yarı genişlik (yüzeye yatay), h: yarı kalınlık, nrm: yüzeyden dışarı yön."""
    def __init__(self, pts, w, h, nrm, seed=0, pitch=.0021, amp=.00075, clump=5, camp=.0015, tip=.18, root=.6, q=2.1, twist=0., nv=130, lo=(10, 16), wander=.5):
        m = len(pts); w = np.full(m, w, float) if np.isscalar(w) else np.interp(np.linspace(0, 1, m), np.linspace(0, 1, len(w)), w); h = np.full(m, h, float) if np.isscalar(h) else np.interp(np.linspace(0, 1, m), np.linspace(0, 1, len(h)), h); nrm = np.array(nrm, float); nrm = np.tile(nrm, (m, 1)) if nrm.ndim == 1 else nrm; nrm = nrm if len(nrm) == m else np.stack([np.interp(np.linspace(0, 1, m), np.linspace(0, 1, len(nrm)), nrm[:, i]) for i in range(3)], 1)
        self.a = (pts, w, h, nrm, tip, root, twist, q); self.seed, self.pitch, self.amp, self.clump, self.camp, self.wander = seed, pitch, amp, clump, camp, wander; self.nv, self.lo = nv, lo
    def frame(self, n, bend=0.):
        pts, w, h, nrm, tip, root, twist, q = self.a; (C, W, H, N), L = smooth_path(pts, n, w, h, nrm, bend=bend); t = smooth_path.t; T = np.gradient(C, t, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; N = N - (N * T).sum(1)[:, None] * T; N /= np.maximum(np.linalg.norm(N, axis=1), 1e-6)[:, None]; B = np.cross(T, N)
        if twist: a = twist * t; N, B = N * np.cos(a)[:, None] + B * np.sin(a)[:, None], B * np.cos(a)[:, None] - N * np.sin(a)[:, None]
        k = (root + (1 - root) * sstep(0, .14, t)) * (tip + (1 - tip) * (1 - sstep(.70, 1.0, t) ** 1.3)); k = k * np.sqrt(np.clip(1 - np.clip((t - .965) / .036, 0, 1) ** 2, .02, 1)) * np.sqrt(np.clip(1 - np.clip((.012 - t) / .0125, 0, 1) ** 2, .05, 1)); return C, B, N, W * k, H * k, t, L, q
    def build(self, nu, nv, relief):
        C, B, N, W, H, t, L, q = self.frame(nv, 0. if relief else 1.6); R = random.Random(self.seed); im = nv // 2
        ph = np.linspace(0, 2 * math.pi, 1441); c, s = np.cos(ph), np.sin(ph); ex, ey = np.sign(c) * np.abs(c) ** (2 / q), np.sign(s) * np.abs(s) ** (2 / q); wm, hm = W.max(), H.max(); seg = np.concatenate([[0], np.cumsum(np.hypot(np.diff(ex * wm), np.diff(ey * hm)))]); per = seg[-1]; u = np.linspace(0, 1, nu, endpoint=False); a = np.interp(u * per, seg, ph); c, s = np.cos(a), np.sin(a); ex, ey = np.sign(c) * np.abs(c) ** (2 / q), np.sign(s) * np.abs(s) ** (2 / q)
        X, Y = W[:, None] * ex[None], H[:, None] * ey[None]; nx, ny = ex[None] / np.maximum(W, 1e-5)[:, None], ey[None] / np.maximum(H, 1e-5)[:, None]; l = np.sqrt(nx * nx + ny * ny); nx, ny = nx / l, ny / l; tone = np.full(X.shape, .5)
        if relief:
            ns = max(6, int(round(per / self.pitch))); cuts = [0]; 
            while cuts[-1] < ns: cuts.append(cuts[-1] + R.choice((self.clump - 2, self.clump - 1, self.clump, self.clump + 1, self.clump + 2)))
            cuts[-1] = ns; 
            if len(cuts) > 2 and cuts[-1] - cuts[-2] < 2: cuts.pop(-2)
            cuts = np.array(cuts, float); p1, p2 = R.uniform(0, 6), R.uniform(0, 6); U = u[None] * ns + self.wander * (np.sin(t[:, None] * L / .035 + p1 + 2.0 * np.sin(2 * math.pi * u)[None]) + .6 * np.sin(t[:, None] * L / .013 + p2 + 3 * np.cos(2 * math.pi * u)[None]) * .5); U = np.mod(U, ns)
            i = np.floor(U).astype(int); fr = U - i; hs = np.array([R.uniform(.45, 1.) for _ in range(ns)])[i]; ts = np.array([R.gauss(0, .10) for _ in range(ns)])[i]; ridge = np.sqrt(np.clip(1 - (2 * fr - 1) ** 2, 0, 1)); g = np.clip(np.searchsorted(cuts, U, side='right') - 1, 0, len(cuts) - 2); cf = (U - cuts[g]) / (cuts[g + 1] - cuts[g]); dome = np.sqrt(np.clip(1 - (2 * cf - 1) ** 2, 0, 1)); tg = np.array([R.gauss(0, .10) for _ in range(len(cuts))])[g]
            size = np.clip(W / wm, .12, 1)[:, None]; d = (self.amp * hs * ridge + self.camp * dome - .5 * self.camp) * size; X = X + nx * d; Y = Y + ny * d; tone = np.clip(.16 + .40 * ridge * (.5 + .5 * hs) + .30 * dome ** .6 + ts * ridge + tg + .06 * np.sin(t[:, None] * L / .03 + p1 + 6 * u[None]), 0, 1)
        P = C[:, None] + B[:, None] * X[..., None] + N[:, None] * Y[..., None]; self.st = (u * per, t * L); return P, tone
    def objects(self, name):
        """(yüksek ayrıntı, oyun mesh'i, ton)."""
        C, B, N, W, H, t, L, q = self.frame(24); per = 2 * math.pi * math.sqrt((W.max() ** 2 + H.max() ** 2) / 2); nu = int(max(6, round(per / self.pitch)) * 6); P, tone = self.build(nu, max(30, int(L / .0028)), True); hi = strip(name, P); P2, _ = self.build(self.lo[0], self.lo[1], False); return hi, strip(name + '_lo', P2, self.st), np.concatenate([tone.ravel(), tone[0].mean()[None] if False else [tone[0].mean()], [tone[-1].mean()]])

def strip(name, P, st=None):
    """(boy, çevre, 3) noktalarından kapalı tüp."""
    nv, nu = P.shape[:2]; V_ = np.concatenate([P.reshape(-1, 3), P[0].mean(0)[None], P[-1].mean(0)[None]]) * (1, -1, 1); i, j = np.meshgrid(np.arange(nv - 1), np.arange(nu), indexing='ij'); a, b = i * nu + j, i * nu + (j + 1) % nu; Q = np.stack([a, b, b + nu, a + nu], -1).reshape(-1, 4); k = np.arange(nu); T = np.concatenate([np.stack([(k + 1) % nu, k, np.full(nu, nv * nu)], -1), np.stack([(nv - 1) * nu + k, (nv - 1) * nu + (k + 1) % nu, np.full(nu, nv * nu + 1)], -1)])
    me = bpy.data.meshes.new(name); me.vertices.add(len(V_)); me.vertices.foreach_set('co', V_.astype(np.float32).ravel()); loops = np.concatenate([Q.ravel(), T.ravel()]); tot = np.concatenate([np.full(len(Q), 4), np.full(len(T), 3)]); me.loops.add(len(loops)); me.loops.foreach_set('vertex_index', loops.astype(np.int32)); me.polygons.add(len(tot)); me.polygons.foreach_set('loop_start', np.concatenate([[0], np.cumsum(tot)[:-1]]).astype(np.int32)); me.update(calc_edges=True); me.validate()
    if st is not None:  # şerit doku yerleşimi: teller doku satırına paralel
        u, v = st; du = u[1] - u[0]; uu = (j + np.array([0, 1, 1, 0])[:, None, None]) * du; vv = np.stack([v[i], v[i], v[i + 1], v[i + 1]]); uvq = np.stack([uu, vv], -1).transpose(1, 2, 0, 3).reshape(-1, 2); w = nu * du; tr_ = []
        for v0 in (0., float(v[-1])): c_ = np.array((w * .5, v0 + (-1 if v0 == 0 else 1) * w * .12)); a_ = np.stack([(k + 1) * du, np.full(nu, v0)], 1); b_ = np.stack([k * du, np.full(nu, v0)], 1); tr_.append(np.stack([a_, b_, np.tile(c_, (nu, 1))] if v0 == 0 else [b_, a_, np.tile(c_, (nu, 1))], 1).reshape(-1, 2))
        me.uv_layers.new(name='UVMap').data.foreach_set('uv', np.concatenate([uvq, *tr_]).astype(np.float32).ravel())
    if signed_volume(me) < 0: me.flip_normals()
    me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.update(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def ramp(col, tone, dark=.40, light=1.36):
    """Telin dibi koyu, sırtı açık."""
    t = np.asarray(tone)[:, None]; col = np.asarray(col); lo = col * dark * (1.0, .92, .92); hi = clamp(col * light, 0, 1); return np.where(t < .5, lo + (col - lo) * t * 2, col + (hi - col) * (t * 2 - 1))
