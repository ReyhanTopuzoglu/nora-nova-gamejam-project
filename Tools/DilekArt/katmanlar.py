"""Dilek Ağacı görselini (Büşra, 2026-12-19) hareketli katmanlara ayırır -> Assets/DilekAgaci/Art. Piksel uzayı 1671x941 (görsel bu boya getirilir)."""
import cv2,numpy as np,os,sys
A='Assets/DilekAgaci/Art/'; [os.makedirs(A+d,exist_ok=True) for d in('Kopuk','Kurdele')]; T=sys.argv[1]
im=cv2.resize(cv2.imread('../Nora-vn-cikti/Gelen-gorseller/dilek_agaci_yeni.jpg'),(1671,941),interpolation=cv2.INTER_LANCZOS4).astype(np.float32); H,W=im.shape[:2]; YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
def poly(*p): m=np.zeros((H,W),np.uint8); [cv2.fillPoly(m,[np.array(q,np.float32).round().astype(np.int32)],255,cv2.LINE_AA) for q in p]; return m.astype(np.float32)/255
def dil(m,r): return cv2.dilate(m,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*r+1,2*r+1)))
def blur(m,s): return cv2.GaussianBlur(m,(0,0),s)
def soft(m,out): return np.clip((blur(dil(m,out),out*.45)-.06)/.88,0,1)
def membrane(img,hole,ignore=None,it=250):
    known=(hole<=.01).astype(np.float32)
    if ignore is not None: known*=(ignore<=.01)
    c,w=[img*known[...,None]],[known]
    while min(w[-1].shape)>4:
        ds=((w[-1].shape[1]+1)//2,(w[-1].shape[0]+1)//2); a=cv2.resize(w[-1],ds,interpolation=cv2.INTER_AREA); b=cv2.resize(c[-1],ds,interpolation=cv2.INTER_AREA)
        k=np.where(a>.02,1/np.maximum(a,.02),0); c.append(b*k[...,None]); w.append((a>.02).astype(np.float32))
    f=c[-1]
    for a,b in zip(c[-2::-1],w[-2::-1]): f=cv2.resize(f,(b.shape[1],b.shape[0]),interpolation=cv2.INTER_LINEAR)*(1-b[...,None])+a*b[...,None]
    k=known[...,None]; s=f.copy()
    for _ in range(it): s=cv2.blur(s,(5,5),borderType=cv2.BORDER_REPLICATE)*(1-k)+f*k
    return np.where(hole[...,None]>.01,s,img)
def mix(a,b,m): return a*(1-m[...,None])+b*m[...,None]
def save(name,rgb,a,box=None,k=2):
    x0,y0,x1,y1=box or (0,0,W,H); r,al=rgb[y0:y1,x0:x1],a[y0:y1,x0:x1]
    r=cv2.resize(r,None,fx=k,fy=k,interpolation=cv2.INTER_LANCZOS4); r=r+.35*(r-blur(r,1.6)); al=cv2.resize(al,None,fx=k,fy=k,interpolation=cv2.INTER_LINEAR)
    cv2.imwrite(A+name+'.png',np.dstack([np.clip(r,0,255),np.clip(al,0,1)*255]).round().astype(np.uint8))
# ---- kurdeleler: hale sınırı, bağ noktası
R={'A':([(512,336),(534,336),(543,370),(549,420),(552,462),(546,470),(548,512),(534,512),(534,476),(514,486),(514,524),(520,558),(506,558),(503,530),(482,512),(482,496),(494,440),(500,405),(470,440),(425,458),(412,478),(408,458),(440,425),(480,405),(502,370)],(523,342)),
'B':([(592,296),(606,296),(614,348),(609,368),(612,398),(592,398),(592,362),(590,340)],(599,298)),
'C':([(655,252),(678,252),(690,366),(684,378),(690,408),(672,410),(670,390),(664,396),(670,448),(652,448),(654,420),(632,410),(638,370),(648,300)],(666,256)),
'E':([(884,428),(914,424),(917,462),(902,478),(906,524),(886,524),(890,498),(874,486),(878,450)],(897,432)),
'F':([(1050,284),(1077,284),(1088,360),(1096,440),(1078,450),(1082,482),(1060,482),(1064,450),(1070,414),(1056,408),(1058,438),(1036,438),(1040,402),(1034,396),(1042,330)],(1063,288)),
'G':([(1150,340),(1172,340),(1182,400),(1194,494),(1176,506),(1174,538),(1152,538),(1156,470),(1154,492),(1134,492),(1138,462),(1133,456),(1142,390)],(1161,344))}
sol=[(950,342),(944,364),(938,395),(933,430),(930,472),(942,486),(958,497),(972,506),(985,514)]; sag=[(964,342),(970,364),(975,395),(980,432),(984,476),(985,490),(986,504),(987,511),(987,516)]
sv=[0,.15,.35,.55,.72,.80,.86,.93,1]
hero=poly([(948,338),(966,338),(974,364),(980,395),(985,432),(989,478),(992,520),(972,542),(972,564),(954,564),(957,500),(950,494),(948,528),(932,528),(934,484),(926,478),(930,430),(935,395),(942,360)])
d=lambda q:[(x/3.2+750,y/3.2+280) for x,y in q]
bow=poly(d([(533,108),(556,103),(612,120),(650,147),(663,115),(690,106),(708,124),(690,156),(772,185),(762,218),(746,268),(720,270),(690,238),(668,198),(645,192),(625,232),(600,272),(558,258),(536,218),(536,192),(570,165),(540,140)]))
allrib=hero.copy()
for p,_ in R.values(): allrib=np.maximum(allrib,poly(p))
fiyonkFG=poly([(1031,250),(1060,262),(1075,250),(1096,252),(1092,268),(1102,290),(1085,302),(1063,280),(1045,300),(1028,286)],[(1124,306),(1150,303),(1162,315),(1175,304),(1191,306),(1188,325),(1197,341),(1185,353),(1162,330),(1145,353),(1128,336)])
# ---- köpükler: x,y,yatay r,düşey r, grup, serbest (arkadan öne doğru)
B=[(44,534,34,34,'on',0),(48,738,34,34,'on',0),(832,166,23,22,'tac',0),(599,152,46,46,'tac',0),(835,136,35,34,'tac',0),(787,152,31,31,'tac',0),(703,116,78,75,'tac',0),(888,187,51,50,'tac',0),(488,206,41,41,'tac',0),(534,228,32,32,'tac',0),(395,253,35,34,'tac',0),(445,289,29,29,'tac',0),(588,253,22,22,'tac',0),(518,120,18,18,'tac',1),
(809,212,24,24,'tac',0),(877,96,21,21,'tac',0),(1123,98,20,20,'tac',1),(951,153,20,20,'tac',0),(996,245,21,16,'tac',0),(969,209,20,20,'tac',0),(1073,217,53,53,'tac',0),(1016,213,29,29,'tac',0),(1131,256,28,28,'tac',0),(1170,274,16,16,'tac',0),(1203,243,20,20,'tac',0),(1206,308,25,25,'tac',0),(897,263,18,18,'tac',0),(939,254,21,20,'tac',0),(1106,293,14,14,'tac',0),(982,280,23,21,'tac',0),(1010,352,21,21,'tac',0),
(347,347,15,15,'tac',0),(383,357,19,19,'tac',0),(445,370,17,17,'tac',0),(720,404,19,19,'tac',0),(748,383,28,28,'tac',0),(671,487,20,20,'tac',0),(738,607,26,26,'zemin',0),(851,510,21,21,'tac',0),(373,578,21,21,'tac',1),(1232,577,21,21,'tac',1),(1595,521,25,25,'tac',1),(554,9,46,46,'kenar',0),
(553,726,28,28,'zemin',0),(958,704,21,21,'zemin',0),(799,756,15,15,'zemin',0),(1129,855,31,31,'zemin',0),(1366,757,14,14,'zemin',0),
(232,115,42,42,'on',0),(365,94,40,40,'on',0),(102,549,58,58,'on',0),(119,780,58,57,'on',0),(338,904,50,50,'on',0),(1576,650,71,70,'on',0),(1414,871,53,52,'on',0),(1477,802,29,29,'on',0)]
g=blur(cv2.cvtColor(im.astype(np.uint8),6).astype(np.float32),1); th=np.linspace(0,2*np.pi,120,endpoint=False)
def ring(x,y,a,b): return cv2.remap(g,(x+a*np.cos(th)).astype(np.float32)[None],(y+b*np.sin(th)).astype(np.float32)[None],1,borderMode=cv2.BORDER_REPLICATE)[0]
def ince(b):   # açık renk çevre çizgisine oturt
    x,y,a,c=b[:4]; best=None
    for dx in range(-3,4):
        for dy in range(-3,4):
            for da in range(-2,5):
                for dc in range(-2,5):
                    if abs(da-dc)>2: continue
                    s=np.mean(np.clip(ring(x+dx,y+dy,a+da,c+dc)-ring(x+dx,y+dy,a+da+3,c+dc+3),-10,60))-.25*(abs(dx)+abs(dy)+abs(da)+abs(dc))
                    if best is None or s>best[0]: best=(s,x+dx,y+dy,a+da,c+dc)
    return dict(x=best[1],y=best[2],r=best[3],ry=best[4],g=b[4],s=b[5])
B=[ince(b) for b in B]
def disk(b,e): return np.clip((1-np.sqrt(((XX-b['x'])/(b['r']+e))**2+((YY-b['y'])/(b['ry']+e))**2))*(b['r']+e)+.5,0,1)
delik=lambda e,*gr: np.max([disk(b,e+(8 if b['s'] else 0)) for b in B if b['g'] in gr],axis=0)
# ---- patlayınca arkası görünecek yer köpükleri: boşluk, görselin temiz bir yerinden alınan parçayla doldurulur (köpük sırası: kaynak merkezi)
KAYNAK={0:(1310,575),1:(250,700),50:(1330,560),51:(300,700),53:(1400,640),55:(1250,810),43:(480,725),44:(890,700),45:(885,740),37:(800,600)}
temiz=im.copy()
for i,(sx,sy) in KAYNAK.items():
    b=B[i]; kay=cv2.warpAffine(im,np.float32([[1,0,b['x']-sx],[0,1,b['y']-sy]]),(W,H),borderMode=cv2.BORDER_REFLECT); d0=np.hypot(XX-b['x'],YY-b['y'])-max(b['r'],b['ry']); m=np.clip((11-d0)/8,0,1); temiz=mix(temiz,kay,(m*m*(3-2*m)).astype(np.float32))

# yalnızca düz zemin önündekiler: ışık halesi de dahil geniş bir alan çevre rengiyle doldurulur
h=np.max([disk(B[i],13) for i in (46,52,54)],axis=0).astype(np.float32); ort=membrane(temiz,np.clip(h*3,0,1),ignore=np.max([disk(b,6) for b in B],axis=0),it=60); temiz=mix(temiz,ort,np.clip(h*3,0,1))
KAYNAK.update({46:0,52:0,54:0}); kalan=lambda e,*gr: np.max([disk(b,e) for i,b in enumerate(B) if b['g'] in gr and i not in KAYNAK]+[np.zeros((H,W))],axis=0).astype(np.float32)
# büyük ağaç köpüklerinin üst yarısındaki ışık halesi köpükle birlikte kaybolsun
hale=lambda b: np.clip((b['y']-.2*b['r']-YY)/15,0,1)*(b['g']=='tac' and b['r']>=34 and not b['s'])
# ---- bölgeler
agac=poly([(335,330),(345,250),(430,170),(530,90),(610,30),(700,18),(800,40),(860,60),(960,100),(1030,135),(1110,150),(1180,200),(1240,270),(1245,345),(1215,450),(1130,440),(1000,400),(985,330),(920,480),(935,545),(965,600),(975,660),(620,660),(640,560),(660,470),(690,430),(600,410),(500,360),(470,460),(400,470),(380,400)])
lamba=poly([(533,650),(533,560),(552,525),(552,492),(580,482),(615,505),(627,560),(627,610),(610,650)],[(1012,655),(1006,585),(1035,545),(1036,515),(1065,508),(1092,530),(1112,600),(1108,660)])
solust=poly([(0,0),(500,0),(505,25),(490,100),(430,112),(400,130),(330,140),(285,135),(275,160),(235,165),(205,185),(195,262),(168,262),(160,180),(120,200),(118,315),(95,315),(85,200),(55,290),(58,440),(25,445),(20,450),(0,460)])
solalt=poly([(0,490),(60,490),(165,500),(168,600),(110,640),(130,680),(180,740),(185,820),(235,850),(290,860),(335,845),(400,860),(430,900),(430,941),(0,941)])
sagalt=poly([(1671,530),(1600,560),(1500,600),(1495,700),(1540,740),(1470,735),(1400,770),(1395,815),(1350,840),(1350,900),(1380,941),(1671,941)])
# ---- arka: gök, duman, mum dağları, kemerler
on=np.maximum.reduce([solust,solalt,sagalt]); kop=delik(5,'tac','kenar','zemin','on')
delik0=np.clip(np.maximum.reduce([dil(agac,14),dil(allrib,12),dil(lamba,6),dil(on,8),kop]),0,1)
arka=membrane(im,delik0,ignore=((YY>600)*(XX>430)*(XX<1240)).astype(np.float32)); save('Agac_Arka',arka,np.ones((H,W),np.float32))
# ---- zemin: kitaplar, kökler, fenerler
z=membrane(temiz,np.maximum(kalan(4,'zemin','on'),dil(on,2)*(YY>470)),it=120); z=mix(z,arka,np.clip(np.maximum(dil(allrib,8),delik(6,'tac')),0,1)*(YY<640)*(1-dil(lamba,1)))
za=np.clip((YY-560)/34,0,1); za=np.maximum(za,soft(lamba,4)); save('Agac_Zemin',z,za)
# ---- ağaç: kurdele ve köpükleri çıkarılmış, arkaları gökle doldurulmuş
t=mix(im,temiz,np.clip(delik(12,'zemin'),0,1)); bh=np.zeros((H,W),np.float32)
for n,(p,pv) in R.items(): bh=np.maximum(bh,dil(poly(p),5)*(YY>pv[1]+12))
bh=np.maximum(bh,dil(hero,6)*(1-bow)); kt=np.clip(np.max([delik(4,'tac','kenar')]+[disk(b,15)*hale(b) for b in B],axis=0),0,1)*(1-fiyonkFG); t=mix(t,arka,np.clip(blur(np.maximum(kt,bh),1.2)*1.15,0,1)*(1-bow))
ta=soft(agac,14)*np.clip((640-YY)/34,0,1); save('Agac_Agac',t,ta); save('Agac_Fiyonk',im,blur(bow,.7))
# ---- köşe bitkileri
f=membrane(temiz,np.clip(kalan(4,'on'),0,1),it=80)
for n,m in(('SolUst',solust),('SolAlt',solalt),('SagAlt',sagalt)): save('Agac_On_'+n,f,soft(m,6)*(1-np.clip(blur(kalan(3,'on'),1.2)*1.1,0,1)))
# ---- parçalar
out=open(A+'parcalar.txt','w')
for n,(p,piv) in R.items():
    xs,ys=zip(*p); box=(min(xs)-30,min(ys)-12,max(xs)+30,max(ys)+22); a=blur(dil(poly(p),2),1.8)*np.clip((YY-piv[1]+2)/6,0,1)
    if n=='E': a=a*(1-kt)
    save('Kurdele/Kurdele_'+n,im,a,box); print('R',n,*box,*piv,max(ys),file=out)
for i,b in enumerate(B):
    x,y,r,ry=b['x'],b['y'],b['r'],b['ry']; e=14 if b['s'] or (b['g']=='tac' and r>=34) else 4; box=(max(0,x-r-e),max(0,y-ry-e),min(W,x+r+e),min(H,y+ry+e)); src=im.copy()
    for o in B[i+1:]:    # öndeki köpüğün örttüğü kısım, köpüğün ayna tarafından tamamlanır
        ört=disk(o,3)*disk(b,0)
        if ört.max()>.3 and (o['x']-x)**2+(o['y']-y)**2<(o['r']+r)**2:
            ux,uy=o['x']-x,o['y']-y; q=ux*ux+uy*uy or 1; k=2*((XX-x)*ux+(YY-y)*uy)/q; yan=cv2.remap(im,(XX-k*ux).astype(np.float32),(YY-k*uy).astype(np.float32),1,borderMode=cv2.BORDER_REFLECT); src=mix(src,yan,blur(ört,1))
    dist=(np.sqrt(((XX-x)/r)**2+((YY-y)/ry)**2)-1)*r; a=np.clip(1-(dist-1.5)/(11 if b['s'] else 1.8),0,1); a=a*a*(3-2*a); a2=np.clip(1-(dist-1.5)/11,0,1); a=np.maximum(a,a2*a2*(3-2*a2)*hale(b)); save(f'Kopuk/Kopuk_{i:02}',src,a,box); print('B',i,*box,x,y,r,b['g'],b['s'],file=out)
out.close()
# ---- kameraya gelen kurdelenin daldaki hali
h,w=2048,512; v=np.linspace(0,1,h); L=np.stack([np.interp(v,sv,[p[k] for p in sol]) for k in(0,1)],1); Q=np.stack([np.interp(v,sv,[p[k] for p in sag]) for k in(0,1)],1); u=np.linspace(.03,.97,w)[None,:,None]; m=(L[:,None]*(1-u)+Q[:,None]*u).astype(np.float32)
cv2.imwrite(A+'Agac_AnaKurdele_Orijinal.png',np.clip(cv2.remap(im,m[...,0],m[...,1],cv2.INTER_CUBIC),0,255).astype(np.uint8))
# ---- kontrol
def over(dst,name,box=None):
    s=cv2.imread(A+name+'.png',-1).astype(np.float32); x0,y0,x1,y1=box or(0,0,W,H); s=cv2.resize(s,(x1-x0,y1-y0),interpolation=cv2.INTER_AREA); a=s[...,3:]/255; dst[y0:y1,x0:x1]=dst[y0:y1,x0:x1]*(1-a)+s[...,:3]*a
c=np.zeros_like(im); P=[l.split() for l in open(A+'parcalar.txt')]
for n in('Arka','Zemin','Agac','Fiyonk','On_SolUst','On_SolAlt','On_SagAlt'): over(c,'Agac_'+n)
cv2.imwrite(T+'/k_bos.png',c); cv2.imwrite(T+'/k_arka.png',arka)
c=np.zeros_like(im)
for n in('Arka','Zemin','Agac','Fiyonk'): over(c,'Agac_'+n)
for p in P: 
    if p[0]=='R': over(c,'Kurdele/Kurdele_'+p[1],tuple(map(int,p[2:6])))
    elif p[9]!='on': over(c,f'Kopuk/Kopuk_{int(p[1]):02}',tuple(map(int,p[2:6])))
for n in('SolUst','SolAlt','SagAlt'): over(c,'Agac_On_'+n)
for p in P:
    if p[0]=='B' and p[9]=='on': over(c,f'Kopuk/Kopuk_{int(p[1]):02}',tuple(map(int,p[2:6])))
cv2.imwrite(T+'/k_tum.png',c); print('ortalama fark',np.abs(c-im).mean())
