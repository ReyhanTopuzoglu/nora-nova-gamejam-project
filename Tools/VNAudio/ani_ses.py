"""Fanuslar Ülkesi'nde aralara serpiştirilen 3-4 saniyelik anı sesleri (Reyhan 2026-12-20). Kaynaklar: Nora-vn-cikti/Gelen-sesler (KAYNAKLAR.txt, hepsi CC0).
Ani_*.wav: bir kez çalan kısa ses. Fanus_*.wav: fanusa yaklaşınca arada susarak tekrar eden hâli (yalnız tatlı anılar). Bebek gülüşleri gelince Ani_Bebek de üretilir: iki kayıt üst üste, Nora ile Nova gibi.
Kullanım: python Tools/VNAudio/ani_ses.py"""
import os, wave, glob, numpy as np
B = os.path.dirname(os.path.abspath(__file__)); KOK = os.path.join(B, '..', '..', 'Assets'); GELEN = os.path.join(B, '..', '..', '..', 'Nora-vn-cikti', 'Gelen-sesler'); CIKTI = os.path.join(KOK, 'NoraVN', 'Audio', 'Fanus'); SR = 44100
def oku(yol):
    with wave.open(yol) as w: n, ch, sw, sr = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate(); b = w.readframes(n)
    if sw == 2: x = np.frombuffer(b, '<i2') / 32768
    else: a = np.frombuffer(b, 'u1').reshape(-1, 3).astype(np.int32); x = ((a[:, 0] | a[:, 1] << 8 | a[:, 2] << 16) << 8 >> 8) / 8388608
    x = x.reshape(-1, ch).mean(1); t = np.arange(int(len(x) / sr * SR)) / SR; return np.interp(t, np.arange(len(x)) / sr, x)
def kes(x, bas, sn, gir=.25, cik=.9):
    x = x[int(bas * SR):int((bas + sn) * SR)].copy(); t = np.arange(len(x)) / SR; return x * np.minimum(1, t / gir) * np.clip((len(x) / SR - t) / cik, 0, 1)
def cam(x, ic=.28):   # camın ardından gelir gibi: tizler yumuşar, kısa bir yankı eklenir
    n = len(x) + int(.5 * SR); f = np.fft.rfft(x, n); k = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(f / (1 + (k / 5200) ** 2), n); o = y.copy()
    for d, g in ((.061, ic), (.113, ic * .7), (.187, ic * .45), (.29, ic * .25)): i = int(d * SR); o[i:] += y[:-i] * g
    return o
def duzey(y, rms, tepe=.6): a = np.abs(y); g = rms / np.sqrt((y[a > a.max() * .05] ** 2).mean()); return y * min(g, tepe / a.max())
def yaz(ad, y):
    with wave.open(os.path.join(CIKTI, ad + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
    print(ad, round(len(y) / SR, 1), 'sn')
def dongu(ad, y, sn): z = np.zeros(int(sn * SR)); z[:len(y)] = y; yaz(ad, z)

k = duzey(cam(kes(oku(GELEN + '/group_giggling.wav'), 0, 3.5, .05)), .1); yaz('Ani_Kahkaha', k); dongu('Fanus_Kahkaha', k, 7)
x = oku(GELEN + '/applause_fireworks.wav'); n = int(3.6 * SR); p = max(range(0, len(x) - 10 * SR, SR // 2), key=lambda i: np.abs(x[i:i + n]).max()); print('havai fişek', p / SR)
k = duzey(cam(kes(x, p / SR, 3.6, .4, 1.2)), .09); yaz('Ani_Kutlama', k); dongu('Fanus_Kutlama', k, 8)
yaz('Ani_Kavga', duzey(cam(kes(oku(GELEN + '/crowd_shouting_0.wav'), 9, 3.3, .3, 1.1)), .07))
yaz('Ani_Cam', duzey(cam(oku(KOK + '/Fire/Audio/Glass/Glass_Break_01.wav')), .08, .4))
kz = oku(CIKTI + '/Fanus_Kaza.wav'); yaz('Ani_Kaza', kes(kz, .4, 3.4, .01, 1.2))
bebek = [glob.glob(GELEN + '/*' + no + '*.wav') for no in ('1418', '0980')]
if all(bebek):
    # gülüşler sırayla kabarsın: önce bebek (Nova), ortada büyük çocuk (Nora), sonunda yine bebek
    a = duzey(kes(oku(bebek[0][0]), 0, 3.4, .05, .8), .1); b = duzey(kes(oku(bebek[1][0]), 2.6, 3.5, .08, .6), .1); i = int(.3 * SR); y = np.zeros(int(4 * SR)); y[i:i + len(a)] += a; y[:len(b)] += b; k = duzey(cam(y[:int(4 * SR)]), .11); yaz('Ani_Bebek', k); dongu('Fanus_Bebek', k, 7.5)
else: print('bebek gülüşleri bekleniyor')
