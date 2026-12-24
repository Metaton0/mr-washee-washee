# Eşyaların üstündeki çizimler (#194): PIL ile kodla çizilir, yazı/marka/portre yok. Çıktı: resim/*.png (kit_e*.py "resim" malzemesi okur).
#   python resimler.py [ad...]
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
S = 3  # kenar yumuşatma çarpanı


class Tuval:
    """0..1 yatay, 0..oran dikey koordinatlı çizim yüzeyi (y aşağı)."""

    def __init__(self, w, h, zemin):
        self.w, self.h = w, h
        self.im = Image.new("RGB", (w * S, h * S), zemin)
        self.d = ImageDraw.Draw(self.im)
        self.k = w * S

    def p(self, pts):
        return [(x * self.k, y * self.k) for x, y in pts]

    def cokgen(self, pts, renk, cizgi=None, kal=0.0):
        self.d.polygon(self.p(pts), fill=renk)
        if cizgi:
            self.yol(list(pts) + [pts[0], pts[1]], cizgi, kal)

    def yol(self, pts, renk, kal):
        q = self.p(pts)
        w = max(1, round(kal * self.k))
        self.d.line(q, fill=renk, width=w, joint="curve")
        for x, y in (q[0], q[-1]):
            self.d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=renk)

    def daire(self, x, y, r, renk, cizgi=None, kal=0.0, ry=None):
        ry = ry or r
        k = self.k
        self.d.ellipse(((x - r) * k, (y - ry) * k, (x + r) * k, (y + ry) * k), fill=renk, outline=cizgi, width=max(1, round(kal * k)) if cizgi else 0)

    def kutu(self, x, y, w, h, r, renk, cizgi=None, kal=0.0):
        k = self.k
        self.d.rounded_rectangle((x * k, y * k, (x + w) * k, (y + h) * k), r * k, fill=renk, outline=cizgi, width=max(1, round(kal * k)) if cizgi else 0)

    def yay(self, x, y, r, a0, a1, renk, kal, ry=None):
        n = 24
        ry = ry or r
        self.yol([(x + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), y + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)], renk, kal)

    def yaz(self, ad):
        self.im.resize((self.w, self.h), Image.LANCZOS).save(os.path.join(HERE, "resim", ad + ".png"))
        print("RESIM", ad, self.w, self.h)


def egri(pts, n=8):
    """Kapalı Catmull-Rom."""
    out, k = [], len(pts)
    for i in range(k):
        a, b, c, d = (pts[(i + j - 1) % k] for j in range(4))
        for q in range(n):
            t = q / n
            out.append(tuple(0.5 * (2 * b[e] + (c[e] - a[e]) * t + (2 * a[e] - 5 * b[e] + 4 * c[e] - d[e]) * t * t + (3 * b[e] - a[e] - 3 * c[e] + d[e]) * t ** 3) for e in (0, 1)))
    return out


KREM, MAVI, KOYU, SARI, PEMBE, MERCAN, NANE = (246, 234, 206), (92, 138, 184), (58, 84, 116), (246, 196, 70), (240, 150, 170), (226, 104, 96), (128, 200, 164)


def cicek(t, x, y, r, renk, orta=SARI, n=5, don=0.0):
    for i in range(n):
        a = don + 2 * math.pi * i / n
        t.daire(x + r * 0.62 * math.cos(a), y + r * 0.62 * math.sin(a), r * 0.44, renk)
    t.daire(x, y, r * 0.30, orta)


def gomlek(t, x, y, s, renk, cizgi=KOYU, kal=0.006, yaka=None):
    pts = [(-0.16, -0.40), (0.16, -0.40), (0.34, -0.30), (0.50, -0.02), (0.34, 0.08), (0.26, -0.04), (0.26, 0.44), (-0.26, 0.44), (-0.26, -0.04), (-0.34, 0.08), (-0.50, -0.02), (-0.34, -0.30)]
    t.cokgen([(x + a * s, y + b * s) for a, b in pts], renk, cizgi, kal)
    if yaka:
        for q in (-1, 1):
            t.cokgen([(x, y - 0.28 * s), (x + q * 0.17 * s, y - 0.42 * s), (x + q * 0.22 * s, y - 0.24 * s)], yaka, cizgi, kal * 0.7)
        for b in (-0.14, 0.04, 0.22):
            t.daire(x, y + b * s, 0.022 * s, cizgi)


def makine(t, x, y, s, govde=KREM, cizgi=MAVI, cam=(150, 200, 232), yuz=False, buhar=False):
    k = 0.045 * s
    t.kutu(x - 0.42 * s, y - 0.5 * s, 0.84 * s, s, 0.09 * s, govde, cizgi, k)
    t.kutu(x - 0.42 * s, y - 0.5 * s, 0.84 * s, 0.24 * s, 0.09 * s, cizgi)
    t.kutu(x - 0.34 * s, y - 0.42 * s, 0.26 * s, 0.09 * s, 0.03 * s, govde)
    for q in (0.12, 0.27):
        t.daire(x + q * s, y - 0.375 * s, 0.050 * s, govde)
    t.daire(x, y + 0.12 * s, 0.30 * s, (214, 220, 226), cizgi, k)
    t.daire(x, y + 0.12 * s, 0.215 * s, cam, cizgi, k * 0.8)
    if yuz:
        for q in (-1, 1):
            t.yay(x + q * 0.085 * s, y + 0.10 * s, 0.040 * s, 200, 340, KOYU, 0.022 * s)
        t.yay(x, y + 0.14 * s, 0.075 * s, 20, 160, KOYU, 0.022 * s)
    elif buhar:
        for q in (-0.09, 0.0, 0.09):
            t.yol([(x + q * s + 0.022 * s * math.sin(i / 10 * 6.28), y + (0.21 - 0.18 * i / 10) * s) for i in range(11)], KREM, 0.026 * s)
    else:
        t.yay(x - 0.02 * s, y + 0.10 * s, 0.13 * s, 180, 260, (232, 244, 250), 0.030 * s)


def afis():
    """Güneşli çamaşır günü: gülen güneş, tepeler, ipte çamaşırlar, çiçekler."""
    t = Tuval(768, 1062, (120, 184, 226))
    H = 1062 / 768
    for i in range(60):
        f = i / 60
        t.d.rectangle((0, i / 60 * H * 0.62 * t.k, t.k, (i + 1) / 60 * H * 0.62 * t.k), fill=tuple(round(a + (b - a) * f) for a, b in zip((104, 172, 222), (206, 232, 236))))
    gx, gy = 0.52, 0.30
    for i in range(14):
        a = 2 * math.pi * i / 14
        r1 = 0.245 if i % 2 else 0.215
        for r0, r2, w, c in ((0.165, r1, 0.030, (250, 204, 74)),):
            t.yol([(gx + r0 * math.cos(a), gy + r0 * math.sin(a)), (gx + r2 * math.cos(a), gy + r2 * math.sin(a))], c, w)
    t.daire(gx, gy, 0.135, (250, 204, 74))
    t.daire(gx - 0.015, gy - 0.018, 0.112, (255, 218, 104))
    for q in (-1, 1):
        t.yay(gx + q * 0.050, gy - 0.010, 0.022, 200, 340, (150, 92, 40), 0.011)
        t.daire(gx + q * 0.082, gy + 0.034, 0.020, (246, 166, 96))
    t.yay(gx, gy + 0.018, 0.045, 20, 160, (150, 92, 40), 0.011)
    for x, y, s in ((0.17, 0.17, 1.0), (0.86, 0.13, 0.8), (0.14, 0.50, 0.75), (0.86, 0.47, 0.9)):
        for a, b, r in ((-0.075, 0.010, 0.040), (-0.030, -0.020, 0.052), (0.028, -0.010, 0.046), (0.072, 0.014, 0.034), (0.0, 0.020, 0.044)):
            t.daire(x + a * s, y + b * s, r * s, (250, 248, 240))
    def tepe(y0, g, f, faz, renk):
        t.cokgen([(0, H)] + [(i / 40, y0 + g * math.sin(f * i / 40 + faz)) for i in range(41)] + [(1, H)], renk)
    tepe(0.70, 0.045, 5.0, 0.6, (134, 184, 156))
    tepe(0.76, 0.040, 6.2, 2.4, (112, 172, 116))
    # Uzakta kırmızı damlı evler
    for x, y, s in ((0.80, 0.735, 1.0), (0.90, 0.745, 0.8), (0.72, 0.750, 0.7)):
        t.d.rectangle(((x - 0.034 * s) * t.k, (y - 0.040 * s) * t.k, (x + 0.034 * s) * t.k, (y + 0.02) * t.k), fill=(248, 236, 212))
        t.cokgen([(x - 0.046 * s, y - 0.038 * s), (x, y - 0.078 * s), (x + 0.046 * s, y - 0.038 * s)], (206, 98, 74))
        t.d.rectangle(((x - 0.010 * s) * t.k, (y - 0.022 * s) * t.k, (x + 0.010 * s) * t.k, (y + 0.002) * t.k), fill=(120, 150, 176))
    tepe(0.86, 0.030, 4.0, 0.2, (136, 190, 96))
    tepe(1.06, 0.022, 7.0, 1.0, (112, 170, 84))
    rnd = random.Random(3)
    for _ in range(170):
        x, y = rnd.random(), rnd.uniform(0.92, H)
        t.yol([(x, y), (x + rnd.uniform(-0.006, 0.006), y - 0.018)], rnd.choice([(94, 150, 72), (150, 200, 108)]), 0.004)
    # Direkler, ip, çamaşırlar
    for x in (0.10, 0.90):
        t.yol([(x, 0.80), (x, 1.17)], (142, 88, 50), 0.030)
        t.yol([(x - 0.006, 0.80), (x - 0.006, 1.17)], (176, 118, 72), 0.010)
    ip = lambda x: 0.835 + 0.050 * (1 - ((x - 0.5) / 0.4) ** 2)
    t.yol([(0.1 + 0.8 * i / 30, ip(0.1 + 0.8 * i / 30)) for i in range(31)], (246, 236, 210), 0.008)
    def bez(x, w, h, renk, cizgi=None, kare=False):
        y = ip(x)
        pts = [(x - w / 2, y), (x + w / 2, y), (x + w / 2 + 0.006, y + h)] + [(x + w / 2 - w * i / 8, y + h + 0.008 * math.sin(i * 1.7)) for i in range(1, 8)] + [(x - w / 2 - 0.004, y + h)]
        t.cokgen(pts, renk)
        if kare:
            for i in range(3):
                a = x - w / 2 + w * (0.14 + 0.32 * i)
                t.d.rectangle((a * t.k, y * t.k, (a + w * 0.10) * t.k, (y + h * 0.97) * t.k), fill=cizgi)
            for i in range(4):
                b = y + h * (0.08 + 0.25 * i)
                t.d.rectangle(((x - w / 2) * t.k, b * t.k, (x + w / 2) * t.k, (b + h * 0.07) * t.k), fill=cizgi)
        elif cizgi:
            for q in (0.74, 0.83):
                t.d.rectangle(((x - w / 2) * t.k, (y + h * q) * t.k, (x + w / 2) * t.k, (y + h * (q + 0.05)) * t.k), fill=cizgi)
        for q in (-1, 1):
            t.d.rectangle(((x + q * w * 0.36 - 0.005) * t.k, (y - 0.014) * t.k, (x + q * w * 0.36 + 0.005) * t.k, (y + 0.018) * t.k), fill=(188, 126, 70))
    bez(0.235, 0.15, 0.17, (250, 244, 230))
    bez(0.405, 0.12, 0.18, (250, 236, 226), (226, 120, 120), True)
    gomlek(t, 0.585, ip(0.585) + 0.085, 0.20, (250, 208, 78), (206, 150, 40), 0.005)
    bez(0.765, 0.13, 0.17, (250, 244, 230), (226, 104, 96))
    for x, y, r, c in ((0.08, 1.24, 0.042, PEMBE), (0.17, 1.30, 0.034, (246, 176, 190)), (0.05, 1.33, 0.030, PEMBE), (0.88, 1.26, 0.040, PEMBE), (0.95, 1.32, 0.032, (246, 176, 190)), (0.80, 1.33, 0.030, (250, 240, 230)), (0.36, 1.31, 0.024, (250, 240, 230)), (0.60, 1.28, 0.022, (250, 214, 90))):
        t.yol([(x, y), (x + 0.004, y + 0.05)], (84, 140, 66), 0.008)
        cicek(t, x, y, r, c, don=x * 9)
    # Kağıt kenarı
    k = 0.016
    for a in ((0, 0, 1, k), (0, H - k, 1, H), (0, 0, k, H), (1 - k, 0, 1, H)):
        t.d.rectangle([q * t.k for q in a], fill=(246, 236, 212))
    t.yaz("afis")


def fiyat():
    """Fiyat panosu: simgeler (gömlek, yıkama, kurutma), noktalar ve jetonlar. Yazı ve sayı yok."""
    t = Tuval(720, 900, KREM)
    m = 0.045
    t.kutu(m, m, 1 - 2 * m, 1.25 - 2 * m, 0.05, (250, 240, 216), MAVI, 0.008)
    satir = (1.25 - 2 * m) / 3
    for i in range(3):
        y = m + satir * (i + 0.5)
        if i:
            t.yol([(m, m + satir * i), (1 - m, m + satir * i)], MAVI, 0.007)
        if i == 0:
            gomlek(t, 0.235, y + 0.005, 0.27, (206, 226, 240), MAVI, 0.011, (250, 244, 228))
        else:
            makine(t, 0.235, y, 0.27, buhar=i == 2, cam=(150, 200, 232) if i == 1 else (244, 178, 110))
        for q in range(3):
            t.daire(0.455 + 0.055 * q, y, 0.015, MAVI)
        n = (2, 3, 2)[i]
        for q in range(n):
            x = 0.775 + (q - (n - 1) / 2) * 0.080
            t.daire(x + 0.006, y + 0.008, 0.062, (170, 116, 40))
            t.daire(x, y, 0.062, (240, 188, 78), (190, 132, 46), 0.008)
            t.daire(x, y, 0.036, (250, 208, 108), (206, 148, 56), 0.006)
    t.yaz("fiyat")


def tabela():
    """Asma tabela: gülen çamaşır makinesi ve köpükler."""
    t = Tuval(900, 320, (250, 240, 216))
    o = 320 / 900
    makine(t, 0.5, o / 2, 0.285, (250, 246, 232), (74, 122, 172), yuz=True)
    for x, y, r in ((0.200, 0.215, 0.040), (0.275, 0.135, 0.028), (0.285, 0.240, 0.018), (0.130, 0.140, 0.020), (0.800, 0.215, 0.040), (0.725, 0.135, 0.028), (0.715, 0.240, 0.018), (0.870, 0.140, 0.020)):
        t.daire(x, y, r, (150, 204, 232), (92, 154, 200), 0.005)
        t.yay(x, y, r * 0.62, 190, 260, (236, 248, 252), r * 0.22)
    t.yaz("tabela")


def kaygan():
    """Kaygan zemin levhası: kayan figür, damlalar."""
    t = Tuval(420, 720, (250, 196, 44))
    S_ = (46, 44, 48)
    t.kutu(0.05, 0.05, 0.90, 1.61, 0.10, (250, 196, 44), (226, 160, 26), 0.016)
    ox, oy, s = 0.5, 0.80, 0.86
    f = lambda pts: [(ox + a * s, oy + b * s) for a, b in pts]
    t.daire(ox - 0.17 * s, oy - 0.36 * s, 0.078 * s, S_)
    t.yol(f([(-0.13, -0.22), (-0.02, 0.06)]), S_, 0.125 * s)
    t.yol(f([(-0.02, 0.06), (0.20, 0.00), (0.34, 0.16)]), S_, 0.078 * s)
    t.yol(f([(-0.02, 0.07), (0.12, 0.22), (0.30, 0.30)]), S_, 0.078 * s)
    t.yol(f([(-0.13, -0.20), (0.06, -0.24), (0.16, -0.36)]), S_, 0.056 * s)
    t.yol(f([(-0.15, -0.18), (-0.24, -0.02), (-0.34, 0.06)]), S_, 0.056 * s)
    for x, y, a in ((-0.30, 0.24, -30), (-0.18, 0.30, -10), (-0.36, 0.36, -50)):
        t.daire(ox + x * s, oy + y * s, 0.026 * s, S_)
    t.d.ellipse(((ox - 0.36 * s) * t.k, (oy + 0.44 * s) * t.k, (ox + 0.36 * s) * t.k, (oy + 0.50 * s) * t.k), fill=S_)
    t.yaz("kaygan")


def banknot():
    """Uydurma kağıt para: çiçek rozetler ve kıvrımlı çerçeve; portre, yazı, sayı yok."""
    t = Tuval(512, 238, (238, 214, 206))
    o = 238 / 512
    c1, c2 = (176, 112, 128), (206, 150, 156)
    t.kutu(0.022, 0.022, 1 - 0.044, o - 0.044, 0.02, (244, 224, 212), c1, 0.008)
    t.kutu(0.045, 0.045, 1 - 0.09, o - 0.09, 0.02, (244, 224, 212), c2, 0.004)
    for x, r in ((0.25, 0.150), (0.75, 0.150), (0.5, 0.110)):
        for k, (n, g, f) in enumerate(((12, 0.10, 0.0), (12, 0.10, 0.26), (8, 0.16, 0.0), (6, 0.22, 0.4))):
            R = r * (1 - 0.20 * k)
            t.cokgen([(x + R * (1 + g * math.cos(n * a + f)) * math.cos(a), o / 2 + R * (1 + g * math.cos(n * a + f)) * math.sin(a)) for a in (2 * math.pi * i / 160 for i in range(160))], (240, 212, 206) if k % 2 else (228, 188, 188), c1, 0.0035)
        t.daire(x, o / 2, r * 0.20, c1)
    for x in (0.085, 0.915):
        for y in (0.085, o - 0.085):
            cicek(t, x, y, 0.026, c2, c1, 6)
    t.yaz("banknot")


if __name__ == "__main__":
    os.makedirs(os.path.join(HERE, "resim"), exist_ok=True)
    hepsi = {k: v for k, v in list(globals().items()) if callable(v) and k in ("afis", "fiyat", "tabela", "kaygan", "banknot")}
    for ad in sys.argv[1:] or hepsi:
        hepsi[ad]()
