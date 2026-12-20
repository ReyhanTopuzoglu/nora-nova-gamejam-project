# Görseldeki baloncukları arka plandan ayırır.
# Çıktılar (Assets/NovaCesme/Art):
#   Nova_Background.png       : baloncukların kenar ve parıltıları temizlenmiş arka plan (geri kalan her piksel orijinal)
#   Bubbles/Bubble_NN.png     : her baloncuk, orijinal yerine konunca görseli birebir yeniden oluşturan yarı saydam katman
#   Bubbles/bubbles.txt       : "no cx cy r" (görsel pikseli)
#   Nova_SideFill.png         : 16:9 ekranda görselin iki yanını dolduran, aynalanmış ve yumuşatılmış devam
#   Nova_Reference_Original.png : karşılaştırma için orijinal görsel
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'NovaCesme', 'Art'))
os.makedirs(os.path.join(ART, 'Bubbles'), exist_ok=True)

src = Image.open(os.path.join(HERE, 'Nova_Background.png')).convert('RGB')
src.save(os.path.join(ART, 'Nova_Reference_Original.png'))
O = np.asarray(src).astype(np.float32) / 255
H, W, _ = O.shape
B = json.load(open(os.path.join(HERE, 'bubbles.json')))
B = [(int(b[0]), int(b[1]), int(b[2])) for b in B]
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)


def inpaint(img, mask, iters=300, levels=True):
    """Maskelenmiş pikselleri çevresinden yumuşakça doldurur (çok ölçekli difüzyon)."""
    img = img.copy()
    if levels and min(img.shape[:2]) > 64:
        small = Image.fromarray((img * 255).astype(np.uint8)).resize((img.shape[1] // 2, img.shape[0] // 2), Image.BILINEAR)
        sm = Image.fromarray((mask * 255).astype(np.uint8)).resize(small.size, Image.BILINEAR)
        s = inpaint(np.asarray(small).astype(np.float32) / 255, np.asarray(sm) > 10, iters, True)
        up = np.asarray(Image.fromarray((s * 255).astype(np.uint8)).resize((img.shape[1], img.shape[0]), Image.BILINEAR)).astype(np.float32) / 255
        img[mask] = up[mask]
    m = mask[..., None]
    for _ in range(iters):
        p = np.pad(img, ((1, 1), (1, 1), (0, 0)), mode='edge')
        avg = (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) * 0.25
        img = np.where(m, avg, img)
    return img


def lum(a):
    return a[..., 0] * 0.299 + a[..., 1] * 0.587 + a[..., 2] * 0.114


# 1) Baloncuk diskleri (kenar payı ile) çevredeki gerçek görsel parçalarıyla yama yama doldurulur.
from patch_fill import fill
def M(r):
    return r * 1.1 + 5   # kenar payı: çember tahmini birkaç piksel kayabilir
disk = np.zeros((H, W), bool)
dists = []
own = np.full((H, W), -1, int)
best = np.full((H, W), 1e9, np.float32)
boxes = []
for i, (cx, cy, r) in enumerate(B):
    d = np.hypot(xx - cx, yy - cy)
    dists.append(d)
    inside = d <= M(r)
    disk |= inside
    # sahiplik: piksel hangi baloncuğun kenarına daha yakınsa onun
    score = np.abs(d - r) / max(r, 1.0)
    take = inside & (score < best)
    best[take] = score[take]; own[take] = i
    R = int(M(r)) + 3; S = int(max(60, r * 2.4))
    boxes.append((max(0, cx - R), max(0, cy - R), min(W, cx + R), min(H, cy + R),
                  max(0, cx - S), max(0, cy - S), min(W, cx + S), min(H, cy + S)))
order = sorted(range(len(B)), key=lambda i: B[i][2])   # küçükler önce
bigs = [i for i in order if B[i][2] > 55]
smalls = [i for i in order if B[i][2] <= 55]
bigmask = np.zeros((H, W), bool)
for i in bigs: bigmask |= dists[i] <= M(B[i][2])
BG = fill(O, disk, [boxes[i] for i in smalls], P=9, stride=2)
BG = fill(BG, bigmask, [boxes[i] for i in bigs], P=15, stride=2)   # büyük baloncuklar: daha büyük yama, daha tutarlı yapı
# yama sınırlarındaki keskin geçişleri çok hafif yumuşat (yalnızca disk içinde)
soft = np.asarray(Image.fromarray((BG * 255 + 0.5).astype(np.uint8)).filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.GaussianBlur(0.9))).astype(np.float32) / 255
BG = np.where(disk[..., None], soft, O)  # disk dışı: orijinal piksel, hiç değişmez
Image.fromarray((np.clip(BG, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(ART, 'Nova_Background.png'))

# 3) Her baloncuk: orijinal = a*C + (1-a)*BG olacak en küçük a ile renk/saydamlık ayrıştırma.
# 3) Her baloncuk iki katman:
#    Exact/Bubble_NN.png : orijinal = a*C + (1-a)*BG olacak en küçük a ile ayrıştırma. Yerindeyken görseli birebir verir (ilk kare).
#    Bubble_NN.png       : hareket için temizlenmiş görünüm (koyu arka plan farkları ve iç kısım bastırılmış).
# Arkası karmaşık (gövde, taş, yaprak) ya da görsel kenarında kesik olan baloncuklar, süzülürken
# sahnedeki temiz baloncuklardan birinin görünümüne yumuşakça geçer (bubbles.txt son sütun 0).
MESSY = {0, 1, 2, 3, 4, 5, 8, 9, 14, 17, 19, 23, 24, 25, 26, 27, 28, 29, 37, 38}
os.makedirs(os.path.join(ART, 'Bubbles', 'Exact'), exist_ok=True)
def save_rgba(path, a, o, b):
    a = np.where(a < 0.012, 0, a)
    c = np.clip(b + (o - b) / np.maximum(a, 1e-3)[..., None], 0, 1)
    c = np.where(a[..., None] > 0, c, b)  # saydam kenarlarda renk taşması olmasın
    out = np.concatenate([c, a[..., None]], 2)
    Image.fromarray((out * 255 + 0.5).astype(np.uint8), 'RGBA').save(path)
lines = []
for i, (cx, cy, r) in enumerate(B):
    R = int(M(r)) + 3
    size = 2 * R
    gy, gx = np.mgrid[0:size, 0:size].astype(np.float32)
    px = gx + cx - R + 0.5; py = gy + cy - R + 0.5
    inimg = (px >= 0) & (px < W) & (py >= 0) & (py < H)
    # görsel dışında kalan parçalar için ayna (baloncuk yaklaşık simetriktir)
    sx = np.where((px < 0) | (px >= W), 2 * cx - px, px)
    sy = np.where((py < 0) | (py >= H), 2 * cy - py, py)
    sx = np.clip(sx, 0, W - 1).astype(int); sy = np.clip(sy, 0, H - 1).astype(int)
    o = O[sy, sx]; b = BG[sy, sx]
    ownmask = (own[sy, sx] == i) | (own[sy, sx] == -1)
    dd = np.hypot(px - cx, py - cy)
    up = np.where(o > b, (o - b) / np.maximum(1 - b, 1e-3), (b - o) / np.maximum(b, 1e-3))
    a0 = np.clip(up.max(2), 0, 1)
    exact = a0 * (dd <= M(r)) * ownmask * inimg
    save_rgba(os.path.join(ART, 'Bubbles', 'Exact', 'Bubble_%02d.png' % i), exact, o, b)
    edge = np.clip((r * 1.06 + 2 - dd) / 2.0, 0, 1) * ownmask   # halkanın dışındaki arka plan parçası alınmaz
    dark = np.clip((lum(b) - lum(o) - 0.01) / 0.06, 0, 1)      # dal/taş gibi koyu farklar baloncuğa taşınmasın
    tt = dd / r
    a = a0 * (1 - 0.85 * dark) * (0.32 + 0.68 * np.clip((tt - 0.6) / 0.3, 0, 1)) * edge
    save_rgba(os.path.join(ART, 'Bubbles', 'Bubble_%02d.png' % i), a, o, b)
    lines.append('%d %d %d %d %d' % (i, cx, cy, r, 0 if i in MESSY else 1))
open(os.path.join(ART, 'Bubbles', 'bubbles.txt'), 'w').write('\n'.join(lines) + '\n')

# 4) Doğrulama: tam katmanlar yerine konunca orijinal elde ediliyor mu?
rec = BG.copy()
for i, (cx, cy, r) in enumerate(B):
    R = int(M(r)) + 3
    sp = np.asarray(Image.open(os.path.join(ART, 'Bubbles', 'Exact', 'Bubble_%02d.png' % i))).astype(np.float32) / 255
    x0, y0 = cx - R, cy - R
    ax0, ay0 = max(0, x0), max(0, y0); ax1, ay1 = min(W, x0 + 2 * R), min(H, y0 + 2 * R)
    s = sp[ay0 - y0:ay1 - y0, ax0 - x0:ax1 - x0]
    a = s[..., 3:4]
    rec[ay0:ay1, ax0:ax1] = s[..., :3] * a + rec[ay0:ay1, ax0:ax1] * (1 - a)
err = np.abs(rec - O)
print('yeniden oluşturma: ortalama hata %.4f, %%99 %.4f, en büyük %.4f (0-1 ölçeği)' % (err.mean(), np.percentile(err, 99), err.max()))
Image.fromarray((np.clip(rec, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(HERE, 'check_recompose.png'))

# 5) 16:9 yan dolgu: görsel aynalanıp yumuşatılır, hafifçe lavantaya çekilir.
FW = int(round(H * 16 / 9))
pad = (FW - W) // 2 + 8
bgimg = Image.fromarray((np.clip(BG, 0, 1) * 255 + 0.5).astype(np.uint8))
canvas = Image.new('RGB', (W + 2 * pad, H))
canvas.paste(bgimg, (pad, 0))
left = bgimg.crop((0, 0, pad, H)).transpose(Image.FLIP_LEFT_RIGHT)
right = bgimg.crop((W - pad, 0, W, H)).transpose(Image.FLIP_LEFT_RIGHT)
canvas.paste(left, (0, 0)); canvas.paste(right, (pad + W, 0))
bl = np.asarray(canvas.filter(ImageFilter.GaussianBlur(14))).astype(np.float32) / 255
lav = np.array([0.66, 0.58, 0.70], np.float32)
xs = np.arange(canvas.width, dtype=np.float32)
distx = np.maximum(pad - xs, xs - (pad + W)) .clip(0) / pad   # 0 kenarda, 1 en dışta
k = (0.35 * distx)[None, :, None]
raw = np.asarray(canvas).astype(np.float32) / 255
# dikiş görünmesin: kenarın hemen yanında aynalanmış görsel keskin, dışa doğru giderek yumuşar
wb = np.clip(distx * pad / 55.0, 0, 1)[None, :, None]
wb = wb * wb * (3 - 2 * wb)
bl = raw * (1 - wb) + bl * wb
side = bl * (1 - k) + lav * k
side *= (1 - 0.08 * distx)[None, :, None]
Image.fromarray((np.clip(side, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(ART, 'Nova_SideFill.png'))
print('yan dolgu', canvas.width, 'x', H, 'baloncuk', len(B))

