# Play Mode ilk karesini (1920x1080) orijinal görselle karşılaştırır. Su efektlerinin olduğu küçük bölge hariç tutulur.
import sys
import numpy as np
from PIL import Image
shot = Image.open(sys.argv[1]).convert('RGB')
ref = Image.open(sys.argv[2]).convert('RGB')
H = 1080; s = H / ref.height; w = round(ref.width * s)
x0 = (1920 - w) // 2
a = np.asarray(shot.crop((x0, 0, x0 + w, H))).astype(np.float32)
b = np.asarray(ref.resize((w, H), Image.BILINEAR)).astype(np.float32)
m = np.ones((H, w), bool)
def ex(x0p, y0p, x1p, y1p):
    m[int(y0p * s):int(y1p * s) + 1, int(x0p * s):int(x1p * s) + 1] = False
ex(740, 820, 790, 990)     # akış + halka + köpük
ex(690, 975, 735, 1110)    # taşma akıntısı ve damla
d = np.abs(a - b).max(2)[m]
print('İlk kare – orijinal: ortalama fark %.2f/255, %%99: %.1f/255, %%99.9: %.1f/255, >24/255 olan piksel oranı %.3f%%' % (d.mean(), np.percentile(d, 99), np.percentile(d, 99.9), (d > 24).mean() * 100))
