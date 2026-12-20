# Görseldeki baloncukların yaklaşık çemberlerini, kenar parlaklığına göre hassaslaştırır.
import numpy as np, json, sys
from PIL import Image, ImageDraw
im = np.asarray(Image.open('Nova_Background.png').convert('RGB')).astype(np.float32) / 255
g = im.mean(2)
gx = np.zeros_like(g); gy = np.zeros_like(g)
gx[:, 1:-1] = g[:, 2:] - g[:, :-2]; gy[1:-1] = g[2:] - g[:-2]
H, W = g.shape
approx = [(25,115,48),(192,35,95),(310,185,55),(459,88,36),(400,10,60),(500,30,45),(533,138,16),(110,175,27),(88,317,56),(238,322,43),(471,363,50),
(180,382,22),(160,465,25),(200,518,22),(60,595,88),(408,242,20),(472,242,12),(200,262,40),(632,25,26),
(5,745,45),(92,748,15),(123,797,22),(205,800,28),(65,957,67),(145,1093,65),(30,1132,40),(20,1270,55),(120,1290,75),(30,1390,80),(225,1375,75),(330,1380,30),
(985,58,27),(1118,108,25),(1257,40,42),(855,240,12),(1183,270,18),(1450,575,37),(1485,1010,75),(1520,1340,70)]
if len(sys.argv) > 2:
    approx = [tuple(a[:3]) for a in json.load(open(sys.argv[2]))]
ang = np.linspace(0, 2 * np.pi, 360, endpoint=False)
def score(cx, cy, r):
    x = cx + r * np.cos(ang); y = cy + r * np.sin(ang)
    ok = (x >= 1) & (x < W - 1) & (y >= 1) & (y < H - 1)
    if ok.sum() < 60: return -1
    xi = x[ok].astype(int); yi = y[ok].astype(int)
    rx = np.cos(ang[ok]); ry = np.sin(ang[ok])
    return np.abs(gx[yi, xi] * rx + gy[yi, xi] * ry).mean()
out = []
for cx, cy, r in approx:
    best = (score(cx, cy, r), cx, cy, r)
    d = max(4, int(r * 0.18)); st = 1 if r < 30 else 2
    for dx in range(-d, d + 1, st):
        for dy in range(-d, d + 1, st):
            for dr in range(-d, d + 1, st):
                rr = r + dr
                if rr < 6: continue
                s = score(cx + dx, cy + dy, rr)
                if s > best[0]: best = (s, cx + dx, cy + dy, rr)
    out.append([int(best[1]), int(best[2]), int(best[3]), round(float(best[0]), 4)])
json.dump(out, open('bubbles_raw.json', 'w'))
o = Image.open('Nova_Background.png').convert('RGB'); dr = ImageDraw.Draw(o)
for i, (cx, cy, r, s) in enumerate(out):
    dr.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(0, 255, 0), width=2); dr.text((cx - 5, cy - 5), str(i), fill=(255, 255, 0))
o.save(sys.argv[1] + '/bub_check.png')
print(out)
