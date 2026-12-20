# Kameraya gelen kurdele: renkler referanstaki kurdeleden alınır, altın işlemeler aynı yerlerine yakın çekim çözünürlüğünde yeniden çizilir.
import cv2,numpy as np
from kurdele_duz import duz
A='../../Assets/AniAgaci/Art/'; W,H=768,4096; S=2; w,h=W*S,H*S
uu=(np.arange(W)+.5)/W; vv=(np.arange(H)+.5)/H; U,V=np.meshgrid(uu,vv); U=U.astype(np.float32); V=V.astype(np.float32)
bl=lambda m,s:cv2.GaussianBlur(m,(0,0),s)
def grad(st): return np.stack([np.interp(V,[s[0] for s in st],[int(s[1][i:i+2],16) for s in st]) for i in(4,2,0)],-1).astype(np.float32)
c=grad([(0,'6a3f8c'),(.12,'8449a0'),(.3,'a855bd'),(.45,'c862c8'),(.58,'e676c4'),(.68,'f890bb'),(.8,'ffb0ba'),(.88,'e98cc6'),(1,'b667cc')])
rng=np.random.default_rng(3)
def nz(sx,sy): n=cv2.resize(rng.random((max(2,int(H/sy)),max(2,int(W/sx)))).astype(np.float32),(W,H),interpolation=cv2.INTER_CUBIC); return n-.5
c+=(nz(140,700)*34+nz(50,420)*16+nz(5,60)*7+nz(3,3)*4)[...,None]*np.array([.8,.7,1],np.float32)      # boya dokusu
# üstteki kıvrımlar (pililer)
for u0,u1,k,s in((.30,.22,.42,.035),(.66,.74,.5,.045),(.50,.50,.22,.05),(.86,.90,.25,.03)):
    x=u0+(u1-u0)*V/.3; c*=(1-k*np.exp(-((U-x)/s)**2)*np.clip(1-V/.30,0,1)**.8)[...,None]
    c+=(26*np.exp(-((U-x-s*1.8)/s)**2)*np.clip(1-V/.32,0,1))[...,None]
def cizim(fn):
    m=np.zeros((h,w),np.uint8); fn(m); return cv2.resize(m,(W,H),interpolation=cv2.INTER_AREA).astype(np.float32)/255
P=lambda u,v:(int(u*w*16),int(v*h*16))
def egri(m,pts,t0,t1=None,n=60):
    """Catmull-Rom eğrisi; kalınlık t0->ortada en kalın->t1 (piksel, son çözünürlükte)"""
    p=np.array(pts,float); q=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]); o=[]
    for i in range(1,len(q)-2):
        t=np.linspace(0,1,n)[:,None]; o.append(.5*((2*q[i])+(-q[i-1]+q[i+1])*t+(2*q[i-1]-5*q[i]+4*q[i+1]-q[i+2])*t**2+(-q[i-1]+3*q[i]-3*q[i+1]+q[i+2])*t**3))
    o=np.vstack(o); t1=t0 if t1 is None else t1
    for k,(u,v) in enumerate(o): cv2.circle(m,P(u,v),int(max(1,(t0+(t1-t0)*k/len(o)))*S*8),255,-1,cv2.LINE_AA,4)
def dolgu(m,pts): cv2.fillPoly(m,[np.array([P(*q) for q in pts],np.int32)],255,cv2.LINE_AA,4)
def ayna(pts,cx=.52): return [(2*cx-u,v) for u,v in pts]
def yaprak(a,b,k,n=24):   # a'dan b'ye badem biçimi
    a,b=np.array(a),np.array(b); d=b-a; nrm=np.array([-d[1]*H/W,d[0]*W/H]); t=np.linspace(0,1,n)
    return [tuple(a+d*x+nrm*k*np.sin(np.pi*x**.8)) for x in t]+[tuple(a+d*x-nrm*k*np.sin(np.pi*x**.8)) for x in t[::-1]]
# ---- zambak (fleur-de-lis)
def fleur(m):
    dolgu(m,yaprak((.52,.375),(.52,.312),.13)); dolgu(m,[(.52,.372),(.60,.402),(.535,.452),(.505,.452),(.44,.402)])
    for f in(lambda p:p,ayna):
        egri(m,f([(.535,.505),(.585,.462),(.66,.432),(.745,.440),(.775,.468),(.735,.484),(.70,.474)]),20,50); egri(m,f([(.53,.515),(.60,.528),(.655,.512),(.64,.498)]),16,34)
        egri(m,f([(.525,.498),(.56,.46),(.575,.43)]),16,6)
    cv2.ellipse(m,P(.52,.492),(int(.12*w*16),int(.0055*h*16)),0,0,360,255,-1,cv2.LINE_AA,4)
    dolgu(m,yaprak((.52,.498),(.52,.582),.11))
def fleurbos(m): dolgu(m,yaprak((.52,.445),(.52,.388),.16)); dolgu(m,yaprak((.52,.515),(.52,.552),.10))
def noktalar(m):
    for v in(.205,.232,.255,.275,.293): dolgu(m,yaprak((.52,v-.006),(.52,v+.006),.45))
    for v in(.600,.618,.634): dolgu(m,yaprak((.52,v-.005),(.52,v+.005),.45))
# ---- etek bordürü: soldan sağa inen bant
bt=lambda u:.645+.085*u-.03*np.sin(np.pi*u); bb=lambda u:.755+.075*u-.02*np.sin(np.pi*u)
def bant(m): q=np.linspace(0,1,60); dolgu(m,[(u,bt(u)) for u in q]+[(u,bb(u)) for u in q[::-1]])
B=lambda u,s:(u,bt(u)+(bb(u)-bt(u))*s)
def bantciz(m):
    q=np.linspace(0,1,80)
    for s,t in((0,14),(.09,5),(1,14),(.91,5)): egri(m,[B(u,s) for u in q],t,n=4)
def sarmal(m):
    for k,x in enumerate((.13,.36,.59,.82)):
        z=1 if k%2==0 else -1; y=lambda s:.5+(s-.5)*z
        egri(m,[B(x-.10,y(.84)),B(x-.085,y(.45)),B(x-.01,y(.17)),B(x+.07,y(.30)),B(x+.06,y(.58)),B(x,y(.62)),B(x-.015,y(.45))],17,9)
        egri(m,[B(x-.06,y(.80)),B(x+.02,y(.86)),B(x+.09,y(.72)),B(x+.11,y(.5))],12,5); dolgu(m,yaprak(B(x+.065,y(.66)),B(x+.125,y(.86)),.22)); dolgu(m,yaprak(B(x-.02,y(.30)),B(x+.035,y(.42)),.25))
def dalcik(m):   # bandın üst solunda yükselen dal
    egri(m,[(.17,.655),(.205,.625),(.18,.600),(.195,.575)],14,6)
    for a,b in(((.20,.63),(.275,.613)),((.185,.607),(.255,.590)),((.185,.598),(.235,.572)),((.20,.64),(.30,.648))): dolgu(m,yaprak(a,b,.2))
def kuyruk(m):
    for z in(lambda p:p,lambda p:ayna(p,.5)): egri(m,z([(.5,.865),(.60,.872),(.70,.888),(.66,.905),(.58,.898)]),16,26)
    dolgu(m,yaprak((.5,.872),(.5,.925),.12))
    for v in(.94,.955): dolgu(m,yaprak((.5,v-.005),(.5,v+.005),.45))
def renk(c,m,k,op=1): return c*(1-(m*op)[...,None])+np.array([int(k[i:i+2],16) for i in(4,2,0)],np.float32)*(m*op)[...,None]
def isleme(c,m,ic='fff1bd',kontur='e0743a',kal=3.0,hale='ff9a70'):
    c=renk(c,np.clip(bl(m,22)*1.3,0,1),hale,.40); d=np.clip(bl(m,kal)*2.6,0,1); c=renk(c,d,kontur,.85)
    hi=np.clip(m-.55*np.roll(bl(m,5),(5,4),(0,1)),0,1); return renk(renk(c,m,'ffd98a'),np.clip(m*(.35+hi),0,1),ic)
# kenar şeritleri
sol=np.clip((.115-U)/.004,0,1); sag=np.clip((U-.885)/.004,0,1); c=renk(c,np.maximum(sol,sag),'ffb7a6',.42)
b=cizim(bant); c=renk(c,b,'ffdcb0',.86); c+=(nz(60,60)*14*b)[...,None]; c=renk(c,cizim(sarmal),'e0683a',.95); c=isleme(c,cizim(bantciz),kal=2)
c=renk(c,cizim(dalcik),'ef7c45',.95)
ust=np.clip((V-.05)/.08,0,1)
c=isleme(c,np.maximum(np.exp(-((U-.125)/.009)**4),np.exp(-((U-.875)/.009)**4))*(.35+.65*ust)*(1-b),'ffd9a0','d9653c',2.5)
f=np.clip(cizim(fleur)-cizim(fleurbos),0,1); c=isleme(c,f); c=isleme(c,cizim(noktalar),kal=2.2); c=isleme(c,cizim(kuyruk),kal=2.2)
ken=np.maximum(np.clip((.040-U)/.004,0,1),np.clip((U-.960)/.004,0,1)); c=isleme(c,ken,'fff0cf','e5794a',2.5)
c=renk(c,np.maximum(np.clip((.009-U)/.003,0,1),np.clip((U-.991)/.003,0,1)),'4a2238',.85)
altin=np.clip(f+ken+cizim(bantciz)+cizim(noktalar),0,1)
ip=np.sin((U*W*.75+V*H*.42))*.5+np.sin(U*W*.09-V*H*.021)*.5; c*=(1-altin*(.06+.07*ip)*np.array([[[1.9,1.15,.6]]],np.float32).transpose(2,0,1)[...,0:1].squeeze()[:,None,None]).transpose(1,2,0)      # iplik dokusu
cv2.imwrite(A+'Agac_AnaKurdele.png',np.dstack([np.clip(c,0,255),altin*255]).round().astype(np.uint8))           # alfa = altın maskesi
o=duz(256,1024,pay=.02).astype(np.float32); o=cv2.resize(o,(512,2048),interpolation=cv2.INTER_CUBIC)
cv2.imwrite(A+'Agac_AnaKurdele_Orijinal.png',np.clip(o,0,255).astype(np.uint8))
# ---- kristal sarkıt
w2,h2=320,960; m=np.zeros((h2*2,w2*2,4),np.float32)
def fp(pts,k,a=1.): cv2.fillPoly(m,[np.array([(x*w2*2,y*h2*2) for x,y in pts],np.int32)],tuple(int(k[i:i+2],16) for i in(4,2,0))+(255*a,),cv2.LINE_AA)
t,l,r,bt2,ct=(.5,.22),(.10,.48),(.90,.48),(.5,.80),(.5,.50)
def el(cx,cy,rx,ry,k): cv2.ellipse(m,(int(cx*w2*2),int(cy*h2*2)),(int(rx*w2*2),int(ry*h2*2)),0,0,360,tuple(int(k[i:i+2],16) for i in(4,2,0))+(255,),-1,cv2.LINE_AA)
fp([(.485,.0),(.515,.0),(.515,.23),(.485,.23)],'d9793a'); 
for cy,rx,ry in((.07,.10,.030),(.165,.075,.024),(.865,.12,.036),(.955,.065,.022)): el(.5,cy,rx+.025,ry+.009,'a8482c'); el(.5,cy,rx,ry,'ffc24f'); el(.46,cy-.008,rx*.45,ry*.4,'fff0b8')
fp([(.5,.195),(.03,.48),(.5,.825),(.97,.48)],'c8603c'); fp([(.5,.205),(.055,.48),(.5,.815),(.945,.48)],'fff2dc')
il,ir=(.33,.47),(.66,.47)
fp([t,l,il],'c9a2ee'); fp([t,il,(.5,.53)],'7a49c4'); fp([t,(.5,.53),ir],'f7dcff'); fp([t,ir,r],'9a62d2'); fp([l,il,bt2],'e98be0'); fp([il,(.5,.53),bt2],'d04fc9'); fp([(.5,.53),ir,bt2],'f4a4e6'); fp([ir,r,bt2],'ffd9f2')
m=cv2.resize(m,(w2,h2),interpolation=cv2.INTER_AREA); al=m[...,3:]/255; m[...,:3]=np.where(al>0,m[...,:3]/np.maximum(al,1e-3)*1,[60,110,200]); m[...,:3]=np.where(al>.99,m[...,:3],np.clip(m[...,:3],0,255))
cv2.imwrite(A+'Agac_Kristal.png',np.clip(m,0,255).astype(np.uint8))
T='C:/Users/busra/AppData/Local/Temp/claude/s/154471061100/scratchpad/'
p=cv2.resize(np.clip(c,0,255).astype(np.uint8),(300,1600),interpolation=3); q=cv2.resize(np.clip(o,0,255).astype(np.uint8),(300,1600)); k=np.full((1600,200,3),90,np.uint8); kk=cv2.resize(np.clip(m,0,255).astype(np.uint8),(200,600)); aa=kk[...,3:]/255.; k[:600]=kk[...,:3]*aa+k[:600]*(1-aa)
cv2.imwrite(T+'doku.png',np.hstack([p,q,k])); cv2.imwrite(T+'doku2.png',np.clip(c[1200:2500],0,255).astype(np.uint8))
