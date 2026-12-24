"""Kıyafetler (#191): 13 karakterin giysi parçaları ve boyaları. Renk/desen piksel başına hesaplanır (paint(x, f, z) -> rgb)."""
import math, random
import numpy as np
from sculpt import *
from people import hx, FACES
import cast, sys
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
def wrap_all(x, f, z): u, v = wrap(x, f, z); a = on_arm(x, z); return np.where(a, x, u), np.where(a, np.arctan2(z - AX_Z, f - .062) * .065, v)
def floral(base):
    fb = flat(base, vary=.06)[0]
    def p(x, f, z):
        u, v = wrap_all(x, f, z); c = fb(x, f, z)
        du, dv, r = cells(u, v, .052, 3); t = np.arctan2(dv, du) + r * 6.28; d = np.hypot(du, dv); R = .0128 * (.82 + .3 * r); pet = R * (.62 + .38 * np.abs(np.cos(2.5 * t)))
        for k in (1.1, 3.3): lx, ly = du * np.cos(r * 6 + k) + dv * np.sin(r * 6 + k), -du * np.sin(r * 6 + k) + dv * np.cos(r * 6 + k); c = mixc(c, hx('3e5230'), .9 * sstep(1.1, .9, np.hypot((lx - .0165) / .0085, ly / .0036)))
        c = mixc(c, hx('f1e3c6'), sstep(1.05, .93, d / pet)); c = mixc(c, hx('e39a86'), .55 * sstep(.75, .35, d / pet)); c = mixc(c, hx('d8973a'), sstep(.0038, .0030, d))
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
def rim(paths, r): F = Field(.0017); [F.add(tube(p, r), .001) for p in paths]; return F
CUFF = lambda fig: .568 + fig.ds - .006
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
def collar(fig, off, points=.055, spread=.052, stand=.030, open_=0., v=.0020, wide=.072):
    """Gömlek yakası: boyun çevresi + iki sivri uç."""
    F = Field(v); T = fig.torso(0, 1.40, 1.60); z = 1.492
    F.add(Shape(lambda x, f, zz: smax(np.abs(T.fn(x, f, zz) - off - .012 * clamp((1.515 - zz) / .03)) - .0028, np.abs(zz - z - .012 + .16 * (f - .037)) - stand * .55, .003) if wide > .07 else smax(smax(np.abs(T.fn(x, f, zz) - off - .012 * clamp((1.515 - zz) / .03)) - .0028, np.abs(zz - z - .012 + .16 * (f - .037)) - stand * .55, .003), np.hypot(x, f - .035) - .064, .003), V(-.14, -.12, 1.44), V(.14, .18, 1.56)).keep(lambda x, f, zz: np.where(f > .05, .006 + open_ - np.abs(x), -1.), k=.002))
    F.add(panel(T, [(.003 + open_, 1.510), (.034 + open_ * .5, 1.522), (wide, 1.502), (min(spread + .012, wide), 1.500 - points * .4), (spread + .012, 1.492 - points * .55), (.020 + open_ + spread * .22, 1.492 - points)], off + .0085, .0027, mirror=True), .004); return F
def lapels(fig, off, pts, t=.0034): return Field(.0021).add(panel(fig.torso(0), pts, off + .0055, t, mirror=True, k=.0025))
def trousers(fig, off=.010, bell=.004, hem=.052, folds=.0040, top=1.03, crease=0., v=.0030, cuff=0.):
    F = Field(v); F.add(fig.torso(off, .855, top)); F.add(fig.leg(off, hem, bell, True), .045); F.push(leg_folds(fig, folds, hem), (-.3, -.2, hem), (.3, .3, .95))
    if crease: F.push(lambda x, f, z: crease * np.exp(-((np.abs(x) - .113) / .0032) ** 2) * (f > .06) * sstep(.95, .85, z), (-.3, 0, hem), (.3, .3, .96))
    if cuff: F.push(lambda x, f, z: cuff * sstep(hem + .038, hem + .035, z), (-.3, -.2, hem), (.3, .3, hem + .05))
    F.sub(fig.leg(off - .010, -.1, bell, True).keep(lambda x, f, z: z - hem - .035), .001); return F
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
    if who not in cast.NEW: return template(who, who)
    tpl, drop = cast.WEAR[who]; fig, s = template(tpl, who); s.parts = [r for r in s.parts if r[0] not in drop]; w = sys.modules[__name__]; cast.extra(w, who, fig, s.put); mine = cast.paints(w, who)
    s.parts = [r[:2] + (mine.get(r[0], r[2]),) + r[3:6] for r in s.parts]; return fig, s

def template(name, who):
    fig = Fig(who); s = Suit(); P = s.put; T0 = fig.torso(0); sw, cuff = fig.b['sw'], CUFF(fig); SK = SKIN_OF(who)
    bare = {'employee': sw + .08, 'housewife': sw + .12, 'courier': sw + .07, 'gang_member': sw + .12}.get(name) if who not in cast.LONG_SLEEVE else None  # kolu açık olanlar
    def hands(): P('hand', hand_field(fig, bare), SK, 'hand' if bare is None else 'arm', 2300 if bare is None else 3000, 1.25)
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
        tee = hx('ece6dc'); P('tişört', upper(fig, .011, .92, sw + .115, .0034, .010, neck=1.488), seamed(flat(tee), [lambda x, f, z: np.abs(x) - sw - .098]), 'upper', 3000)
        F = Field(.0019); F.add(ring((0, .040, 1.489), fig.loft.at(np.array([1.489]), 1)[0] + .006, .0052, (0, .16, 1), 1.5)); P('yaka', F, flat(tee), 'upper', 260); chestskin(1.42); hands()
        P('kot', trousers(fig, .011, .006, .060, .0044, cuff=.004), denim(hx('3c5f8f')), 'legs', 2800); shoes('sneaker', hx('ece8de'), hx('e2dccf'), hx('f4f0e8'), .25)
        O = 'OUTFIT'; body = union([fig.torso(.017, .80, 1.60), Shape(lambda x, f, z: np.hypot(x / 1.18, f - .045) - .152 - .05 * clamp((1.0 - z) / .4), V(-.25, -.2, .55), V(.25, .3, 1.02))], .05).warp(lambda x, f, z: .0060 * np.sin(np.abs(x) * 62 + 1.2 + z * 4) * sstep(1.02, .66, z))
        bib = [(.090, 1.335), (.098, 1.27), (.118, 1.17), (.150, 1.10), (.205, 1.07), (.215, .62), (0, .615)]
        A = Field(.0026); poly_ = [(-x, z) for x, z in bib[::-1]] + bib; A.add(panel(body, poly_, .002, .0032, k=.004)); w0 = body.grow(.002)
        A.add(Shape(lambda x, f, z: smax(np.abs(w0.fn(x, f, z)) - .0032, np.abs(z - 1.075) - .011, .003), V(-.3, -.3, 1.05), V(.3, .4, 1.10)), .002)
        A.push(lambda x, f, z: .0008 * wob(x, f, z, 1.1), (-.3, 0, .6), (.3, .4, 1.05)); P('onluk', A, seamed(flat((.90, .90, .90)), [lambda x, f, z: z - .628, lambda x, f, z: z - 1.325, lambda x, f, z: np.abs(x) - .196 + .2 * (z - .62) * 0]), 'apron', 2600, 1.1)
        P('onlukcep', pocket(body, [(-.078, .845), (.078, .845), (.098, .865), (.098, .985), (-.098, .985), (-.098, .865)], .0072, .0026, False), seamed(flat((.86, .86, .86)), [lambda x, f, z: z - .974, lambda x, f, z: np.abs(x) - .090]), 'apron', 500)
        St = Field(.0021); St.add(panel(union([fig.torso(.017, .9, 1.6), cap((0, .05, 1.40), (sw, .058, 1.42), .066, .070)], .03), [(.062, 1.31), (.092, 1.31), (.078, 1.53), (.050, 1.53)], .001, .0030, mirror=True)); St.add(ring((0, .030, 1.497), .070, .0085, (0, .22, 1), .45).keep(lambda x, f, z: f - .055), .004); P('askı', St, flat((.90, .90, .90)), 'upper', 700)
        Bk = Field(.0016); c = surf(fig.torso(.017), .078, 1.350, .006); Bk.add(rbox(c, (.0205, .0032, .0125), .003)); Bk.sub(rbox(c, (.0145, .008, .0070), .002), .001); P('toka', Bk, flat(GOLD, 'none', .72, 0), 'upper', 300)
        Bw = Field(.0021); c = surf(fig.torso(.017), 0, 1.075, .006, False); Bw.add(ell(c, (.012, .009, .012)))
        Bw.add(strand2(c, [(.0, 0, 0), (.035, -.014, .022), (.062, -.012, .006), (.034, -.008, -.010), (.002, 0, 0)], .0095, .010)); Bw.add(strand2(c, [(0, 0, 0), (.018, -.010, -.05), (.026, -.006, -.13)], .010, .011)); P('fiyonk', Bw, flat((.90, .90, .90)), 'hips', 700)
        for q in ('onluk', 'onlukcep', 'askı', 'fiyonk'):
            for i, r in enumerate(s.parts):
                if r[0] == q: s.parts[i] = (r[0], r[1], r[2], r[3], r[4], r[5], O)

    if name in ('retired_uncle', 'suit_clerk', 'gang_leader', 'glutton', 'old_man'):
        C = {'retired_uncle': dict(coat=hx('27304a'), shirt=hx('b9c6dc'), pants=hx('8f8470'), shoe=hx('5e3320'), btn=GOLD, off=.020, z0=.800, v=(1.50, 1.165, .066)),
             'suit_clerk': dict(coat=hx('3a3b41'), shirt=hx('e9e6e0'), pants=hx('37383e'), shoe=hx('1c1a1c'), btn=hx('1d1c20'), off=.017, z0=.800, v=(1.50, 1.150, .060)),
             'gang_leader': dict(coat=hx('5e1c2b'), shirt=hx('231d22'), pants=hx('551a28'), shoe=hx('eee9df'), btn=GOLD, off=.021, z0=.790, v=(1.50, 1.215, .082)),
             'glutton': dict(coat=hx('b3a07c'), shirt=hx('2f4636'), pants=hx('4d3828'), shoe=hx('4a2c1c'), btn=hx('6a4c30'), off=.020, z0=.870, v=(1.52, .60, .135)),
             'old_man': dict(coat=hx('523629'), shirt=hx('d6cbb8'), pants=hx('3f3a36'), shoe=hx('54412f'), btn=hx('3a271c'), off=.024, z0=.790, v=(1.52, .66, .095))}[name]
        off = C['off']; W = {'retired_uncle': 'tweed', 'suit_clerk': 'twill', 'gang_leader': 'twill', 'glutton': 'cotton', 'old_man': 'tweed'}[name]; vt, vb, vh = C['v']; op = open_v(vt, vb, vh, .85 if name not in ('glutton', 'old_man') else .55)
        coat = upper(fig, off, C['z0'], cuff - .012, .0032 if name != 'old_man' else .0050, .004 if name != 'old_man' else .012, neck=1.478, vneck=op, armoff=.009 if name != 'old_man' else .013, zc=1.10)
        if name == 'retired_uncle' or name == 'suit_clerk': coat.after(lambda x, f, z: -.0030 * np.exp(-((x - .006) / .0022) ** 2) * (f > 0) * (z < vb + .01) , (-.02, 0, .78), (.03, .4, vb + .03))
        if name == 'gang_leader': coat.after(lambda x, f, z: -.0032 * np.exp(-((x - .062) / .0022) ** 2) * (f > 0) * (z < vb + .04), (.03, 0, .78), (.09, .4, vb + .06))
        coat.push(lambda x, f, z: -.0022 * np.exp(-(x / .0022) ** 2) * (f < 0), (-.012, -.4, .78), (.012, 0, 1.47))  # sırt dikişi
        seams = [lambda x, f, z: x + (f > 0) * 9]; P('ceket', coat, seamed(flat(C['coat'], W, .12 if W != 'twill' else .20, .08), seams), 'upper', 4600)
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
            po = Field(.0030); po.add(fig.torso(.010, .93, 1.500).keep(lambda x, f, z: -.03 - f)); po.push(lambda x, f, z: torso_folds(.0026, 1.02)(x, f, z) - .0025 * np.exp(-((np.abs(x) - .018) / .0018) ** 2) * (z > 1.30), (-.3, 0, .9), (.3, .5, 1.5)); P('polo', po, flat(C['shirt'], 'knit', .12), 'upper', 1900); btn(fig.torso(.010), [(0, 1.44), (0, 1.40), (0, 1.36)], .0052, hx('d9cbb0'))
        P('gömlekyaka', collar(fig, .010, *((.050, .038) if name in ('suit_clerk', 'retired_uncle') else (.058, .054)), open_=.012 if name in ('glutton', 'gang_leader', 'old_man') else 0, wide=.054 if name == 'suit_clerk' else .072), flat(C['shirt'], 'cotton', .2), 'upper', 700)
        if name in ('glutton', 'gang_leader', 'old_man'): chestskin(1.40)
        if name == 'retired_uncle':
            P('kravat', tie(fig, .010), plaid(hx('6e2431'), [(hx('23263c'), 1, .24, 0), (hx('d9b98a'), 1, .05, .3)], .026, .25, 'twill', math.pi / 4), 'upper', 420); btn(T1, [(.006, 1.130), (.006, 1.035)], .0095, GOLD, gloss=.75); sleeve_btn(.012, GOLD)
            P('mendil', Field(.0017, mirror=False).add(panel(fig.torso(0), [(.094, 1.313), (.130, 1.313), (.128, 1.330), (.113, 1.345), (.097, 1.331)], off + .004, .0035)), flat(hx('ece6da')), 'upper', 160)
        if name == 'suit_clerk': P('kravat', tie(fig, .010, w=.026, bottom=1.142), flat(hx('a3222b'), 'twill', .32), 'upper', 420); btn(T1, [(.006, 1.115), (.006, 1.025)], .0080, C['btn']); sleeve_btn(.012, C['btn'], 3, .4); P('mendil', Field(.0017, mirror=False).add(panel(fig.torso(0), rect(.082, .112, 1.318, 1.331, .002), off + .004, .003)), flat(hx('ece6da')), 'upper', 80)
        if name == 'gang_leader': btn(T1, [(.074, 1.175), (.082, 1.085), (.082, .995), (-.052, 1.175), (-.060, 1.085), (-.060, .995)], .0105, GOLD, gloss=.78); sleeve_btn(.012, GOLD, 3, .78); P('zincir', chain(fig, .013, 1.468, 1.372, .0062, .0088, .060), flat(GOLD, 'none', .8, 0), 'upper', 1500); P('mendil', Field(.0017, mirror=False).add(panel(fig.torso(0), [(.120, 1.298), (.156, 1.298), (.154, 1.316), (.139, 1.331), (.123, 1.317)], off + .004, .0035)), flat(hx('d8a84a'), 'none', .4), 'upper', 160)
        zc = {'glutton': 1.0, 'old_man': .985}.get(name, .985); xx = .085 * fig.b['waist'] ** .8
        if name == 'old_man':
            ve = Field(.0030); ve.add(fig.torso(.015, .965, 1.475).keep(lambda x, f, z: np.maximum(np.abs(x) - .150, -.01 - f)).keep(open_v(1.50, 1.300, .062, .9), k=.002)); ve.push(lambda x, f, z: .0011 * np.cos(x * 420) * np.sin(z * 380) + .0022 * np.exp(-((x) / .010) ** 2) - .002 * np.exp(-((x - .011) / .0016) ** 2), (-.2, 0, .95), (.2, .4, 1.48)); ve.mirror = False; P('yelek', ve, flat(hx('a8905f'), 'knit', .08, .08), 'upper', 1500); btn(fig.torso(.016), [(0, 1.27), (0, 1.20), (0, 1.13), (0, 1.06)], .0085, hx('5a3a22'))
            pt = Field(.0024); A = fig.arm(.0175); pt.add(Shape(lambda x, f, z: smax(np.abs(A.fn(x, f, z)) - .0030, (np.hypot((x - sw - .185) / .048, (z - AX_Z) / .034) - 1) * .034, .002), V(sw + .12, -.08, 1.36), V(sw + .25, .05, 1.50)).keep(lambda x, f, z: f - .045)); P('yama', pt, seamed(flat(hx('a5713f'), 'leather', .25), [lambda x, f, z: (np.hypot((np.abs(x) - sw - .185) / .048, (z - AX_Z) / .034) - .87) * .034], hx('e8d2a4')), 'upper', 420); btn(T1, [(.098, 1.10), (.104, .99)], .0110, C['btn'])
        if name == 'glutton':
            for zz in (0,): btn(T1, [(.150, 1.27), (.150, 1.17), (.150, 1.07), (.146, .97)], .0085, C['btn'])
            rb = Field(.0028); rb.add(fig.coat(off + .003, .845, .895).cut(fig.coat(off - .006, .8, 1), k=.001).keep(op, k=.002)); P('bel', ribs(rb, (-.4, -.4, .8), (.4, .5, .92), 'z', 90, .0013), flat(np.array(C['coat']) * .86, 'knit', .1), 'upper', 800)
        else: P('kapak', pocket(T1, [(xx * .62, zc), (xx * 1.42, zc - .006), (xx * 1.42, zc - .040), (xx * .64, zc - .034)], .0045, .0030), flat(np.array(C['coat']) * 1.05, W, .12), 'upper', 340)
        P('pantolon', trousers(fig, .012 if name != 'old_man' else .020, {'old_man': .012, 'glutton': .008}.get(name, .003), .050, .0034 if name != 'old_man' else .0075, crease=.0032 if name in ('retired_uncle', 'suit_clerk', 'gang_leader') else 0), flat(C['pants'], 'twill' if name != 'old_man' else 'tweed', .14, .06), 'legs', 2700)
        if name == 'glutton': a, b = belt(fig, .955, .016, .014); P('kemer', a, flat(hx('3a2416'), 'leather', .4), 'upper', 300); P('toka', b, flat(GOLD, 'none', .7, 0), 'upper', 260)
        shoes('dress' if name != 'old_man' else 'boot', C['shoe'], hx('2a1a12') if name != 'gang_leader' else hx('3a2a22'), None if name != 'gang_leader' else hx('d9d2c4'), .55 if name != 'old_man' else .25); hands()

    if name == 'student':
        kn = hx('c4922f'); F = upper(fig, .016, .900, cuff + .002, .0046, .004, neck=1.492, armoff=.012); ribs(F, (-.4, -.3, .88), (.4, .5, .945), 'z', 84, .0016); ribs(F, (cuff - .055, -.2, 1.3), (cuff + .02, .3, 1.6), 'x', 26, .0014); F.push(lambda x, f, z: -.0030 * sstep(.945, .940, z) * (np.abs(x) < .3), (-.3, -.3, .89), (.3, .5, .96)); P('kazak', F, flat(kn, 'knit', .06, .08), 'upper', 3600)
        R = Field(.0020); R.add(ring((0, .040, 1.494), fig.loft.at(np.array([1.494]), 1)[0] + .010, .0085, (0, .18, 1), 1.3)); R.push(lambda x, f, z: .0011 * np.cos(np.arctan2(x, f - .04) * 60), (-.2, -.2, 1.4), (.2, .3, 1.6)); P('yaka', R, flat(kn * np.array(1.), 'knit', .06) if False else flat(np.array(kn) * .95, 'knit', .06), 'upper', 420); hands()
        P('kot', trousers(fig, .010, .004, .062, .0046, cuff=.0035), denim(hx('3a5680')), 'legs', 2700); shoes('sneaker', hx('dcd5c4'), hx('ece7da'), hx('f4f0e8'), .15)
        bag = hx('a34a33'); bz = Field(.0032, mirror=False); fb = -.105; bz.add(rbox((0, fb - .060, 1.225), (.138, .072, .180), .055)); bz.add(rbox((0, fb - .128, 1.160), (.105, .030, .088), .026), .008); bz.push(lambda x, f, z: .0030 * wob(x, f, z, .7, 5) - .0035 * np.exp(-((z - 1.335 - .02 * np.cos(x * 12)) / .0028) ** 2) - .0025 * np.exp(-((z - 1.232) / .002) ** 2) * (f < fb - .125), (-.2, -.4, 1.0), (.2, 0, 1.45)); P('çanta', bz, seamed(flat(bag, 'twill', .14, .08), [lambda x, f, z: z - 1.327, lambda x, f, z: np.abs(x) - .125], hx('d8a878')), 'chest', 2200)
        sb = union([fig.torso(.020, .9, 1.6), cap((0, .05, 1.40), (sw, .058, 1.42), .070, .072)], .03); St = Field(.0024); St.add(panel(sb, [(.074, 1.55), (.120, 1.55), (.142, 1.36), (.150, 1.16), (.118, 1.14), (.108, 1.34)], .002, .0062, mirror=True)); St.add(panel(sb, [(.074, 1.55), (.120, 1.55), (.115, 1.36), (.078, 1.36)], .002, .0062, front=False, mirror=True), .003); P('askı', St, seamed(flat(np.array(bag) * .92, 'twill', .14), [lambda x, f, z: z - 1.30], hx('d8a878')), 'chest', 900)
        Z = Field(.0016, mirror=False); Z.add(tube([(.03, fb - .160, 1.240), (.03, fb - .164, 1.215)], .0028)); Z.add(ring((0, fb - .02, 1.415), .022, .005, (1, 0, 0))); P('fermuar', Z, flat(hx('4a2a1c'), 'none', .3), 'chest', 220)

    if name in ('housewife',):
        dr = floral(hx('66764a')); F = upper(fig, .012, 1.03, cuff - .004 if who in cast.LONG_SLEEVE else sw + .150, .0030, .004, neck=1.470, vneck=open_v(1.51, 1.405, .046), armoff=.013); P('elbise', F, dr, 'upper', 3200, 1.05); chestskin(1.38); hands(); rolled(sw + .150, .013, hx('66764a')); s.parts[-1] = s.parts[-1][:2] + (dr,) + s.parts[-1][3:]
        sk = Loft([(.43, .262, .232, .232, .045), (.60, .238, .212, .215, .045), (.80, .212, .180, .190, .045), (.95, .188, .142, .160, .045), (1.03, .166, .122, .122, .046), (1.09, .158, .114, .108, .046)], 2.1); G = Field(.0032); body = sk.shape(0, .43, 1.09, .003); ple = lambda x, f, z: (.013 * np.sin(np.arctan2(x, f - .045) * 13 + .4 * np.sin(z * 9)) + .004 * np.sin(np.arctan2(x, f - .045) * 29)) * sstep(1.02, .50, z)
        G.add(body.warp(ple, .02)); G.sub(sk.shape(-.013, .30, .95, .003).warp(ple, .02), .001); P('etek', G, dr, 'skirt', 3000, 1.05)
        lg = Field(.0032); lg.add(fig.leg(0, .055).keep(lambda x, f, z: z - .62)); P('bacak', lg, SK, 'legs', 900)
        P('yaka', collar(fig, .012, .052, .060, open_=.016), dr, 'upper', 700)
        ap = Loft([(.52, .262, .240, .232, .052), (.60, .246, .222, .215, .051), (.80, .220, .190, .190, .050), (.95, .196, .152, .160, .049), (1.05, .172, .126, .120, .048), (1.12, .160, .124, .108, .047)], 2.1).shape(.010, .50, 1.12, .003); abase = union([ap, fig.torso(.018, 1.05, 1.55)], .03); wh = hx('ebe5da')
        A = Field(.0027); fold = lambda x, f, z: .0060 * np.sin(np.abs(x) * 58) * sstep(1.0, .58, z); A.add(panel(abase.warp(fold), [(-.215, .60), (-.205, .565), (-.17, .553), (.17, .553), (.205, .565), (.215, .60), (.168, 1.065), (-.168, 1.065)], .003, .0032, k=.004)); A.add(panel(abase, [(-.108, 1.06), (.108, 1.06), (.098, 1.33), (-.098, 1.33)], .003, .0032), .003); P('onluk', A, seamed(flat(wh), [lambda x, f, z: z - 1.318, lambda x, f, z: z - .567]), 'skirt', 2600)
        B = Field(.0024); wb = fig.torso(.021, 1.04, 1.10); B.add(Shape(lambda x, f, z: smax(np.abs(wb.fn(x, f, z)) - .0045, np.abs(z - 1.070) - .017, .004), V(-.3, -.3, 1.04), V(.3, .4, 1.10))); c = surf(fig.torso(.021), 0, 1.07, .006, False); B.add(ell(c, (.016, .012, .016)), .003)
        B.add(strand2(c, [(0, 0, 0), (.045, -.016, .030), (.085, -.012, .008), (.048, -.010, -.016), (.002, 0, 0)], .014, .014), .002); B.add(strand2(c, [(0, 0, 0), (.026, -.014, -.07), (.042, -.012, -.18)], .016, .020), .002); P('kuşak', B, flat(wh), 'hips', 1100)
        St = Field(.0022); sb = union([fig.torso(.018, .9, 1.6), cap((0, .05, 1.40), (sw, .058, 1.42), .072, .074)], .03); St.add(panel(sb, [(.070, 1.32), (.098, 1.32), (.104, 1.55), (.074, 1.55)], .002, .0030, mirror=True)); St.add(panel(sb, [(.030, 1.08), (.054, 1.08), (.104, 1.55), (.074, 1.55)], .002, .0030, front=False, mirror=True), .003); P('askı', St, flat(wh), 'upper', 900)
        P('cep', pocket(abase.warp(fold), rect(.052, .150, .815, .925, .030), .0095, .0028), seamed(flat(np.array(wh) * .98), [lambda x, f, z: z - .914]), 'skirt', 500); btn(fig.torso(.012), [(0, 1.395)], .0060, hx('8a5a36')); shoes('heel', hx('5e3a29'), hx('3a2318'), None, .5)

    if name == 'neighbour':
        ca = hx('6e2130'); op = open_v(1.52, .70, .062, .35); F = upper(fig, .018, .840, cuff - .004, .0042, .006, neck=1.480, vneck=op, armoff=.013); ribs(F, (cuff - .05, -.2, 1.3), (cuff + .02, .3, 1.6), 'x', 28, .0012); F.push(lambda x, f, z: .0012 * np.cos(x * 300) * sstep(.862, .900, z), (-.4, -.4, .84), (.4, .4, 1.5)); F.sub(rbox((0, .25, 1.05), (.043, .22, .32), .004), .002); P('hırka', F, flat(ca, 'knit', .08, .08), 'upper', 3800)
        E = Field(.0022); T1 = fig.coat(.018); E.add(Shape(lambda x, f, z: smax(np.abs(T1.fn(x, f, z) - .002) - .0055, np.abs(np.abs(x) - .062 * clamp((z - .70) / .82) ** .35 - .009) - .010, .004), V(-.12, .02, .84), V(.12, .3, 1.47))); E.push(lambda x, f, z: .0010 * np.sin(z * 900), (-.2, 0, .8), (.2, .4, 1.5)); P('kenar', E, flat(np.array(ca) * .88, 'knit', .08), 'upper', 900); btn(fig.torso(.022), [(-.063, .92), (-.066, 1.02), (-.068, 1.12), (-.070, 1.22)], .0085, hx('3a1a16'))
        bl = Field(.0030); bl.add(fig.torso(.010, 1.008, 1.500).keep(lambda x, f, z: np.maximum(np.abs(x) - .13, -.01 - f))); bl.push(lambda x, f, z: .0022 * np.sin(x * 130 + .8 * np.sin(z * 20)) * (z < 1.36), (-.2, 0, .9), (.2, .4, 1.5)); P('bluz', bl, flat(hx('ece2cd'), 'cotton', .22), 'upper', 1100); btn(fig.torso(.010), [(0, 1.30), (0, 1.22), (0, 1.14), (0, 1.06)], .0050, hx('cbb58c')); hands()
        yl = hx('e2ae3a'); sc = Field(.0022, mirror=False); sc.add(ring((0, .036, 1.492), .068, .024, (0, .20, 1), .85)); sc.push(lambda x, f, z: .0036 * np.sin(np.arctan2(z - 1.49 + .2 * (f - .036), np.hypot(x, f - .036) - .068) * 4 + np.arctan2(x, f - .036) * 3) + .002 * wob(x, f, z, 1.3), (-.2, -.2, 1.4), (.2, .3, 1.6)); c = V(.020, .118, 1.462); sc.add(ell(c, (.017, .013, .016)), .004)
        for pts in ([(0, 0, 0), (.012, .012, -.050), (.022, .010, -.115)], [(0, 0, 0), (-.026, .013, -.040), (-.046, .010, -.092)]): sc.add(strand([c + V(*p) for p in pts], .012, .021, (0, 1, .1), 1.1, 8, .30, 1.5), .003)
        def tul(x, f, z):
            b = flat(yl)[0](x, f, z); u, v = np.where(z > 1.455, np.arctan2(x, f - .036) * .08, x), z; du, dv, r = cells(u, v, .030, 4); t = np.arctan2(dv, du); d = np.hypot(du, dv); b = mixc(b, hx('c8402c'), sstep(1.05, .92, np.hypot(du / .0052, (dv - .001) / .0072))); b = mixc(b, hx('f2d37a'), .8 * sstep(.0009, .0005, np.abs(du)) * (np.abs(dv) < .006)); return mixc(b, hx('5a7a3a'), sstep(1.05, .9, np.hypot((du - .0060) / .0028, (dv + .0075) / .0058)))
        P('fular', sc, (tul, 'cotton', .26), 'neck', 1500, 1.2)
        P('pantolon', trousers(fig, .012, .034, .045, .0052, crease=.0030), flat(hx('26473a'), 'twill', .16, .06), 'legs', 3000); P('kemer', belt(fig, 1.02, .014, .014, False)[0], flat(hx('1f3a30'), 'twill', .16), 'upper', 260); shoes('loafer_w', hx('7a4a2c'), hx('3a2318'), None, .5)

    if name in ('tracksuit_youth', 'thief'):
        ts = name == 'tracksuit_youth'; c = hx('2748a6') if ts else hx('33323a'); F = upper(fig, .021, .880, cuff + .002, .0052, .010, neck=1.480, armoff=.017); ribs(F, (-.4, -.3, .893), (.4, .5, .925), 'z', 80, .0007); ribs(F, (cuff - .045, -.2, 1.3), (cuff + .02, .3, 1.6), 'x', 26, .0014); F.push(lambda x, f, z: -.0028 * np.exp(-(x / .0030) ** 2) * (f > .02) + .0065 * sstep(.932, .918, z) * (np.abs(x) < .35) - .0040 * sstep(cuff - .048, cuff - .044, np.abs(x)), *WHOLE)
        def track(x, f, z):
            b = flat(c, vary=.06)[0](x, f, z); arm = (np.abs(x) > sw - .02) & (z > 1.30)
            if ts:
                q = np.where(arm, f - .062, 9.); m = (z > AX_Z) * (np.abs(x) < cuff - .046) * (sstep(.0062, .0052, np.abs(q - .0095)) + sstep(.0062, .0052, np.abs(q + .0095))); b = mixc(b, hx('ece4d2'), clamp(m))
            return b
        P('üst', F, (track, 'terry' if ts else 'cotton', .16), 'upper', 4200)
        zp = Field(.0015, mirror=False); T1 = fig.coat(.021)
        for i in range(27): zz = .93 + i * .0195; p = surf(T1, 0, zz, .000); zp.add(rbox(p, (.0042, .0018, .0066), .001))
        p = surf(T1, 0, 1.36, .004); zp.add(rbox(p, (.004, .002, .010), .001)); P('fermuar', zp, flat(hx('d7d3ca') if ts else hx('77767c'), 'none', .6, 0), 'upper', 900)
        hd = Field(.0030, mirror=False); R = fig.loft.at(np.array([1.49]), 1)[0]; hd.add(tube(spline([(0, .118, 1.462), (.055, .098, 1.478), (.092, .040, 1.496), (.078, -.030, 1.492), (0, -.075, 1.478), (-.078, -.030, 1.492), (-.092, .040, 1.496), (-.055, .098, 1.478), (0, .118, 1.462)], 28), [.012 + .013 * (1 - math.cos(2 * math.pi * i / 27)) * .5 for i in range(28)], .01)); hd.add(union([ell((0, -.096, 1.418), (.104, .040, .062)), ell((0, -.112, 1.362), (.070, .032, .070))], .04), .03); hd.sub(ell((0, -.082, 1.492), (.060, .030, .046)), .016); hd.push(lambda x, f, z: .0034 * np.sin(z * 120 + np.abs(x) * 34 + 1) * (f < .06) + .0015 * wob(x, f, z, 1.), (-.2, -.2, 1.3), (.2, .2, 1.56)); P('kapüşon', hd, flat(np.array(c) * .97, 'terry' if ts else 'cotton', .14), 'upper', 1500)
        co = Field(.0016); 
        co.add(tube(spline([(.028, .122, 1.470), (.032, surf(T1, .032, 1.40, .005)[1], 1.40), (.030, surf(T1, .030, 1.31, .005)[1], 1.31)], 7), .0030)); P('ip', co, flat(hx('ece4d2') if ts else hx('8a8990'), 'none', .1), 'upper', 260); chestskin(1.44); hands()
        P('cep', pocket(T1, [(.040, .955), (.150, .955), (.150, 1.02), (.110, 1.095), (.040, 1.095)], .003, .0026), seamed(flat(np.array(c) * .97, 'cotton', .14), [lambda x, f, z: z - 1.086]), 'upper', 420)
        pc = c if ts else hx('26262b')
        def leg_(x, f, z):
            b = flat(pc, vary=.06)[0](x, f, z); m = (np.abs(x) > .105) * (sstep(.0062, .0052, np.abs(f - .0715)) + sstep(.0062, .0052, np.abs(f - .0525))) * (z < .93); return mixc(b, hx('ece4d2'), clamp(m)) if ts else b
        P('alt', trousers(fig, .015 if ts else .010, .006 if ts else .003, .060, .0060 if ts else .0048), (leg_, 'terry' if ts else 'twill', .14), 'legs', 3000); shoes('sneaker', hx('eee9df') if ts else hx('2a292e'), hx('f2eee6') if ts else hx('e0dcd2'), hx('f4f0e8') if ts else hx('55545a'), .28)

    if name == 'courier':
        g = hx('86858a'); P('tişört', upper(fig, .010, .93 if who == 'courier' else .985, sw + .110, .0034, .010, neck=1.488), flat(g), 'upper', 2300); F = Field(.0019); F.add(ring((0, .040, 1.489), fig.loft.at(np.array([1.489]), 1)[0] + .006, .0052, (0, .16, 1), 1.5)); P('yaka', F, flat(g), 'upper', 260); chestskin(1.42); hands()
        nv = hx('28324a'); T1 = fig.coat(.024); ve = Field(.0030); ve.add(fig.coat(.024, .885, 1.482).cut(fig.coat(.016, .8, 1.6), k=.001).keep(open_v(1.52, .80, .042, .8), k=.002)); ve.sub(ell((sw + .012, .055, 1.432), (.060, .11, .086)), .006); ve.push(lambda x, f, z: torso_folds(.0016)(x, f, z) + .0030 * np.exp(-((z - 1.445) / .012) ** 2) * (f > .05) * 0, *WHOLE); P('yelek', ve, seamed(flat(nv, 'twill', .16, .07), [lambda x, f, z: np.abs(x) - .042 * clamp((z - .8) / .72) ** .8 - .008], hx('5a6684')), 'upper', 2900)
        for nm, r in (('cep1', rect(.056, .138, .915, 1.030, .008)), ('cep2', rect(.060, .134, 1.215, 1.300, .008))): P(nm, pocket(T1, r, .0070, .0075), seamed(flat(np.array(nv) * 1.06, 'twill', .16), [lambda x, f, z: np.abs(x) - .066], hx('5a6684')), 'upper', 420)
        P('kapak', pocket(T1, [(.054, 1.046), (.140, 1.046), (.140, 1.016), (.097, 1.006), (.054, 1.016)], .0165, .0028), flat(np.array(nv) * 1.12, 'twill', .16), 'upper', 260); P('kapak2', pocket(T1, [(.058, 1.316), (.136, 1.316), (.136, 1.288), (.097, 1.280), (.058, 1.288)], .0165, .0028), flat(np.array(nv) * 1.12, 'twill', .16), 'upper', 260)
        ov = hx('5c5c3c'); P('kargo', trousers(fig, .014, .008, .085, .0062) if who == 'courier' else trousers(fig, .021, .004, .085, .0062, top=1.040), flat(ov, 'twill', .12, .08), 'legs', 2900); lb = fig.leg(.0165 if who == 'courier' else .0225); cp = Field(.0028); cp.add(Shape(lambda x, f, z: smax(np.abs(lb.fn(x, f, z) - .004) - .007, smax(np.abs(f - .055) - .046, np.abs(z - .665) - .062, .008), .004), V(.12, -.03, .58), V(.25, .15, .76))); cp.push(lambda x, f, z: .003 * sstep(.700, .704, z), (0, -.1, .5), (.3, .2, .8)); P('kargocep', cp, seamed(flat(np.array(ov) * 1.05, 'twill', .12), [lambda x, f, z: z - .70], None), 'legs', 420)
        a, b = belt(fig, 1.0, .018); P('kemer', a, flat(hx('3a2a1e'), 'leather', .4), 'upper', 260); P('toka', b, flat(SILVER, 'none', .7, 0), 'upper', 240); shoes('boot', hx('6b4a2e'), hx('2a2320'), hx('c9a56a'), .3)

    if name == 'gang_member':
        rd = hx('6e1f28'); el = sw + .150; F = upper(fig, .009 if who == name else .014, 1.0 if who == name else .900, el, .0034, .002, neck=1.488, vneck=open_v(1.52, 1.340, .050, .8), armoff=.007); P('gömlek', F, flat(rd, 'cotton', .16, .07), 'upper', 2900); rolled(el, .007, rd); chestskin(1.28); hands(); P('yaka', collar(fig, .011, .066, .072, open_=.022), flat(np.array(rd) * 1.08), 'upper', 700)
        bk = hx('252428'); T1 = fig.coat(.019); ve = Field(.0030, mirror=False); low = lambda x, f, z: np.where(f > .05, .925 + .55 * np.maximum(np.abs(x) - .034, 0) - .55 * np.maximum(.034 - np.abs(x), 0), .945) - z
        ve.add(fig.coat(.019, .880, 1.482).cut(fig.coat(.012, .8, 1.6), k=.001).keep(open_v(1.52, 1.235, .098, .75), k=.002).keep(low, k=.003)); [ve.sub(ell((q * (sw + .004), .055, 1.430), (.066, .12, .092)), .006) for q in (-1, 1)]; ve.push(lambda x, f, z: torso_folds(.0014)(x, f, z) - .0028 * np.exp(-((x - .008) / .002) ** 2) * (f > 0) * (z < 1.25), *WHOLE); P('yelek', ve, flat(bk, 'twill', .18, .08), 'upper', 2900); btn(fig.torso(.019), [(0, 1.205), (0, 1.140), (0, 1.075), (0, 1.010)], .0082, hx('5a4a40'), gloss=.5)
        P('cep', pocket(T1, [(.074, 1.045), (.142, 1.060), (.142, 1.044), (.074, 1.029)], .003, .0030), flat(np.array(bk) * 1.25, 'twill', .2), 'upper', 160); P('zincir', chain(fig, .0125, 1.470, 1.385, .0066, .0092, .058), flat(SILVER, 'none', .82, 0), 'upper', 1500)
        P('pantolon', trousers(fig, .012, .004, .085, .0046, crease=.0022), flat(hx('29282c'), 'twill', .16, .07), 'legs', 2800); shoes('boot', hx('201e20'), hx('171518'), hx('3a383c'), .4)
    return fig, s

def strand2(c, pts, r0, r1):

    return strand([c + V(*p) for p in pts], r0, r1, (0, 1, .12), 1.15, 12, .38, 1.2)
