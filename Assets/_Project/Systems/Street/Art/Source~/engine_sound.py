"""Araç motor sesi: dış kayıt yok, numpy ile sentez (#191). Kesintisiz döner.
Çalıştır: python engine_sound.py ../Audio/Street_Engine.wav"""
import sys, wave
import numpy as np

RATE, SECONDS, FIRE = 32000, 4.0, 27.0  # rölanti: saniyede 27 ateşleme
n = int(RATE * SECONDS); t = np.arange(n) / RATE; rng = np.random.default_rng(191)

def loop_noise(low, high, tilt):
    """Başı ve sonu birleşen gürültü: yalnızca döngüye tam sığan frekanslar."""
    f = np.fft.rfftfreq(n, 1 / RATE); a = np.where((f > low) & (f < high), (np.maximum(f, 1) / low) ** -tilt, 0)
    x = np.fft.irfft(a * np.exp(2j * np.pi * rng.random(len(f))), n); return x / np.abs(x).max()

fires = int(FIRE * SECONDS); phase = 2 * np.pi * fires / SECONDS * t
drift = .25 * np.sin(2 * np.pi * 2 * t / SECONDS) + .18 * np.sin(2 * np.pi * 5 * t / SECONDS + 1)  # devir hafifçe oynar
x = sum(np.sin(k * (phase + drift) + p) * g for k, g, p in ((.5, .30, 0), (1, 1, .4), (1.5, .28, 2), (2, .62, 1.1), (3, .34, .3), (4, .22, 2.2), (5, .12, .9), (6, .09, 1.7), (8, .05, .2)))
pulse = np.exp(-6 * ((phase + drift) / (2 * np.pi) % 1))  # her ateşlemede egzoz vuruşu
x = x / 2.6 + loop_noise(90, 1400, .9) * (.25 + .9 * pulse) * .55 + loop_noise(1500, 5200, 1.) * .05
x = np.tanh(1.3 * x); x *= .8 / np.abs(x).max()
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((x * 32767).astype('<i2').tobytes())
print('dikiş farkı', round(abs(float(x[0] - x[-1])), 4), 'rms', round(float(np.sqrt((x ** 2).mean())), 3))
