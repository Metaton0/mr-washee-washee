# Parçacık dokularını sıfırdan çizer (128 px, saydam). Çalıştır: python fx_build.py
import os
import numpy as np
from PIL import Image

N = 128
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
y, x = np.mgrid[0:N, 0:N] * (2 / (N - 1)) - 1
y = -y
r, a = np.hypot(x, y), np.arctan2(y, x)


def edge(d, w=0.03):
    """Uzaklık alanından yumuşak kenar: d<0 içerisi."""
    return np.clip(0.5 - d / w, 0, 1)


def save(name, rgb, alpha):
    img = np.dstack([np.broadcast_to(c, (N, N)) for c in rgb] + [alpha])
    Image.fromarray((np.clip(img, 0, 1) * 255).astype("uint8"), "RGBA").save(os.path.join(OUT, name + ".png"))


def mix(a_, b_, t):
    return [p * (1 - t) + q * t for p, q in zip(a_, b_)]


INK = (0.23, 0.12, 0.10)

# Yıldız: kalın mürekkep çizgili, beş kollu
k = np.pi / 5
phi = np.abs(((a - np.pi / 2 + k) % (2 * k)) - k)
tip, dip = np.array((0.95, 0.0)), 0.46 * np.array((np.cos(k), np.sin(k)))
side = (dip - tip) / np.linalg.norm(dip - tip)
star = side[1] * (r * np.cos(phi) - tip[0]) - side[0] * (r * np.sin(phi) - tip[1])  # kolun kenarına uzaklık
save("Fx_Star", mix(INK, mix((1, 0.72, 0.15), (1, 0.93, 0.45), np.clip(y + 0.6, 0, 1)), edge(star + 0.09)), edge(star))

# Toz bulutu: üst üste binen toplar
puff = np.min([np.hypot(x - cx, y - cy) - cr for cx, cy, cr in ((0, 0, 0.5), (-0.42, -0.1, 0.36), (0.42, -0.14, 0.38), (-0.18, 0.36, 0.36), (0.26, 0.32, 0.34))], axis=0)
shade = np.clip(0.75 + 0.35 * y, 0, 1)
save("Fx_Puff", [c * shade + (1 - shade) * 0.55 for c in (1, 0.97, 0.9)], edge(puff, 0.14) * 0.9)

# Bozuk para
coin = r - 0.8
save("Fx_Coin", mix(INK, mix((0.85, 0.52, 0.1), (1, 0.84, 0.32), edge(np.abs(r - 0.52) - 0.05) * -0.6 + 1), edge(coin + 0.1)), edge(coin))

# Banknot
q = np.maximum(np.abs(x) - 0.9, np.abs(y) - 0.46)
inner = np.maximum(edge(np.hypot(x, y) - 0.24), edge(np.abs(np.maximum(np.abs(x) - 0.74, np.abs(y) - 0.31)) - 0.025))
save("Fx_Bill", mix(INK, mix((0.52, 0.78, 0.48), (0.24, 0.5, 0.3), inner), edge(q + 0.07)), edge(q))

# Parıltı: dört kollu
sp = np.sqrt(np.abs(x)) + np.sqrt(np.abs(y)) - 0.96
save("Fx_Sparkle", (1, 1, 0.92), np.clip(edge(sp, 0.2) + 0.5 * np.exp(-(r / 0.22) ** 2), 0, 1))
print("FX tamam")
