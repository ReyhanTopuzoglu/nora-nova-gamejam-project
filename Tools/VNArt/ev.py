"""Ev bölümü: koridor arka planı, anahtarsız küçük yama (yalnızca anahtar alınınca üstüne gelir), anahtar simgesi, tablo. Kullanım: python ev.py x <Assets/NoraVN/Art>"""
from hazirla import *
G = UP + 'Nora-vn-cikti/Gelen-gorseller/'
k = cover(G + 'ev_koridor.png'); save(k, 'Backgrounds', 'BG_EvKoridor.png'); a = np.array(k); s = 1920 / 1672
x0, y0, x1, y1 = [int(v * s) for v in (90, 318, 168, 460)]; p = a[y0:y1, x0:x1].copy(); h, w = p.shape[:2]
def mask(*el):
    m = np.zeros((h, w), np.uint8)
    for (cx, cy, rx, ry) in el: cv2.ellipse(m, (int(cx * s) - x0, int(cy * s) - y0), (int(rx * s), int(ry * s)), 0, 0, 360, 255, -1)
    return m
# askı tahtasındaki halka: küçük onarım; duvar: anahtarı ve gölgesini hemen alttaki sıvayla ört
ust = mask((128, 350, 17, 15)); ust[:int(337 * s) - y0] = 0; alt = mask((124, 372, 19, 20), (125, 405, 17, 42)); alt[:int(358 * s) - y0] = 0
d = int(112 * s); kay = a[y0 + d:y1 + d, x0:x1].copy(); ys, xs = np.where(alt > 0); q = cv2.inpaint(p, ust, 4, cv2.INPAINT_TELEA)
hal = (cv2.dilate(alt, np.ones((9, 9), np.uint8)) > 0) & (alt == 0) & (np.arange(h)[:, None] > int(395 * s) - y0); fark = np.median(p[hal].astype(float), axis=0) - np.median(kay[hal].astype(float), axis=0)
yum = cv2.GaussianBlur(alt, (0, 0), 2)[..., None] / 255.; yum = np.maximum(yum, (alt > 0)[..., None] * 1.); q = (q * (1 - yum) + np.clip(kay + fark, 0, 255) * yum).astype(np.uint8)
m = cv2.max(ust, alt); al = cv2.GaussianBlur(cv2.dilate(m, np.ones((5, 5), np.uint8)), (0, 0), 1.5)
save(np.dstack([q, al]), 'Cards', 'CARD_EvKoridor_Anahtarsiz.png'); print('yama', x0, y0, w, h)
save(k.crop((int(76 * s), int(333 * s), int(180 * s), int(437 * s))).resize((256, 256), Image.LANCZOS), 'Cards', 'CARD_Anahtar.png')
t = Image.open(G + 'tablo.png').convert('RGB'); t = t.crop((1, 1, t.width - 2, t.height - 1)); save(t.resize((t.width * 3, t.height * 3), Image.LANCZOS), 'Cards', 'CARD_Tablo.png'); print('tablo', t.size)
c = Image.fromarray(a).convert('RGBA'); r = Image.fromarray(np.dstack([q, al])); c.paste(r, (x0, y0), r); c.crop((20, 220, 320, 560)).resize((900, 1020)).convert('RGB').save('C:/Users/busra/AppData/Local/Temp/claude/s/685451826175/scratchpad/yama.png')

# çatı katındaki saatin yakın görüntüsü: diyalog kutusu yerdeki saati örttüğü için kart olarak gösterilir
c = Image.open(G + 'cati_kati.png').convert('RGB').crop((626, 660, 1045, 940)); save(c.resize((c.width * 2, c.height * 2), Image.LANCZOS), 'Cards', 'CARD_CatiKatiSaat.png')
