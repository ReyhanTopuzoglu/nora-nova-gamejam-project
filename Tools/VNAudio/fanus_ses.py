"""Fanuslara yaklaşınca duyulan döngü sesleri. Projedeki hazır kayıtları karıştırır; müzik kutusu, dalga ve saat tıkırtısı burada üretilir.
Kullanım: python Tools/VNAudio/fanus_ses.py"""
import os, wave, numpy as np
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets'); CIKTI = os.path.join(KOK, 'NoraVN', 'Audio', 'Fanus'); SR = 32000; rng = np.random.default_rng(7)

def oku(yol):
    with wave.open(os.path.join(KOK, yol)) as w:
        n, ch, sw, sr = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate(); b = w.readframes(n)
    if sw == 2: x = np.frombuffer(b, '<i2') / 32768
    elif sw == 3: a = np.frombuffer(b, 'u1').reshape(-1, 3).astype(np.int32); x = ((a[:, 0] | a[:, 1] << 8 | a[:, 2] << 16) << 8 >> 8) / 8388608
    else: raise ValueError(yol, sw)
    x = x.reshape(-1, ch).mean(1); t = np.arange(int(len(x) / sr * SR)) / SR; return np.interp(t, np.arange(len(x)) / sr, x)
def koy(y, x, sn, g=1.0):   # döngünün sonundan taşan kısım başa sarar
    i = (int(sn * SR) + np.arange(len(x))) % len(y); np.add.at(y, i, x * g)
def alcak(n, hz):   # döngüsel alçak geçiren gürültü
    f = np.fft.rfft(rng.standard_normal(n)); k = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(f / (1 + (k / hz) ** 2), n); return y / np.abs(y).max()
def yaz(ad, y, tepe):
    y = y / np.abs(y).max() * tepe
    with wave.open(os.path.join(CIKTI, ad + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
    print(ad, round(len(y) / SR, 1), 'sn')
def bos(sn): return np.zeros(int(sn * SR))

os.makedirs(CIKTI, exist_ok=True)
y = bos(11)
for f, s, g in (('Paper_Unfold_01', .3, 1), ('Paper_Slide', 3.4, .7), ('Paper_Unfold_02', 7, .9)): koy(y, oku(f'Letter/Audio/Paper/{f}.wav'), s, g)
yaz('Fanus_Mektup', y, .5)
y = bos(12); t = np.arange(len(y)) / SR; y += alcak(len(y), 500) * (.25 + .75 * np.sin(np.pi * t / 4) ** 4)
g = oku('NoraVN/Audio/Dusus_Gicirti.wav'); g /= np.abs(g).max()
for s in (1.8, 6.1, 9.6): koy(y, g, s, .28)
yaz('Fanus_Gemi', y, .5)
y = bos(12.8)   # kısa, özgün bir müzik kutusu ezgisi
for i, m in enumerate([76, 79, 83, 81, 79, 76, 74, 71, 72, 76, 79, 78, 76, 74, 71, 0]):
    if not m: continue
    f = 440 * 2 ** ((m - 69) / 12); u = np.arange(int(2.6 * SR)) / SR; koy(y, sum(a * np.sin(2 * np.pi * f * k * u) * np.exp(-u * d) for k, a, d in ((1, 1, 2.2), (2.01, .35, 4), (4.1, .22, 7))) * np.minimum(1, u * 400), i * .8)
yaz('Fanus_MuzikKutusu', y, .42)
y = bos(12); r = oku('NarAgaci/Audio/Nar_Wind_Leaves.wav'); n = len(y); k = int(1.5 * SR); a = r[:n + k].copy(); u = np.linspace(0, 1, k); a[:k] = a[:k] * u + a[n:n + k] * (1 - u); y += a[:n] / np.abs(a[:n]).max() * .35
for i, s in enumerate((.8, 3.5, 5.2, 8.4, 10.3)): b = oku(f'NarAgaci/Audio/Nar_Bird_0{i + 1}.wav'); koy(y, b / np.abs(b).max(), s, .5)
yaz('Fanus_Bahce', y, .5)
y = bos(8)
for i in range(8): b = oku('Audio/SFX/PH_SFX_%s.wav' % ('Tick' if i % 2 == 0 else 'Tock')); koy(y, b, i)
yaz('Fanus_Saat', y, .5)

# ---- 2026-12-20: cam kırılması, kaza (projedeki kayıtlardan) ve Lethe Gölü'nün suyu (burada üretilir)
def tepe(x): return x / np.abs(x).max()
y = bos(9)
for f, s, g in (('Fire/Audio/Glass/Glass_Break_01.wav', .4, 1), ('Fire/Audio/Glass/Glass_Break_02.wav', 5, .8)): koy(y, tepe(oku(f)), s, g)
yaz('Fanus_Cam', y, .5)
y = bos(10)
for f, s, g in (('NoraVN/Audio/Dusus_Carpma.wav', .5, 1), ('Fire/Audio/Wood/Beam_Fall_02.wav', .52, .7), ('Fire/Audio/Glass/Glass_Break_02.wav', .6, .55), ('Fire/Audio/Wood/Beam_Debris_02.wav', 1.1, .4)): koy(y, tepe(oku(f)), s, g)
y += alcak(len(y), 160) * .05
yaz('Fanus_Kaza', y, .5)
y = bos(28); t = np.arange(len(y)) / SR; T = len(y) / SR
for hz, n, faz, g in ((420, 5, 0, .5), (800, 7, 1.3, .28), (1500, 8, 2.1, .1)): y += alcak(len(y), hz) * (.3 + .7 * (.5 + .5 * np.sin(2 * np.pi * n * t / T + faz)) ** 2) * g   # kıyıya usulca vuran su
for s in np.sort(rng.uniform(0, 28, 26)):   # küçük damla ve kabarcıklar
    u = np.arange(int(.16 * SR)) / SR; f0 = rng.uniform(480, 1100); d = np.sin(2 * np.pi * (f0 * u + f0 * 2.2 * u * u)) * np.exp(-u * rng.uniform(28, 45)) * np.minimum(1, u * 500); g = rng.uniform(.04, .14)
    for k in range(4): koy(y, d, s + k * .19, g * .42 ** k)   # gölün yankısı
CIKTI = os.path.join(KOK, 'NoraVN', 'Audio'); yaz('Lethe_Su', y, .45)
