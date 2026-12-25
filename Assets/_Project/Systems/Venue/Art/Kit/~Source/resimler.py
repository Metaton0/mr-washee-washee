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


# ---------------- E3 (#194): gazino ----------------
CINI_MAVI, CINI_KIRMIZI, CINI_YESIL, TAS_KREM = (40, 66, 150), (192, 50, 42), (52, 122, 70), (226, 206, 168)


def yaprakcik(t, x, y, L, w, aci, renk, cizgi=None, kal=0.0, kiv=0.25):
    """Kıvrık yaprak: tabanı (x, y), yönü aci (derece, yukarı 90)."""
    a = math.radians(aci)
    u, v = (math.cos(a), -math.sin(a)), (math.sin(a), math.cos(a))
    n = 14
    orta = [(L * i / n, kiv * L * (i / n) ** 2) for i in range(n + 1)]
    en = [w * math.sin(math.pi * (i / n) ** 0.75) for i in range(n + 1)]
    q = [(p, k + e) for (p, k), e in zip(orta, en)] + [(p, k - e) for (p, k), e in reversed(list(zip(orta, en)))]
    t.cokgen([(x + p * u[0] + k * v[0], y + p * u[1] + k * v[1]) for p, k in q], renk, cizgi, kal)


def lale(t, x, y, s, renk, ic=None, cizgi=None, kal=0.0):
    """Çini lalesi: iki dış, bir orta taç yaprağı; (x, y) sapın başladığı yer."""
    for q in (-1, 1):
        t.cokgen(egri([(x, y), (x + q * 0.20 * s, y - 0.10 * s), (x + q * 0.27 * s, y - 0.42 * s), (x + q * 0.22 * s, y - 0.62 * s), (x + q * 0.36 * s, y - 0.92 * s), (x + q * 0.10 * s, y - 0.62 * s), (x + q * 0.03 * s, y - 0.30 * s)]), renk, cizgi, kal)
    t.cokgen(egri([(x, y - 0.02 * s), (x + 0.13 * s, y - 0.36 * s), (x + 0.09 * s, y - 0.72 * s), (x, y - 1.06 * s), (x - 0.09 * s, y - 0.72 * s), (x - 0.13 * s, y - 0.36 * s)]), renk, cizgi or ic, kal)
    if ic:
        t.cokgen(egri([(x, y - 0.10 * s), (x + 0.045 * s, y - 0.34 * s), (x, y - 0.66 * s), (x - 0.045 * s, y - 0.34 * s)]), ic)


def lale_kupa():
    """Kupanın çevresi: iki lacivert kuşak arasında üç lale, yapraklar, çiçekler. Yan kenarlar birleşir."""
    O = 0.42
    t = Tuval(1536, round(1536 * O), TAS_KREM)
    rnd = random.Random(4)
    for _ in range(900):
        t.daire(rnd.random(), rnd.random() * O, rnd.uniform(0.0006, 0.0016), rnd.choice(((196, 160, 110), (206, 178, 132), (240, 226, 196))))
    for y in (0.028, O - 0.072):
        t.kutu(-0.02, y, 1.04, 0.044, 0.0, CINI_MAVI)
        for i in range(60):
            t.daire(rnd.random(), y + rnd.uniform(0.004, 0.040), rnd.uniform(0.003, 0.012), tuple(c + rnd.randint(-8, 14) for c in CINI_MAVI), ry=0.002)
    K, k = (34, 44, 96), 0.0016
    y0 = O - 0.092
    for m in range(-1, 5):
        x = (m + 0.5) / 4
        t.yol([(x, y0), (x, y0 - 0.070)], CINI_YESIL, 0.007)
        for q in (-1, 1):
            yaprakcik(t, x, y0 - 0.002, 0.100, 0.0135, 90 - q * 48, CINI_YESIL, K, k, -q * 0.30)
            yaprakcik(t, x + q * 0.108, y0 - 0.030, 0.125, 0.0150, 90 + q * 6, CINI_MAVI, K, k, -q * 0.42)
            yaprakcik(t, x + q * 0.112, y0 - 0.010, 0.060, 0.0060, 90 + q * 70, CINI_MAVI, None, 0, q * 0.2)
            cicek(t, x + q * 0.074, y0 - 0.052, 0.0190, CINI_KIRMIZI, TAS_KREM, 5, 0.3)
            yaprakcik(t, x + q * 0.050, y0 - 0.185, 0.034, 0.0052, 90 - q * 60, CINI_MAVI, None, 0, 0.2)
        lale(t, x, y0 - 0.066, 0.150, CINI_KIRMIZI, (226, 98, 74), K, k)
        t.daire(x, y0 - 0.066, 0.0085, (44, 110, 118), K, k)
        c = x + 0.125
        t.yol([(c, y0 - 0.045), (c, y0 - 0.150)], CINI_YESIL, 0.0035)
        cicek(t, c, y0 - 0.172, 0.0210, CINI_KIRMIZI, TAS_KREM, 6)
        for q in (-1, 1):
            yaprakcik(t, c, y0 - 0.112, 0.024, 0.0045, 90 - q * 50, CINI_YESIL)
    t.yaz("lale_kupa")


def susleme(ad, w, h, dik):
    """Bordo zeminde pirinç rengi lale ve kıvrımlar (yazar kasa panoları)."""
    O = h / w
    t = Tuval(w, h, (104, 26, 32))
    A, B, G = (214, 164, 78), (244, 206, 124), (70, 14, 20)
    rnd = random.Random(2)
    for _ in range(500):
        t.daire(rnd.random(), rnd.random() * O, rnd.uniform(0.001, 0.004), tuple(c + rnd.randint(-8, 8) for c in (104, 26, 32)))

    def kivrim(x, y, r, a0, yon, kal):
        q = [(x + r * (1 - 0.80 * i / 30) * math.cos(math.radians(a0 + yon * 430 * i / 30)), y + r * (1 - 0.80 * i / 30) * math.sin(math.radians(a0 + yon * 430 * i / 30))) for i in range(31)]
        t.yol([(a + 0.004, b + 0.006) for a, b in q], G, kal)
        t.yol(q, A, kal)
        t.yol([(a - kal * 0.12, b - kal * 0.18) for a, b in q[:22]], B, kal * 0.28)
        t.daire(*q[-1], kal * 1.0, A)

    if dik:
        # Lale arkada (sağda) yükselir, kıvrımlar öne (sola) uzanır
        k = 0.50
        X, Y = lambda a: 0.56 + a * k, lambda b: O - (1 - b) * O * 1.0
        t.yol([(X(0.50), O * 0.98), (X(0.45), O * 0.76), (X(0.50), O * 0.46)], A, 0.020)
        for y, q, L in ((0.90, -1, 0.24), (0.84, 1, 0.22), (0.68, -1, 0.20), (0.62, 1, 0.18)):
            yaprakcik(t, X(0.47), O * y, L, 0.028, 90 - q * 50, A, G, 0.005, -q * 0.45)
        lale(t, X(0.50), O * 0.50, 0.25, A, B, G, 0.006)
        t.yol([(0.78 - 0.60 * i / 24, O * (0.90 - 0.10 * math.sin(i / 24 * 5.4))) for i in range(25)], A, 0.013)
        eg = lambda x: O * (0.90 - 0.10 * math.sin((0.78 - x) / 0.60 * 5.4))
        kivrim(0.44, eg(0.44) - 0.068, 0.068, 90, -1, 0.012)
        kivrim(0.22, eg(0.22) - 0.055, 0.055, 90, -1, 0.011)
        for x, a, q in ((0.60, 28, 1), (0.52, -150, 1), (0.33, 40, 1), (0.28, -140, 1), (0.18, 75, -1)):
            yaprakcik(t, x, eg(x), 0.100, 0.016, 90 + a, A, G, 0.004, 0.3 * q)
    else:
        m = O / 2
        lale(t, 0.5, O * 0.86, O * 0.72, A, B, G, 0.004)
        for q in (-1, 1):
            t.yol([(0.5 + q * (0.03 + 0.36 * i / 24), m + O * 0.18 * math.sin(i / 24 * 6.6) + O * 0.10) for i in range(25)], A, 0.013)
            kivrim(0.5 + q * 0.17, m - O * 0.04, O * 0.20, 90, -q, 0.012)
            kivrim(0.5 + q * 0.32, m + O * 0.10, O * 0.20, -90, q, 0.012)
            for x, a in ((0.10, 60), (0.25, 40), (0.38, 20)):
                yaprakcik(t, 0.5 + q * x, m + O * 0.12, 0.075, 0.012, 90 - q * a, A, G, 0.003, q * 0.3)
            yaprakcik(t, 0.5 + q * 0.39, m + O * 0.05, 0.075, 0.012, 90 - q * 100, A, G, 0.003, q * 0.2)
    t.yaz(ad)


def lale_yatay():
    susleme("lale_yatay", 1024, 256, False)


def lale_dikey():
    susleme("lale_dikey", 1024, 600, True)


def makara():
    """Tek kollunun üç makarası: ördek, çorap, köpük; altta ve üstte komşu simge ucu."""
    t = Tuval(1200, 480, (244, 232, 206))
    O = 0.4
    for i in range(3):
        a = i / 3
        for k in range(20):
            f = abs(k / 19 - 0.5) * 2
            t.d.rectangle((a * t.k, O * k / 20 * t.k, (a + 1 / 3) * t.k, O * (k + 1) / 20 * t.k), fill=tuple(round(c * (1 - 0.32 * f ** 2.4)) for c in (246, 234, 208)))
        t.kutu(a + 0.004, 0.066, 1 / 3 - 0.008, 0.006, 0, (188, 120, 60))
        t.kutu(a + 0.004, O - 0.072, 1 / 3 - 0.008, 0.006, 0, (188, 120, 60))
    K, k = (74, 48, 30), 0.0040
    # Komşu simgelerin uçları
    for x, r in ((1 / 6, CINI_KIRMIZI), (0.5, (236, 178, 60)), (5 / 6, CINI_KIRMIZI)):
        t.daire(x, 0.006, 0.050, r, K, k)
        t.daire(x, O - 0.004, 0.050, r, K, k)
    # Ördek
    x, y = 1 / 6, 0.215
    t.cokgen(egri([(x - 0.050, y - 0.020), (x + 0.005, y + 0.002), (x + 0.070, y - 0.012), (x + 0.108, y - 0.040), (x + 0.106, y + 0.020), (x + 0.070, y + 0.068), (x - 0.010, y + 0.078), (x - 0.062, y + 0.040)]), (250, 200, 48), K, k)
    t.daire(x - 0.036, y - 0.046, 0.044, (250, 200, 48), K, k)
    t.cokgen(egri([(x - 0.036, y - 0.012), (x - 0.010, y - 0.020), (x + 0.010, y + 0.010), (x - 0.040, y + 0.020)]), (250, 200, 48))
    t.cokgen(egri([(x + 0.006, y + 0.012), (x + 0.046, y + 0.006), (x + 0.078, y + 0.020), (x + 0.040, y + 0.048), (x + 0.010, y + 0.040)]), (236, 176, 34), K, k * 0.8)
    t.cokgen(egri([(x - 0.072, y - 0.052), (x - 0.112, y - 0.040), (x - 0.108, y - 0.026), (x - 0.070, y - 0.028)]), (236, 116, 40), K, k)
    t.daire(x - 0.046, y - 0.056, 0.0095, (30, 24, 24))
    t.daire(x - 0.049, y - 0.060, 0.0035, (255, 255, 255))
    # Çorap
    x = 0.5
    t.cokgen(egri([(x - 0.012, y - 0.096), (x + 0.050, y - 0.096), (x + 0.050, y - 0.020), (x + 0.048, y + 0.030), (x + 0.014, y + 0.064), (x - 0.044, y + 0.088), (x - 0.078, y + 0.066), (x - 0.066, y + 0.034), (x - 0.020, y + 0.010)], 10), (250, 244, 230), K, k)
    t.kutu(x - 0.020, y - 0.106, 0.076, 0.028, 0.006, CINI_KIRMIZI, K, k)
    for q in (-0.055, -0.028):
        t.kutu(x - 0.012, y + q, 0.060, 0.012, 0.002, CINI_KIRMIZI)
    t.cokgen(egri([(x - 0.078, y + 0.066), (x - 0.066, y + 0.034), (x - 0.044, y + 0.026), (x - 0.034, y + 0.082), (x - 0.056, y + 0.088)]), CINI_KIRMIZI, K, k)
    t.cokgen(egri([(x + 0.050, y - 0.006), (x + 0.048, y + 0.030), (x + 0.026, y + 0.056), (x + 0.018, y + 0.020)]), CINI_KIRMIZI)
    # Köpük
    x = 5 / 6
    for i in range(24):
        f = i / 24
        t.daire(x, y, 0.082 * (1 - f), tuple(round(a + (b - a) * f) for a, b in zip((110, 176, 226), (214, 238, 250))))
    t.daire(x, y, 0.082, None, (74, 110, 160), k)
    t.yay(x, y, 0.062, 195, 262, (255, 255, 255), 0.012)
    t.yay(x, y, 0.064, 20, 70, (240, 170, 206), 0.008)
    t.yay(x, y, 0.052, 25, 62, (250, 226, 130), 0.006)
    t.daire(x + 0.030, y - 0.040, 0.007, (255, 255, 255))
    t.yaz("makara")


def bogaz():
    """Gün batımında boğaz: kâğıt kesme katmanlar (gölgeli); cami, evler, ağaçlar, vapur."""
    W, H = 1100, 860
    O = H / W
    t = Tuval(W, H, (240, 150, 100))
    for i in range(90):
        f = i / 89
        a, b = ((196, 132, 168), (244, 158, 104)) if f < 0.7 else ((244, 158, 104), (250, 190, 120))
        g = f / 0.7 if f < 0.7 else (f - 0.7) / 0.3
        t.d.rectangle((0, i / 90 * O * 0.66 * t.k, t.k, (i + 1) / 90 * O * 0.66 * t.k + 1), fill=tuple(round(p + (q - p) * g) for p, q in zip(a, b)))

    def kat(pts, renk, g=0.006, kul=0.55):
        """Katman: altına yumuşak gölge düşürür."""
        golge = Image.new("L", t.im.size, 0)
        ImageDraw.Draw(golge).polygon([(x + g * t.k * 0.4, y + g * t.k) for x, y in t.p(pts)], fill=round(255 * kul))
        golge = golge.filter(ImageFilter.GaussianBlur(g * t.k * 0.8))
        t.im.paste(Image.new("RGB", t.im.size, tuple(round(c * 0.32) for c in renk)), (0, 0), golge)
        t.d = ImageDraw.Draw(t.im)
        t.cokgen(pts, renk)

    def cember(x, y, r, n=40, a0=0, a1=360, ry=None):
        return [(x + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), y - (ry or r) * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]

    kat(cember(0.24, 0.40, 0.118), (252, 206, 84))
    t.daire(0.24, 0.40, 0.100, (255, 218, 104))
    bulut = [(0.005, 0.205)] + cember(0.055, 0.185, 0.035, 10, 170, 60) + cember(0.115, 0.170, 0.045, 12, 150, 40) + cember(0.180, 0.188, 0.030, 10, 120, 10) + [(0.265, 0.205), (0.260, 0.214), (0.005, 0.214)]
    kat(bulut, (240, 176, 178), 0.004)
    for x, y, s in ((0.31, 0.085, 1.0), (0.405, 0.130, 0.85)):
        for q in (-1, 1):
            t.cokgen([(x, y + 0.010 * s)] + [(x + q * s * 0.050 * i / 8, y - s * 0.016 * math.sin(math.pi * i / 9)) for i in range(9)] + [(x + q * s * 0.025, y - 0.004 * s)], (250, 236, 222))
    def tepe(y0, g, renk, faz, sag=1.0):
        kat([(0, O)] + [(sag * i / 30, y0 + g * math.sin(9 * i / 30 + faz) + g * 0.5 * math.sin(17 * i / 30 + faz)) for i in range(31)] + [(sag, O)], renk, 0.004)
    tepe(0.425, 0.012, (226, 128, 108), 0.4)
    tepe(0.455, 0.010, (196, 104, 108), 2.0)
    tepe(0.490, 0.006, (160, 86, 104), 4.0)
    kat([(0, 0.52), (1, 0.52), (1, O), (0, O)], (60, 68, 98), 0.003)
    kat([(0.17, 0.64)] + [(0.17 + 0.83 * i / 30, 0.60 - 0.30 * math.sin(math.pi * min(1, 0.06 + i / 30 * 0.70)) ** 1.2) for i in range(31)] + [(1, 0.64)], (62, 92, 62))
    rnd = random.Random(12)
    for x, y, r in [(0.22 + 0.055 * i, 0.565 - 0.034 * i + 0.010 * (i % 2), 0.040) for i in range(6)] + [(0.52, 0.355, 0.030), (0.60, 0.350, 0.028), (0.93, 0.335, 0.036), (0.985, 0.345, 0.040)]:
        kat(cember(x, y, r, 18), rnd.choice(((72, 112, 68), (88, 128, 72), (56, 92, 62))), 0.003, 0.4)

    TAS, DAM, KUB = (240, 222, 192), (204, 76, 54), (92, 100, 128)

    def minare(x, y0, y1, w=0.011):
        kat([(x - w, y0), (x + w, y0), (x + w * 0.8, y1), (x - w * 0.8, y1)], TAS, 0.003, 0.4)
        for f in (0.38, 0.70):
            y = y0 + (y1 - y0) * f
            t.kutu(x - w * 1.5, y, w * 3, 0.010, 0.002, (214, 192, 158))
        t.cokgen([(x - w * 1.0, y1), (x, y1 - 0.066), (x + w * 1.0, y1)], KUB)
        t.yol([(x, y1 - 0.064), (x, y1 - 0.084)], (232, 184, 80), 0.004)

    minare(0.525, 0.42, 0.215)
    minare(0.665, 0.42, 0.175)
    minare(0.920, 0.42, 0.175)
    kat([(0.545, 0.375), (0.70, 0.355), (0.90, 0.355), (0.90, 0.44), (0.545, 0.44)], (206, 192, 172), 0.003)
    kat(cember(0.790, 0.330, 0.112, 24, 0, 180, 0.050) + [(0.678, 0.37), (0.902, 0.37)], KUB, 0.004)
    kat([(0.715, 0.300), (0.865, 0.300), (0.865, 0.325), (0.715, 0.325)], TAS, 0.003)
    kat(cember(0.790, 0.300, 0.075, 26, 0, 180, 0.070), KUB, 0.004)
    for i in range(9):
        t.yol([(0.790 + 0.072 * math.cos(math.pi * i / 8), 0.300 - 0.002), (0.790 + 0.012 * math.cos(math.pi * i / 8), 0.300 - 0.068)], (78, 84, 112), 0.0016)
    t.yol([(0.790, 0.232), (0.790, 0.205)], (232, 184, 80), 0.005)
    kat([(0.695, 0.345), (0.885, 0.345), (0.885, 0.435), (0.695, 0.435)], TAS, 0.003)
    for i in range(6):
        x = 0.715 + 0.030 * i
        t.cokgen([(x - 0.007, 0.415), (x + 0.007, 0.415)] + cember(x, 0.380, 0.007, 8, 0, 180), (120, 96, 88))
    for i in range(8):
        t.cokgen([(0.728 + 0.0178 * i - 0.004, 0.322), (0.728 + 0.0178 * i + 0.004, 0.322)] + cember(0.728 + 0.0178 * i, 0.311, 0.004, 6, 0, 180), (120, 96, 88))

    def ev(x, y, w, h, n, kat_=2):
        kat([(x, y), (x + w, y), (x + w, y - h), (x, y - h)], TAS, 0.005)
        kat([(x - 0.010, y - h + 0.004), (x + w + 0.010, y - h + 0.004), (x + w * 0.80, y - h - 0.034), (x + w * 0.20, y - h - 0.034)], DAM, 0.004)
        for r in range(kat_):
            for i in range(n):
                a, b = x + w * (i + 0.5) / n, y - h * (0.24 + 0.42 * r)
                t.kutu(a - 0.0065, b - 0.013, 0.013, 0.022, 0.003, (110, 84, 78))
    ev(0.735, 0.530, 0.115, 0.095, 4)
    ev(0.865, 0.500, 0.110, 0.080, 3)
    ev(0.845, 0.555, 0.130, 0.075, 4, 1)
    for x, y, r in ((0.60, 0.56, 0.046), (0.655, 0.575, 0.036), (0.70, 0.60, 0.040), (0.42, 0.60, 0.036), (0.98, 0.585, 0.050), (0.93, 0.60, 0.034)):
        kat(cember(x, y, r, 18), rnd.choice(((66, 104, 62), (84, 122, 68), (52, 86, 58))), 0.004, 0.45)
    ev(0.435, 0.590, 0.140, 0.100, 4)
    ev(0.335, 0.615, 0.090, 0.060, 3, 1)
    ev(0.570, 0.645, 0.185, 0.105, 5)
    kat([(0.755, 0.645), (1, 0.645), (1, 0.600), (0.755, 0.604)], (222, 198, 162), 0.004)
    for i in range(6):
        x = 0.780 + 0.040 * i
        t.cokgen([(x - 0.012, 0.645), (x + 0.012, 0.645)] + cember(x, 0.626, 0.012, 10, 0, 180), (140, 104, 84))
    kat([(0.40, 0.655), (1, 0.640), (1, 0.665), (0.40, 0.668)], (196, 160, 126), 0.003)
    # Deniz: dalga katmanları, önde vapur
    def deniz(y0, renk, faz, g=0.007):
        kat([(0, O)] + [(i / 80, y0 + g * math.sin(i / 80 * 34 + faz) + g * 0.5 * math.sin(i / 80 * 61 + faz)) for i in range(81)] + [(1, O)], renk, 0.004, 0.5)
    deniz(0.655, (54, 104, 122), 0.0)
    kat(egri([(0.070, 0.655), (0.110, 0.700), (0.440, 0.700), (0.470, 0.650), (0.300, 0.662)], 6), (250, 244, 232), 0.005)
    kat([(0.085, 0.684), (0.450, 0.684), (0.440, 0.706), (0.105, 0.706)], (178, 48, 42), 0.003)
    kat([(0.130, 0.660), (0.400, 0.660), (0.385, 0.618), (0.145, 0.618)], (250, 244, 232), 0.004)
    kat([(0.160, 0.618), (0.350, 0.618), (0.340, 0.588), (0.170, 0.588)], (250, 244, 232), 0.004)
    kat([(0.150, 0.590), (0.362, 0.590), (0.358, 0.580), (0.154, 0.580)], (204, 76, 54), 0.003)
    kat([(0.255, 0.580), (0.300, 0.580), (0.296, 0.548), (0.259, 0.548)], (236, 176, 60), 0.003)
    t.kutu(0.257, 0.548, 0.041, 0.010, 0.0, (60, 54, 60))
    for i in range(9):
        t.kutu(0.152 + 0.0262 * i, 0.628, 0.017, 0.018, 0.004, (70, 84, 104))
    for i in range(6):
        t.kutu(0.176 + 0.0275 * i, 0.596, 0.018, 0.014, 0.003, (70, 84, 104))
    for i in range(8):
        t.daire(0.130 + 0.038 * i, 0.674, 0.0055, (70, 84, 104))
    deniz(0.700, (44, 96, 116), 1.6)
    deniz(0.730, (58, 118, 130), 3.1)
    deniz(0.757, (38, 86, 106), 5.0)
    for x, y, L in ((0.55, 0.725, 0.12), (0.74, 0.752, 0.15), (0.20, 0.748, 0.12), (0.84, 0.700, 0.09), (0.42, 0.768, 0.10), (0.05, 0.722, 0.07)):
        t.yol([(x + L * i / 10, y + 0.004 * math.sin(i * 0.9)) for i in range(11)], (170, 208, 204), 0.0035)
    t.yaz("bogaz")


def tabak():
    """Oval tabağın yüzü: krem sır, bordo kenar, kenarda lale ve yapraklar."""
    W, H = 1100, 580
    O = H / W
    t = Tuval(W, H, (150, 52, 48))
    x, y = 0.5, O / 2
    t.daire(x, y, 0.492, (186, 62, 58), ry=O / 2 - 0.008)
    t.daire(x, y, 0.470, (238, 224, 194), ry=O / 2 - 0.030)
    t.daire(x, y, 0.372, (206, 96, 84), ry=O / 2 - 0.110)
    t.daire(x, y, 0.366, (242, 230, 202), ry=O / 2 - 0.116)
    rnd = random.Random(3)
    for _ in range(700):
        t.daire(rnd.random(), rnd.random() * O, 0.0012, (214, 190, 150))
    n = 14
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        cx, cy = x + 0.420 * math.cos(a), y + (O / 2 - 0.072) * math.sin(a)
        d = math.degrees(math.atan2(-math.sin(a) * 0.42, math.cos(a) * 0.19))
        if i % 2:
            for q in (-1, 0, 1):
                yaprakcik(t, cx - 0.018 * math.cos(math.radians(d)), cy + 0.018 * math.sin(math.radians(d)), 0.044, 0.0080, d + q * 52, CINI_KIRMIZI if q == 0 else CINI_YESIL, None, 0, 0.1)
        else:
            for q in (-1, 1):
                yaprakcik(t, cx, cy, 0.036, 0.0070, d + 90 * q, CINI_YESIL, None, 0, 0.2 * q)
            cicek(t, cx, cy, 0.016, CINI_KIRMIZI, (240, 214, 150), 5)
    t.yaz("tabak")


def sardunya(t, x, y, s):
    """Pembe sardunya öbeği, yeşil yapraklar."""
    for a, L in ((250, 0.9), (290, 0.9), (200, 0.7), (340, 0.7)):
        yaprakcik(t, x, y + 0.02 * s, 0.075 * s * L, 0.026 * s, -a, (74, 132, 70), None, 0, 0.2)
    for q in (-0.030, 0.030):
        t.yol([(x, y - 0.01 * s), (x + q * s * 0.6, y - 0.06 * s)], (92, 142, 72), 0.006 * s)
    rnd = random.Random(round(x * 971 + y * 313))
    for i in range(11):
        a, r = i * 2.4, 0.052 * ((i + 0.4) / 11) ** 0.5
        cicek(t, x + r * s * math.cos(a), y - 0.072 * s + r * s * 0.85 * math.sin(a), 0.026 * s, rnd.choice([(222, 74, 104), (236, 104, 128), (206, 58, 90)]), (250, 214, 150), 5, a)


def cicekli_kagit():
    """Mavi ambalaj kağıdı: pembe güller."""
    t = Tuval(640, 640, (142, 182, 204))
    for i in range(4):
        for j in range(4):
            sardunya(t, 0.13 + 0.25 * i + (0.10 if j % 2 else 0), 0.17 + 0.25 * j, 1.05)
    t.yaz("cicekli_kagit")


def ortu():
    """Ütü masası örtüsü: krem keten, kenar boyunca sardunyalar, pembe çizgi."""
    w, h = 1400, 930
    t = Tuval(w, h, (240, 226, 198))
    H = h / w
    rnd = random.Random(4)
    for _ in range(2600):
        x, y = rnd.random(), rnd.random() * H
        t.yol([(x, y), (x + 0.004, y)], rnd.choice([(232, 216, 184), (246, 234, 210)]), 0.0011)
    for k, c in ((0.016, (218, 96, 108)), (0.024, (232, 150, 150))):
        t.kutu(k, k, 1 - 2 * k, H - 2 * k, 0.004, None, c, 0.0032)
    n = 11
    for i in range(n):
        x = 0.07 + 0.86 * i / (n - 1)
        sardunya(t, x, H - 0.060, 0.72)
        sardunya(t, x, 0.115, 0.72)
    for i in range(1, 6):
        y = 0.115 + (H - 0.175) * i / 6
        sardunya(t, 0.07, y, 0.72)
        sardunya(t, 0.93, y, 0.72)
    for x, y in ((0.30, 0.26), (0.55, 0.40), (0.74, 0.26), (0.42, 0.50), (0.68, 0.52), (0.24, 0.45)):
        cicek(t, x, y, 0.016, (226, 90, 116), SARI, 5)
        yaprakcik(t, x, y, 0.030, 0.011, 50, (84, 140, 76))
    t.yaz("ortu")


def kilim():
    # Ördek motifli kilim: küçük düğüm ızgarasında çizilir, düğümler büyütülünce basamaklı dokuma kenarı çıkar.
    W, H = 224, 320
    K, L, KR, N, T_, Y, KO = (164, 30, 34), (122, 18, 26), (236, 208, 166), (34, 44, 72), (206, 104, 52), (222, 162, 74), (70, 20, 24)
    im = Image.new("RGB", (W, H), K)
    d = ImageDraw.Draw(im)
    cx, cy = (W - 1) / 2, (H - 1) / 2

    def baklava(x, y, rx, ry, renk, bas=4):
        """Basamaklı baklava."""
        for q in range(-int(ry), int(ry) + 1):
            w = rx * (1 - abs(q) / ry)
            w = int(w // bas * bas + bas / 2)
            d.line((round(x - w), int(y + q), round(x + w), int(y + q)), fill=renk)

    def gul(x, y, r, dis, ic, orta):
        for a in range(8):
            px, py = x + r * 0.66 * math.cos(a * math.pi / 4), y + r * 0.66 * math.sin(a * math.pi / 4)
            q = r * (0.42 if a % 2 == 0 else 0.34)
            d.ellipse((px - q, py - q, px + q, py + q), fill=dis)
        d.ellipse((x - r * 0.55, y - r * 0.55, x + r * 0.55, y + r * 0.55), fill=ic)
        d.ellipse((x - r * 0.24, y - r * 0.24, x + r * 0.24, y + r * 0.24), fill=orta)

    def ordek(x, y, yon):
        P = lambda q: [(x + yon * a, y + b) for a, b in q]
        d.polygon(P([(-15, -2), (-10, 3), (-9, 7), (-2, 10), (7, 9), (12, 4), (11, -1), (8, -4), (4, -1), (-6, 0)]), fill=Y)
        d.ellipse((min(x + yon * 5, x + yon * 14), y - 11, max(x + yon * 5, x + yon * 14), y - 2), fill=Y)
        d.polygon(P([(13, -8), (19, -6), (13, -4)]), fill=T_)
        d.line(P([(-7, 3), (-1, 6), (5, 4)]), fill=(150, 84, 40), width=1)
        d.point(P([(11, -8)]), fill=KO)

    # Kenar bantları
    d.rectangle((0, 0, W, H), fill=L)
    for e, r in ((4, KR), (6, N), (8, KR), (31, N), (33, T_), (35, KR), (37, N)):
        d.rectangle((e, e, W - 1 - e, H - 1 - e), fill=r)
    ic = 38
    n1, n2 = 8, 12
    for k in range(n2):
        y = 20 + (H - 40) * k / (n2 - 1)
        for x in (20, W - 21):
            gul(x, y, 9, K if k % 2 else L, N, Y)
    for k in range(1, n1 - 1):
        x = 20 + (W - 40) * k / (n1 - 1)
        for y in (20, H - 21):
            gul(x, y, 9, K if k % 2 else L, N, Y)
    for k in range(n2 - 1):
        y = 20 + (H - 40) * (k + 0.5) / (n2 - 1)
        for x in (20, W - 21):
            baklava(x, y, 5, 5, T_, 1)
            d.point((x, y), fill=KR)
            for s_ in (-7, 7):
                d.rectangle((x + s_ - 1, y - 1, x + s_ + 1, y + 1), fill=N)
    for k in range(n1 - 1):
        x = 20 + (W - 40) * (k + 0.5) / (n1 - 1)
        for y in (20, H - 21):
            baklava(x, y, 5, 5, T_, 1)
            d.point((x, y), fill=KR)
    # Zemin: lacivert, ortada basamaklı kırmızı alan
    d.rectangle((ic, ic, W - 1 - ic, H - 1 - ic), fill=N)
    for e, r in ((0, KR), (2, K)):
        for y in range(ic + 2 + e, H - ic - 2 - e):
            u = min(y - ic, H - 1 - ic - y)
            kes = max(0, 46 - int(u / 7) * 7 * 0.92) if u < 48 else 0
            kes = int(kes // 5 * 5)
            d.line((ic + 3 + e + kes, y, W - 1 - ic - 3 - e - kes, y), fill=r)
    for sx in (-1, 1):
        for sy in (-1, 1):
            X, Y_ = cx + sx * (W / 2 - ic - 12), cy + sy * (H / 2 - ic - 12)
            gul(X, Y_, 7, T_, KR, L)
            gul(X - sx * 19, Y_ + sy * 2, 5, T_, KR, L)
            gul(X + sx * 1, Y_ - sy * 19, 5, T_, KR, L)
    # Orta göbek
    for rx, ry, r in ((56, 64, KR), (53, 61, N), (49, 57, KR)):
        baklava(cx, cy, rx, ry, r, 7)
    for rx, ry, r in ((27, 32, N), (24, 29, K), (20, 25, KR)):
        baklava(cx, cy, rx, ry, r, 4)
    gul(cx, cy, 13, K, N, Y)
    for dx, dy in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        gul(cx + dx * 35, cy + dy * 41, 5, T_, N, KR)
    for sy in (-1, 1):
        baklava(cx, cy + sy * 84, 20, 20, KR, 4)
        baklava(cx, cy + sy * 84, 17, 17, N, 4)
        baklava(cx, cy + sy * 84, 14, 14, KR, 4)
        gul(cx, cy + sy * 84, 7, K, N, Y)
        gul(cx, cy + sy * 108, 5, T_, KR, N)
        for sx in (-1, 1):
            ordek(cx + sx * 40, cy + sy * 78, -sx)
            gul(cx + sx * 44, cy + sy * 52, 6, KR, T_, N)
            gul(cx + sx * 62, cy + sy * 30, 5, Y, K, KR)
            gul(cx + sx * 24, cy + sy * 104, 4, Y, K, KR)
            gul(cx + sx * 63, cy + sy * 8, 4, KR, T_, N)
            for q, (a, b) in enumerate(((30, 62), (56, 66), (18, 62), (66, 46), (50, 92), (34, 96))):
                d.rectangle((cx + sx * a - 1, cy + sy * b - 1, cx + sx * a + 1, cy + sy * b + 1), fill=(N, KR, T_)[q % 3])
    im = im.transpose(Image.ROTATE_90)
    # Düğüm dokusu: her ilmek V biçimli gölge, sıra sıra hafif renk oynaması
    k = 7
    rnd = random.Random(5)
    b = im.resize((im.width * k, im.height * k), Image.NEAREST)
    px, kc = b.load(), im.load()
    for j in range(im.height):
        sira = 1 + rnd.uniform(-0.035, 0.035)
        for i in range(im.width):
            c = kc[i, j]
            f = sira * (1 + rnd.uniform(-0.09, 0.09))
            for y in range(k):
                for x in range(k):
                    g = f * (0.62 if y == k - 1 else 0.80 if x == (y * 2 // 3 if (i + j) % 2 else k - 1 - y * 2 // 3) else 1.03)
                    px[i * k + x, j * k + y] = tuple(max(0, min(255, int(q * g))) for q in c)
    b = b.filter(ImageFilter.GaussianBlur(0.8))
    b.save(os.path.join(HERE, "resim", "kilim.png"))
    print("RESIM kilim", b.size)


def defter_sayfa():
    # Açık muhasebe defterinin iki sayfası: mavi satır, kırmızı sütun çizgileri; yazı yok.
    t = Tuval(1024, 640, (246, 230, 198))
    h = 640 / 1024
    for s in (0, 0.5):
        x0, x1 = s + (0.055 if s == 0 else 0.035), s + (0.465 if s == 0 else 0.445)
        for k in range(16):
            y = 0.095 + (h - 0.150) * k / 15
            t.yol([(x0, y), (x1, y)], (214, 92, 84) if k == 0 else (164, 190, 200), 0.0022 if k == 0 else 0.0015)
        for x in (x0 + 0.045, x1 - 0.125, x1 - 0.070, x1 - 0.020):
            t.yol([(x, 0.060), (x, h - 0.040)], (222, 128, 116), 0.0018)
    for k in range(26):
        w = 0.034 * (1 - k / 26)
        t.d.rectangle(((0.5 - w) * t.k, 0, (0.5 + w) * t.k, h * t.k), fill=tuple(int(c * (1 - 0.26 * (k / 26) ** 1.5)) for c in (246, 230, 198)))
    t.yaz("defter_sayfa")


def gazete():
    # Katlı gazete: başlık bandı, gri satır çubukları, boş resim kutusu; okunur yazı yok.
    t = Tuval(1024, 700, (226, 216, 198))
    h = 700 / 1024
    g, k_ = (150, 144, 134), (166, 160, 150)
    t.kutu(0.045, 0.040, 0.91, 0.085, 0.002, k_)
    t.yol([(0.045, 0.146), (0.955, 0.146)], g, 0.003)
    rnd = random.Random(3)
    for c in range(4):
        x0 = 0.045 + c * 0.2325
        for q in range(20):
            y = 0.172 + q * 0.0245
            if (c >= 2 and y < 0.40) or y > h - 0.045:
                continue
            w = 0.2125 if (q + c * 3) % 7 != 6 else 0.13
            t.kutu(x0, y, w * (1 if rnd.random() < 0.9 else 0.94), 0.0105, 0.001, k_)
    t.kutu(0.510, 0.170, 0.445, 0.220, 0.002, (164, 160, 152))
    t.yaz("gazete")


if __name__ == "__main__":
    os.makedirs(os.path.join(HERE, "resim"), exist_ok=True)
    hepsi = {k: v for k, v in list(globals().items()) if callable(v) and k in ("afis", "fiyat", "tabela", "kaygan", "banknot", "lale_kupa", "lale_yatay", "lale_dikey", "makara", "bogaz", "tabak", "cicekli_kagit", "ortu", "kilim", "defter_sayfa", "gazete")}
    for ad in sys.argv[1:] or hepsi:
        hepsi[ad]()
