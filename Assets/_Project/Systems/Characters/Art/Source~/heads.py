"""Yüzler, saçlar, gözlük ve başlıklar (#191). Her karakterin kemik yapısı ayrı sayılarla kurulur; hiçbiri gerçek bir kişiye benzetilmez.

Baş koordinatı: köken Head kemiği; f öne, z yukarı. Göz hizası z=.118, çene ucu ~0, tepe ~.25.
"""
import math
import numpy as np
from sculpt import *

FACE = dict(
    w=1., depth=1., jaw=.050, jaw_z=.030, chin=.020, chin_f=.092, chin_z=.010, cheek=.022, cheek_z=.070, cheek_f=.072, jowl=0., brow=.0085, brow_f=.096,
    eye_x=.0350, eye_z=.116, eye_f=.0765, eye_r=.0208, open_u=.0112, open_l=.0082, eye_w=.0208, tilt=0., lash=0.,
    nose_len=.040, nose_f=.126, nose_r=.0135, nose_w=.0115, bridge=.0075, hook=0., nose_z=.080,
    mouth_z=.046, mouth_f=.103, mouth_w=.024, smile=.004, lip_u=.0040, lip_l=.0050, ear=1., ear_out=0., neck=.046, neck_f=0., age=0., forehead=0., crown=0.,
    # #194: siluet ölçüleri; varsayılanları eski sonucu verir
    lobe=0., ear_z=0., jaw_sq=0., chin2=0., hollow=0., bone=0., arc=0., bag=0., nose_tip=0., cleft=0., scar=None, mole=None, brow_up=0.)

def head(p):
    """Baş ve boyun derisi. Dönüş: Field (yerel koordinat)."""
    P = dict(FACE); P.update(p); g = P.__getitem__; w = g('w'); F = Field(.0019)
    F.add(ell((0, -.004, .152 + g('crown') * .4), (.0800 * w, .0985 * g('depth'), .094 + g('crown'))))
    F.add(ell((0, .030, .092), (.0690 * w, .0720, .092)), .03)
    F.add(ell((0, .028, g('jaw_z') + .012), (g('jaw') * 1.16, .058, .040)), .035)
    F.add(ell((0, .066, g('jaw_z')), (g('jaw') * .74, .036, .028)), .025)
    F.add(ell((0, g('chin_f'), g('chin_z')), (g('chin'), .015, .0145)), .022)
    F.add(ell((0, .052, .168 + g('forehead')), (.062 * w, .044, .040)), .035)
    for s_, k_ in bulk(P): F.add(s_, k_)
    if g('hollow'): F.sub(ell((.071 * w, .060, .058), (.016, .034, .024)), .030 * g('hollow'))
    if g('jowl'): F.add(ell((g('jaw') * .66, .046, .036), (.024 + .013 * g('jowl'), .036, .026 + .004 * g('jowl'))), .035)
    F.add(ell((.040 * w, g('cheek_f'), g('cheek_z') + .006), (g('cheek'), g('cheek'), g('cheek') * .92)), .026)
    # göz çukuru, kaş kemiği
    ex, ez, ef, er = g('eye_x'), g('eye_z'), g('eye_f'), g('eye_r')
    F.sub(ell((ex + .001, .117, ez - .001), (.0280, .020, .0190)), .018)
    F.add(tube([(.010, g('brow_f') + .004, ez + .0245), (.030, g('brow_f') + .001, ez + .0305), (.054 * w, g('brow_f') - .022, ez + .0245)], [g('brow'), g('brow'), g('brow') * .7]), .016)
    # burun
    nz, nf, nr = g('nose_z'), g('nose_f'), g('nose_r')
    F.add(tube([(0, .094, ez + .010), (0, .098 + g('bridge') + g('hook'), ez - .008), (0, nf - .004, nz + .002)], [.0075, g('bridge') + .001, nr * .78], .01), .014)
    F.add(ell((0, nf, nz), (nr, nr * .98, nr * .88)), .010)
    F.add(ell((g('nose_w'), nf - .013, nz - .0025), (nr * .62, nr * .82, nr * .60)), .007)
    F.sub(ell((g('nose_w') * .72, nf - .008, nz - nr * .86), (.0034, .0060, .0040)), .003)
    if g('nose_tip'): F.add(ell((0, nf - .002, nz - nr * .62 - .010 * g('nose_tip')), (nr * .72, nr * .74, nr * .70 + .008 * g('nose_tip'))), .012)  # sarkık uç
    # göz kapakları: göz küresinin üstüne kabuk, badem kesik
    F.add(ell((ex, ef, ez), (er + .0036,) * 3), .006)
    up, lo_, ew, ti = g('open_u'), g('open_l'), g('eye_w'), g('tilt')
    def almond(x, f, z):
        a = (x - ex) / ew; s = np.maximum(1 - a * a, 0); b = z - ez - ti * (x - ex) - g('arc') * s
        top, bot = up * s ** .62, -lo_ * s ** .8
        return np.maximum(np.maximum((b - top), (bot - b)) * .8, ef + er * .25 - f)
    F.sub(Shape(almond, (ex - ew, ef + er * .25, ez - .02), (ex + ew, .2, ez + .02)), .0012)
    F.sub(ell((ex, ef, ez), (er + .0004,) * 3), .0008)
    lid = [(ex + ew * t * 1.12, 0, ez + ti * ew * t + (up + g('arc') + .0052) * max(0, 1 - (t * .92) ** 2) ** .6) for t in np.linspace(-1, 1, 9)]
    lid = [(x, ef + math.sqrt(max(1e-6, (er + .0040) ** 2 - (x - ex) ** 2 - (z - ez) ** 2)), z) for x, _, z in lid]
    F.sub(tube(lid, .0008), .0028)  # üst kapak kıvrımı
    # ağız
    mz, mf, mw, sm = g('mouth_z'), g('mouth_f'), g('mouth_w'), g('smile')
    F.add(ell((0, mf - .016, mz), (mw * 1.05, .020, .019)), .018)
    def line(dz=0., df=0.): return [(mw * t, mf - .019 * t * t + df, mz + sm * t * t + .0010 * math.exp(-(t / .22) ** 2) + dz * (1 - t ** 2.2)) for t in np.linspace(0, 1, 8)]
    F.add(tube(line(g('lip_u') * .82, .0002), [g('lip_u')] * 5 + [g('lip_u') * .72, g('lip_u') * .5, .0012]), .0035)
    F.add(tube(line(-g('lip_l') * .95, -.0004), [g('lip_l')] * 5 + [g('lip_l') * .72, g('lip_l') * .45, .0010]), .0035)
    F.sub(tube([(x, f + .0035, z) for x, f, z in line()], [.0013] * 8), .0010)
    F.sub(tube([(0, mf + .007, mz + .013), (0, mf + .010, mz + .021)], .0016), .006)  # dudak üstü oluk
    F.push(lambda x, f, z: -.0022 * np.exp(-(((np.abs(x) - mw - .003) / .0045) ** 2 + ((z - mz - sm) / .0055) ** 2)) * (f > .06), (-.05, .06, mz - .03), (.05, .13, mz + .03))
    if g('cleft'): F.sub(tube([(0, g('chin_f') + .016, g('chin_z') + .007), (0, g('chin_f') + .015, g('chin_z') - .007)], .0022 * g('cleft')), .006)
    if g('bag'): F.add(tube([(ex - .013, ef + .0160, ez - .0135), (ex + .002, ef + .0165, ez - .0185), (ex + .016, ef + .0115, ez - .0130)], .0040 * g('bag')), .007)
    # yaş: alın çizgisi, göz altı, gülme çizgisi
    a = g('age')
    def fold(x, f, z):
        t = clamp((mz + .020 - z) / .030); ax = np.abs(x); cx = nr + .008 + (mw + .004 - nr) * t ** .8
        return -(.0009 + .0022 * a) * np.exp(-((ax - cx) / .0032) ** 2) * sstep(-.1, .15, t) * sstep(1.08, .8, t) * (f > .06)
    F.push(fold, (-.06, .05, mz - .015), (.06, .13, mz + .03))
    if a:
        for i, zz in enumerate((.166, .178, .190)):
            F.sub(tube([(t * .046, .1005 - .028 * t * t - (zz - .16) * .30, zz + .0022 * math.sin(t * 5 + i)) for t in np.linspace(0, 1, 7)], [.0011 * a] * 6 + [.0003]), .005)
        F.add(tube([(ex - .012, ef + .0165, ez - .0125), (ex + .002, ef + .0168, ez - .0168), (ex + .015, ef + .0125, ez - .012)], .0030 * a), .006)
        for j in (-1, 0, 1): F.sub(tube([(ex + .0215, ef + .006, ez + j * .003), (ex + .033, ef - .006, ez + j * .009)], [.0010 * a, .0003]), .003)
    # kulak
    e = g('ear'); ox = .078 * w + g('ear_out') * .4
    R = rot((0, 0, 1), -20 - g('ear_out') * 900); c = V(ox, -.006, .100 + g('ear_z'))
    if g('lobe'): F.add(tube(spline([c + V(.006, -.008 * e, -.018 * e), c + V(.009, -.005 * e, -.030 * e - .008 * g('lobe')), c + V(.008, .000, -.032 * e - .020 * g('lobe'))], 7), [.0052 + .0005 * i * g('lobe') for i in range(7)], .003), .006)
    F.add(ell(c + V(.004, 0, 0), (.0075, .020 * e, .030 * e), R), .007)
    F.add(tube(spline([c + V(.002, .015 * e, -.006), c + V(.007, .0165 * e, .008 * e), c + V(.010, .012 * e, .022 * e), c + V(.013, -.001 * e, .0295 * e), c + V(.0145, -.014 * e, .024 * e), c + V(.0150, -.020 * e, .010 * e), c + V(.0125, -.0165 * e, -.007 * e), c + V(.0085, -.006 * e, -.020 * e), c + V(.005, .006 * e, -.028 * e)], 22), [.0030] * 14 + [.0032, .0034, .0036, .0039, .0043, .0047, .0050, .0050], .002), .0045)
    F.add(tube(spline([c + V(.010, .004 * e, .018 * e), c + V(.0125, -.008 * e, .012 * e), c + V(.0115, -.010 * e, -.002 * e), c + V(.008, -.001, -.012 * e)], 9), .0022), .004)
    F.sub(ell(c + V(.0130, .003, .000), (.0055, .0065 * e, .0100 * e), R), .004)
    # boyun
    n = g('neck'); nfw = g('neck_f')
    F.add(tube([(0, -.012 - nfw, -.150), (0, -.010 - nfw * .5, -.060), (0, -.008, .040)], [n * 1.12, n, n * 1.02], .02), .022)
    F.add(tube([(.044, -.022, .055), (.012, .034 - nfw, -.098)], [.008, .007]), .02)
    F.add(ell((0, n - .010 - nfw * .4, -.030), (.010, .010, .012)), .014 if g('jowl') < .5 else .03)
    return F, P

def face_paint(P, x, f, z, skin, lips, blush=.5, stubble=None, freckles=0., lash=.35):
    """Yüz boyası: tabaka tabaka renk (köşe başına). stubble=(renk, güç)."""
    g = P.__getitem__; ax = np.abs(x); c = np.tile(np.array(skin, float), (len(x), 1))
    def tint(m, col): c[:] = c * (1 - m[:, None]) + np.array(col) * m[:, None]
    def spot(px, pf, pz, r): return np.exp(-(((ax - px) ** 2 + (f - pf) ** 2 + (z - pz) ** 2) / r ** 2))
    rose = np.array(skin) * (1.04, .72, .66)
    warm = spot(.044, g('cheek_f') + .014, g('cheek_z') + .008, .024) + .9 * spot(0, g('nose_f'), g('nose_z'), .017) + .8 * spot(.088 * g('w'), -.006, .10, .034) + .35 * spot(0, g('chin_f'), g('chin_z'), .02)
    tint(clamp(warm * blush), rose)
    tint(.35 * spot(g('eye_x'), .105, g('eye_z') - .012, .016), np.array(skin) * (.86, .66, .66))
    if stubble:
        col, k = stubble; m = sstep(.070, .050, z - .35 * np.maximum(ax - .03, 0) - .012 * (ax < .02)) * sstep(-.030, -.004, z) * sstep(-.005, .030, f)
        m = np.maximum(m, sstep(.016, .004, np.abs(z - g('mouth_z') - .0165)) * sstep(.034, .022, ax) * (f > .08)); m *= (1 - .8 * sstep(.012, .004, np.hypot(ax * .45, z - g('mouth_z'))))
        tint(k * m * (.90 + .10 * wob(x, f, z, 9., 3)), col)
    if freckles:
        r = np.sin(ax * 910 + 3) * np.sin(z * 870 + 1) * np.sin((x + z) * 610); tint(freckles * sstep(.52, .72, r) * clamp(spot(.036, .09, .084, .024) + spot(0, .118, .092, .015)), np.array(skin) * (.80, .58, .46))
    mz, mw, sm = g('mouth_z'), g('mouth_w'), g('smile'); t = clamp(ax / mw)
    m = sstep(1.12, .88, np.abs(z - mz - sm * t * t) / (np.maximum(g('lip_u'), g('lip_l')) * 1.9 * np.sqrt(np.maximum(1 - t ** 3, 0)) + .0006)) * (ax < mw * 1.02) * (f > g('mouth_f') - .026)
    tint(m * .85, lips)
    tint(sstep(.0021, .0009, np.abs(z - mz - sm * t * t - .0010 * np.exp(-(t / .22) ** 2))) * (ax < mw * 1.04) * (f > g('mouth_f') - .026) * .7, (.24, .08, .07))
    ex, ez, ef, er = g('eye_x'), g('eye_z'), g('eye_f'), g('eye_r'); a = (ax - ex) / g('eye_w'); s = np.maximum(1 - a * a, 0); b = z - ez - g('tilt') * (ax - ex) - g('arc') * s
    near = np.sqrt((ax - ex) ** 2 + (f - ef) ** 2 + (z - ez) ** 2) < er + .0065
    tint(near * (f > ef) * (np.abs(a) < 1.02) * sstep(.0030, .0008, np.abs(b - g('open_u') * s ** .62 - .0005)) * clamp(lash + .35), (.10, .055, .045))
    tint(near * (f > ef) * (np.abs(a) < 1.05) * sstep(.0022, .0006, np.abs(b + g('open_l') * s ** .8)) * lash * .8, (.32, .15, .12))
    if g('scar'):  # yara izi: tek yanda, iki nokta arası
        (x0, z0), (x1, z1) = g('scar'); u = clamp(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2)); d = np.hypot(x - x0 - u * (x1 - x0), z - z0 - u * (z1 - z0))
        tint(sstep(.0062, .0030, d) * (f > .05) * .55, np.array(skin) * (1.06, .80, .76)); tint(sstep(.0026, .0012, d) * (f > .05) * .85, np.array(skin) * (.66, .34, .32))
    if g('mole'): tint(sstep(.0036, .0026, np.hypot(x - g('mole')[0], z - g('mole')[1])) * (f > .04), (.20, .11, .09))
    return clamp(c, 0, 1)

def eyeball(P, iris=(.33, .19, .10)):
    """Göz küresi + rengi (iris öne bakar)."""
    g = P.__getitem__; F = Field(.0012, mirror=False); c = V(g('eye_x'), g('eye_f'), g('eye_z')); r = g('eye_r')
    F.add(ell(c, (r, r, r))); F.add(ell(c + V(0, r * .52, 0), (r * .60,) * 3), .003)
    def paint(x, f, z):
        a = np.hypot(x - c[0], z - c[2]) / r; col = np.tile(np.array((.93, .90, .86)), (len(x), 1))
        def tint(m, k): col[:] = col * (1 - m[:, None]) + np.array(k) * m[:, None]
        front = f > c[1]
        tint(front * sstep(.60, .54, a), np.array(iris) * .45); tint(front * sstep(.52, .40, a), np.array(iris) * (1.15 + 0)); tint(front * sstep(.44, .20, a) * .35, np.array(iris) * 1.9)
        tint(front * sstep(.29, .25, a), (.035, .025, .025))
        tint(front * sstep(.135, .095, np.hypot(x - c[0] + .20 * r, z - c[2] - .22 * r) / r), (1, 1, 1))
        tint(front * sstep(c[2] + r * .30, c[2] + r * .62, z) * .35, (.45, .34, .32))  # kapağın gölgesi
        return col
    return F, paint, c

def eyelid(P):
    """Göz kırpınca inen kapak: açıkken üst kapağın içinde saklı yarım kabuk (Lid kemiği döndürür)."""
    g = P.__getitem__; c = V(g('eye_x'), g('eye_f'), g('eye_z')); r = g('eye_r'); F = Field(.0011, mirror=False)
    s = ell(c, (r + .0019,) * 3).cut(ell(c, (r + .0006,) * 3), k=.0004)
    F.add(s.keep(lambda x, f, z: -((z - c[2]) * .80 + (f - c[1]) * .02 - g('open_u') * .95), k=.0005)); return F, c

def bulk(P):
    """Siluete giren ek kütleler (#194): köşeli çene, gıdı, elmacık. [(şekil, yumuşaklık)]; x>=0 yarısı."""
    g = P.__getitem__; w = g('w'); out = []
    if g('jaw_sq'): out.append((rbox((0, .038, g('jaw_z') + .004), (g('jaw') * (1.02 + .16 * g('jaw_sq')), .052, .026 + .006 * g('jaw_sq')), .016), .020))
    if g('chin2'): out.append((ell((0, .050, -.012 - .010 * g('chin2')), (.044 + .016 * g('chin2'), .042, .020 + .010 * g('chin2'))), .022))
    if g('bone'): out.append((ell((.053 * w, .058, .088), (.017 + .005 * g('bone'), .020, .013)), .020))
    return out

def mass(P):
    """Yüzün ana kütlesi (bandana, bere, ter bandı bunun üstüne oturur)."""
    g = P.__getitem__; w = g('w')
    return union([ell((0, -.004, .152 + g('crown') * .4), (.0800 * w, .0985 * g('depth'), .094 + g('crown'))), ell((0, .030, .092), (.0690 * w, .0720, .092)), ell((0, .052, .168 + g('forehead')), (.062 * w, .046, .040)),
                  ell((0, .028, g('jaw_z') + .012), (g('jaw') * 1.16, .060, .040)), ell((0, .066, g('jaw_z')), (g('jaw') * .78, .038, .030)), ell((0, g('chin_f'), g('chin_z')), (g('chin'), .016, .0155)), ell((.040 * w, g('cheek_f'), g('cheek_z')), (g('cheek'),) * 3), ell((-.040 * w, g('cheek_f'), g('cheek_z')), (g('cheek'),) * 3)] + [s for s, _ in bulk(P)], .035)

def _smooth(table, z):
    """(z, değer) tablosundan taşmayan yumuşak eğri (PCHIP); uçlarda sabit."""
    a, b = (np.array(v, float) for v in zip(*sorted(table)))
    if len(a) == 1: return np.full_like(z, b[0])
    h, d = np.diff(a), np.diff(b) / np.diff(a); m = np.empty_like(b); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(a) - 1): m[i] = 0 if d[i - 1] * d[i] <= 0 else (h[i - 1] + h[i]) * 1.5 / ((2 * h[i] + h[i - 1]) / d[i - 1] + (h[i] + 2 * h[i - 1]) / d[i] ) 
    q = np.clip(z, a[0], a[-1]); i = np.clip(np.searchsorted(a, q) - 1, 0, len(a) - 2); u = (q - a[i]) / h[i]
    return (2 * u ** 3 - 3 * u ** 2 + 1) * b[i] + (u ** 3 - 2 * u ** 2 + u) * h[i] * m[i] + (3 * u ** 2 - 2 * u ** 3) * b[i + 1] + (u ** 3 - u ** 2) * h[i] * m[i + 1]

class Cage:
    """Kafa kafesi (#194): kurulmuş başı (deri, saç, şapka, gözlük birlikte) silueti veren tablolarla büker.

    z: [(eski yükseklik, yeni yükseklik)]; w: [(eski yükseklik, yeni yarı genişlik)]; f / b: öne / arkaya itme (m); sk: yüzün yana kayması (kırık burun, yamuk ağız).
    Göz küresi, kapak ve çevresi bükülmeden taşınır (göz yuvarlak kalır, kırpma çalışır). Tablo yoksa hiçbir şey değişmez.
    """
    def __init__(self, P, T):
        self.T = T; self.on = bool(T)
        if not T: return
        T = {**dict(z=[(0, 0)], w=[], f=[(0, 0)], b=[(0, 0)], sk=[(0, 0)], es=1., pw=1.5, smirk=0.), **T}; self.T = T; m = mass(P); zs = np.linspace(-.02, .262, 95); xs = np.linspace(0, .16, 161); fs = np.linspace(-.10, .11, 43)
        X, F_, Z = np.meshgrid(xs, fs, zs, indexing='ij'); ins = m.fn(X, F_, Z) < 0; hb = np.array([xs[np.nonzero(ins[:, :, i].any(1))[0][-1]] if ins[:, :, i].any() else 0 for i in range(len(zs))])
        nk = P['neck'] * 1.02 * sstep(.030, -.004, zs); self.zs, self.hb = zs, np.maximum(np.maximum(hb, nk), .030); self.P = P  # aşağıda boyun da sayılır
        self.rows = [(z, w / np.interp(z, zs, self.hb)) for z, w in T['w']]
        e = V(P['eye_x'], P['eye_f'], P['eye_z']); self.e = e; self.r = P['eye_r']; q = self._bend(*[np.array([v]) for v in e], sk=False); self.e2 = V(*[v[0] for v in q])
    def _bend(self, x, f, z, sk=True):
        T = self.T; ax = np.abs(x); low = sstep(-.075, -.012, z); dz = _smooth([(a, b - a) for a, b in T['z']], z) * low
        hb = np.interp(z, self.zs, self.hb); r = 1 + (_smooth(self.rows, z) - 1) * low if self.rows else np.ones_like(z)
        t = np.minimum(ax / hb, 1); nx = ax + (r - 1) * hb * t ** T['pw']
        nf = f + (_smooth(T['f'], z) * sstep(-.02, .070, f) - _smooth(T['b'], z) * sstep(.010, -.070, f)) * low
        nx = nx * np.where(x < 0, -1, 1); nz = z + dz
        if sk:
            nx = nx + _smooth(T['sk'], z) * sstep(.050, .100, f) * np.exp(-(x / .045) ** 2) * low
            if T['smirk']: nz = nz + T['smirk'] * np.clip(x / self.P['mouth_w'], -1.2, 1.2) * np.exp(-((z - self.P['mouth_z']) / .016) ** 2) * sstep(.050, .080, f)
        return nx, nf, nz
    def __call__(self, x, f, z, flat=False):
        """flat: gözlük; göz ekseni boyunca bütün halka bükülmeden kalır."""
        if not self.on: return x, f, z
        x, f, z = (np.asarray(v, float) for v in (x, f, z)); q = self._bend(x, f, z); s = np.where(x < 0, -1., 1.); dx, df, dz = np.abs(x) - self.e[0], f - self.e[1], z - self.e[2]; es = self.T['es']; r = self.r
        w = sstep(.050, .034, np.hypot(dx, dz)) * sstep(-.004, .008, df) if flat else sstep(r * 2.0, r * 1.28, np.sqrt(dx * dx + df * df + dz * dz))
        rigid = (s * (self.e2[0] + es * dx), self.e2[1] + es * df, self.e2[2] + es * dz); return tuple(a * (1 - w) + b * w for a, b in zip(q, rigid))
    def inverse(self, x, f, z, n=60):
        """Bükülmüş noktanın ilk yeri (ağırlık ve boya eski ölçülere göre hesaplanır)."""
        if not self.on: return x, f, z
        t = [np.asarray(v, float) for v in (x, f, z)]; p = [v.copy() for v in t]
        for _ in range(n): q = self(*p); p = [a + .6 * (b - c) for a, b, c in zip(p, t, q)]
        return tuple(p)

# ---- saç -------------------------------------------------------------------------------------------------
class Scalp:
    """Kafatası yüzeyi: az 0 ön, 90 karakterin solu, 180 ense; el 90 tepe, 0 kulak üstü."""
    def __init__(self, P, grow=.004): self.c = V(0, -.004, .140 + P['crown'] * .4); self.r = V(.0815 * P['w'], .1010 * P['depth'], .106 + P['crown']) + grow
    def at(self, az, el, lift=0.):
        a, e = math.radians(az), math.radians(el); d = V(math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e)); return self.c + self.r * d + d * lift
    def sag(self, off, phi, lift=0.):
        """Önden arkaya giden saç: off yana kayma (derece), phi 0 ön, 90 tepe, 180 arka."""
        o, p = math.radians(off), math.radians(phi); d = V(math.sin(o), math.cos(o) * math.cos(p), math.cos(o) * math.sin(p)); return self.c + self.r * d + d * lift
    def cover(self, hairline, thick=.006):
        """Saç tabanı: hairline(az derece) -> en alt el."""
        s = ell(self.c, self.r + thick); c = self.c
        def edge(x, f, z):
            az = np.degrees(np.arctan2(x, f - c[1])); el = np.degrees(np.arctan2(z - c[2], np.hypot(x, f - c[1]))); return (hairline(np.abs(az)) - el) * .0016
        return s.keep(edge, k=.004)

def line_of(points):
    """(az, el) tablosundan yumuşak saç çizgisi."""
    a, e = zip(*points); return lambda az: np.interp(az, a, e)

def lock(S, path, r0, r1, belly=1.25, n=7, k=.004, flat=.62, ridge=2.2, sag=False):
    """Kafa üstünde akan tutam: path = [(az, el, kalkma)], ortada dolgun, uçta sivri."""
    A = np.array(path, float); t = np.linspace(0, 1, len(A)); u = np.linspace(0, 1, n); q = [np.interp(u, t, A[:, i]) for i in range(3)]
    pts = [(S.sag if sag else S.at)(*v) for v in zip(*q)]; rad = [max(.0009, (r0 + (r1 - r0) * v) * (1 + (belly - 1) * math.sin(math.pi * min(1, v * 1.3)))) for v in u]
    cs = []
    for i in range(n - 1):
        m = (pts[i] + pts[i + 1]) / 2 - S.c; m = m / (np.linalg.norm(m) + 1e-9); cs.append(cap(pts[i], pts[i + 1], rad[i], rad[i + 1], (m, flat), ridge))
    def fn(x, f, z):
        d = cs[0].fn(x, f, z)
        for c in cs[1:]: d = smin(d, c.fn(x, f, z), k)
        return d
    return Shape(fn, np.min([c.lo for c in cs], 0) - .002, np.max([c.hi for c in cs], 0) + .002, cs, k)

def curl(c, r, axis, turns=1.4, th=.0045, grow=.35, seed=0):
    """Bukle: küçük sarmal."""
    axis = V(*axis); axis = axis / np.linalg.norm(axis); u = np.cross(axis, V(.3, .5, .81)); u /= np.linalg.norm(u); v = np.cross(axis, u); n = int(9 * turns)
    pts = [V(*c) + (u * math.cos(a + seed) + v * math.sin(a + seed)) * r * (1 - grow * a / (turns * 6.283)) + axis * r * .5 * a / 6.283 for a in np.linspace(0, turns * 6.283, n)]
    return tube(pts, [th * (1 - .5 * i / n) for i in range(n)], .002)

def strand(points, r0, r1, out=(0, 1, 0), belly=1.3, n=9, flat=.6, ridge=2.2, k=.004):
    """Kafadan bağımsız tutam (bıyık, uzun saç, perçem). out: basık yönün normali."""
    A = np.array(points, float); t = np.linspace(0, 1, len(A)); u = np.linspace(0, 1, n); pts = []
    for v in u:  # Catmull-Rom
        s = v * (len(A) - 1); i = min(int(s), len(A) - 2); w = s - i; p0, p1, p2, p3 = A[max(i - 1, 0)], A[i], A[i + 1], A[min(i + 2, len(A) - 1)]
        pts.append(.5 * (2 * p1 + (p2 - p0) * w + (2 * p0 - 5 * p1 + 4 * p2 - p3) * w * w + (3 * p1 - p0 - 3 * p2 + p3) * w ** 3))
    rad = [max(.0008, (r0 + (r1 - r0) * v) * (1 + (belly - 1) * math.sin(math.pi * min(1, v * 1.2)))) for v in u]; o = V(*out) / np.linalg.norm(out)
    cs = [cap(p, q, a, b, (o, flat), ridge) for p, q, a, b in zip(pts, pts[1:], rad, rad[1:])]
    def fn(x, f, z):
        d = cs[0].fn(x, f, z)
        for c in cs[1:]: d = smin(d, c.fn(x, f, z), k)
        return d
    return Shape(fn, np.min([c.lo for c in cs], 0) - .002, np.max([c.hi for c in cs], 0) + .002, cs, k)

def on_face(P, x, z, lift=.0):
    """Yüzün önünde (x, z) noktasındaki yüzey."""
    m = mass(P); ridge = tube([(.010, P['brow_f'] + .004, P['eye_z'] + .0245), (.030, P['brow_f'] + .001, P['eye_z'] + .0305), (.054 * P['w'], P['brow_f'] - .022, P['eye_z'] + .0245)], [P['brow']] * 3); f = np.linspace(.14, -.02, 321)
    d = smin(m.fn(np.full_like(f, x), f, np.full_like(f, z)), ridge.fn(np.full_like(f, abs(x)), f, np.full_like(f, z)), .016); i = int(np.argmax(d < 0)); return V(x, f[i] + lift, z)

def brows(P, th=.0050, arch=.004, inner=0., length=1., bushy=0.):
    """Kaşlar: iç uç, kemer, dış uç. inner > 0: çatık."""
    F = Field(.0010); ex, ez = P['eye_x'], P['eye_z'] + P['open_u'] + .0135 + P['brow_up']; L = .0015
    base = [on_face(P, ex - .023, ez - inner, L), on_face(P, ex - .012, ez + arch * .4 - inner * .4, L), on_face(P, ex, ez + arch, L), on_face(P, ex + .012, ez + arch * .8, L), on_face(P, ex + .012 + .012 * length, ez - .005, L)]
    F.add(strand(base, th * .85, th * .30, (.15, 1, .1), 1.35, 12, flat=.55, ridge=2))
    for i in range(int(7 * bushy)):
        t = i / (7 * bushy) * 3; k = min(int(t), 3); p = base[k] + (base[k + 1] - base[k]) * (t - k); F.add(strand([p, p + V(.005, .0040, .004), p + V(.012, .0020, .0050)], th * .5, .0008, flat=.7, ridge=0), .002)
    return F

def moustache(P, w=.040, th=.0085, curl_=.012, droop=.004):
    """Pala bıyık: ortadan iki yana, ucu yukarı kıvrık."""
    F = Field(.0013); z, f = P['mouth_z'] + .0145, P['mouth_f'] + .0085
    F.add(strand([(0, f, z), (w * .30, f + .001, z - droop * .6), (w * .66, f - .010, z - droop), (w * .95, f - .021, z + curl_ * .25), (w * 1.05, f - .025, z + curl_)], th, th * .22, (0, 1, .1), 1.25, 12, .72, 3))
    F.add(strand([(.002, f + .002, z + .003), (w * .28, f + .002, z + .0015), (w * .62, f - .008, z - .001)], th * .62, th * .2, (0, 1, .1), 1.2, 8, .8, 2), .003)
    return F

def walrus(P, w=.058, drop=.030, th=.0095, n=8, up=.020, lift=0.):
    """Ağzı örten gür bıyık: ortadan yelpaze gibi açılan kalın tutamlar."""
    F = Field(.0014); z, f = P['mouth_z'], P['mouth_f'] + lift; F.add(ell((w * .40, f - .004, z + .002), (w * .52, .013, up * .80)), .004)
    for i in range(n):
        t = i / (n - 1); F.add(strand([(.002 + w * .40 * t, f + .008 - .012 * t * t, z + up - .005 * t), (.005 + w * .72 * t, f + .0150 - .017 * t * t, z + up * .30 - .003 * t), (.006 + w * .92 * t, f + .0100 - .028 * t * t, z - drop * .55 + .002 * t), (.006 + w * t, f + .0030 - .036 * t * t, z - drop + .010 * t ** 2)], th, th * .50, (.35 * t, 1, .1), 1.15, 11, .72, 3), .0022)
    return F

def glasses(P, R=.0245, th=.0013, shape='round', dz=0., drop=0.):
    """Gözlük çerçevesi. Dönüş: (çerçeve, cam)."""
    ex, ez, ef = P['eye_x'] + .0015, P['eye_z'] - .001 + dz, P['eye_f'] + P['eye_r'] + .0125; F = Field(.0011)
    if shape == 'round': rim = [(ex + R * math.cos(a), ef - .10 * max(0, R * math.cos(a)), ez + R * .96 * math.sin(a)) for a in np.linspace(0, 6.2832, 33)]
    else:
        q = 5.; rim = []
        for a in np.linspace(0, 6.2832, 41):
            c, s = math.cos(a), math.sin(a); k = (abs(c) ** q + abs(s) ** q) ** (-1 / q); rim.append((ex + R * 1.04 * k * c, ef - .10 * max(0, R * k * c), ez + R * (.70 + .05 * c) * k * s))
    F.add(tube(rim, th)); y = max(p[2] for p in rim) if shape != 'round' else ez + R * .35; ix = min(p[0] for p in rim)
    F.add(tube([(ix + (.002 if shape == 'round' else .003), ef, ez + R * .30), (ix * .45, ef + .003, ez + R * .42), (0, ef + .004, ez + R * .44)], th))
    ox = max(p[0] for p in rim); w = .0835 * P['w'] + P['ear_out'] * .2
    F.add(tube([(ox - .001, ef - .003, ez + R * .25), (max(w, ox + .003), ef - .022, ez + R * .22), (w + .0025, .010, ez + .001), (w + .003, -.012, ez - .004), (w + .001, -.024, ez - .018)], th * 1.05), .001)
    G = Field(.0013); prism = poly([(p[0], p[2]) for p in rim[:-1]]); G.add(Shape(lambda x, f, z: smax(prism(x, z), np.abs(f - ef + .10 * np.maximum(x - ex, 0)) - .0007, .0006), (ex - R * 1.1, ef - .006, ez - R), (ex + R * 1.1, ef + .002, ez + R)))
    return F, G
