"""Kuş referansından (Nora-bird-preview) iki parça keser: uçan kuş ve ağzında mektup tutan kuş. Çizim değişmez, yalnızca zemin atılır."""
import cv2, numpy as np, sys
R = cv2.imread('../Nora-bird-preview/Tools/HospitalBirdArt/ref/Kus_Referans.png'); C = 'Assets/NoraVN/Art/Cards/'
def kes(kutu, kus, cekirdek, zemin, ad, buyut):
    x0, y0, x1, y1 = kutu; p = R[y0:y1, x0:x1]; k = 2; p = cv2.resize(p, None, fx=k, fy=k, interpolation=cv2.INTER_LANCZOS4)
    cv = lambda q: (np.array(q, float) - (x0, y0)) * k
    m = np.full(p.shape[:2], cv2.GC_BGD, np.uint8); cv2.fillPoly(m, [cv(kus).astype(np.int32)], cv2.GC_PR_BGD)
    # zemin her yerde düşük doygunluklu koyu gri-kahve: ondan belirgin ayrılan pikseller büyük olasılıkla kuş
    bg = cv2.GaussianBlur(cv2.medianBlur(p, 5), (0, 0), 1).astype(np.float32); lab = cv2.cvtColor(bg.clip(0, 255).astype(np.uint8), cv2.COLOR_BGR2LAB).astype(np.float32)
    kenar = (m == cv2.GC_BGD); H, W = m.shape; yy, xx = np.mgrid[0:H, 0:W] / float(max(H, W)); A = np.stack([np.ones(H * W), xx.ravel(), yy.ravel()], 1); iyi = kenar & (lab[..., 0] < 110) & (np.abs(lab[..., 1] - 132) < 6)
    d = np.zeros((H, W), np.float32)
    for c in range(3): q = np.linalg.lstsq(A[iyi.ravel()], lab[..., c].ravel()[iyi.ravel()], rcond=None)[0]; d += (lab[..., c] - (A @ q).reshape(H, W)) ** 2 * (1 if c else .5)
    d = np.sqrt(d); ic = m == cv2.GC_PR_BGD; m[ic & (d > 11)] = cv2.GC_PR_FGD
    for q in cekirdek: cv2.fillPoly(m, [cv(q).astype(np.int32)], cv2.GC_FGD)
    for q in zemin: cv2.fillPoly(m, [cv(q).astype(np.int32)], cv2.GC_BGD)
    b, f = np.zeros((1, 65)), np.zeros((1, 65)); cv2.grabCut(p, m, None, b, f, 5, cv2.GC_INIT_WITH_MASK); a = np.isin(m, (1, 3)).astype(np.uint8)
    n, l, s, _ = cv2.connectedComponentsWithStats(a); a = (l == 1 + s[1:, 4].argmax()).astype(np.uint8)
    n, l, s, _ = cv2.connectedComponentsWithStats(1 - a, connectivity=4); a[np.isin(l, [i for i in range(1, n) if s[i, 4] < 500])] = 1
    al = cv2.GaussianBlur(cv2.erode(a, np.ones((3, 3), np.uint8)).astype(np.float32), (0, 0), 1.3)
    # kenar rengi içeriden: koyu zemin halesi kalmasın
    ic = (cv2.erode(a, np.ones((5, 5), np.uint8)) > 0).astype(np.float32); pay = cv2.GaussianBlur(p.astype(np.float32) * ic[..., None], (0, 0), 3); bol = cv2.GaussianBlur(ic, (0, 0), 3)[..., None]; dol = np.where(bol > .02, pay / np.maximum(bol, .02), p); w = np.clip(al, 0, 1)[..., None] ** 2; renk = p * w + dol * (1 - w)
    o = np.dstack([renk, al * 255]).clip(0, 255).astype(np.uint8); o = cv2.resize(o, None, fx=buyut, fy=buyut, interpolation=cv2.INTER_AREA if buyut < 1 else cv2.INTER_CUBIC); cv2.imwrite(C + ad, o); print(ad, o.shape)
kes((60, 50, 960, 560), [(60, 560), (150, 560), (205, 470), (235, 400), (190, 370), (195, 300), (375, 300), (385, 245), (450, 245), (470, 255), (560, 205), (475, 185), (475, 140), (545, 135), (535, 85), (585, 60), (790, 80), (830, 165), (885, 160), (950, 265), (890, 310), (890, 420), (860, 420), (855, 320), (800, 325), (765, 310), (750, 400), (750, 530), (712, 530), (715, 420), (640, 560)],
    [[(640, 130), (760, 130), (770, 200), (720, 290), (640, 400), (560, 490), (420, 470), (520, 300), (600, 210)], [(750, 220), (880, 176), (932, 264), (805, 312)]], [], 'KUS_Mektuplu.png', 1)
kes((975, 0, 1520, 366), [(985, 0), (1090, 0), (1300, 150), (1360, 140), (1385, 180), (1515, 145), (1515, 180), (1440, 285), (1290, 270), (1290, 305), (1200, 360), (1015, 350), (1015, 320), (1180, 250), (995, 110)],
    [[(1060, 60), (1150, 90), (1270, 180), (1340, 170), (1340, 200), (1230, 250), (1150, 190)]], [[(1300, 0), (1520, 0), (1520, 140), (1400, 100)], [(1034, 0), (1068, 0), (1079, 52), (1066, 52), (1042, 16)]], 'KUS_Ucan.png', 1)
t = np.zeros((1260, 1900, 3), np.uint8); t[:, :950] = (190, 160, 200); t[:, 950:] = (90, 190, 120)
def koy(ad, x, y, s):
    i = cv2.imread(C + ad, -1); i = cv2.resize(i, None, fx=s, fy=s, interpolation=cv2.INTER_AREA); h, w = i.shape[:2]; a = i[..., 3:] / 255.; t[y:y + h, x:x + w] = t[y:y + h, x:x + w] * (1 - a) + i[..., :3] * a
koy('KUS_Mektuplu.png', 0, 80, .52); koy('KUS_Mektuplu.png', 950, 80, .52); koy('KUS_Ucan.png', 20, 640, .8); koy('KUS_Ucan.png', 980, 640, .8); cv2.imwrite(sys.argv[1], t)
