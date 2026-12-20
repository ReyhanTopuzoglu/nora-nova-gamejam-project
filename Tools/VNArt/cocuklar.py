"""Nora ve Nova'nın güncel (2026-12-19) sayfalarını keser. Kullanım: python cocuklar.py x <çıktı: Assets/NoraVN/Art>"""
from hazirla import *
G = UP + 'Nora-vn-cikti/Gelen-gorseller/'
def oku(p, y0):
    """Yerdeki mor gölgeyi arka plan rengine çevirir (ayakkabılar krem ve kırmızı/koyu, gölge açık mor)."""
    a = rd(p); bg = np.median(a[:15].reshape(-1, 3), axis=0); z = a[y0:].astype(int); r, g, b = z[..., 0], z[..., 1], z[..., 2]
    z = cv2.GaussianBlur(a[y0:], (3, 3), 0).astype(int); r, g, b = z[..., 0], z[..., 1], z[..., 2]; saf = z.min(axis=2) > 214
    m = (saf | (z.min(axis=2) > 196) & (b - g > 4) | ((b - g > 24) & (z.min(axis=2) > 105))).astype(np.uint8); n, lab = cv2.connectedComponents(m, connectivity=4)
    tut = np.unique(lab[saf & (np.cumsum(np.ones_like(lab), axis=1) < 60)]); keep = np.isin(lab, [i for i in tut if i]); acik = z.min(axis=2) > 135
    keep = cv2.morphologyEx(keep.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)); keep = (keep > 0) | ((cv2.dilate(keep, np.ones((3, 3), np.uint8)) > 0) & acik & (b - g > 17))
    a[y0:][keep] = bg; return a
def bukle(a, kutular):
    """Saç buklelerinin arasında kapalı kalan küçük arka plan noktaları: baş bölgesinde, yüz dışında, arka plana yakın renkler."""
    bg = np.median(a[:15].reshape(-1, 3), axis=0); d = np.abs(a.astype(float) - bg).max(axis=2)
    for (x0, y0, x1, y1), (fx0, fy0, fx1, fy1) in kutular: m = np.zeros(d.shape, bool); m[y0:y1, x0:x1] = d[y0:y1, x0:x1] < 60; m[fy0:fy1, fx0:fx1] = False; a[m] = bg
    return a
R = {}
N = oku(G + 'nora_guncel_sayfa.jpg', 985); goz = [(.2, .1, .8, .25)]
N[1000:1045, 530:555] = np.median(N[:15].reshape(-1, 3), axis=0)      # iki ayak arasındaki son gölge lekesi
N = bukle(N, [((90, 30, 350, 272), (140, 120, 215, 250)), ((360, 30, 660, 272), (445, 130, 605, 250)), ((730, 30, 1020, 262), (808, 130, 965, 250)), ((1090, 35, 1332, 270), (1135, 130, 1210, 255)), ((508, 560, 530, 612), (0, 0, 0, 0))])
R['Nora_Yan'] = cut(N, (84, 20, 356, 1070), 11, up=2, pocket=5, minpart=.1, shrink=1, mincep=2)
R['Nora_On'] = cut(N, (357, 20, 672, 1070), 11, up=2, pocket=5, keepbox=goz, minpart=.1, shrink=1, mincep=2)
R['Nora_Pelerin_On'] = cut(N, (684, 20, 1100, 1070), 11, up=2, pocket=5, keepbox=goz, minpart=.1, shrink=1, mincep=2)
R['Nora_Pelerin_Yan'] = cut(N, (1086, 20, 1400, 1070), 11, up=2, pocket=5, minpart=.1, shrink=1, mincep=2)
V = oku(G + 'nova_guncel_sayfa.jpg', 1100)
V = bukle(V, [((385, 305, 585, 490), (425, 405, 553, 480)), ((663, 305, 868, 490), (700, 410, 790, 488))])
R['Nova_On'] = cut(V, (350, 290, 655, 1170), 11, up=2, pocket=5, keepbox=goz, minpart=.1, shrink=1, mincep=2)
R['Nova_Yan'] = cut(V, (658, 290, 890, 1170), 11, up=2, pocket=5, minpart=.1, shrink=1, mincep=2)
def kirinti(o):
    """Kesilen görselin altında kalan mor gölge kırıntılarını siler; yalnızca saydam alana değenler."""
    h = o.shape[0]; y = h - 100; z = o[y:].astype(int); r, g, b, al = [z[..., i] for i in range(4)]
    for _ in range(70):
        dis = cv2.dilate((al < 30).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0; dis[-1] = True; sil = dis & (al >= 30) & ((b > r - 30) & (b - g > 14) | (b > r - 46) & (b - g > 23)) & (np.minimum(np.minimum(r, g), b) > 112)
        if not sil.any(): break
        al[sil] = 0
    fg = (al > 30).astype(np.uint8); fg = cv2.morphologyEx(fg, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8)); al = np.minimum(al, (cv2.GaussianBlur(fg.astype(np.float32), (0, 0), 1) * 255).astype(int)); o = o.copy(); o[y:, :, 3] = al
    n, lab, st, _ = cv2.connectedComponentsWithStats((o[..., 3] > 30).astype(np.uint8), connectivity=8); big = st[1:, 4].max(); o[~np.isin(lab, [i for i in range(1, n) if st[i, 4] > big * .02])] = 0
    ys, xs = np.where(o[..., 3] > 5); return o[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
R = {n: kirinti(a) for n, a in R.items()}
def beyaz(o, yuz, alt):
    """Baş çevresinde kalan beyaz kenar ve noktaları saydamlaştırır. yuz: dokunulmayacak yüz kutusu (0-1 oran)."""
    h, w = o.shape[:2]; m = (o[..., :3].min(axis=2) > 198); m[int(h * alt):] = False; m[int(h * yuz[1]):int(h * yuz[3]), int(w * yuz[0]):int(w * yuz[2])] = False
    g = (cv2.dilate(m.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0) & (o[..., :3].min(axis=2) > 150); g[int(h * yuz[1]):int(h * yuz[3]), int(w * yuz[0]):int(w * yuz[2])] = False; g[int(h * alt):] = False
    o = o.copy(); k = cv2.GaussianBlur((1 - (m | g)).astype(np.float32), (0, 0), .8); o[..., 3] = np.where(m | g, 0, o[..., 3] * np.clip(k * 1.3, 0, 1)).astype(np.uint8); return o
YUZ = {'Nora_On': (.2, .1, .84, .21), 'Nora_Pelerin_On': (.24, .1, .7, .21), 'Nora_Yan': (.1, .08, .62, .215), 'Nora_Pelerin_Yan': (.1, .08, .55, .215), 'Nova_On': (.19, .115, .69, .25), 'Nova_Yan': (.18, .13, .72, .27)}
R = {n: beyaz(a, YUZ[n], .2445 if n.endswith('On') and 'Nora' in n else .232) for n, a in R.items()}
for n, a in R.items(): save(a, 'Characters', f'CH_{n}.png'); print(n, a.shape)

# portreler: tam boy görselin başı ve omuzları
for ad, kaynak, kb in (('Nora_Normal', 'Nora_On', (0, 0, 1, .31)), ('Nova_Normal', 'Nova_On', (.02, 0, .98, .33)), ('Nova_Yan', 'Nova_Yan', (0, 0, 1, .33))):
    a = Image.fromarray(R[kaynak]); a = a.crop((int(a.width * kb[0]), 0, int(a.width * kb[2]), int(a.height * kb[3]))); save(a, 'Portraits', f'PR_{ad}.png'); print(ad, a.size)
S = Image.new('RGB', (2000, 1560), (60, 130, 80)); x = 5
for n, a in R.items(): a = Image.fromarray(a); w = int(a.width * 840 / a.height); a = a.resize((w, 840), Image.LANCZOS); S.paste(a, (x, 5), a); x += w + 8
x = 5
for f in ('Nora_Normal', 'Nora_Endiseli', 'Nova_Normal', 'Nova_Yan', 'Nova_Mutlu'): a = Image.open(os.path.join(OUT, 'Portraits', f'PR_{f}.png')); a.thumbnail((390, 680)); S.paste(a, (x, 860), a); x += 395
T = Image.new('RGB', (2400, 420), (60, 130, 80)); x = 5
for n, a in R.items(): a = Image.fromarray(a[-330:]); T.paste(a, (x, 40), a); x += a.width - 60 if a.width > 700 else a.width + 8
T.save('C:/Users/busra/AppData/Local/Temp/claude/s/685451826175/scratchpad/k2.png'); S.save('C:/Users/busra/AppData/Local/Temp/claude/s/685451826175/scratchpad/k1.png')
