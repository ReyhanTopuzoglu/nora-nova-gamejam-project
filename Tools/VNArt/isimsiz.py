"""Fanusların Ülkesi'ndeki adsız karakterin sayfasını keser. Kullanım: python isimsiz.py <boş> <çıktı: Assets/NoraVN/Art>"""
from hazirla import *
A = rd(UP + 'Nora-vn-cikti/Gelen-gorseller/yasli_bilge_karakter_sayfasi.jpeg'); bg = np.median(A[:20].reshape(-1, 3), axis=0)
alt = A[925:]; alt[(alt.min(axis=2) > 158) & (alt.max(axis=2).astype(int) - alt.min(axis=2) < 45)] = bg      # yerdeki lila gölge
GLOBE = [(0, 0, .3, .2)]
P = {'On': ((572, 20, 1060, 1000), GLOBE), 'Yan': ((50, 20, 560, 1000), GLOBE), 'Arka': ((1045, 20, 1525, 1000), ())}
for n, (bx, kb) in P.items(): a = cut(A, bx, 12, pocket=10, keepbox=kb, minpart=.05, shrink=1); save(a, 'Characters', f'CH_Isimsiz_{n}.png'); print(n, a.shape)
a = Image.open(os.path.join(OUT, 'Characters', 'CH_Isimsiz_On.png')); save(a.crop((112, 0, 362, 250)).resize((512, 512), Image.LANCZOS), 'Portraits', 'PR_Isimsiz_Normal.png')
