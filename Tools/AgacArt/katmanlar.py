# Referans görseli katmanlara ayırır -> Assets/AniAgaci/Art. Yeni nesne çizmez; hareket eden parçaların arkası çevre gök rengiyle doldurulur.
import cv2,numpy as np,json,os,itertools
A='../../Assets/AniAgaci/Art/'; os.makedirs(A+'Kopuk',exist_ok=True); os.makedirs(A+'Kurdele',exist_ok=True)
im=cv2.imread('Referans_Orijinal.png').astype(np.float32); H,W=im.shape[:2]; YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
def poly(*p): m=np.zeros((H,W),np.uint8); [cv2.fillPoly(m,[np.array(q,np.int32)],255,cv2.LINE_AA) for q in p]; return m.astype(np.float32)/255
def dil(m,r): return cv2.dilate(m,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*r+1,2*r+1)))
def blur(m,s): return cv2.GaussianBlur(m,(0,0),s)
def soft(m,out): return np.clip((blur(dil(m,out),out*.45)-.06)/.88,0,1)          # m'nin tamamı 1, dışarı doğru yumuşar
def membrane(img,hole,ignore=None,it=250):
    """hole içini çevrenin renkleriyle pürüzsüz doldurur; ignore pikselleri (fiyonk, dal) renk vermez."""
    known=(hole<=.01).astype(np.float32)
    if ignore is not None: known*=(ignore<=.01)
    c,w=[img*known[...,None]],[known]
    while min(w[-1].shape)>4:
        ds=((w[-1].shape[1]+1)//2,(w[-1].shape[0]+1)//2); a=cv2.resize(w[-1],ds,interpolation=cv2.INTER_AREA); b=cv2.resize(c[-1],ds,interpolation=cv2.INTER_AREA)
        k=np.where(a>.02,1/np.maximum(a,.02),0); c.append(b*k[...,None]); w.append((a>.02).astype(np.float32))
    f=c[-1]
    for a,b in zip(c[-2::-1],w[-2::-1]): f=cv2.resize(f,(b.shape[1],b.shape[0]),interpolation=cv2.INTER_LINEAR)*(1-b[...,None])+a*b[...,None]
    ys,xs=np.where(known==0); y0,y1,x0,x1=max(ys.min()-2,0),ys.max()+3,max(xs.min()-2,0),xs.max()+3
    s=f[y0:y1,x0:x1].copy(); k=known[y0:y1,x0:x1,None]; s0=s.copy()
    for _ in range(it): s=cv2.blur(s,(5,5),borderType=cv2.BORDER_REPLICATE)*(1-k)+s0*k
    o=img.copy(); h=(hole>.01)[y0:y1,x0:x1,None]; o[y0:y1,x0:x1]=np.where(h,s,o[y0:y1,x0:x1]); return o
def mix(a,b,m): return a*(1-m[...,None])+b*m[...,None]
def save(name,rgb,a,box=None,k=2):
    x0,y0,x1,y1=box or (0,0,W,H); r,al=rgb[y0:y1,x0:x1],a[y0:y1,x0:x1]
    r=cv2.resize(r,None,fx=k,fy=k,interpolation=cv2.INTER_LANCZOS4); r=r+.35*(r-blur(r,1.6)); al=cv2.resize(al,None,fx=k,fy=k,interpolation=cv2.INTER_LINEAR)
    cv2.imwrite(A+name+'.png',np.dstack([np.clip(r,0,255),np.clip(al,0,1)*255]).round().astype(np.uint8))
# ---------------------------------------------------------------- kurdeleler
R={ # ad: (halo sınırı, dala bağlandığı nokta)
'1':([(505,378),(548,378),(556,440),(562,505),(555,512),(556,543),(530,548),(526,522),(515,530),(519,580),(514,612),(495,612),(479,560),(481,500),(470,484),(452,495),(456,530),(449,568),(430,568),(419,510),(430,470),(490,438),(500,410)],(526,378)),
'2':([(597,318),(611,318),(621,385),(621,400),(623,430),(613,470),(596,470),(584,430),(588,400),(592,370)],(604,320)),
'3':([(660,300),(694,300),(701,385),(698,400),(700,430),(684,432),(678,408),(674,408),(678,440),(673,475),(655,475),(643,430),(640,410),(647,380),(654,330)],(676,300)),
'4':([(853,452),(884,428),(896,440),(896,500),(878,510),(880,540),(875,572),(857,572),(844,530),(849,490)],(870,440)),
'6':([(1028,345),(1070,345),(1080,400),(1088,440),(1095,480),(1082,500),(1084,538),(1060,538),(1058,505),(1064,475),(1050,455),(1046,460),(1046,490),(1024,495),(1019,460),(1019,420),(1024,390)],(1050,345)),
'7':([(1166,352),(1200,352),(1213,385),(1220,420),(1216,458),(1198,458),(1193,410),(1189,385),(1187,420),(1194,440),(1207,480),(1200,510),(1186,530),(1188,570),(1168,576),(1157,540),(1163,505),(1172,470),(1153,440),(1156,400)],(1184,352))}
hero=poly([(934,366),(950,366),(959,398),(964,440),(970,485),(977,545),(980,563),(974,580),(966,590),(974,602),(966,628),(957,628),(948,605),(954,590),(952,546),(930,536),(935,552),(927,585),(918,585),(911,553),(916,530),(908,517),(911,480),(915,440),(922,400)])
bow=poly([(905,367),(911,386),(920,391),(932,384),(937,367),(943,369),(950,368),(958,379),(970,385),(978,381),(980,371),(983,365),(972,355),(955,352),(949,352),(947,347),(936,348),(933,353),(918,357),(908,361)])
tops=poly([(480,330),(570,330),(570,396),(545,392),(530,374),(512,374),(490,396)],[(640,240),(710,240),(710,300),(694,300),(660,300),(645,300)],[(1150,300),(1222,300),(1222,362),(1200,352),(1166,352),(1150,362)],[(590,280),(620,280),(611,318),(597,318)],[(840,400),(890,380),(884,428),(853,452),(830,470)])
allrib=np.maximum(hero,0)
for p,_ in R.values(): allrib=np.maximum(allrib,poly(p))
# ---------------------------------------------------------------- köpükler
B=json.load(open('work/kopukler.json')); g=blur(cv2.cvtColor((im).astype(np.uint8),6).astype(np.float32),1)
th=np.linspace(0,2*np.pi,90,endpoint=False)
def ring(x,y,a,b): return cv2.remap(g,(x+a*np.cos(th)).astype(np.float32)[None],(y+b*np.sin(th)).astype(np.float32)[None],1,borderMode=cv2.BORDER_REPLICATE)[0]
for b in B:                                                  # köpükler hafif basık: düşey yarıçapı ayrıca bul
    best=max((np.mean(np.clip(ring(b['x'],b['y']+dy,b['r'],ry)-ring(b['x'],b['y']+dy,b['r']+3,ry+3),-10,60)),dy,ry) for dy in range(-4,4) for ry in range(int(b['r']*.88),b['r']+2))
    b['y']+=best[1]; b['ry']=best[2]
serbest={2,6,12,13,17,22,29,38,39,40,41,42,43,44,45,46,64,67}
def disk(b,e):
    o=np.zeros((H,W),np.float32); q=(slice(max(0,b['y']-b['ry']-e-2),b['y']+b['ry']+e+3),slice(max(0,b['x']-b['r']-e-2),b['x']+b['r']+e+3))
    d=np.sqrt(((XX[q]-b['x'])/(b['r']+e))**2+((YY[q]-b['y'])/(b['ry']+e))**2); o[q]=np.clip((1-d)*(b['r']+e)+.5,0,1); return o
delik=lambda f,e1,e2: np.max([disk(b,e1 if i in serbest else e2) for i,b in enumerate(B) if f(b)],axis=0)
tac=delik(lambda b:b['g'] in('tac','yan'),13,3); zem=delik(lambda b:b['g']=='zemin',12,3); onb=delik(lambda b:b['g']=='on',6,4)
# ---------------------------------------------------------------- bölgeler
agac=poly([(378,318),(430,225),(480,195),(560,130),(620,60),(700,48),(790,65),(830,95),(900,85),(960,125),(1010,170),(1060,145),(1140,160),(1190,220),(1260,265),(1262,340),(1235,375),(1215,372),(1150,365),(1142,448),(1105,448),(1100,400),(1020,400),(1010,462),(970,462),(945,400),(920,452),(898,450),(835,480),(815,510),(835,525),(855,560),(905,588),(920,660),(615,660),(640,600),(645,570),(635,500),(668,468),(700,440),(690,412),(640,330),(600,412),(562,412),(500,402),(485,462),(455,465),(430,475),(392,475),(385,405),(366,390)])
lamba=poly([(524,593),(538,545),(560,522),(600,540),(618,590),(618,680),(515,680)],[(980,630),(1010,572),(1040,562),(1085,600),(1100,680),(980,680)])
solust=poly([(0,0),(455,0),(462,70),(445,100),(405,110),(340,135),(290,135),(230,110),(222,200),(100,290),(90,400),(50,460),(0,460)])
solalt=poly([(0,560),(60,560),(90,610),(140,670),(130,740),(170,735),(232,790),(234,860),(262,880),(340,845),(365,865),(330,941),(0,941)])
sagalt=poly([(1671,610),(1600,615),(1555,650),(1475,690),(1470,770),(1545,800),(1520,850),(1460,810),(1400,830),(1385,860),(1360,900),(1385,941),(1671,941)])
# ---------------------------------------------------------------- arka: gök, duman, mum dağları, bulutlar
delik0=np.clip(np.maximum.reduce([dil(agac,10),dil(allrib,10),lamba,dil(solust,6),tac]),0,1)
src=membrane(im,np.maximum(delik0*(YY<600),np.clip(dil(allrib,6),0,1))); 
arka=membrane(src,zem*(YY<640))
save('Agac_Arka',arka,np.ones((H,W),np.float32))
# ---------------------------------------------------------------- zemin: kitaplar, kökler, fenerler (sabit)
def patch(img,hole): return cv2.inpaint(np.clip(img,0,255).astype(np.uint8),(hole>.02).astype(np.uint8)*255,5,cv2.INPAINT_TELEA).astype(np.float32)
z=patch(im,np.maximum(zem,0)); z=mix(z,arka,np.clip(dil(allrib,6),0,1)*(YY<645)*(1-poly([(538,548),(560,526),(600,540),(612,590),(560,600)])))
za=np.clip((YY-572)/34,0,1); za=np.maximum(za,soft(lamba,4)*np.clip((YY-515)/12,0,1)); save('Agac_Zemin',z,za)
# ---------------------------------------------------------------- ağaç
t=membrane(im,np.clip(dil(hero,9),0,1)*(1-bow),ignore=np.maximum(dil(bow,3),poly([(860,300),(1020,300),(1000,345),(950,352),(905,360),(895,400),(860,420)])))
digerleri=np.maximum.reduce([dil(poly(p),4)*(YY>pv[1]+(16 if n!='4' else 24)) for n,(p,pv) in R.items()])   # bağ noktasının hemen altı yerinde kalır
t=membrane(t,np.clip(digerleri,0,1)*(1-np.clip(tops,0,1)),ignore=np.maximum(dil(tops,4),np.maximum(tac,poly([(1000,200),(1120,200),(1120,400),(1080,400),(1070,345),(1028,345),(1000,400)]))))
t=patch(t,tac*(1-poly([(0,0),(1,0),(1,1)])))
serb=np.max([disk(b,13) for i,b in enumerate(B) if i in serbest and b['g'] in('tac','yan')],axis=0); t=mix(t,arka,blur(serb,2)*(1-soft(poly([(425,360),(500,360),(480,385),(440,385)]),3)))
ta=soft(agac,9)*np.clip((648-YY)/34,0,1); save('Agac_Agac',t,ta); save('Agac_Fiyonk',im,blur(bow,.7))
# ---------------------------------------------------------------- ön plan (köşe çiçekleri)
f=patch(im,onb)
for n,m in(('SolUst',solust),('SolAlt',solalt),('SagAlt',sagalt)): save('Agac_On_'+n,f,soft(m,5))
# ---------------------------------------------------------------- kurdele ve köpük parçaları
meta=dict(W=W,H=H,kurdele=[],kopuk=[])
for n,(p,piv) in R.items():
    xs,ys=zip(*p); box=(min(xs)-30,min(ys)-12,max(xs)+30,max(ys)+22); m=poly(p); a=blur(dil(m,1),1.6)
    if n=='1': a*=1-poly([(546,541),(570,541),(570,560),(546,560)])
    a*=np.clip((YY-piv[1]+3)/5,0,1) if n!='4' else 1-blur(poly([(830,470),(853,452),(884,428),(890,400),(830,400)]),1)
    save('Kurdele/Kurdele_'+n,im,a,box); meta['kurdele'].append(dict(ad=n,box=box,pivot=piv,alt=max(ys)))
for i,b in enumerate(B):
    s=i in serbest; e=14 if s else 4; x,y,r,ry=b['x'],b['y'],b['r'],b['ry']; box=(max(0,x-r-e),max(0,y-ry-e),min(W,x+r+e),min(H,y+ry+e))
    d=np.sqrt(((XX-x)/r)**2+((YY-y)/ry)**2); dist=(d-1)*r; a=np.clip(1-(dist-1.5)/(11 if s else 1.6),0,1); a=a*a*(3-2*a)
    save(f'Kopuk/Kopuk_{i:02}',im,a,box); meta['kopuk'].append(dict(i=i,x=x,y=y,r=r,ry=ry,box=box,grup=b['g'],serbest=s))
json.dump(meta,open('work/meta.json','w'))
with open(A+'parcalar.txt','w') as fo:
    for k in meta['kurdele']: print('R',k['ad'],*k['box'],*k['pivot'],k['alt'],file=fo)
    for k in meta['kopuk']: print('B',k['i'],*k['box'],k['x'],k['y'],k['r'],k['grup'],int(k['serbest']),file=fo)
# ---------------------------------------------------------------- kontrol: üst üste bindir
def over(dst,name,box=None):
    s=cv2.imread(A+name+'.png',-1).astype(np.float32); x0,y0,x1,y1=box or(0,0,W,H); s=cv2.resize(s,(x1-x0,y1-y0),interpolation=cv2.INTER_AREA); a=s[...,3:]/255; dst[y0:y1,x0:x1]=dst[y0:y1,x0:x1]*(1-a)+s[...,:3]*a
S='C:/Users/busra/AppData/Local/Temp/claude/s/154471061100/scratchpad/'
v=np.zeros_like(im)
for n in('Arka','Zemin','Agac'): over(v,'Agac_'+n)
cv2.imwrite(S+'alt.png',v); cv2.imwrite(S+'arka.png',np.clip(arka,0,255).astype(np.uint8))
for k in meta['kopuk']:
    if k['grup']!='on': over(v,f"Kopuk/Kopuk_{k['i']:02}",k['box'])
for k in meta['kurdele']: over(v,'Kurdele/Kurdele_'+k['ad'],k['box'])
for n in('SolUst','SolAlt','SagAlt'): over(v,'Agac_On_'+n)
for k in meta['kopuk']:
    if k['grup']=='on': over(v,f"Kopuk/Kopuk_{k['i']:02}",k['box'])
cv2.imwrite(S+'tum.png',v); cv2.imwrite(S+'fark.png',np.clip(np.abs(v-im)*4,0,255))
