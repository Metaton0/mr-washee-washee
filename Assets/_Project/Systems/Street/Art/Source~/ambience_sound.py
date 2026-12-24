"""Sokak ambiyansı: uzak şehir uğultusu, hafif rüzgâr ve seyrek serçeler. Dış kayıt yok, numpy ile sentez (#191).
Kesintisiz döner. Çalıştır: python ambience_sound.py ../Audio/Street_Ambience.wav"""
import sys, wave
import numpy as np

RATE, SECONDS = 32000, 36.0
n = int(RATE * SECONDS); t = np.arange(n) / RATE; rng = np.random.default_rng(1912)

def loop_noise(low, high, tilt):
    """Başı ve sonu birleşen gürültü: yalnızca döngüye tam sığan frekanslar."""
    f = np.fft.rfftfreq(n, 1 / RATE); a = np.where((f > low) & (f < high), (np.maximum(f, 1) / low) ** -tilt, 0)
    x = np.fft.irfft(a * np.exp(2j * np.pi * rng.random(len(f))), n); return x / np.abs(x).max()

def swell(cycles, depth, phase):
    """Döngüye tam sığan yavaş kabarma."""
    return 1 - depth + depth * (.5 + .5 * np.sin(2 * np.pi * cycles * t / SECONDS + phase))

city = loop_noise(45, 420, 1.1) * swell(2, .35, 0) * swell(5, .25, 1.3)
wind = loop_noise(300, 2600, 1.2) * swell(3, .7, 2.1)
birds = np.zeros(n)

def chirp(start, base, gain):
    """Tek cıvıltı: hızla inip çıkan ince ses; döngü sınırını aşarsa başa sarar."""
    length = int(RATE * rng.uniform(.045, .09)); u = np.arange(length) / length
    freq = base * (1 + rng.uniform(.10, .22) * np.sin(np.pi * u) - .12 * u)
    tone = np.sin(2 * np.pi * np.cumsum(freq) / RATE) + .18 * np.sin(4 * np.pi * np.cumsum(freq) / RATE)
    birds[(int(start * RATE) + np.arange(length)) % n] += tone * np.sin(np.pi * u) ** 1.5 * gain

at = 1.0
while at < SECONDS - 1:
    base, gain, step = rng.uniform(3000, 4600), rng.uniform(.25, 1), rng.uniform(.11, .19)
    for k in range(rng.integers(2, 7)):
        chirp(at + k * step + rng.uniform(-.015, .015), base * rng.uniform(.94, 1.06), gain)
    at += rng.uniform(1.8, 5.2)

echo = sum(np.roll(birds, int(RATE * d)) * g for d, g in ((.061, .30), (.113, .22), (.187, .14)))  # karşı cepheden yankı
x = city * .55 + wind * .16 + (birds + echo) * .13
x *= .7 / np.abs(x).max()
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((x * 32767).astype('<i2').tobytes())
print('dikiş farkı', round(abs(float(x[0] - x[-1])), 4), 'rms', round(float(np.sqrt((x ** 2).mean())), 3), 'kuş tepe', round(float(np.abs(birds).max()) * .13, 3))
