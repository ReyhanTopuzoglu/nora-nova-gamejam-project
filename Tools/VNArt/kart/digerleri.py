"""Nora dışındaki hareketli kartların parçaları. Onaylı karakter çizimleri değişmez: kopyaya yalnızca kenar boşluğu eklenir.
Lumi ve Mektupçu Kuş'un yalnızca kare portresi var: portre, kenarı yumuşak kemerli bir pencereye konur (çizimin kendisi değişmez).
Kullanım: python Tools/VNArt/kart/digerleri.py <çıktı klasörü>"""
import sys,os,numpy as np
from PIL import Image,ImageFilter
O=sys.argv[1]; os.makedirs(O,exist_ok=True); P=48; C='Assets/NoraVN/Art/'
S=lambda a,b,v:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
def el(x,y,cx,cy,rx,ry): return np.hypot((x-cx)/rx,(y-cy)/ry)
# karakter: kaynak, saç bölgeleri [(cx,cy,rx,ry)], yüz (cx,cy,rx,ry) (oran), kumaş bantları [(x0,x1,y0,y1)] (oran)
K={
 'Nova':  ('Characters/CH_Nova_On.png', [(.5,.10,.50,.115)], (.50,.135,.25,.06), [(.0,1,.27,.34)]),
 'Tempus':('Characters/CH_Isimsiz_On.png', [(.50,.30,.17,.22),(.62,.10,.22,.10)], (.50,.07,.12,.06), [(.05,.98,.80,.97),(.02,.25,.25,.60),(.80,1,.25,.62)]),
 'Cin':   ('Characters/CH_KopruBekcisi_On.png', [(.30,.08,.40,.10)], (.38,.195,.14,.045), [(.0,.32,.46,.66),(.25,.85,.62,.92)]),
 'Anne':  ('Characters/CH_Anne_On.png', [(.30,.20,.28,.21),(.68,.17,.22,.15),(.48,.04,.25,.06)], (.49,.10,.12,.05), [(.2,.9,.80,.94)]),
 'Baba':  ('Characters/CH_Baba_On.png', [(.50,.045,.22,.055)], (.52,.09,.11,.04), [(.05,.95,.27,.33)]),
 'Lumi':  ('Portraits/PR_Tavsan_Normal.png', [(.10,.45,.22,.40),(.90,.55,.20,.40),(.55,.12,.40,.14)], (.55,.50,.25,.22), []),
 'Kus':   ('Portraits/PR_Kus_Normal.png', [(.25,.15,.30,.18)], (.70,.32,.20,.15), []),
}
for ad,(kaynak,sac,yuz,kumas) in K.items():
    n=Image.open(C+kaynak).convert('RGBA')
    if n.width==n.height:   # kare portre: kemerli pencere, kenarı yumuşak
        w,h=n.size; y,x=np.mgrid[0:h,0:w].astype(np.float32); r=w*.5
        d=np.where(y>r, np.maximum(np.abs(x-r)-r, y-h), np.hypot(x-r,y-r)-r)   # yarım daire üst + dikdörtgen alt
        a=np.array(n).astype(np.float32); a[...,3]*= (1-S(-26,-2,d)); n=Image.fromarray(a.astype(np.uint8),'RGBA')
    W,H=n.width+2*P,n.height+2*P; f=Image.new('RGBA',(W,H),(0,0,0,0)); f.paste(n,(P,P)); f.save(f'{O}/{ad}_Figur.png')
    yy,xx=np.mgrid[0:H,0:W].astype(np.float32); x=(xx-P)/n.width; y=(yy-P)/n.height
    m=np.zeros((H,W,3),np.float32)
    s=np.zeros((H,W),np.float32)
    for cx,cy,rx,ry in sac: s=np.maximum(s,1-S(.7,1.05,el(x,y,cx,cy,rx,ry)))
    s*=S(1.0,1.5,el(x,y,*yuz))   # yüz kıpırdamaz
    c=np.zeros((H,W),np.float32)
    for x0,x1,y0,y1 in kumas: c=np.maximum(c,S(y0,y0+.4*(y1-y0),y)*S(x0,x0+.03,x)*(1-S(x1-.03,x1,x))*(1-S(y1,y1+.02,y)))
    al=np.array(f)[...,3]/255.; m[...,0]=s*al*255; m[...,1]=c*al*255
    Image.fromarray(m.astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)).resize((W//4,H//4),Image.BILINEAR).save(f'{O}/{ad}_Maske.png')
    print(ad,'boy',n.height,'pay',P)
# --- arka planlar: oyunun kendi arka planlarından dikey kesit, yumuşatılmış, karakterin dünyasına göre tonlu; altı pus
def arka(ad,bg,x0,x1,ust,ort,alt,karis=.40,bulanik=3):
    b=Image.open(C+'Backgrounds/'+bg).convert('RGB'); hh=1080; ww=int(hh*1000/1612); xs=int(x0*1920)
    b=b.crop((xs,0,min(1920,xs+ww),hh)).resize((1000,1612),Image.LANCZOS).filter(ImageFilter.GaussianBlur(bulanik)); B=np.array(b).astype(np.float32)/255; hh,ww=B.shape[:2]; v=np.linspace(0,1,hh)[:,None,None]
    ust,ort,alt=[np.array(c,np.float32)/255 for c in (ust,ort,alt)]; gr=np.where(v<.55,ust+(ort-ust)*v/.55,ort+(alt-ort)*(v-.55)/.45)
    B=B*(1-karis)+gr*karis; pus=S(.80,.99,v); B=B*(1-pus*.85)+gr*pus*.85; u=np.linspace(-1,1,ww)[None,:,None]; B+=.08*np.exp(-((u/.55)**2+((v-.42)/.33)**2))
    Image.fromarray((B.clip(0,1)*255).astype(np.uint8)).save(f'{O}/{ad}_Uzak.png')
arka('Nova','BG_NarAgaci.png',.14,0,(236,196,140),(232,170,120),(246,206,170),.35)
arka('Tempus','BG_FanuslarUlkesi.png',.0,0,(40,70,84),(84,62,110),(150,120,80),.55,4)
arka('Cin','BG_Kopru.png',.62,0,(110,120,200),(150,140,210),(200,190,236),.40)
arka('Anne','BG_EvKoridor.png',.36,0,(200,150,100),(226,176,120),(244,214,176),.35)
arka('Baba','BG_KagitGemiler.png',.70,0,(150,176,196),(176,196,206),(214,222,226),.45,5)
arka('Lumi','BG_Tavsan.png',.0,0,(170,150,206),(206,186,226),(236,220,240),.45,6)
# Kuş: parşömen tonlu sıcak karanlık
hh,ww=1612,1000; v=np.linspace(0,1,hh)[:,None,None]; u=np.linspace(-1,1,ww)[None,:,None]; rng=np.random.default_rng(7)
ust,alt=np.array((52,36,44),np.float32)/255,np.array((150,118,84),np.float32)/255; B=ust+(alt-ust)*v**1.3+.12*np.exp(-((u/.6)**2+((v-.45)/.35)**2))*np.array([1,.85,.6])
lif=np.array(Image.fromarray((rng.random((hh//8,ww//8))*255).astype(np.uint8)).resize((ww,hh),Image.BICUBIC).filter(ImageFilter.GaussianBlur(3))).astype(np.float32)/255
B=B*(.93+.12*lif[...,None]); Image.fromarray((B.clip(0,1)*255).astype(np.uint8)).save(f'{O}/Kus_Uzak.png')
# --- ortak küçük parçacıklar (beyaz; renk Unity'de verilir)
beyaz=lambda a:Image.fromarray(np.dstack([np.full(a.shape+(3,),255,np.uint8),(a.clip(0,1)*255).astype(np.uint8)]),'RGBA')
Y,X=np.mgrid[-1:1:256j,-1:1:256j].astype(np.float32)
yap=(np.abs(X)<.55*np.cos(np.clip(Y,-1,1)*np.pi/2)**.8).astype(np.float32); yap*= (1-.35*np.exp(-(X/.04)**2)); beyaz(np.array(Image.fromarray((yap*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)))/255.).save(f'{O}/Kart_Yaprak.png')
ta=np.clip(1-np.hypot(X/.62,(Y+.15)/.85),0,1)**.4*(1-S(.0,.1,-np.abs(X)+.0)); ta*=S(-1,-.6,Y)*(1-.3*np.exp(-(X/.05)**2)); beyaz(ta).save(f'{O}/Kart_Tac.png')
tu=(np.abs(X-.08*np.sin(Y*2))<.32*np.sqrt(np.clip(1-Y*Y,0,1)))*(1-.55*(np.abs(X)<.025))*(.75+.25*np.sin(Y*60+X*20)**2); beyaz(np.array(Image.fromarray((tu*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)))/255.).save(f'{O}/Kart_Tuy.png')
Y,X=np.mgrid[-1:1:512j,-1:1:512j].astype(np.float32); r=np.hypot(X,Y); t=np.arctan2(Y,X)
dis=.80+.07*S(-.2,.2,np.sin(t*14)); cark=((r<dis)&(r>.30)).astype(np.float32)*(1-((r>.48)&(r<.62)&(np.cos(t*6)>.55)))+((r<.14)&(r>.07)); beyaz(np.array(Image.fromarray((cark*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)))/255.).save(f'{O}/Kart_Cark.png')
ka=np.exp(-((r-.86)/.018)**2)+.6*np.exp(-((r-.78)/.01)**2)
for i in range(12): a=i*np.pi/6; ka+=np.exp(-(((X-np.cos(a)*.7)**2+(Y-np.sin(a)*.7)**2)/.0012))*(1.4 if i%3==0 else .7)
ka+=(np.abs(X*np.sin(.9)-Y*np.cos(.9))<.012)*(r<.5)+(np.abs(X*np.sin(-.6)-Y*np.cos(-.6))<.018)*(r<.36); beyaz(ka).save(f'{O}/Kart_Kadran.png')
# --- gözyaşı damlası (Lumi): üstü sivri, altı yuvarlak, ışıltılı
Y,X=np.mgrid[-1:1:128j,-1:1:128j].astype(np.float32); yy=(Y+1)/2; gen=.42*np.sqrt(np.clip(yy,0,1))*np.where(yy>.62,np.sqrt(np.clip(1-((yy-.62)/.38)**2,0,1)),1)
d=(np.abs(X)<gen).astype(np.float32); d=np.array(Image.fromarray((d*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)))/255.; d*=.55+.45*S(.2,.95,yy)+.5*np.exp(-(((X+.12)/.08)**2+((yy-.72)/.08)**2)); beyaz(d).save(f'{O}/Kart_Damla.png')
