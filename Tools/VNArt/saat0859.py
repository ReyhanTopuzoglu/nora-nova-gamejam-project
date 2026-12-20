"""Çatı katındaki cep saatine 08:59'da durmuş akrep ve yelkovan çizer; saatsiz zemin ve elde tutulan saat kartını üretir.
Temiz kaynaktan başlar, yeniden çalıştırılabilir. ev.py, arayuz.py veya dusus.py'den sonra çalıştırılmalı. Kullanım: python saat0859.py x <Assets/NoraVN/Art>"""
from hazirla import *
from PIL import ImageFilter
G = UP + 'Nora-vn-cikti/Gelen-gorseller/cati_kati.png'; ART = sys.argv[2]
MERKEZ = np.array([907., 927.5]); SAG = np.array([46.2, -.5]); UST = np.array([6.2, -23.])   # 1920x1080'de: kadranın ortası, 3 ve 12 yönleri (çizgilerin yarıçapı)
def ibreler(im, k, ox=0, oy=0):
    """im: RGB; k: 1920'lik görsele göre büyütme; ox, oy: kırpmanın sol üstü"""
    S = 8 if k < 2 else 4; w, h = im.size; kat = Image.new('L', (w * S, h * S)); go = Image.new('L', (w * S, h * S)); d, g = ImageDraw.Draw(kat), ImageDraw.Draw(go)
    def nokta(r, yan, aci, kay=(0, 0)):
        a = np.radians(aci); p = MERKEZ + (r * np.sin(a) + yan * np.cos(a)) * SAG + (r * np.cos(a) - yan * np.sin(a)) * UST + kay; return tuple((p - (ox, oy)) * k * S)
    for aci, boy, en in ((269.5, .52, .062), (354, .93, .042)):
        s = [(-.16, -en * .6), (-.16, en * .6), (boy * .72, en), (boy, 0), (boy * .72, -en)]
        d.polygon([nokta(r, y, aci) for r, y in s], 255); g.polygon([nokta(r, y, aci, (.9, 1.1)) for r, y in s], 255)
    d.polygon([nokta(.095, 0, t) for t in range(0, 360, 8)], 255)
    f = lambda m, b: np.asarray(m.resize((w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(b)), float)[..., None] / 255
    a = np.asarray(im, float); m = f(go, .8 * k) * .45; a = a * (1 - m) + np.array([60, 32, 12]) * m; m = f(kat, .28 * k) * .95; a = a * (1 - m) + np.array([34, 19, 11]) * m
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
k = cover(G); bg = ibreler(k, 1); save(bg, 'Backgrounds', 'BG_CatiKati.png')
c = Image.open(G).convert('RGB'); s = 1920 / c.width; print(c.size, k.size); c = c.crop((626, 660, 1045, 940)); c = c.resize((c.width * 2, c.height * 2), Image.LANCZOS); oy = (c.height * 0 + 660 * s) - (Image.open(G).height * s - 1080) / 2
save(ibreler(c, 2 / s, 626 * s, oy), 'Cards', 'CARD_CatiKatiSaat.png')
p = k.crop((700, 780, 1180, 1060)); p = p.resize((1440, 840), Image.LANCZOS); al = Image.open(ART + '/Cards/DUSUS_Saat.png').getchannel('A'); sa = ibreler(p, 3, 700, 780); sa.putalpha(al); save(sa, 'Cards', 'DUSUS_Saat.png')
z = Image.open(ART + '/Cards/DUSUS_Zemin.png'); b = k.convert('RGBA'); b.alpha_composite(z, (700, 780)); save(b.convert('RGB'), 'Backgrounds', 'BG_CatiKatiSaatsiz.png')
f = b.convert('RGB').crop((500, 300, 1400, 901)).resize((838, 560)).filter(ImageFilter.GaussianBlur(14)).point(lambda v: int(v * .5)).convert('RGBA')
w = sa.crop((270, 40, 1000, 630)); w = w.resize((int(w.width * .9), int(w.height * .9)), Image.LANCZOS); f.alpha_composite(w, ((838 - w.width) // 2, (560 - w.height) // 2)); save(f.convert('RGB'), 'Cards', 'CARD_SaatElde.png')
