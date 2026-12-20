from hazirla import *
N = rd(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'Nora_pozlar_3508.jpg')); k = 3508 / 1600
def b(x0, y0, x1, y1): return tuple(int(v * k) for v in (x0, y0, x1, y1))
R = {}
R['Nora_On'] = cut(N, b(584, 45, 800, 772), 14, pocket=3, keepbox=[(.2,.1,.75,.22)])
R['Nora_Yan'] = cut(N, b(412, 50, 590, 758), 14, pocket=3)
R['Nora_Pelerin_On'] = cut(N, b(806, 42, 1112, 768), 14, pocket=3, keepbox=[(.2,.1,.75,.22)])
R['Nora_Pelerin_Yan'] = cut(N, b(1084, 42, 1304, 750), 14, pocket=3)
V = rd(src('1997dccc'))
R['Nova_On'] = cut(V, (215, 180, 396, 702), 14, up=2, pocket=5, keepbox=[(.2,.25,.8,.45)], shrink=2)
R['Nova_Yan'] = cut(V, (398, 182, 530, 702), 14, up=2, pocket=5, keepbox=[(.2,.25,.8,.45)], shrink=2)
A = rd(src('e309a8f5')); B = rd(src('c4eb4483'))
R['Anne_On'] = cut(A, (12, 40, 460, 1515), 9, disla=[(408,640),(378,700),(385,800),(402,1022),(421,1130),(461,1285),(470,1285),(470,640)], pocket=7, keepbox=[(0,.4,1,.9)], minpart=.3, shrink=1)
R['Baba_On'] = cut(B, (14, 2, 400, 1280), 14, pocket=12, minpart=.3, shrink=1)
for n, a in R.items(): save(a, 'Characters', f'CH_{n}.png'); print(n, a.shape)
E = rd(src('3b60bd9d'))
cells = {'Nora': [('Normal', (0, 15, 228, 247)), ('Mutlu', (230, 15, 446, 247)), ('Uzgun', (440, 30, 644, 247)), ('Saskin', (0, 250, 226, 524)), ('Kizgin', (240, 275, 446, 524)), ('Endiseli', (438, 275, 644, 520))],
         'Nova': [('Normal', (15, 580, 238, 864)), ('Yan', (235, 590, 446, 862)), ('Mutlu', (446, 590, 644, 850)), ('Saskin', (45, 880, 264, 1172)), ('Dusunceli', (240, 885, 446, 1160)), ('Kizgin', (446, 880, 640, 1160))]}
for c, L in cells.items():
    for e, bx in L:
        a = cut(E, bx, 12, up=2, pocket=7, keepbox=[(0,.62,1,1)], minpart=.2, shrink=2); save(a, 'Portraits', f'PR_{c}_{e}.png'); print(c, e, a.shape)
