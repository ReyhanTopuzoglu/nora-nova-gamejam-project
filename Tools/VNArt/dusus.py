"""Düşüş sahnesinin parçaları: yerden alınan saat, saatsiz zemin yaması, yukarıda kalan açıklık, kıymıklar, hız çizgisi, parıltı. Kullanım: python dusus.py x <Assets/NoraVN/Art>"""
from hazirla import *
SC = 'C:/Users/busra/AppData/Local/Temp/claude/s/685451826175/scratchpad/'
k = cover(UP + 'Nora-vn-cikti/Gelen-gorseller/cati_kati.png'); a = np.array(k)
X0, Y0, X1, Y1 = 700, 780, 1180, 1060; p = a[Y0:Y1, X0:X1].copy(); h, w = p.shape[:2]
# saat: kapak + gövde + zincir (GrabCut)
m = np.full((h, w), cv2.GC_BGD, np.uint8)
def el(v, cx, cy, rx, ry, ang=0): cv2.ellipse(m, (cx - X0, cy - Y0), (rx, ry), ang, 0, 360, int(v), -1)
el(cv2.GC_PR_FGD, 846, 868, 40, 76, 22); el(cv2.GC_PR_FGD, 905, 938, 84, 52); el(cv2.GC_PR_FGD, 1000, 958, 30, 24)
el(cv2.GC_FGD, 846, 866, 22, 54, 24); el(cv2.GC_FGD, 905, 936, 68, 36)
b, f = np.zeros((1, 65)), np.zeros((1, 65)); cv2.grabCut(p[..., ::-1].copy(), m, None, b, f, 6, cv2.GC_INIT_WITH_MASK)
s = np.where((m == 1) | (m == 3), 255, 0).astype(np.uint8); n, lab, st, _ = cv2.connectedComponentsWithStats(s); s = np.where(np.isin(lab, [i for i in range(1, n) if st[i, 4] > 60]), 255, 0).astype(np.uint8)
al = cv2.GaussianBlur(s, (0, 0), .8); saat = Image.fromarray(np.dstack([p, al])); save(saat.resize((w * 3, h * 3), Image.LANCZOS), 'Cards', 'DUSUS_Saat.png')
# zemin: saatin yerini sağdaki aynı tahtalarla değil, soldaki temiz tahtayla ört
g = cv2.dilate(s, np.ones((21, 21), np.uint8)); cv2.ellipse(g, (880 - X0, 955 - Y0), (140, 62), 0, 0, 360, 255, -1); cv2.ellipse(g, (1050 - X0, 970 - Y0), (95, 38), 4, 0, 360, 255, -1); r = np.random.default_rng(2)
# kapağın arkası: aynı hizadaki halı ve tahta, sağdan kaydırılır; gövdenin altı: hemen öndeki temiz tahta, yukarı doğru uzatılır
yy, xx = np.mgrid[Y0:Y1, X0:X1].astype(np.float32); ust = cv2.remap(a, xx + 150, yy, cv2.INTER_LINEAR); egim = (xx - 960) * .0009
ys = np.clip(1022 + (1022 - yy) * .42, 0, 1079).astype(np.float32); alt = cv2.remap(a, (xx + egim * (ys - yy)).astype(np.float32), ys, cv2.INTER_LINEAR)
kar = np.clip((yy - 878) / 26, 0, 1)[..., None]; q = ust * (1 - kar) + alt * kar; q = np.clip(q, 0, 255).astype(np.uint8); ga = cv2.GaussianBlur(g, (0, 0), 5); save(Image.fromarray(np.dstack([q, ga])), 'Cards', 'DUSUS_Zemin.png')
# yukarıda kalan açıklık
yy, xx = np.mgrid[0:900, 0:1200]; d = np.hypot((xx - 600) / 600, (yy - 450) / 450); bos = k.convert('RGBA'); zy = Image.fromarray(np.dstack([q, ga])); bos.paste(zy, (X0, Y0), zy); ac = bos.convert('RGB').crop((360, 90, 1560, 990)); save(Image.fromarray(np.dstack([np.array(ac), (np.clip((1 - d) / .28, 0, 1) ** 1.3 * 255).astype(np.uint8)])), 'Cards', 'DUSUS_Aciklik.png')
# kıymıklar: zemindeki tahtadan kesilir
for i, (cx, cy, W, H) in enumerate(((1330, 900, 220, 46), (700, 1020, 170, 34), (1500, 960, 130, 52))):
    t = a[cy:cy + H, cx:cx + W]; mm = np.zeros((H, W), np.uint8); u = [(0, int(H * .55))] + [(int(W * x), int(r.uniform(0, H * .25))) for x in (.12, .3, .55, .8)] + [(W - 1, int(H * .3)), (int(W * .9), int(H * .6))] + [(int(W * x), int(r.uniform(H * .7, H - 1))) for x in (.7, .45, .2)]
    cv2.fillPoly(mm, [np.array(u)], 255); save(Image.fromarray(np.dstack([t, cv2.GaussianBlur(mm, (0, 0), .7)])), 'Cards', f'DUSUS_Kiymik{i + 1}.png')
yy, xx = np.mgrid[0:512, 0:16]; c = np.clip(1 - np.abs(xx - 7.5) / 8, 0, 1) ** 1.5 * np.sin(np.pi * (yy + .5) / 512) ** 1.4; save(Image.fromarray(np.dstack([np.full((512, 16, 3), 255, np.uint8), (c * 255).astype(np.uint8)])), 'Cards', 'DUSUS_Cizgi.png')
yy, xx = np.mgrid[0:512, 0:512]; c = np.clip(1 - np.hypot(xx - 255.5, yy - 255.5) / 256, 0, 1) ** 2; save(Image.fromarray(np.dstack([np.full((512, 512, 3), 255, np.uint8), (c * 255).astype(np.uint8)])), 'Cards', 'DUSUS_Parilti.png')
z = Image.new('RGB', (1500, 900), (70, 110, 90)); e = Image.fromarray(a).convert('RGBA'); y = Image.fromarray(np.dstack([q, ga])); e.paste(y, (X0, Y0), y); z.paste(e.crop((700, 720, 1300, 1060)).resize((900, 510)).convert('RGB'), (0, 0)); v = saat.resize((w * 2, h * 2)); z.paste(v, (760, 440), v)
for i in range(3): v = Image.open(f'{OUT if "OUT" in globals() else sys.argv[2]}/Cards/DUSUS_Kiymik{i+1}.png'); z.paste(v, (40 + i * 240, 700), v)
z.save(SC + 'dusus.png'); print(X0, Y0, w, h)
