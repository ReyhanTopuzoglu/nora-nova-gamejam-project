"""Pelerin giyilirken duyulan pırıltı: yükselen küçük çanlar, hafif kumaş hışırtısı. Kullanım (Nora-vn-preview içinden): python Tools/VNAudio/pelerin_ses.py"""
import wave, numpy as np
R = 44100; rng = np.random.default_rng(11); t = np.arange(int(R * 2.8)) / R; x = np.zeros(t.size)
def can(t0, f, g):
    d = np.clip(t - t0, 0, None); on = t >= t0; return on * g * sum(a * np.sin(2 * np.pi * f * o * d) * np.exp(-d * k) for o, a, k in ((1, 1, 3.6), (2.76, .35, 6), (5.4, .14, 11)))
nota = [1046.5, 1318.5, 1568, 1975.5, 2093, 2637, 3136, 3951]
for i, f in enumerate(nota): x += can(.1 + i * .11, f, .5 - i * .035)
for _ in range(16): x += can(rng.uniform(.7, 1.9), rng.choice(nota[3:]) * rng.choice([1, 2]), rng.uniform(.04, .12))
n = rng.normal(size=t.size); F = np.fft.rfft(n); q = np.fft.rfftfreq(n.size, 1 / R); n = np.fft.irfft(F * np.exp(-((q - 1800) / 1100) ** 2), n.size); x += n / np.abs(n).max() * .5 * np.exp(-((t - .75) / .28) ** 2)
x = x / np.abs(x).max() * .6; x[-4000:] *= np.linspace(1, 0, 4000)
with wave.open('Assets/NoraVN/Audio/Pelerin_Parilti.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32767).astype('<i2').tobytes())
