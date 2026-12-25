"""Piksel başına kabartma (#194): örgü, lastik, kil dokusu. Fonksiyon T-pozundaki yeri alır, yüksekliği (metre) verir.

Pişirme bunu hem normale hem renge (çukurlar koyu) işler; mesh'e üçgen eklemez.
"""
import math
import numpy as np
from sculpt import wob, grain, sstep, clamp

ARM_Z = 1.432

def arm_uv(x, f, z, r=.075): return np.arctan2(z - ARM_Z, f - .070) * r, np.abs(x)
def body_uv(x, f, z, r=.19): return np.arctan2(x, f - .045) * r, z
def stitch(u, v, w=.0135, h=.0100, amp=.0017):
    """V ilmekleri: u sıraya dik, v sıra boyunca."""
    a = 2 * ((u / w) % 1) - 1; b = (v / h - .62 * np.abs(a)) % 1; return amp * np.sqrt(clamp(1 - (2 * np.abs(a) - 1) ** 2)) ** .8 * np.sqrt(clamp(1 - (2 * b - 1) ** 2)) ** .9
def rib(u, w=.0115, amp=.0024): return amp * np.abs(np.sin(np.pi * u / w)) ** .6
def knit(arm=lambda x, f, z: (np.abs(x) > .20) & (z > 1.22), cuff=None, hem=None, w=.0135, h=.0100, amp=.0017):
    """Kazak/hırka: gövdede dikey, kolda kol boyunca ilmek; manşet ve etek lastikli."""
    def fn(x, f, z):
        u, v = body_uv(x, f, z); p, q = arm_uv(x, f, z); on = arm(x, f, z); d = np.where(on, stitch(p, q, w, h, amp), stitch(u, v, w, h, amp))
        if cuff: d = np.where(on & (np.abs(x) > cuff), rib(p), d)
        if hem: d = np.where(~on & (z < hem), rib(u), d)
        return d
    fn.top = max(amp, .0024 if cuff or hem else 0); return fn
def bars(w=.0115, amp=.0026, back=.03):
    """Ön bant: yatay lastik; ensede dikine döner."""
    def fn(x, f, z): return np.where(f > back, rib(z + .10 * (np.abs(x) - .09), w, amp), rib(np.arctan2(x, f - .036) * .075, w, amp))
    fn.top = amp; return fn
def clay(amp=.00046):
    """Elle düzeltilmiş kil: yumuşak tümsekler, ince pütür ve seyrek gözenek; yönü yok."""
    def fn(x, f, z): return amp * (grain(x, f, z, 115, 2) + .42 * grain(x, f, z, 290, 5) - .75 * sstep(.42, .80, grain(x, f, z, 360, 9)) * clamp(grain(x, f, z, 45, 3) + .6))
    fn.top = 0; return fn
def twill(amp=.00035, w=.0042):
    """Çapraz dokuma: gövdede ve kolda aynı yöne yatar."""
    def fn(x, f, z):
        u, v = body_uv(x, f, z); p, q = arm_uv(x, f, z); on = (np.abs(x) > .20) & (z > 1.22); u, v = np.where(on, p, u), np.where(on, q, v); return amp * (np.abs(np.sin(math.pi * (u + v * .8) / w)) + .6 * np.abs(wob(x, f, z, 16., 3)))
    fn.top = 0; return fn
def linen(amp=.00028):
    """Pamuklu/keten: seyrek kabarık iplikler."""
    def fn(x, f, z): return amp * (np.abs(grain(x, f, z, 210, 3)) + .6 * np.abs(grain(x, f, z, 420, 6)))
    fn.top = 0; return fn
def fur(amp=.0010, w=.0075, cf=.043):
    """Aşağı taranmış kısa kıl: başın çevresinde dikey, dalgalı teller."""
    def fn(x, f, z):
        u = np.arctan2(x, f - cf) * .15 + .0055 * wob(x, f, z, 1.6, 2) + .0020 * wob(x, f, z, 5., 7); a = np.abs(np.sin(math.pi * u / w)) ** .7; b = np.abs(np.sin(math.pi * u / w * 2.7 + 1.)) ** .8; return amp * (.68 * a + .32 * b) * (.8 + .2 * np.sin(z * 260 + 9 * a))
    fn.top = amp; return fn
def cord(amp=.0009, w=.0098):
    """Fitilli kadife: gövdede dikey, kolda kol boyunca yiv."""
    def fn(x, f, z): on = (np.abs(x) > .20) & (z > 1.22); return rib(np.where(on, arm_uv(x, f, z)[0], body_uv(x, f, z)[0]), w, amp) + .25 * amp * np.abs(grain(x, f, z, 240, 4))
    fn.top = amp * 1.25; return fn
def nap(amp=.0005, s=1., lift=.55, shade=True):
    """Yünlü kumaşın topak topak yüzü. lift: çukurların dibini doldurur (açık renkte benek yapmaz), shade=False: renge işlemez."""
    def fn(x, f, z): q = np.abs(grain(x, f, z, 170 * s, 3) + .7 * grain(x, f, z, 340 * s, 6)); return amp * (q if not lift else lift + (1 - lift) * np.minimum(q / 1.2, 1))
    fn.top = (amp * (1. if lift else 1.2)) if shade else 0; return fn

CLOTH = {'tweed': nap(.0011, .9, .30), 'cotton': linen(), 'twill': twill(), 'terry': nap(.0016, 1.2, .62), 'leather': nap(.0002, .7, shade=False), 'knit': knit(amp=.0012, w=.0110, h=.0085)}  # parçanın kendi kabartması yoksa kumaş türünden
