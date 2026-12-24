"""Kalabalığın kalan yüzleri (#191): 8 yeni kişi ve herkesin renk çeşitleri.

Yeni kişi = FACES + BODY + WEAR (hangi kalıbın hangi parçaları) + HAIR; renkler PAINT'te. Kalıplar wardrobe.py'de.
VARIANTS: aynı heykelin öteki kıyafet, saç ve ten renkleri; her biri ayrı renk dokusu olur (CH_<id>_2.png, _3.png).
"""
import math, random
import numpy as np
from sculpt import *
from heads import *

def hx(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
LIGHT, FAIR, TAN, OLIVE, RUDDY, OLD = (hx(c) for c in ('eab392', 'f0bc9c', 'd89c74', 'dca37c', 'e2a07e', 'dda586'))
BROWN, DEEP, PALE = hx('b5764e'), hx('7d4c33'), hx('f4c9ae')

NEW = ('aunt', 'mechanic', 'jogger', 'rocker', 'office_woman', 'hipster', 'tourist', 'curly_woman', 'diva')
LOOSE = ('aunt', 'office_woman', 'rocker', 'jogger')  # boyna inen saç / örtü: alt ucu boyunla döner

FACES = {
    'aunt': dict(face=dict(w=1.07, jaw=.055, chin=.022, chin_z=.010, cheek=.031, cheek_f=.073, cheek_z=.066, jowl=.55, nose_f=.123, nose_r=.0142, nose_w=.0108, nose_z=.079, brow=.0060, open_u=.0104, open_l=.0078, eye_r=.0205, mouth_w=.024, smile=.007, lip_u=.0034, lip_l=.0044, neck=.050, age=.95, ear=.9), skin=RUDDY, iris=hx('4f3a26'), hair=hx('9a938c'), blush=.9, lash=.5, lips=hx('b56a5c')),
    'mechanic': dict(face=dict(w=1.10, jaw=.060, jaw_z=.028, chin=.026, chin_z=.000, chin_f=.094, cheek=.026, cheek_z=.068, nose_f=.133, nose_r=.0190, nose_w=.0142, bridge=.0098, brow=.0118, open_u=.0098, eye_x=.0362, mouth_w=.027, smile=.006, neck=.066, age=.35, ear=1.12, crown=.004), skin=TAN, iris=hx('3a2a1a'), hair=hx('3a2620'), blush=.55),
    'jogger': dict(face=dict(w=.95, jaw=.042, chin=.0160, chin_z=.004, cheek=.0225, cheek_z=.076, nose_f=.121, nose_r=.0112, nose_z=.084, nose_w=.0088, bridge=.0058, brow=.0060, open_u=.0126, open_l=.0084, eye_r=.0216, eye_w=.0218, tilt=.10, smile=.0090, mouth_w=.0255, lip_u=.0046, lip_l=.0058, neck=.041, ear=.90), skin=OLIVE, iris=hx('4a2f1a'), hair=hx('221813'), blush=.65, lash=1., lips=hx('bf5a50')),
    'rocker': dict(face=dict(w=.94, jaw=.046, chin=.021, chin_z=-.008, jaw_z=.024, nose_f=.134, nose_r=.0138, nose_z=.076, hook=.005, bridge=.0088, cheek=.0170, cheek_z=.076, brow=.0102, open_u=.0092, open_l=.0072, mouth_w=.025, smile=.001, lip_u=.0032, neck=.047, age=.40, crown=.004), skin=PALE, iris=hx('4d6a78'), hair=hx('b98f52'), blush=.35, stubble=(hx('8a6a4a'), .45)),
    'office_woman': dict(face=dict(w=.98, jaw=.046, chin=.0175, chin_z=.004, cheek=.0245, cheek_z=.075, nose_f=.122, nose_r=.0132, nose_z=.080, nose_w=.0112, bridge=.0064, brow=.0062, open_u=.0118, open_l=.0084, eye_r=.0214, eye_w=.0216, tilt=.05, smile=.0050, mouth_w=.0255, lip_u=.0050, lip_l=.0064, neck=.042, ear=.90, age=.10), skin=BROWN, iris=hx('2e1c12'), hair=hx('1a1312'), blush=.45, lash=1., lips=hx('9c3b3c')),
    'hipster': dict(face=dict(w=.98, jaw=.049, chin=.021, chin_z=-.002, nose_f=.128, nose_r=.0148, nose_w=.0126, bridge=.0080, cheek=.0205, brow=.0094, open_u=.0112, open_l=.0080, mouth_w=.026, smile=.0060, lip_u=.0042, lip_l=.0054, neck=.049, ear=1.0), skin=DEEP, iris=hx('24150d'), hair=hx('15100f'), blush=.3),
    'tourist': dict(face=dict(w=1.03, jaw=.050, chin=.020, chin_z=.004, cheek=.0260, cheek_z=.072, nose_f=.130, nose_r=.0165, nose_w=.0124, bridge=.0072, brow=.0074, open_u=.0118, mouth_w=.029, smile=.0105, lip_u=.0032, neck=.051, ear=1.15, ear_out=.008, age=.30), skin=hx('f0a98c'), iris=hx('5b8296'), hair=hx('c4632a'), blush=1., freckles=.8),
    'curly_woman': dict(face=dict(w=.98, jaw=.045, chin=.0175, chin_z=.006, cheek=.0265, cheek_z=.075, nose_f=.119, nose_r=.0138, nose_z=.081, nose_w=.0122, bridge=.0052, brow=.0058, open_u=.0132, open_l=.0088, eye_r=.0222, eye_w=.0224, tilt=.07, smile=.0100, mouth_w=.0265, lip_u=.0056, lip_l=.0068, neck=.041, ear=.88), skin=hx('925a3b'), iris=hx('2a170d'), hair=hx('2b1a14'), blush=.4, lash=1., lips=hx('a8433f')),
    # ünlü konuk (rastgele olay, docs/30): kalabalıkta gezmez, renk çeşidi yok
    'diva': dict(face=dict(w=.97, jaw=.044, chin=.0170, chin_z=.004, cheek=.0265, cheek_z=.078, nose_f=.120, nose_r=.0108, nose_z=.083, nose_w=.0086, bridge=.0056, brow=.0056, open_u=.0122, open_l=.0084, eye_r=.0218, eye_w=.0222, tilt=.12, smile=.0085, mouth_w=.0265, lip_u=.0058, lip_l=.0072, neck=.040, ear=.86, age=.12), skin=FAIR, iris=hx('3f6b52'), hair=hx('8e3a1e'), blush=.8, lash=1., lips=hx('b3202c')),
}
BODY = {
    'aunt': dict(sw=.150, arm=1.12, leg=1.02, chest=1.12, waist=1.24, hip=1.26, bust=.042, belly=.030, hand=.92, scale=.905),
    'mechanic': dict(sw=.190, arm=1.26, leg=1.12, chest=1.20, waist=1.30, hip=1.12, belly=.060, hand=1.14, scale=1.035),
    'jogger': dict(sw=.146, arm=.80, leg=.92, chest=.90, waist=.84, hip=1.02, bust=.026, hand=.88, scale=.985),
    'rocker': dict(sw=.162, arm=.84, leg=.84, chest=.94, waist=.92, hip=.92, hand=1.02, scale=1.065, neck_up=-.024),
    'office_woman': dict(sw=.148, arm=.84, leg=.94, chest=.95, waist=.90, hip=1.08, bust=.030, hand=.90, scale=1.0),
    'hipster': dict(sw=.166, arm=.94, leg=.94, chest=1.0, waist=.96, hip=.96, hand=1.02, scale=1.02),
    'tourist': dict(sw=.168, arm=.98, leg=1.0, chest=1.06, waist=1.18, hip=1.06, belly=.045, hand=1.02, scale=1.075, neck_up=-.028),
    'curly_woman': dict(sw=.143, arm=.84, leg=.92, chest=.94, waist=.92, hip=1.08, bust=.032, hand=.88, scale=.945),
    'diva': dict(sw=.146, arm=.86, leg=.96, chest=.98, waist=.92, hip=1.14, bust=.038, hand=.88, scale=1.03),
}
# kalıp, alınmayan parçalar
WEAR = {
    'aunt': ('housewife', {'onluk', 'kuşak', 'askı', 'cep', 'dugme', 'yaka', 'chest', 'kıvrık'}),
    'mechanic': ('courier', {'yelek', 'cep1', 'cep2', 'kapak', 'kapak2', 'kemer', 'toka'}),
    'jogger': ('tracksuit_youth', set()),
    'rocker': ('glutton', {'gömlekyaka', 'dugme', 'manşet'}),
    'office_woman': ('suit_clerk', {'kravat', 'mendil', 'kolduğme'}),
    'hipster': ('student', {'çanta', 'askı', 'fermuar'}),
    'tourist': ('gang_member', {'yelek', 'dugme', 'cep', 'zincir', 'pantolon'}),
    'curly_woman': ('housewife', {'onluk', 'kuşak', 'askı', 'cep', 'dugme'}),
    'diva': ('housewife', {'onluk', 'kuşak', 'askı', 'cep', 'dugme', 'yaka', 'kıvrık'}),
}
HIDE = {'jogger': .940, 'rocker': .925, 'office_woman': .860, 'hipster': .955, 'tourist': .945}
LONG_SLEEVE = ('aunt', 'diva')
# tür, renk, taban, bağcık, parlaklık
SHOES = {'aunt': ('loafer_w', hx('4a3a34'), hx('2a2220'), None, .35), 'jogger': ('sneaker', hx('f0ece4'), hx('e8785a'), hx('e8785a'), .25), 'rocker': ('boot', hx('1c1a1c'), hx('141214'), hx('3a383c'), .5),
         'office_woman': ('heel', hx('2a2224'), hx('1a1416'), None, .55), 'diva': ('heel', hx('c99a3a'), hx('8a6420'), None, .7), 'hipster': ('boot', hx('8a5a34'), hx('3a2a1e'), hx('d8b98a'), .3), 'tourist': ('sneaker', hx('d8cdb4'), hx('b89a6a'), hx('8a6a42'), .15),
         'curly_woman': ('sneaker', hx('f2efe8'), hx('ece6da'), hx('f6f2ea'), .25), 'mechanic': ('boot', hx('4f3826'), hx('231c18'), hx('a98a5a'), .3)}

# ---- saç, sakal, başlık ----
def beard(P, R, full=1.):
    """Sakal: çenenin üstünde kalın kabuk, ağız açıkta; çeneyle birlikte oynar."""
    F = Field(.0016, mirror=False); m = mass(P); mz, mf, mw = P['mouth_z'], P['mouth_f'], P['mouth_w']
    skin = union([m, ell((0, .084, -.004 - .012 * full), (.034, .030, .030 + .012 * full))], .03)
    fur = lambda x, f, z: .0016 * np.sin(np.arctan2(x, f - .02) * 46 + 9 * np.sin(z * 90)) + .0014 * np.sin(z * 520 + 5 * np.sin(x * 160)) + .0012 * wob(x, f, z, 3., 2)
    edge = lambda x, f, z: np.maximum((z - (mz + .004 + 1.05 * np.maximum(np.abs(x) - .034, 0))) * .7, (-.004 - f) * .8)
    F.add(skin.grow(.0050 + .0045 * full).warp(fur).cut(skin.grow(-.004), k=.001).keep(edge, k=.007))
    F.sub(ell((0, mf + .004, mz - .0005), (mw * 1.10, .022, .0098)), .004)
    for s in (-1, 1): F.add(strand([(0, mf + .0070, mz + .0165), (s * mw * .6, mf + .0040, mz + .0135), (s * mw * 1.12, mf - .0110, mz + .002), (s * mw * 1.25, mf - .018, mz - .016)], .0080, .0062, (0, 1, .1), 1.15, 11, .7, 3), .004)
    return F

def _brows(who, P, col):
    t = {'aunt': (.0040, .0052, -.0050, 1, 0), 'mechanic': (.0092, .0030, .001, 1, 1.), 'jogger': (.0044, .0062, -.0050, 1, 0), 'rocker': (.0064, .0020, .001, 1, 0), 'office_woman': (.0044, .0062, -.0045, 1, 0),
         'hipster': (.0072, .0034, -.003, 1, 0), 'tourist': (.0054, .0060, -.0075, 1, 0), 'curly_woman': (.0044, .0070, -.0070, 1, 0), 'diva': (.0040, .0078, -.0060, 1, 0)}[who]
    return brows(P, *t), col, 'hair'

def _curtain(S, F, R, part, low, wave, width, n=9, front=.2, r0=.0225):
    """Omza inen saç: iç kütle + yan yana geniş tutamlar."""
    F.add(S.cover(line_of([(0, 50), (30, 42), (56, 8), (70, -14), (180, -45)]), .009))
    F.add(union([ell((0, -.032, .085), (.098, .090, .100)), ell((0, -.040, .010 + low * .35), (.094, .072, .070 - low * .35))], .03).cut(ell((0, .060, .060), (.074, .085, .135)), cap((0, -.004, -.16), (0, .0, .05), .050), k=.01), .01)
    for s in (-1, 1):
        for i in range(n):
            t = i / (n - 1); az = s * (48 + 130 * t); a = math.radians(az); u = V(math.sin(a), math.cos(a), 0); q = V(-u[1], u[0], 0) * s; ph = R.uniform(-.006, .006); near = 1 if t < front else 0
            def at(r, z, w): return V(0, -.012 - .018 * near, 0) + u * V(.094, .100, 0) * r + V(0, 0, z + ph) + q * w * wave
            path = [S.sag(part + s * 3, 54 + 92 * t, -.004), S.at(s * (44 + 112 * t), 50 - 8 * (1 - t), .013), at(1.09, .138, .3), at(width, .085, -1), at(width * .98, .035, 1), at(width * 1.0, (low + .035) * .5, -.8), at(width * .95, low, .5)]
            F.add(strand(path, r0, .0085, u, 1.10, 24, .48, 3), .004)

def hair(who, S, P, col):
    out = {}; R = random.Random(who); F = Field(.0017, mirror=False); L = lambda *a, **k: F.add(lock(S, *a, **k), .0012); c = S.c
    if who == 'aunt':  # örtünün önünden görünen ayrık saç
        for s in (-1, 1): L([(s * 2, 58, .002), (s * 22, 48, .004), (s * 46, 26, .003)], .0100, .0060)
        F.add(S.cover(line_of([(0, 52), (40, 40), (60, 26), (180, 26)]), .003))
    elif who == 'mechanic':  # dazlak: yanlarda ince gölge
        F = Field(.0016); F.add(S.cover(line_of([(0, 95), (60, 95), (76, -16), (90, 4), (108, -18), (180, -34)]), .0022).keep(lambda x, f, z: z - c[2] - .030, k=.004))
    elif who == 'jogger':
        F.add(S.cover(line_of([(0, 46), (35, 38), (58, 8), (76, -14), (94, 2), (110, -24), (180, -36)]), .005)); knot = S.at(180, 30, .012)
        for i in range(-9, 10):
            a = i * 9.5; b = S.at(a if abs(a) < 90 else 90 * (1 if a > 0 else -1), 46 - abs(i) * 5.4, .001)
            F.add(strand([b, S.at(a * 1.15, 62 - abs(i) * 3.6, .006), S.at(180 - (90 - abs(a)) * .2 * (1 if a > 0 else -1), 60 - abs(i) * 3, .008), knot], .0095, .0060, b - c, 1.1, 14, .5, 3), .002)
        for i in range(9):  # atkuyruğu
            a = i * 2 * math.pi / 9; d = V(math.cos(a), .5 * math.sin(a), 0)
            F.add(strand([knot, knot + V(0, -.040, .016) + d * .012, knot + V(0, -.066, -.030) + d * .024, knot + V(0, -.058, -.100) + d * .022, knot + V(0, -.040, -.160) + d * .006], .0110, .0040, d + V(0, -.3, 0), 1.45, 16, .7, 3), .003)
        for s in (-1, 1): F.add(strand([S.at(s * 58, 20, .003), S.at(s * 66, -4, .009), S.at(s * 62, -26, .006), S.at(s * 67, -44, .011)], .0060, .0016, (s, .3, 0), 1.3, 14, .6, 2), .001)
        T = Field(.0014, mirror=False); T.add(ring(knot + V(0, -.010, .004), .0125, .0062, (0, -1, .35))); out['tie'] = (T, 'BAND', 'cotton')
    elif who == 'rocker': _curtain(S, F, R, 2, -.088, .008, 1.10, 9, .2, .0205)
    elif who == 'office_woman':
        _curtain(S, F, R, -14, -.004, .003, 1.16, 9, .1, .0250)
        for i in range(-5, 6): a = i * 8.5; L([(a * .7 - 8, 74, .006), (a * .95 - 3, 54, .012), (a, 33 - abs(i) * .8, .006)], .0125, .0060, 1.1)  # perçem
    elif who == 'hipster':
        F.add(S.cover(line_of([(0, 41), (34, 38), (52, 24), (66, -4), (76, -14), (90, 4), (108, -18), (180, -34)]), .0030)); knot = S.at(180, 58, .018)
        for i in range(-8, 9):
            a = i * 6.4; L([(a, 43 + abs(i) * .5, .000), (a * 1.05, 62, .012), (a * 1.1, 92, .012), (a * .6, 122, .010)], .0100, .0070, 1.15, 12, flat=.55, ridge=3, sag=True)
        for i in range(12): a = i * 2.4; F.add(curl(knot + V(math.cos(a) * .013, math.sin(a) * .010, .006 * math.sin(i * 1.7)), .017, V(math.cos(a), math.sin(a), .5), 1.5, .0085, .5, i), .003)
        out['sakal'] = (beard(P, R, .8), col, 'hair')
    elif who == 'tourist':
        F.add(S.cover(line_of([(0, 44), (30, 40), (52, 22), (66, -4), (78, -20), (92, 0), (108, -22), (180, -40)]), .006))
        for s in (-1, 1):
            for e in range(-30, 30, 8):
                for az in (66, 92, 118, 144, 168):
                    if e < {66: -8, 92: 4, 118: -14}.get(az, -30): continue
                    j = R.uniform(-5, 5); L([(s * (az + j), e, .001), (s * (az + 14 + j), e - 6, .010), (s * (az + 26 + j), e - 16, .008)], .0095, .0030)
        out['stache'] = (moustache(P, .046, .0100, .004, .007), col, 'hair')
    elif who == 'curly_woman':
        ln = line_of([(0, 47), (30, 42), (52, 24), (66, 2), (80, -20), (180, -46)]); F.add(S.cover(ln, .036).warp(lambda x, f, z: .004 * wob(x, f, z, 2.2, 3)))
        big = Scalp(P); big.r = S.r + .030
        def one(a, e):
            q = abs((a + 180) % 360 - 180)
            if e < ln(q) + 2: return None
            r = R.uniform(.013, .019); p = big.at(a, e, R.uniform(-.002, .008)); return curl(p, r, (p - c) + V(R.uniform(-.06, .06), R.uniform(-.06, .06), R.uniform(-.05, .05)), 1.6, .0085 * R.uniform(.9, 1.15), .5, R.uniform(0, 6))
        e, row = -44, 0
        while e < 88:
            da = 13.5 / max(.22, math.cos(math.radians(e))); a = -180 + (row % 2) * da / 2
            while a < 180:
                s = one(a + R.uniform(-2, 2), e + R.uniform(-2, 2))
                if s is not None: F.add(s, .003)
                a += da
            e += 11.5; row += 1
    if who == 'mechanic': out['sakal'] = (beard(P, R, 1.35), col, 'hair')
    if who == 'tourist': F.sub(rbox(c + V(0, 0, .022 + .207), (.3, .3, .2), .001), .002)
    elif who == 'diva':  # tepede toplanmış kabarık topuz, alında dalga
        F.add(S.cover(line_of([(0, 46), (35, 38), (58, 10), (76, -12), (94, 2), (110, -22), (180, -34)]), .006)); knot = S.at(180, 74, .030)
        for i in range(-9, 10):
            a = i * 9.5; q = 1 if a > 0 else -1; b = S.at(a if abs(a) < 90 else 90 * q, 46 - abs(i) * 5.2, .002)
            F.add(strand([b, S.at(a * 1.1, 64 - abs(i) * 3.4, .016), S.at(a * 1.25, 82 - abs(i) * 2., .020), knot], .0125, .0085, b - c, 1.1, 14, .55, 3), .003)
        for i in range(-6, 7): a = i * 14; L([(180 + a, -32 + abs(i) * 2, .004), (180 + a * .9, 10, .012), (180 + a * .5, 48, .016), (180 + a * .2, 70, .020)], .0125, .0090, 1.1)
        for k, (rad, n, up) in enumerate(((.040, 11, .0), (.026, 8, .022), (.010, 4, .038))):
            for i in range(n): a = i * 2 * math.pi / n + k; F.add(curl(knot + V(math.cos(a) * rad, math.sin(a) * rad * .85, up), .021, V(math.cos(a), math.sin(a), .6 + .5 * k), 1.5, .0105, .5, i), .004)
        for s in (-1, 1): F.add(strand([S.at(s * 62, 14, .004), S.at(s * 70, -10, .012), S.at(s * 66, -34, .007), S.at(s * 73, -54, .014)], .0072, .0020, (s, .3, 0), 1.3, 14, .6, 2), .001)
    if who not in LOOSE + ('curly_woman',):
        for s in (-1, 1): F.sub(ell((s * (.078 * P['w'] + P['ear_out'] * .4 + .014), -.004, .100), (.026, .020, .030)), .001)
    out['hair'] = (F, col, 'hair'); out['brows'] = _brows(who, P, tuple(v * .8 for v in col) if who in ('aunt', 'tourist') else col); return out

def headgear(who, S, P):
    out = {}; c = S.c
    if who == 'aunt':  # başörtüsü: yüzü çevreler, çene altında bağlanır
        F = Field(.0021, mirror=False); shell = union([ell(c + V(0, -.004, .006), S.r + V(.013, .015, .013)), ell((0, -.004, .050), (.088, .078, .085)), tube([(0, -.004, .02), (0, -.004, -.060), (0, .000, -.118)], [.066, .076, .112], .02)], .035)
        fold = lambda x, f, z: .0026 * np.sin(np.arctan2(x, f + .02) * 11 + z * 40) * sstep(.12, .02, z) * sstep(-.105, -.050, z) + .0012 * wob(x, f, z, 1.2, 3)
        F.add(shell.warp(fold).cut(union([ell(c, S.r + .004), mass(P).grow(.004), tube([(0, -.008, .02), (0, -.008, -.16)], [.056, .068])], .02), k=.002).cut(ell((0, .105, .100), (.066 * P['w'], .080, .098)), k=.010).keep(lambda x, f, z: -.108 - .10 * np.abs(x) - z, k=.004))
        k = V(0, .074, -.046); F.add(ell(k, (.017, .014, .015)), .008)
        for s in (-1, 1): F.add(strand([k, k + V(s * .020, .010, -.030), k + V(s * .036, .012, -.070)], .012, .020, (0, 1, .15), 1.1, 9, .30, 1.5), .004)
        out['cap'] = (F, 'SCARF', 'cotton')
    if who == 'jogger':
        B = Field(.0019); m = union([mass(P), ell(c, S.r + .003)], .008); B.add(m.grow(.0095).cut(m.grow(.001), k=.001).keep(lambda x, f, z: np.abs(z - c[2] - .036 - .05 * f) - .0120, k=.006)); out['cap'] = (B, 'BAND', 'terry')
    if who == 'rocker':  # alnında bandana
        B = Field(.0019); m = union([mass(P), ell(c, S.r + .010)], .008); B.add(m.grow(.0105).cut(m.grow(.001), k=.001).keep(lambda x, f, z: np.abs(z - c[2] - .028 - .06 * f) - .0170, k=.006)); out['cap'] = (B, 'BANDANA', 'cotton')
    if who == 'office_woman': fr, gl = glasses(P, .0262, .0019, 'round'); out['frame'] = (fr, hx('7a2f35'), 'gloss')
    if who == 'tourist':  # balıkçı şapkası
        F = Field(.0021); z0 = c[2] + .030; crown = Loft([(z0 - .004, .0930, .1120, .1120, -.004), (z0 + .040, .0905, .1085, .1085, -.004), (z0 + .082, .0800, .0960, .0960, -.004)], 2.2).shape(0, z0 - .004, z0 + .084, .016); F.add(crown)
        F.add(Shape(lambda x, f, z: smax(np.abs(z - (z0 + .004 - .62 * np.maximum(np.hypot(x / .95, (f + .004) / 1.12) - .092, 0))) - .0030, np.hypot(x / .150, (f + .004) / .172) * .15 - .15, .003), (-.155, -.19, z0 - .05), (.155, .18, z0 + .02)), .008)
        F.sub(ell(c + V(0, 0, .004), (.0865, .106, .090)), .002); F.push(lambda x, f, z: -.0010 * (np.sin(np.hypot(x / .95, f / 1.12) * 900) > .7) * (z < z0 + .002), (-.16, -.2, z0 - .06), (.16, .2, z0 + .02)); out['cap'] = (F, 'HAT', 'cotton')
        fr, gl = glasses(P, .0265, .0021, 'square'); out['frame'] = (fr, hx('2f6f78'), 'gloss'); out['lens'] = (gl, hx('1d2a33'), 'glass')
    if who == 'diva':  # iri güneş gözlüğü, altın küpe
        fr, gl = glasses(P, .0300, .0030, 'round')
        for k in range(3): fr.add(ell((.078 * P['w'] + .006, .000, .058 - k * .015), (.0052 + .001 * k,) * 3), .001)
        out['frame'] = (fr, hx('d0a040'), 'metal'); out['lens'] = (gl, hx('3a2420'), 'glass')
    if who == 'curly_woman':
        E = Field(.0012)
        E.add(ring((.078 * P['w'] + .010, .000, .048), .0150, .0018, (1, 0, .1))); out['frame'] = (E, hx('d0a040'), 'metal')
    return out

HAIR_TRIS = {'aunt': 700, 'mechanic': 900, 'jogger': 4200, 'rocker': 4800, 'office_woman': 4800, 'hipster': 3600, 'tourist': 2600, 'curly_woman': 7000, 'diva': 6200}

# ---- kıyafet: kalıptan ayrılan parçalar ve boyalar ----
def band_stripes(w, a, b, period=.085, width=.040, weave='knit', gloss=.06):
    """Enine kalın çizgi (kolda boyuna sarar)."""
    fa = w.flat(a, weave, gloss, .06)[0]
    def p(x, f, z): v = np.where((np.abs(x) > .172 + .30 * np.maximum(1.42 - z, 0)) & (z > 1.26), np.abs(x) + .030, z); return w.mixc(fa(x, f, z), b, w.stripes_at(v, period, width, .0008))
    return p, weave, gloss

def tropic(w, base, petal, leaf):
    fb = w.flat(base, vary=.05)[0]
    def p(x, f, z):
        u, v = w.wrap_all(x, f, z); c = fb(x, f, z)
        du, dv, r = w.cells(u, v, .088, 7); t = np.arctan2(dv, du) + r * 6.28; d = np.hypot(du, dv)
        for k in (.4, 2.5, 4.6): c = w.mixc(c, leaf, sstep(1.06, .94, np.hypot((du * np.cos(r * 6 + k) + dv * np.sin(r * 6 + k) - .026) / .018, (-du * np.sin(r * 6 + k) + dv * np.cos(r * 6 + k)) / .0062)))
        c = w.mixc(c, petal, sstep(1.05, .94, d / (.0215 * (.55 + .45 * np.abs(np.cos(2.5 * t)))))); return w.mixc(c, hx('f3d060'), sstep(.0056, .0046, d))
    return p, 'cotton', .16

def sequin(w, base, shine):
    """Payet: sık, parlak pullar."""
    return w.dots(base, shine, .0150, .0044, w.wrap_all)[0], 'cotton', .62

def paints(w, who):
    """Parça adı -> boya. w = wardrobe modülü."""
    F, D, S = w.flat, w.denim, w.seamed
    return {
        'aunt': lambda: {'elbise': w.floral(hx('5a3f5e')), 'etek': w.floral(hx('5a3f5e')), 'örgüyelek': F(hx('8f9a72'), 'knit', .07, .09)},
        'mechanic': lambda: {'tişört': F(hx('d9d2c4'), 'cotton', .14, .08), 'yaka': F(hx('d0c8b8')), 'kargo': F(hx('34506e'), 'twill', .12, .10), 'kargocep': S(F(hx('38567a'), 'twill', .12), [lambda x, f, z: z - .70]), 'askı': F(hx('b5402e'), 'twill', .2)},
        'jogger': lambda: _track(w, hx('d9644f'), hx('f6ead8'), hx('2b2f3a'), 'jogger'),
        'rocker': lambda: {'ceket': S(F(hx('242226'), 'leather', .48, .12), [lambda x, f, z: x + (f > 0) * 9]), 'cekyaka': F(hx('2b292e'), 'leather', .5, .1), 'bel': F(hx('1e1c20'), 'leather', .4), 'polo': _print(w, hx('5a1f26'), hx('e8dcc4')), 'pantolon': D(hx('2c3a52')), 'kemer': F(hx('1a1618'), 'leather', .5), 'toka': F(w.SILVER, 'none', .8, 0)},
        'office_woman': lambda: {n: F(np.array(hx('1f5f63')) * k, 'twill', .2, .07) for n, k in (('ceket', 1), ('yaka', 1.1), ('cekyaka', 1.06), ('kapak', 1.05))} | {'pantolon': F(hx('d9cdb8'), 'twill', .16, .05), 'gömlek': F(hx('f0e2d0'), 'cotton', .25), 'gömlekyaka': F(hx('f0e2d0'), 'cotton', .25), 'manşet': F(hx('f0e2d0')), 'dugme': F(w.GOLD, 'none', .7, 0)},
        'hipster': lambda: {'kazak': band_stripes(w, hx('e6dcc6'), hx('28425f')), 'yaka': F(hx('28425f'), 'knit', .06), 'kot': D(hx('2a2c33'), hx('6a6a70'))},
        'tourist': lambda: {n: tropic(w, hx('1f7f8c'), hx('f2efe2'), hx('2f9a6a')) for n in ('gömlek', 'kıvrık', 'yaka')} | {'şort': F(hx('cbb287'), 'twill', .14, .07), 'çorap': F(hx('f1ede4'), 'knit', .06), 'kamera': F(hx('242428'), 'none', .35, .02), 'mercek': F(hx('0f1420'), 'none', .8, 0), 'kayış': F(hx('8a3b2a'), 'leather', .3)},
        'curly_woman': lambda: {n: w.dots(hx('e0a52e'), hx('fbf3e0'), .034, .0062, w.wrap_all) for n in ('elbise', 'etek', 'kıvrık', 'yaka')} | {'kemer2': F(hx('7a3a24'), 'leather', .35)},
        'diva': lambda: {n: sequin(w, hx('0f6b52'), hx('5fe0b0')) for n in ('elbise', 'etek')},
    }[who]()

def _track(w, c, line, legs, who):
    fig = w.Fig(who); sw, cuff = fig.b['sw'], w.CUFF(fig); fc, fl = w.flat(c, vary=.06)[0], w.flat(legs, vary=.06)[0]
    def top(x, f, z):
        m = (np.abs(x) > sw - .02) & (z > w.AX_Z) & (np.abs(x) < cuff - .046); q = f - .062; return w.mixc(fc(x, f, z), line, m * clamp(sstep(.0135, .0125, np.abs(q))))
    def leg(x, f, z): return w.mixc(fl(x, f, z), line, (np.abs(x) > .105) * sstep(.0115, .0105, np.abs(f - .062)) * (z < .93))
    return {'üst': (top, 'terry', .16), 'alt': (leg, 'terry', .14), 'kapüşon': w.flat(np.array(c) * .94, 'terry', .14), 'cep': w.flat(np.array(c) * .96, 'cotton', .14), 'ip': w.flat(line, 'none', .1), 'fermuar': w.flat(line, 'none', .5, 0)}

def _print(w, base, ink):
    """Tişört baskısı: göğüste yıldız ve halka."""
    fb = w.flat(base, 'knit', .1, .08)[0]
    def p(x, f, z):
        u, v = x, z - 1.285; d = np.hypot(u, v); t = np.arctan2(u, v); m = sstep(.0030, .0022, np.abs(d - .062)) + sstep(1.05, .95, d / (.030 + .020 * np.cos(5 * t))); return w.mixc(fb(x, f, z), ink, clamp(m) * (f > .05))
    return p, 'knit', .12

def extra(w, who, fig, P):
    """Kalıpta olmayan parçalar. P = Suit.put."""
    T = fig.torso(0); F = w.flat
    if who == 'aunt':
        ve = Field(.0030, mirror=False); ve.add(fig.torso(.019, 1.00, 1.480).cut(fig.torso(.013, .9, 1.6), k=.001).keep(w.open_v(1.52, 1.12, .050, .8), k=.002)); [ve.sub(ell((q * (fig.b['sw'] + .006), .055, 1.432), (.058, .11, .084)), .006) for q in (-1, 1)]
        ve.push(lambda x, f, z: .0012 * np.cos(x * 420) * np.sin(z * 380) - .0026 * np.exp(-(x / .0022) ** 2) * (f > .05) * (z < 1.13), (-.3, -.3, .98), (.3, .5, 1.5)); P('örgüyelek', ve, F((.5, .5, .5), 'knit', .07), 'upper', 2400)
    if who == 'mechanic':
        sb = union([fig.torso(.012, .9, 1.6), cap((0, .05, 1.40), (fig.b['sw'], .058, 1.42), .066, .070)], .03); St = Field(.0021); St.add(panel(sb, [(.078, .950), (.110, .950), (.122, 1.30), (.134, 1.57), (.104, 1.57), (.092, 1.30)], .002, .0032, mirror=True)); St.add(panel(sb, [(.020, .950), (.052, .950), (.134, 1.57), (.104, 1.57)], .002, .0032, front=False, mirror=True), .003); P('askı', St, F((.7, .3, .2), 'twill'), 'upper', 1100)
    if who == 'tourist':
        P('şort', w.trousers(fig, .016, .020, .500, .0050, top=1.0), F((.8, .7, .5), 'twill'), 'legs', 2200)
        lg = Field(.0032); lg.add(fig.leg(0, .055).keep(lambda x, f, z: z - .66)); P('bacak', lg, w.SKIN_OF(who), 'legs', 1100)
        so = Field(.0024); so.add(fig.leg(.0055, .060).keep(lambda x, f, z: z - .300, k=.003)); so.push(lambda x, f, z: .0012 * np.cos(np.arctan2(np.abs(x) - .12, f - .055) * 22), (-.3, -.2, .05), (.3, .3, .32)); P('çorap', so, F((.9, .9, .9), 'knit'), 'legs', 700)
        c0 = w.surf(fig.coat(.012), 0, 1.165, .030); K = Field(.0018, mirror=False); K.add(rbox(c0, (.052, .024, .034), .007)); K.add(rbox(c0 + V(0, -.002, .036), (.020, .016, .009), .004), .003); K.add(ell(c0 + V(.036, 0, .036), (.007, .007, .005)), .001); P('kamera', K, F((.1, .1, .1), 'none', .35), 'chest', 420)
        M = Field(.0016, mirror=False); M.add(cap(c0 + V(0, .020, -.002), c0 + V(0, .040, -.002), .025, .023)); M.sub(ell(c0 + V(0, .068, -.002), (.018, .014, .018)), .001); P('mercek', M, F((.05, .06, .1), 'none', .8), 'chest', 320)
        B = Field(.0020); C = union([fig.torso(.016, .9, 1.6), cap((0, .05, 1.40), (fig.b['sw'], .058, 1.42), .068, .072)], .03); B.add(panel(C, [(.046, 1.170), (.056, 1.170), (.098, 1.42), (.104, 1.57), (.092, 1.57), (.086, 1.42)], .002, .0026, mirror=True)); B.add(panel(C, [(0, 1.415), (0, 1.428), (.092, 1.57), (.104, 1.57)], .002, .0026, front=False, mirror=True), .002); P('kayış', B, F((.5, .2, .15), 'leather'), 'upper', 700)
    if who == 'curly_woman':
        B = Field(.0022); wb = fig.torso(.017, 1.03, 1.10); B.add(Shape(lambda x, f, z: smax(np.abs(wb.fn(x, f, z)) - .0040, np.abs(z - 1.066) - .013, .004), V(-.3, -.3, 1.04), V(.3, .4, 1.10))); P('kemer2', B, F((.4, .2, .1), 'leather'), 'hips', 500)

SCARF_UV = lambda x, f, z: (np.arctan2(x, f + .004) * .100, np.where(z > .13, .13 + .108 * np.arctan2(z - .13, np.hypot(x, f + .004)), z))  # başın çevresini sarar, tepede küre
HAT = {'SCARF': lambda w: w.dots(hx('a8423f'), hx('f3e2cc'), .0230, .0046, SCARF_UV), 'BAND': lambda w: w.flat(hx('f6ead8'), 'terry', .08), 'BANDANA': lambda w: w.dots(hx('a3262c'), hx('f2e6d4'), .0130, .0026, SCARF_UV), 'HAT': lambda w: w.seamed(w.flat(hx('d9c596'), 'cotton', .12, .06), [lambda x, f, z: z - .172])}

# ---- renk çeşitleri: (saç, ten, {parça: boya}); None = aynı kalır ----
def _coat(w, coat, weave, shirt, pants, tie=None, vest=None):
    F = w.flat; d = {n: F(np.array(coat) * k, weave, .14, .08) for n, k in (('ceket', 1), ('yaka', 1.08), ('cekyaka', 1.06), ('kapak', 1.05), ('bel', .86))}
    d |= {n: F(shirt, 'cotton', .2) for n in ('gömlek', 'gömlekyaka', 'manşet', 'polo')}; d['pantolon'] = F(pants, 'twill', .14, .06)
    if tie: d['kravat'] = tie
    return d

def variants(w, who):
    F, D, S, h = w.flat, w.denim, w.seamed, hx; same = lambda names, p: {n: p for n in names}; dress = ('elbise', 'etek', 'kıvrık', 'yaka')
    def tee(c, v, pants): return {'tişört': F(h(c)), 'yaka': F(h(c)), 'yelek': F(h(v), 'twill', .16, .07), 'cep1': F(np.array(h(v)) * 1.06, 'twill'), 'cep2': F(np.array(h(v)) * 1.06, 'twill'), 'kapak': F(np.array(h(v)) * 1.14, 'twill'), 'kapak2': F(np.array(h(v)) * 1.14, 'twill'), 'kargo': F(h(pants), 'twill', .12, .08), 'kargocep': F(np.array(h(pants)) * 1.05, 'twill')}
    def bag(c): return same(('çanta', 'askı'), S(F(h(c), 'twill', .14, .08), [lambda x, f, z: z - 1.327], h('d8c8a8')))
    def knitw(c, blouse, scarf, pants): return {'hırka': F(h(c), 'knit', .08, .08), 'kenar': F(np.array(h(c)) * .85, 'knit', .08), 'bluz': F(h(blouse), 'cotton', .22), 'fular': w.dots(h(scarf), h('f6efe0'), .016, .0032), 'pantolon': F(h(pants), 'twill', .16, .06), 'kemer': F(np.array(h(pants)) * .8, 'twill')}
    V_ = {
        'retired_uncle': lambda: [(h('d8d4cf'), OLIVE, _coat(w, h('5b4632'), 'tweed', h('e8dcc2'), h('4a4a44'), w.plaid(h('2f5a48'), [(h('d9b98a'), 1, .10, 0)], .026, .25, 'twill', math.pi / 4)) | {'cap': w.cap_plaid(h('6a5236'), [(h('3a2c1e'), 1, .16, 0), (h('b08a52'), 1, .06, .5)], .034)}),
                                  (h('5a4a40'), None, _coat(w, h('6d7378'), 'tweed', h('f0ece2'), h('2c3444'), F(h('8a2f2a'), 'twill', .3)) | {'cap': F(h('3a3f46'), 'tweed', .1, .1)})],
        'student': lambda: [(h('8a4a24'), None, {'kazak': F(h('3f6b57'), 'knit', .06, .08), 'yaka': F(h('3a614f'), 'knit', .06), 'kot': D(h('4a4a50'))} | bag('d0a23a')), (h('2a1c16'), BROWN, {'kazak': band_stripes(w, h('b5452f'), h('ead9bd'), .110, .034), 'yaka': F(h('b5452f'), 'knit', .06), 'kot': D(h('7d93ad'))} | bag('2f4a66'))],
        'housewife': lambda: [(h('2a1c18'), OLIVE, same(dress, w.floral(h('2f5470'))) | {'cap': F(h('e6b84a'), 'cotton', .16)}), (h('c79a5a'), FAIR, same(dress, w.dots(h('a63a44'), h('f6e8dc'), .030, .0050, w.wrap_all)) | {'cap': F(h('f0e6d6'), 'cotton', .16)})],
        'courier': lambda: [(h('6b4a2c'), LIGHT, tee('e8e2d4', '6a4a2e', '39424e') | {'cap': F(h('2f5d8a'))}), (h('15100f'), DEEP, tee('d9a23a', '2f4a3a', '4a4038') | {'cap': F(h('2f4a3a'))})],
        'suit_clerk': lambda: [(h('7a4a28'), None, _coat(w, h('6e5a44'), 'twill', h('dfe6ee'), h('6a5640'), F(h('24405f'), 'twill', .32))), (h('1a1413'), BROWN, _coat(w, h('27406a'), 'twill', h('f4f0e8'), h('243a5e'), F(h('d09a3a'), 'twill', .32)))],
        'tracksuit_youth': lambda: [(h('1c1512'), OLIVE, _track(w, h('8f2430'), h('f0e6d4'), h('2a2a2e'), who) | {'cap': F(h('2a2a2e'), 'terry')}), (h('c79a52'), LIGHT, _track(w, h('2f6b4a'), h('f3d15a'), h('2f6b4a'), who) | {'cap': F(h('f3d15a'), 'terry')})],
        'neighbour': lambda: [(h('231916'), OLIVE, knitw('3d5f86', 'f0e8d8', 'c9503c', 'b9a684')), (h('b5522a'), PALE, knitw('c9964a', 'dfe8e2', '3f7a6a', '4a2f3a'))],
        'glutton': lambda: [(h('2a1f1a'), OLIVE, _coat(w, h('4f6a7c'), 'cotton', h('e2cfa6'), h('2f3238'))), (h('b06a32'), LIGHT, _coat(w, h('7a3a30'), 'cotton', h('d8d2c4'), h('5a5a48')))],
        'gang_member': lambda: [(h('6a4a30'), LIGHT, same(('gömlek', 'kıvrık', 'yaka'), F(h('30333a'), 'cotton', .16, .07)) | {'pantolon': F(h('3a3430'), 'twill', .16, .07)}), (h('14100f'), BROWN, same(('gömlek', 'kıvrık', 'yaka'), F(h('d8d0c0'), 'cotton', .16, .07)) | {'yelek': F(h('4a2028'), 'twill', .18, .08), 'cep': F(h('6a3038'), 'twill')})],
        'aunt': lambda: [(None, OLIVE, same(('elbise', 'etek'), F(h('3d4f5c'), 'cotton', .14, .06)) | {'örgüyelek': F(h('b0503c'), 'knit', .07, .09), 'cap': w.dots(h('efe6d4'), h('4a6a86'), .022, .0044, SCARF_UV)}), (h('3a2a22'), LIGHT, same(('elbise', 'etek'), w.floral(h('7a3b32'))) | {'örgüyelek': F(h('4a3a34'), 'knit', .07, .09), 'cap': F(h('2f6a66'), 'cotton', .22, .05)})],
        'mechanic': lambda: [(h('8a4a22'), FAIR, {'tişört': F(h('3f5a48'), 'cotton', .14, .08), 'yaka': F(h('3a5242')), 'kargo': F(h('6a5a42'), 'twill', .12, .1), 'kargocep': F(h('705f46'), 'twill'), 'askı': F(h('2a2622'), 'twill', .2)}), (h('b0aca6'), RUDDY, {'tişört': band_stripes(w, h('ece6d8'), h('26405e'), .040, .016, 'cotton', .14), 'yaka': F(h('26405e')), 'kargo': F(h('2c2e34'), 'twill', .12, .1), 'kargocep': F(h('32343a'), 'twill'), 'askı': F(h('8a6a3a'), 'twill', .2)})],
        'jogger': lambda: [(h('d0a060'), PALE, _track(w, h('4a78a8'), h('f4f0e8'), h('4a78a8'), who) | {'cap': F(h('e87a9a'), 'terry'), 'tie': F(h('e87a9a'))}), (h('17100e'), DEEP, _track(w, h('6a4a8a'), h('f0c24a'), h('24202a'), who) | {'cap': F(h('f0c24a'), 'terry'), 'tie': F(h('f0c24a'))})],
        'rocker': lambda: [(h('4a2c1c'), OLIVE, {'cap': w.dots(h('24405f'), h('e8e0d0'), .0130, .0026, SCARF_UV), 'ceket': F(h('6a4228'), 'leather', .4, .12), 'cekyaka': F(h('724a2e'), 'leather'), 'bel': F(h('54341f'), 'leather'), 'polo': _print(w, h('e4dccb'), h('2a2a2e')), 'pantolon': D(h('5a7396'))}), (h('241c1c'), BROWN, {'cap': F(h('e0a83a'), 'cotton', .16), 'ceket': D(h('4a6488')), 'cekyaka': F(h('d8cbb2'), 'terry'), 'bel': D(h('42597a')), 'polo': _print(w, h('1f1d22'), h('d84a3a')), 'pantolon': F(h('26242a'), 'twill', .16, .06)})],
        'office_woman': lambda: [(h('7a4a2a'), LIGHT, _coat(w, h('8c3448'), 'twill', h('f4ece0'), h('2c2a32'))), (h('d2a866'), FAIR, _coat(w, h('d8c7a6'), 'twill', h('35506e'), h('6a5238')))],
        'hipster': lambda: [(h('8a4424'), LIGHT, {'kazak': F(h('7a8a5a'), 'knit', .06, .09), 'yaka': F(h('6f7e52'), 'knit'), 'kot': D(h('5a4632'), h('c8a87a'))}), (h('1a1210'), TAN, {'kazak': band_stripes(w, h('d99a3a'), h('5a2a26'), .130, .060), 'yaka': F(h('5a2a26'), 'knit'), 'kot': D(h('3c5f8f'))})],
        'tourist': lambda: [(h('e0c48a'), hx('f0b496'), same(('gömlek', 'kıvrık', 'yaka'), tropic(w, h('d8573f'), h('fbeed0'), h('2f6a4a'))) | {'şort': F(h('5a7a8a'), 'twill', .14, .07), 'cap': F(h('f0ece0'))}), (h('3a2a22'), TAN, same(('gömlek', 'kıvrık', 'yaka'), tropic(w, h('f0e2bc'), h('d8584a'), h('3f8a6a'))) | {'şort': F(h('6a4a3a'), 'twill', .14, .07), 'cap': F(h('3f6a5a'))})],
        'curly_woman': lambda: [(h('8a3a1c'), LIGHT, same(dress, F(h('2f6f62'), 'cotton', .16, .06))), (h('17100e'), DEEP, same(dress, F(h('8a78bd'), 'cotton', .16, .06)))],
    }
    return V_[who]() if who in V_ else []
