# -*- coding: utf-8 -*-
"""
Nora | Hastane penceresi sahnesi - painterly katmanlar.
Kamera hastane odasının içinden pencereye bakar. Katmanlar (arkadan öne):
  HB_Sky        gökyüzü (opak, tam kare)
  HB_Distant    çok hafif, puslu uzak tepe / servi siluetleri
  HB_MarbleSill dış mermer pervaz (kuş bunun üstüne konar)
  [kuş]
  HB_Glass      cam: çok hafif yansıma, toz, iç ışık yansıması (kuşun önünde)
  HB_Frame      iç mekân: duvar, pencere girintisi, çerçeve, kayıt, iç denizlik (cam boşlukları saydam)
Çıktı 1920x1080, 100 piksel = 1 Unity birimi.
Kullanım: python paint_window.py <Art klasörü> [önizleme.png]
"""
import sys, os, json
import numpy as np
import cv2

W, H = 1920, 1080
rng = np.random.default_rng(20261218)

# --- Geometri (piksel, y aşağı) -------------------------------------------
WALL_OPEN = (230, 70, 1690, 900)        # duvardaki açıklık (girintinin dış kenarı)
FRAME = (300, 122, 1620, 862)           # çerçevenin dış kenarı
FW = 46                                 # çerçeve kalınlığı
GL = (FRAME[0] + FW, FRAME[1] + FW, FRAME[2] - FW, FRAME[3] - FW)  # cam alanı 346..1574, 168..816
TRANSOM = (GL[1] + 196, GL[1] + 228)    # yatay kayıt  y 364..396
MULLION = (640, 676)                    # dikey kayıt
PANES = [
    (GL[0], GL[1], MULLION[0], TRANSOM[0]),
    (MULLION[1], GL[1], GL[2], TRANSOM[0]),
    (GL[0], TRANSOM[1], MULLION[0], GL[3]),
    (MULLION[1], TRANSOM[1], GL[2], GL[3]),
]
SILL_FAR = 738      # mermer pervazın dış (uzak) kenarı - görüntüde yukarıda
SILL_NEAR = GL[3]   # yakın kenarı çerçevenin altında kalır
HORIZON = 690
LANDING = (1090, 780)   # kuşun ayaklarının basacağı nokta (pervaz üst yüzeyi, orta derinlik)


def lerp(a, b, t):
    return a + (b - a) * t


def hexc(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255.0


def smooth_noise(h, w, scale, octaves=4, seed=0):
    r = np.random.default_rng(seed)
    out = np.zeros((h, w), np.float32)
    amp, tot = 1.0, 0.0
    s = scale
    for _ in range(octaves):
        gh, gw = max(2, int(h / s) + 2), max(2, int(w / s) + 2)
        g = r.random((gh, gw)).astype(np.float32)
        up = cv2.resize(g, (w, h), interpolation=cv2.INTER_CUBIC)
        out += up * amp
        tot += amp
        amp *= 0.5
        s /= 2.0
    return out / tot


def brush_pass(img, mask, n, length, width, angle, jitter, alpha, seed, angle_jitter=0.35, sample_blur=0):
    """Resmin üstüne, kendi renginden örneklenmiş kısa fırça darbeleri boyar (painterly doku)."""
    r = np.random.default_rng(seed)
    h, w = mask.shape
    src = img if sample_blur == 0 else cv2.GaussianBlur(img, (0, 0), sample_blur)
    ys, xs = np.nonzero(mask > 0.5)
    if len(xs) == 0:
        return img
    idx = r.integers(0, len(xs), n)
    over = img.copy()
    cov = np.zeros((h, w), np.float32)
    for i in idx:
        x, y = int(xs[i]), int(ys[i])
        c = src[y, x] + r.normal(0, jitter, 3).astype(np.float32)
        a = (angle(x, y) if callable(angle) else angle) + r.normal(0, angle_jitter)
        L = r.uniform(*length)
        dx, dy = np.cos(a) * L * 0.5, np.sin(a) * L * 0.5
        th = max(1, int(r.uniform(*width)))
        p1 = (int(x - dx), int(y - dy)); p2 = (int(x + dx), int(y + dy))
        cv2.line(over, p1, p2, tuple(float(v) for v in np.clip(c, 0, 1)), th, cv2.LINE_AA)
        cv2.line(cov, p1, p2, 1.0, th, cv2.LINE_AA)
    cov = cv2.GaussianBlur(cov, (0, 0), 0.8) * alpha * mask
    return img * (1 - cov[..., None]) + over * cov[..., None]


def grain(img, amt=0.018, seed=3):
    r = np.random.default_rng(seed)
    n = r.normal(0, 1, img.shape[:2]).astype(np.float32)
    n = cv2.GaussianBlur(n, (0, 0), 0.7)
    return img + n[..., None] * amt


def rect_mask(x0, y0, x1, y1, feather=0.0):
    m = np.zeros((H, W), np.float32)
    m[int(y0):int(y1), int(x0):int(x1)] = 1
    if feather > 0:
        m = cv2.GaussianBlur(m, (0, 0), feather)
    return m


def poly_mask(pts, feather=0.0):
    m = np.zeros((H, W), np.float32)
    cv2.fillPoly(m, [np.array(pts, np.int32)], 1.0, cv2.LINE_AA)
    if feather > 0:
        m = cv2.GaussianBlur(m, (0, 0), feather)
    return m


YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)

# ===========================================================================
# 1) GÖKYÜZÜ - alacakaranlık: yukarıda koyu mürdüm, ufka doğru mor-leylak, ufukta solgun altın
# ===========================================================================
def paint_sky():
    """Aydınlık gündüz: yukarıda yumuşak mavi, ufka doğru beyazlaşan gök; hafif, kabarık beyaz bulutlar."""
    t = np.clip((YY - 60) / (HORIZON - 60), 0, 1)
    top, mid, low = hexc('#7fa9d4'), hexc('#a9c8e6'), hexc('#e9f1f6')
    sky = np.where((t < 0.5)[..., None], lerp(top, mid, (t / 0.5)[..., None]),
                   lerp(mid, low, np.clip((t - 0.5) / 0.5, 0, 1)[..., None] ** 0.9)).astype(np.float32)
    sun_x = 1250.0
    glow = np.exp(-(((XX - sun_x) / 700.0) ** 2 + ((YY - 120) / 520.0) ** 2))
    sky = lerp(sky, hexc('#f4f8fb'), (glow * 0.35)[..., None])
    for k, (cy, thick, dens, seed) in enumerate([(230, 80, 0.55, 11), (400, 60, 0.58, 12), (540, 45, 0.6, 13)]):
        n = smooth_noise(H, W, 240, 5, seed)
        st = cv2.resize(cv2.resize(n, (W, H // 3), interpolation=cv2.INTER_CUBIC), (W, H), interpolation=cv2.INTER_CUBIC)
        band = np.exp(-((YY - cy) / thick) ** 2)
        cl = np.clip((st * band - dens * 0.5) * 3.0, 0, 1)
        cl = cv2.GaussianBlur(cl, (0, 0), 7)
        lit = np.clip(1 - (YY - cy + thick * 0.6) / (thick * 1.6), 0, 1)   # üstü güneşli beyaz, altı açık gri-mavi
        col = lerp(hexc('#c9d6e2'), hexc('#ffffff'), lit[..., None])
        sky = lerp(sky, col, (cl * 0.85)[..., None])
    full = np.ones((H, W), np.float32)
    sky = brush_pass(sky, full, 9000, (30, 90), (6, 14), 0.0, 0.010, 0.5, 21, 0.12, sample_blur=3)
    sky = brush_pass(sky, full, 9000, (14, 40), (2, 5), 0.0, 0.008, 0.4, 22, 0.2)
    sky = grain(sky, 0.010, 4)
    return np.clip(sky, 0, 1)


# ===========================================================================
# 2) UZAK ÇEVRE - pusun içinde alçak tepeler, birkaç servi, uzakta tek bir kubbe; çok az detay
# ===========================================================================
LIGHT = np.array([0.55, -0.55, 0.63]); LIGHT = LIGHT / np.linalg.norm(LIGHT)   # güneş sağ üstten


def leaf_crown(rgb, a, rng, cx, top, w, h, ramp, haze, n_dabs, dab=(3, 7), holes=0.12):
    """Gerçekçi ağaç tacı: düzensiz yaprak öbekleri (küreler), her biri binlerce küçük yaprak lekesiyle,
    güneşe bakan yüz açık, iç ve alt taraf gölgede; kenarlarda gökyüzü boşlukları."""
    clusters = []
    k = rng.integers(16, 26)
    for i in range(k):
        u = rng.uniform(-0.5, 0.5); v = rng.uniform(0.0, 1.0)
        ccx = cx + u * w * (0.5 + 0.5 * np.sqrt(v))
        ccy = top + h * (0.12 + 0.68 * v) + rng.normal(0, h * 0.05)
        r = rng.uniform(0.09, 0.19) * w * (0.8 + 0.3 * (1 - abs(u)))
        clusters.append((ccx, ccy, r))
    # kenarlardan taşan küçük sürgünler: silüet yuvarlak kalmasın
    for i in range(rng.integers(6, 12)):
        ang = rng.uniform(-np.pi, 0.15)
        ccx = cx + np.cos(ang) * w * rng.uniform(0.33, 0.44); ccy = top + h * 0.5 + np.sin(ang) * h * rng.uniform(0.34, 0.44)
        clusters.append((ccx, ccy, rng.uniform(0.06, 0.10) * w))
    clusters.sort(key=lambda c: c[1])        # üsttekiler önce, alttakiler üstüne (alt öbekler öne çıkar)
    total = sum(c[2] ** 2 for c in clusters)
    for (ccx, ccy, r) in clusters:
        n = int(n_dabs * r * r / total)
        ang = rng.uniform(0, 2 * np.pi, n); rad = r * np.sqrt(rng.uniform(0, 1, n)) ** 0.8
        px = ccx + np.cos(ang) * rad; py = ccy + np.sin(ang) * rad * 0.9
        nx = (px - ccx) / r; ny = (py - ccy) / r
        nz = np.sqrt(np.clip(1 - nx * nx - ny * ny, 0, 1))
        diff = np.clip(nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2], 0, 1)
        # taç içindeki konum: alt ve iç kısımlar gölgede (öbekler birbirini gölgeler)
        depth = np.clip((py - top) / h, 0, 1)
        core = np.clip(1 - np.hypot((px - cx) / (w * 0.5), (py - (top + h * 0.55)) / (h * 0.5)), 0, 1)
        occl = (0.5 + 0.35 * (1 - depth) + 0.3 * nz) * (1 - 0.35 * core * (1 - nz))
        val = np.clip(diff * occl + rng.normal(0, 0.08, n), 0, 1)
        # kenarlarda seyrek: rastgele boşluklar (gökyüzü arasından görünür)
        edge = rad / r
        keep = rng.uniform(0, 1, n) > holes * np.clip((edge - 0.55) / 0.45, 0, 1) * 4
        for x, y, v_, kp in zip(px, py, val, keep):
            if not kp:
                continue
            col = np.interp(v_, ramp[0], ramp[1][:, 0]), np.interp(v_, ramp[0], ramp[1][:, 1]), np.interp(v_, ramp[0], ramp[1][:, 2])
            col = np.array(col) * (1 - haze) + hexc('#c9d9e5') * haze
            col = col + rng.normal(0, 0.02, 3)
            L = rng.uniform(*dab); th = rng.uniform(0, 180)
            cv2.ellipse(rgb, (int(x), int(y)), (int(L), max(1, int(L * 0.55))), th, 0, 360, tuple(float(c) for c in np.clip(col, 0, 1)), -1, cv2.LINE_AA)
            cv2.ellipse(a, (int(x), int(y)), (int(L), max(1, int(L * 0.55))), th, 0, 360, 1.0, -1, cv2.LINE_AA)


def trunk(rgb, a, rng, x, y_top, y_bot, w, col, haze):
    c = hexc(col) * (1 - haze) + hexc('#c9d9e5') * haze
    pts = []
    for s_ in np.linspace(0, 1, 12):
        pts.append((x + np.sin(s_ * 3 + rng.uniform(0, 1)) * 3, y_bot + (y_top - y_bot) * s_))
    for i in range(len(pts) - 1):
        ww = max(1, int(w * (1 - 0.6 * i / len(pts))))
        cv2.line(rgb, tuple(int(v) for v in pts[i]), tuple(int(v) for v in pts[i + 1]), tuple(float(v) for v in c), ww, cv2.LINE_AA)
        cv2.line(a, tuple(int(v) for v in pts[i]), tuple(int(v) for v in pts[i + 1]), 1.0, ww, cv2.LINE_AA)
    # birkaç ana dal tacın içine
    for k in range(3):
        sx, sy = pts[7 + k]
        ex = sx + rng.uniform(-1, 1) * w * 6; ey = sy - rng.uniform(20, 45)
        cv2.line(rgb, (int(sx), int(sy)), (int(ex), int(ey)), tuple(float(v) for v in c * 0.9), max(1, int(w * 0.4)), cv2.LINE_AA)
        cv2.line(a, (int(sx), int(sy)), (int(ex), int(ey)), 1.0, max(1, int(w * 0.4)), cv2.LINE_AA)


def cypress(rgb, a, rng, cx, base, hgt, wd, ramp, haze, n):
    for i in range(n):
        s_ = rng.uniform(0, 1) ** 0.85
        y = base - s_ * hgt
        half = wd * (1 - s_ ** 1.7) * (0.85 + 0.3 * rng.uniform())
        x = cx + rng.uniform(-1, 1) * half
        nx = (x - cx) / max(1, half)
        v_ = np.clip(0.35 + 0.5 * nx + rng.normal(0, 0.1), 0, 1) * (0.7 + 0.3 * s_)
        col = np.array([np.interp(v_, ramp[0], ramp[1][:, j]) for j in range(3)]) * (1 - haze) + hexc('#c9d9e5') * haze
        L = rng.uniform(2, 5)
        cv2.ellipse(rgb, (int(x), int(y)), (max(1, int(L * 0.5)), int(L)), rng.uniform(-15, 15), 0, 360, tuple(float(c) for c in np.clip(col, 0, 1)), -1, cv2.LINE_AA)
        cv2.ellipse(a, (int(x), int(y)), (max(1, int(L * 0.5)), int(L)), 0, 0, 360, 1.0, -1, cv2.LINE_AA)


def olive_trunk(rgb, a, rng, x, y_bot, y_fork, w, haze):
    """Zeytin gövdesi: kısa, kalın, burgulu; çatallanıp birkaç eğri kola ayrılır."""
    c = hexc('#6b6256') * (1 - haze) + hexc('#c9d9e5') * haze
    d = c * 0.7
    pts = [(x + np.sin(s_ * 4.0 + rng.uniform(0, 3)) * w * 0.5, y_bot + (y_fork - y_bot) * s_) for s_ in np.linspace(0, 1, 10)]
    for i in range(len(pts) - 1):
        ww = max(2, int(w * (1.25 - 0.35 * i / len(pts))))
        for col, off in ((d, 2), (c, 0)):
            cv2.line(rgb, (int(pts[i][0] + off), int(pts[i][1])), (int(pts[i + 1][0] + off), int(pts[i + 1][1])), tuple(float(v) for v in col), ww, cv2.LINE_AA)
        cv2.line(a, tuple(int(v) for v in pts[i]), tuple(int(v) for v in pts[i + 1]), 1.0, ww + 2, cv2.LINE_AA)
    fx, fy = pts[-1]
    tips = []
    for k in range(rng.integers(3, 5)):
        ang = -np.pi / 2 + rng.uniform(-0.9, 0.9)
        L = rng.uniform(40, 75); px, py = fx, fy; ww = w * 0.7
        for j in range(5):
            ang += rng.normal(0, 0.25)
            nx_, ny_ = px + np.cos(ang) * L / 5, py + np.sin(ang) * L / 5
            cv2.line(rgb, (int(px), int(py)), (int(nx_), int(ny_)), tuple(float(v) for v in c), max(1, int(ww)), cv2.LINE_AA)
            cv2.line(a, (int(px), int(py)), (int(nx_), int(ny_)), 1.0, max(1, int(ww)), cv2.LINE_AA)
            px, py = nx_, ny_; ww *= 0.8
        tips.append((px, py))
    return tips


def olive_crown(rgb, a, rng, tips, spread, ramp, haze, n_per):
    """Zeytin tacı: dalların uçlarında seyrek, gümüşi yeşil, ince yaprak bulutları; aralarından gök görünür."""
    for (tx, ty) in tips:
        for _ in range(rng.integers(2, 4)):
            cx = tx + rng.normal(0, spread * 0.35); cy = ty + rng.normal(-spread * 0.1, spread * 0.22)
            r = rng.uniform(0.45, 0.75) * spread
            n = n_per
            ang = rng.uniform(0, 2 * np.pi, n); rad = r * np.sqrt(rng.uniform(0, 1, n))
            px = cx + np.cos(ang) * rad; py = cy + np.sin(ang) * rad * 0.7
            nx = (px - cx) / r; ny = (py - cy) / (r * 0.7)
            nz = np.sqrt(np.clip(1 - nx * nx - ny * ny, 0, 1))
            diff = np.clip(nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2], 0, 1)
            val = np.clip(diff * (0.55 + 0.45 * nz) + rng.normal(0, 0.12, n), 0, 1)
            keep = rng.uniform(0, 1, n) > 0.35 * np.clip((rad / r - 0.4) / 0.6, 0, 1) * 2
            for x, y, v_, kp in zip(px, py, val, keep):
                if not kp:
                    continue
                col = np.array([np.interp(v_, ramp[0], ramp[1][:, j]) for j in range(3)]) * (1 - haze) + hexc('#c9d9e5') * haze
                L = rng.uniform(2.0, 4.0); th = rng.uniform(0, 180)
                cv2.ellipse(rgb, (int(x), int(y)), (int(L), 1), th, 0, 360, tuple(float(c) for c in np.clip(col + rng.normal(0, 0.02, 3), 0, 1)), -1, cv2.LINE_AA)
                cv2.ellipse(a, (int(x), int(y)), (int(L), 1), th, 0, 360, 1.0, -1, cv2.LINE_AA)


def stone_pine(rgb, a, rng, x, y_bot, top, w, ramp, haze):
    """Fıstık çamı: uzun, hafif eğri çıplak gövde, üstte geniş, yassı şemsiye taç."""
    c = hexc('#7a5f4c') * (1 - haze) + hexc('#c9d9e5') * haze
    lean = rng.uniform(-30, 30)
    pts = [(x + lean * s_ ** 1.5, y_bot + (top + 30 - y_bot) * s_) for s_ in np.linspace(0, 1, 12)]
    for i in range(len(pts) - 1):
        ww = max(2, int(9 - 4 * i / len(pts)))
        cv2.line(rgb, tuple(int(v) for v in pts[i]), tuple(int(v) for v in pts[i + 1]), tuple(float(v) for v in c), ww, cv2.LINE_AA)
        cv2.line(a, tuple(int(v) for v in pts[i]), tuple(int(v) for v in pts[i + 1]), 1.0, ww, cv2.LINE_AA)
    tx, ty = pts[-1]
    for k in (-1, 1):
        cv2.line(rgb, (int(tx), int(ty)), (int(tx + k * w * 0.3), int(ty - 18)), tuple(float(v) for v in c), 3, cv2.LINE_AA)
        cv2.line(a, (int(tx), int(ty)), (int(tx + k * w * 0.3), int(ty - 18)), 1.0, 3, cv2.LINE_AA)
    # yassı taç: yan yana birkaç basık öbek
    for i in range(9):
        u = (i / 8 - 0.5)
        cx = tx + u * w * 0.85 + rng.normal(0, 6)
        cy = ty - 30 + abs(u) * 22 + rng.normal(0, 4)
        rx = w * rng.uniform(0.16, 0.22); ry = rx * 0.42
        n = int(rx * ry * 2.2)
        ang = rng.uniform(0, 2 * np.pi, n); rad = np.sqrt(rng.uniform(0, 1, n))
        px = cx + np.cos(ang) * rad * rx; py = cy + np.sin(ang) * rad * ry
        nx = np.cos(ang) * rad; ny = np.sin(ang) * rad
        nz = np.sqrt(np.clip(1 - nx * nx - ny * ny, 0, 1))
        val = np.clip(np.clip(nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2], 0, 1) * (0.6 + 0.4 * nz) + rng.normal(0, 0.1, n), 0, 1)
        for x_, y_, v_ in zip(px, py, val):
            col = np.array([np.interp(v_, ramp[0], ramp[1][:, j]) for j in range(3)]) * (1 - haze) + hexc('#c9d9e5') * haze
            L = rng.uniform(2, 4)
            cv2.ellipse(rgb, (int(x_), int(y_)), (int(L), max(1, int(L * 0.5))), rng.uniform(0, 180), 0, 360, tuple(float(c) for c in np.clip(col, 0, 1)), -1, cv2.LINE_AA)
            cv2.ellipse(a, (int(x_), int(y_)), (int(L), max(1, int(L * 0.5))), 0, 0, 360, 1.0, -1, cv2.LINE_AA)


def paint_distant():
    """Ege manzarası: uzakta puslu tepeler ve tepelerde zeytinlik; orta mesafede gümüşi zeytin ağaçları,
    yanlarda fıstık çamları ve servi; pervazın hemen arkasında kurak maki çalıları."""
    rng = np.random.default_rng(78)
    rgb = np.zeros((H, W, 3), np.float32); a = np.zeros((H, W), np.float32)
    x = np.arange(W, dtype=np.float32)
    ridge = HORIZON - 70 - 26 * np.sin(x / 480.0 + 0.8) - 18 * smooth_noise(1, W, 420, 3, 31)[0]
    hills = cv2.GaussianBlur((YY > ridge[None, :]).astype(np.float32), (0, 0), 1.5)
    hill_col = lerp(hexc('#a9b8bf'), hexc('#b9bfae'), np.clip((YY - ridge[None, :]) / 60.0, 0, 1)[..., None])
    rgb[:] = hill_col; a = hills * 0.9

    ramp_olive = (np.array([0, 0.35, 0.7, 1]), np.array([hexc('#3f4a3a'), hexc('#6e7a5e'), hexc('#9eaa8a'), hexc('#c9d0b8')]))
    ramp_pine = (np.array([0, 0.5, 1]), np.array([hexc('#1f3324'), hexc('#3b5636'), hexc('#6f8b55')]))
    ramp_cyp = (np.array([0, 0.5, 1]), np.array([hexc('#1f2f24'), hexc('#3d5a3c'), hexc('#6f8f58')]))
    ramp_maki = (np.array([0, 0.5, 1]), np.array([hexc('#34402c'), hexc('#5a6644'), hexc('#8c9468')]))

    # tepelerde uzak zeytinlik: küçük, düzensiz, puslu gümüşi lekeler
    dots = np.zeros((H, W), np.float32); dcol = np.zeros(3, np.float32)
    for row, yy in enumerate(np.linspace(0, 1, 6)):
        for xx in range(280, 1720, 22):
            y0 = ridge[min(W - 1, xx)] + 8 + yy * 40 + rng.normal(0, 2)
            if y0 > HORIZON + 10:
                continue
            haze = 0.55 - 0.15 * yy
            col = hexc('#7f8a72') * (1 - haze) + hexc('#c9d9e5') * haze
            if rng.uniform() < 0.3:
                continue
            for _ in range(3):
                r = rng.uniform(1.2, 2.2 + 1.5 * yy)
                cv2.circle(dots, (int(xx + rng.normal(0, 5)), int(y0 + rng.normal(0, 1.5))), int(round(r)), 1.0, -1, cv2.LINE_AA)
            dcol[:] = col
    dots = cv2.GaussianBlur(dots, (0, 0), 1.0) * hills
    rgb = lerp(rgb, hexc('#6f7a64') * 0.7 + hexc('#c9d9e5') * 0.3, (dots * 0.75)[..., None])
    # fıstık çamları (yanlarda, uzun)
    # uzun ağaçlar (kızılçam / uzun zeytin benzeri): ince uzun gövde, düzensiz, katmanlı ve seyrek taç
    ramp_tall = (np.array([0, 0.3, 0.65, 1]), np.array([hexc('#22301f'), hexc('#3f5233'), hexc('#6c7c52'), hexc('#a3ad86')]))
    for cx, topy, w_, h_ in [(480, 320, 180, 260), (1240, 300, 200, 270), (1470, 340, 170, 240)]:
        trunk(rgb, a, rng, cx + rng.normal(0, 5), topy + h_ * 0.85, SILL_FAR + 10, rng.uniform(7, 10), '#6a5646', 0.08)
        # taç iki-üç kat: alt kat geniş, üst kat dar, araları açık
        leaf_crown(rgb, a, rng, cx + rng.normal(0, 10), topy + h_ * 0.45, w_, h_ * 0.5, ramp_tall, 0.08, int(w_ * h_ * 0.30), (2, 4), 0.22)
        leaf_crown(rgb, a, rng, cx + rng.normal(0, 14), topy, w_ * 0.7, h_ * 0.5, ramp_tall, 0.1, int(w_ * h_ * 0.18), (2, 4), 0.25)
    # servi
    for cx, hgt, wd in [(600, 230, 19), (1360, 260, 21), (1390, 195, 16)]:
        cypress(rgb, a, rng, cx, SILL_FAR - 20, hgt, wd, ramp_cyp, 0.1, int(hgt * wd * 1.6))
    # zeytin ağaçları: geniş, alçak, gümüşi
    for ox, w_ in [(700, 12), (930, 11), (1160, 13), (330, 11), (1620, 12)]:
        tips = olive_trunk(rgb, a, rng, ox, SILL_FAR - 2, SILL_FAR - 70 - rng.uniform(0, 20), w_, 0.08)
        olive_crown(rgb, a, rng, tips, 58, ramp_olive, 0.08, 900)
    # maki: kurak, alçak çalılar
    for cx in range(320, 1700, 44):
        leaf_crown(rgb, a, rng, cx + rng.normal(0, 12), SILL_FAR - 34 + rng.normal(0, 5), rng.uniform(55, 85), 44, ramp_maki, 0.04, 700, (2, 4), 0.1)
    rgb = cv2.GaussianBlur(rgb, (0, 0), 0.6)
    a = cv2.GaussianBlur(a, (0, 0), 0.5)
    rgb = grain(rgb, 0.012, 36)
    return np.clip(rgb, 0, 1), np.clip(a, 0, 1)


# ===========================================================================
# 3) MERMER PERVAZ - perspektifte üst yüzey; uzak kenar (yuvarlatılmış ağız) gökten ışık alır
# ===========================================================================
def paint_sill():
    rgb = np.zeros((H, W, 3), np.float32)
    top_mask = rect_mask(0, SILL_FAR, W, SILL_NEAR + 30)
    t = np.clip((YY - SILL_FAR) / (SILL_NEAR - SILL_FAR), 0, 1)  # 0 uzak kenar, 1 yakın (bina tarafı)
    base_far, base_near = hexc('#ece8e3'), hexc('#b9b4b2')
    rgb[:] = lerp(base_far, base_near, (t ** 0.8)[..., None])
    # gökyüzünden gelen altın ışık uzak kenarda, sağa doğru
    warm = np.exp(-((XX - 1180) / 700.0) ** 2) * (1 - t) ** 1.5
    rgb = lerp(rgb, hexc('#fbf8f2'), (warm * 0.45)[..., None])
    rgb = brush_pass(rgb, top_mask, 7000, (12, 36), (2, 5), 0.0, 0.012, 0.5, 44, 0.08, sample_blur=1.5)
    # mermer damarları - perspektifle yataylaşan ince gri-mor damarlar
    veins = np.zeros((H, W), np.float32)
    r = np.random.default_rng(41)
    for _ in range(40):
        x = r.uniform(-200, W); y = r.uniform(SILL_FAR + 4, SILL_NEAR + 20)
        ang = r.normal(0, 0.10); pts = []
        for s in range(60):
            pts.append((x, y))
            ang += r.normal(0, 0.09)
            x += np.cos(ang) * r.uniform(8, 18)
            y += np.sin(ang) * r.uniform(1, 3) * (0.5 + (y - SILL_FAR) / 120)
        th = 1 if r.random() < 0.55 else 2
        cv2.polylines(veins, [np.array(pts, np.int32)], False, float(r.uniform(0.45, 1.0)), th, cv2.LINE_AA)
        if r.random() < 0.5:
            cv2.polylines(veins, [np.array(pts, np.int32)], False, 0.25, th + 3, cv2.LINE_AA)
    veins = np.clip(cv2.GaussianBlur(veins, (0, 0), 0.7), 0, 1)
    clouds = smooth_noise(H, W, 120, 5, 42)
    rgb = lerp(rgb, hexc('#8d8a8e'), (veins * 0.6)[..., None])
    gold_v = np.clip(veins - 0.6, 0, 1) * np.clip(smooth_noise(H, W, 200, 2, 46) - 0.45, 0, 1) * 6
    rgb = lerp(rgb, hexc('#cdb68a'), (gold_v * 0.3)[..., None])
    rgb = lerp(rgb, hexc('#d9d6d4'), (np.clip(clouds - 0.5, 0, 1) * 0.5)[..., None])
    # bullnose: uzak kenarda ince parlak hat ve altında koyu ağız
    lip = np.exp(-((YY - (SILL_FAR + 5)) / 3.2) ** 2)
    rgb = lerp(rgb, hexc('#ffffff'), (lip * 0.6 * (0.6 + 0.4 * np.exp(-((XX - 1180) / 800) ** 2)))[..., None])
    under = np.exp(-((YY - (SILL_FAR + 1)) / 1.5) ** 2)
    rgb = lerp(rgb, hexc('#8a8c90'), (under * 0.3)[..., None])
    # bina tarafına doğru camın / çerçevenin düşürdüğü yumuşak gölge
    sh = np.clip((YY - (SILL_NEAR - 46)) / 46.0, 0, 1) ** 1.3
    rgb = rgb * (1 - 0.22 * sh[..., None])
    # hava izi: yer yer hafif lekeler
    stains = np.clip(smooth_noise(H, W, 60, 4, 43) - 0.6, 0, 1) * 1.5
    rgb = lerp(rgb, hexc('#a4a09c'), (stains * 0.2)[..., None])

    # binanın dış taş söveleri: pervaz iki yanda taş duvara dayanır (pervaz olduğu buradan okunur)
    jambs = np.zeros((H, W), np.float32)
    jl = [(GL[0] - 10, GL[1]), (GL[0] + 58, GL[1]), (GL[0] + 58, SILL_FAR + 30), (GL[0] + 30, SILL_NEAR + 10), (GL[0] - 10, SILL_NEAR + 10)]
    jr = [(GL[2] + 10, GL[1]), (GL[2] - 64, GL[1]), (GL[2] - 64, SILL_FAR + 30), (GL[2] - 34, SILL_NEAR + 10), (GL[2] + 10, SILL_NEAR + 10)]
    jlm, jrm = poly_mask(jl, 0.7), poly_mask(jr, 0.7)
    stone = lerp(hexc('#a8a29a'), hexc('#d3cdc4'), smooth_noise(H, W, 40, 4, 47)[..., None] * 0.6)
    stone_l = stone * 0.85
    stone_r = lerp(stone, hexc('#ece6dc'), (np.clip((XX - (GL[2] - 64)) / 64.0, 0, 1) ** 2 * 0.35)[..., None])
    # taş blok derzleri
    joints = np.zeros((H, W), np.float32)
    for yj in range(GL[1] + 60, SILL_FAR, 86):
        cv2.line(joints, (GL[0] - 10, yj), (GL[0] + 58, yj), 1.0, 2, cv2.LINE_AA)
        cv2.line(joints, (GL[2] - 64, yj + 30), (GL[2] + 10, yj + 30), 1.0, 2, cv2.LINE_AA)
    stone_l = lerp(stone_l, hexc('#7d776f'), (joints * 0.6)[..., None])
    stone_r = lerp(stone_r, hexc('#7d776f'), (joints * 0.6)[..., None])
    rgb = lerp(rgb, stone_l, jlm[..., None]); rgb = lerp(rgb, stone_r, jrm[..., None])
    # sövenin pervaza değdiği yerde temas gölgesi
    cs = np.zeros((H, W), np.float32)
    cv2.line(cs, (GL[0] + 58, SILL_FAR + 30), (GL[0] + 150, SILL_FAR + 34), 1.0, 10, cv2.LINE_AA)
    cv2.line(cs, (GL[2] - 64, SILL_FAR + 30), (GL[2] - 150, SILL_FAR + 34), 1.0, 10, cv2.LINE_AA)
    cs = cv2.GaussianBlur(cs, (0, 0), 9) * (1 - np.clip(jlm + jrm, 0, 1))
    rgb = rgb * (1 - 0.2 * cs[..., None])
    jamb_m = np.clip(jlm + jrm, 0, 1)
    rgb = grain(rgb, 0.012, 45)
    a = top_mask.copy()
    a[:SILL_FAR - 1] = 0
    a = np.maximum(a, jamb_m)
    a = cv2.GaussianBlur(a, (0, 0), 0.6)
    return np.clip(rgb, 0, 1), np.clip(a, 0, 1)


# ===========================================================================
# 4b) HASTANEYE ÖZGÜ OBJELER - sade ve az: serum askısı, duvar gaz/çağrı paneli,
#     dezenfektan, yatak perdesi (sağda), iç denizlikte su sürahisi.
# ===========================================================================
def shade_cyl(x0, x1, dark, light, hi=0.35):
    """Soldan aydınlanan silindir tonlaması (yatay)."""
    t = np.clip((XX - x0) / max(1, (x1 - x0)), 0, 1)
    k = np.clip(1 - np.abs(t - hi) * 1.8, 0, 1)
    return lerp(hexc(dark), hexc(light), k[..., None])


def soft_shadow(rgb, m, dx, dy, blur, amt):
    sh = cv2.GaussianBlur(np.roll(np.roll(m, dy, 0), dx, 1), (0, 0), blur)
    return rgb * (1 - amt * sh[..., None])


def paint_props(rgb):
    ox0, oy0, ox1, oy1 = WALL_OPEN
    # --- yatak perdesi: tavan rayından sarkan açık mavi-yeşil hastane perdesi (sağ kenar)
    cx0 = 1768
    cm = rect_mask(cx0, 0, W, H)
    wav = np.sin((XX - cx0) / 23.0) * 0.5 + 0.5 + 0.25 * np.sin((XX - cx0) / 9.0 + YY / 300.0)
    ccol = lerp(hexc('#8fb3b5'), hexc('#cfe3e1'), np.clip(wav * 0.8 + 0.15, 0, 1)[..., None])
    ccol = ccol * (0.9 + 0.1 * np.clip(1 - YY / H, 0, 1))[..., None]
    # perde alt kenarı hafif dalgalı, kenar katlanması
    edge = 1 - np.clip((XX - cx0) / 10.0, 0, 1)
    ccol = lerp(ccol, hexc('#6f9497'), (edge * 0.5)[..., None])
    ctex = brush_pass(ccol.astype(np.float32), cm, 4000, (30, 90), (3, 7), 1.5708, 0.012, 0.5, 91, 0.06, sample_blur=1.5)
    rgb = soft_shadow(rgb, cm, -14, 0, 14, 0.25)
    rgb = lerp(rgb, ctex, cm[..., None])
    # perde rayı ve kancalar (üstte)
    rail = rect_mask(1700, 14, W, 24, 0.6)
    rgb = lerp(rgb, lerp(hexc('#9aa0a6'), hexc('#eef0f2'), np.clip((YY - 14) / 10, 0, 1)[..., None]), rail[..., None])
    for hx in range(1782, W, 34):
        hk = np.zeros((H, W), np.float32)
        cv2.circle(hk, (hx, 30), 5, 1.0, 2, cv2.LINE_AA)
        rgb = lerp(rgb, hexc('#c7ccd1'), (cv2.GaussianBlur(hk, (0, 0), 0.5) * 0.9)[..., None])

    # --- serum askısı (sol): krom direk, kancalı tepe, serum torbası, damla odası, hortum
    px = 118
    pole = rect_mask(px - 6, 60, px + 6, H)
    rgb = soft_shadow(rgb, pole, 18, 6, 10, 0.22)
    rgb = lerp(rgb, shade_cyl(px - 6, px + 6, '#7b8188', '#f4f6f8'), pole[..., None])
    arms = np.zeros((H, W), np.float32)
    cv2.line(arms, (px - 52, 72), (px + 52, 72), 1.0, 6, cv2.LINE_AA)
    for ax in (px - 50, px + 50):
        cv2.ellipse(arms, (ax, 84), (8, 12), 0, 180, 360, 1.0, 3, cv2.LINE_AA)
    arms = cv2.GaussianBlur(arms, (0, 0), 0.6)
    rgb = lerp(rgb, lerp(hexc('#8b9198'), hexc('#eef1f4'), np.clip((YY - 68) / 8, 0, 1)[..., None]), arms[..., None])
    # torba: yarı saydam, içi açık sıvı
    bag = np.zeros((H, W), np.float32)
    bx, by = px + 50, 96
    cv2.ellipse(bag, (bx, by + 92), (40, 98), 0, 0, 360, 1.0, -1, cv2.LINE_AA)
    bag = bag * rect_mask(bx - 50, by + 6, bx + 50, by + 200)
    bag = cv2.GaussianBlur(bag, (0, 0), 1.0)
    fluid = bag * np.clip((YY - (by + 70)) / 6.0, 0, 1)
    bag_col = lerp(rgb, hexc('#f2f6f8'), 0.55)
    bag_col = lerp(bag_col, hexc('#dfe9ee'), (fluid * 0.6)[..., None])
    hl = np.exp(-(((XX - (bx - 18)) / 7) ** 2)) * bag
    bag_col = lerp(bag_col, hexc('#ffffff'), (hl * 0.7)[..., None])
    rgb = lerp(rgb, bag_col, (bag * 0.9)[..., None])
    outline = np.clip(bag - cv2.erode(bag, np.ones((3, 3), np.uint8)), 0, 1)
    rgb = lerp(rgb, hexc('#a9b2b8'), (outline * 0.6)[..., None])
    lab = rect_mask(bx - 22, by + 110, bx + 22, by + 150, 0.6)
    rgb = lerp(rgb, hexc('#fbfbf8'), (lab * 0.85)[..., None])
    for ly in (by + 120, by + 128, by + 136):
        rgb = lerp(rgb, hexc('#9aa4ad'), (rect_mask(bx - 16, ly, bx + 14, ly + 2) * 0.7)[..., None])
    # damla odası ve hortum
    ch = rect_mask(bx - 5, by + 196, bx + 5, by + 236, 0.6)
    rgb = lerp(rgb, hexc('#e9eef1'), (ch * 0.8)[..., None])
    tube = np.zeros((H, W), np.float32)
    pts = np.array([(bx, by + 236), (bx + 4, by + 340), (bx - 10, by + 470), (bx + 30, by + 620), (bx + 120, H + 20)], np.int32)
    cv2.polylines(tube, [pts], False, 1.0, 3, cv2.LINE_AA)
    tube = cv2.GaussianBlur(tube, (0, 0), 0.8)
    rgb = lerp(rgb, hexc('#dde5ea'), (tube * 0.75)[..., None])
    # makara ayağı aşağıda kadraj dışında

    # --- duvar gaz / hemşire çağrı paneli (pencerenin solunda, duvarda)
    gx0, gy0, gx1, gy1 = 160, 470, 214, 640
    panel = rect_mask(gx0, gy0, gx1, gy1, 0.8)
    rgb = soft_shadow(rgb, panel, 6, 6, 5, 0.25)
    rgb = lerp(rgb, lerp(hexc('#dfe1e3'), hexc('#fafaf9'), np.clip((XX - gx0) / 40, 0, 1)[..., None]), panel[..., None])
    for cy_, col in ((505, '#4f9a62'), (560, '#e6e8ea'), (610, '#c0453f')):   # oksijen (yeşil), hava, çağrı düğmesi (kırmızı)
        o = np.zeros((H, W), np.float32)
        cv2.circle(o, ((gx0 + gx1) // 2, cy_), 11, 1.0, -1, cv2.LINE_AA)
        o = cv2.GaussianBlur(o, (0, 0), 0.8)
        rgb = lerp(rgb, hexc(col), (o * 0.9)[..., None])
        ring = np.zeros((H, W), np.float32)
        cv2.circle(ring, ((gx0 + gx1) // 2, cy_), 13, 1.0, 2, cv2.LINE_AA)
        rgb = lerp(rgb, hexc('#9aa0a6'), (cv2.GaussianBlur(ring, (0, 0), 0.6) * 0.6)[..., None])

    # --- el dezenfektanı (sol alt duvarda)
    dx0, dy0, dx1, dy1 = 30, 720, 84, 840
    dsp = rect_mask(dx0, dy0, dx1, dy1, 1.2)
    rgb = soft_shadow(rgb, dsp, 7, 7, 6, 0.25)
    rgb = lerp(rgb, shade_cyl(dx0, dx1, '#c9ccd0', '#fbfbfa', 0.3), dsp[..., None])
    win = rect_mask(dx0 + 14, dy0 + 34, dx1 - 14, dy0 + 70, 1.0)
    rgb = lerp(rgb, hexc('#a9cfe0'), (win * 0.8)[..., None])
    lever = rect_mask(dx0 + 10, dy1 - 6, dx1 - 10, dy1 + 6, 0.8)
    rgb = lerp(rgb, hexc('#8d9399'), lever[..., None])

    # --- iç denizlikte su sürahisi (sol tarafta, kuşun uzağında)
    sy = oy1 + 30          # denizlik üst yüzeyi
    jx = 420
    jug = np.zeros((H, W), np.float32)
    cv2.ellipse(jug, (jx, sy - 44), (30, 46), 0, 0, 360, 1.0, -1, cv2.LINE_AA)
    jug = np.maximum(jug, rect_mask(jx - 18, sy - 118, jx + 18, sy - 70))
    jug = np.maximum(jug, rect_mask(jx - 30, sy - 50, jx + 30, sy))
    jug = cv2.GaussianBlur(jug, (0, 0), 1.0)
    rgb = soft_shadow(rgb, jug, 10, 2, 6, 0.18)
    jug_col = lerp(rgb, hexc('#eef4f7'), 0.5)
    water = jug * np.clip((YY - (sy - 70)) / 4, 0, 1)
    jug_col = lerp(jug_col, hexc('#cfe2ea'), (water * 0.5)[..., None])
    jug_col = lerp(jug_col, hexc('#ffffff'), (np.exp(-(((XX - (jx - 14)) / 5) ** 2)) * jug * 0.8)[..., None])
    rgb = lerp(rgb, jug_col, (jug * 0.85)[..., None])
    jo = np.clip(jug - cv2.erode(jug, np.ones((3, 3), np.uint8)), 0, 1)
    rgb = lerp(rgb, hexc('#a6b0b7'), (jo * 0.55)[..., None])
    # camın önüne taşan obje parçaları çerçeve katmanında opak kalsın
    front = np.clip(jug, 0, 1)
    return rgb, front


# ===========================================================================
# 4) İÇ MEKÂN - duvar, girinti, çerçeve, kayıtlar, iç denizlik, yarı inik stor perde.
#    Işık: solda, odanın içinde loş sıcak bir lamba; pencereden serin mor gün ışığı.
#    Her yüzey ayrı boyanır, sonra keskin maskelerle birleştirilir (kenarlarda fırça taşması olmasın).
# ===========================================================================
def surface(base, n_big, n_small, angle, seed, jit=0.014):
    full = np.ones((H, W), np.float32)
    img = brush_pass(base.astype(np.float32), full, n_big, (26, 70), (5, 11), angle, jit, 0.55, seed, 0.35, sample_blur=3)
    img = brush_pass(img, full, n_small, (8, 26), (2, 4), angle, jit, 0.45, seed + 1, 0.5)
    return img


def paint_frame():
    lampx, lampy = -220.0, 1020.0
    d = np.sqrt((XX - lampx) ** 2 + (YY - lampy) ** 2)
    lamp = 0.55 + 0.45 * np.clip(1.25 - d / 2100.0, 0, 1)   # aydınlık oda: tavan ışığı + gün ışığı
    ox0, oy0, ox1, oy1 = WALL_OPEN
    fx0, fy0, fx1, fy1 = FRAME
    dx = np.maximum(np.maximum(ox0 - XX, XX - ox1), 0)
    dy = np.maximum(np.maximum(oy0 - YY, YY - oy1), 0)
    near_open = np.exp(-np.sqrt(dx ** 2 + dy ** 2) / 150.0)  # pencereden sızan serin ışık

    # --- duvar
    wall = lerp(hexc('#b9bcc0'), hexc('#ecebe7'), lamp[..., None])          # beyaz hastane duvarı
    wall = lerp(wall, hexc('#f6f7f8'), (near_open * 0.35)[..., None])
    wall = wall * (0.97 + 0.05 * smooth_noise(H, W, 300, 3, 50)[..., None])
    rgb = surface(wall, 15000, 14000, 1.25, 51, 0.016)

    # --- girinti (duvar kalınlığı)
    left = [(ox0, oy0), (fx0, fy0), (fx0, fy1), (ox0, oy1)]
    right = [(ox1, oy0), (fx1, fy0), (fx1, fy1), (ox1, oy1)]
    top = [(ox0, oy0), (ox1, oy0), (fx1, fy0), (fx0, fy0)]
    bottom = [(ox0, oy1), (fx0, fy1), (fx1, fy1), (ox1, oy1)]
    rev = hexc('#e4e4e2')
    # sol girinti pencereye bakar: serin gün ışığı; sağ girinti lambanın sıcak ışığını alır; üst gölgede
    tL = np.clip((XX - ox0) / (fx0 - ox0), 0, 1)
    tR = np.clip((ox1 - XX) / (ox1 - fx1), 0, 1)
    sides = [
        (top, rev * 0.78, 0.0),
        (left, lerp(rev * 0.86, hexc('#f7f9fb'), (tL ** 2 * 0.6)[..., None]), 1.57),
        (right, lerp(rev * 0.92, hexc('#ffffff'), ((1 - tR) ** 2 * 0.6)[..., None]), 1.57),
        (bottom, rev * 1.0, 0.0),
    ]
    for pts, col, ang in sides:
        m = poly_mask(pts, 0.6)
        col = np.broadcast_to(col, (H, W, 3)).astype(np.float32) * (0.82 + 0.14 * lamp[..., None] + 0.06 * near_open[..., None])
        tex = surface(col, 2500, 3000, ang, 60 + int(ang * 10), 0.012)
        rgb = lerp(rgb, tex, m[..., None])
    # çerçevenin girintiye düşürdüğü yumuşak gölge (sağ-üst)
    fsh = rect_mask(fx0 + 14, fy0 - 2, fx1 + 22, fy1 + 10, 10) - rect_mask(fx0, fy0, fx1, fy1)
    rgb = rgb * (1 - 0.16 * np.clip(fsh, 0, 1)[..., None] * rect_mask(*WALL_OPEN)[..., None])

    # --- iç denizlik
    sill_top = [(ox0 - 40, oy1 + 2), (ox1 + 40, oy1 + 2), (ox1 + 70, oy1 + 46), (ox0 - 70, oy1 + 46)]
    m_top = poly_mask(sill_top, 0.6)
    st = lerp(hexc('#d9dadb'), hexc('#f7f7f5'), lamp[..., None])
    rgb = lerp(rgb, surface(st, 1500, 2500, 0.0, 70, 0.01), m_top[..., None])
    m_front = rect_mask(ox0 - 70, oy1 + 46, ox1 + 70, oy1 + 84, 0.5)
    fc = lerp(hexc('#a7aaae'), hexc('#cfd0cf'), lamp[..., None])
    rgb = lerp(rgb, surface(fc, 1200, 2000, 0.0, 72, 0.01), m_front[..., None])
    edge = np.exp(-((YY - (oy1 + 47)) / 1.6) ** 2) * rect_mask(ox0 - 70, oy1, ox1 + 70, oy1 + 60)
    rgb = lerp(rgb, hexc('#ffffff'), (edge * 0.6)[..., None])
    under = np.clip(1 - (YY - (oy1 + 84)) / 46.0, 0, 1) * rect_mask(ox0 - 100, oy1 + 84, ox1 + 100, H, 10)
    rgb = rgb * (1 - 0.22 * under[..., None])

    # --- çerçeve (eski, kat kat boyanmış fildişi ahşap/metal hastane penceresi)
    frame_m = rect_mask(fx0, fy0, fx1, fy1)
    glass_m = np.zeros((H, W), np.float32)
    for p in PANES:
        glass_m = np.maximum(glass_m, rect_mask(*p))
    body = frame_m * (1 - glass_m)
    fl = np.clip(0.3 + 0.85 * lamp + 0.15 * near_open, 0, 1)
    fcol = lerp(hexc('#c9ccd0'), hexc('#f5f5f2'), fl[..., None])   # beyaz boyalı metal çerçeve
    vert_zone = (np.abs(XX - (MULLION[0] + MULLION[1]) / 2) < 30) | (XX < GL[0]) | (XX > GL[2])
    ftex_h = surface(fcol, 2500, 4000, 0.0, 80, 0.011)
    ftex_v = surface(fcol, 2500, 4000, 1.5708, 82, 0.011)
    ftex = np.where(vert_zone[..., None], ftex_v, ftex_h)
    rgb = lerp(rgb, ftex, body[..., None])
    # çerçeve dış pahı: sol-alt kenarlar ışık, sağ-üst kenarlar gölge
    bev = 6
    for (x0, y0, x1, y1, col, amt) in [
        (fx0, fy0, fx1, fy0 + bev, '#9a9ea4', 0.35), (fx1 - bev, fy0, fx1, fy1, '#9a9ea4', 0.3),
        (fx0, fy0, fx0 + bev, fy1, '#f2e7d4', 0.3), (fx0, fy1 - bev, fx1, fy1, '#f2e7d4', 0.25)]:
        mm = rect_mask(x0, y0, x1, y1, 1.0)
        rgb = lerp(rgb, hexc(col), (mm * amt * frame_m)[..., None])
    # her camın çevresinde eğimli çıta (derinlik)
    for (x0, y0, x1, y1) in PANES:
        b = 10
        bead = np.clip(rect_mask(x0 - b, y0 - b, x1 + b, y1 + b) - rect_mask(x0, y0, x1, y1), 0, 1)
        # üst ve sağ çıta gölgede, alt ve sol çıta lambaya bakar
        top_b = bead * (YY < y0) ; right_b = bead * (XX > x1)
        bot_b = bead * (YY > y1) ; left_b = bead * (XX < x0)
        rgb = lerp(rgb, rgb * 0.82, ((top_b + right_b) * 0.9)[..., None])
        rgb = lerp(rgb, np.minimum(rgb * 1.12, 1), ((bot_b + left_b) * 0.8)[..., None])
        # camla birleşen kenarda dış ışığın ince parıltısı
        rim = np.clip(rect_mask(x0 - 2, y0 - 2, x1 + 2, y1 + 2) - rect_mask(x0, y0, x1, y1), 0, 1)
        rgb = lerp(rgb, hexc('#ffffff'), (rim * 0.5)[..., None])
    outer = np.clip(rect_mask(fx0 - 4, fy0 - 4, fx1 + 4, fy1 + 4) - frame_m, 0, 1)
    rgb = lerp(rgb, hexc('#8d9196'), (outer * 0.6)[..., None])
    # eskime: boyada ince çizikler
    r = np.random.default_rng(56)
    cr = np.zeros((H, W), np.float32)
    ys, xs = np.nonzero(body > 0.5)
    for i in r.integers(0, len(xs), 120):
        x, y = xs[i], ys[i]
        horiz = not vert_zone[y, x]
        L = r.uniform(4, 14)
        p2 = (int(x + (L if horiz else r.normal(0, 1))), int(y + (r.normal(0, 1) if horiz else L)))
        cv2.line(cr, (int(x), int(y)), p2, 1.0, 1, cv2.LINE_AA)
    rgb = lerp(rgb, rgb * 0.9, (cr * body * 0.3)[..., None])
    # sade metal pencere kolu (sol kanatta)
    hx, hy = MULLION[0] - 1, (TRANSOM[1] + GL[3]) // 2 - 30
    handle = np.zeros((H, W), np.float32)
    cv2.rectangle(handle, (hx - 7, hy - 22), (hx + 7, hy + 22), 1.0, -1, cv2.LINE_AA)
    cv2.rectangle(handle, (hx - 4, hy - 4), (hx + 4, hy + 62), 1.0, -1, cv2.LINE_AA)
    hsh = cv2.GaussianBlur(np.roll(np.roll(handle, 4, 1), 5, 0), (0, 0), 3)
    rgb = rgb * (1 - 0.35 * hsh[..., None])
    handle = cv2.GaussianBlur(handle, (0, 0), 0.7)
    hc = lerp(hexc('#5e5865'), hexc('#cfc4b6'), np.clip((XX - (hx - 7)) / 14.0, 0, 1)[..., None])
    rgb = lerp(rgb, hc, handle[..., None])

    # --- yarı inik stor perde (hastane odası hissi): çerçevenin üstünde, kumaş, alt çıtası metal
    blind_bottom = GL[1] + 22
    bm = rect_mask(fx0 - 26, fy0 - 18, fx1 + 26, blind_bottom)
    bc = lerp(hexc('#d4d6d8'), hexc('#eeeeec'), lamp[..., None])
    bc = bc * (0.97 + 0.03 * np.sin(XX / 9.0)[..., None])
    # gün ışığı kumaşın arkasından hafif geçer
    bc = lerp(bc, hexc('#f8f9fa'), (np.clip((YY - oy0) / (blind_bottom - oy0), 0, 1) * 0.25)[..., None])
    btex = surface(bc, 1200, 2500, 1.5708, 90, 0.01)
    rgb = lerp(rgb, btex, bm[..., None])
    rail = rect_mask(fx0 - 30, blind_bottom - 10, fx1 + 30, blind_bottom, 0.6)
    railc = lerp(hexc('#9a9ea4'), hexc('#e6e7e8'), np.clip((YY - (blind_bottom - 10)) / 10.0, 0, 1)[..., None] * 0 + np.clip(0.3 + lamp, 0, 1)[..., None])
    rgb = lerp(rgb, railc, rail[..., None])
    bsh = rect_mask(fx0 - 26, blind_bottom, fx1 + 26, blind_bottom + 18, 6) * frame_m
    rgb = rgb * (1 - 0.15 * bsh[..., None])
    # ip / çekme halkası
    cord = np.zeros((H, W), np.float32)
    cv2.line(cord, (fx1 - 60, blind_bottom), (fx1 - 60, blind_bottom + 120), 1.0, 2, cv2.LINE_AA)
    cv2.circle(cord, (fx1 - 60, blind_bottom + 128), 7, 1.0, 2, cv2.LINE_AA)
    cord = cv2.GaussianBlur(cord, (0, 0), 0.6)
    rgb = lerp(rgb, hexc('#b9bcc0'), (cord * 0.8)[..., None])

    # genel vinyet: odanın loşluğu
    rgb, props_front = paint_props(rgb)
    vig = np.sqrt(((XX - 1010) / 1100) ** 2 + ((YY - 480) / 720) ** 2)
    rgb = rgb * (1 - 0.28 * np.clip(vig - 0.55, 0, 1)[..., None])
    rgb = grain(rgb, 0.013, 57)
    glass_vis = glass_m * (1 - bm) * (1 - cord) * (1 - props_front)
    alpha = 1 - glass_vis
    return np.clip(rgb, 0, 1), np.clip(alpha, 0, 1), glass_vis


# ===========================================================================
# 5) CAM - kuşun önündeki çok hafif yansımalar ve toz. Ağır parlama yok.
# ===========================================================================
def paint_glass(glass_m):
    rgb = np.zeros((H, W, 3), np.float32)
    a = np.zeros((H, W), np.float32)
    # odanın iç ışığının cama düşen loş, sıcak yansıması (alt-sol)
    refl = np.exp(-(((XX - 420) / 520) ** 2 + ((YY - 900) / 380) ** 2))
    rgb[:] = hexc('#f2f4f6')
    a += refl * 0.06
    # çapraz yumuşak ışık şeritleri (çok az)
    for cx, wdt, amt in [(760, 60, 0.05), (850, 22, 0.04), (1380, 80, 0.035)]:
        band = np.exp(-(((XX - cx) - (YY - 500) * 0.45) / wdt) ** 2)
        a += band * amt
        rgb = lerp(rgb, hexc('#e6dcea'), (band * 0.6)[..., None])
    # toz ve kurumuş yağmur izi: camın alt kısmında
    dust = np.clip(smooth_noise(H, W, 26, 4, 61) - 0.55, 0, 1) * 1.6
    low = np.clip((YY - 500) / 300.0, 0, 1)
    a += dust * 0.07 * (0.4 + 0.6 * low)
    r = np.random.default_rng(62)
    drips = np.zeros((H, W), np.float32)
    for _ in range(26):
        x = r.uniform(GL[0], GL[2]); y = r.uniform(TRANSOM[1], GL[3] - 40)
        L = r.uniform(20, 90)
        cv2.line(drips, (int(x), int(y)), (int(x + r.normal(0, 3)), int(y + L)), 1.0, 1, cv2.LINE_AA)
        cv2.circle(drips, (int(x), int(y + L)), 2, 1.0, -1, cv2.LINE_AA)
    drips = cv2.GaussianBlur(drips, (0, 0), 0.9)
    a += drips * 0.10
    rgb = lerp(rgb, hexc('#d8cfd6'), np.clip(dust + drips, 0, 1)[..., None] * 0.7)
    # kenarlara yakın camda hafif koyulaşma/yeşilimsi kenar tonu yok - yalnız çok hafif mor tül
    a += 0.025
    rgb = lerp(rgb, hexc('#8c7a96'), 0.0)
    a = np.clip(a, 0, 0.22) * glass_m
    return np.clip(rgb, 0, 1), a


def save_rgba(path, rgb, a):
    out = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
    out = (out * 255 + 0.5).astype(np.uint8)
    cv2.imwrite(path, cv2.cvtColor(out, cv2.COLOR_RGBA2BGRA))


def over(dst, rgb, a):
    return dst * (1 - a[..., None]) + rgb * a[..., None]


def main():
    out_dir = sys.argv[1]
    prev = sys.argv[2] if len(sys.argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    sky = paint_sky(); print('sky')
    drgb, da = paint_distant(); print('distant')
    srgb, sa = paint_sill(); print('sill')
    frgb, fa, glass_m = paint_frame(); print('frame')
    grgb, ga = paint_glass(glass_m); print('glass')
    save_rgba(os.path.join(out_dir, 'HB_Sky.png'), sky, np.ones((H, W), np.float32))
    save_rgba(os.path.join(out_dir, 'HB_Distant.png'), drgb, da)
    save_rgba(os.path.join(out_dir, 'HB_MarbleSill.png'), srgb, sa)
    save_rgba(os.path.join(out_dir, 'HB_Glass.png'), grgb, ga)
    save_rgba(os.path.join(out_dir, 'HB_Frame.png'), frgb, fa)
    layout = {
        'image': [W, H], 'ppu': 100,
        'glass': list(GL), 'panes': [list(p) for p in PANES], 'frame': list(FRAME),
        'sill_far_y': SILL_FAR, 'sill_near_y': SILL_NEAR, 'landing_px': list(LANDING), 'horizon_y': HORIZON,
    }
    with open(os.path.join(out_dir, 'HB_Layout.json'), 'w') as f:
        json.dump(layout, f, indent=2)
    if prev:
        c = sky
        c = over(c, drgb, da)
        c = over(c, srgb, sa)
        c = over(c, grgb, ga)
        c = over(c, frgb, fa)
        cv2.imwrite(prev, cv2.cvtColor((np.clip(c, 0, 1) * 255).astype(np.uint8), cv2.COLOR_RGB2BGR))
    print('ok')


if __name__ == '__main__':
    main()
