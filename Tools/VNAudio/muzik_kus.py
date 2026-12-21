"""Büşra 2026-12-21: teaser videosunun sesinden gerilim müziği döngüsü ve mezarlık için yakın kuş döngüsü. Çalıştırma: proje kökünden python Tools/VNAudio/muzik_kus.py"""
import wave, numpy as np
SR = 48000
def oku(f):
    w = wave.open(f); assert w.getframerate() == SR; ch = w.getnchannels(); d = np.frombuffer(w.readframes(w.getnframes()), np.int16).reshape(-1, ch) / 32768.0
    return d if ch == 2 else np.repeat(d, 2, 1)
def yaz(f, x):
    w = wave.open(f, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes()); w.close(); print(f, round(len(x) / SR, 2), 'sn tepe', abs(x).max().round(3), 'rms', np.sqrt((x ** 2).mean()).round(4))
def zarf(x, sn=.35):
    k = int(sn * SR); p = np.convolve((x ** 2).mean(1), np.hanning(k) / np.hanning(k).sum(), 'same'); return np.sqrt(np.maximum(p, 1e-9))
# --- gerilim: gümlemeden sona (2,2 sn - son); gür yer ile tınılar birbirine yaklaştırılır, uçlar birbirine geçer
t = oku('../Nora-vn-cikti/Gelen-sesler/teaser/teaser.wav')[int(2.2 * SR):int(9.98 * SR)]
z = zarf(t); t = t * np.clip((.09 / z) ** .6, .3, 2.2)[:, None]
gec = int(1.3 * SR); r = np.sin(np.linspace(0, np.pi / 2, gec))[:, None]; t[:gec // 4] *= np.linspace(0, 1, gec // 4)[:, None]
adim = len(t) - gec; N = 5; y = np.zeros((adim * N, 2))
for i in range(N):
    b = t.copy(); b[-gec:] *= r[::-1]; b[:gec] *= np.maximum(r, .0) if i else 1    # ilk turda gümleme tam girer
    if i: g = np.ones(len(b)); g[:int(2.2 * SR)] = np.linspace(.55, 1, int(2.2 * SR)); b *= g[:, None]
    np.add.at(y, (i * adim + np.arange(len(b))) % len(y), b)
y *= .13 / np.sqrt((y ** 2).mean()); y /= max(1, abs(y).max() / .9); yaz('Assets/NoraVN/Audio/Muzik_Gerilim.wav', y)
# --- mezarlık kuşları: seyrek, yumuşak, 41 sn döngü (Nar Ağacı'nın kendi kuşları)
rng = np.random.default_rng(21); L = 41 * SR; k = np.zeros((L, 2)); an = 1.0
while an < 39.5:
    b = oku('Assets/NarAgaci/Audio/Nar_Bird_0%d.wav' % rng.integers(1, 7)) * rng.uniform(.35, 1); p = rng.uniform(.2, .8); s = int(an * SR)
    np.add.at(k, (s + np.arange(len(b))) % L, b * [np.cos(p * np.pi / 2), np.sin(p * np.pi / 2)])
    for j, (g, a) in enumerate([(.11, .3), (.23, .2), (.37, .12)]): np.add.at(k, (s + int(g * SR) + np.arange(len(b))) % L, b[:, ::-1] * a * .6)   # açık havada hafif yankı
    an += rng.uniform(.8, 1.4) if rng.random() < .4 else rng.uniform(2.2, 4.6)
yaz('Assets/NoraVN/Audio/Mezarlik_Kuslar.wav', k * (.5 / abs(k).max()))
