"""Önizleme miksajı: Unity'nin yazdığı audio_events.txt'yi (HospitalBirdAudio ile aynı zaman çizelgesi) okur,
oda ve monitör döngülerini altına koyar.  python mix_preview.py <wav klasörü> <audio_events.txt> <çıktı.wav> <süre sn>"""
import sys, wave
import numpy as np
SR = 48000
WAV, EV, OUT, DUR = sys.argv[1], sys.argv[2], sys.argv[3], float(sys.argv[4])


def load(n):
    w = wave.open(f"{WAV}/{n}.wav"); return np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(np.float64) / 32768


n = int(SR * DUR); mix = np.zeros((n, 2))
lines = [l.rstrip("\n").split("\t") for l in open(EV, encoding="utf-8")]
vol = lines[0]; room_v, mon_v = float(vol[2]), float(vol[4])
for name, v in (("HB_Amb_Room", room_v), ("HB_Amb_Monitor", mon_v)):
    x = load(name); x = np.tile(x, n // len(x) + 1)[:n]
    fade = np.minimum(1, np.arange(n) / (SR * 1.0))          # başta yumuşak giriş
    mix += (x * v * fade)[:, None] * np.sqrt(0.5) * 2 ** 0.5 * 0.7071
for l in lines[1:]:
    if l[0] != "SND" or not l[2]: continue
    t, clip, gain, pan, pitch, grp, gv = float(l[1]), l[2], float(l[3]), float(l[4]), float(l[5]), l[6], float(l[7])
    x = load(clip)
    if abs(pitch - 1) > 1e-3:
        idx = np.arange(0, len(x) - 1, pitch); x = np.interp(idx, np.arange(len(x)), x)
    i = int(t * SR); x = x[: max(0, n - i)]
    a = (pan + 1) * np.pi / 4
    mix[i:i + len(x), 0] += x * gain * gv * np.cos(a) * 1.4142
    mix[i:i + len(x), 1] += x * gain * gv * np.sin(a) * 1.4142
peak = np.max(np.abs(mix)); print("tepe", round(peak, 3))
if peak > 0.95: mix *= 0.95 / peak
mix[-int(SR * 0.5):] *= np.linspace(1, 0, int(SR * 0.5))[:, None]
d = (mix * 32767).astype("<i2")
with wave.open(OUT, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
