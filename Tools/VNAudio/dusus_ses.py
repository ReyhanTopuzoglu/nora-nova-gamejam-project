"""Düşüş sahnesinin sentezlenmiş sesleri. Kullanım: python dusus_ses.py <klasör>"""
import sys, wave, numpy as np
R = 44100; rng = np.random.default_rng(859)
def suz(x, f): X = np.fft.rfft(x); q = np.fft.rfftfreq(x.size, 1 / R); return np.fft.irfft(X * f(q), x.size)
def lp(x, a): return suz(x, lambda q: 1 / np.sqrt(1 + (q / a) ** 4))
def bp(x, a, b): return suz(x, lambda q: 1 / np.sqrt((1 + (q / b) ** 4) * (1 + (a / np.maximum(q, 1)) ** 4)))
def yaz(ad, x, tepe=.85):
    x = np.tanh(x / np.abs(x).max() * 1.2); x = x / np.abs(x).max() * tepe; x[-400:] *= np.linspace(1, 0, 400)
    with wave.open(f'{sys.argv[1]}/{ad}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32767).astype('<i2').tobytes())
def T(s): return np.arange(int(R * s)) / R
def catlama(t, t0, g, f=1400):
    d = np.clip(t - t0, 0, None); on = t >= t0; return on * g * (bp(rng.normal(size=t.size), f * .5, f * 2.2) * np.exp(-d * 55) * 3 + np.sin(2 * np.pi * 170 * d) * np.exp(-d * 28) * .8)
t = T(.9); g = np.sin(2 * np.pi * np.cumsum(150 + 70 * np.sin(2 * np.pi * 1.3 * t) + 25 * rng.normal(size=t.size).cumsum() / 120) / R); yaz('Dusus_Gicirti', bp(np.sign(g) * .5 + g, 200, 2200) * np.sin(np.pi * t / .9) ** .7 + catlama(t, .55, .7), .5)
t = T(1.5); x = sum(catlama(t, a, b, f) for a, b, f in ((0, 1.6, 900), (.05, 1, 1500), (.13, .9, 1100), (.24, .6, 1900), (.37, .45, 1400), (.55, .3, 2100), (.8, .2, 1700))); x += np.sin(2 * np.pi * (62 * t + 14 * (1 - np.exp(-t * 14)) / 14)) * np.exp(-t * 7) * 2.2; yaz('Dusus_Kirilma', x, .95)
t = T(4); n = rng.normal(size=t.size); k = np.clip(t / 3.4, 0, 1); lo = lp(n, 260) * 3.2; hi = bp(n, 420, 1500) * 1.5; x = (lo * (.35 + .65 * k) + hi * k ** 2) * (1 + .22 * np.sin(2 * np.pi * (2 * t + .6 * t * t))) * np.clip(t / .5, 0, 1); yaz('Dusus_Ruzgar', x, .75)
t = T(2.2); x = np.sin(2 * np.pi * (38 * t + 40 * (1 - np.exp(-t * 16)) / 16)) * np.exp(-t * 3.6) * 2.6 + lp(rng.normal(size=t.size), 420) * np.exp(-t * 13) * 5; x += sum(catlama(t, a, b, 800) for a, b in ((.0, .9), (.16, .35), (.31, .2))); yaz('Dusus_Carpma', x, .98)
