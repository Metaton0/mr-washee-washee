"""Gövde, eller, giysiler, ayakkabılar (#191). İskeletin T-pozunda, metre. Karakterler BODY tablosundaki ölçü ve kıyafetle kurulur."""
import math
import numpy as np
from sculpt import *
from people import hx, FACES
import cast

AX_Z = 1.432
BODY = {  # sw omuz eklemi, arm/leg kalınlık, göğüs/bel/kalça çarpanı, karın, boy, eller, kıyafet kesimi
    'employee': dict(sw=.166, arm=1.0, leg=.98, chest=1.0, waist=.97, hip=.97, hand=1.0, scale=1.0),
    'retired_uncle': dict(sw=.166, arm=.95, leg=1.03, chest=1.05, waist=1.14, hip=1.06, belly=.022, hand=1.05, scale=.985),
    'student': dict(sw=.156, arm=.78, leg=.84, chest=.90, waist=.90, hip=.90, hand=1.0, scale=1.045, neck_up=-.026),
    'housewife': dict(sw=.146, arm=1.06, leg=.95, chest=1.02, waist=1.10, hip=1.20, bust=.040, hand=.90, scale=.955),
    'suit_clerk': dict(sw=.154, arm=.80, leg=.86, chest=.90, waist=.88, hip=.91, hand=.97, scale=1.03, neck_up=-.024),
    'tracksuit_youth': dict(sw=.176, arm=1.02, leg=1.05, chest=1.10, waist=1.0, hip=1.0, hand=1.03, scale=1.0),
    'neighbour': dict(sw=.143, arm=.76, leg=.90, chest=.90, waist=.84, hip=1.06, bust=.032, hand=.88, scale=.975),
    'glutton': dict(sw=.176, arm=1.06, leg=1.16, chest=1.18, waist=1.52, hip=1.26, belly=.135, hand=1.08, scale=.985),
    'courier': dict(sw=.172, arm=1.04, leg=1.0, chest=1.05, waist=1.0, hip=1.0, hand=1.04, scale=1.0),
    'thief': dict(sw=.162, arm=.90, leg=.93, chest=.98, waist=.94, hip=.94, hand=1.0, scale=.99),
    'gang_leader': dict(sw=.188, arm=1.12, leg=1.14, chest=1.22, waist=1.28, hip=1.14, belly=.050, hand=1.10, scale=1.03),
    'gang_member': dict(sw=.206, arm=1.50, leg=1.18, chest=1.32, waist=1.12, hip=1.10, hand=1.16, scale=1.045),
    'old_man': dict(sw=.146, arm=.86, leg=.92, chest=.92, waist=1.0, hip=.96, belly=.012, hand=1.06, scale=.90, head=1.24, neck_up=-.040),
}

BODY.update(cast.BODY)

class Fig:
    """Ölçülerden kurulan ortak yüzeyler."""
    def __init__(self, name):
        self.name = name; b = dict(belly=0., bust=0., neck_up=-.034, head=1.13); b.update(BODY[name]); self.b = b; g = b.__getitem__; b['sw'] -= .007; self.ds = g('sw') - .153; c, w, h, q = g('chest'), g('waist'), g('hip'), g('belly')
        nk = FACES[name]['face'].get('neck', .046) * 1.06
        self.loft = Loft([(.840, .112 * h, .080, .098 * h, .045), (.880, .146 * h, .092 * h, .112 * h, .045), (.940, .163 * h, .100 * h + q * .25, .119 * h, .045), (1.000, .158 * h * .5 + .158 * w * .5, .098 * w + q * .62, .106 * h, .046),
                          (1.080, .147 * w, .097 * w + q * .95, .092 * w, .047), (1.160, .150 * w * .6 + .154 * c * .4, .101 * w + q * .92, .093 * c, .047), (1.240, .164 * c, .110 * c + q * .55 + g('bust') * .55, .100 * c, .046), (1.320, .177 * c, .116 * c + q * .18 + g('bust'), .106 * c, .044),
                          (1.390, .172 * c, .106 * c + g('bust') * .45, .103 * c, .041), (1.440, .136 * c, .084 * c, .088 * c, .039), (1.480, .084 * c, nk * 1.12 + .008, nk * 1.12 + .012, .036), (1.515, nk * 1.12, nk * 1.06, nk * 1.06, .036), (1.560, nk, nk, nk, .037)], 2.25)
        a, s = g('arm') * .95, g('sw'); self.arm_path = [(s - .062, .053, AX_Z - .026), (s + .000, .057, AX_Z - .014), (s + .080, .058, AX_Z - .002), (s + .165, .057, AX_Z), (s + .185, .057, AX_Z), (s + .245, .064, AX_Z), (s + .330, .076, AX_Z), (s + .405, .085, AX_Z), (s + .430, .087, AX_Z)]
        m = max(0, a - 1.1); self.arm_r = [.050 * a ** .5, .0525 * a ** .75, .0525 * a + m * .010, .0425 * a, .0420 * a, .0470 * a + m * .004, .0375 * a, .0290 * a ** .5, .0275 * a ** .4]
        L = g('leg'); hx_ = .092 * h ** .5; self.leg_path = [(hx_, .046, .925), (.100, .050, .80), (.109, .058, .66), (.1155, .079, .535), (.118, .066, .40), (.1205, .058, .22), (.121, .060, .075)]
        self.leg_r = [.094 * h, .086 * L * h ** .4, .073 * L, .0585 * L, .0590 * L, .0450 * L, .0370 * L]
        hip, thigh = hx_ + .094 * h, .100 + .086 * L * h ** .4; T = self.loft.t; low = [(z, max(hip, thigh) + e, .116 * h + q * k, bk * h, .047) for z, e, k, bk in ((.70, .014, .46, .118), (.78, .014, .50, .122), (.86, .013, .56, .128), (.93, .009, .64, .126))]
        self.coat_loft = Loft(low + [(r[0], r[1] + (.016 if r[0] < 1.03 else 0), r[2], r[3], r[4]) for r in T if r[0] > .97], 2.35)  # ceket, kazak: pantolonun dışından iner
        self.pant_r = [.094 * h, .086 * L * h ** .4, .076 * L, .0675 * L, .0640 * max(L, .90), .0615 * max(L, .96), .0605 * max(L, 1.)]
    def coat(self, off=0., z0=.86, z1=1.52): return self.coat_loft.shape(off, z0, z1, .010)
    def torso(self, off=0., z0=.86, z1=1.52): return self.loft.shape(off, z0, z1, .012)
    def arm(self, off=0., x1=None, bell=0.):
        """Sağ+sol simetrik ızgarada tek kol (x>0). off: kumaş payı, x1: kolun bittiği yer, bell: ağıza doğru bolluk."""
        P = [np.array(p) for p in self.arm_path]; R = [r + off + bell * i / 8 for i, r in enumerate(self.arm_r)]
        if x1 is None: return tube(P, R, .012)
        keep = [i for i, p in enumerate(P) if p[0] < x1 - .004]; j = keep[-1]; k = min(j + 1, len(P) - 1); t = (x1 + .02 - P[j][0]) / max(P[k][0] - P[j][0], 1e-6)
        P2 = [P[i] for i in keep] + [P[j] + (P[k] - P[j]) * t]; R2 = [R[i] for i in keep] + [R[j] + (R[k] - R[j]) * t]
        s = tube(P2, R2, .012); return Shape(s.fn, s.lo, V(x1, s.hi[1], s.hi[2]), [Shape((lambda c: lambda x, f, z: smax(c.fn(x, f, z), x - x1, .004))(c), c.lo, np.minimum(c.hi, V(x1 + .002, 9, 9))) for c in s.parts if c.lo[0] < x1], .012)
    def leg(self, off=0., z0=.05, bell=0., cloth=False):
        """cloth: baldır kıvrımı olmayan düz paça."""
        src = self.pant_r if cloth else self.leg_r; n = len(src); R = [r + off + bell * (i / (n - 1)) ** 1.5 for i, r in enumerate(src)]; s = tube(self.leg_path, R, .02)
        return Shape(s.fn, V(-.01, s.lo[1], z0), s.hi, [Shape((lambda c: lambda x, f, z: smax(c.fn(x, f, z), z0 - z, .003))(c), np.maximum(c.lo, V(-9, -9, z0 - .002)), c.hi) for c in s.parts if c.hi[2] > z0], .02)

# ---- kumaş kırışıkları ----
def arm_folds(fig, amp, x1):
    s = fig.b['sw']
    def d(x, f, z):
        a = np.arctan2(z - AX_Z, f - .062); e = np.exp(-((x - s - .185) / .045) ** 2) + .8 * np.exp(-((x - x1 + .035) / .035) ** 2) + .55 * np.exp(-((x - s - .03) / .05) ** 2) + .15
        w = np.sin((x + .012 * np.sin(a * 2 + 1)) * 200 + 1.7 * np.sin(a + 2.2 * np.sin(x * 23))) * .6 + np.sin(x * 131 + a * 1.5 + 2) * .4
        return amp * e * np.sign(w) * np.abs(w) ** 1.3 * (.55 + .45 * np.cos(a + 2.4)) * (x > s - .03)
    return d
def leg_folds(fig, amp, hem):
    def d(x, f, z):
        a = np.arctan2(np.abs(x) - .115, f - .062); e = .9 * np.exp(-((z - hem - .055) / .055) ** 2) + .8 * np.exp(-((z - .535) / .06) ** 2) + .20 * np.exp(-((z - .84) / .045) ** 2) + .07
        w = np.sin((z + .010 * np.sin(a * 2)) * 150 + 1.6 * np.sin(a + 1.8 * np.sin(z * 17))) * .6 + np.sin(z * 97 - a * 1.6) * .4
        return amp * e * .52 * np.sign(w) * np.abs(w) ** 1.3 * (.6 + .4 * np.cos(a + .5))
    return d
def torso_folds(amp, zc=1.06):
    def d(x, f, z):
        a = np.arctan2(x, f - .045); e = np.exp(-((z - zc) / .07) ** 2) + .5 * np.exp(-((z - 1.36) / .05) ** 2) * (np.abs(x) > .11) + .10
        w = np.sin((z + .30 * (np.abs(x) - .1) * np.sign(z - zc)) * 125 + 1.8 * np.sin(np.abs(a) * 2 + 1)) ; return amp * e * w * (.4 + .6 * np.abs(np.sin(a)))
    return d
WHOLE = ((-1, -.3, 0), (1, .5, 1.7))

class Suit:
    """Parça listesi: (ad, Field, boya, ağırlık kuralı, hedef üçgen, doku payı)."""
    def __init__(self): self.parts = []
    def put(self, name, field, paint, rule, tris, uv=1.): self.parts.append((name, field, paint, rule, tris, uv))

def hand_field(fig, x0=None):
    """Sol el (x>0): avuç, dört parmak, başparmak, boğum ve tırnak yatağı."""
    k = fig.b['hand']; W = V(.568 + fig.ds, .086, AX_Z); F = Field(.0019, mirror=False); J = joints(fig); th = k
    if x0 is not None: F.add(fig.arm(0).keep(lambda x, f, z: np.maximum(x0 - x, x - (.568 + fig.ds + .004)))); F.push(lambda x, f, z: .0004 * wob(x, f, z, .8), (0, -.1, 1.3), (.60 + fig.ds, .2, 1.6))  # açık kol: el ile tek parça, dikiş görünmez
    F.add(tube([W + V(-.050, 0, 0), W + V(-.010, 0, 0), W + V(.020, .002, 0)], [fig.arm_r[7], fig.arm_r[8] * .98, .0285 * k], .01))
    F.add(ell(W + V(.075 * k, -.002, .001), (.062 * k, .0435 * k, .0185 * k)), .022)
    F.add(ell(W + V(.048 * k, .026 * k, -.010), (.036 * k, .020 * k, .0165 * k)), .016); F.add(ell(W + V(.060 * k, -.030 * k, -.008), (.040 * k, .015 * k, .0145 * k)), .014)
    for name, r in (('Index', .0112), ('Middle', .0116), ('Ring', .0110), ('Pinky', .0096)):
        a, b, c, d = J[name]; F.add(tube([W + (a - W) * .55 + V(0, 0, -.001), a], [.0125 * th, r * 1.10 * th], .004), .010)
        F.add(tube([a, b, c, d], [r * 1.08 * th, r * th, r * .93 * th, r * .84 * th], .003), .0045); F.add(ell(a + V(0, 0, r * .55 * th), (r * .9, r * .8, r * .55)), .007); F.add(ell(b + V(0, 0, r * .30 * th), (r * .75, r * .9, r * .75)), .004)
        u = d - c; u = u / np.linalg.norm(u); F.add(ell(d + u * r * .30 + V(0, 0, r * .62 * th), (r * .74 * th, r * .56 * th, r * .26)), .0008)
    a, b, c = J['Thumb']; F.add(tube([W + V(.018, .012, -.006), a, b, c], [.0170 * th, .0155 * th, .0128 * th, .0108 * th], .006), .012); u = (c - b) / np.linalg.norm(c - b); F.add(ell(c + u * .004 + V(-.0015, .0015, .0066) * th, (.0082 * th, .0070 * th, .0030)), .0008)
    if fig.name == 'old_man':
        for n in ('Index', 'Middle', 'Ring', 'Pinky'): a = J[n][0]; F.add(tube([W + V(.02, (a - W)[1] * .6, .016), a + V(-.01, 0, .009)], [.0022, .0018]), .005)
    return F

def joints(fig):
    """Parmak eklemleri (kemikler de buraya taşınır)."""
    k = fig.b['hand']; W = V(.568 + fig.ds, .086, AX_Z); out = {}
    for n, base, ang, seg in (('Index', (.128, .031, .003), 9, (.040, .027, .017)), ('Middle', (.133, .007, .005), 1, (.045, .030, .018)), ('Ring', (.127, -.017, .004), -7, (.041, .028, .017)), ('Pinky', (.116, -.038, .000), -16, (.032, .021, .014))):
        p = W + V(*base) * k; a = math.radians(ang); u = V(math.cos(a), math.sin(a), 0); pts = [p]
        for i, s in enumerate(seg): u2 = u + V(0, 0, -.05 - .07 * i); pts.append(pts[-1] + u2 / np.linalg.norm(u2) * s * k)
        out[n] = pts
    out['Thumb'] = [W + V(.052, .048, -.012) * k, W + V(.086, .072, -.018) * k, W + V(.112, .086, -.022) * k]; return out

def shoe(fig, kind):
    """Bir ayakkabı (x>0), zemin z=0. Dönüş: [(ad, Field, boya, üçgen)]."""
    x = .1225; F = Field(.0022, mirror=False); S = Field(.0024, mirror=False); L = Field(.0018, mirror=False); w = {'heel': .84, 'loafer_w': .86, 'boot': 1.10, 'sneaker': 1.04}.get(kind, 1.) * (1.08 if fig.b['leg'] > 1.12 else 1.)
    toe = {'dress': .270, 'heel': .235, 'boot': .272, 'sneaker': .268, 'loafer_w': .240}.get(kind, .265); lift = .030 if kind == 'heel' else 0.; sole = {'heel': .008, 'boot': .030, 'sneaker': .027, 'dress': .016}.get(kind, .016)
    def outline(px, pf, pz=0): 
        t = clamp((pf + .012) / (toe + .012)); half = w * (.0305 + .0145 * np.sin(np.pi * t ** 1.35) + .004 * t); cx = x + .006 * t; e = np.maximum(-(pf + .012), pf - toe)
        r = .036 * w; q = np.maximum(np.abs(px - cx) - half + r, 0); g = np.maximum(np.maximum(-(pf + .012) + r, pf - toe + r), 0); return np.sqrt(q * q + g * g) - r + np.minimum(np.maximum(np.abs(px - cx) - half, e), 0) * .3
    def base(px, pf): return lift * sstep(.150, .035, pf) + (.010 * sstep(toe - .07, toe, pf) if kind in ('sneaker', 'boot') else .003 * sstep(toe - .06, toe, pf))
    lo, hi = V(x - .06, -.03, -.002), V(x + .07, toe + .02, .12)
    S.add(Shape(lambda px, pf, pz: smax(outline(px, pf) - .003, np.maximum(base(px, pf) - pz, pz - base(px, pf) - sole), .004), lo, hi))
    if kind in ('dress', 'loafer_w'): S.add(Shape(lambda px, pf, pz: smax(smax(outline(px, pf) - .002, np.maximum(-pz, pz - .024), .003), pf - .062, .002), lo, hi)); S.sub(rbox((x, .098, -.004), (.08, .036, .010), .004), .004)
    if kind == 'heel': S.add(Shape(lambda px, pf, pz: smax(smax(outline(px, pf) + .003 - .10 * (.034 - pz) * 0, np.maximum(-pz, pz - .040), .003), pf - .044, .003), lo, hi), .003)
    if kind == 'boot':
        S.push(lambda px, pf, pz: -.0035 * (np.cos(pf * 330) > .25) * (pz < .016), (x - .07, -.03, -.01), (x + .08, toe + .02, .02))
    top = {'boot': .165, 'sneaker': .098, 'heel': .066, 'loafer_w': .070}.get(kind, .082) + lift * .9
    ank = ell((x, .046, .072 + lift), (.040 * w, .052, .060)); body = union([ank, ell((x + .001, .105, .050 + lift * .55), (.0405 * w, .070, .046)), ell((x + .005, toe - .062, .034 + sole * .4), (.0460 * w, .062, .0345 if kind != 'heel' else .028))], .035)
    if kind == 'boot': body = union([body, cap((x, .050, .09), (x, .054, .19), .052 * w, .054 * w)], .03)
    F.add(Shape(lambda px, pf, pz: smax(smax(body.fn(px, pf, pz), outline(px, pf) - .001, .010), np.maximum(base(px, pf) + sole * .6 - pz, pz - top - .10 * np.maximum(.03 - pf, 0)), .004), lo, hi + V(0, 0, .10)))
    leg = cap((x - .001, .054, .02), (.121, .056, .30), .036 * fig.b['leg'] ** .5 + .003, .041 * fig.b['leg'])
    if kind in ('heel', 'loafer_w'): F.sub(Shape(lambda px, pf, pz: np.hypot((px - x) / (.030 * w), (pf - .070) / (.070 if kind == 'heel' else .062)) * .03 - .03 + .0 * pz + .4 * np.maximum(base(px, pf) + .034 - pz, 0), lo, hi + V(0, 0, .1)), .004)
    else: F.sub(leg, .004)
    lacec = None
    if kind in ('dress', 'boot', 'sneaker'):
        n = {'dress': 4, 'boot': 6, 'sneaker': 5}[kind]
        for i in range(n):
            t = i / (n - 1); pf = (.152 - .062 * t) if kind != 'boot' else (.150 - .058 * min(1, t * 1.6)); pz = (.072 + .028 * t) if kind != 'boot' else (.078 + .078 * t)
            def on(px): # yüzeye indir
                zz = np.linspace(.20, .03, 171); ff = np.full_like(zz, pf)
                if kind == 'boot' and t > .45: fs = np.linspace(.16, .05, 111); d = body.fn(np.full_like(fs, px), fs, np.full_like(fs, pz)); return V(px, fs[int(np.argmax(d < 0))] + .0015, pz)
                d = body.fn(np.full_like(zz, px), ff, zz); return V(px, pf, zz[int(np.argmax(d < 0))] + .0015)
            L.add(tube([on(x - .017), on(x), on(x + .017)], .0024), .001)
            if i < n - 1: pass
        c = on(x)
        for s in (-1, 1): L.add(tube(spline([c, c + V(s * .012, .006, .007), c + V(s * .022, .006, -.001), c + V(s * .010, .004, .000)], 8), .0018), .001); L.add(tube([c, c + V(s * .012, .012, -.006), c + V(s * .016, .016, -.014)], .0017), .001)
        if kind != 'sneaker': F.push(lambda px, pf, pz: -.0010 * np.exp(-((pf - toe + .070 + 6 * (px - x) ** 2) / .0014) ** 2), (x - .06, toe - .11, .03), (x + .06, toe - .04, .08))
        lacec = L
    return F, S, lacec
