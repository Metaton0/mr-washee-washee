"""Gövde, eller, giysiler, ayakkabılar (#191). İskeletin T-pozunda, metre. Karakterler BODY tablosundaki ölçü ve kıyafetle kurulur."""
import math
import numpy as np
from sculpt import *
from people import hx, FACES
import cast

AX_Z = 1.432
BODY = {  # sw omuz eklemi, arm/leg kalınlık, göğüs/bel/kalça çarpanı, karın, boy, eller, kıyafet kesimi
    'employee': dict(sw=0.195, arm=1.14, leg=1.02, chest=1.08, waist=1.33, hip=1.42, hand=1.55, scale=1.013, head=1.71, neck_up=-0.06, shoe=1.2, pant=1.38, legs=0.91, arms=0.94, stance=0.043, foot=(1.48, 1.1, 1.4, 10), drop=0.052, open=14, fing=0.84, stack=0.012),
    'retired_uncle': dict(sw=.176, arm=1.46, fore=1.12, leg=1.24, chest=1.22, waist=1.42, hip=1.28, belly=.056, hand=1.66, scale=1.08, head=1.62, neck_up=-.020, shoe=1.24, pant=1.22, legs=.68, arms=.74, stance=.026, foot=(1.50, 1.08, 1.40, 14), fing=.80, drop=0.056, open=14),
    'student': dict(sw=0.167, arm=1.04, leg=0.9, chest=0.84, waist=1.04, hip=0.92, hand=1.6, scale=1.001, head=1.66, neck_up=-0.019, shoe=1.2, pant=1.38, legs=1.03, arms=0.95, stance=0.033, foot=(1.42, 1.1, 1.4, 10), drop=0.056, open=11, fing=0.86, stack=0.012),
    'housewife': dict(sw=0.199, arm=1.49, leg=1.1, chest=1.25, waist=1.4, hip=1.6, hand=1.55, scale=0.967, head=1.96, neck_up=-0.062, shoe=1.2, pant=1.21, legs=0.85, arms=0.9, stance=0.035, foot=(1.34, 1.1, 1.4, 10), belly=0.03, bust=0.045, skirt=1.28, hem=.300, flare=1.22, drop=0.04, open=15, fing=0.84),
    'suit_clerk': dict(sw=0.153, arm=1.02, leg=0.94, chest=0.84, waist=1.02, hip=1.04, hand=1.33, scale=1.129, head=1.53, neck_up=-0.049, shoe=1.2, pant=1.38, legs=0.79, arms=0.95, stance=0.029, foot=(1.23, 1.1, 1.4, 10), drop=0.058, open=11, fing=0.86, stack=0.012),
    'tracksuit_youth': dict(sw=0.189, arm=1.42, leg=1.0, chest=1.05, waist=1.32, hip=1.14, hand=1.61, scale=0.996, head=1.8, neck_up=-0.027, shoe=1.2, pant=1.37, legs=0.91, arms=0.95, stance=0.041, foot=(1.42, 1.1, 1.55, 10), fing=.82, stack=0.013, drop=0.058, open=13),
    'neighbour': dict(sw=.162, arm=1.04, leg=1.02, chest=1.04, waist=1.18, hip=1.16, bust=.030, hand=1.42, scale=.935, head=1.55, neck_up=-.022, shoe=1.24, pant=1.12, legs=.94, arms=.90, stance=.010, foot=(1.32, 1.06, 1.30, 9), fing=.86, drop=0.032, open=11),
    'glutton': dict(sw=0.23, arm=1.6, leg=1.5, chest=1.79, waist=2.15, hip=2.06, hand=1.40, scale=1.246, head=1.64, neck_up=-0.088, shoe=1.2, pant=1.22, legs=0.55, arms=0.82, stance=0.041, foot=(1.39, 1.1, 1.55, 10), fing=.82, crotch=0.7, belly=0.15, stack=0.011, drop=0.075, open=17),
    'courier': dict(sw=0.196, arm=1.57, leg=1.15, chest=1.13, waist=1.46, hip=1.31, hand=1.51, scale=1.184, head=1.62, neck_up=-0.059, shoe=1.2, pant=1.37, legs=0.67, arms=0.85, stance=0.03, foot=(1.29, 1.1, 1.55, 10), fing=.82, crotch=0.79, belly=0.02, stack=0.015, drop=0.062, open=14),
    'thief': dict(sw=0.191, arm=1.4, leg=1.08, chest=1.05, waist=1.27, hip=1.18, hand=1.58, scale=1.049, head=1.57, neck_up=-0.071, shoe=1.2, pant=1.37, legs=0.85, arms=0.93, stance=0.043, foot=(1.26, 1.1, 1.55, 10), fing=.82, stack=0.015, drop=0.058, open=13),
    'gang_leader': dict(sw=0.242, arm=1.63, leg=1.35, chest=1.39, waist=1.74, hip=1.69, hand=1.52, scale=1.252, head=1.52, neck_up=-0.103, shoe=1.2, pant=1.28, legs=0.65, arms=0.84, stance=0.055, foot=(1.4, 1.1, 1.55, 10), fing=.82, crotch=0.75, belly=0.06, stack=0.01, drop=0.085, open=14),
    'gang_member': dict(sw=.262, arm=2.15, fore=1.34, leg=1.45, chest=1.86, waist=1.74, hip=1.46, belly=.026, hand=2.45, scale=1.19, head=1.62, neck_up=-.060, shoe=1.20, pant=1.30, legs=.745, arms=.74, stance=.075, crotch=.715, foot=(1.62, 1.16, 1.30, 12), stack=.014, fing=.66, drop=0.08, open=15),
    'old_man': dict(sw=0.178, arm=1.37, leg=1.1, chest=1.1, waist=1.48, hip=1.41, hand=1.61, scale=1.027, head=2.19, neck_up=-0.09, shoe=1.2, pant=1.38, legs=0.62, arms=0.92, stance=0.035, foot=(1.45, 1.1, 1.4, 10), crotch=0.74, belly=0.02, drop=0.07, open=15, fing=0.8, stack=0.013),
}

BODY.update(cast.BODY)

_Z = np.linspace(-.05, 1.10, 2301)
def reshape(b, x, z):
    """Bitmiş model ve iskelet için boy oranı: legs bacağı, arms kolu kısaltır/uzatır (ayakkabı, el ve gövde aynı kalır), stance ayakları yana açar."""
    k = b['legs']; q = 1 + (k - 1) * sstep(.09, .15, _Z) * sstep(1.05, .90, _Z); m = np.concatenate([[0], np.cumsum((q[1:] + q[:-1]) / 2 * np.diff(_Z))]) + _Z[0]
    x, z = np.asarray(x, float), np.asarray(z, float); w = clamp((.93 - z) / .62)  # A duruş: kasıkta 0, bilekte tam
    ds = b['sw'] - .153; x0, x1 = b['sw'] + .045, .555 + ds  # arms: omuzla bilek arası; el aynı kalır
    ax = np.abs(x); q = clamp(ax - x0, 0, x1 - x0); x = np.where(z > 1.2, np.sign(x) * (ax - (1 - b['arms']) * q), x)
    dz = b.get('drop', 0.) * sstep(.095, b['sw'] + .025, np.abs(x)) * sstep(1.12, 1.36, z)  # omuz boyundan aşağı eğimli iner, kol da onunla
    return x + b['stance'] * np.tanh(x / (.006 + .040 * sstep(.82, .92, z))) * w * (np.abs(x) < .5), np.where(z > _Z[-1], z + m[-1] - _Z[-1], np.interp(z, _Z, m)) - dz

def foot_shape(b, x, f, z):
    """foot = (en, boy, yükseklik, dışa dönüş derecesi): heykeli yapılmış ayakkabıyı irileştirir."""
    sx, sf, sz, a = b['foot']; a = math.radians(a); dx, df = (x - .1225) * sx, (f - .050) * sf; return .1225 + dx * math.cos(a) + df * math.sin(a), .050 + df * math.cos(a) - dx * math.sin(a), z * sz

class Fig:
    """Ölçülerden kurulan ortak yüzeyler."""
    def __init__(self, name):
        self.name = name; b = dict(belly=0., bust=0., neck_up=-.034, head=1.13, shoe=1., pant=1., skirt=1., hem=.43, legs=1., stance=0., fore=1., ankle=1., foot=None, crotch=.80, arms=1., stack=0., fing=1., flare=1., drop=0., open=0., palm=1.); b.update({} if name == 'hands' else dict(palm=.84)); b.update(BODY[name]); self.b = b; g = b.__getitem__; b['sw'] -= .007; self.ds = g('sw') - .153; c, w, h, q = g('chest'), g('waist'), g('hip'), g('belly')
        nk = FACES[name]['face'].get('neck', .046) * 1.06
        self.loft = Loft([(.840, .112 * h, .080, .098 * h, .045), (.880, .146 * h, .092 * h, .112 * h, .045), (.940, .163 * h, .100 * h + q * .25, .119 * h, .045), (1.000, .158 * h * .5 + .158 * w * .5, .098 * w + q * .62, .106 * h, .046),
                          (1.080, .147 * w, .097 * w + q * .95, .092 * w, .047), (1.160, .150 * w * .6 + .154 * c * .4, .101 * w + q * .92, .093 * c, .047), (1.240, .164 * c, .110 * c + q * .55 + g('bust') * .55, .100 * c, .046), (1.320, .177 * c, .116 * c + q * .18 + g('bust'), .106 * c, .044),
                          (1.390, .172 * c, .106 * c + g('bust') * .45, .103 * c, .041), (1.440, .136 * c, .084 * c, .088 * c, .039), (1.480, .084 * c, nk * 1.12 + .008, nk * 1.12 + .012, .036), (1.515, nk * 1.12, nk * 1.06, nk * 1.06, .036), (1.560, nk, nk, nk, .037)], 2.25)
        a, s = g('arm') * .95, g('sw'); self.arm_path = [(s - .062, .053, AX_Z - .026), (s + .000, .057, AX_Z - .014), (s + .080, .058, AX_Z - .002), (s + .165, .057, AX_Z), (s + .185, .057, AX_Z), (s + .245, .064, AX_Z), (s + .330, .076, AX_Z), (s + .405, .085, AX_Z), (s + .430, .087, AX_Z)]
        m = max(0, a - 1.1); self.arm_r = [.050 * a ** .5, .0525 * a ** .75, .0525 * a + m * .010, .0425 * a, .0420 * a, .0470 * a + m * .004, .0375 * a, .0290 * a ** .5, .0275 * a ** .4]; self.arm_r = [r * (1 + (g('fore') - 1) * k) for r, k in zip(self.arm_r, (0, 0, .25, .7, .9, 1, 1, .9, .7))]
        if a > 1.6: self.arm_r[6:] = [max(r, q * g('hand')) for r, q in zip(self.arm_r[6:], (.0385, .0310, .0290))]  # kalın bilek avuca basamaksız geçer
        L = g('leg'); hx_ = .092 * h ** .5; self.leg_path = [(hx_, .046, .925), (.100, .050, .80), (.109, .058, .66), (.1155, .079, .535), (.118, .066, .40), (.1205, .058, .22), (.121, .060, .075)]
        self.leg_r = [.094 * h, .086 * L * h ** .4, .073 * L, .0585 * L, .0590 * L, .0450 * L * (g('ankle') * .5 + .5), .0370 * L * g('ankle')]
        hip, thigh = hx_ + .094 * h, .100 + .086 * L * h ** .4; T = self.loft.t; low = [(z, max(hip, thigh) + e, .116 * h + q * k, bk * h, .047) for z, e, k, bk in ((.70, .014, .46, .118), (.78, .014, .50, .122), (.86, .013, .56, .128), (.93, .009, .64, .126))]
        ball = lambda z: math.sqrt(max((.094 * h) ** 2 - (z - .925) ** 2, 0))  # geniş kalça bacağı ceketi delmesin
        self.coat_loft = Loft(low + [(r[0], max(r[1] + (.016 if r[0] < 1.03 else 0), hx_ + ball(r[0]) + .024 if h > 1.1 and r[0] < 1.05 else 0), max(r[2], ball(r[0]) + .030 if h > 1.1 else 0), max(r[3], ball(r[0]) + .020 if h > 1.1 else 0), r[4]) for r in T if r[0] > .97], 2.35)  # ceket, kazak: pantolonun dışından iner
        self.pant_r = [r * (1 + (g('pant') - 1) * k) for r, k in zip([.094 * h, .086 * L * h ** .4, .076 * L, .0675 * L, .0640 * max(L, .90), .0615 * max(L, .96), .0605 * max(L, 1.)], (0, .2, .7, 1, 1, 1, 1))]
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
def stack_folds(amp, hem):
    """Ayakkabının üstüne yığılan bol paça: şişkin boğum, araları keskin kırık."""
    def d(x, f, z):
        a = np.arctan2(np.abs(x) - .1225, f - .06); t = z - hem; e = sstep(-.004, .030, t) * sstep(.34, .09, t); ph = (t + .012 * np.sin(a + .5) + .007 * np.sin(2 * a + 1.9) + .004 * np.sign(x)) / (.052 + .10 * clamp(t))
        return amp * e * (.55 + .85 * np.abs(np.sin(np.pi * ph)) ** .75 * (.75 + .25 * np.cos(a)))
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
    k = fig.b['hand']; kl = k * fig.b['palm']; W = V(.568 + fig.ds, .086, AX_Z); F = Field(.0019, mirror=False); J = joints(fig); th = k
    if x0 is not None: F.add(fig.arm(0).keep(lambda x, f, z: np.maximum(x0 - x, x - (.568 + fig.ds + .004)))); F.push(lambda x, f, z: .0004 * wob(x, f, z, .8), (0, -.1, 1.3), (.60 + fig.ds, .2, 1.6))  # açık kol: el ile tek parça, dikiş görünmez
    F.add(tube([W + V(-.050, 0, 0), W + V(-.010, 0, 0), W + V(.020, .002, 0)], [fig.arm_r[7], fig.arm_r[8] * .98, .0285 * k], .01))
    F.add(ell(W + V(.075 * kl, -.002, .001), (.062 * kl, .0435 * k, .0195 * k)), .022)
    F.add(ell(W + V(.048 * kl, .026 * k, -.010), (.036 * kl, .020 * k, .0175 * k)), .016); F.add(ell(W + V(.060 * kl, -.030 * k, -.008), (.040 * kl, .015 * k, .0155 * k)), .014)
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
        p = W + V(base[0] * fig.b['palm'], base[1], base[2]) * k; a = math.radians(ang); u = V(math.cos(a), math.sin(a), 0); pts = [p]
        for i, s in enumerate(np.array(seg) * fig.b['fing']): u2 = u + V(0, 0, -.05 - .07 * i); pts.append(pts[-1] + u2 / np.linalg.norm(u2) * s * k * fig.b['palm'])
        out[n] = pts
    fl = .35 + .65 * fig.b['fing']; o = .052 * fig.b['palm']; out['Thumb'] = [W + V(o, .048, -.012) * k, W + V(o + .034 * fl, .048 + .024 * fl, -.018) * k, W + V(o + .060 * fl, .048 + .038 * fl, -.022) * k]; return out

def shoe(fig, kind):
    """Bir ayakkabı (x>0), zemin z=0. Dönüş: [(ad, Field, boya, üçgen)]."""
    x = .1225; F = Field(.0022, mirror=False); S = Field(.0024, mirror=False); L = Field(.0018, mirror=False); w = {'heel': .84, 'loafer_w': .86, 'boot': 1.10, 'sneaker': 1.04}.get(kind, 1.) * (1.08 if fig.b['leg'] > 1.12 else 1.) * fig.b['shoe']
    toe = {'dress': .270, 'heel': .235, 'boot': .272, 'sneaker': .268, 'loafer_w': .240}.get(kind, .265) + .070 * (fig.b['shoe'] - 1); lift = .030 if kind == 'heel' else 0.; sole = {'heel': .008, 'boot': .030, 'sneaker': .027, 'dress': .016}.get(kind, .016)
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
    ank = ell((x, .046, .072 + lift), (.040 * w, .052, .060)); body = union([ank, ell((x + .001, .105, .050 + lift * .55), (.0470 * w, .070, .046)), ell((x + .005, toe - .062, .034 + sole * .4), (.0560 * w, .062, .0345 if kind != 'heel' else .028))], .035)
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
