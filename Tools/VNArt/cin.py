"""Köprü cininin karakter sayfasını keser. Kullanım: python cin.py x <Assets/NoraVN/Art>"""
from hazirla import *
A = rd(UP + 'Nora-vn-cikti/Gelen-gorseller/kopru_cini_karakter_sayfasi.jpg')
def kes(bx, tol, cep=(), parca=.05):
    """Koyu lacivert kıyafet lacivert zeminde durduğu için zemin, satır satır kenar renginden hesaplanır; sınır GrabCut ile bulunur."""
    x0, y0, x1, y1 = bx; a = A[y0:y1, x0:x1].copy(); h, w = a.shape[:2]; sol, sag = [np.median(q.astype(float), axis=1) for q in (a[:, :5], a[:, -5:])]; kn = np.where((np.abs(sol - sag).max(axis=1) < 6)[:, None], (sol + sag) / 2, np.nan); yy = np.arange(h); ok = ~np.isnan(kn[:, 0])
    md = np.stack([np.interp(yy, yy[ok], kn[ok, c]) for c in range(3)], 1); uz = np.array([np.median(md[max(0, q - 120):q + 121], axis=0) for q in range(h)]); ok &= np.abs(md - uz).max(axis=1) < 7
    z = np.stack([np.interp(yy, yy[ok], kn[ok, c]) for c in range(3)], 1); z = cv2.GaussianBlur(z[:, None], (1, 41), 0)
    d = np.abs(a - z).max(axis=2); d = cv2.GaussianBlur(d.astype(np.float32), (0, 0), .8); near = (d < tol).astype(np.uint8)
    n, lab = cv2.connectedComponents(near, connectivity=4); ed = set(np.unique(np.concatenate([lab[0], lab[:, 0], lab[:, -1], lab[-1]]))) - {0}; cnt = np.bincount(lab.ravel())
    for (a0, b0, a1, b1) in cep:      # halkanın içi gibi kapalı kalmış zemin
        for i in set(np.unique(lab[b0 - y0:b1 - y0, a0 - x0:a1 - x0])) - {0}:
            if cnt[i] > 40: ys, xs = np.where(lab == i); (a0 <= xs.mean() + x0 <= a1 and b0 <= ys.mean() + y0 <= b1) and ed.add(i)
    fg = (~np.isin(lab, list(ed)))
    fg = cv2.morphologyEx(fg.astype(np.uint8), cv2.MORPH_OPEN, np.ones((2, 2), np.uint8)); n, lab, st, _ = cv2.connectedComponentsWithStats(fg, connectivity=8); big = st[1:, 4].max(); fg = np.isin(lab, [i for i in range(1, n) if st[i, 4] > big * parca]).astype(np.uint8)
    al = np.clip((cv2.GaussianBlur(fg.astype(np.float32), (0, 0), .8) - .35) / .6, 0, 1); ys, xs = np.where(al > .02); o = np.dstack([a, (al * 255).astype(np.uint8)]); return o[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
CEP = ((36, 150, 404, 400), (40, 760, 150, 960), (190, 1200, 260, 1383))
v = Image.fromarray(kes((19, 24, 430, 1383), 15, CEP)); save(v, 'Characters', 'CH_KopruBekcisi_On.png'); print(v.size)
YUZ = {'Normal': (135, 212, 365, 442), 'Mutlu': (420, 690, 610, 880), 'Saskin': (583, 690, 773, 880), 'Uzgun': (806, 694, 1000, 888)}
for n, (a0, b0, a1, b1) in YUZ.items(): save(Image.fromarray(A[b0:b1, a0:a1]).resize((512, 512), Image.LANCZOS), 'Portraits', f'PR_KopruBekcisi_{n}.png')
z = Image.new('RGB', (1500, 1400), (205, 160, 190)); z.paste(v, (10, 10), v); z.paste(v.crop((0, 0, 411, 420)).resize((822, 840)), (450, 10), v.crop((0, 0, 411, 420)).resize((822, 840)))
for i, n in enumerate(YUZ): z.paste(Image.open(os.path.join(OUT, 'Portraits', f'PR_KopruBekcisi_{n}.png')).resize((250, 250)), (440 + i * 262, 900))
z.save('C:/Users/busra/AppData/Local/Temp/claude/s/685451826175/scratchpad/cin.png')
