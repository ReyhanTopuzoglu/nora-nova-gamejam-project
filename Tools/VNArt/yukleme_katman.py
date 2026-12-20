"""Yükleme görselini 16:9 ekrana uydurur: renk geçişi, saat yayları ve köşe süsleri aynı boyda kenarlarına göre yerleşir; ibre, toz ve yıldız ayrı parça olur."""
import numpy as np
from PIL import Image
k=Image.open('Tools/VNArt/yukleme/kaynak.png').convert('RGB');W0,H0=k.size;s=1920/W0
k=k.resize((1920,round(H0*s)),Image.LANCZOS);a=np.asarray(k).astype(float);H,W=a.shape[:2];q=W/1754
# renk geçişi: şekilsiz sütunlardan düzgün eğri
y=np.arange(H);sut=a[:,int(960*q):int(1090*q)].mean(1);ok=(y<585*q)|(y>665*q);P=[np.polyfit(y[ok]/H,sut[ok,c],4) for c in range(3)];zem=lambda yy:np.stack([np.polyval(p,yy) for p in P],-1)
bg=zem(y/H)[:,None,:];A=Image.fromarray(np.broadcast_to(np.clip(zem(np.arange(1080)/1080)[:,None,:],0,255),(1080,1920,3)).astype('uint8'))
def katman(x0,y0,x1,y1,yon):
    x0,y0,x1,y1=[round(v*q) for v in(x0,y0,x1,y1)];r=a[y0:y1,x0:x1];d=(r-bg[y0:y1])[...,0];d=-d if yon<0 else d;al=np.clip((d-7)/14,0,1);return Image.fromarray(np.dstack([r,al*255]).astype('uint8')),x0,y0
def yap(x0,y0,x1,y1,yon,alt):
    im,x,yy=katman(x0,y0,x1,y1,yon);Y=yy+(1080-H if alt else 0);b=A.convert('RGBA');b.alpha_composite(im,(x,Y));A.paste(b.convert('RGB'))
yap(0,0,725,480,1,False);yap(1385,0,1754,380,1,False);yap(0,860,370,1240,1,True);yap(1100,700,1754,1240,1,True)
im,x,yy=katman(20,40,725,480,-1);m=np.asarray(im).copy();m[int(185*q):int(380*q),int(300*q):int(480*q),3]=0;b=A.convert('RGBA');b.alpha_composite(Image.fromarray(m),(x,yy));A=b.convert('RGB')
U='Assets/NoraVN/Art/UI/UI_Yukleme_';A.save('Assets/NoraVN/Art/Backgrounds/BG_Yukleme.png')
ib,x,yy=katman(330,222,466,420,-1);ib.save(U+'Ibre.png');print('ibre',ib.size,'sol üst',x,yy,'göbek',((376-330)*q,(378-222)*q))
# toz ve yıldız: krem rengi
for ad,(x0,y0,x1,y1) in dict(Toz=(655,522,703,565),Yildiz=(618,538,642,560)).items():
    r=Image.open('Tools/VNArt/yukleme/kaynak.png').convert('RGB').crop((x0*2,y0*2,x1*2,y1*2));p=np.asarray(r).astype(float);al=np.clip((p[...,0]-190)/45,0,1);p[:]=(255,236,207);Image.fromarray(np.dstack([p,al*255]).astype('uint8')).save(U+ad+'.png')
z=A.convert('RGBA');f=Image.open('Assets/NoraVN/Art/UI/UI_Kosu.png').crop((2500,0,3000,585)).resize((274,320));z.alpha_composite(ib,(x,yy));z.alpha_composite(f,(850,230));z.convert('RGB').save('../Nora-vn-cikti/yukleme_taslak.jpg')
