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
