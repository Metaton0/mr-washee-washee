"""Heykel çekirdeği (#191): işaretli uzaklık alanı (SDF) ile şekil kurar, OpenVDB ile yüzeye çevirir.

Koordinatlar iskeletin T-pozundadır (metre): x yan (karakterin solu +), f ÖN (Blender'da -Y), z yukarı.
Bir şekil = fn(x, f, z) -> uzaklık + sınır kutusu. Field bunları yumuşak birleştirir; yalnızca kutunun içi hesaplanır.
"""
import math
import numpy as np
import openvdb
import bpy

FAR = 9.0

def smin(a, b, k):
    if np.ndim(k) == 0 and k <= 0: return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25

def smax(a, b, k): return -smin(-a, -b, k)
def clamp(v, a=0., b=1.): return np.clip(v, a, b)
def sstep(a, b, v):
    t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t)

def wob(x, f, z, s=1., seed=0.):
    """Ucuz, pürüzsüz gürültü (-1..1)."""
    a = np.sin(x * 23 * s + seed * 1.7 + 1.3 * np.sin(z * 17 * s + seed)) * np.sin(z * 29 * s + seed * 2.3 + 1.1 * np.sin(f * 19 * s))
    b = np.sin(f * 31 * s + seed * .9 + 1.2 * np.sin(x * 13 * s)) * np.sin((x + z) * 21 * s + seed * 3.1)
    return .55 * a + .45 * b

def grain(x, f, z, n, seed=0):
    """Yönsüz değer gürültüsü (-1..1); n: metre başına hücre. wob çizgi çizgi iz bırakır, ince dokuda bunu kullan."""
    p = [np.asarray(v, np.float64) * n + 511.3 + 17.7 * seed for v in np.broadcast_arrays(x, f, z)]; i = [np.floor(v).astype(np.int64) for v in p]; t = [v - k for v, k in zip(p, i)]; t = [v * v * (3 - 2 * v) for v in t]; out = 0.
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                h = ((i[0] + a) * 374761393 + (i[1] + b) * 668265263 + (i[2] + c) * 1440662683 + seed * 974634777) & 0xffffffff; h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; h ^= h >> 16
                out = out + (h / 2147483647.5 - 1.) * (t[0] if a else 1 - t[0]) * (t[1] if b else 1 - t[1]) * (t[2] if c else 1 - t[2])
    return out

class Shape:
    """fn + kutu ((x0,f0,z0),(x1,f1,z1))."""
    def __init__(self, fn, lo, hi, parts=None, k=0.): self.fn, self.lo, self.hi, self.parts, self.k = fn, np.array(lo, float), np.array(hi, float), parts, k  # parts: zincir halkaları tek tek hesaplanır (hız)
    def grow(self, r):
        fn = self.fn; return Shape(lambda x, f, z: fn(x, f, z) - r, self.lo - r, self.hi + r)
    def warp(self, disp, pad=.01):
        """disp(x,f,z): yüzeyi dışa iten miktar (m)."""
        fn = self.fn; return Shape(lambda x, f, z: fn(x, f, z) - disp(x, f, z), self.lo - pad, self.hi + pad)
    def cut(self, *others, k=.004):
        fn = self.fn
        def g(x, f, z):
            d = fn(x, f, z)
            for o in others: d = smax(d, -(o.fn if isinstance(o, Shape) else o)(x, f, z), k)
            return d
        return Shape(g, self.lo, self.hi)
    def keep(self, *others, k=.004):
        fn = self.fn
        def g(x, f, z):
            d = fn(x, f, z)
            for o in others: d = smax(d, (o.fn if isinstance(o, Shape) else o)(x, f, z), k)
            return d
        return Shape(g, self.lo, self.hi)
    def shell(self, t):
        """Yüzeyin iki yanında t kalınlıkta kabuk."""
        fn = self.fn; return Shape(lambda x, f, z: np.abs(fn(x, f, z)) - t, self.lo - t, self.hi + t)

def V(*p): return np.array(p, float)

def ell(c, r, rot=None):
    c, r = V(*c), V(*r); m = r.min(); R = rot
    def fn(x, f, z):
        a, b, d = x - c[0], f - c[1], z - c[2]
        if R is not None: a, b, d = (R[0][0] * a + R[1][0] * b + R[2][0] * d, R[0][1] * a + R[1][1] * b + R[2][1] * d, R[0][2] * a + R[1][2] * b + R[2][2] * d)
        q = np.sqrt((a / r[0]) ** 2 + (b / r[1]) ** 2 + (d / r[2]) ** 2)
        g = np.sqrt((a / r[0] ** 2) ** 2 + (b / r[1] ** 2) ** 2 + (d / r[2] ** 2) ** 2)
        return q * (q - 1) / np.maximum(g, 1e-6)
    e = np.full(3, r.max()) if R is not None else r
    return Shape(fn, c - e, c + e)

def rot(axis, deg):
    """Sütunları yeni eksenler olan dönüş (x, f, z)."""
    a = np.array(axis, float); a /= np.linalg.norm(a); t = math.radians(deg); c, s = math.cos(t), math.sin(t); x, y, z = a
    return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s], [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s], [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]])

def cap(a, b, ra, rb=None, flat=None, ridge=0):
    """İki uçlu, incelen kapsül. flat=(normal, oran): o yönde ezilir. ridge: boyunca giden tel sayısı (saç)."""
    a, b = V(*a), V(*b); rb = ra if rb is None else rb; ab = b - a; L = max(ab @ ab, 1e-12)
    side = np.cross(ab / math.sqrt(L), flat[0]) if ridge else None
    def fn(x, f, z):
        px, pf, pz = x - a[0], f - a[1], z - a[2]
        t = clamp((px * ab[0] + pf * ab[1] + pz * ab[2]) / L)
        dx, df, dz = px - t * ab[0], pf - t * ab[1], pz - t * ab[2]
        if flat is not None:
            n, s = flat; q = dx * n[0] + df * n[1] + dz * n[2]; e = q * (1 / s - 1)
            dx, df, dz = dx + e * n[0], df + e * n[1], dz + e * n[2]
        r_ = ra + (rb - ra) * t; d = np.sqrt(dx * dx + df * df + dz * dz) - r_
        if ridge: d = d + r_ * .11 * (1 + np.cos((dx * side[0] + df * side[1] + dz * side[2]) / r_ * math.pi * ridge))
        return d * (flat[1] ** .5 if flat is not None else 1)
    r = max(ra, rb); return Shape(fn, np.minimum(a, b) - r, np.maximum(a, b) + r)

def tube(points, radii, k=0.):
    """Noktalar boyunca kapsül zinciri (tek şekil)."""
    if not hasattr(radii, '__len__'): radii = [radii] * len(points)
    cs = [cap(p, q, r, s) for p, q, r, s in zip(points, points[1:], radii, radii[1:])]
    def fn(x, f, z):
        d = cs[0].fn(x, f, z)
        for c in cs[1:]: d = smin(d, c.fn(x, f, z), k)
        return d
    return Shape(fn, np.min([c.lo for c in cs], 0), np.max([c.hi for c in cs], 0), cs, k)

def spline(points, n):
    """Catmull-Rom ile n noktaya yumuşatılmış yol."""
    A = np.array(points, float); out = []
    for v in np.linspace(0, 1, n):
        q = v * (len(A) - 1); i = min(int(q), len(A) - 2); w = q - i; p0, p1, p2, p3 = A[max(i - 1, 0)], A[i], A[i + 1], A[min(i + 2, len(A) - 1)]
        out.append(.5 * (2 * p1 + (p2 - p0) * w + (2 * p0 - 5 * p1 + 4 * p2 - p3) * w * w + (3 * p1 - p0 - 3 * p2 + p3) * w ** 3))
    return out

def union(shapes, k):
    def fn(x, f, z):
        d = shapes[0].fn(x, f, z)
        for s in shapes[1:]: d = smin(d, s.fn(x, f, z), k)
        return d
    return Shape(fn, np.min([s.lo for s in shapes], 0) - k * .25, np.max([s.hi for s in shapes], 0) + k * .25)

def rbox(c, h, r, R=None):
    c, h = V(*c), V(*h)
    def fn(x, f, z):
        a, b, d = x - c[0], f - c[1], z - c[2]
        if R is not None: a, b, d = (R[0][0] * a + R[1][0] * b + R[2][0] * d, R[0][1] * a + R[1][1] * b + R[2][1] * d, R[0][2] * a + R[1][2] * b + R[2][2] * d)
        a, b, d = np.abs(a) - h[0] + r, np.abs(b) - h[1] + r, np.abs(d) - h[2] + r
        return np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2 + np.maximum(d, 0) ** 2) + np.minimum(np.maximum(a, np.maximum(b, d)), 0) - r
    e = np.full(3, np.linalg.norm(h)) if R is not None else h
    return Shape(fn, c - e, c + e)

def ring(c, R, r, normal=(0, 0, 1), squash=1.):
    """Halka; squash: normal yönünde kesitin ezilmesi."""
    c = V(*c); n = V(*normal); n /= np.linalg.norm(n)
    def fn(x, f, z):
        a, b, d = x - c[0], f - c[1], z - c[2]; h = a * n[0] + b * n[1] + d * n[2]
        q = np.sqrt(np.maximum(a * a + b * b + d * d - h * h, 0)) - R
        return (np.sqrt(q * q + (h / squash) ** 2) - r) * min(1, squash)
    return Shape(fn, c - R - r, c + R + r)

class Loft:
    """z boyunca süper-elips kesitler: satır = (z, yarıçap_x, ön yarıçap, arka yarıçap, merkez_f). Gövde ve pantolon bununla kurulur."""
    def __init__(self, rows, p=2.3, cx=0.):
        self.t = np.array(sorted(rows), float); self.p, self.cx = p, cx
    def at(self, z, col):
        t = self.t; zz = np.clip(z, t[0, 0], t[-1, 0]); i = np.clip(np.searchsorted(t[:, 0], zz) - 1, 0, len(t) - 2)
        # Catmull-Rom: kesitler arası yumuşak geçer
        z0, z1 = t[i, 0], t[i + 1, 0]; u = (zz - z0) / (z1 - z0); v = t[:, col]
        a, b = v[i], v[i + 1]; m = np.gradient(v, t[:, 0]); ma, mb = m[i] * (z1 - z0), m[i + 1] * (z1 - z0)
        return (2 * u ** 3 - 3 * u ** 2 + 1) * a + (u ** 3 - 2 * u ** 2 + u) * ma + (-2 * u ** 3 + 3 * u ** 2) * b + (u ** 3 - u ** 2) * mb
    def shape(self, off=0., z0=None, z1=None, round_=.02):
        t = self.t; lo, hi = (t[0, 0] if z0 is None else z0), (t[-1, 0] if z1 is None else z1); p = self.p; cx = self.cx
        w = t[:, 1].max() + off
        def fn(x, f, z):
            rx, ra, rb, cf = (self.at(z, i).astype(np.float32) for i in (1, 2, 3, 4)); g = f - cf; rf = np.where(g > 0, ra, rb)
            a, b = np.abs(x - cx) / rx, np.abs(g) / rf
            q = (a ** p + b ** p) ** (1 / p); ln = np.sqrt((x - cx) ** 2 + g * g)
            d = np.where(q > 1e-4, ln * (1 - 1 / np.maximum(q, 1e-4)), -np.minimum(rx, rf)) - off
            return smax(d, np.maximum(lo - z, z - hi), round_)
        fa, fb = (t[:, 4] + t[:, 2]).max() + off, (t[:, 4] - t[:, 3]).min() - off
        return Shape(fn, (cx - w, fb, lo), (cx + w, fa, hi))

def poly(pts):
    """2B çokgenin (x, z) işaretli uzaklığı."""
    P = np.array(pts, float); P = P[np.linalg.norm(P - np.roll(P, 1, 0), axis=1) > 1e-7]; Q = np.roll(P, 1, 0)
    def fn(x, z):
        d = None; s = 1.
        for (ax, az), (bx, bz) in zip(P, Q):
            ex, ez = bx - ax, bz - az; wx, wz = x - ax, z - az; t = clamp((wx * ex + wz * ez) / (ex * ex + ez * ez))
            q = (wx - ex * t) ** 2 + (wz - ez * t) ** 2; d = q if d is None else np.minimum(d, q)
            c1, c2, c3 = z >= az, z < bz, ex * wz > ez * wx
            s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
        return s * np.sqrt(d)
    fn.lo, fn.hi = P.min(0), P.max(0); return fn

def panel(base, pts, off, t, front=True, mirror=False, k=.003, plane='xz'):
    """Taban yüzeyinin üstüne giydirilmiş düz kumaş parçası (yaka, cep, önlük): sınırı önden görünüşte çokgen."""
    P = poly(pts) if not callable(pts) else pts
    def fn(x, f, z):
        q = P(np.abs(x) if mirror else x, z) if plane == 'xz' else P(f, z)
        d = smax(np.abs(base.fn(x, f, z) - off) - t, q, k)
        if plane == 'xz': d = smax(d, -f if front else f, k)
        return d
    lo, hi = base.lo - off - t, base.hi + off + t
    if plane == 'xz':
        x0, x1 = P.lo[0], P.hi[0]
        if mirror: x0, x1 = -P.hi[0], P.hi[0]
        lo, hi = V(x0, lo[1], P.lo[1]) - .004, V(x1, hi[1], P.hi[1]) + .004
    else: lo, hi = V(lo[0], P.lo[0], P.lo[1]) - .004, V(hi[0], P.hi[0], P.hi[1]) + .004
    return Shape(fn, lo, hi)

class Field:
    """Izgara. mirror: yalnızca x>=0 hesaplanır, sonra aynalanır (şekiller sağ-sol aynı)."""
    def __init__(self, voxel, mirror=True): self.v, self.mirror, self.ops, self.late = voxel, mirror, [], []
    def add(self, s, k=0.): self.ops += [('+', q, max(k, s.k)) for q in (s.parts or [s])]; return self
    def sub(self, s, k=0.): self.ops += [('-', q, k) for q in (s.parts or [s])]; return self
    def push(self, disp, lo, hi): self.ops.append(('d', Shape(disp, lo, hi), 0)); return self
    def after(self, disp, lo, hi): self.late.append(Shape(disp, lo, hi)); return self  # aynalamadan sonra: tek yana ait dikiş, kapama
    def grid(self):
        v = self.v; solids = [(s, k) for o, s, k in self.ops if o == '+']
        lo = np.min([s.lo for s, k in solids], 0) - 4 * v; hi = np.max([s.hi for s, k in solids], 0) + 4 * v
        if self.mirror: lo[0] = -3.5 * v; hi[0] = max(hi[0], 4 * v)
        n = np.ceil((hi - lo) / v).astype(int) + 1; self.lo = lo
        ax = [(lo[i] + v * np.arange(n[i])).astype(np.float32) for i in range(3)]
        D = np.full(n, FAR, np.float32)
        for op, s, k in self.ops:
            m = k + 3.5 * v; a = np.clip(np.floor((s.lo - m - lo) / v).astype(int), 0, n); b = np.clip(np.ceil((s.hi + m - lo) / v).astype(int) + 1, 0, n)
            if (b <= a).any(): continue
            sl = tuple(slice(p, q) for p, q in zip(a, b)); x, f, z = np.meshgrid(*(ax[i][sl[i]] for i in range(3)), indexing='ij', sparse=True)
            e = np.asarray(s.fn(x, f, z), np.float32); cur = D[sl]
            if op == '+': D[sl] = smin(cur, e, k)
            elif op == '-': D[sl] = smax(cur, -e, k)
            else: D[sl] = np.where(cur < FAR * .5, cur - e, cur)
        return D
    def mesh(self):
        """(noktalar (x,f,z), dörtgenler, üçgenler)."""
        D = self.grid(); v = self.v; lo = self.lo.copy()
        if self.mirror:
            i0 = 4  # x = +0.5v: aynalı düzlem düğümlerin ortasında
            half = D[i0:]; D = np.concatenate([half[::-1], half], 0); lo[0] = -(half.shape[0] - .5) * v
        for s in self.late:
            a = np.clip(np.floor((s.lo - lo) / v).astype(int), 0, D.shape); b = np.clip(np.ceil((s.hi - lo) / v).astype(int) + 1, 0, D.shape); sl = tuple(slice(p, q) for p, q in zip(a, b))
            x, f, z = np.meshgrid(*((lo[i] + v * np.arange(a[i], b[i])).astype(np.float32) for i in range(3)), indexing='ij', sparse=True); D[sl] = np.where(D[sl] < FAR * .5, D[sl] - s.fn(x, f, z), D[sl])
        w = 3 * v; g = openvdb.FloatGrid(w); g.copyFromArray(np.clip(D, -w, w), tolerance=0.0)
        g.gridClass = openvdb.GridClass.LEVEL_SET
        P, T, Q = g.convertToPolygons(isovalue=0.0, adaptivity=0.0)
        return np.asarray(P, float) * v + lo, np.asarray(Q, int), np.asarray(T, int)

def to_object(name, field):
    P, Q, T = field.mesh()
    if len(P) == 0: raise RuntimeError(name + ': boş yüzey')
    P = P * V(1, -1, 1); me = bpy.data.meshes.new(name)
    faces = [tuple(q) for q in Q.tolist()] + [tuple(t) for t in T.tolist()]  # f -> -Y aynaladığı için VDB'nin sırası dışa bakar
    me.from_pydata(P.tolist(), [], faces); me.update()
    if me.polygons and signed_volume(me) < 0: me.flip_normals()
    me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def coords(me):
    a = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', a); a = a.reshape(-1, 3); return a[:, 0], -a[:, 1], a[:, 2]

def signed_volume(me):
    me.calc_loop_triangles(); n = len(me.loop_triangles); t = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get('vertices', t)
    a = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', a); p = a.reshape(-1, 3)[t.reshape(-1, 3)]
    return float((p[:, 0] * np.cross(p[:, 1], p[:, 2])).sum())
