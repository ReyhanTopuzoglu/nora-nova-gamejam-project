"""
Nora | Hastane penceresi kuş sahnesi sesleri.
Tüm sesler bu betikle sıfırdan sentezlenir (dış kaynak yok, lisans sorunu yok). Yalnızca numpy.
Çalıştırma:  python synth_hospital_bird_audio.py <çıktı klasörü>
48 kHz, 16-bit, mono WAV. Aynı seed ile hep aynı dosyalar üretilir.
Kuşla ilgili sesler (kanat, ayak, gaga, ötüş) pencere camının arkasından duyulur: tizler kısılmıştır.
"""
import os, sys, wave
import numpy as np

SR = 48000
OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
os.makedirs(OUT, exist_ok=True)


def secs(s): return int(round(s * SR))


def spectral(x, gain_fn):
    """FFT ile filtre (döngüsel: döngü seslerinde ek yeri oluşmaz)."""
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(X * gain_fn(f), len(x))


def band(x, lo, hi, soft=0.35):
    def g(f):
        a = 1 / (1 + (lo / np.maximum(f, 1)) ** (4 / soft * 0.5))
        b = 1 / (1 + (f / hi) ** (4 / soft * 0.5))
        return a * b
    return spectral(x, g)


def lowpass(x, fc, order=2): return spectral(x, lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * order)))
def highpass(x, fc, order=2): return spectral(x, lambda f: 1 / np.sqrt(1 + (fc / np.maximum(f, 1e-3)) ** (2 * order)))
def pink(n, rng):
    w = rng.standard_normal(n)
    return spectral(w, lambda f: 1 / np.sqrt(np.maximum(f, 20)))
def glass(x):  # pencere camı arkası: tizler belirgin kısık, biraz da gövde
    return lowpass(x, 1600, 2) * 0.9


def norm(x, peak=0.9):
    m = np.max(np.abs(x)) or 1
    return x / m * peak


def env_adsr(n, a, d, s_level, r):
    e = np.ones(n) * s_level
    na, nd, nr = secs(a), secs(d), secs(r)
    e[:na] = np.linspace(0, 1, na) ** 2
    e[na:na + nd] = np.linspace(1, s_level, nd)
    e[n - nr:] *= np.linspace(1, 0, nr) ** 1.5
    return e


def save(name, x, peak=0.9):
    x = norm(x, peak)
    fade = min(secs(0.004), len(x) // 4)
    if not name.startswith("HB_Amb"):
        x[:fade] *= np.linspace(0, 1, fade); x[-fade:] *= np.linspace(1, 0, fade)
    d = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
    print(name, f"{len(x) / SR:.2f} sn")


# ------------------------------------------------------------------ 1) oda tonu (döngü, 40 sn)
def room_tone():
    r = np.random.default_rng(1); n = secs(40)
    air = lowpass(pink(n, r), 380, 2)                         # havalandırma hışırtısı
    air = air / np.std(air)
    hiss = highpass(lowpass(r.standard_normal(n), 5000), 1500) # menfezden ince hava
    hiss = hiss / np.std(hiss) * 0.08
    t = np.arange(n) / SR
    hum = 0.10 * np.sin(2 * np.pi * 100 * t) + 0.04 * np.sin(2 * np.pi * 200 * t + 1) + 0.02 * np.sin(2 * np.pi * 300 * t)
    hum *= 0.85 + 0.15 * np.sin(2 * np.pi * t / 40 * 3)       # döngüye tam oturan yavaş dalgalanma
    slow = 0.85 + 0.15 * np.sin(2 * np.pi * t / 40 * 2 + 0.5)
    return (air * 0.55 * slow + hiss + hum) 


# ------------------------------------------------------------------ 2) monitör bip sesi (döngü, 40 sn, her 1.0 sn bir bip)
def monitor_loop():
    n = secs(40); x = np.zeros(n); t = np.arange(secs(0.11)) / SR
    tone = np.sin(2 * np.pi * 960 * t) + 0.25 * np.sin(2 * np.pi * 1920 * t)
    e = np.minimum(1, t / 0.006) * np.exp(-t / 0.05)
    beep = tone * e
    for k in range(40):
        i = secs(k * 1.0 + 0.3)
        x[i:i + len(beep)] += beep
    # yan odadan / koridordan geliyor: kısık ve yumuşak, küçük oda yankısı
    x = lowpass(x, 2200, 2)
    ir = np.exp(-np.arange(secs(0.25)) / secs(0.06)) * np.random.default_rng(2).standard_normal(secs(0.25)) * 0.12
    x = np.real(np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(np.r_[1, ir[1:]], n), n))   # döngüsel yankı
    return x


# ------------------------------------------------------------------ 3) uzak hastane olayları
def steps():
    r = np.random.default_rng(3); n = secs(4.2); x = np.zeros(n)
    for k in range(7):
        i = secs(0.25 + k * 0.52 + r.uniform(-0.02, 0.02))
        L = secs(0.09); t = np.arange(L) / SR
        click = r.standard_normal(L) * np.exp(-t / 0.012) + 0.6 * np.sin(2 * np.pi * 110 * t) * np.exp(-t / 0.03)
        g = np.sin(np.pi * (k + 0.5) / 7) ** 1.2                   # yaklaşıp uzaklaşan adımlar
        x[i:i + L] += click * g
    x = band(x, 120, 1400)
    return x


def door():
    r = np.random.default_rng(4); n = secs(1.6); t = np.arange(n) / SR
    x = r.standard_normal(n) * np.exp(-t / 0.05) * 0.5
    x += np.sin(2 * np.pi * 72 * t) * np.exp(-t / 0.18) + 0.5 * np.sin(2 * np.pi * 131 * t) * np.exp(-t / 0.12)
    latch = np.zeros(n); i = secs(0.09); L = secs(0.03)
    latch[i:i + L] = r.standard_normal(L) * np.exp(-np.arange(L) / secs(0.005)) * 0.6
    x = lowpass(x + latch, 900, 2)
    tail = np.exp(-t / 0.35) * lowpass(r.standard_normal(n), 500) * 0.15   # koridor yankısı
    return x + tail


def cart():
    r = np.random.default_rng(5); n = secs(5.0); t = np.arange(n) / SR
    roll = lowpass(r.standard_normal(n), 300) * (1 + 0.5 * np.sin(2 * np.pi * 9 * t))
    rattle = np.zeros(n)
    for _ in range(70):
        i = r.integers(0, n - secs(0.03)); L = secs(0.02)
        rattle[i:i + L] += r.standard_normal(L) * np.exp(-np.arange(L) / secs(0.004)) * r.uniform(0.2, 0.6)
    rattle = band(rattle, 900, 3500)
    shape = np.sin(np.pi * t / t[-1]) ** 1.5
    return lowpass((roll * 0.8 + rattle * 0.5) * shape, 2500)


def chime():
    n = secs(3.2); x = np.zeros(n)
    for k, (f, st) in enumerate([(659.3, 0.0), (523.3, 0.55)]):
        i = secs(st); t = np.arange(n - i) / SR
        tone = np.sin(2 * np.pi * f * t) + 0.3 * np.sin(2 * np.pi * f * 2.01 * t) + 0.1 * np.sin(2 * np.pi * f * 3.0 * t)
        x[i:] += tone * np.minimum(1, t / 0.01) * np.exp(-t / 0.7)
    return lowpass(x, 1800, 2)


# ------------------------------------------------------------------ 4) kanat sesleri (camın arkasından)
def wing_flap(seed, dur=0.26, bright=1.0):
    """Yumuşak "pır pır": tüylerin hızlı titreşimi. Alçak darbe (güm) yok; birkaç çok kısa, yumuşak
    hava fısıltısı art arda, sonlara doğru sönerek. Camın arkasından, kısık."""
    r = np.random.default_rng(seed); n = secs(dur); t = np.arange(n) / SR
    x = np.zeros(n)
    rate = r.uniform(17, 22) * bright            # saniyedeki "pır" sayısı
    k, pos = 0, 0.0
    while pos < dur * 0.85:
        L = secs(r.uniform(0.028, 0.040)); i = secs(pos)
        if i + L >= n: break
        tt = np.arange(L) / SR
        burst = band(r.standard_normal(L), 700, 3200) * np.sin(np.pi * tt / tt[-1]) ** 2
        g = np.exp(-pos / (dur * 0.45)) * (0.7 + 0.3 * r.uniform())
        x[i:i + L] += burst * g
        pos += 1.0 / rate * r.uniform(0.85, 1.15); k += 1
    x = lowpass(x, 2400, 2)                       # cam: tizleri yumuşat
    x = band(x, 400, 6000)                        # alçak gürültü yok
    return x * np.sin(np.pi * t / t[-1]) ** 0.5


def wing_fold():
    r = np.random.default_rng(20); n = secs(1.1); t = np.arange(n) / SR
    x = np.zeros(n)
    for k, (st, g) in enumerate([(0.0, 1.0), (0.22, 0.7), (0.5, 0.45), (0.78, 0.3)]):   # tüylerin yerine oturması
        i = secs(st); L = secs(0.28); tt = np.arange(L) / SR
        b = band(r.standard_normal(L), 700, 3500) * (np.sin(np.pi * tt / tt[-1]) ** 3) * g * 0.7
        x[i:i + L] += b[: n - i]
    return glass(x)


def land_tap():
    r = np.random.default_rng(21); n = secs(0.25); t = np.arange(n) / SR
    x = np.zeros(n)
    for st, g in ((0.0, 1.0), (0.035, 0.7)):                 # iki ayak, mermerde tırnak
        i = secs(st); L = secs(0.05); tt = np.arange(L) / SR
        x[i:i + L] += (r.standard_normal(L) * np.exp(-tt / 0.004) + 0.8 * np.sin(2 * np.pi * 260 * tt) * np.exp(-tt / 0.02)) * g
    return glass(x)


def peck(seed):
    r = np.random.default_rng(seed); n = secs(0.07); t = np.arange(n) / SR
    f = r.uniform(1700, 2300)
    x = r.standard_normal(n) * np.exp(-t / 0.0025) * 0.6 + np.sin(2 * np.pi * f * t) * np.exp(-t / 0.012)
    return glass(x)


# ------------------------------------------------------------------ 5) kuş sesi (çok az): alçak, gizemli, yumuşak iki notalı ötüş
def bird_call(seed, notes):
    r = np.random.default_rng(seed); total = sum(d + g for (_, _, d, g) in notes) + 0.4
    n = secs(total); x = np.zeros(n); pos = 0.05
    for (f0, f1, d, gap) in notes:
        L = secs(d); t = np.arange(L) / SR
        f = f0 + (f1 - f0) * (t / d) ** 0.7
        vib = 1 + 0.012 * np.sin(2 * np.pi * 26 * t)
        ph = 2 * np.pi * np.cumsum(f * vib) / SR
        e = np.sin(np.pi * t / d) ** 1.3
        tone = (np.sin(ph) + 0.18 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph)) * e
        i = secs(pos); x[i:i + L] += tone; pos += d + gap
    x += lowpass(r.standard_normal(n), 3000) * 0.004
    # dışarıdan, cam arkasından; hafif açık hava yankısı
    x = glass(x)
    tail = np.zeros(n); tail[secs(0.12):] = x[: n - secs(0.12)] * 0.18
    return x + lowpass(tail, 900)


if __name__ == "__main__":
    save("HB_Amb_Room", room_tone(), 0.8)
    save("HB_Amb_Monitor", monitor_loop(), 0.8)
    save("HB_Hosp_Steps", steps()); save("HB_Hosp_Door", door()); save("HB_Hosp_Cart", cart()); save("HB_Hosp_Chime", chime())
    for i, (s, d, b) in enumerate([(11, 0.22, 1.0), (12, 0.20, 0.95), (13, 0.24, 1.05), (14, 0.21, 1.0)]):
        save(f"HB_Wing_Flap_{i + 1:02d}", wing_flap(s, d, b))
    save("HB_Wing_Fold", wing_fold()); save("HB_Land_Tap", land_tap())
    for i in range(3): save(f"HB_Peck_{i + 1:02d}", peck(30 + i))
    save("HB_Bird_Call_01", bird_call(40, [(1450, 1900, 0.22, 0.10), (1750, 1350, 0.34, 0.0)]))
    save("HB_Bird_Call_02", bird_call(41, [(1600, 1680, 0.16, 0.06), (1600, 1680, 0.16, 0.08), (1900, 1400, 0.30, 0.0)]))
