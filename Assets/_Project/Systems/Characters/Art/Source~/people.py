"""13 karakterin başı: yüz ölçüleri, saç, başlık (#191). Her üretici {ad: (Field, renk ya da boya, malzeme, aynalı mı)} döner."""
import math, random
import numpy as np
from sculpt import *
from heads import *
import cast

def hx(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
SKIN = dict(light=hx('eab392'), fair=hx('f0bc9c'), tan=hx('d89c74'), olive=hx('dca37c'), ruddy=hx('e2a07e'), old=hx('dda586'))

FACES = {
    'employee': dict(face=dict(jaw=.047, chin=.019, chin_z=.006, nose_f=.129, nose_r=.0135, smile=.0095, mouth_w=.028, lip_u=.0034, lip_l=.0046, open_u=.0122, cheek=.0215, ear=1.05, ear_out=.006), skin=hx('cb9268'), iris=hx('6b4022'), hair=hx('33211a'), blush=.55, freckles=.35),
    'retired_uncle': dict(face=dict(w=1.02, jaw=.054, chin=.026, chin_z=.004, chin_f=.088, cheek=.019, cheek_f=.070, nose_f=.146, nose_r=.0190, nose_w=.0120, nose_z=.077, nose_tip=.35, bridge=.0130, hook=.010, age=.55, bag=.8, open_u=.0034, open_l=.0058, brow_up=.004, smile=.002, mouth_z=.042, mouth_f=.101, neck=.050, ear=1.30, lobe=.15, ear_z=-.010, ear_out=.016, brow=.0100, jaw_sq=.45, hollow=.5),
        cage=dict(z=[(-.02, -.050), (.0, -.030), (.042, .012), (.074, .054), (.116, .118), (.146, .156), (.200, .212), (.250, .258)], w=[(-.02, .050), (.012, .060), (.060, .067), (.100, .068), (.140, .069), (.190, .068), (.230, .052)], b=[(.0, -.004), (.12, -.006)]),
        skin=SKIN['ruddy'], iris=hx('5a4632'), hair=hx('a9a6a4'), blush=.6),
    'student': dict(face=dict(w=.94, jaw=.042, chin=.016, chin_z=.000, jaw_z=.026, nose_f=.131, nose_r=.0125, nose_z=.076, hook=.002, cheek=.0185, cheek_f=.068, neck=.041, smile=.004, mouth_w=.023, ear=1.08, ear_out=.007), skin=hx('cc9a75'), iris=hx('4a2e1c'), hair=hx('1d1817'), blush=.4),
    'housewife': dict(face=dict(w=1.04, jaw=.050, chin=.019, chin_z=.010, cheek=.029, cheek_f=.074, nose_f=.119, nose_r=.0128, nose_z=.084, nose_w=.0098, bridge=.0062, brow=.0060, open_u=.0132, open_l=.0090, eye_r=.0222, eye_w=.0222, tilt=.06, smile=.0085, mouth_w=.024, lip_u=.0044, lip_l=.0056, neck=.043, ear=.88, jowl=.15), skin=hx('cf9571'), iris=hx('6a3d1e'), hair=hx('7a3216'), blush=.85, freckles=.7, lash=1., lips=hx('c4574f')),
    'suit_clerk': dict(face=dict(w=.92, jaw=.041, chin=.018, chin_z=-.010, jaw_z=.022, nose_f=.132, nose_r=.0118, nose_z=.074, hook=.004, bridge=.0068, cheek=.0165, cheek_f=.066, mouth_z=.038, mouth_w=.021, smile=-.003, lip_u=.0026, lip_l=.0036, open_u=.0092, neck=.041, age=.25, crown=.004, ear=1.05), skin=hx('d3a583'), iris=hx('3a4a55'), hair=hx('19161a'), blush=.25),
    'tracksuit_youth': dict(face=dict(jaw=.053, chin=.022, chin_z=.004, chin_f=.095, nose_f=.125, nose_r=.0142, nose_w=.0125, cheek=.020, smile=.0055, mouth_w=.026, lip_u=.0044, lip_l=.0056, open_u=.0100, neck=.055, brow=.0095, ear=1.), skin=hx('c18a64'), iris=hx('3b2415'), hair=hx('6e4a30'), blush=.3),
    'neighbour': dict(face=dict(w=.97, jaw=.040, chin=.0150, chin_z=.000, cheek=.0190, cheek_z=.078, cheek_f=.070, bone=.9, hollow=.7, nose_f=.126, nose_r=.0098, nose_z=.076, nose_w=.0080, bridge=.0085, hook=.004, brow=.0060, eye_x=.0365, open_u=.0098, open_l=.0064, eye_r=.0226, eye_w=.0236, tilt=.18, smile=.002, mouth_z=.042, mouth_w=.0165, lip_u=.0050, lip_l=.0060, neck=.037, ear=1.0, ear_out=.004, mole=(-.026, .052)),
        cage=dict(z=[(-.02, -.054), (.0, -.032), (.042, .014), (.074, .056), (.116, .114), (.146, .152), (.200, .206), (.250, .254)], w=[(-.02, .037), (.006, .030), (.042, .046), (.086, .070), (.120, .071), (.160, .069), (.200, .064), (.235, .046)]),
        skin=SKIN['light'], iris=hx('4a3320'), hair=hx('9a4a22'), blush=.45, lash=1., lips=hx('a03038')),
    'glutton': dict(face=dict(w=1.13, jaw=.064, jaw_z=.026, chin=.026, chin_z=.004, chin_f=.088, cheek=.035, cheek_z=.062, cheek_f=.070, jowl=1.1, nose_f=.127, nose_r=.0195, nose_w=.0140, open_u=.0096, open_l=.0070, mouth_w=.022, smile=.003, neck=.066, age=.3, ear=1.05, eye_x=.037), skin=hx('c99474'), iris=hx('4a3320'), hair=hx('57504c'), blush=.95),
    'courier': dict(face=dict(jaw=.052, chin=.021, chin_z=.002, nose_f=.130, nose_r=.0150, nose_w=.0122, hook=.003, cheek=.020, smile=.004, mouth_w=.025, neck=.050, brow=.0095, open_u=.0102, age=.2, ear=1.05), skin=hx('c08b66'), iris=hx('4b3018'), hair=hx('2a1d17'), blush=.35, stubble=(hx('5d4334'), .55)),
    'thief': dict(face=dict(w=.95, jaw=.044, chin=.017, nose_f=.128, nose_r=.0128, open_u=.0090, open_l=.0068, tilt=-.05, brow=.0098, neck=.046, cheek=.018), skin=hx('c48f69'), iris=hx('2c2a28'), hair=hx('1b1817'), blush=.15),
    'gang_leader': dict(face=dict(w=1.08, jaw=.060, chin=.026, chin_z=-.002, chin_f=.095, nose_f=.133, nose_r=.0185, nose_w=.0138, hook=.006, bridge=.0105, cheek=.024, jowl=.55, mouth_w=.027, smile=-.002, neck=.060, age=.55, brow=.0105, ear=1.1), skin=hx('c48c66'), iris=hx('2a1c14'), hair=hx('1f1a1a'), blush=.35, stubble=(hx('6e5044'), .25)),
    'gang_member': dict(face=dict(w=1.05, jaw=.064, jaw_z=.028, chin=.034, chin_z=.004, chin_f=.090, nose_f=.120, nose_r=.0185, nose_w=.0165, nose_z=.078, bridge=.0110, hook=.002, cheek=.022, mouth_w=.032, smile=-.010, lip_u=.0046, lip_l=.0066, neck=.074, brow=.0135, age=.15, ear=1.18, ear_out=.020, jaw_sq=1., scar=((.026, .176), (.054, .096))),
        cage=dict(z=[(-.03, -.018), (.0, .006), (.046, .044), (.080, .076), (.116, .106), (.146, .130), (.200, .164), (.250, .192)], w=[(-.02, .078), (.010, .090), (.050, .091), (.100, .085), (.146, .077), (.200, .068), (.235, .046)], sk=[(.040, -.003), (.075, .006), (.095, -.004), (.115, 0)], smirk=-.004),
        skin=SKIN['tan'], iris=hx('2a1c14'), hair=hx('1d1816'), blush=.35, stubble=(hx('4a342a'), .40)),
    'old_man': dict(face=dict(w=.99, jaw=.043, chin=.020, chin_z=.006, chin_f=.092, nose_f=.142, nose_r=.0215, nose_w=.0150, nose_z=.074, bridge=.0095, hook=.007, cheek=.0195, cheek_f=.068, cheek_z=.074, jowl=.30, age=1.25, open_u=.0098, open_l=.0082, mouth_z=.040, mouth_w=.026, smile=.005, lip_u=.0024, lip_l=.0034, neck=.042, neck_f=-.012, ear=1.42, ear_out=.012, brow=.0085), skin=hx('c48f69'), iris=hx('5b4a3a'), hair=hx('ebe7e2'), blush=.75),
}

FACES.update(cast.FACES)

def grid(S, F, R, az, el, step, make, k=.002):
    """Kafada dağıtım: satırlar arası kaydırmalı."""
    e = el[0]; row = 0
    while e <= el[1]:
        da = step / max(.25, math.cos(math.radians(e))); a = az[0] + (row % 2) * da / 2
        while a <= az[1]:
            s = make(a + R.uniform(-.2, .2) * da, e + R.uniform(-.2, .2) * step)
            if s is not None: F.add(s, k)
            a += da
        e += step * .85; row += 1

def curls(S, P, R, rmin, rmax, line, th, seedstep, az=(-180, 180), top=88, v=.0017, lift=.004, turns=1.5):
    F = Field(v, mirror=False); F.add(S.cover(line, .006))
    def one(a, e):
        if e < line(abs((a + 180) % 360 - 180)) + 3: return None
        r = R.uniform(rmin, rmax); p = S.at(a, e, lift + r * .35); d = p - S.c; j = V(R.uniform(-.7, .7), R.uniform(-.7, .7), R.uniform(-.9, .3)) * np.linalg.norm(d); return curl(p, r, d + j, turns, th * R.uniform(.85, 1.15), .55, R.uniform(0, 6))
    grid(S, F, R, az, (-40, top), seedstep, one, .0015); return F

def flat_cap(S, bulge=1., newsboy=False):
    """Kasket: arkadan öne inen yumuşak tepe, kısa siper."""
    F = Field(.0021); c = S.c + V(0, 0, .016)
    crown = ell(c + V(0, -.004, .056), (.100 * bulge, .122 * (1.02 if newsboy else 1), .056 * bulge), rot((1, 0, 0), -9))
    F.add(crown.warp(lambda x, f, z: .0016 * wob(x, f, z, 1.6, 2)))
    F.add(ell(c + V(0, .050, .047), (.082 * bulge, .072, .030)), .03)
    F.sub(ell(c + V(0, .002, -.004), (.0865, .106, .086)), .004)
    F.sub(lambda_box(c + V(0, 0, -.10), (.2, .3, .122)), .008)
    siper = Shape(lambda x, f, z: smax(np.abs(z - (c[2] + .029 - 3.6 * x * x - .30 * np.maximum(f - .09, 0))) - .0032, np.hypot(x / .074, (f - .072) / .072) * .07 - .07, .004), (-.08, .06, c[2] - .03), (.08, .15, c[2] + .04))
    F.add(siper.keep(lambda x, f, z: .080 - f, k=.004), .003)
    if newsboy:
        F.add(ell(c + V(0, -.012, .1125), (.0095, .0095, .005)), .002)
        def seams(x, f, z):
            a = np.arctan2(x, f + .012 - c[1]); return -.0016 * np.exp(-(((a / (math.pi / 4) + .5) % 1 - .5) * np.hypot(x, f + .012) / .0032) ** 2) * (z > c[2] + .055)
        F.push(seams, (-.12, -.14, c[2] + .03), (.12, .14, c[2] + .13))
    else: F.push(lambda x, f, z: -.0012 * np.exp(-(x / .002) ** 2) * (z > c[2] + .05), (-.01, -.14, c[2] + .05), (.01, .13, c[2] + .13))
    return F

def lambda_box(c, h): return rbox(c, h, .001)

def ball_cap(S):
    F = Field(.0020); c = S.c + V(0, 0, .012)
    F.add(ell(c + V(0, .000, .012), (.0925, .1130, .1060))); F.sub(ell(c + V(0, .0, .010), (.0885, .109, .102)), .001)
    F.sub(lambda_box(c + V(0, 0, -.10), (.2, .3, .118)), .003)
    F.sub(ell(c + V(0, -.115, .020), (.030, .03, .024)), .003)  # arkadaki ayar boşluğu
    F.add(rbox(c + V(0, -.106, .0215), (.032, .0022, .0055), .002), .001)
    F.add(Shape(lambda x, f, z: smax(np.abs(z - (c[2] + .026 - 4.6 * x * x - .10 * np.maximum(f - .09, 0) - 1.2 * np.maximum(f - .1, 0) ** 2)) - .0026, np.hypot(x / .078, (f - .098) / .088) * .08 - .08, .003), (-.08, .07, c[2] - .04), (.08, .19, c[2] + .04)).keep(lambda x, f, z: .092 - f), .002)
    F.add(ell(c + V(0, 0, .1185), (.0075, .0075, .004)), .001)
    def seams(x, f, z): a = np.arctan2(x, f - c[1]); return -.0011 * np.exp(-(((a / (math.pi / 3) + .5) % 1 - .5) * np.hypot(x, f) * 1.05 / .0018) ** 2) * (z > c[2] + .02) + .0010 * np.exp(-((z - c[2] - .0225) / .004) ** 2) * (f < .1)
    F.push(seams, (-.1, -.12, c[2]), (.1, .115, c[2] + .125)); return F

def beanie(S, P):
    F = Field(.0019); c = S.c; m = mass(P)
    top = union([ell(c + V(0, -.006, .014), (.0925, .1110, .112)), m.grow(.006)], .02); inner = m.grow(.0015); line = lambda f: c[2] + .006 + .15 * f
    F.add(top.cut(inner, k=.001).keep(lambda x, f, z: line(f) - z, k=.002))
    F.add(top.grow(.0055).cut(inner, k=.001).keep(lambda x, f, z: np.abs(z - line(f) - .012) - .0190, k=.008), .003)
    F.push(lambda x, f, z: .0011 * np.cos(np.arctan2(x, f - c[1]) * 46) * sstep(c[2] + .115, c[2] + .06, z), (-.12, -.14, c[2] - .02), (.12, .14, c[2] + .14)); return F

def fedora(S):
    F = Field(.0021); c = S.c; z0 = c[2] + .032
    crown = Loft([(z0 - .004, .0900, .1090, .1090, -.004), (z0 + .035, .0880, .1060, .1050, -.004), (z0 + .075, .0800, .0930, .0960, -.004), (z0 + .100, .0600, .0740, .0800, -.006)], 2.1).shape(0, z0 - .004, z0 + .096, .02)
    F.add(crown); F.sub(cap((0, .07, z0 + .106), (0, -.06, z0 + .100), .017), .022); F.sub(ell((.062, .082, z0 + .074), (.026, .036, .030)), .024)
    F.add(Shape(lambda x, f, z: smax(np.abs(z - (z0 + .10 * np.maximum(np.abs(x) - .09, 0) + 1.0 * np.maximum(np.abs(x) - .09, 0) ** 1.5 - .16 * np.maximum(f - .10, 0) + .10 * np.maximum(-f - .10, 0))) - .0030, np.hypot(x / .150, (f + .004) / .176) * .15 - .15, .003), (-.155, -.19, z0 - .02), (.155, .18, z0 + .06)), .006)
    F.sub(ell(c + V(0, 0, .004), (.0845, .104, .088)), .002)
    band = Field(.0019); band.add(Loft([(z0 + .002, .0925, .1115, .1115, -.004), (z0 + .028, .0905, .1090, .1080, -.004)], 2.1).shape(0, z0 + .003, z0 + .027, .003).cut(crown.grow(-.002), k=.001))
    band.add(rbox((.0925, .006, z0 + .015), (.004, .016, .0115), .003), .003); return F, band

def headgear(name, S, P):
    """Başlık ve yüz eşyaları."""
    if name in cast.NEW: return cast.headgear(name, S, P)
    out = {}; c = S.c; R = random.Random(name)
    if name == 'employee': out['cap'] = (ball_cap(S), 'OUTFIT', 'cotton')
    if name == 'courier': out['cap'] = (ball_cap(S), hx('e0671f'), 'cotton')
    if name == 'retired_uncle': out['cap'] = (flat_cap(S, 1.14), 'plaid_cap', 'tweed'); fr, gl = glasses(P, .0262, .0015, 'round'); out['frame'] = (fr, hx('8d8a88'), 'metal')
    if name == 'old_man': out['cap'] = (flat_cap(S, 1.02, True), hx('5d5c3c'), 'tweed'); fr, gl = glasses(P, .0275, .0014, 'round', -.002); out['frame'] = (fr, hx('8a6432'), 'metal')
    if name == 'student': fr, gl = glasses(P, .0275, .0024, 'round'); out['frame'] = (fr, hx('1c1a1d'), 'gloss')
    if name == 'suit_clerk': fr, gl = glasses(P, .0245, .0020, 'square'); out['frame'] = (fr, hx('23201f'), 'gloss')
    if name in ('gang_leader', 'gang_member'):
        fr, gl = glasses(P, .0285 if name == 'gang_leader' else .0246, .0025, 'square', .001); out['frame'] = (fr, hx('17151a'), 'gloss'); out['lens'] = (gl, hx('15131a'), 'glass')
    if name == 'thief':
        out['cap'] = (beanie(S, P), hx('2a292e'), 'knit')
        M = Field(.0020, mirror=False); m = mass(P); skin = union([m, ell((0, P['nose_f'] - .006, P['nose_z'] + .002), (.020, .016, .022)), cap((0, -.010, -.10), (0, .006, .03), .050)], .035)
        def drape(x, f, z): return (.0016 * np.sin(z * 190 + 170 * np.abs(x)) * sstep(.060, .010, z) + .0011 * wob(x, f, z, 1.4, 4)) * (f > -.09)
        edge = lambda x, f, z: np.maximum(z - (P['nose_z'] + .013 - .10 * np.abs(x)), (-.088 + .75 * np.abs(x) + .55 * np.maximum(.09 - f, 0)) * .7 - z)
        M.add(skin.grow(.0072).warp(drape).cut(skin.grow(.0030), k=.001).keep(edge, k=.002))
        for s in (-1, 1): M.add(strand([(0, -.112, .066), (s * .014, -.124, .045), (s * .020, -.122, .005), (s * .026, -.118, -.030)], .009, .012, (0, 1, 0), 1.2, 8, .35, 1.5))
        M.add(ell((0, -.114, .066), (.013, .010, .011)), .004); out['mask'] = (M, 'bandana', 'cotton')
    if name == 'tracksuit_youth':
        B = Field(.0019); m = union([mass(P), ell(S.c, S.r)], .008); B.add(m.grow(.0095).cut(m.grow(.001), k=.001).keep(lambda x, f, z: np.abs(z - c[2] - .030 - .05 * f) - .0150, k=.006)); B.push(lambda x, f, z: .0008 * np.sin(z * 1500), (-.1, -.12, c[2]), (.1, .12, c[2] + .06)); out['cap'] = (B, hx('efeae0'), 'terry')
    if name == 'housewife':
        B = Field(.0018, mirror=False); n = V(0, .52, -.85); n = n / np.linalg.norm(n); big = ell(c + V(0, .001, .008), (.1060, .1230, .128)); d0 = n @ (c + V(0, .046, .058))
        plane = lambda x, f, z: x * n[0] + f * n[1] + z * n[2] - d0
        B.add(big.cut(ell(c + V(0, .001, .006), (.094, .111, .116))).keep(lambda x, f, z: np.abs(plane(x, f, z)) - .0165, k=.006).keep(lambda x, f, z: c[2] - .045 - z))
        top = c + V(0, .064, .112)
        for s in (-1, 1):
            B.add(strand([top, top + V(s * .024, .004, .020), top + V(s * .050, -.002, .030), top + V(s * .066, -.006, .018)], .010, .009, (0, 1, .3), 1.5, 9, .42, 1.2), .003)
            B.add(strand([top, top + V(s * .018, .010, .004), top + V(s * .036, .012, -.004)], .009, .003, (0, 1, .4), 1.3, 7, .4, 1), .003)
        B.add(ell(top + V(0, .003, .003), (.0115, .0100, .0110)), .003); out['cap'] = (B, 'polka', 'cotton')
    if name == 'neighbour':
        E = Field(.0012); x_ = .078 * P['w'] + P['ear_out'] * .4 + .006; E.add(ring((x_, -.002, .062), .0100, .0052, (1, .5, 0))); out['frame'] = (E, hx('d0a040'), 'metal')
    if name == 'gang_leader': a, b = fedora(S); out['cap'] = (a, hx('5a1d2a'), 'felt'); out['band'] = (b, hx('211419'), 'satin')
    return out

def under_hat(name, S):
    """Şapkanın içinde kalan bölge: saç buraya taşmaz."""
    z = {'employee': .031, 'courier': .031, 'retired_uncle': .040, 'old_man': .040, 'gang_leader': .032, 'thief': -.02}.get(name)
    return None if z is None else rbox(S.c + V(0, 0, z + .207), (.3, .3, .2), .001)

def hair(name, S, P):
    """Saç, kaş, bıyık."""
    if name in cast.NEW: return cast.hair(name, S, P, FACES[name]['hair'])
    out = {}; R = random.Random(name + '1'); col = FACES[name]['hair']; F = Field(.0017, mirror=False); L = lambda *a, **k: F.add(lock(S, *a, **k), .0012)
    if name == 'employee':
        ln = line_of([(0, 24), (40, 20), (62, -6), (78, -20), (96, 2), (112, -26), (180, -42)]); F = curls(S, P, R, .0085, .0125, ln, .0052, 12, top=20, lift=.001)
        for a in range(-50, 51, 8): p = S.at(a, 11 + R.uniform(-4, 3), .005); F.add(curl(p, R.uniform(.009, .0125), p - S.c + V(0, 0, -.06), 1.6, .0052, .75, R.uniform(0, 6)), .001)
    elif name == 'student': ln = line_of([(0, 40), (35, 34), (60, 2), (80, -18), (96, 2), (112, -24), (180, -42)]); F = curls(S, P, R, .0130, .0185, ln, .0078, 14.5, lift=.009, turns=1.8)
    elif name in ('retired_uncle', 'glutton', 'gang_leader', 'gang_member', 'courier', 'suit_clerk'):
        recede = {'retired_uncle': 40, 'glutton': 50, 'gang_leader': 36, 'courier': 34, 'suit_clerk': 40, 'gang_member': 36}[name]
        F.add(S.cover(line_of([(0, recede + 7), (30, recede + 9), (52, 24), (66, -4), (78, -20 if name != 'suit_clerk' else -10), (92, 0), (108, -20), (180, -38)]), .0035))
        big = {'retired_uncle': 1.35, 'glutton': 1.0, 'gang_leader': .95, 'courier': .55, 'suit_clerk': .70, 'gang_member': .9}[name]; r = .0085 * (.65 + .35 * big)
        for s in (-1, 1):
            for e in range(-30, 44, 8):  # yanlar: şakaktan arkaya
                for az, low in ((66, -10), (88, 8), (108, -8)):
                    if e < low: continue
                    j = R.uniform(-4, 4); L([(s * (az + j), e, .0005), (s * (az + 20 + j), e + 2, .005 * big), (s * (az + 44 + j), e - 6, .003)], r, r * .45)
            for az in range(126, 181, 11):  # ense: aşağı
                for e in (34, 12, -10): j = R.uniform(-4, 4); L([(s * (az + j), e, .001), (s * (az + j), e - 13, .005 * big), (s * (az + j * .5), e - 27, .004 * big)], r, r * .4)
        if name == 'retired_uncle':
            for a in range(98, 263, 12): p = S.at(a, -36 + R.uniform(-4, 6), .008); F.add(curl(p, .0105, p - S.c + V(0, 0, -.05), 1.5, .0060, .7, R.uniform(0, 6)), .002)
        if name in ('glutton', 'suit_clerk', 'gang_member'):
            w = 5.4
            for i in range(-9, 10):
                a = i * w; e0 = recede + abs(i) * .4 - max(0, abs(i) - 6) * 6; b = .0065 * big
                L([(a, e0, -.001), (a * 1.02, e0 + 14, b + .003), (a * 1.05 + (3 if name == 'suit_clerk' else 0), 88, b + .002), (a * 1.05, 124, b), (a, 158, .002)], .0088, .0060, 1.15, 14, flat=.5, ridge=3, sag=True)
    elif name == 'old_man':
        F.add(S.cover(line_of([(0, 80), (50, 70), (60, 24), (70, -10), (82, -8), (90, 4), (102, -14), (112, -30), (180, -40)]), .0135))  # dolgu: kıvrımların arasından deri görünmesin
        for i in range(150):
            a = R.uniform(62, 298); e = R.uniform(-32, 22); az = (a + 180) % 360 - 180
            if 80 < abs(az) < 102 and e < 8 or abs(az) < 74 and e < -4: continue
            p = S.at(az, e, .006); F.add(curl(p + (p - S.c) * .05, R.uniform(.012, .018), (p - S.c) + V(0, 0, R.uniform(-.03, .06)), 1.4, .0088, .55, R.uniform(0, 6)), .0045)
            if i % 3 == 0: s = 1 if az > 0 else -1; L([(az, e, .004), (az + s * 6, e + 2, .016), (az + s * 12, e + R.uniform(-12, 10), .027)], .0060, .0010, 1.3, 7, flat=.8, ridge=1.5)
    elif name in ('tracksuit_youth', 'thief'):
        F = Field(.0018); lo_ = line_of([(0, 41), (34, 40), (46, 24), (60, 16), (68, -6), (76, -16), (90, 4), (108, -18), (180, -34)]); F.add(S.cover(lo_, .0036)); F.push(lambda x, f, z: .0007 * np.sin(x * 1300 + 2 * np.sin(z * 700)) * np.sin(f * 1250) * np.sin(z * 1350), S.c - .14, S.c + .14)
        if name == 'thief':  # bere altından taşan dağınık bukleler
            for i in range(46):
                az = -175 + 350 * i / 45; e = 24 - 3 * math.sin(i * 1.7) if abs(az) < 44 else -4 + 6 * math.sin(i * 2.3) if abs(az) < 72 else R.uniform(-30, -8)
                if 40 < abs(az) < 114: continue
                p = S.at(az, e, .005); F.add(curl(p, R.uniform(.010, .015), (p - S.c) + V(0, 0, R.uniform(-.04, .04)), 1.2, .0060, .6, R.uniform(0, 6)), .002)
    elif name == 'housewife':
        F.add(S.cover(line_of([(0, 44), (35, 34), (60, 4), (76, -14), (94, 2), (110, -26), (180, -40)]), .012))
        def roll(c, r, ax, th=.0125, turns=1.9): F.add(curl(c, r, ax, turns, th, .95, R.uniform(0, 6)), .0025)
        for s in (-1, 1):  # öndeki kabarık perçem
            for a, e, r in ((12, 46, .022), (34, 38, .021), (54, 24, .018)): p = S.at(s * a, e, .010); roll(p, r, (p - S.c) + V(s * .05, .03, 0), .0110)
            for k in range(4): L([(s * (58 + 3 * k), 26 - 9 * k, .004), (s * (74 + 4 * k), 22 - 9 * k, .010), (s * (96 + 4 * k), 24 - 6 * k, .012)], .0095, .0050)
            F.add(strand([S.at(s * 64, 2, .004), S.at(s * 67, -16, .010), S.at(s * 62, -34, .006), S.at(s * 69, -52, .013)], .0042, .0010, (0, 1, 0), 1.2, 14, .8, 1), .001)
        for e, azs, r in ((56, (150, -150, 180, 112, -112), .029), (30, (104, 130, 157, 180, -157, -130, -104), .029), (4, (112, 134, 157, 180, -157, -134, -112), .028), (-20, (118, 140, 162, 180, -162, -140, -118), .024)):
            for az in azs: p = S.at(az, e, .012); roll(p, r, (p - S.c) + V(R.uniform(-.03, .03), 0, R.uniform(-.03, .03)), .0130)
        roll(S.at(180, 22, .036), .036, V(0, -1, .15), .0155, 2.4)
    elif name == 'neighbour':
        # Düzgün bir kütle (iç hacim) + üstünde geniş, birlikte dalgalanan tutamlar; ayrım solda
        part = 16; F.add(S.cover(line_of([(0, 48), (30, 40), (56, 8), (70, -14), (180, -45)]), .010))
        body = union([ell((0, -.032, .085), (.116, .096, .104)), ell((0, -.040, .002), (.138, .084, .064))], .03).cut(ell((0, .060, .060), (.074, .085, .135)), cap((0, -.004, -.12), (0, .0, .05), .049), k=.01); F.add(body, .01)
        for i in range(6):  # alından yana kabaran dalga
            t = i / 5; F.add(strand([S.sag(14 - 3 * t, 50 + 14 * t, .000), S.at(4 - 10 * t, 64 + 3 * t, .018 + .006 * t), S.at(-34 - 6 * t, 54 - 2 * t, .032 + .008 * t), S.at(-62 - 8 * t, 32 - 2 * t, .030 + .012 * t), S.at(-82 - 10 * t, 6, .030)], .0215, .0130, (-.4, .3, 1), 1.2, 18, .6, 1.6), .006)
            F.add(strand([S.sag(18 + 3 * t, 50 + 14 * t, .000), S.at(34 + 8 * t, 58, .024 + .010 * t), S.at(62 + 8 * t, 34, .022 + .008 * t), S.at(84 + 8 * t, 8, .022)], .0190, .0110, (.4, .3, 1), 1.2, 16, .6, 1.6), .006)
        for s in (-1, 1):
            for i in range(8):
                t = i / 7; az = s * (46 + 132 * t); a = math.radians(az); u = V(math.sin(a), math.cos(a), 0); q = V(-u[1], u[0], 0) * s; near = 1 if t < .2 else 0; ph = .004 * math.sin(i * 2.1)
                def at(r, z, wave): return V(0, -.012 - .020 * near, 0) + u * V(.094, .100, 0) * r + V(0, 0, z + ph) + q * wave
                root = S.sag(10 + s * 3, 54 + 92 * t, -.005); low = -.030 - .034 * math.sin(math.pi * min(1, t * .8 + .15))
                path = [root, S.at(s * (42 + 112 * t), 50 - 8 * (1 - t), .014), at(1.18, .142, .008), at(1.50, .094, -.020), at(1.24, .044, .018), at(1.58, .000, -.016), at(1.42, low, .012), at(1.16, low + .006, .024)]
                F.add(strand(path, .0285, .0125, u, 1.12, 26, .55, 1.6), .006)
                if i % 2 == 0: F.add(strand([v + q * .020 + u * .005 for v in path[1:]], .0105, .0040, u, 1.2, 20, .6, 2), .002)
    hat = under_hat(name, S)
    if hat is not None: F.sub(hat, .002)
    if name not in ('neighbour', 'housewife'):  # saç kulak çukurundan taşmaz
        for s in (-1, 1): F.sub(ell((s * (.078 * P['w'] + P['ear_out'] * .4 + .014), -.004, .100), (.026, .020, .030)), .001)
    out['hair'] = (F, col, 'hair')
    br = {'employee': (.0056, .0045, -.0055, 1, 0), 'retired_uncle': (.0098, .0050, -.001, 1.1, 1.6), 'student': (.0054, .0040, -.005, 1, 0), 'housewife': (.0040, .0060, -.0065, 1, 0), 'suit_clerk': (.0046, .0020, -.001, 1, 0), 'tracksuit_youth': (.0060, .0025, -.001, 1, 0), 'neighbour': (.0038, .0105, -.0035, 1.35, 0), 'glutton': (.0068, .0050, -.005, 1, .6), 'courier': (.0064, .0030, -.002, 1, 0), 'thief': (.0066, .0015, .004, 1, 0), 'gang_leader': (.0082, .0040, .004, 1, 1), 'gang_member': (.0090, .0010, .008, 1, 0), 'old_man': (.0068, .0070, -.009, 1, 1.6)}[name]
    out['brows'] = (brows(P, *br), tuple(v * (.82 if name in ('retired_uncle',) else 1) for v in (hx('a5a19d') if name == 'retired_uncle' else hx('4a2214') if name == 'housewife' else hx('4a2618') if name == 'neighbour' else col)), 'hair')
    if name == 'retired_uncle': out['stache'] = (walrus(P, .060, .036, .0100), hx('b4b1ae'), 'hair')
    if name == 'gang_leader': out['stache'] = (moustache(P, .050, .0098, .022, .003), hx('2a2220'), 'hair')
    return out
