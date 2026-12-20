# -*- coding: utf-8 -*-
"""
Kuş parçaları: referans tasarım sayfasından (1536x1024) kesilir; tasarım dili aynen korunur.
  HB_Bird_Body     gövde + kapalı kanat + kuyruk (baş ve püskül hariç)
  HB_Bird_Head     baş + tepe tüyleri + gaga (boyun dikişi yumuşak)
  HB_Bird_NeckFill boyun dikişinin arkasında duran tüy dolgusu (baş dönerken boşluk görünmesin)
  HB_Bird_Tassel   kolyenin altın püskülü (ikincil sallanma)
  HB_Bird_WingS{i} açık kanat; omuzdan açısal dilimler, her dilim ayrı tüy grubu (kanat tek yüzey görünmesin)
  HB_Bird_Leg      boyalı bacak + parmaklar (düz yüzeye basan, dal kavramayan duruş)
  HB_Bird_Shadow   pervaza düşen yumuşak gölge
Her parçanın pivotu ve referans konumu HB_BirdParts.json'a yazılır.
"""
import sys, os, json
import numpy as np
import cv2

REF, CUT, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(OUT, exist_ok=True)
ref = cv2.imread(REF)
cut = cv2.imread(CUT, cv2.IMREAD_UNCHANGED)
H, W = ref.shape[:2]
parts = {}


def save_part(name, rgba, pivot_ref, scale=1.0, note='', pad=0):
    """rgba: tam boy (H,W,4) ya da kendi tuvali. Boş kenarları kırpar, pivotu normalize eder."""
    a = rgba[..., 3]
    ys, xs = np.nonzero(a > 2)
    x0, x1 = max(0, xs.min() - 2), min(rgba.shape[1], xs.max() + 3)
    y0, y1 = max(0, ys.min() - 2), min(rgba.shape[0], ys.max() + 3)
    c = rgba[y0:y1, x0:x1]
    if pad:
        c = cv2.copyMakeBorder(c, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=0)
        x0 -= pad; y0 -= pad; x1 += pad; y1 += pad
    # kenar renk taşması olmasın: saydam piksellerin rengini en yakın opak renkle doldur
    c = bleed(c)
    cv2.imwrite(os.path.join(OUT, name + '.png'), c)
    px = (pivot_ref[0] - x0) / (x1 - x0)
    py = 1.0 - (pivot_ref[1] - y0) / (y1 - y0)
    parts[name] = {'rect': [int(x0), int(y0), int(x1), int(y1)], 'pivot_ref': [float(pivot_ref[0]), float(pivot_ref[1])],
                   'pivot01': [float(px), float(py)], 'scale': scale, 'note': note}


def bleed(c):
    a = c[..., 3]
    if (a > 0).all():
        return c
    rgb = c[..., :3].copy()
    known = (a > 30).astype(np.uint8)
    inv = (1 - known).astype(np.uint8)
    filled = cv2.inpaint(rgb, inv, 3, cv2.INPAINT_TELEA) if known.any() else rgb
    out = c.copy()
    out[..., :3] = np.where(known[..., None] > 0, rgb, filled)
    return out


def soft_poly(pts, feather, shape=(H, W)):
    m = np.zeros(shape, np.float32)
    cv2.fillPoly(m, [np.array(pts, np.int32)], 1.0, cv2.LINE_AA)
    if feather > 0:
        m = cv2.GaussianBlur(m, (0, 0), feather)
    return m


alpha = cut[..., 3].astype(np.float32) / 255.0
rgb = cut[..., :3]

# ---------------------------------------------------------------------------
# BAŞ: boynun ensesinden (kolyenin hemen üstü) gırtlağa uzanan dikiş hattının üstü
# ---------------------------------------------------------------------------
head_poly = [(440, 60), (860, 60), (860, 236), (790, 236), (758, 262), (720, 258), (680, 246), (640, 236),
             (610, 228), (585, 222), (560, 218), (470, 218)]
head_m = soft_poly(head_poly, 3.0)
neck_pivot = (690, 236)
ha = alpha * head_m
save_part('HB_Bird_Head', np.dstack([rgb, (ha * 255).astype(np.uint8)]), neck_pivot, note='boyun eklemi')

# boyun dolgusu: dikiş bölgesinin bulanık, biraz koyulaştırılmış tüy dokusu (başın arkasında, gövdenin önünde)
fill_poly = [(585, 200), (700, 196), (752, 214), (760, 262), (720, 280), (640, 270), (590, 250)]
fm = soft_poly(fill_poly, 6.0) * (alpha > 0.5)
neck_rgb = cv2.GaussianBlur(rgb, (0, 0), 1.0)
save_part('HB_Bird_NeckFill', np.dstack([neck_rgb, (np.clip(fm * 1.2, 0, 1) * 255).astype(np.uint8)]), neck_pivot)

# ---------------------------------------------------------------------------
# PÜSKÜL: elmas kolyenin altında sallanan kısım (zarfın püskülü değil, kuşun kendi kolyesi)
# ---------------------------------------------------------------------------
tx0, ty0, tx1, ty1 = 708, 392, 758, 532
reg = ref[ty0:ty1, tx0:tx1]
hsv = cv2.cvtColor(reg, cv2.COLOR_BGR2HSV).astype(np.float32)
sat, val = hsv[..., 1] / 255, hsv[..., 2] / 255
bgref = np.median(ref[400:530, 680:700].reshape(-1, 3), axis=0)
diff = np.linalg.norm(reg.astype(np.float32) - bgref, axis=2) / 255.0
tm = np.clip((diff - 0.10) / 0.12, 0, 1)
tm = cv2.GaussianBlur(tm, (0, 0), 0.6)
# üstteki elmasla birleşme: püskül maskesine kuş kesiminin bu bölgedeki alfasını da ekle
tm = np.maximum(tm, alpha[ty0:ty1, tx0:tx1])
tmask = np.zeros((H, W), np.float32); tmask[ty0:ty1, tx0:tx1] = tm
# yalnızca püskül dikey şeridi (göğüs tüyleri hariç)
strip = soft_poly([(716, 400), (752, 400), (752, 532), (716, 532)], 1.0)
tmask *= strip
tassel_pivot = (733, 404)
save_part('HB_Bird_Tassel', np.dstack([ref, (np.clip(tmask, 0, 1) * 255).astype(np.uint8)]), tassel_pivot, note='kolye askısı')

# ---------------------------------------------------------------------------
# GÖVDE: baş çıkarılır ama dikiş altına 6 px pay bırakılır; püskülün alt bölümü çıkarılır
# ---------------------------------------------------------------------------
body_cut = 1 - soft_poly([(p[0], p[1] - 8) for p in head_poly], 2.0)
body_a = alpha * np.clip(body_cut, 0, 1)
body_a *= 1 - (tmask * (np.arange(H)[:, None] > 404))
# kalça: bacakların takılacağı yer; gövdenin pivotu ayak hizası (kuş pervaza bu noktadan basar)
hip_far, hip_near = (522, 548), (566, 548)
feet_pivot = (548, 640)
save_part('HB_Bird_Body', np.dstack([rgb, (np.clip(body_a, 0, 1) * 255).astype(np.uint8)]), feet_pivot, note='ayak hizası', pad=220)
parts['_anchors'] = {'hip_far': hip_far, 'hip_near': hip_near, 'neck': neck_pivot, 'tassel': tassel_pivot,
                     'feet': feet_pivot, 'tail_root': (470, 585), 'shoulder': (600, 318), 'beak_tip': (830, 210)}

# ---------------------------------------------------------------------------
# AÇIK KANAT: uçuş çizimindeki sol kanat; omuzdan açısal dilimlere bölünür
# ---------------------------------------------------------------------------
wing_poly = [(1006, 0), (1036, 0), (1080, 6), (1112, 40), (1153, 76), (1213, 108), (1248, 138), (1282, 164),
             (1302, 176), (1302, 232), (1250, 240), (1213, 242), (1180, 236), (1140, 232), (1113, 219),
             (1093, 205), (1063, 179), (1030, 149), (1006, 104), (994, 44)]
wpoly = np.zeros((H, W), np.uint8)
cv2.fillPoly(wpoly, [np.array(wing_poly, np.int32)], 1)
hsvf = cv2.cvtColor(ref, cv2.COLOR_BGR2HSV).astype(np.float32)
hue, sat, val = hsvf[..., 0] * 2, hsvf[..., 1] / 255, hsvf[..., 2] / 255
purple = (hue > 250) & (hue < 350) & (sat > 0.12) & (val > 0.2)
lav = (hue > 240) & (hue < 360) & (val > 0.5) & (sat > 0.06)
gold = (hue > 25) & (hue < 52) & (sat > 0.3) & (val > 0.5)
frame_line = np.zeros((H, W), bool); frame_line[12:19, :] = True
bg_like = (sat < 0.18) & (val < 0.33)
mask = np.full((H, W), cv2.GC_BGD, np.uint8)
wpd = cv2.dilate(wpoly, np.ones((9, 9), np.uint8))
mask[wpd > 0] = cv2.GC_PR_BGD
mask[(wpd > 0) & ~bg_like] = cv2.GC_PR_FGD
mask[(wpoly > 0) & (purple | lav | (gold & ~frame_line))] = cv2.GC_FGD
mask[(wpoly > 0) & frame_line & ~purple & ~lav] = cv2.GC_PR_BGD
bgd = np.zeros((1, 65), np.float64); fgd = np.zeros((1, 65), np.float64)
cv2.grabCut(ref, mask, None, bgd, fgd, 5, cv2.GC_INIT_WITH_MASK)
wfg = np.where((mask == cv2.GC_FGD) | (mask == cv2.GC_PR_FGD), 1, 0).astype(np.uint8) * wpoly
wfg = cv2.morphologyEx(wfg, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
wa = cv2.GaussianBlur(wfg.astype(np.float32), (0, 0), 0.8)
wa = np.clip((wa - 0.15) / 0.7, 0, 1)
# referansın üst kenarı kanat uçlarını kesiyor: uçları kenara yaklaşırken incelterek bitir,
# üst şeritteki koyu arka plan ve çerçeve çizgisi kalıntılarını temizle
top_rows = np.arange(H, dtype=np.float32)[:, None]
wa *= np.clip((top_rows - 3.0) / 26.0, 0, 1) ** 0.8
dark_bg = (sat < 0.22) & (val < 0.42) & ~purple & ~lav
wa[(top_rows[:, 0] < 60)[:, None] & dark_bg] = 0
wa = cv2.GaussianBlur(wa, (0, 0), 0.6)
# gövdeye yakın bitişte yumuşak geçiş
wa *= soft_poly([(980, -10), (1296, -10), (1296, 260), (980, 260)], 4.0)

shoulder = np.array([1286.0, 196.0])
YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)
ang = np.degrees(np.arctan2(-(YY - shoulder[1]), XX - shoulder[0]))  # yukarı pozitif; kanat ~ 135..215
ang = np.where(ang < 0, ang + 360, ang)
# dilim sınırları: tüy kenarlarına yakın açılar (omuzdan bakınca). İçten (gövde) uca doğru.
edges = [188, 172, 163, 156, 150, 144, 138, 130, 110]  # derece; büyük açı = aşağı/geri (ikincil), küçük = uç (birincil)
n = len(edges) - 1
wing_rgb = ref.copy()
for i in range(n):
    hi, lo = edges[i], edges[i + 1]
    # Kiremit gibi üst üste binen dilimler: her dilim, bir sonraki (dışa doğru, üstte çizilen) dilimin
    # altına 7 derece uzanır; görünen tek kenarı iç taraftaki (hi) kenardır ve yumuşaktır. Böylece dilimler
    # açılıp kapanırken arada boşluk ya da yarı saydam ışın izleri oluşmaz.
    soft_hi = 1.2
    m_hi = np.clip(((hi + soft_hi) - ang) / (2 * soft_hi), 0, 1)
    m_lo = np.clip((ang - (lo - 9.0)) / 3.0, 0, 1)
    m = m_hi * m_lo
    if i == 0:
        m = m_lo                     # en içteki dilim aşağıdaki her şeyi (örtü tüyleri) alır
    if i == n - 1:
        m = m_hi                     # en dıştaki dilim uçtaki her şeyi alır
    pa = wa * m
    mid = np.radians((hi + lo) * 0.5)
    save_part('HB_Bird_WingS%d' % i, np.dstack([wing_rgb, (pa * 255).astype(np.uint8)]), tuple(shoulder),
              note='kanat dilimi %d: %.0f-%.0f derece' % (i, lo, hi))
    parts['HB_Bird_WingS%d' % i]['angle_mid'] = float((hi + lo) * 0.5)
parts['_wing'] = {'shoulder_ref': shoulder.tolist(), 'slices': n,
                  'rest_dir_deg': 146.0, 'note': 'kanat dilimleri omuz etrafında döner; dilim 0 iç/örtü, son dilim kanat ucu'}

# ---------------------------------------------------------------------------
# BACAK: referanstaki koyu, pullu bacak ve kıvrık pençe dili; düz zemine basan duruş
# (dal kavrayan çizimdeki parmaklar mermer yüzeyde yanlış görünürdü). 4x çizilip küçültülür.
# ---------------------------------------------------------------------------
S = 4
lw, lh = 90 * S, 110 * S
leg = np.zeros((lh, lw, 4), np.float32)
dark, mid_c, hi_c, claw = np.array([40, 33, 38]) / 255, np.array([78, 64, 70]) / 255, np.array([140, 118, 116]) / 255, np.array([28, 24, 28]) / 255


def stroke(img_a, img_rgb, pts, w0, w1, col_a, col_b):
    pts = np.array(pts, np.float32)
    for k in range(len(pts) - 1):
        for s in np.linspace(0, 1, 12):
            p = pts[k] * (1 - s) + pts[k + 1] * s
            t = (k + s) / (len(pts) - 1)
            r = int(max(1, (w0 * (1 - t) + w1 * t) * S * 0.5))
            col = col_a * (1 - t) + col_b * t
            cv2.circle(img_rgb, (int(p[0]), int(p[1])), r, tuple(float(v) for v in col), -1, cv2.LINE_AA)
            cv2.circle(img_a, (int(p[0]), int(p[1])), r, 1.0, -1, cv2.LINE_AA)


lrgb = np.zeros((lh, lw, 3), np.float32); la = np.zeros((lh, lw), np.float32)
hip = np.array([44, 8]) * S
ankle = np.array([46, 82]) * S
# tarsus (incik): hafif öne eğimli
stroke(la, lrgb, [hip, (hip + ankle) / 2 + np.array([3, 0]) * S, ankle], 9, 6.5, mid_c, dark)
# parmaklar: üçü öne, biri geriye; yere yatık
toes = [[ankle, ankle + np.array([14, 14]) * S, ankle + np.array([30, 20]) * S, ankle + np.array([38, 21]) * S],
        [ankle, ankle + np.array([10, 16]) * S, ankle + np.array([20, 22]) * S, ankle + np.array([27, 23]) * S],
        [ankle, ankle + np.array([2, 16]) * S, ankle + np.array([6, 22]) * S],
        [ankle, ankle + np.array([-12, 14]) * S, ankle + np.array([-22, 20]) * S]]
for tt in toes:
    stroke(la, lrgb, tt, 5.5, 3.4, mid_c * 0.9, dark)
    tip = np.array(tt[-1], np.float32); prev = np.array(tt[-2], np.float32)
    d = (tip - prev) / (np.linalg.norm(tip - prev) + 1e-5)
    c1 = tip + d * 7 * S + np.array([0, 2.5]) * S
    stroke(la, lrgb, [tip, tip + d * 4 * S + np.array([0, 0.5]) * S, c1], 2.6, 0.7, claw, claw)
# pullar: incikte yatay ince açık çizgiler, sol kenarda ışık
for yy in range(int(hip[1] + 6 * S), int(ankle[1] - 2 * S), int(4.5 * S)):
    xx = hip[0] + (yy - hip[1]) / (ankle[1] - hip[1]) * (ankle[0] - hip[0])
    cv2.line(lrgb, (int(xx - 3.5 * S), yy), (int(xx + 3.5 * S), yy + S), tuple(float(v) for v in hi_c * 0.8), max(1, S // 2), cv2.LINE_AA)
edge = cv2.GaussianBlur(la, (0, 0), 1.5 * S)
lit = np.clip(cv2.Sobel(edge, cv2.CV_32F, 1, 0) * -8 + cv2.Sobel(edge, cv2.CV_32F, 0, 1) * -4, 0, 1)
lrgb = lrgb + lit[..., None] * (hi_c - lrgb) * 0.6
# üstte tüylü uyluk geçişi (gövdeye karışsın)
thigh = np.zeros((lh, lw), np.float32)
cv2.ellipse(thigh, (int(hip[0]), int(hip[1] + 2 * S)), (int(11 * S), int(10 * S)), 0, 0, 360, 1.0, -1, cv2.LINE_AA)
thigh = cv2.GaussianBlur(thigh, (0, 0), 2 * S)
lrgb = lrgb * (1 - thigh[..., None]) + np.array([62, 40, 70])[None, None] / 255 * thigh[..., None]
la = np.maximum(la, np.clip(thigh * 1.4, 0, 1) * (np.arange(lh)[:, None] < hip[1] + 12 * S))
small = cv2.resize(np.dstack([lrgb, la]), (lw // S, lh // S), interpolation=cv2.INTER_AREA)
leg_img = np.zeros((lh // S, lw // S, 4), np.uint8)
leg_img[..., :3] = (np.clip(small[..., :3], 0, 1) * 255)[..., ::-1].astype(np.uint8)[..., ::-1]
leg_img[..., :3] = (np.clip(small[..., 2::-1], 0, 1) * 255).astype(np.uint8)  # RGB -> BGR
leg_img[..., 3] = (np.clip(small[..., 3], 0, 1) * 255).astype(np.uint8)
cv2.imwrite(os.path.join(OUT, 'HB_Bird_Leg.png'), leg_img)
parts['HB_Bird_Leg'] = {'rect': [0, 0, lw // S, lh // S], 'pivot01': [44 / 90, 1 - 8 / 110], 'sole01': [46 / 90, 1 - 104 / 110],
                        'note': 'pivot kalça; taban (parmak altı) sole01'}

# ---------------------------------------------------------------------------
# GÖLGE
# ---------------------------------------------------------------------------
sh = np.zeros((120, 400), np.float32)
cv2.ellipse(sh, (200, 60), (170, 26), 0, 0, 360, 1.0, -1, cv2.LINE_AA)
sh = cv2.GaussianBlur(sh, (0, 0), 14)
shi = np.zeros((120, 400, 4), np.uint8); shi[..., :3] = (60, 40, 52)
shi[..., 3] = (np.clip(sh / sh.max(), 0, 1) * 255).astype(np.uint8)
cv2.imwrite(os.path.join(OUT, 'HB_Bird_Shadow.png'), shi)

with open(os.path.join(OUT, 'HB_BirdParts.json'), 'w', encoding='utf-8') as f:
    json.dump(parts, f, indent=1, ensure_ascii=False)
with open(os.path.join(OUT, 'HB_BirdParts.txt'), 'w', encoding='utf-8') as f:
    for k, v in parts.items():
        if k.startswith('_') or 'pivot01' not in v:
            continue
        r = v['rect']
        f.write('%s %d %d %d %d %.6f %.6f %.3f\n' % (k, r[0], r[1], r[2], r[3], v['pivot01'][0], v['pivot01'][1], v.get('angle_mid', 0.0)))
print('ok', list(parts.keys()))

# ---------------------------------------------------------------------------
# PERVAZDAKİ KÜÇÜK TANELER (gagalanan yiyecek): solgun altın-kahve, çok küçük
# ---------------------------------------------------------------------------
cr = np.zeros((40, 56, 4), np.float32)
cm = np.zeros((40, 56), np.float32)
cv2.ellipse(cm, (28, 20), (20, 12), -12, 0, 360, 1.0, -1, cv2.LINE_AA)
cm = cv2.GaussianBlur(cm, (0, 0), 1.2)
yy, xx = np.mgrid[0:40, 0:56].astype(np.float32)
shade = np.clip(1.15 - (yy - 8) / 30.0 - (xx - 18) / 120.0, 0.5, 1.2)
base = np.array([92, 150, 196], np.float32) / 255  # BGR: solgun altın-kahve
cr[..., :3] = base * shade[..., None]
cr[..., 3] = cm
cv2.imwrite(os.path.join(OUT, 'HB_Crumb.png'), (np.clip(cr, 0, 1) * 255).astype(np.uint8))
