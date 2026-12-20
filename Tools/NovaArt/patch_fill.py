# Örnek tabanlı (yama) doldurma: baloncuk disklerinin içini, hemen çevresindeki gerçek
# görsel parçalarıyla (gökyüzü, bulut, gövde, taş) dışarıdan içeri doğru doldurur.
# Difüzyonun aksine bulanık leke bırakmaz; dokuyu ve fırça izini korur.
import numpy as np


def box_sum(a, k):
    """k x k kutu toplamı (aynı boyut, kenarlar sıfır dolgulu)."""
    h = k // 2
    p = np.pad(a, h)
    c = p.cumsum(0).cumsum(1)
    c = np.pad(c, ((1, 0), (1, 0)))
    return c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]


def fill(img, unknown, region_boxes, P=9, stride=2, seed=1):
    img = img.copy()
    known = ~unknown
    orig_known = known.copy()
    H, W, _ = img.shape
    h = P // 2
    rng = np.random.default_rng(seed)
    for (x0, y0, x1, y1, sx0, sy0, sx1, sy1) in region_boxes:
        # kaynak yamalar: tamamı başlangıçta bilinen
        sk = orig_known[sy0:sy1, sx0:sx1].astype(np.float32)
        full = box_sum(sk, P) >= P * P - 0.5
        ys, xs = np.nonzero(full)
        sel = ((ys % stride) == 0) & ((xs % stride) == 0)
        ys, xs = ys[sel] + sy0, xs[sel] + sx0
        ok = (ys >= h) & (ys < H - h) & (xs >= h) & (xs < W - h)
        ys, xs = ys[ok], xs[ok]
        if len(ys) == 0:
            continue
        if len(ys) > 6000:
            k = rng.choice(len(ys), 6000, replace=False); ys, xs = ys[k], xs[k]
        off = np.arange(-h, h + 1)
        cand = img[ys[:, None, None] + off[None, :, None], xs[:, None, None] + off[None, None, :]]  # N,P,P,3
        candf = cand.reshape(len(ys), -1)
        it = 0
        while True:
            sub = known[y0:y1, x0:x1]
            unk = ~sub
            if not unk.any():
                break
            cnt = box_sum(sub.astype(np.float32), P)
            front = unk & (box_sum(sub.astype(np.float32), 3) > 0)
            if not front.any():
                break
            score = np.where(front, cnt, -1)
            fy, fx = np.unravel_index(np.argmax(score), score.shape)
            cy, cx = fy + y0, fx + x0
            cy = min(max(cy, h), H - h - 1); cx = min(max(cx, h), W - h - 1)
            tgt = img[cy - h:cy + h + 1, cx - h:cx + h + 1]
            m = known[cy - h:cy + h + 1, cx - h:cx + h + 1]
            mf = np.repeat(m[..., None], 3, 2).reshape(-1)
            diff = (candf - tgt.reshape(-1)[None]) * mf[None]
            ssd = (diff * diff).sum(1)
            # yakın kaynakları hafifçe tercih et (perspektif ve ışık uyumu)
            ssd = ssd + 0.00002 * ((ys - cy) ** 2 + (xs - cx) ** 2)
            b = int(np.argmin(ssd))
            src = cand[b]
            put = ~m
            region = img[cy - h:cy + h + 1, cx - h:cx + h + 1]
            region[put] = src[put]
            known[cy - h:cy + h + 1, cx - h:cx + h + 1] = True
            it += 1
            if it > 200000:
                break
    return img
