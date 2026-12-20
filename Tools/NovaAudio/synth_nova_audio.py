# Nova Çeşmesi sesleri (sentez, harici kayıt yok). Çıktı: Assets/NovaCesme/Audio (48 kHz, 16 bit).
#   Nova_Water_Stream_Loop.wav     : ince akışın havuza düşüşü, 30 sn kesintisiz döngü
#   Nova_Water_Drip_01..03.wav     : taşan akıntının ucundan düşen tek damla
#   Nova_Inscription_Swell.wav     : kitabede ışık belirirken çok hafif, sıcak bir taş nefesi
#   Nova_Inscription_Letter_1..4.wav : her harf taştan belirirken yumuşak taş tozu + sıcak, alçak bir tını
import os
import numpy as np

SR = 48000
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'NovaCesme', 'Audio'))
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(2026)


def write(name, x):
    x = np.asarray(x, np.float32)
    if x.ndim == 1: x = np.stack([x, x], 1)
    pcm = (np.clip(x, -1, 1) * 32767).astype('<i2')
    data = pcm.tobytes()
    import struct
    with open(os.path.join(OUT, name), 'wb') as f:
        f.write(b'RIFF' + struct.pack('<I', 36 + len(data)) + b'WAVE')
        f.write(b'fmt ' + struct.pack('<IHHIIHH', 16, 1, 2, SR, SR * 4, 4, 16))
        f.write(b'data' + struct.pack('<I', len(data)) + data)


def band(x, lo, hi, soft=0.15):
    """FFT ile yumuşak bant geçiren süzgeç."""
    n = len(x); X = np.fft.rfft(x); f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if lo > 0: g *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4)
    if hi > 0: g *= 1 / (1 + (f / hi) ** 4)
    return np.fft.irfft(X * g, n)


def smooth_noise(n, rate):
    """Yavaş değişen rastgele zarf (0..1)."""
    k = max(2, int(n / SR * rate) + 2)
    pts = rng.random(k)
    return np.interp(np.linspace(0, k - 1, n), np.arange(k), pts)


def norm(x, peak):
    return x / (np.abs(x).max() + 1e-9) * peak


# ---------- su akışı döngüsü ----------
L = 32.0; XF = 2.0
n = int(L * SR)
t = np.arange(n) / SR
out = np.zeros((n, 2))
# 1) ince akışın havuz yüzeyine sürekli değişi: parlak ama yumuşak hışırtı
hiss = band(rng.standard_normal(n), 1400, 6500)
hiss *= 0.75 + 0.25 * smooth_noise(n, 3.0)
out += np.stack([hiss, np.roll(hiss, 37)], 1) * 0.16
# 2) havuzun gövdesi: alçak, yuvarlak çağıltı
body = band(rng.standard_normal(n), 180, 900)
body *= 0.7 + 0.3 * smooth_noise(n, 1.5)
out += np.stack([body, np.roll(body, 53)], 1) * 0.10
# 3) küçük baloncuk "plink"leri (düşen suyun havuzda açtığı minik kabarcıklar): yükselen kısa sinüsler
count = int(L * 22)
for _ in range(count):
    t0 = rng.random() * L
    f0 = rng.uniform(650, 2300)
    tau = rng.uniform(0.010, 0.035)
    dur = tau * 6
    m = int(dur * SR); i0 = int(t0 * SR)
    tt = np.arange(m) / SR
    ph = 2 * np.pi * np.cumsum(f0 * (1 + 0.9 * tt / dur)) / SR
    s = np.sin(ph) * np.exp(-tt / tau) * (1 - np.exp(-tt / 0.0015))
    a = rng.uniform(0.02, 0.08) * (1 if rng.random() > 0.08 else 1.8)
    pan = rng.uniform(-0.35, 0.35)
    seg = slice(i0, min(n, i0 + m)); k = seg.stop - seg.start
    out[seg, 0] += s[:k] * a * (1 - pan) * 0.8
    out[seg, 1] += s[:k] * a * (1 + pan) * 0.8
# kesintisiz döngü: son XF saniye başa eşit güçle bindirilir
nx = int(XF * SR); ln = n - nx
w = np.sin(np.linspace(0, np.pi / 2, nx))[:, None]
loop = out[:ln].copy()
loop[:nx] = out[:nx] * w + out[ln:] * np.cos(np.linspace(0, np.pi / 2, nx))[:, None]
loop = norm(loop, 0.55)
write('Nova_Water_Stream_Loop.wav', loop)

# ---------- taşma damlaları ----------
for k in range(3):
    d = 0.25; m = int(d * SR); tt = np.arange(m) / SR
    f0 = [1050, 1250, 920][k]
    ph = 2 * np.pi * np.cumsum(f0 * (1 + 1.4 * np.clip(tt / 0.05, 0, 1))) / SR
    s = np.sin(ph) * np.exp(-tt / 0.035) * (1 - np.exp(-tt / 0.002))
    click = band(rng.standard_normal(m), 2500, 9000) * np.exp(-tt / 0.004) * 0.25
    write('Nova_Water_Drip_%02d.wav' % (k + 1), norm(s + click, 0.5))

# ---------- yazı: ışık belirirken taş nefesi ----------
d = 7.5; m = int(d * SR); tt = np.arange(m) / SR
env = np.clip(tt / 2.5, 0, 1) ** 1.5 * np.clip((d - tt) / 3.0, 0, 1) ** 1.2
air = band(rng.standard_normal(m), 250, 1600) * (0.8 + 0.2 * smooth_noise(m, 2))
pad = sum(a * np.sin(2 * np.pi * f * tt + p) for a, f, p in [(1.0, 110, 0), (0.5, 165, 1.1), (0.35, 220, 2.0), (0.15, 330, 0.4)])
pad *= 0.9 + 0.1 * np.sin(2 * np.pi * 0.23 * tt)
sw = air * 0.55 + pad * 0.08
sw = np.stack([sw, np.roll(sw, 113)], 1) * env[:, None]
write('Nova_Inscription_Swell.wav', norm(sw, 0.42))

# ---------- yazı: her harf ----------
notes = [329.6, 392.0, 440.0, 523.3]   # la minör pentatonik, sıcak ve alçak
for k, f in enumerate(notes):
    d = 2.6 if k < 3 else 3.4; m = int(d * SR); tt = np.arange(m) / SR
    # taş tozu: harf belirdikçe seyrelen yumuşak tanecikler
    grit = np.zeros(m)
    for _ in range(140):
        t0 = abs(rng.normal(0.35, 0.3)); i0 = int(t0 * SR)
        g = int(rng.uniform(0.004, 0.012) * SR)
        if i0 + g >= m: continue
        grit[i0:i0 + g] += rng.standard_normal(g) * np.hanning(g) * rng.uniform(0.3, 1)
    grit = band(grit, 900, 5000) * 0.35
    # sıcak tını: yumuşak giriş, cam gibi değil (az üst harmonik)
    att = 1 - np.exp(-tt / 0.12)
    dec = np.exp(-tt / (1.1 if k < 3 else 1.5))
    tone = (np.sin(2 * np.pi * f * tt) + 0.22 * np.sin(2 * np.pi * 2 * f * tt + 0.7) + 0.06 * np.sin(2 * np.pi * 3.01 * f * tt)
            + 0.35 * np.sin(2 * np.pi * f / 2 * tt + 0.3)) * att * dec
    s = grit + tone * 0.32
    pan = [-0.25, -0.08, 0.08, 0.25][k]
    st = np.stack([s * (1 - pan), s * (1 + pan)], 1)
    fade = np.clip((d - tt) / 0.3, 0, 1)[:, None]
    write('Nova_Inscription_Letter_%d.wav' % (k + 1), norm(st * fade, 0.5))
print('sesler:', sorted(os.listdir(OUT)))
