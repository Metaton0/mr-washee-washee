# Oyunun ses efektlerini sıfırdan üretir (örnek ses yok, tamamı hesapla; lisans: projenin kendi eseri).
#   python sfx_build.py            (hepsi)
#   python sfx_build.py Duck_Quack (yalnızca adı verilen)
# Çıktı: ../<Ad>.wav, 44,1 kHz mono 16 bit. Rastgelelik sabit tohumlu: aynı kod aynı sesi üretir.
import os, sys, wave
import numpy as np

SR = 44100
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
SOUNDS = {}


def sound(name, peak=0.8):
    def deco(fn):
        SOUNDS[name] = (fn, peak)
        return fn
    return deco


def T(sec):
    return np.arange(int(SR * sec)) / SR


def noise(n, seed):
    return np.random.default_rng(seed).uniform(-1, 1, n)


def band(x, lo, hi, soft=0.35):
    """FFT ile yumuşak kenarlı bant geçiren."""
    f = np.fft.rfftfreq(len(x), 1 / SR)
    f[0] = 1e-3
    lg = np.log2(f)
    g = 1 / (1 + np.exp(-(lg - np.log2(max(lo, 1))) / soft)) / (1 + np.exp((lg - np.log2(hi)) / soft))
    return np.fft.irfft(np.fft.rfft(x) * g, len(x))


def env(t, attack, decay, power=1.0):
    return np.clip(t / attack, 0, 1) * np.exp(-np.maximum(0, t - attack) / decay) ** power


def sweep(freqs):
    return np.sin(2 * np.pi * np.cumsum(freqs) / SR)


def at(total, parts):
    out = np.zeros(int(SR * total))
    for start, x in parts:
        i = int(start * SR)
        n = min(len(x), len(out) - i)
        if n > 0:
            out[i : i + n] += x[:n]
    return out


@sound("Duck_Quack")
def duck():
    # Plastik ördek: basınca ince vak, bırakınca kısa içe çekiş
    def quack(sec, f0, f1, seed):
        t = T(sec)
        f = f0 + (f1 - f0) * (t / sec) ** 0.6 + 26 * np.sin(2 * np.pi * 31 * t)
        s = sum(np.sin(2 * np.pi * np.cumsum(f * k) / SR) * a for k, a in ((1, 0.5), (2, 1.0), (3, 0.7), (4, 0.45), (6, 0.2)))
        return (np.tanh(s * 1.4) + 0.25 * band(noise(len(t), seed), 1800, 6000)) * env(t, 0.008, sec * 0.55)
    return at(0.5, [(0, quack(0.2, 620, 470, 1)), (0.25, 0.4 * quack(0.13, 560, 820, 2))])


@sound("Alarm_Buzz", 0.7)
def buzz():
    # Duvarın içinden gelen boğuk zil: iki kısa, bir uzun
    def b(sec):
        t = T(sec)
        s = np.sign(np.sin(2 * np.pi * 118 * t)) * (0.7 + 0.3 * np.sign(np.sin(2 * np.pi * 24 * t)))
        return band(s, 90, 1500) * np.minimum(1, np.minimum(t / 0.006, (sec - t) / 0.02))
    return at(1.1, [(0, b(0.14)), (0.22, b(0.14)), (0.46, b(0.5))])


@sound("Alarm_Tick", 0.5)
def tick():
    t = T(0.09)
    return (np.sin(2 * np.pi * 1250 * t) + 0.5 * np.sin(2 * np.pi * 2110 * t)) * env(t, 0.001, 0.014) + 0.5 * band(noise(len(t), 4), 2500, 9000) * env(t, 0.0005, 0.004)


@sound("Cloth_Drop", 0.75)
def cloth():
    # Çarşafın havada şişip masaya çarpması
    t = T(0.7)
    n = noise(len(t), 7)
    air = band(n, 300, 2600) * np.exp(-((t - 0.17) / 0.09) ** 2) * (1 + 0.5 * np.sin(2 * np.pi * 27 * t))
    hit = np.where(t > 0.3, np.exp(-(t - 0.3) / 0.05), 0) * np.clip((t - 0.3) / 0.004, 0, 1)
    thump = np.sin(2 * np.pi * 82 * t) * hit * 0.9 + band(noise(len(t), 8), 200, 5200) * hit * 0.8
    settle = band(noise(len(t), 9), 1500, 7000) * np.where(t > 0.36, np.exp(-(t - 0.36) / 0.11), 0) * 0.18
    return air * 0.8 + thump + settle


# ---- Mekan ve oyuncu ----

def tap(sec, body, seed, lo, hi, click=0.5, decay=0.03):
    """Kısa vuruş: pes gövde + süzülmüş gürültü."""
    t = T(sec)
    f = body * (1 + 0.6 * np.exp(-t / 0.012))
    return sweep(f) * env(t, 0.001, decay) + click * band(noise(len(t), seed), lo, hi) * env(t, 0.0008, decay * 0.6)


def ring(freqs, sec, decay, attack=0.002):
    """Çan / bardak: harmonik olmayan kısmi sesler; tizler önce söner."""
    t = T(sec)
    return sum(a * np.sin(2 * np.pi * f * t) * env(t, attack, decay * (freqs[0][0] / f) ** 0.5) for f, a in freqs)


def bell(f0, sec=1.2, decay=0.4):
    return ring([(f0, 1), (f0 * 2.01, 0.5), (f0 * 2.76, 0.4), (f0 * 5.4, 0.2), (f0 * 8.1, 0.08)], sec, decay)


def coin(seed, sec=0.22):
    r = np.random.default_rng(seed)
    f = r.uniform(3300, 4700)
    return ring([(f, 1), (f * 1.52, 0.6), (f * 2.31, 0.35)], sec, 0.045, 0.0006)


def variants(prefix, count, peak):
    """Aynı sesin birkaç çeşidi: <Ad>_1, <Ad>_2 ..."""
    def deco(fn):
        for i in range(1, count + 1):
            SOUNDS[f"{prefix}_{i}"] = ((lambda k: lambda: fn(k))(i), peak)
        return fn
    return deco


@variants("Step_Tile", 4, 0.5)
def step_tile(k):
    # Topuk sonra burun, sert zemin
    return at(0.16, [(0, tap(0.09, 150 + 9 * k, 20 + k, 900, 5200, 0.8, 0.018)), (0.045 + 0.004 * k, 0.45 * tap(0.08, 210, 30 + k, 1800, 7500, 0.9, 0.012))])


@variants("Step_Carpet", 4, 0.4)
def step_carpet(k):
    t = T(0.16)
    return tap(0.16, 84 + 5 * k, 40 + k, 150, 900, 0.7, 0.03) + 0.3 * band(noise(len(t), 50 + k), 900, 3200) * env(t, 0.02, 0.03)


@sound("Door_Bell", 0.55)
def door_bell():
    # Kapının üstündeki küçük pirinç çan, iki sallanış
    return at(1.5, [(0, bell(2050, 1.2, 0.34)), (0.11, 0.6 * bell(2050 * 1.19, 1.1, 0.3)), (0.29, 0.35 * bell(2050, 1.1, 0.3)), (0.43, 0.2 * bell(2050 * 1.19, 1.0, 0.26))])


@sound("Till", 0.75)
def till():
    # Eski yazar kasa: tuş, çan, çekmece, bozuk para
    drawer = band(noise(int(SR * 0.16), 61), 250, 2400) * np.hanning(int(SR * 0.16))
    return at(1.0, [(0, 0.6 * tap(0.05, 260, 60, 1200, 6000)), (0.05, 0.75 * bell(1660, 0.9, 0.3)), (0.1, 0.5 * drawer), (0.25, 0.8 * tap(0.12, 120, 62, 300, 3000, 0.7, 0.03)), (0.27, 0.3 * coin(1)), (0.32, 0.25 * coin(2)), (0.36, 0.2 * coin(3))])


@sound("Cash_Dirty", 0.55)
def cash_dirty():
    # Tokat gibi atılan deste, sonra hışırtı
    t = T(0.34)
    rip = band(noise(len(t), 64), 1800, 7800) * np.clip(np.sin(2 * np.pi * 30 * t), 0, 1) ** 3 * np.where(t > 0.07, np.exp(-(t - 0.07) / 0.1), 0)
    return tap(0.34, 135, 63, 500, 4200, 1.0, 0.03) + 0.8 * rip


@sound("Money_Lost", 0.6)
def money_lost():
    # Aşağı inen iki nota, dağılan bozukluk
    t = T(0.5)
    f = np.where(t < 0.14, 392.0, 392.0 * 2 ** (-5 / 12))
    s = (np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.35 * np.sin(6 * np.pi * np.cumsum(f) / SR)) * np.exp(-np.where(t < 0.14, t, t - 0.14) / 0.16)
    return at(0.75, [(0, 0.8 * s)] + [(0.18 + 0.055 * i + 0.02 * (i % 2), (0.4 - 0.05 * i) * coin(10 + i)) for i in range(6)])


@sound("Machine_Start", 0.6)
def machine_start():
    # Kapak, düğme, motorun hızlanması, su
    t = T(1.4)
    f = 38 + 52 * (1 - np.exp(-t / 0.5))
    motor = (sweep(f) + 0.5 * sweep(2 * f) + 0.3 * sweep(5.02 * f)) * np.clip((t - 0.25) / 0.3, 0, 1) * np.exp(-np.maximum(0, t - 0.8) / 0.25)
    water = band(noise(len(t), 66), 400, 2600) * (1 + 0.5 * np.sin(2 * np.pi * 9 * t)) * np.exp(-((t - 0.75) / 0.35) ** 2)
    return at(1.4, [(0, tap(0.14, 95, 65, 200, 2500, 0.8, 0.045)), (0.17, 0.5 * tap(0.05, 420, 67, 1500, 7000, 0.7, 0.008)), (0, 0.45 * motor + 0.3 * water)])


@sound("Machine_Done", 0.5)
def machine_done():
    def ding(f):
        return ring([(f, 1), (f * 2, 0.35), (f * 3.01, 0.12)], 0.5, 0.17, 0.004)
    return at(0.95, [(0, ding(784)), (0.13, ding(988)), (0.26, ding(1319))])


@sound("Machine_Break", 0.8)
def machine_break():
    # Çelik takırtısı, yay, buhar
    t = T(1.3)
    spring = np.sin(2 * np.pi * np.cumsum(240 + 190 * np.sin(2 * np.pi * 13 * t) * np.exp(-t / 0.3)) / SR) * env(t, 0.004, 0.24)
    steam = band(noise(len(t), 70), 2600, 11000) * np.clip((t - 0.3) / 0.05, 0, 1) * np.exp(-np.maximum(0, t - 0.35) / 0.35)
    clank = lambda f: ring([(f, 1), (f * 1.47, 0.8), (f * 2.09, 0.6), (f * 3.4, 0.35)], 0.4, 0.09)
    return at(1.3, [(0, clank(310)), (0.09, 0.8 * clank(410)), (0.2, 0.6 * clank(270)), (0.12, 0.55 * spring), (0, 0.5 * steam), (0, tap(0.2, 70, 71, 100, 1500, 0.8, 0.07))])


@sound("Repair", 0.55)
def repair():
    c = lambda f: ring([(f, 1), (f * 1.5, 0.5), (f * 2.7, 0.3)], 0.2, 0.05)
    return at(0.75, [(0, c(900)), (0.15, c(980)), (0.3, c(1080)), (0.46, 0.9 * ring([(1568, 1), (3136, 0.3)], 0.28, 0.12))])


@sound("Glass_Break", 0.75)
def glass():
    r = np.random.default_rng(73)
    parts = [(0, 1.1 * band(noise(int(SR * 0.12), 74), 2500, 12000) * env(T(0.12), 0.0005, 0.025)), (0, 0.8 * tap(0.12, 180, 75, 500, 5000))]
    for i in range(26):
        f = r.uniform(2400, 8200)
        parts.append((0.01 + r.exponential(0.13), r.uniform(0.1, 0.4) * ring([(f, 1), (f * 1.7, 0.4)], 0.2, r.uniform(0.02, 0.07), 0.0005)))
    return at(0.95, parts)


@sound("Wood_Break", 0.8)
def wood():
    r = np.random.default_rng(76)
    parts = [(0, tap(0.25, 95, 77, 250, 3500, 1.2, 0.05))]
    for i in range(12):
        parts.append((0.012 + r.exponential(0.07), r.uniform(0.2, 0.7) * tap(0.06, r.uniform(260, 700), 80 + i, 900, 5500, 0.9, 0.009)))
    return at(0.6, parts)


# ---- Kavga ----

@variants("Punch", 3, 0.9)
def punch(k):
    # Çizgi film yumruğu: tok gövde + tokat
    t = T(0.24)
    body = sweep(64 + (150 + 14 * k) * np.exp(-t / 0.028)) * env(t, 0.001, 0.062)
    slap = band(noise(len(t), 90 + k), 700, 4800) * env(t, 0.0006, 0.016)
    return np.tanh(2.2 * body + 1.5 * slap)


@sound("Body_Fall", 0.85)
def body_fall():
    return at(0.55, [(0, tap(0.3, 58, 96, 90, 1100, 0.9, 0.09)), (0.13, 0.55 * tap(0.2, 76, 97, 120, 1600, 0.9, 0.05)), (0.24, 0.3 * tap(0.15, 90, 98, 200, 2400, 0.9, 0.03))])


@sound("Slide_Whistle", 0.4)
def whistle():
    # Yere düşene çizgi film düdüğü
    t = T(0.5)
    f = 1500 * 2 ** (-1.7 * (t / 0.5) ** 1.3) + 16 * np.sin(2 * np.pi * 9 * t)
    return (sweep(f) + 0.12 * sweep(2 * f) + 0.05 * band(noise(len(t), 99), 1500, 5000)) * np.minimum(1, np.minimum(t / 0.02, (0.5 - t) / 0.08))


@sound("Swing", 0.35)
def swing():
    t = T(0.2)
    return band(noise(len(t), 100), 500, 3200) * np.exp(-((t - 0.075) / 0.032) ** 2)


@sound("Gang_Knock", 0.85)
def knock():
    k = lambda s: tap(0.25, 88, s, 150, 1700, 0.9, 0.055)
    return at(1.1, [(0, k(101)), (0.24, k(102)), (0.48, 1.2 * k(103))])


@sound("Fight_Start", 0.8)
def fight_start():
    # Boks gongu
    g = lambda: ring([(523, 1), (787, 0.7), (1108, 0.55), (1720, 0.35), (2590, 0.2)], 1.3, 0.45)
    return at(1.6, [(0, g()), (0.2, 0.9 * g())])


# ---- Masa, bar, arayüz ----

@variants("Card", 3, 0.4)
def card(k):
    t = T(0.12)
    return band(noise(len(t), 110 + k), 1700, 7600) * np.exp(-((t - 0.035) / 0.018) ** 2) + np.concatenate([np.zeros(int(SR * 0.05)), 0.6 * tap(0.07, 300 + 30 * k, 115 + k, 1500, 7000, 0.9, 0.006)])[: len(t)]


@variants("Chips", 3, 0.5)
def chips(k):
    r = np.random.default_rng(120 + k)
    tick = lambda i: ring([(r.uniform(2300, 3100), 1), (r.uniform(4100, 5200), 0.6)], 0.07, 0.013, 0.0004)
    return at(0.32, [(0.03 * i + r.uniform(0, 0.014), r.uniform(0.4, 1) * tick(i)) for i in range(4 + k)])


@sound("Pour", 0.45)
def pour():
    # Kadehe dolan içki: yükselen kabarcıklar
    r = np.random.default_rng(130)
    parts = [(0, 0.12 * band(noise(int(SR * 0.9), 131), 600, 4200) * np.hanning(int(SR * 0.9)))]
    for i in range(34):
        at_ = 0.04 + 0.022 * i + r.uniform(0, 0.012)
        f = 420 + 620 * at_ + r.uniform(-70, 70)
        t = T(0.05)
        parts.append((at_, r.uniform(0.3, 0.7) * sweep(f * (1 + 2.4 * t)) * env(t, 0.004, 0.014)))
    return at(1.0, parts)


@sound("Clink", 0.5)
def clink():
    return at(0.7, [(0, ring([(2640, 1), (4210, 0.6), (6900, 0.3)], 0.6, 0.17, 0.0006)), (0.012, 0.5 * ring([(3080, 1), (5020, 0.5)], 0.6, 0.13, 0.0006))])


@sound("Ui_Click", 0.4)
def ui_click():
    return at(0.08, [(0, tap(0.05, 520, 140, 2000, 8000, 0.35, 0.008)), (0.022, 0.5 * tap(0.05, 780, 141, 2500, 9000, 0.3, 0.006))])


@sound("Day_Open", 0.6)
def day_open():
    # Kepenk yukarı, sonra neşeli iki nota
    t = T(0.6)
    rattle = band(noise(len(t), 142), 500, 4200) * np.clip(np.sin(2 * np.pi * (15 + 16 * t) * t), 0, 1) ** 4 * np.minimum(1, (0.6 - t) / 0.1)
    n = lambda f: ring([(f, 1), (f * 2, 0.4), (f * 3, 0.15)], 0.6, 0.2, 0.004)
    return at(1.5, [(0, 0.9 * rattle), (0.62, 0.7 * n(659)), (0.76, 0.7 * n(988))])


@sound("Day_Close", 0.6)
def day_close():
    t = T(0.55)
    rattle = band(noise(len(t), 143), 400, 3600) * np.clip(np.sin(2 * np.pi * (24 - 13 * t) * t), 0, 1) ** 4
    n = lambda f: ring([(f, 1), (f * 2, 0.4), (f * 3, 0.15)], 0.7, 0.24, 0.004)
    return at(1.6, [(0, 0.8 * rattle), (0.52, tap(0.3, 66, 144, 100, 1500, 0.9, 0.08)), (0.72, 0.55 * n(659)), (0.88, 0.55 * n(494))])


@sound("Caught", 0.6)
def caught():
    # "Yakalandın" vurgusu: kısa pirinç üçlü
    def brass(f, sec):
        t = T(sec)
        v = f * (1 + 0.006 * np.sin(2 * np.pi * 6 * t))
        return band(sum(np.sin(2 * np.pi * np.cumsum(v * k) / SR) / k for k in range(1, 12)), 150, 3000) * np.minimum(1, np.minimum(t / 0.015, (sec - t) / 0.05))
    return at(0.95, [(0, brass(311, 0.12)), (0.15, brass(311, 0.12)), (0.3, brass(415, 0.55)), (0.3, 0.6 * brass(523, 0.55))])


@sound("Cabinet", 0.6)
def cabinet():
    # Dönen dolap: ahşap gıcırtısı, tok kapanış
    t = T(0.8)
    f = 190 + 120 * np.sin(np.pi * t / 0.8) + 14 * np.sin(2 * np.pi * 7 * t)
    creak = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 41 * t)))
    return at(1.1, [(0, 0.3 * band(creak, 350, 2600) * np.hanning(len(t))), (0, 0.25 * band(noise(len(t), 150), 120, 700) * np.hanning(len(t))), (0.78, tap(0.25, 92, 151, 150, 1500, 0.8, 0.05))])


@sound("Purr", 0.5)
def purr():
    t = T(1.6)
    s = band(noise(len(t), 152), 60, 900) * np.clip(np.sin(2 * np.pi * 25 * t), 0, 1) ** 2
    return s * np.sin(np.pi * np.clip(t / 0.8, 0, 1)) ** 0.6 + np.where(t > 0.8, 0.7 * s * np.abs(np.sin(np.pi * (t - 0.8) / 0.8)), 0)


# ---- Uydurma konuşma: ünlü biçimleyicileriyle heceler ----

@variants("Babble", 6, 0.6)
def babble(k):
    f1, f2 = [(730, 1190), (530, 1840), (300, 2250), (570, 840), (320, 900), (500, 1480)][k - 1]
    t = T(0.13)
    f0 = 150 * (1 + 0.1 * np.sin(np.pi * t / 0.13) * (1 if k % 2 else -1))
    src = sum(np.sin(2 * np.pi * np.cumsum(f0 * h) / SR) / h ** 0.7 for h in range(1, 28))
    v = band(src, f1 * 0.82, f1 * 1.2, 0.12) + 0.6 * band(src, f2 * 0.88, f2 * 1.14, 0.1) + 0.12 * src / 6
    lip = 0.25 * band(noise(len(t), 160 + k), 1200, 5200) * np.exp(-t / 0.006) * (k % 3 == 0)
    return v * np.minimum(1, np.minimum(t / 0.012, (0.13 - t) / 0.035)) + lip


def crowd(notes, seed, sec):
    """Birkaç kişinin aynı anda çıkardığı ünlü ("ooo", "aaah")."""
    r = np.random.default_rng(seed)
    t = T(sec)
    out = np.zeros(len(t))
    for i in range(6):
        f = np.interp(t / sec, [0, 0.35, 1], notes) * r.uniform(0.8, 1.35) * (1 + 0.012 * np.sin(2 * np.pi * r.uniform(4, 6) * t))
        src = sum(np.sin(2 * np.pi * np.cumsum(f * h) / SR + r.uniform(0, 6)) / h ** 0.8 for h in range(1, 14))
        out += src * np.clip((t - r.uniform(0, 0.08)) / 0.05, 0, 1)
    return band(out, 380, 1250, 0.22) * np.minimum(1, (sec - t) / (sec * 0.5))


@sound("Crowd_Win", 0.45)
def crowd_win():
    return crowd([170, 260, 235], 170, 0.8)


@sound("Crowd_Lose", 0.4)
def crowd_lose():
    return crowd([210, 175, 118], 171, 0.9)


@sound("Power_Down", 0.8)
def power_down():
    # Sigorta atar: tak, sonra motorların sesi inerek susar
    t = T(1.1)
    f = 150 * np.exp(-t * 2.2) + 26
    hum = sum(sweep(f * h) / h for h in (1, 2, 3, 5)) * np.exp(-t * 2.6) * np.clip(t / 0.02, 0, 1)
    return at(1.2, [(0, 1.3 * tap(0.12, 95, 301, 300, 4200, 0.9, 0.03)), (0.05, 0.55 * hum)])


@sound("Power_Up", 0.75)
def power_up():
    # Şalter kalkar: çift tak, sonra uğultu geri gelir
    t = T(0.9)
    f = 100 * (1 - np.exp(-t * 7)) + 18
    hum = sum(sweep(f * h) / h for h in (1, 2, 3, 5)) * np.clip(t / 0.15, 0, 1) * np.clip((0.9 - t) / 0.5, 0, 1)
    return at(1.15, [(0, 1.1 * tap(0.1, 140, 302, 500, 5200, 0.9, 0.025)), (0.07, 0.8 * tap(0.1, 180, 303, 700, 6000, 0.8, 0.02)), (0.12, 0.45 * hum)])


@sound("Wedding_Horns", 0.6)
def wedding_horns():
    # Düğün konvoyu: iki ayrı arabanın kornası, ritimle, biraz uzaktan
    def horn(f0, sec):
        t = T(sec)
        s = sum(np.sin(2 * np.pi * f0 * k * r * t) / k for k in range(1, 9) for r in (1, 1.26))
        return band(np.tanh(s), 300, 2600) * np.minimum(1, np.minimum(t / 0.015, (sec - t) / 0.03))
    beat = [(0, 0.16), (0.24, 0.16), (0.48, 0.3), (0.95, 0.16), (1.19, 0.16), (1.43, 0.42)]
    return at(2.5, [(s, horn(392, d)) for s, d in beat] + [(s + 0.31, 0.6 * horn(330, d)) for s, d in beat])


@sound("Fans_Cheer", 0.55)
def fans_cheer():
    # Hayranlar: ince "aaa" ve alkış
    r = np.random.default_rng(311)
    claps = [(r.uniform(0.1, 1.9), r.uniform(0.15, 0.5) * band(noise(int(SR * 0.05), 320 + i), 900, 5200) * env(T(0.05), 0.001, 0.012)) for i in range(70)]
    return at(2.3, [(0, 0.8 * crowd([330, 520, 480], 312, 1.4)), (0.35, 0.6 * crowd([360, 560, 430], 313, 1.5))] + claps)


def main():
    only = set(sys.argv[1:])
    for name, (fn, peak) in SOUNDS.items():
        if only and name not in only:
            continue
        x = np.asarray(fn(), dtype=float)
        x -= x.mean()
        k = min(len(x) // 2, int(0.004 * SR))
        x[-k:] *= np.linspace(1, 0, k)
        x *= peak / np.abs(x).max()
        with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(SR)
            w.writeframes((x * 32767).astype("<i2").tobytes())
        print("SFX", name, round(len(x) / SR, 2), "sn")


if __name__ == "__main__":
    main()
