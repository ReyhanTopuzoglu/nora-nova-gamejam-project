"""Hareketli Nora kartının parçaları. Onaylı CH_Nora_On.png değişmez: buradaki kopyaya yalnızca kenar boşluğu eklenir, göz kapakları ayrı katmandır.
Kullanım: python Tools/VNArt/kart/nora.py <çıktı klasörü>"""
import sys,os,cv2,numpy as np
from PIL import Image,ImageFilter
O=sys.argv[1]; os.makedirs(O,exist_ok=True); P=48
n=Image.open('Assets/NoraVN/Art/Characters/CH_Nora_On.png').convert('RGBA'); W,H=n.width+2*P,n.height+2*P
f=Image.new('RGBA',(W,H),(0,0,0,0)); f.paste(n,(P,P)); f.save(O+'/Nora_Figur.png')
# --- hareket maskesi: kırmızı saç uçları, yeşil kumaş kenarları (yüz, eller ve bacaklar sıfır)
yy,xx=np.mgrid[0:H,0:W].astype(np.float32); x=xx-P; y=yy-P
S=lambda a,b,v:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
d=np.hypot((x-297)/288,(y-265)/238); sac=S(.70,1.08,d)*(1-S(478,515,y))
sort=S(985,1190,y)*(1-S(1200,1250,y))*S(60,125,x)*(1-S(470,535,x))
kol=.55*S(610,720,y)*(1-S(725,775,y))*np.maximum(1-S(150,215,x),S(385,450,x))
m=np.zeros((H,W,3),np.uint8); m[...,0]=sac*255; m[...,1]=np.maximum(sort,kol)*255
Image.fromarray(m).filter(ImageFilter.GaussianBlur(6)).resize((W//4,H//4),Image.BILINEAR).save(O+'/Nora_Maske.png')
# --- göz kapakları: gözün çevresindeki ten renginden, kirpik çizgisi aynı mürekkep renginde
k=4; bx,by,bw,bh=170,235,274,130; a=np.array(n.crop((bx,by,bx+bw,by+bh)).convert('RGB')).astype(np.float32)
A=cv2.resize(a,None,fx=k,fy=k,interpolation=cv2.INTER_CUBIC); hh,ww=A.shape[:2]; c=lambda L:np.array([[((130+px/3)-bx)*k,((170+py/3)-by)*k] for px,py in L],np.float32)
G=[c([(168,345),(205,288),(265,258),(340,261),(398,302),(424,365),(418,440),(388,503),(320,531),(255,508),(228,470),(206,432),(186,395)]),
   c([(620,330),(652,283),(730,252),(800,261),(852,288),(884,350),(876,405),(856,452),(806,494),(745,521),(684,500),(643,446),(624,385)])]
KAPALI=[c([(186,404),(235,446),(300,462),(360,446),(408,404)]),c([(640,400),(690,442),(750,456),(812,440),(862,396)])]
YARIM=[c([(176,372),(235,368),(300,374),(360,372),(412,366)]),c([(632,362),(690,366),(750,368),(812,360),(876,364)])]
def egri(p,n=200):
    t=np.linspace(0,1,n); q=np.polynomial.polynomial.polyfit(np.linspace(0,1,len(p)),p,3); return np.stack([np.polynomial.polynomial.polyval(t,q[:,0]),np.polynomial.polynomial.polyval(t,q[:,1])],1)
def kapak(L,tam):
    rgb=A.copy(); al=np.zeros((hh,ww),np.float32); Y,X=np.mgrid[0:hh,0:ww].astype(np.float32)
    koyu=((A[...,0]<150)&(A[...,2]>A[...,1]+12)).astype(np.uint8); goz=np.zeros((hh,ww),np.uint8); [cv2.fillPoly(goz,[g.astype(np.int32)],1) for g in G]
    sacsiz=1-cv2.GaussianBlur((koyu*(1-goz)).astype(np.float32),(0,0),1.6)   # gözün dışındaki saç tutamlarına dokunma
    for g,l,dis in zip(G,L,(0,1)):
        ic=np.zeros((hh,ww),np.uint8); cv2.fillPoly(ic,[g.astype(np.int32)],255); hal=cv2.dilate(ic,np.ones((75,75),np.uint8))&~cv2.dilate(ic,np.ones((13,13),np.uint8))
        r,gg,b=A[...,0],A[...,1],A[...,2]; ten=(hal>0)&(r>218)&(gg>138)&(gg<190)&(r>b+78)
        g8=cv2.dilate(goz,np.ones((27,27),np.uint8)); ten=((g8==0)&(r>205)&(gg>120)&(r>b+55)&(Y>60)).astype(np.float32); dol=None
        for sg in (110,45,20): w=cv2.GaussianBlur(ten,(0,0),sg); c=cv2.GaussianBlur(A*ten[...,None],(0,0),sg)/np.maximum(w,1e-4)[...,None]; q=np.clip(w/.22,0,1)[...,None]; dol=c if dol is None else dol*(1-q)+c*q   # yakındaki ten rengi, yoksa daha uzaktaki
        e=egri(l); cy=np.interp(X[0],e[:,0],e[:,1]); ust=np.clip((cy[None,:]-Y)/3+.5,0,1) if not tam else 1.
        yum=cv2.GaussianBlur(cv2.dilate(ic,np.ones((21,21),np.uint8)).astype(np.float32)/255,(0,0),4)*sacsiz; ma=yum*ust; golge=1-.05*np.exp(-((Y-cy[None,:]+14)/16)**2); rgb=rgb*(1-ma[...,None])+dol*golge[...,None]*ma[...,None]; al=np.maximum(al,ma)
        ci=np.zeros((hh,ww),np.float32)
        for i in range(len(e)-1):
            t=i/(len(e)-1); kal=(5.5+8.5*np.sin(np.pi*min(1,max(0,t)))**.7) if tam else (9+7*np.sin(np.pi*t)**.7); cv2.line(ci,tuple(np.round(e[i]*8).astype(int).tolist()),tuple(np.round(e[i+1]*8).astype(int).tolist()),1.,max(1,int(round(kal))),cv2.LINE_AA,3)
        u=e[-1] if dis else e[0]; s=1 if dis else -1
        for ax,ay in ((20,-13),(17,3)) if tam else ((18,-12),): cv2.line(ci,tuple(np.round(u*8).astype(int).tolist()),tuple(np.round((u+[s*ax,ay])*8).astype(int).tolist()),1.,6,cv2.LINE_AA,3)
        ci=np.clip(cv2.GaussianBlur(ci,(0,0),1.1),0,1); rgb=rgb*(1-ci[...,None])+np.array([42,28,46],np.float32)*ci[...,None]; al=np.maximum(al,ci)
    o=np.dstack([rgb,al*255]).clip(0,255).astype(np.uint8); return Image.fromarray(o,'RGBA').resize((bw*2,bh*2),Image.LANCZOS)
ya=kapak(YARIM,False); ta=kapak(KAPALI,True); at=Image.new('RGBA',(bw*2,bh*4)); at.paste(ta,(0,0)); at.paste(ya,(0,bh*2)); at.save(O+'/Nora_Kapak.png')   # üst yarı kapalı, alt yarı yarım
print('kapak alanı uv (x,y,w,h):',(bx+P)/W,1-(by+bh+P)/H,bw/W,bh/H)
# --- arka plan: Dilek Ağacı'nın bulutlu göğünden dikey kesit, lila ve pudraya açılmış; altı pudra pusu
b=Image.open('Assets/DilekAgaci/Art/Agac_Arka.png').convert('RGB').crop((205,0,1005,1290)).resize((1000,1612),Image.LANCZOS); B=np.array(b).astype(np.float32)/255; hh,ww=B.shape[:2]; v=np.linspace(0,1,hh)[:,None,None]
ust,ort,alt=[np.array(c,np.float32)/255 for c in ((150,128,196),(214,178,224),(250,214,220))]; gr=np.where(v<.55,ust+(ort-ust)*v/.55,ort+(alt-ort)*(v-.55)/.45)
B=1-(1-B*.86)*(1-gr*.46); pus=S(.80,.99,v); B=B*(1-pus*.93)+gr*pus*.93; u=np.linspace(-1,1,ww)[None,:,None]; B+=.10*np.exp(-((u/.55)**2+((v-.42)/.33)**2))*np.array([1,.86,.9])
Image.fromarray((B.clip(0,1)*255).astype(np.uint8)).save(O+'/Nora_Uzak.png')
# --- pus, hale, ışık zerresi, zemin gölgesi (yumuşak, beyaz; renk Unity'de verilir)
rng=np.random.default_rng(4); w,h=1200,360; Y,X=np.mgrid[0:h,0:w].astype(np.float32); p=np.zeros((h,w),np.float32)
for _ in range(34): cx,cy,r=rng.uniform(60,w-60),rng.uniform(170,300),rng.uniform(60,130); p=1-(1-p)*(1-.34*np.exp(-(((X-cx)/(r*1.7))**2+((Y-cy)/(r*.62))**2)))
p*=S(0,90,Y)*(1-S(310,358,Y))*S(0,120,X)*(1-S(w-120,w,X)); beyaz=lambda a:Image.fromarray(np.dstack([np.full(a.shape+(3,),255,np.uint8),(a.clip(0,1)*255).astype(np.uint8)]),'RGBA'); beyaz(p).save(O+'/Kart_Pus.png')
Y,X=np.mgrid[-1:1:512j,-1:1:512j].astype(np.float32); r=np.hypot(X,Y); beyaz((.75*np.exp(-((r-.78)/.035)**2)+.28*np.exp(-((r-.78)/.11)**2))*S(1,.95,r)*(.72+.28*np.cos(np.arctan2(Y,X)*2+.6))).save(O+'/Kart_Hale.png')
Y,X=np.mgrid[-1:1:128j,-1:1:128j].astype(np.float32); r=np.hypot(X,Y); beyaz((np.exp(-(r/.16)**2)+.42*np.exp(-(r/.42)**2))*(1-S(.8,1,r))).save(O+'/Kart_Isik.png')
beyaz((.55+.45*S(.55,.86,r))*(1-S(.88,.97,r))).save(O+'/Kart_Bokeh.png')
q=np.maximum(np.exp(-np.abs(X)/.05)*np.exp(-(Y/.42)**2),np.exp(-np.abs(Y)/.05)*np.exp(-(X/.42)**2))+np.exp(-(r/.12)**2); beyaz(q*(1-S(.8,1,r))).save(O+'/Kart_Pirilti.png')
def MERKEZ(K):
    g=K[...,:3].mean(-1); m=(g>205).astype(np.uint8); ys,xs=np.nonzero(m); (cx,cy),r=cv2.minEnclosingCircle(np.stack([xs,ys],1).astype(np.float32)); return cx,cy,r
# --- sabun baloncuğu: Dilek Ağacı'ndaki temiz baloncuk, kenarı yumuşatılmış
bl=Image.open('Assets/DilekAgaci/Art/Kopuk/Kopuk_16.png').convert('RGBA').resize((544,544),Image.LANCZOS); K=np.array(bl).astype(np.float32); Y,X=np.mgrid[0:544,0:544].astype(np.float32); R=MERKEZ(K); R=(R[0],R[1],R[2]*.655); K[...,:3]=255-(255-K[...,:3])*(1-np.array([92,70,100],np.float32)/255); K[...,3]=255*(1-S(R[2]-3,R[2]+2,np.hypot(X-R[0],Y-R[1])))*(.62+.38*S(.55,1,np.hypot(X-R[0],Y-R[1])/R[2]))
q=int(R[2]+8); Image.fromarray(K.clip(0,255).astype(np.uint8),'RGBA').crop((int(R[0])-q,int(R[1])-q,int(R[0])+q,int(R[1])+q)).resize((256,256),Image.LANCZOS).save(O+'/Kart_Baloncuk.png')
