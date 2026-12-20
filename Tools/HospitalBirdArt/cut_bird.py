# -*- coding: utf-8 -*-
"""
Referans tasarım sayfasındaki tünemiş kuşu arka plandan ayırır (GrabCut + renk tohumları).
Çıktı: ref/bird_cut.png (RGBA, referansın 1536x1024 koordinatlarında) ve kontrol görüntüsü.
Zarf ve zarfın püskülü kuştan çıkarılır (mektup bu sahnede yok).
"""
import sys
import numpy as np
import cv2

REF = sys.argv[1]
OUT = sys.argv[2]
CHECK = sys.argv[3]

im = cv2.imread(REF)
H, W = im.shape[:2]
hsv = cv2.cvtColor(im, cv2.COLOR_BGR2HSV).astype(np.float32)
hue = hsv[..., 0] * 2.0          # 0..360
sat = hsv[..., 1] / 255.0
val = hsv[..., 2] / 255.0

# kuşun kaba sınırı (bu poligonun dışı kesin arka plan)
outline = np.array([
    (478, 148), (520, 128), (560, 96), (600, 80), (660, 82), (722, 92), (772, 118), (804, 160), (834, 206),
    (812, 216), (768, 208), (748, 214), (744, 252), (758, 296), (756, 420), (752, 530), (712, 530), (712, 430),
    (700, 470), (690, 525), (672, 552), (600, 552), (540, 556), (498, 556), (470, 600), (480, 700), (500, 780),
    (525, 845), (585, 902), (645, 952), (672, 998), (640, 1010), (560, 1004), (470, 985), (400, 1004),
    (300, 1014), (200, 996), (115, 965), (85, 922), (62, 852), (40, 812), (14, 826), (28, 760), (66, 690),
    (126, 606), (168, 556), (212, 516), (240, 484), (212, 458), (252, 430), (232, 400), (196, 352),
    (258, 318), (328, 310), (386, 262), (402, 250), (436, 238), (466, 208), (476, 186)], np.int32)
poly = np.zeros((H, W), np.uint8)
cv2.fillPoly(poly, [outline], 1)
poly_d = cv2.dilate(poly, np.ones((15, 15), np.uint8))

# zarf + zarf püskülü (kesin arka plan)
envelope = np.array([(742, 214), (881, 168), (940, 266), (802, 320)], np.int32)
tassel = np.array([(855, 262), (890, 262), (892, 420), (852, 420)], np.int32)
env = np.zeros((H, W), np.uint8)
cv2.fillPoly(env, [envelope, tassel], 1)
env = cv2.dilate(env, np.ones((5, 5), np.uint8))
# gaga zarfın önünde: gaga alanı zarf maskesinden çıkarılır
beak = np.array([(746, 176), (780, 165), (806, 172), (824, 190), (834, 210), (826, 216), (812, 203), (790, 199), (758, 199)], np.int32)
beak_m = np.zeros((H, W), np.uint8)
cv2.fillPoly(beak_m, [beak], 1)
env[beak_m > 0] = 0

purple = ((hue > 255) & (hue < 345) & (sat > 0.18) & (val > 0.18))
gold = ((hue > 25) & (hue < 52) & (sat > 0.35) & (val > 0.55))
lavender = ((hue > 250) & (hue < 350) & (val > 0.55) & (sat > 0.08))
bg_like = (sat < 0.16) & (val < 0.36)
branch = (hue > 12) & (hue < 40) & (sat > 0.18) & (sat < 0.5) & (val < 0.55)

mask = np.full((H, W), cv2.GC_PR_BGD, np.uint8)
mask[poly_d > 0] = cv2.GC_PR_FGD
mask[(poly_d > 0) & (bg_like | branch)] = cv2.GC_PR_BGD
mask[(poly > 0) & (purple | gold | lavender)] = cv2.GC_FGD
mask[poly_d == 0] = cv2.GC_BGD
mask[env > 0] = cv2.GC_BGD
mask[beak_m > 0] = cv2.GC_FGD
# kuyruk tüylerinin arasından görünen arka plan ve dal: kesin arka plan
tail_zone = np.zeros((H, W), np.uint8); tail_zone[560:, :] = 1; tail_zone[480:560, :240] = 1
gap = (tail_zone > 0) & (bg_like | branch | ((sat < 0.2) & (val < 0.45))) & ~purple & ~gold & ~lavender
mask[gap] = cv2.GC_BGD

bgd = np.zeros((1, 65), np.float64); fgd = np.zeros((1, 65), np.float64)
cv2.grabCut(im, mask, None, bgd, fgd, 6, cv2.GC_INIT_WITH_MASK)
fg = np.where((mask == cv2.GC_FGD) | (mask == cv2.GC_PR_FGD), 1, 0).astype(np.uint8)
# küçük adacıkları at, deliği doldur
n, lab, stats, _ = cv2.connectedComponentsWithStats(fg, 8)
keep = np.zeros_like(fg)
for i in range(1, n):
    if stats[i, cv2.CC_STAT_AREA] > 400:
        keep[lab == i] = 1
fg = keep
fg = cv2.morphologyEx(fg, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
alpha = cv2.GaussianBlur(fg.astype(np.float32), (0, 0), 0.9)
alpha = np.clip((alpha - 0.15) / 0.7, 0, 1)

rgba = np.dstack([im, (alpha * 255).astype(np.uint8)])
cv2.imwrite(OUT, rgba)

chk = np.zeros_like(im); chk[:] = (60, 200, 60)
a = alpha[..., None]
comp = (im * a + chk * (1 - a)).astype(np.uint8)
cv2.imwrite(CHECK, comp[0:1024, 0:960])
print('ok', fg.sum())
