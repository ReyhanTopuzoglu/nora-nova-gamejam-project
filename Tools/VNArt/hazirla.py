"""Görsel roman için görselleri hazırlar. Çizimlere dokunmaz: karakter sayfalarından keser, düz arka planı saydam yapar.
Kullanım: python hazirla.py <kaynak klasörü> <çıktı: Assets/NoraVN/Art>"""
import sys, os, glob
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont, ImageFilter
SRC, OUT = sys.argv[1], sys.argv[2]
DL = 'C:/Users/busra/Downloads/'
UP = 'C:/Users/busra/UnityProjects/'
def rd(p): return np.array(Image.open(p).convert('RGB'))
def save(a, *p):
    f = os.path.join(OUT, *p); os.makedirs(os.path.dirname(f), exist_ok=True)
    (a if isinstance(a, Image.Image) else Image.fromarray(a)).save(f)

def cut(img, box, tol, up=1, disla=None, pocket=0, keepbox=(), minpart=.02, shrink=0, mincep=25):
    """Kutudaki figürü, kenardan başlayan taşma doldurma ile düz arka plandan ayırır."""
    x0, y0, x1, y1 = box; a = img[y0:y1, x0:x1].copy()
    if disla: cv2.fillPoly(a, [np.array([(x - x0, y - y0) for x, y in disla], np.int32)], tuple(int(v) for v in np.median(a[0], axis=0)))
    if up > 1: a = cv2.resize(a, None, fx=up, fy=up, interpolation=cv2.INTER_LANCZOS4)
    h, w = a.shape[:2]
    bg = np.median(np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]]), axis=0)
    near = (np.abs(a.astype(int) - bg).max(axis=2) <= tol).astype(np.uint8)
    n, lab = cv2.connectedComponents(near, connectivity=4)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    if pocket:      # saç ve kol aralarında kapalı kalmış arka plan cepleri (keepbox: göz, gömlek gibi korunan bölgeler, 0-1 oran)
        cnt = np.bincount(lab.ravel()); dif = np.abs(a.astype(float) - bg).max(axis=2)
        for i in range(1, n):
            if cnt[i] < mincep * up * up or i in edge: continue
            m = lab == i; ys, xs = np.where(m); cy, cx = ys.mean() / h, xs.mean() / w
            if np.median(dif[m]) <= pocket and not any(p[0] <= cx <= p[2] and p[1] <= cy <= p[3] for p in keepbox): edge.add(i)
    edge.discard(0)
    fg = (~np.isin(lab, list(edge))).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(fg, connectivity=8)      # çizim dışı lekeler gitsin
    big = st[1:, 4].max(); keep = [i for i in range(1, n) if st[i, 4] > big * minpart]
    fg = np.isin(lab, keep).astype(np.uint8)
    if shrink: fg = cv2.erode(fg, np.ones((3, 3), np.uint8), iterations=shrink)
    al = cv2.GaussianBlur(fg.astype(np.float32), (0, 0), .7 * max(1, up * .6)); al = np.clip((al - .35) / .6, 0, 1)
    # kenardaki arka plan rengini geri çıkar (beyaz hale kalmasın)
    ic = cv2.erode(fg, np.ones((3, 3), np.uint8), iterations=1 + (up > 1))        # kenar pikselleri rengini en yakın iç pikselden alır
    _, yak = cv2.distanceTransformWithLabels(1 - ic, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    iy, ix = np.where(ic == 1); tab = np.zeros((yak.max() + 1, 3), np.uint8); tab[yak[iy, ix]] = a[iy, ix]
    rgb = np.where(ic[..., None] == 1, a, tab[yak])
    ys, xs = np.where(al > .02); out = np.dstack([rgb, (al * 255).astype(np.uint8)])
    return out[ys.min():ys.max() + 1, xs.min():xs.max() + 1]

def cover(p, w=1920, h=1080, cy=.5):
    im = Image.open(p).convert('RGB'); s = max(w / im.width, h / im.height)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    x = (im.width - w) // 2; y = int((im.height - h) * cy); return im.crop((x, y, x + w, y + h))
def src(part): return sorted(glob.glob(SRC + '/*' + part + '*'))[0]
