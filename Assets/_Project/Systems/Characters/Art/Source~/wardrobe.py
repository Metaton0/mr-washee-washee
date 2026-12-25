"""Kıyafetler (#191): 13 karakterin giysi parçaları ve boyaları. Renk/desen piksel başına hesaplanır (paint(x, f, z) -> rgb)."""
import math, random
import numpy as np
from sculpt import *
from people import hx, FACES
import cast, sys, weave
from bodies import *
from heads import strand

# ---- boyalar: (fonksiyon, doku türü, pürüzsüzlük) ----
def flat(c, weave='cotton', gloss=.16, vary=.03, seed=1.):
    c = np.array(c, float)
    def p(x, f, z): return np.clip(c * (1 + vary * wob(x, f, z, .8, seed))[:, None] + vary * .35 * wob(x, f, z, 4., seed + 2)[:, None], 0, 1)
    return p, weave, gloss
def mixc(a, b, m): return a * (1 - m[:, None]) + np.array(b, float) * m[:, None]
def stripes_at(v, period, width, soft=.0004): d = np.abs((v / period + .5) % 1 - .5) * period; return sstep(width / 2 + soft, width / 2 - soft, d)
def plaid(base, cols, scale, gloss=.12, weave='tweed', angle=0., cx=0.):
    fb = flat(base)[0]; ca, sa = math.cos(angle), math.sin(angle)
    def p(x, f, z):
        u = np.arctan2(x - cx, f - .02) * .10 if angle == 0 else (x - cx) * ca + z * sa; v = z if angle == 0 else -(x - cx) * sa + z * ca; c = fb(x, f, z)
        for col, per, w, o in cols: c = mixc(c, col, .55 * stripes_at(u + o * scale, per * scale, w * scale)); c = mixc(c, col, .55 * stripes_at(v + o * scale, per * scale, w * scale))
        return c
    return p, weave, gloss
def cap_plaid(base, cols, scale):
    fb = flat(base)[0]
    def p(x, f, z):
        c = fb(x, f, z)
        for col, per, w, o in cols: c = mixc(c, col, .5 * stripes_at(x + o * scale, per * scale, w * scale)); c = mixc(c, col, .5 * stripes_at(f * .85 + z * .5 + o * scale, per * scale, w * scale))
        return c
    return p, 'tweed', .10
def cells(u, v, s, seed=0):
    """Titrek ızgarada en yakın merkez: (du, dv, hücre rastgelesi)."""
    best = np.full(u.shape, 9.); du = np.zeros(u.shape); dv = np.zeros(u.shape); rr = np.zeros(u.shape); iu, iv = np.floor(u / s), np.floor(v / s)
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            i, j = iu + a, iv + b; h1 = np.modf(np.abs(np.sin(i * 127.1 + j * 311.7 + seed) * 43758.5))[0]; h2 = np.modf(np.abs(np.sin(i * 269.5 + j * 183.3 + seed) * 43758.5))[0]
            pu, pv = (i + .22 + .56 * h1) * s, (j + .22 + .56 * h2) * s; d = np.hypot(u - pu, v - pv); m = d < best
            best = np.where(m, d, best); du = np.where(m, u - pu, du); dv = np.where(m, v - pv, dv); rr = np.where(m, np.modf(h1 * 7.3 + h2 * 3.1)[0], rr)
    return du, dv, rr
def wrap(x, f, z): return np.arctan2(x, f - .045) * .19, z
def on_arm(x, z): return (np.abs(x) > .21) & (z > 1.25) | (np.abs(x) > .085) & (z > 1.425)  # omuz üstü de kol gibi sarar: desen uzamaz
REAL_Z = None  # kısa bacaklı kişide etek deseni ezilmesin: boya son yüksekliğe göre
def wrap_all(x, f, z): z_ = z if REAL_Z is None else REAL_Z(z); u, v = wrap(x, f, z_); a = on_arm(x, z); return np.where(a, x, u), np.where(a, np.arctan2(z - AX_Z, f - .062) * .065, v)
def floral(base, size=1., petal=hx('f1e3c6'), heart=hx('d8973a')):
    fb = flat(base, vary=.06)[0]
    def p(x, f, z):
        u, v = (q / size for q in wrap_all(x, f, z)); c = fb(x, f, z)
        du, dv, r = cells(u, v, .052, 3); t = np.arctan2(dv, du) + r * 6.28; d = np.hypot(du, dv); R = .0128 * (.82 + .3 * r); pet = R * (.62 + .38 * np.abs(np.cos(2.5 * t)))
        for k in (1.1, 3.3): lx, ly = du * np.cos(r * 6 + k) + dv * np.sin(r * 6 + k), -du * np.sin(r * 6 + k) + dv * np.cos(r * 6 + k); c = mixc(c, hx('3e5230'), .9 * sstep(1.1, .9, np.hypot((lx - .0165) / .0085, ly / .0036)))
        c = mixc(c, petal, sstep(1.05, .93, d / pet)); c = mixc(c, hx('e39a86'), .55 * sstep(.75, .35, d / pet)); c = mixc(c, heart, sstep(.0038, .0030, d))
        du, dv, r2 = cells(u + .02, v + .013, .031, 9); c2 = sstep(.0026, .0019, np.hypot(du, dv)) * (d > R * 1.5); return mixc(c, hx('dfc9a0'), c2 * .9)
    return p, 'cotton', .14
def dots(base, dot, s=.0185, r=.0036, uv=None):
    fb = flat(base)[0]
    def p(x, f, z):
        u, v = uv(x, f, z) if uv else (x, z); a = (np.floor(v / s) % 2) * .5; du = ((u / s + a) % 1 - .5) * s; dv = ((v / s) % 1 - .5) * s; return mixc(fb(x, f, z), dot, sstep(r + .0004, r - .0004, np.hypot(du, dv)))
    return p, 'cotton', .16
def bandana_paint(x, f, z):
    c = flat(hx('26252a'))[0](x, f, z); u, v = np.arctan2(x, f) * .10, z; du, dv, r = cells(u, v, .030, 5); d = np.hypot(du, dv); t = np.arctan2(dv, du)
    c = mixc(c, hx('8f8c90'), .9 * sstep(.0010, .0005, np.abs(d - .0075 - .0014 * np.cos(6 * t)))); c = mixc(c, hx('8f8c90'), .9 * sstep(.0030, .0024, d)); c = mixc(c, hx('17131a'), sstep(.0014, .0010, d)); du, dv, r = cells(u + .01, v, .013, 2); return mixc(c, hx('8f8c90'), .8 * sstep(.0013, .0009, np.hypot(du, dv)) * (d > .012))
def seamed(paint, lines, col=None, k=.45):
    """Dikiş çizgileri: lines = [fn(x,f,z) -> uzaklık (m)]; kesikli dikiş ya da koyu dikiş yeri."""
    p0, w, g = paint
    def p(x, f, z):
        c = p0(x, f, z)
        for ln in lines:
            m = sstep(.0014, .0007, np.abs(ln(x, f, z)))
            if col is None: c = c * (1 - k * m)[:, None]
            else: c = mixc(c, col, m * (np.sin((x + f * 1.3 + z) * 900) > -.45) * .75)
        return c
    return p, w, g
def denim(c, stitch=hx('c08a4a')):
    c = np.array(c)
    def p(x, f, z):
        fade = .22 * np.exp(-((z - .62) / .16) ** 2) * (f > .08) + .12 * np.exp(-((z - .30) / .12) ** 2) * (f > .07); b = flat(c, vary=.07)[0](x, f, z) * (1 + fade)[:, None]
        side = np.abs(np.abs(x) - .118) ; m = sstep(.0016, .0008, np.abs(f - .058)) * (np.abs(x) > .118); b = b * (1 - .35 * m)[:, None]; return np.clip(mixc(b, stitch, .8 * sstep(.0013, .0006, np.abs(f - .064)) * (np.abs(x) > .118) * (np.sin(z * 1100) > -.4)), 0, 1)
    return p, 'twill', .14

# ---- yardımcı ----
def surf(base, x, z, off=0., front=True):
    f = np.linspace(.42, -.32, 741) if front else np.linspace(-.32, .42, 741); d = base.fn(np.full_like(f, x), f, np.full_like(f, z)); i = int(np.argmax(d < 0)); return V(x, f[i] + (off if front else -off), z)
def buttons(base, pts, r, off=.002, front=True, t=.0030):
    F = Field(.0013, mirror=False)
    for x, z in pts: c = surf(base, x, z, off, front); F.add(ell(c, (r, t, r))); F.sub(ell(c + V(0, t * (1 if front else -1), 0), (r * .66, t * .5, r * .66)), .0006)
    return F
def fairisle(fig, base, blue, red, z0, z1):
    """Kazak deseni: iki sıra zikzak arasında baklava; kolda omuzdan aşağı aynı hizada sürer."""
    fb = flat(base, 'knit', .06, .06)[0]; sw = fig.b['sw']; q = .0068
    def p(x, f, z):
        c = fb(x, f, z); arm = np.abs(x) > sw + .030; u = np.where(arm, np.arctan2(z - AX_Z, f - .062) * .078, np.arctan2(x, f - .045) * .19); v = np.where(arm, z1 - (np.abs(x) - sw - .055) * 1.05, z); u = np.floor(u / q) * q + q / 2; h = (np.floor(v / q) * q + q / 2 - z0) / (z1 - z0); t = np.abs((u / .088) % 1 - .5) * 2
        c = mixc(c, blue, 1. * (np.abs(h - .13 - .22 * t) < .085)); c = mixc(c, blue, 1. * (np.abs(h - .87 + .22 * t) < .085) * (np.abs(h - .13 - .22 * t) >= .085)); return mixc(c, red, 1. * (np.abs(h - .5) * 2.4 + t < .62) + 1. * (np.abs(np.abs(h - .5) - .30) * 2.6 + (1 - t) < .34))
    return p, 'knit', .08
def sweater(fig, z0, cuff, off=.022, blouse=.017):
    """Bol kazak: gövde ve kol lastiğin üstünde şişer; ilmek ve lastik kabartmayla gelir."""
    F = upper(fig, off, z0, cuff + .004, .0024, .012, neck=1.488, v=.0030, thick=.0075, armoff=.013); w = (-1, -.4, z0 - .02), (1, .6, 1.7)
    F.push(lambda x, f, z: np.where(np.abs(x) < .34, blouse * np.exp(-((z - z0 - .088) / .036) ** 2) - .0050 * sstep(z0 + .054, z0 + .048, z), 0) + np.where((np.abs(x) > .30) & (z > 1.2), blouse * .8 * np.exp(-((np.abs(x) - cuff + .088) / .034) ** 2) - .0045 * sstep(cuff - .050, cuff - .044, np.abs(x)), 0), *w)
    F.relief = weave.knit(cuff=cuff - .047, hem=z0 + .051); return F
def rim(paths, r): F = Field(.0017); [F.add(tube(p, r), .001) for p in paths]; return F
CUFF = lambda fig: .568 + fig.ds + .012  # kol ağzı bileği örter
def open_v(top, bottom, half_top, p=1.): return lambda x, f, z: np.where(f > .02, half_top * clamp((z - bottom) / (top - bottom)) ** p - np.abs(x), -1.)

def upper(fig, off, z0, x1, folds=.0030, bell=0., neck=1.50, v=.0030, thick=.0045, vneck=None, extra=None, mirror=True, armoff=None, zc=1.06, k=.035):
    """Gövde + kol giysisi; ağızları içi boş görünür (kalınlık)."""
    ao = off * .8 if armoff is None else armoff; body = fig.coat if z0 < .95 else fig.torso; T, A = body(off, z0 - .03, neck + .06), fig.arm(ao, x1, bell); F = Field(v, mirror=mirror); F.add(T); F.add(A, k); f1, f2 = torso_folds(folds, zc), arm_folds(fig, folds * 1.25, x1 or 9)
    F.push(lambda x, f, z: f1(x, f, z) * (np.abs(x) < fig.b['sw']) + f2(np.abs(x), f, z), *WHOLE)
    if x1: A2 = fig.arm(ao - thick); F.sub(Shape(lambda x, f, z: smax(A2.fn(np.abs(x), f, z), x1 - .030 - np.abs(x), .002), V(x1 - .04, -.1, 1.3), V(x1 + .02, .2, 1.56)), .001)
    inner = body(off - thick, .72, 1.60)
    F.sub(Shape(lambda x, f, z: smax(inner.fn(x, f, z), z - z0 - .028, .002), V(-.4, -.4, z0 - .06), V(.4, .5, z0 + .04)), .001)
    F.sub(Shape(lambda x, f, z: smax(inner.fn(x, f, z), neck - .016 - z, .002), V(-.2, -.2, neck - .03), V(.2, .25, 1.62)), .001)
    F.sub(rbox((0, .05, neck + .10), (.112, .4, .10), .001), .002); F.sub(rbox((0, .05, z0 - .10), (.6, .6, .10), .001), .003)
    if vneck is not None: F.sub(Shape(lambda x, f, z: -np.maximum(vneck(x, f, z), -.05), V(-.2, 0, z0 - .02), V(.2, .5, 1.6)), .002)
    return F
def vest_shell(fig, off, t, z0, z1, hole, v=.0030):
    """Yelek kabuğu: gömleğin omzunu da sarar (alttaki kumaş dışarı taşmaz), kol evi oyulur."""
    F = Field(v, mirror=False); sw = fig.b['sw']; C2 = fig.coat(off + .003, .7, 1.6); F.add(fig.coat(off, z0, z1)); F.add(fig.arm(off - .002, sw + .05), .035); F.sub(union([fig.coat(off - t, .7, 1.6), fig.arm(off - .002 - t)], .035), .001)
    for q in (-1, 1): F.sub(ell((q * (sw + .004), .055, 1.430), hole), .006); F.sub(Shape(lambda x, f, z, q=q: smax(-C2.fn(x, f, z), sw - .030 - q * x, .004), *((V(sw - .04, -.4, 1.2), V(sw + .3, .5, 1.7)) if q > 0 else (V(-sw - .3, -.4, 1.2), V(-sw + .04, .5, 1.7)))), .004)
    return F
def collar(fig, off, points=.055, spread=.052, stand=.030, open_=0., v=.0020, wide=.072):
    """Gömlek yakası: boyun çevresi + iki sivri uç."""
    F = Field(v); T = fig.torso(0, 1.40, 1.60); z = 1.492
    F.add(Shape(lambda x, f, zz: smax(np.abs(T.fn(x, f, zz) - off - .012 * clamp((1.515 - zz) / .03)) - .0028, np.abs(zz - z - .012 + .16 * (f - .037)) - stand * .55, .003) if wide > .07 else smax(smax(np.abs(T.fn(x, f, zz) - off - .012 * clamp((1.515 - zz) / .03)) - .0028, np.abs(zz - z - .012 + .16 * (f - .037)) - stand * .55, .003), np.hypot(x, f - .035) - .064, .003), V(-.14, -.12, 1.44), V(.14, .18, 1.56)).keep(lambda x, f, zz: np.where(f > .05, .006 + open_ - np.abs(x), -1.), k=.002))
    F.add(panel(T, [(.003 + open_, 1.510), (.034 + open_ * .5, 1.522), (wide, 1.502), (min(spread + .012, wide), 1.500 - points * .4), (spread + .012, 1.492 - points * .55), (.020 + open_ + spread * .22, 1.492 - points)], off + .0085, .0027, mirror=True), .004); return F
def lapels(fig, off, pts, t=.0034): return Field(.0021).add(panel(fig.torso(0), pts, off + .0055, t, mirror=True, k=.0025))
def pant_leg(fig, rows, z0):
    """Düz paça: rows = [(z, yarıçap)]; bacak yolunu izler, diz ve baldır belli olmaz."""
    P = np.array(fig.leg_path)[::-1]; R = np.array(sorted(rows))
    def fn(x, f, z): zz = np.clip(z, z0, .95); return smax(np.hypot(x - np.interp(zz, P[:, 2], P[:, 0]), f - np.interp(zz, P[:, 2], P[:, 1])) - np.interp(zz, R[:, 0], R[:, 1]), np.maximum(z0 - z, z - .95), .004)
    r = R[:, 1].max(); return Shape(fn, V(-.01, -.12, z0), V(.121 + r, .20, .96))
def trousers(fig, off=.010, bell=.004, hem=.052, folds=.0040, top=1.03, crease=0., v=.0030, cuff=0., straight=None):
    st = fig.b['stack']; hem += .022 * (st > 0); F = Field(v); F.add(fig.torso(off, .855, top)); F.add(pant_leg(fig, straight, hem) if straight else fig.leg(off, hem, bell, True), .045); F.push(leg_folds(fig, folds, hem), (-.3, -.2, hem), (.3, .3, .95))
    if st: F.push(stack_folds(st, hem), (-.32, -.22, hem - .01), (.32, .34, hem + .36))
    if crease: F.push(lambda x, f, z: crease * np.exp(-((np.abs(x) - .113) / .0032) ** 2) * (f > .06) * sstep(.95, .85, z), (-.3, 0, hem), (.3, .3, .96))
    if cuff: F.push(lambda x, f, z: cuff * sstep(hem + .038, hem + .035, z), (-.3, -.2, hem), (.3, .3, hem + .05))
    F.sub((pant_leg(fig, [(a, b - .008) for a, b in straight], -.1) if straight else fig.leg(off - .010, -.1, bell, True)).keep(lambda x, f, z: z - hem - .035), .001)
    if fig.b['legs'] < 1 or fig.b['stance']: F.sub(Shape(lambda x, f, z: smax(np.abs(x) - .005, z - fig.b['crotch'], .012), V(-.03, -.4, 0), V(.03, .4, fig.b['crotch'] + .02)), .010)  # paçalar birbirine yapışmaz
    return F
def belt(fig, z=1.015, off=.014, h=.015, buckle=True):
    F = Field(.0022); F.add(fig.torso(off, z - h, z + h).cut(fig.torso(off - .006, z - .1, z + .1), k=.001)); B = Field(.0016); c = surf(fig.torso(off), 0, z)
    if buckle: B.add(rbox(c + V(0, .001, 0), (.022, .004, .017), .004)); B.sub(rbox(c + V(0, .004, 0), (.015, .006, .010), .002), .001); B.add(rbox(c + V(.004, .004, 0), (.013, .0018, .002), .001))
    return F, B
def pocket(base, pts, off, t=.0022, mirror=True, v=.0022): return Field(v, mirror=mirror).add(panel(base, pts, off, t, mirror=mirror, k=.003))
def rect(x0, x1, z0, z1, r=.006): return [(x0 + r, z0), (x1 - r, z0), (x1, z0 + r), (x1, z1), (x0, z1), (x0, z0 + r)]
def tie(fig, off, top=1.475, bottom=1.09, w=.030, knot=True):
    T = fig.torso(0); F = Field(.0018); F.add(panel(T, [(-.013, top - .02), (.013, top - .02), (w, bottom + .035), (0, bottom), (-w, bottom + .035)], off + .004, .0032, k=.003)); c = surf(T, 0, top - .008, off + .004)
    F.add(Shape(lambda x, f, z: smax(np.abs(x) - .013 - .30 * (z - top + .008), smax(np.abs(z - c[2]) - .015, np.abs(f - c[1]) - .0085, .004), .005), c - .03, c + .03), .003); F.push(lambda x, f, z: .0012 * np.sin(x * 260 + z * 40) * sstep(top - .09, top - .02, z), (-.04, 0, bottom), (.04, .4, top + .02)); return F
def ribs(F, lo, hi, axis, n, amp=.0011):
    """Lastikli örgü (bel, manşet)."""
    F.push((lambda x, f, z: amp * np.cos(np.arctan2(x, f - .045) * n)) if axis == 'z' else (lambda x, f, z: amp * np.cos(np.arctan2(z - AX_Z, f - .066) * n)), lo, hi); return F
def chain(fig, off, z_side, z_low, r, link, w=.075):
    """Boyun zinciri: halka halka."""
    T = fig.torso(0); F = Field(.0011); n = int(.24 / link)
    for i in range(n + 1):
        t = i / n; x = w * (1 - t) ** .85; z = z_side - (z_side - z_low) * (1 - (1 - t) ** 2.0); p = surf(T, x, z, off); q = (1, 0, .3) if i % 2 else (.2, 1, .2); F.add(ring(p, r, r * .38, q))
    return F

GOLD, SILVER = hx('c99b3f'), hx('b9bcc2')

def SKIN_OF(who): return (skin_paint(who, Fig(who)), 'skin', .30)
def skin_paint(who, fig):
    H = FACES[who]
    def skinp(x, f, z):
        skin = np.array(H['skin'], float); c = np.tile(skin, (len(x), 1)) * (1 + .03 * wob(x, f, z, 1.5, 2))[:, None]; J = joints(fig); ax = np.abs(x); red = np.zeros(len(x))
        for n in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'):
            for q in J[n][:2]: red += np.exp(-((ax - q[0]) ** 2 + (f - q[1]) ** 2 + (z - q[2] - .008) ** 2) / .010 ** 2)
            d = J[n][-1]; e = J[n][-2]; u = (d - e) / np.linalg.norm(d - e); nl = np.hypot(((ax - d[0]) * u[0] + (f - d[1]) * u[1] - .003) / .0085, ((ax - d[0]) * -u[1] + (f - d[1]) * u[0]) / .0068); c = mixc(c, np.clip(skin * (1.04, .92, .90) + .05, 0, 1), sstep(1.05, .9, nl) * (z > d[2] + .003)); red += .5 * np.exp(-((ax - d[0]) ** 2 + (f - d[1]) ** 2) / .010 ** 2)
        return np.clip(mixc(c, skin * (1.02, .76, .70), clamp(red * .45)), 0, 1)
    return skinp

def suit_of(who):
    """Kişinin kıyafeti. Yeni kişiler (cast.py) bir kalıbın parçalarını kendi bedeninde, kendi renkleriyle giyer."""
    global REAL_Z; b_ = BODY[who]; k_ = b_.get('legs', 1.); REAL_Z = None if k_ == 1 else (lambda z: reshape(dict(legs=k_, stance=0., arms=1., sw=.16), np.zeros_like(z), z)[1])
    if who not in cast.NEW: return template(who, who)
    tpl, drop = cast.WEAR[who]; fig, s = template(tpl, who); s.parts = [r for r in s.parts if r[0] not in drop]; w = sys.modules[__name__]; cast.extra(w, who, fig, s.put); mine = cast.paints(w, who)
    s.parts = [r[:2] + (mine.get(r[0], r[2]),) + r[3:6] for r in s.parts]; return fig, s

def template(name, who):
    fig = Fig(who); s = Suit(); P = s.put; T0 = fig.torso(0); sw, cuff = fig.b['sw'], CUFF(fig); SK = SKIN_OF(who)
    bare = {'employee': sw + .08, 'housewife': sw + .12, 'courier': sw + .07, 'gang_member': sw + .12}.get(name) if who not in cast.LONG_SLEEVE else None  # kolu açık olanlar
    def hands(): P('hand', hand_field(fig, bare), SK, 'hand' if bare is None else 'arm', 1700 if bare is None else 2500, 1.25)
    def chestskin(z0=1.30): P('chest', Field(.0030).add(fig.torso(.0005, z0, 1.535).keep(lambda x, f, z: np.maximum(np.abs(x) - .10, -.02 - f))), SK, 'upper', 700)
    def shoes(kind, c, sole, lace=None, gloss=.45):
        if who in cast.SHOES: kind, c, sole, lace, gloss = cast.SHOES[who]
        F, S, L = shoe(fig, kind); P('shoe', F, flat(c, 'leather', gloss, .06), 'foot', 1150); P('sole', S, flat(sole, 'none', .2), 'foot', 420)
        if L is not None: P('lace', L, flat(lace or tuple(np.array(c) * .7), 'none', .15), 'foot', 420)
    def btn(base, pts, r, c, off=.002, gloss=.4, front=True, tri=70): P('dugme', buttons(base, pts, r, off, front), flat(c, 'none', gloss, 0), 'upper', tri * len(pts))
    def sleeve_btn(off, c, n=2, gloss=.7):
        F = Field(.0013)
        for i in range(n): F.add(ell((cuff - .022 - i * .020, .082, AX_Z - .040 * fig.b['arm'] ** .4 - off), (.0062, .0062, .003)))
        P('kolduğme', F, flat(c, 'none', gloss, 0), 'upper', 90 * n)
    def rolled(x1, off, c, weave='cotton'):
        F = Field(.0024); A = fig.arm(off + .0045); F.add(Shape(lambda x, f, z: smax(np.abs(A.fn(x, f, z)) - .0048, np.abs(x - x1) - .019, .006), V(x1 - .03, -.05, 1.33), V(x1 + .03, .17, 1.54))); F.push(lambda x, f, z: .0016 * np.sin((x + .15 * (f - .06)) * 420), (0, -.1, 1.3), (1, .2, 1.6)); P('kıvrık', F, flat(np.array(c) * 1.06, weave), 'upper', 700)

    if name in ('employee',):
        tee = hx('d8cbbc'); P('tişört', upper(fig, .011, .925, sw + .125, .0034, .012, neck=1.488), flat(tee), 'upper', 2800); rolled(sw + .120, .012, tee)
        F = Field(.0019); F.add(ring((0, .040, 1.489), fig.loft.at(np.array([1.489]), 1)[0] + .006, .0052, (0, .16, 1), 1.5)); P('yaka', F, flat(tee), 'upper', 260); chestskin(1.42); hands()
        P('kot', trousers(fig, .011, .006, .060, .0044, cuff=.004), denim(hx('3f5878')), 'legs', 2800); shoes('sneaker', hx('9c9187'), hx('e0d6c6'), hx('ece3d3'), .18)
        O = 'OUTFIT'; hw = fig.b['hip']; body = union([fig.torso(.017, 1.04, 1.60), Loft([(.55, .222 * hw, .235, .225, .05), (.70, .212 * hw, .220, .215, .05), (.86, .196 * hw, .124 * hw + .024, .190, .048), (.98, .176 * hw, .108 * hw + .024, .165, .047), (1.10, .152 * hw, .100 * hw + .018, .135, .047)], 2.4).shape(0, .55, 1.12, .004)], .035).warp(lambda x, f, z: .0060 * np.sin(np.abs(x) * 46 + 1.2 + z * 4) * sstep(.98, .64, z))
        bib = [(.094, 1.345), (.102, 1.28), (.126, 1.18), (.158, 1.11), (.182 * hw, 1.04), (.200 * hw, .90), (.226 * hw, .635), (.219 * hw, .612), (0, .604)]
        A = Field(.0026); poly_ = [(-x, z) for x, z in bib[::-1]] + bib; A.add(panel(body, poly_, .002, .0032, k=.004)); w0 = body.grow(.002)
        A.add(Shape(lambda x, f, z: smax(smax(np.abs(w0.fn(x, f, z)) - .0032, np.abs(z - 1.075) - .011, .003), f - .02, .003), V(-.34, -.3, 1.05), V(.34, .1, 1.10)), .002)
        A.push(lambda x, f, z: .0008 * wob(x, f, z, 1.1), (-.3, 0, .6), (.3, .4, 1.05)); P('onluk', A, seamed(flat((.90, .90, .90)), [lambda x, f, z: z - .624, lambda x, f, z: z - 1.333]), 'apron', 2600, 1.1)
        P('onlukcep', pocket(body, rect(.052, .186, .775, .960, .016), .0072, .0030), seamed(flat((.87, .87, .87)), [lambda x, f, z: z - .944, lambda x, f, z: z - .784, lambda x, f, z: np.abs(np.abs(x) - .119) - .058]), 'apron', 620)
        St = Field(.0021); St.add(panel(union([fig.torso(.017, .9, 1.6), cap((0, .05, 1.40), (sw, .058, 1.42), .066, .070)], .03), [(.058, 1.302), (.094, 1.302), (.084, 1.53), (.050, 1.53)], .0045, .0034, mirror=True)); St.add(ring((0, .030, 1.497), .070, .0085, (0, .22, 1), .45).keep(lambda x, f, z: f - .055), .004); P('askı', St, flat((.90, .90, .90)), 'upper', 700)
        Bk = Field(.0016); c = surf(fig.torso(.017), .076, 1.322, .009); Bk.add(ell(c, (.0092, .0044, .0092))); Bk.sub(ell(c + V(0, .005, 0), (.0058, .0024, .0058)), .0006); P('toka', Bk, flat(GOLD, 'none', .72, 0), 'upper', 300)
        Bw = Field(.0021); c = surf(fig.torso(.017), 0, 1.075, .006, False); Bw.add(ell(c, (.012, .009, .012)))
        Bw.add(strand2(c, [(.0, 0, 0), (.035, -.014, .022), (.062, -.012, .006), (.034, -.008, -.010), (.002, 0, 0)], .0095, .010)); Bw.add(strand2(c, [(0, 0, 0), (.018, -.010, -.05), (.026, -.006, -.13)], .010, .011)); P('fiyonk', Bw, flat((.90, .90, .90)), 'hips', 700)
        for q in ('onluk', 'onlukcep', 'askı', 'fiyonk'):
            for i, r in enumerate(s.parts):
                if r[0] == q: s.parts[i] = (r[0], r[1], r[2], r[3], r[4], r[5], O)

    if name in ('retired_uncle', 'suit_clerk', 'gang_leader', 'glutton', 'old_man'):
        C = {'retired_uncle': dict(coat=hx('6e4e34'), shirt=hx('ece0c8'), pants=hx('4b3329'), shoe=hx('54291c'), btn=hx('7a4a2a'), off=.020, z0=.800, v=(1.50, 1.165, .088)),
             'suit_clerk': dict(coat=hx('5b5d62'), shirt=hx('e4ddd0'), pants=hx('54565b'), shoe=hx('26231f'), btn=hx('35343a'), off=.017, z0=.800, v=(1.50, 1.150, .060)),
             'gang_leader': dict(coat=hx('641c2e'), shirt=hx('231d22'), pants=hx('5e1a2b'), shoe=hx('dcd1bf'), btn=GOLD, off=.021, z0=.790, v=(1.50, 1.215, .082)),
             'glutton': dict(coat=hx('b08f66'), shirt=hx('e9dcc6'), pants=hx('51342a'), shoe=hx('4a2c1c'), btn=hx('6a4c30'), off=.020, z0=.870, v=(1.52, .60, .135)),
             'old_man': dict(coat=hx('63432f'), shirt=hx('d6c8b0'), pants=hx('5b5047'), shoe=hx('4c3a2d'), btn=hx('7a5232'), off=.024, z0=.800, v=(1.52, .66, .095))}[name]
        off = C['off']; W = {'retired_uncle': 'tweed', 'suit_clerk': 'twill', 'gang_leader': 'twill', 'glutton': 'cotton', 'old_man': 'tweed'}[name]; vt, vb, vh = C['v']; op = open_v(vt, vb, vh, .85 if name not in ('glutton', 'old_man') else .55)
        coat = upper(fig, off, C['z0'], cuff - .012, .0032 if name != 'old_man' else .0050, .004 if name != 'old_man' else .012, neck=1.478, vneck=op, armoff=.009 if name != 'old_man' else .013, zc=1.10)
        if name == 'retired_uncle' or name == 'suit_clerk': coat.after(lambda x, f, z: -.0030 * np.exp(-((x - .006) / .0022) ** 2) * (f > 0) * (z < vb + .01) , (-.02, 0, .78), (.03, .4, vb + .03))
        if name == 'gang_leader': coat.after(lambda x, f, z: -.0036 * np.exp(-((x + .014) / .0024) ** 2) * (f > 0) * (z < vb + .02), (-.04, 0, .78), (.02, .4, vb + .06))
        coat.push(lambda x, f, z: -.0022 * np.exp(-(x / .0022) ** 2) * (f < 0), (-.012, -.4, .78), (.012, 0, 1.47))  # sırt dikişi
        seams = [lambda x, f, z: x + (f > 0) * 9]; skin_ = seamed(flat(C['coat'], W, .12 if W != 'twill' else .20, .08), seams)
        if name == 'old_man': coat.relief = weave.cord(); skin_ = seamed(skin_, [lambda x, f, z: z - C['z0'] - .016, lambda x, f, z: np.where(f > .04, np.abs(x) - vh * clamp((z - vb) / (vt - vb)) ** .55 - .014, 9.), lambda x, f, z: np.abs(x) - cuff + .032], hx('b98f58'))
        P('ceket', coat, skin_, 'upper', 4600)
        T1 = fig.coat(off)
        if name not in ('glutton',):
            top = {'retired_uncle': [(.050, 1.500), (.082, 1.485), (.112, 1.400), (.082, 1.378), (.098, 1.352), (.060, 1.235), (.010, vb - .004), (.004, vb + .010), (.040, 1.33)], 'suit_clerk': [(.046, 1.500), (.074, 1.487), (.098, 1.405), (.073, 1.388), (.088, 1.366), (.052, 1.235), (.010, vb - .004), (.004, vb + .010), (.036, 1.33)],
                   'gang_leader': [(.064, 1.500), (.098, 1.488), (.128, 1.418), (.104, 1.392), (.152, 1.405), (.098, 1.270), (.030, vb - .010), (.010, vb + .004), (.052, 1.36)], 'old_man': [(.066, 1.500), (.095, 1.487), (.118, 1.385), (.086, 1.365), (.104, 1.335), (.088, 1.23), (.070, 1.16), (.062, 1.22), (.074, 1.35)]}[name]
            P('yaka', lapels(fig, off, top), flat(np.array(C['coat']) * (1.08 if name != 'gang_leader' else 1.12), W, .14, .06), 'upper', 800)
        cl = Field(.0023); T = fig.torso(0, 1.36, 1.60); cl.add(Shape(lambda x, f, z: smax(np.abs(T.fn(x, f, z) - off + .002 - .012 * clamp((1.50 - z) / .04)) - .0040, np.maximum(z - 1.531 + .24 * (f - .037), 1.468 + .05 * (f - .037) - z), .004), V(-.19, -.19, 1.42), V(.19, .12, 1.58)).keep(lambda x, f, z: f - .075 - .15 * np.abs(x))); P('cekyaka', cl, flat(np.array(C['coat']) * 1.06, W, .12, .06), 'upper', 520)
        cu = Field(.0024); A = fig.arm(.0055); cu.add(A.keep(lambda x, f, z: np.abs(x - cuff + .006) - .019).cut(fig.arm(.001), k=.001)); P('manşet', cu, flat(C['shirt']), 'upper', 420)
        if name != 'glutton': 
            sh = Field(.0030); sh.add(fig.torso(.009, 1.0, 1.500).keep(lambda x, f, z: np.maximum(np.abs(x) - (np.minimum(.125, .050 + .8 * np.maximum(1.5 - z, 0)) if name == 'suit_clerk' else .125), .0 - f))); sh.push(lambda x, f, z: .0016 * np.sin(z * 90 + np.abs(x) * 60) * (np.abs(x) > .012), (-.13, 0, 1.0), (.13, .4, 1.5)); P('gömlek', sh, flat(C['shirt'], 'cotton', .2), 'upper', 900)
        else:
            po = Field(.0030); po.add(fig.torso(.010, .93, 1.500).keep(lambda x, f, z: -.03 - f)); po.push(lambda x, f, z: torso_folds(.0026, 1.02)(x, f, z) - .0025 * np.exp(-((np.abs(x) - .018) / .0018) ** 2) * (z > 1.30), (-.3, 0, .9), (.3, .5, 1.5)); P('polo', po, flat(C['shirt'], 'cotton', .12), 'upper', 1900); btn(fig.torso(.010), [(0, 1.44), (0, 1.40), (0, 1.36)], .0052, hx('d9cbb0'))
        P('gömlekyaka', collar(fig, .010, *((.050, .038) if name in ('suit_clerk', 'retired_uncle') else (.058, .054)), open_=.012 if name in ('glutton', 'gang_leader', 'old_man') else 0, wide=.054 if name == 'suit_clerk' else .072), flat(C['shirt'], 'cotton', .2), 'upper', 700)
        if name in ('glutton', 'gang_leader', 'old_man'): chestskin(1.40)
        if name == 'retired_uncle':
            P('kravat', tie(fig, .010, w=.044, bottom=1.075), plaid(hx('8a3f2a'), [(hx('3c241c'), 1, .24, 0), (hx('d9b98a'), 1, .05, .3)], .026, .25, 'twill', math.pi / 4), 'upper', 420); btn(T1, [(.006, 1.130), (.006, 1.020)], .0145, C['btn'], gloss=.4); sleeve_btn(.012, C['btn'])
            P('mendil', Field(.0017, mirror=False).add(panel(fig.torso(0), [(.094, 1.313), (.130, 1.313), (.128, 1.330), (.113, 1.345), (.097, 1.331)], off + .004, .0035)), flat(hx('ece6da')), 'upper', 160)
        if name == 'suit_clerk': P('kravat', tie(fig, .010, w=.026, bottom=1.142), flat(hx('a3222b'), 'twill', .32), 'upper', 420); btn(T1, [(.006, 1.115), (.006, 1.010)], .0145 if who == 'suit_clerk' else .0165, C['btn'], tri=130); sleeve_btn(.012, C['btn'], 3, .4); P('mendil', Field(.0017, mirror=False).add(panel(fig.torso(0), rect(.082, .112, 1.318, 1.331, .002), off + .004, .003)), flat(hx('ece6da')), 'upper', 80)
        if name == 'gang_leader': btn(T1, [(.010, 1.165), (.010, 1.070), (.010, .975)], .0170, hx('7a2438'), gloss=.35, tri=130); sleeve_btn(.012, hx('7a2438'), 3, .4); P('zincir', chain(fig, .013, 1.468, 1.372, .0062, .0088, .060), flat(GOLD, 'none', .8, 0), 'upper', 1500); P('mendil', Field(.0017, mirror=False).add(panel(fig.torso(0), [(.120, 1.298), (.156, 1.298), (.154, 1.316), (.139, 1.331), (.123, 1.317)], off + .004, .0035)), flat(hx('ece4d2'), 'none', .14), 'upper', 160)
        zc = {'glutton': 1.0, 'old_man': .985}.get(name, .985); xx = .085 * fig.b['waist'] ** .8
        if name == 'old_man':
            ve = Field(.0030); ve.add(fig.torso(.015, .965, 1.475).keep(lambda x, f, z: np.maximum(np.abs(x) - .150, -.01 - f)).keep(open_v(1.50, 1.300, .062, .9), k=.002)); ve.push(lambda x, f, z: .0011 * np.cos(x * 420) * np.sin(z * 380) + .0022 * np.exp(-((x) / .010) ** 2) - .002 * np.exp(-((x - .011) / .0016) ** 2), (-.2, 0, .95), (.2, .4, 1.48)); ve.mirror = False; P('kravat', tie(fig, .0125, w=.036, bottom=1.245), flat(hx('8c3d28'), 'twill', .2), 'upper', 420); ve.relief = weave.knit(arm=lambda x, f, z: np.zeros_like(x, bool), amp=.0021, w=.0165, h=.0125); P('yelek', ve, flat(hx('6f6238'), 'knit', .08, .06), 'upper', 1500); btn(fig.torso(.016), [(0, 1.27), (0, 1.20), (0, 1.13), (0, 1.06)], .0085, hx('5a3a22'))
            pt = Field(.0024); A = fig.arm(.0175); pt.add(Shape(lambda x, f, z: smax(np.abs(A.fn(x, f, z)) - .0030, (np.hypot((x - sw - .185) / .048, (z - AX_Z) / .034) - 1) * .034, .002), V(sw + .12, -.08, 1.36), V(sw + .25, .05, 1.50)).keep(lambda x, f, z: f - .045)); P('yama', pt, seamed(flat(hx('a5713f'), 'leather', .25), [lambda x, f, z: (np.hypot((np.abs(x) - sw - .185) / .048, (z - AX_Z) / .034) - .87) * .034], hx('e8d2a4')), 'upper', 420); btn(T1, [(.098, 1.10), (.104, .99)], .0110, C['btn'])
        if name == 'glutton':
            for zz in (0,): btn(T1, [(.150, 1.27), (.150, 1.17), (.150, 1.07), (.146, .97)], .0085, C['btn'])
            xc = .150 * fig.b['waist'] ** .75; bp = pocket(T1, rect(xc * .72, xc * 1.28, .915, 1.035, .014), .0060, .0060); bp.add(panel(T1, [(xc * .69, 1.052), (xc * 1.31, 1.052), (xc * 1.31, 1.020), (xc, 1.004), (xc * .69, 1.020)], .0125, .0034, mirror=True, k=.003), .001); P('bel', bp, seamed(flat(np.array(C['coat']) * 1.04, 'cotton', .12, .07), [lambda x, f, z: z - .925, lambda x, f, z: z - 1.043], hx('d9bd92')), 'upper', 900)
            cl2 = Field(.0024); cl2.add(panel(union([T1, fig.torso(off)], .02), [(.070, 1.500), (.104, 1.492), (.158, 1.418), (.128, 1.372), (.088, 1.402)], .006, .0042, mirror=True, k=.003)); P('cekyaka', cl2, seamed(flat(np.array(C['coat']) * 1.08, 'cotton', .12, .06), [lambda x, f, z: z - 1.383 - .35 * (np.abs(x) - .128)], hx('d9bd92')), 'upper', 520)
        elif name == 'old_man': q_ = pocket(T1, rect(xx * .92, xx * 1.86, .845, .985, .018), .0060, .0050); q_.relief = weave.cord(); P('kapak', q_, seamed(flat(np.array(C['coat']) * 1.04, W, .12), [lambda x, f, z: z - .972, lambda x, f, z: z - .856], hx('b98f58')), 'upper', 420)
        else: P('kapak', pocket(T1, [(xx * .62, zc), (xx * 1.42, zc - .006), (xx * 1.42, zc - .040), (xx * .64, zc - .034)], .0045, .0030), flat(np.array(C['coat']) * 1.05, W, .12), 'upper', 340)
        P('pantolon', trousers(fig, .012, .004, .066, .0016, crease=.0030, straight=[(.045, .1180), (.30, .1100), (.55, .1040), (.75, .1050), (.95, .1080)]) if who == 'office_woman' else trousers(fig, .012 if name != 'old_man' else .020, {'old_man': .012, 'glutton': .008}.get(name, .003), .050, {'old_man': .0075, 'retired_uncle': .0075}.get(name, .0034), crease=.0032 if name in ('retired_uncle', 'suit_clerk', 'gang_leader') else 0), flat(C['pants'], 'twill' if name != 'old_man' else 'tweed', .14, .06), 'legs', 2700)
        if name == 'glutton': a, b = belt(fig, .955, .016, .014); P('kemer', a, flat(hx('3a2416'), 'leather', .4), 'upper', 300); P('toka', b, flat(GOLD, 'none', .7, 0), 'upper', 260)
        shoes('dress' if name != 'old_man' else 'boot', C['shoe'], hx('2a1a12') if name != 'gang_leader' else hx('3a2a22'), None if name != 'gang_leader' else hx('d9d2c4'), .55 if name != 'old_man' else .25); hands()

    if name == 'student':
        kn = hx('c6b498'); F = sweater(fig, .935 if who == 'student' else .915, cuff); P('kazak', F, fairisle(fig, kn, hx('566070'), hx('8c3f37'), 1.180, 1.352), 'upper', 3800)
        R = Field(.0020); R.add(ring((0, .040, 1.494), fig.loft.at(np.array([1.494]), 1)[0] + .010, .0085, (0, .18, 1), 1.3)); R.relief = lambda x, f, z: weave.rib(np.arctan2(x, f - .04) * .075, .0105, .0022); R.relief.top = .0022; P('yaka', R, flat(np.array(kn) * .97, 'knit', .06), 'upper', 420); hands()
        P('kot', trousers(fig, .010, .004, .062, .0046, cuff=.0035), denim(hx('3c5474')), 'legs', 2700); shoes('sneaker', hx('6f7076'), hx('e0d6c6'), hx('e8dfce'), .15)
        bag = hx('8d3a30'); bz = Field(.0032, mirror=False); fb = -.105; bz.add(rbox((0, fb - .060, 1.225), (.138, .072, .180), .055)); bz.add(rbox((0, fb - .128, 1.160), (.105, .030, .088), .026), .008); bz.push(lambda x, f, z: .0030 * wob(x, f, z, .7, 5) - .0035 * np.exp(-((z - 1.335 - .02 * np.cos(x * 12)) / .0028) ** 2) - .0025 * np.exp(-((z - 1.232) / .002) ** 2) * (f < fb - .125), (-.2, -.4, 1.0), (.2, 0, 1.45)); P('çanta', bz, seamed(flat(bag, 'twill', .14, .08), [lambda x, f, z: z - 1.327, lambda x, f, z: np.abs(x) - .125], hx('d8a878')), 'chest', 2200)
        sb = union([fig.torso(.020, .9, 1.6), cap((0, .05, 1.40), (sw, .058, 1.42), .070, .072)], .03); St = Field(.0024); St.add(panel(sb, [(.074, 1.55), (.120, 1.55), (.142, 1.36), (.150, 1.16), (.118, 1.14), (.108, 1.34)], .002, .0062, mirror=True)); St.add(panel(sb, [(.074, 1.55), (.120, 1.55), (.115, 1.36), (.078, 1.36)], .002, .0062, front=False, mirror=True), .003); P('askı', St, seamed(flat(np.array(bag) * .92, 'twill', .14), [lambda x, f, z: z - 1.30], hx('d8a878')), 'chest', 900)
        Z = Field(.0016, mirror=False); Z.add(tube([(.03, fb - .160, 1.240), (.03, fb - .164, 1.215)], .0028)); Z.add(ring((0, fb - .02, 1.415), .022, .005, (1, 0, 0))); P('fermuar', Z, flat(hx('4a2a1c'), 'none', .3), 'chest', 220)

    if name in ('housewife',):
        own = who == 'housewife'; dr = floral(hx('8a3b4b'), 1.75, hx('ecd9bd')) if own else floral(hx('66764a')); F = upper(fig, .012, 1.03, cuff - .004 if who in cast.LONG_SLEEVE else sw + .150, .0030, .016 if own else .004, neck=1.470 if who != 'diva' else 1.512, vneck=open_v(1.51, 1.405, .046) if who != 'diva' else None, armoff=.018 if own else .013 if who != 'diva' else .009); P('elbise', F, dr, 'upper', 3200, 1.05); chestskin(1.38); hands(); rolled(sw + .150, .021 if own else .013, hx('93475a'))
        if not own: s.parts[-1] = s.parts[-1][:2] + (dr,) + s.parts[-1][3:]
        ks, hem, fl = fig.b['skirt'], fig.b['hem'], fig.b['flare'] - 1; bl = fig.b['belly'] if ks > 1 else 0; sk = Loft([(hem, .262 * (1 + (ks - 1) * .5) * (1 + fl), .232 * (1 + fl) + bl * .5, .232 * (1 + fl), .045), (.60, .238 * ks * (1 + fl * .75), .212 * (1 + fl * .75) + bl * .8, .215 * (1 + fl * .75), .045), (.80, .212 * ks * (1 + fl * .35), .180 + bl, .186, .045), (.95, .188 * ks, .142 + bl, .160 * (1 + (ks - 1) * .4), .045), (1.03, .166 * ks, .122 + bl, .122 * ks, .046), (1.09, .158 * ks, .114 + bl, .108 * ks, .046)], 2.1); G = Field(.0032); body = sk.shape(0, hem, 1.09, .003); ple = lambda x, f, z: (.013 * np.sin(np.arctan2(x, f - .045) * 13 + .4 * np.sin(z * 9)) + .004 * np.sin(np.arctan2(x, f - .045) * 29)) * sstep(1.02, .50, z)
        G.add(body.warp(ple, .02).keep(lambda x, f, z: hem + .004 - z, k=.003)); G.sub(sk.shape(-.013, hem - .13, .95, .003).warp(ple, .02), .001); P('etek', G, dr, 'skirt', 3000, 1.05)
        lg = Field(.0032); lg.add(fig.leg(0, .055).keep(lambda x, f, z: z - .62)); P('bacak', lg, SK, 'legs', 900)
        P('yaka', collar(fig, .012, .052, .060, open_=.016), dr, 'upper', 700)
        ap = sk.shape(.013, .42, 1.09, .003); abase = union([ap, fig.torso(.018, 1.05, 1.55)], .03); wh = hx('dfd2be'); kq = 1.30
        A = Field(.0027); fold = lambda x, f, z: ple(x, f, z) * .7; A.add(panel(abase.warp(fold), [(-.215 * kq, .56), (-.205 * kq, .515), (-.17 * kq, .495), (.17 * kq, .495), (.205 * kq, .515), (.215 * kq, .56), (.158 * kq, 1.065), (-.158 * kq, 1.065)], .003, .0036, k=.004)); A.add(panel(abase, [(-.132, 1.06), (.132, 1.06), (.120, 1.335), (-.120, 1.335)], .003, .0036), .003); P('onluk', A, seamed(flat(wh), [lambda x, f, z: z - 1.320, lambda x, f, z: z - .512]), 'skirt', 2600)
        B = Field(.0024); wb = abase.grow(.0035) if own else fig.torso(.021, 1.04, 1.10); B.add(Shape(lambda x, f, z: smax(np.abs(wb.fn(x, f, z)) - .0045, np.abs(z - 1.070) - (.024 if own else .017), .004), V(-.3, -.3, 1.04), V(.3, .4, 1.10))); c = surf(fig.torso(.021), 0, 1.07, .006, False); B.add(ell(c, (.016, .012, .016)), .003)
        B.add(strand2(c, [(0, 0, 0), (.045, -.016, .030), (.085, -.012, .008), (.048, -.010, -.016), (.002, 0, 0)], .014, .014), .002); B.add(strand2(c, [(0, 0, 0), (.026, -.014, -.07), (.042, -.012, -.18)], .016, .020), .002); P('kuşak', B, flat(wh), 'hips', 1100)
        St = Field(.0022); sb = union([fig.torso(.018, .9, 1.6), cap((0, .05, 1.40), (sw, .058, 1.42), .072, .074)], .03); St.add(panel(sb, [(.084, 1.312), (.119, 1.312), (.124, 1.55), (.088, 1.55)], .002, .0036, mirror=True)); St.add(panel(sb, [(.034, 1.08), (.066, 1.08), (.124, 1.55), (.088, 1.55)], .002, .0030, front=False, mirror=True), .003); P('askı', St, flat(wh), 'upper', 900)
        P('cep', pocket(abase.warp(fold), [(-.092, .725), (.092, .725), (.124, .755), (.128, .925), (-.128, .925), (-.124, .755)], .0090, .0034, False), seamed(flat(np.array(wh) * .98), [lambda x, f, z: z - .908, lambda x, f, z: z - .738]), 'skirt', 500); btn(fig.torso(.012), [(0, 1.395)], .0060, hx('8a5a36')); shoes('loafer_w', hx('5e3f31'), hx('3f2b22'), None, .35)

    if name == 'neighbour':
        ca = hx('7e4f56') if who == 'neighbour' else hx('744c56'); ds = fig.ds; cx = .524 + ds; z0 = .768; half = .068; wool = flat(ca, 'none', .08, .06)
        F = upper(fig, .021, z0, cx, .0018, .030, neck=1.480, v=.0028, thick=.005, vneck=open_v(1.52, .60, half, .12), armoff=.004)  # geniş hırka: kabarık kol, lastikli manşet
        F.add(ell((.440 + ds, .076, AX_Z - .008), (.072, .070, .066)), .030); F.sub(Shape(lambda x, f, z: smax(np.hypot(f - .081, z - AX_Z) - .044, cx - .036 - x, .002), V(cx - .04, 0, 1.36), V(cx + .02, .16, 1.51)), .001)
        F.add(Shape(lambda x, f, z: smax(np.abs(np.hypot(f - .081, z - AX_Z) - .0475) - .0062, np.abs(x - cx + .022) - .023, .005), V(cx - .05, .01, 1.36), V(cx + .004, .15, 1.51)), .003); F.push(lambda x, f, z: -.0040 * np.exp(-((np.abs(x) - cx + .047) / .0040) ** 2) + .0030 * sstep(z0 + .056, z0 + .050, z) * (np.abs(x) < .3), *WHOLE)
        F.relief = weave.knit(cuff=cx - .047, hem=z0 + .052); P('hırka', F, wool, 'upper', 4200, 1.15)
        T1 = fig.coat(.021); xb = lambda z: half + .024 - .10 * np.maximum(z - 1.42, 0); E = Field(.0024); E.add(Shape(lambda x, f, z: smax(np.abs(T1.fn(x, f, z) - .003) - .0062, np.where(f > .035, np.abs(np.abs(x) - xb(z)) - .026, np.abs(z - 1.480 - .10 * (.035 - f)) - .020), .005), V(-.16, -.10, z0 - .004), V(.16, .32, 1.515)).keep(lambda x, f, z: np.maximum(z0 - .003 - z, z - 1.512), k=.004)); E.relief = weave.bars(); P('kenar', E, wool, 'upper', 1300, 1.2)
        K = pocket(fig.coat(.0225), rect(.112, .196, .826, .952, .016), .0045, .0042); K.relief = lambda x, f, z: np.where(z > .926, weave.rib(weave.body_uv(x, f, z)[0]), weave.stitch(*weave.body_uv(x, f, z))); K.relief.top = .0022; P('cep', K, wool, 'skirt' if False else 'upper', 520, 1.2)
        bz = hx('e6d6bb'); cloth = flat(bz, 'cotton', .16, .03); bl = Field(.0028); bl.add(fig.torso(.010, 1.020, 1.500).keep(lambda x, f, z: np.maximum(np.abs(x) - .13, -.01 - f))); bl.push(lambda x, f, z: .0016 * np.sin(x * 120 + .8 * np.sin(z * 20)) * (z < 1.30) + .0016 * (np.abs(x) < .014), (-.2, 0, .9), (.2, .4, 1.5)); bl.sub(Shape(lambda x, f, z: np.maximum(np.abs(x) - .34 * (z - 1.405), .02 - f), V(-.05, 0, 1.40), V(.05, .3, 1.53)), .002); P('bluz', bl, cloth, 'upper', 1000); chestskin(1.38)
        P('yaka', Field(.0020).add(panel(fig.torso(0), [(.016, 1.462), (.046, 1.494), (.080, 1.490), (.090, 1.452), (.062, 1.398), (.028, 1.424)], .0225, .0030, mirror=True, k=.003)), cloth, 'upper', 420); btn(fig.torso(.0115), [(0, 1.362), (0, 1.275), (0, 1.188), (0, 1.100)], .0078, hx('cdb78c'))
        C = Field(.0022); C.add(Shape(lambda x, f, z: smax(np.abs(np.hypot(f - .082, z - AX_Z) - .0410) - .0036, np.abs(x - cx - .012) - .024, .003), V(cx - .02, .02, 1.37), V(cx + .04, .14, 1.49))); P('kol', C, cloth, 'upper', 420); hands()
        # fular: boynu saran iki kat, yanda düğüm, sarkan iki uç
        def tul(x, f, z):
            b = flat(hx('d9a02c'), vary=.06)[0](x, f, z); up = z > 1.452; u = np.where(up, np.arctan2(x, f - .036) * .075, x); du, dv, r_ = cells(u, z, .0235, 4); a_ = r_ * 6.28; p_, q_ = du * np.cos(a_) + dv * np.sin(a_), -du * np.sin(a_) + dv * np.cos(a_); return mixc(b, hx('f4e8c8'), .95 * sstep(1.12, .88, np.hypot(p_ / .0056, q_ / .0033)))
        tul = (tul, 'none', .20); L_ = __import__('portrait').Lock; loop = lambda R, dz, tw: [V(R * math.sin(t), .036 + R * 1.04 * math.cos(t), 1.500 + dz - .017 * math.cos(t) + tw * math.sin(t * 2)) for t in np.radians(np.linspace(34, 34 + 360, 15))]
        for i, (R, dz, tw, w_, h_) in enumerate(((.060, .010, .003, .030, .017), (.069, -.016, -.010, .024, .015))): q = loop(R, dz, tw); P('fular', L_(q, w_, h_, [p - V(0, .036, p[2]) for p in q], seed=40 + i, pitch=.0085, amp=.0016, clump=3, camp=.0024, tip=.55, root=.55, lo=(10, 26), wander=.8), tul, 'neck', 0, 1.2)
        kn = surf(fig.coat(.021), .044, 1.474, .012); P('fular', L_([kn + V(.002, -.004, .024), kn + V(0, .009, .006), kn + V(-.002, .004, -.022)], .020, .015, (0, 1, .1), seed=44, pitch=.0095, amp=.0018, clump=3, camp=.0026, tip=.72, root=.72, lo=(10, 8), wander=.4), tul, 'neck', 0, 1.2)
        for i, pts in enumerate(([(.038, 1.462, .012), (.030, 1.412, .016), (.022, 1.350, .014), (.018, 1.300, .007)], [(.052, 1.464, .010), (.074, 1.422, .013), (.092, 1.370, .012), (.102, 1.328, .006)])): q = [surf(fig.coat(.021), a, z, o) for a, z, o in pts]; P('fular', L_(q, [.010, .024, .032, .029, .007], [.008, .0085, .0075, .006, .004], (0, 1, .15), seed=46 + i, pitch=.0105, amp=.0012, clump=3, camp=.0022, tip=.12, root=.8, lo=(8, 10), wander=.3), tul, 'upper', 0, 1.2)
        P('pantolon', trousers(fig, .012, .030, .045, .0016, 1.060, crease=.0030, straight=[(.045, .1080), (.30, .1010), (.55, .0970), (.75, .1000), (.95, .1020)]), flat(hx('5e4030'), 'twill', .12, .05), 'legs', 3000); Q, B = belt(fig, 1.048, .015, .015); P('kemer', Q, flat(hx('4a2c1c'), 'leather', .32), 'upper', 300); P('toka', B, flat(hx('c08a34'), 'metal', .7, 0), 'upper', 200); shoes('loafer_w', hx('6a4230'), hx('46301f'), None, .5)

    if name in ('tracksuit_youth', 'thief'):
        ts = name == 'tracksuit_youth'; c = hx('2e3452') if ts else hx('2b2a2d'); hz = .880 if who != 'jogger' else .955; F = upper(fig, .021, hz, cuff + .002, .0052, .010, neck=1.480, armoff=.017, vneck=open_v(1.53, 1.395, .075, 1.) if who == 'jogger' else None); ribs(F, (-.4, -.3, hz + .013), (.4, .5, hz + .045), 'z', 80, .0007); ribs(F, (cuff - .045, -.2, 1.3), (cuff + .02, .3, 1.6), 'x', 26, .0014); F.push(lambda x, f, z: -.0028 * np.exp(-(x / .0030) ** 2) * (f > .02) + (.0065 * sstep(hz + .052, hz + .038, z) if who != 'jogger' else .026 * sstep(hz + .20, hz + .09, z) + .011 * np.exp(-((z - hz - .085) / .034) ** 2) - .003 * sstep(hz + .052, hz + .046, z)) * (np.abs(x) < .35) - .0040 * sstep(cuff - .048, cuff - .044, np.abs(x)), *WHOLE)
        def track(x, f, z):
            b = flat(c, vary=.06)[0](x, f, z); arm = (np.abs(x) > sw - .02) & (z > 1.30)
            if ts:
                q = np.where(arm, f - .062, 9.); m = (z > AX_Z) * (np.abs(x) < cuff - .046) * sstep(.0150, .0138, np.abs(q)); b = mixc(b, hx('ece4d2'), clamp(m))
            return b
        P('üst', F, (track, 'terry' if ts else 'cotton', .16), 'upper', 4200)
        zp = Field(.0015, mirror=False); T1 = fig.coat(.021)
        for i in range(27 if who != 'jogger' else 22): zz = hz + .05 + i * .0195; p = surf(T1, 0, zz, .000 if who != 'jogger' else .004 + .026 * float(sstep(hz + .20, hz + .09, zz)) + .009 * math.exp(-((zz - hz - .085) / .034) ** 2)); zp.add(rbox(p, (.0042, .0018, .0066), .001))
        p = surf(T1, 0, 1.36, .006); zp.add(rbox(p, (.004, .002, .010), .001)); ts and P('fermuar', zp, flat(hx('d7d3ca') if ts else hx('77767c'), 'none', .6, 0), 'upper', 900)
        hd = Field(.0030, mirror=False); R = fig.loft.at(np.array([1.49]), 1)[0]; hd.add(tube(spline([(0, .118, 1.462), (.055, .098, 1.478), (.092, .040, 1.496), (.078, -.030, 1.492), (0, -.075, 1.478), (-.078, -.030, 1.492), (-.092, .040, 1.496), (-.055, .098, 1.478), (0, .118, 1.462)], 28), [.012 + .013 * (1 - math.cos(2 * math.pi * i / 27)) * .5 for i in range(28)], .01)); hd.add(union([ell((0, -.096, 1.418), (.104, .040, .062)), ell((0, -.112, 1.362), (.070, .032, .070))], .04), .03); hd.sub(ell((0, -.082, 1.492), (.060, .030, .046)), .016); hd.push(lambda x, f, z: .0034 * np.sin(z * 120 + np.abs(x) * 34 + 1) * (f < .06) + .0015 * wob(x, f, z, 1.), (-.2, -.2, 1.3), (.2, .2, 1.56)); P('kapüşon', hd, flat(np.array(c) * .97, 'terry' if ts else 'cotton', .14), 'upper', 1500)
        co = Field(.0016); 
        co.add(tube(spline([(.028, .122, 1.470), (.032, surf(T1, .032, 1.40, .005)[1], 1.40), (.030, surf(T1, .030, 1.31, .005)[1], 1.31)], 7), .0046)); co.add(ell(surf(T1, .030, 1.305, .006), (.0066, .0066, .0130)), .001); P('ip', co, flat(hx('ece4d2') if ts else hx('a89c8a'), 'none', .1), 'upper', 300); chestskin(1.44); hands()
        if not ts: s.parts[-1] = s.parts[-1][:2] + (flat(hx('242326'), 'leather', .28, .06),) + s.parts[-1][3:]  # siyah eldiven
        xo = .118 * fig.b['waist'] ** .8; P('cep', pocket(T1, [(.012 if ts else -.004, .950), (xo * 1.12, .950), (xo * 1.10, 1.01), (xo * .80, 1.120), (.012 if ts else -.004, 1.120)], .0032, .0036), seamed(flat(np.array(c) * 1.02, 'terry' if ts else 'cotton', .14), [lambda x, f, z: z - 1.111, lambda x, f, z: (np.abs(x) - xo * 1.10) * .94 + (z - 1.01) * .34 * (z > 1.01) + .006], hx('8f8a86') if not ts else hx('b9a98a')), 'upper', 420)
        pc = c if ts else hx('26262b')
        def leg_(x, f, z):
            b = flat(pc, vary=.06)[0](x, f, z); m = (np.abs(x) > .105) * sstep(.0150, .0138, np.abs(f - .062)) * (z < .95); return mixc(b, hx('ece4d2'), clamp(m)) if ts else b
        P('alt', trousers(fig, .015 if ts else .010, .006 if ts else .003, .060, .0060 if ts else .0048), (leg_, 'terry' if ts else 'twill', .14), 'legs', 3000); shoes('sneaker', hx('dcd1bf') if ts else hx('303034'), hx('e6dccb') if ts else hx('d8cdbb'), hx('ece3d3') if ts else hx('d8cfbe'), .28)

    if name == 'courier':
        g = hx('d8ccba'); P('tişört', upper(fig, .010, .93 if who == 'courier' else .985, sw + .110, .0034, .010, neck=1.488), flat(g), 'upper', 2300); F = Field(.0019); F.add(ring((0, .040, 1.489), fig.loft.at(np.array([1.489]), 1)[0] + .006, .0052, (0, .16, 1), 1.5)); P('yaka', F, flat(g), 'upper', 260); chestskin(1.42); hands()
        nv = hx('3a383d'); T1 = fig.coat(.024); ve = vest_shell(fig, .024, .008, .885, 1.482, (.060, .11, .086)); vo = open_v(1.52, .80, .042, .8); ve.sub(Shape(lambda x, f, z: -np.maximum(vo(x, f, z), -.05), V(-.6, -.5, .8), V(.6, .6, 1.6)), .002); ve.push(lambda x, f, z: torso_folds(.0016)(x, f, z) + .0030 * np.exp(-((z - 1.445) / .012) ** 2) * (f > .05) * 0, *WHOLE); P('yelek', ve, seamed(flat(nv, 'twill', .16, .07), [lambda x, f, z: np.abs(x) - .042 * clamp((z - .8) / .72) ** .8 - .008], hx('b08a5c')), 'upper', 2900)
        px = .136 * fig.b['waist'] ** .75
        for nm, r in (('cep1', rect(px * .42, px * 1.12, .915, 1.045, .010)), ('cep2', rect(px * .46, px * 1.06, 1.205, 1.305, .010))): P(nm, pocket(T1, r, .0070, .0075), seamed(flat(np.array(nv) * 1.06, 'twill', .16), [lambda x, f, z: np.abs(x) - px * .49, lambda x, f, z: np.abs(x) - px * 1.03, lambda x, f, z: z - np.where(z > 1.12, 1.214, .924)], hx('b08a5c')), 'upper', 420)
        P('kapak', pocket(T1, [(px * .39, 1.060), (px * 1.15, 1.060), (px * 1.15, 1.024), (px * .77, 1.010), (px * .39, 1.024)], .0165, .0028), flat(np.array(nv) * 1.12, 'twill', .16), 'upper', 260); P('kapak2', pocket(T1, [(px * .43, 1.322), (px * 1.09, 1.322), (px * 1.09, 1.288), (px * .76, 1.276), (px * .43, 1.288)], .0165, .0028), flat(np.array(nv) * 1.12, 'twill', .16), 'upper', 260)
        if who == 'courier': btn(T1, [(q * px * .77, z_) for q in (-1, 1) for z_ in (1.022, 1.288)], .0085, hx('9a7a50'), off=.0215, gloss=.5)
        ov = hx('6d6047'); P('kargo', trousers(fig, .014, .008, .085, .0062) if who == 'courier' else trousers(fig, .021, .004, .085, .0062, top=1.040), flat(ov, 'twill', .12, .08), 'legs', 2900); lb = fig.leg(.016 if who == 'courier' else .022, .05, .008 if who == 'courier' else .004, True); cp = Field(.0028); cp.add(Shape(lambda x, f, z: smax(np.abs(lb.fn(x, f, z) - .006) - .012, smax(np.abs(f - .072) - .058, np.abs(z - .650) - .082, .010), .005), V(.12, -.05, .52), V(.32, .20, .80))); cp.push(lambda x, f, z: .0055 * sstep(.688, .692, z), (0, -.1, .5), (.4, .3, .8)); P('kargocep', cp, seamed(flat(np.array(ov) * 1.05, 'twill', .12), [lambda x, f, z: z - .682, lambda x, f, z: z - .578, lambda x, f, z: np.abs(f - .072) - .050], hx('b08a5c')), 'legs', 520)
        a, b = belt(fig, 1.0, .018); P('kemer', a, flat(hx('3a2a1e'), 'leather', .4), 'upper', 260); P('toka', b, flat(SILVER, 'none', .7, 0), 'upper', 240); shoes('boot', hx('7a5338'), hx('8a6038'), hx('c9a56a'), .3)

    if name == 'gang_member':
        rd = hx('6e1f28'); el = sw + .150; F = upper(fig, .009 if who == name else .014, 1.0 if who == name else .900, el, .0034, .002, neck=1.488, vneck=open_v(1.52, 1.340, .050, .8), armoff=.007); P('gömlek', F, flat(rd, 'cotton', .16, .07), 'upper', 2900); rolled(el, .007, rd); chestskin(1.28); hands(); P('yaka', collar(fig, .011, .066, .072, stand=.056, open_=.022), flat(np.array(rd) * 1.08), 'upper', 700)
        bk = hx('211f21'); T1 = fig.coat(.019); ve = vest_shell(fig, .019, .007, .880, 1.482, (.088, .125, .104)); low = lambda x, f, z: np.where(f > .05, .905 + .050 * clamp((np.abs(x) - .042) / .20) + .050 * clamp((.042 - np.abs(x)) / .042), .955) - z
        vo = open_v(1.52, 1.235, .098, .75); ve.sub(Shape(lambda x, f, z: -np.maximum(np.maximum(vo(x, f, z), low(x, f, z)), -.05), V(-.6, -.5, .8), V(.6, .6, 1.6)), .002); ve.push(lambda x, f, z: torso_folds(.0014)(x, f, z) - .0028 * np.exp(-((x - .008) / .002) ** 2) * (f > 0) * (z < 1.25), *WHOLE); P('yelek', ve, flat(bk, 'twill', .18, .08), 'upper', 2900); btn(fig.torso(.019), [(0, 1.205), (0, 1.140), (0, 1.075), (0, 1.010)], .0082, hx('5a4a40'), gloss=.5)
        P('cep', pocket(T1, [(.074, 1.045), (.142, 1.060), (.142, 1.044), (.074, 1.029)], .003, .0030), flat(np.array(bk) * 1.25, 'twill', .2), 'upper', 160); P('zincir', chain(fig, .0085, 1.474, 1.385, .0066, .0092, .052), flat(SILVER, 'none', .82, 0), 'upper', 1500)
        tr = trousers(fig, .012, .004, .062, .0085, crease=.0022); tr.add(fig.coat(.004, .885, 1.0), .03); P('pantolon', tr, flat(hx('2a2524'), 'twill', .16, .07), 'legs', 2800); shoes('boot', hx('201e20'), hx('171518'), hx('3a383c'), .4)
    return fig, s

def strand2(c, pts, r0, r1):

    return strand([c + V(*p) for p in pts], r0, r1, (0, 1, .12), 1.15, 12, .38, 1.2)
