"""Yol ayrımındaki taş tabelanın yıldızlarını kaldırıp oklara 08.59 ve 23.12 yazar. Yazısız kaynaktan başlar. Kullanım (Nora-vn-preview içinden): python Tools/VNArt/tabela.py"""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
K = 3; im = Image.open('../Nora-vn-cikti/Gelen-gorseller/yol_ayrimi_yazisiz.png').convert('RGB'); kut = (720, 320, 1300, 600)
p = im.crop(kut).resize((1740, 840), Image.LANCZOS); rng = np.random.default_rng(859)
def temizle(x0, y0, x1, y1, e0, e1):
    """x0..x1 arasını üst ve alttaki temiz satırlardan doldurur; e0, e1: panelin eğimi (sol ve sağ uçta y kayması)"""
    global p
    a = np.asarray(p, float).copy(); d = a.copy()
    renk = lambda x, y: np.median(a[int(y) - 3:int(y) + 4, max(int(x) - 14, x0 - 10):int(x) + 15].reshape(-1, 3), 0)
    for x in range(x0, x1):
        k = e0 + (e1 - e0) * (x - x0) / (x1 - x0); ya, yb = y0 + k, y1 + k; r0, r1 = renk(x, ya), renk(x, yb)
        for y in range(int(ya), int(yb)): t = (y - ya) / (yb - ya); d[y, x] = r0 * (1 - t) + r1 * t
    b = np.asarray(Image.fromarray(d.astype(np.uint8)).filter(ImageFilter.GaussianBlur(9)), float) + rng.normal(0, 1.2, a.shape)
    m = Image.new('L', p.size); ImageDraw.Draw(m).polygon([(x0, y0 + e0 + 6), (x1, y0 + e1 + 6), (x1, y1 + e1 - 6), (x0, y1 + e0 - 6)], 255); m = np.asarray(m.filter(ImageFilter.GaussianBlur(5)), float)[..., None] / 255
    p = Image.fromarray(np.clip(a * (1 - m) + b * m, 0, 255).astype(np.uint8))
def yaz(t, cx, cy, aci, boy=112):
    global p
    f = ImageFont.truetype('C:/Windows/Fonts/georgiab.ttf', boy); m = Image.new('L', p.size); ImageDraw.Draw(m).text((cx, cy), t, 255, f, anchor='mm'); m = m.rotate(aci, Image.BICUBIC, center=(cx, cy))
    from PIL import ImageChops as C
    kenar = m.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(1)); golge = C.offset(m.filter(ImageFilter.MaxFilter(5)), 4, 5).filter(ImageFilter.GaussianBlur(2))
    for mas, renk, g in ((golge, (70, 48, 84), .8), (kenar, (92, 62, 92), .9), (m, (236, 208, 178), 1), (C.subtract(m, C.offset(m, -3, -4)), (190, 146, 150), .9)): p = Image.composite(Image.new('RGB', p.size, renk), p, mas.point(lambda v, g=g: int(v * g)))
temizle(190, 178, 642, 345, -4, 10); temizle(1030, 325, 1530, 484, 0, 0)
yaz('08.59', 418, 268, -2); yaz('23.12', 1262, 405, -.5)
im.paste(p.resize((580, 280), Image.LANCZOS), kut[:2]); orj = Image.open('../Nora-vn-cikti/Gelen-gorseller/yol_ayrimi_yazisiz.png').convert('RGB'); m = Image.new('L', im.size); d = ImageDraw.Draw(m)
for x0, y0, x1, y1 in ((185, 170, 648, 360), (1025, 318, 1535, 492)): d.rectangle([720 + x0 / K, 320 + y0 / K, 720 + x1 / K, 320 + y1 / K], 255)
Image.composite(im, orj, m.filter(ImageFilter.GaussianBlur(1))).save('Assets/NoraVN/Art/Backgrounds/BG_YolAyrimi.png')
