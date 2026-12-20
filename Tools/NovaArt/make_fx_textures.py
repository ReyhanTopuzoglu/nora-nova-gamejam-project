# Su, halka, damla, kitabe ışığı ve NOVA harfleri için küçük dokular üretir (Assets/NovaCesme/Art/FX).
# Harfler: Perpetua Titling (Windows yazı tipi) ile çizilir, taşa oyulmuş gibi iç gölge + alt kenar ışığı verilir.
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
FX = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'NovaCesme', 'Art', 'FX'))
os.makedirs(FX, exist_ok=True)


def save(a, name):
    a = np.clip(a, 0, 1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(FX, name))


# Döşenebilir gürültü (su çizgileri ve taştan belirme için)
rng = np.random.default_rng(7)
def tile_noise(n, octaves):
    acc = np.zeros((n, n), np.float32); amp = 1; tot = 0
    for o in octaves:
        g = rng.random((o, o)).astype(np.float32)
        im = Image.fromarray((g * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
        # döşenebilirlik: kenarları sarmalayan bulanıklık
        t = np.tile(np.asarray(im).astype(np.float32) / 255, (3, 3))
        t = np.asarray(Image.fromarray((t * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(n / o / 2.5))).astype(np.float32) / 255
        acc += t[n:2 * n, n:2 * n] * amp; tot += amp; amp *= 0.55
    acc /= tot
    acc = (acc - acc.min()) / (acc.max() - acc.min())
    return acc
nz = tile_noise(256, [8, 16, 32, 64])
nz2 = tile_noise(256, [4, 12, 40])
rgba = np.stack([nz, nz2, np.roll(nz, 97, 0), np.ones_like(nz)], 2)
Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(FX, 'Nova_Noise.png'))

# Su halkası (perspektifte yassı elips, sahnede ölçeklenir)
S = 256
y, x = np.mgrid[0:S, 0:S].astype(np.float32) + 0.5
d = np.hypot(x - S / 2, y - S / 2) / (S / 2)
ring = np.exp(-((d - 0.86) / 0.05) ** 2) + 0.35 * np.exp(-((d - 0.70) / 0.05) ** 2)
ring *= (d < 1)
save(np.stack([np.ones_like(d), np.ones_like(d), np.ones_like(d), ring / ring.max()], 2), 'Nova_Ripple.png')

# Yumuşak damla / ışık noktası
S = 64
y, x = np.mgrid[0:S, 0:S].astype(np.float32) + 0.5
d = np.hypot(x - S / 2, y - S / 2) / (S / 2)
dot = np.clip(1 - d, 0, 1) ** 1.6
save(np.stack([np.ones_like(d), np.ones_like(d), np.ones_like(d), dot], 2), 'Nova_Dot.png')

# Kitabe ışığı: yumuşak, yatay elips (rengi sahnede verilir)
W_, H_ = 256, 128
y, x = np.mgrid[0:H_, 0:W_].astype(np.float32) + 0.5
d = np.hypot((x - W_ / 2) / (W_ / 2), (y - H_ / 2) / (H_ / 2))
glow = np.clip(1 - d, 0, 1) ** 2.2
save(np.stack([np.ones_like(d), np.ones_like(d), np.ones_like(d), glow], 2), 'Nova_PanelGlow.png')

# Su akışı kesit profili (u: genişlik, v: boy). Yatay: yumuşak kenarlı çekirdek.
W_, H_ = 32, 8
u = (np.arange(W_) + 0.5) / W_
prof = np.exp(-((u - 0.5) / 0.26) ** 4)
a = np.tile(prof[None, :], (H_, 1))
save(np.stack([np.ones_like(a), np.ones_like(a), np.ones_like(a), a], 2), 'Nova_StreamProfile.png')

# NOVA harfleri: 4 kat çözünürlük (görselde ~26 px yükseklik → 104 px doku)
font_path = None
for f in ['PERTIBD.TTF', 'PERTILI.TTF', 'CASTELAR.TTF', 'georgia.ttf']:
    p = os.path.join(os.environ.get('WINDIR', 'C:/Windows'), 'Fonts', f)
    if os.path.exists(p):
        font_path = p; break
SC = 4
font = ImageFont.truetype(font_path, 30 * SC)
info = []
for ch in 'NOVA':
    bbox = font.getbbox(ch)
    w = bbox[2] - bbox[0] + 16 * SC; h = bbox[3] - bbox[1] + 16 * SC
    m = Image.new('L', (w, h), 0)
    ImageDraw.Draw(m).text((8 * SC - bbox[0], 8 * SC - bbox[1]), ch, font=font, fill=255)
    m = np.asarray(m.filter(ImageFilter.GaussianBlur(0.6 * SC))).astype(np.float32) / 255
    def sh(a, dx, dy):
        return np.roll(np.roll(a, dy, 0), dx, 1)
    k = int(1.6 * SC)
    # oyuk: üst-sol iç kenar gölgede, alt-sağ iç kenar ışık alır (ışık sol üstten)
    shadow = np.clip(m - sh(m, k, k), 0, 1)      # harfin üst-sol iç kenarı
    light = np.clip(m - sh(m, -k, -k), 0, 1)     # harfin alt-sağ iç kenarı
    base = np.array([0.93, 0.83, 0.64], np.float32)  # açık sıcak altın / taş
    col = np.ones(m.shape + (3,), np.float32) * base
    col = col * (1 - 0.40 * shadow[..., None]) + np.array([1.0, 0.95, 0.85]) * 0.35 * light[..., None]
    # dış çevrede çok hafif oyma gölgesi (taşa işlenmiş his)
    outer = np.clip(sh(m, k // 2, k // 2) - m, 0, 1) * 0.35
    alpha = np.clip(m + outer, 0, 1)
    col = np.where(outer[..., None] > m[..., None], np.array([0.38, 0.30, 0.34]), col)
    # taş dokusu: harf yüzeyinde hafif pütür
    tex = np.asarray(Image.fromarray((nz * 255).astype(np.uint8)).resize((w, h))).astype(np.float32) / 255
    col = col * (0.93 + 0.10 * tex[..., None])
    save(np.concatenate([col, alpha[..., None]], 2), 'Nova_Letter_%s.png' % ch)
    info.append('%s %d %d %d' % (ch, w, h, bbox[2] - bbox[0]))
open(os.path.join(FX, 'letters.txt'), 'w').write('\n'.join(info) + '\n')
print('yazı tipi:', font_path); print('\n'.join(info))
