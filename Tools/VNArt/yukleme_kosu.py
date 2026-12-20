"""Büşra'nın yükleme görselindeki tek kare çocuktan koşu döngüsü: kol, baldır, ayakkabı ve baş görselden kesilir, eklemlerden döndürülür; yalnızca şort paçası ve kolun arkasında kalan yer aynı renklerle tamamlanır."""
import numpy as np, sys
from PIL import Image, ImageDraw
from collections import deque
k=Image.open('Tools/VNArt/yukleme/kaynak.png').convert('RGB').crop((1440,660,1840,1180));g=np.asarray(k).astype(int)
# zemin: kenardan mavi taşma
mavi=(g[...,2]>215)&(g[...,2]-g[...,0]>60);H,W=mavi.shape;dis=np.zeros((H,W),bool);q=deque()
for x in range(W):q+=[(0,x),(H-1,x)]
for y in range(H):q+=[(y,0),(y,W-1)]
q+=[(1200//4,690//4),(1300//4,625//4),(1300//4,1012//4),(1027//4,790//4)]
while q:
    y,x=q.popleft()
    if 0<=y<H and 0<=x<W and mavi[y,x] and not dis[y,x]:
        dis[y,x]=True;q+=[(y+1,x),(y-1,x),(y,x+1),(y,x-1)]
S=4;kiz=k.resize((W*S,H*S),Image.BICUBIC).convert('RGBA');al=Image.fromarray(((~dis)*255).astype('uint8')).resize((W*S,H*S),Image.BICUBIC).point(lambda v:0 if v<150 else min(255,int((v-150)*2.5)));kiz.putalpha(al)
CI=(27,27,28);SORT=(75,83,112);GOM=(240,215,190);DK=(58,66,94)
def kes(*p):
    m=Image.new('L',kiz.size,0);ImageDraw.Draw(m).polygon(p,fill=255);o=kiz.copy();o.putalpha(Image.fromarray(np.minimum(np.asarray(m),np.asarray(al))));return o
bas=kes((0,0),(1600,0),(1600,900),(1290,1006),(1064,1006),(1050,1000),(950,1014),(745,1022),(745,1030),(655,1048),(300,1070),(0,900))
arkakol=kes((742,1032),(858,1046),(826,1082),(815,1105),(785,1130),(782,1158),(715,1222),(645,1222),(612,1262),(612,1342),(594,1388),(430,1400),(430,1200),(630,1045))
onkol=kes((912,1160),(950,1130),(1000,1085),(1004,1064),(1074,1066),(1100,1090),(1150,1160),(1200,1240),(1300,1110),(1470,1110),(1470,1280),(1300,1420),(1160,1420),(1080,1340),(1050,1345),(1010,1308),(912,1290))
baldir=kes((332,1640),(395,1600),(540,1594),(560,1640),(600,1660),(655,1745),(620,1782),(340,1782))
ayak=kes((90,1540),(340,1540),(395,1606),(350,1650),(354,1790),(250,1860),(230,1930),(90,1930))
govde=kes((740,1262),(745,1225),(775,1185),(802,1150),(835,1078),(868,1046),(860,1004),(1072,1004),(1076,1100),(1034,1330),(1014,1500),(1030,1530),(1000,1600),(800,1625),(600,1600),(560,1530),(590,1440),(590,1360),(640,1320),(690,1270))
d=ImageDraw.Draw(govde);d.polygon([(1000,1070),(1068,1070),(1056,1180),(1028,1325),(905,1300),(912,1165),(950,1130)],fill=GOM+(255,));d.polygon([(905,1285),(1030,1300),(1026,1345),(900,1335)],fill=SORT+(255,));d.line([(1068,1060),(1056,1180),(1028,1325),(1016,1500)],fill=CI+(255,),width=12);d.line([(915,1160),(905,1290),(1026,1318)],fill=CI+(255,),width=10)
d.rectangle([864,985,1062,1040],fill=(199,151,134,255))
from PIL import ImageFilter
# kesilen kenarlara (bel altı ve sırt) çevre çizgisi
ga=govde.getchannel('A').point(lambda v:255 if v>128 else 0);gb=np.asarray(ga.filter(ImageFilter.MaxFilter(21))).copy();gb[1275:1490]=0;gb[:1275,875:]=0;gb[:1046]=0
cz=Image.new('RGBA',govde.size,CI+(255,));cz.putalpha(Image.fromarray(gb).filter(ImageFilter.GaussianBlur(1.5)));cz.alpha_composite(govde);govde=cz
CW,CH,OX,OY=2000,2340,200,120     # tuval ve kaynağın tuvaldeki yeri
def koy(im,piv,ac,yer,koyu=1.0):
    """im'i piv etrafında ac derece (saat yönü +) döndürüp piv'i tuvalde yer'e getirir."""
    r=np.deg2rad(ac);c,s=np.cos(r),np.sin(r);o=im.transform((CW,CH),Image.AFFINE,(c,s,piv[0]-c*yer[0]-s*yer[1],-s,c,piv[1]+s*yer[0]-c*yer[1]),Image.BICUBIC)
    if koyu<1:a=np.asarray(o).astype(float);a[...,:3]*=koyu;o=Image.fromarray(a.astype('uint8'))
    return o
def rot(v,ac):r=np.deg2rad(ac);return np.array([v[0]*np.cos(r)-v[1]*np.sin(r),v[0]*np.sin(r)+v[1]*np.cos(r)])
UY=175                              # uyluk
def paca(d,kalca,ac,renk,en):
    ust,alt=98,112;p=[(-ust,-40),(ust,-40),(alt,UY*.6),(alt*.96,UY+22),(-alt*.96,UY+22),(-alt,UY*.6)]
    d.polygon([tuple(np.array(kalca)+rot((x+(np.sign(x)*en),y+(en if y>0 else 0)),ac)) for x,y in p],fill=renk)
T=np.array([0,.125,.25,.375,.5,.625,.75,.875]);TH=np.array([34,16,-6,-30,-30,0,38,48]);KN=np.array([12,32,28,18,62,100,92,48]);AY=np.array([-8,4,6,24,30,20,8,-4])
def egri(V,f):      # kapalı yumuşak eğri (Catmull-Rom)
    u=(f%1)*8;i=int(u);t=u-i;a,b,c,e=[V[(i+j)%8] for j in(-1,0,1,2)];return .5*(2*b+(c-a)*t+(2*a-5*b+4*c-e)*t*t+(3*b-a-3*c+e)*t**3)
def bacak(f):return egri(TH,f),egri(KN,f),egri(AY,f)
DIZ=np.array([590,1690]);BILEK=np.array([368,1705])
def ayakalt(f):     # kalçadan ayağın en altına
    th,kn,ay=bacak(f);z=rot((0,UY),-th)+rot((BILEK-DIZ),-90-(th-kn));return max(z[1]+rot(np.array(p)-BILEK,-90-(th-kn)+ay)[1] for p in((115,1910),(215,1910),(120,1780),(240,1555)))
def kare(f):
    zemin=2230;ucus=max(0,np.cos(4*np.pi*(f-.44)))**2*46;ky=zemin-ucus-max(ayakalt(f),ayakalt(f+.5));kalca=np.array([1000.,ky]);gd=kalca-np.array([800,1545]);eg=4
    o=Image.new('RGBA',(CW,CH))
    def G(p):return kalca+rot(np.array(p)-np.array([800,1545]),eg)
    sal=np.cos(2*np.pi*f)              # +1: yakın bacak önde, yakın kol arkada
    o.alpha_composite(koy(arkakol,(812,1092),eg-38-52*sal,G((826,1100))))
    for fb,ko in((f+.5,.84),(f,1.0)):
        th,kn,ay=bacak(fb);h=kalca+np.array([24 if ko<1 else -14,0]);d=ImageDraw.Draw(o);rk=DK if ko<1 else SORT;diz=h+rot((0,UY),-th);a=-90-(th-kn)
        bil=diz+rot(BILEK-DIZ,a);o.alpha_composite(koy(ayak,tuple(BILEK),a+ay,bil,ko));o.alpha_composite(koy(baldir,tuple(DIZ),a,diz,ko));paca(d,h,-th,CI,11);paca(d,h,-th,rk,0)
    o.alpha_composite(koy(govde,(800,1545),eg,kalca));d=ImageDraw.Draw(o);th=bacak(f)[0];paca(d,kalca+np.array([-14,0]),-th,SORT,0)
    p=kalca+np.array([-14,0]);x=rot((-30,UY-8),-th)+p;y=rot((60,UY-60),-th)+p;d.line([tuple(x),tuple(y)],fill=(91,99,130),width=26)
    # saç dalgası: geriye doğru artan dikey dalga
    b=np.asarray(bas);X=np.arange(b.shape[1]);dy=(np.clip((640-X)/560,0,1)**1.4*34*np.sin(2*np.pi*(2*f)+X/150)).astype(int);b2=np.zeros_like(b)
    Y=np.arange(b.shape[0])[:,None]-dy[None,:];ok=(Y>=0)&(Y<b.shape[0]);b2=np.where(ok[...,None],b[np.clip(Y,0,b.shape[0]-1),X[None,:]],0).astype('uint8')
    o.alpha_composite(koy(Image.fromarray(b2),(960,1020),eg*.5+1.6*np.sin(4*np.pi*f),G((960,1020))))
    o.alpha_composite(koy(onkol,(1000,1130),eg+22+44*sal,G((1000,1130))))
    return o
N=12
if __name__=='__main__':
    F=[kare(i/N).resize((CW//4,CH//4),Image.LANCZOS) for i in range(N)];s=Image.new('RGBA',(500*6,585*2))
    for i,f in enumerate(F):s.paste(f,(500*(i%6),585*(i//6)))
    s.save('Assets/NoraVN/Art/UI/UI_Kosu.png');z=Image.new('RGB',s.size,(140,185,243));z.paste(s,(0,0),s);z.crop((0,0,3000,585)).resize((1800,351)).save('../Nora-vn-cikti/kosu.jpg');z.crop((0,150,1500,585)).save('../Nora-vn-cikti/kosu_yakin.jpg')
    G=[Image.new('RGB',(500,585),(140,185,243)) for f in F];[a.paste(f,(0,0),f) for a,f in zip(G,F)];G[0].save('../Nora-vn-cikti/kosu.gif',save_all=True,append_images=G[1:],duration=50,loop=0)
