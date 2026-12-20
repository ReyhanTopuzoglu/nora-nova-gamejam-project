"""Eski evdeki yapboz tablosu: 2B yapboz kartı, 3B evdeki doku ve oda arka planındaki çerçevenin içi.
Kullanım: python Tools/VNArt/tablo.py <kaynak görsel> [çıktı kökü, boşsa Assets]. Görsel değişirse yalnızca bu yeniden çalıştırılır."""
import sys
from PIL import Image, ImageEnhance, ImageFilter, ImageChops
s=Image.open(sys.argv[1]).convert('RGB'); K=sys.argv[2] if len(sys.argv)>2 else 'Assets'
Y='../Nora-vn-cikti/Yedek-2026-12-20-tablo-oncesi/BG_TabloOdasi.png'   # eski tablolu temiz arka plan
def kirp(oran,dikey=.5):
    w,h=s.size
    if w/h>oran: n=h*oran; x=(w-n)*.56; return (x,0,x+n,h)      # figürler hafif sağda
    n=w/oran; y=(h-n)*dikey; return (0,y,w,y+n)
def al(b,o,dikey=.5): return s.resize(b,Image.LANCZOS,box=kirp(o,dikey))
k=al((1035,1716),1035/1716).filter(ImageFilter.UnsharpMask(2,60,2)); k.save(K+'/NoraVN/Art/Cards/CARD_Tablo.png')
k.resize((1024,1024),Image.LANCZOS).save(K+'/TerkEv/Art/Ev/E_Tablo.png')      # 3B çerçeve dokuyu kendi oranına geri çeker
bg=Image.open(Y).convert('RGB'); x0,y0,x1,y1=861,303,1099,612; w,h=x1-x0,y1-y0
t=al((w,h),w/h,.15); t=ImageChops.multiply(ImageEnhance.Color(t).enhance(.75),Image.new('RGB',(w,h),(205,150,105)))   # odanın sıcak, loş ışığı
g=Image.new('L',(w,h),0); g.paste(255,(5,6,w-3,h-3)); g=g.filter(ImageFilter.GaussianBlur(4)).point(lambda v:int(110+v*145/255))
t=ImageChops.multiply(t,Image.merge('RGB',(g,g,g))); bg.paste(t,(x0,y0)); bg.save(K+'/NoraVN/Art/Backgrounds/BG_TabloOdasi.png')
print('tablo hazır')
