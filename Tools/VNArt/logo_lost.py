"""Büşra 2026-12-21: logodaki "The Last Memories" -> "The Lost Memories". o harfi aynı yazının "Memories" kelimesinden alınır, "st" 2 piksel sağa kayar; görselin geri kalanı değişmez.
Kullanım: python Tools/VNArt/logo_lost.py <Last yazılı BG_AnaMenu.png> <çıktı.png>"""
import sys, numpy as np, cv2
a = cv2.imread(sys.argv[1]); y0, y1, x0, x1 = 262, 298, 240, 670; p = a[y0:y1, x0:x1].astype(np.float32)
m = (np.abs(p - np.median(p.reshape(-1, 3), 0)).max(2) > 9).astype(np.uint8); m = 1.0 - cv2.dilate(m, np.ones((3, 3), np.uint8)); w = m[..., None] + 1e-6
bg = cv2.GaussianBlur(p * w, (0, 0), 7) / cv2.GaussianBlur(w, (0, 0), 7)[..., None]   # yazısız duvar: yalnız temiz duvar piksellerinden
f = p - bg; q = p.copy()
def X(z): return 250 + z / 4 - x0            # 4 kat büyütülmüş kesitteki konumdan yerel piksele
s = slice(int(X(511)), int(X(756))); q[:, s] = bg[:, s]
def koy(b, e, kay):
    b, e = int(round(X(b))), int(round(X(e))); g = np.ones(e - b, np.float32); g[0] = g[-1] = .5; q[:, b + kay:e + kay] += f[:, b:e] * g[None, :, None]
koy(1222, 1330, round((511 - 1222) / 4)); koy(612, 750, 2)
b = a.copy(); b[y0:y1, x0 + s.start:x0 + s.stop] = np.clip(q[:, s], 0, 255).astype(np.uint8); cv2.imwrite(sys.argv[2], b)
d = np.argwhere((a != b).any(2)); print('değişen alan y,x:', d.min(0), d.max(0))
cv2.imwrite(r'C:/Users/busra/AppData/Local/Temp/claude/s/128850369615/scratchpad/logo2.png', cv2.resize(np.vstack([a[250:310, 250:670], b[250:310, 250:670]]), None, fx=4, fy=4, interpolation=cv2.INTER_CUBIC))
