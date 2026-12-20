# Köprü Cini'nin boydan görselinin gülümseyen hâli: "Mutlu" portresindeki göz, kaş ve ağız boydan görselin yüzüne aynı açıyla oturtulur.
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
K=1.5; A='Assets/NoraVN/Art/'
b=Image.open(A+'Characters/CH_KopruBekcisi_On.png').convert('RGBA'); W,H=round(b.width*K),round(b.height*K)
n=b.resize((W,H),Image.LANCZOS); p=Image.open(A+'Portraits/PR_KopruBekcisi_Mutlu.png').convert('RGB')
# eşleşen noktalar: sol göz, sağ göz, ağız (portre 512 px; gövde özgün px)
P=np.array([[216,345],[341,332],[281,405]],float); B=np.array([[605/3,950/3],[765/3,926/3],[697/3,1030/3]])*K
M=np.linalg.lstsq(np.c_[B,np.ones(3)],P,rcond=None)[0].T
# benzerlik dönüşümü (eğme yok)
zb=B[:,0]+1j*B[:,1]; zp=P[:,0]+1j*P[:,1]; a=((zp-zp.mean())*np.conj(zb-zb.mean())).sum()/(abs(zb-zb.mean())**2).sum(); c=zp.mean()-a*zb.mean()
q=p.transform((W,H),Image.AFFINE,(a.real,-a.imag,c.real,a.imag,a.real,c.imag),Image.BICUBIC)
m=Image.new('L',(W,H),0); poly=[(520,835),(600,800),(690,830),(770,810),(800,860),(815,905),(808,960),(780,1010),(745,1055),(690,1078),(620,1062),(560,1030),(505,975),(495,900)]
ImageDraw.Draw(m).polygon([(x/3*K,y/3*K) for x,y in poly],fill=255); m=m.filter(ImageFilter.GaussianBlur(5))
nr=np.asarray(n.convert('RGB')).astype(float); qr=np.asarray(q).astype(float); al=np.asarray(n)[...,3]; mm=np.asarray(m)/255.
ten=lambda r:(r[...,2]>195)&(r[...,0]>120)&(r[...,0]<190)
ring=(mm>.05)&(mm<.6)&(al>250); d=nr[ring&ten(nr)].mean(0)-qr[ring&ten(qr)].mean(0); print('ton farkı',d)
o=nr*(1-mm[...,None])+np.clip(qr+d,0,255)*mm[...,None]
Image.fromarray(np.dstack([o,al]).astype('uint8')).save(A+'Characters/CH_KopruBekcisi_Gulumser.png'); n.save('../Nora-vn-cikti/cin_normal.png')
s=Image.fromarray(np.dstack([o,al]).astype('uint8')); z=Image.new('RGB',(1760,1035),(120,100,140))
for i,x in enumerate((n,s)):
    t=x.crop((0,0,W,690)).resize((880,1035),3); z.paste(t,(880*i,0),t)
z.save('../Nora-vn-cikti/cin_yuz.jpg')
