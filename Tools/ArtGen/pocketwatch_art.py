import math,sys,numpy as np,cv2
OUT='./'
K=10; SS=2; S=K*SS                       # 1 birim = eski 1/32 dunya birimi; katman cozunurlugu 10 px/birim
rng=np.random.default_rng(859)
def hx(s): return np.array([int(s[i:i+2],16) for i in(0,2,4)],np.float32)/255
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def grad(v,stops):
    xs=[s[0] for s in stops]; cs=np.array([hx(s[1]) for s in stops]); return np.stack([np.interp(v,xs,cs[:,i]) for i in range(3)],-1).astype(np.float32)
def blur(a,s): return cv2.GaussianBlur(a.astype(np.float32),(0,0),s*S,borderType=cv2.BORDER_REPLICATE)
def noise(sh,cell,oct=3):
    o=np.zeros(sh,np.float32); am=1
    for i in range(oct):
        c=max(1,cell*S/2**i); g=rng.standard_normal((int(sh[0]/c)+3,int(sh[1]/c)+3)).astype(np.float32)
        o+=am*cv2.resize(g,(sh[1],sh[0]),interpolation=cv2.INTER_CUBIC); am*=.5
    return o/1.6
def grid(w,h,cx,cy):
    x=(np.arange(w*S)+.5)/S-cx; y=h-(np.arange(h*S)+.5)/S-cy; return np.meshgrid(x.astype(np.float32),y.astype(np.float32))
class Cv:                                # vektor sekil -> maske
    def __init__(s,w,h,cx,cy): s.w,s.h,s.cx,s.cy=w,h,cx,cy; s.m=np.zeros((h*S,w*S),np.uint8)
    def p(s,x,y): return int(round((x+s.cx)*S*16)),int(round((s.h-y-s.cy)*S*16))
    def poly(s,pts,v=255): cv2.fillPoly(s.m,[np.array([s.p(*q) for q in pts],np.int32)],v,cv2.LINE_AA,4)
    def disc(s,x,y,r,v=255): cv2.circle(s.m,s.p(x,y),int(r*S*16),v,-1,cv2.LINE_AA,4)
    def curve(s,pts,w0,w1,xf=lambda x,y:(x,y)):
        n=len(pts)
        for i,(x,y) in enumerate(pts): s.disc(*xf(x,y),w0+(w1-w0)*i/(n-1))
def bevel(m,w,ht,rnd=True):              # maske -> kabartma yuksekligi
    d=cv2.distanceTransform((m>127).astype(np.uint8),cv2.DIST_L2,5)/S; t=np.clip(d/w,0,1)
    return ht*(np.sqrt(1-(1-t)**2) if rnd else t)
GOLD=[(0,'1a0a05'),(.14,'45200b'),(.30,'8c4410'),(.45,'cf7920'),(.58,'f4a13c'),(.72,'ffc566'),(.86,'ffe3a8'),(1,'fffcf2')]
def shade(h,rot=0,ao=.9,stops=GOLD,rough=.0035,shadow=True):
    h=h.astype(np.float32); h2=h+noise(h.shape,.35,2)*rough+noise(h.shape,5,2)*rough*2
    gy,gx=np.gradient(blur(h2,.045)*S); gy=-gy; n=1/np.sqrt(gx*gx+gy*gy+1); nx,ny,nz=-gx*n,-gy*n,n
    c,s=math.cos(rot),math.sin(rot); wx,wy=nx*c-ny*s,nx*s+ny*c     # yerel -> dunya
    rx,ry,rz=2*nz*wx,2*nz*wy,2*nz*nz-1
    def lob(d,a,b): d=np.array(d)/np.linalg.norm(d); return sm(a,b,rx*d[0]+ry*d[1]+rz*d[2])
    dif=np.clip(wx*-.5+wy*.62+nz*.6,0,1)
    v=.10+.42*dif+.16*(ry*.75-rx*.45)+.50*lob((-.5,.68,.55),.78,.95)+.16*lob((-.15,.95,.1),.82,.96)+.28*lob((.75,-.45,.45),.84,.96)-.15*lob((.2,-.85,.3),.6,.95)-.10*lob((.95,.25,.0),.75,.98)
    occ=np.clip(blur(h,.55)-h,0,None)*.55+np.clip(blur(h,.18)-h,0,None)*1.2; v=v-ao*occ
    if shadow:
        lx,ly=-.63*c+.78*s,.63*s+.78*c; sh=np.zeros_like(h)
        for t in np.arange(.15,2.4,.22):
            M=np.float32([[1,0,-lx*t*S],[0,1,ly*t*S]]); sh=np.maximum(sh,cv2.warpAffine(h,M,(h.shape[1],h.shape[0]))-h-t*.8)
        v=v*(1-.6*sm(0,.5,blur(sh,.1)))
    v=v*1.22+.07+noise(h.shape,7,3)*.018
    return grad(np.clip(v,0,1),stops),(wx,wy,nz)
TQ=[(0,'032326'),(.22,'08605f'),(.45,'18a89f'),(.68,'4fd8c8'),(.9,'a4f1e2'),(1,'f4fffb')]
def gem(X,Y,cx,cy,r,rot=0):              # kabosan turkuaz, damarli
    x,y=(X-cx)/r,(Y-cy)/r; q=x*x+y*y; z=np.sqrt(np.clip(1-q,0,1)); c,s=math.cos(rot),math.sin(rot); wx,wy=x*c-y*s,x*s+y*c
    d=np.clip(wx*-.5+wy*.62+z*.6,0,1); v=.16+.46*d+.20*sm(.25,1,wx*.6-wy*.7)*sm(1.02,.55,q)
    v-=.30*sm(.72,1,q)
    rgb=grad(v,TQ); vn=np.abs(noise(X.shape,1.5,3)+.15); vein=(1-sm(.015,.07,vn))*.6
    rgb=rgb*(1-vein[...,None])+hx('2f2413')*vein[...,None]
    sp=sm(.30,.20,np.hypot((wx+.36)/1.25,wy-.42))*.95+.45*sm(.10,.05,np.hypot(wx+.02,wy-.62)); rgb=rgb*(1-sp[...,None])+sp[...,None]*hx('f6fffc')
    return rgb,sm(1.0,1-1.6/(r*S),np.sqrt(q))
def over(b,rgb,a): a=a[...,None]; return b*(1-a)+rgb*a
def edge(rgb,m,w=.16,col='140904',k=.85):  # temiz dis kontur
    d=cv2.distanceTransform((m>127).astype(np.uint8),cv2.DIST_L2,5)/S; return over(rgb,hx(col),k*sm(w*1.7,w*.5,d))
def out(n,rgb,a):
    a=np.clip(a,0,1).astype(np.float32); pm=np.dstack([np.clip(rgb,0,1)*a[...,None],a]).astype(np.float32)
    pm=cv2.resize(pm,(a.shape[1]//SS,a.shape[0]//SS),interpolation=cv2.INTER_AREA); L[n]=pm
    al=pm[...,3:]; st=np.dstack([(pm[...,:3]/np.maximum(al,1e-4))[...,::-1],al]); cv2.imwrite(OUT+'layers/'+n+'.png',(np.clip(st,0,1)*255+.5).astype(np.uint8))
L={}
def ringmask(D,a,b): e=.7/S; return sm(a-e,a+e,D)*sm(b+e,b-e,D)
def body():
    X,Y=grid(96,96,48,48); D=np.hypot(X,Y); A=np.arctan2(X,Y)     # A: 12'den saat yonunde
    cv=Cv(96,96,48,48); R0=40.15
    for k in range(8):
        a0=k*math.pi/4
        for mir in(1,-1):
            xf=lambda s,t:((R0+t)*math.sin(a0+mir*s/R0),(R0+t)*math.cos(a0+mir*s/R0))
            T=np.linspace(0,1,90)
            stem=[(1.0+10.6*t,1.25*math.sin(t*2*math.pi*1.15+.55)*(1-.15*t)) for t in T]; cv.curve(stem,.40,.24,xf)
            def spir(cx,cy,r,st,turn,w):
                cv.curve([(cx+r*(1-.82*t)*math.cos(st+turn*t),cy+r*(1-.82*t)*math.sin(st+turn*t)) for t in T],w,w*.55,xf); cv.disc(*xf(cx,cy),w*1.25)
            spir(3.15,-.55,1.28,1.9,-7.2,.27); spir(7.6,.62,1.28,-1.6,7.2,.27); spir(10.9,-.75,.85,1.7,-6.2,.22)
            def leaf(x,y,ang,ln,w):
                cv.poly([xf(x+math.cos(ang)*ln*t-math.sin(ang)*w*math.sin(math.pi*t**.75)*sg,y+math.sin(ang)*ln*t+math.cos(ang)*w*math.sin(math.pi*t**.75)*sg) for sg,r in((1,T),(-1,T[::-1])) for t in r])
            for q in((5.2,1.1,.6,1.7,.38),(5.4,-.9,-.5,1.7,.40),(9.6,1.0,.5,1.6,.34),(1.2,1.35,.25,1.8,.36),(1.1,-1.6,-.1,1.6,.32)): leaf(*q)
        xf=lambda s,t:((R0+t)*math.sin(a0+s/R0),(R0+t)*math.cos(a0+s/R0))
        for g in range(-2,3):                                       # orta palmet
            an=math.pi/2+g*.62; ln=2.5-abs(g)*.32; pts=[]
            for sg,r in((1,np.linspace(0,1,30)),(-1,np.linspace(1,0,30))):
                for t in r: w=.42*math.sin(math.pi*t**.7); pts.append(xf(math.cos(an)*ln*t-math.sin(an)*w*sg,-1.2+math.sin(an)*ln*t+math.cos(an)*w*sg))
            cv.poly(pts)
        cv.disc(*xf(0,-1.45),.55)
    band=ringmask(D,38.0,42.45); scr=cv.m.astype(np.float32)/255*band
    tor=lambda c,w,ht:ht*np.sqrt(np.clip(1-((D-c)/w)**2,0,1))
    h=np.full(D.shape,.15,np.float32)
    h=np.maximum(h,tor(44.95,1.75,1.9)); h-=.09*np.exp(-((D-44.3)/.10)**2)
    rope=.5+.5*np.cos(A*168+(D-42.85)*2.2); h=np.where(np.abs(D-42.85)<.48,np.maximum(h,.35+tor(42.85,.5,.5)*(.55+.45*rope)),h)
    h=np.maximum(h,bevel(cv.m,.42,.72)*(scr>.02)+.0)
    h=np.where((D>37.45)&(D<38.1),np.maximum(h,tor(37.78,.34,.7)),h)
    n=132; st=2*math.pi/n; ba=(np.mod(A+st/2,st)-st/2)*36.75; bd=np.hypot(ba,D-36.75); h=np.where(bd<.80,np.maximum(h,.85*np.sqrt(np.clip(1-(bd/.80)**2,0,1))),h)
    h=np.where(D<36.0,np.maximum(h,tor(35.65,.4,.45)),h)
    gp=[(R0*math.sin(math.radians(22.5+45*i)),R0*math.cos(math.radians(22.5+45*i))) for i in range(8)]
    for gx,gy in gp:
        d=np.hypot(X-gx,Y-gy); an=np.arctan2(Y-gy,X-gx); near=d<3.95
        h=np.where(near,.2,h); h=np.where(near,np.maximum(h,1.15*np.sqrt(np.clip(1-((d-2.95)/.5)**2,0,1))),h)
        pb=np.hypot((np.mod(an+math.pi/18,math.pi/9)-math.pi/18)*3.62,d-3.62); h=np.where(near&(pb<.36),np.maximum(h,.3+.36*np.sqrt(np.clip(1-(pb/.36)**2,0,1))),h)
    rgb,_=shade(h)
    fl=band*(1-sm(.15,.6,scr))                                     # mine zemin
    en=grad(np.clip(.42+.22*(-X*.6+Y*.8)/42+noise(D.shape,1.1,3)*.05,0,1),[(0,'020e14'),(.5,'08303a'),(1,'125660')]); occ=np.clip(1-1.1*blur(scr,.35),.35,1); en*=occ[...,None]
    for gx,gy in gp: fl=fl*sm(3.85,3.95,np.hypot(X-gx,Y-gy))
    rgb=over(rgb,en,fl)
    for gx,gy in gp:
        g,a=gem(X,Y,gx,gy,2.62); rgb=over(rgb,g,a)
    al=ringmask(D,35.3,46.75); rgb=over(rgb,hx('140803'),.9*np.maximum(sm(46.35,46.7,D),sm(35.6,35.35,D)))
    out('Body',rgb,al)
def glyphs(cv,txt,cx,cy,H,xs=1):
    W={'I':2.15,'V':4.7,'X':4.7}; tot=sum(W[c] for c in txt)*xs; x=cx-tot/2; h=H/2; sr=.42
    for c in txt:
        w=W[c]*xs; m=x+w/2
        P=lambda q:cv.poly([(m+a*xs,cy+b) for a,b in q])
        def ser(u,y,hw): P([(u-hw,y),(u+hw,y),(u+hw,y+(sr if y<0 else -sr)),(u-hw,y+(sr if y<0 else -sr))])
        if c=='I': P([(-.52,-h),(.52,-h),(.52,h),(-.52,h)]); ser(0,-h,.98); ser(0,h,.98)
        if c=='V':
            P([(-2.0,h),(-.85,h),(.42,-h),(-.12,-h)]); P([(1.35,h),(1.85,h),(.30,-h),(-.12,-h)]); ser(-1.43,h,.98); ser(1.6,h,.72)
        if c=='X':
            P([(-1.95,h),(-.75,h),(1.95,-h),(.75,-h)]); P([(1.3,h),(1.8,h),(-1.3,-h),(-1.8,-h)]); ser(-1.35,h,.95); ser(1.55,h,.68); ser(-1.55,-h,.68); ser(1.35,-h,.95)
        x+=w
ROM=['XII','I','II','III','IV','V','VI','VII','VIII','IX','X','XI']
def dial():
    X,Y=grid(80,80,40,40); D=np.hypot(X,Y); A=np.arctan2(X,Y)
    rgb=grad(D/38,[(0,'155a62'),(.3,'0d434e'),(.46,'09323d'),(.62,'07262f'),(.85,'061f28'),(1,'03141b')])
    # ince giyose merkez (dusuk kontrast) ve saten isin
    g=np.sin(A*36+D*.42)*np.sin(A*36-D*.42); c=sm(16.8,16.2,D)
    rgb*=(1+c*.17*g)[...,None]; rgb*=(1+.10*np.cos(2*(A+.7))*sm(0,6,D)*(1-.4*c))[...,None]
    rgb*=(1+(1-c)*.035*np.sin(D*9))[...,None]; rgb*=(1+noise(D.shape,.5,2)*.018)[...,None]
    cv=Cv(80,80,40,40)
    for i in range(12):
        a=i*math.pi/6; glyphs(cv,ROM[i],24.75*math.sin(a),24.75*math.cos(a),6.9,.92 if ROM[i]=='VIII' else 1)
    for k in range(60):
        a=k*math.pi/30; s,c_=math.sin(a),math.cos(a); r0,r1,w=(32.0,34.1,.27) if k%5==0 else (32.4,33.7,.15)
        cv.poly([(r*s+o*c_,r*c_-o*s) for r,o in((r0,-w),(r1,-w),(r1,w),(r0,w))])
    h=bevel(cv.m,.34,.42); m=cv.m.astype(np.float32)/255
    for r,w in((16.9,.22),(31.25,.16),(34.75,.2)): rm=ringmask(D,r-w,r+w); m=np.maximum(m,rm); h=np.maximum(h,.4*np.sqrt(np.clip(1-((D-r)/w)**2,0,1)))
    sh=blur(np.roll(m,(int(.45*S),int(.35*S)),(0,1)),.16); rgb*=(1-.62*sh*(1-m))[...,None]
    au,_=shade(h,ao=.2,rough=.003,shadow=False); au=au*.45+hx('ffdaa2')*.64; rgb=over(rgb,au,m)
    inner=sm(31.0,36.6,np.hypot(X-1.2,Y+1.6)); rgb*=(1-.72*inner)[...,None]      # kasanin kadrana dusen golgesi
    rgb+= (.05*sm(26,35,np.hypot(X+3,Y-4))*sm(.1,1,(X*.6-Y*.8)/36))[...,None]*hx('6fe0d4')
    out('Dial',rgb,sm(38.0,37.9,D))
def hand(n,w,hh,cx,cy,draw,ang,mat='gold'):
    cv=Cv(w,hh,cx,cy); draw(cv); rot=-math.radians(ang); m=cv.m.astype(np.float32)/255
    h=blur(bevel(cv.m,.75,.8),.09); rgb,_=shade(h,rot=rot,ao=.15,rough=.004,shadow=False,stops=GOLD if mat=='gold' else TQ)
    if mat=='tq': rgb=rgb*.45+hx('5fe6d6')*.55
    rgb=edge(rgb,cv.m,.07 if mat=='tq' else .085,k=.45 if mat=='tq' else .8)
    c,s=math.cos(-rot),math.sin(-rot); ox,oy=.55*c+.75*s,.55*s-.75*c
    if n=='SecondHand': ox=oy=0
    sh=blur(cv2.warpAffine(m,np.float32([[1,0,ox*S],[0,1,-oy*S]]),(m.shape[1],m.shape[0])),.28)*.55
    al=m+sh*(1-m); return rgb*(m/np.maximum(al,1e-4))[...,None],al,cv
def taper(cv,y0,y1,w0,w1): cv.poly([(-w0,y0),(w0,y0),(w1,y1),(-w1,y1)])
def hands():
    def hour(cv):
        taper(cv,-4,-.5,.55,.75); cv.disc(0,-4,.8); cv.disc(0,0,2.1); taper(cv,0,7.0,.82,.60); cv.disc(0,8.6,2.45); 
        cv.poly([(-1.0,10.6),(-1.25,11.4),(-.5,12.6),(0,15.1),(.5,12.6),(1.25,11.4),(1.0,10.6)]); cv.disc(.25,8.75,1.45,0)
    def minute(cv):
        taper(cv,-5,-.5,.42,.62); cv.disc(0,-5,.7); cv.disc(0,0,1.9); taper(cv,0,12.6,.66,.40); cv.disc(0,14.0,1.95)
        cv.poly([(-.7,15.6),(-.9,16.3),(-.36,17.2),(0,20.2),(.36,17.2),(.9,16.3),(.7,15.6)]); cv.disc(.2,14.1,1.15,0)
    r,a,_=hand('HourHand',9,31,4.5,7.5,hour,269.5); out('HourHand',r,a)
    r,a,_=hand('MinuteHand',9,46,4.5,8.5,minute,354); out('MinuteHand',r,a)
    def sec(cv):
        taper(cv,-6.5,33.6,.50,.20); cv.poly([(-.95,-8),(.95,-8),(.6,-4.2),(-.6,-4.2)]); cv.disc(0,-7.6,1.0); cv.disc(0,0,1.45); cv.disc(0,27.6,.72)
    r,a,_=hand('SecondHand',7,48,3.5,9.5,sec,0,'tq'); X,Y=grid(7,48,3.5,9.5); D=np.hypot(X,Y)
    au,_=shade(1.0*np.sqrt(np.clip(1-((D-.95)/.5)**2,0,1)),ao=.2,shadow=False); r=over(r,au,sm(1.46,1.40,D)); out('SecondHand',r,a)
    X,Y=grid(7,7,3.5,3.5); D=np.hypot(X,Y); h=np.where(D<2.9,1.6*np.sqrt(np.clip(1-(D/3.2)**2,0,1)),0); h=np.where(np.abs(D-1.45)<.35,h+.35*np.sqrt(np.clip(1-((D-1.45)/.35)**2,0,1)),h)
    rgb,_=shade(h,ao=.4,shadow=False); g,ga=gem(X,Y,0,0,1.2); rgb=over(rgb,g,ga); rgb=over(rgb,hx('140803'),.85*sm(2.65,2.85,D)); m=sm(2.95,2.87,D)
    sh=sm(3.5,2.6,np.hypot(X-.25,Y+.3))*.5; al=m+sh*(1-m); out('CenterCap',rgb*(m/np.maximum(al,1e-4))[...,None],al)
def glass():
    X,Y=grid(84,84,42,42); D=np.hypot(X,Y); a=np.zeros_like(D); u=-X*.6+Y*.8; v=X*.8+Y*.6
    cres=sm(33.6,33.2,D)*sm(34.6,35.4,np.hypot(X-4.2,Y+5.6)); a+=cres*(.10+.30*sm(22,34,u))*sm(27,12,np.abs(v+1))
    wn=sm(31.2,31.0,D)*sm(29.2,29.4,D)*sm(.0,.4,11-np.abs(v+3))*(u>0); a+=wn*.20
    low=sm(33.7,33.3,D)*sm(33.0,33.9,np.hypot(X+1.1,Y-1.4)); a+=low*.34*sm(16,6,np.abs(v-2))*(u<0)
    a+=.16*sm(32.6,35.4,D); a+=.05*sm(-8,30,u)*sm(34,30,D)*sm(.0,.25,12+.9*v+u*.25-6)
    rgb=np.ones(D.shape+(3,),np.float32)*hx('e6fbf7'); out('Glass',rgb,np.clip(a,0,.6)*sm(35.6,35.4,D))
def crown():
    X,Y=grid(20,28,10,0); h=np.zeros_like(X); m=np.zeros_like(X); R=lambda x0,y0,y1,r:sm(x0+.03,x0-.03,np.abs(X))*sm(y0-.03,y0+.03,Y)*sm(y1+.03,y1-.03,Y)
    def add(mk,hh): nonlocal h,m; h=np.where(mk>.5,np.maximum(h,hh),h); m=np.maximum(m,mk)
    cyl=lambda r:r*np.sqrt(np.clip(1-(X/r)**2,0,1))
    add(R(3.7,0,3.4,0),cyl(3.75)*.8); add(R(4.6,2.6,3.9,0),cyl(4.65)*.85+.5*np.sqrt(np.clip(1-((Y-3.25)/.7)**2,0,1)))
    w=7.1-.9*(np.abs(Y-7.7)/3.9)**4; k=sm(w+.03,w-.03,np.abs(X))*R(9,3.9,11.6,0); ang=np.arcsin(np.clip(X/7.2,-1,1))
    kn=cyl(7.2)*.75+.30*np.abs(np.cos(ang*13))*sm(3.8,3.0,np.abs(Y-7.7)) -.9*(np.abs(Y-7.7)/3.9)**4; add(k,kn)
    b=R(7.15,6.75,8.75,0); h=np.where((b>.5),cyl(7.3)*.75+.55,h)
    add(R(3.6,11.4,12.6,0),cyl(3.65)*.8+.4*np.sqrt(np.clip(1-((Y-12)/.65)**2,0,1))); add(R(2.7,12.4,14.6,0),cyl(2.75)*.8)
    x,y=X,Y-20.4; th=np.arctan2(y/5.35,x/7.1); ex,ey=7.1*np.cos(th),5.35*np.sin(th); d=np.hypot(x-ex,y-ey); t=1.62
    tb=sm(t+.03,t-.03,d); hh=1.7*np.sqrt(np.clip(1-(d/t)**2,0,1)); sg=np.where(x*x/50+y*y/28>1,1,-1)*d
    hh-=.10*np.exp(-((sg-.75)/.09)**2)+.10*np.exp(-((sg+.75)/.09)**2); hh+=.10*np.cos(th*44)*sm(.6,.4,np.abs(sg)); add(tb,hh+.9)
    rgb,_=shade(h,ao=.35); rgb=edge(rgb,(m*255).astype(np.uint8),.13)
    for gx in(-4.3,0,4.3):
        r=.95 if gx==0 else .7; D=np.hypot(X-gx,Y-7.75); au,_=shade(.6*np.sqrt(np.clip(1-((D-r)/.28)**2,0,1)),shadow=False); rgb=over(rgb,au,sm(r+.3,r+.24,D)); g,a=gem(X,Y,gx,7.75,r); rgb=over(rgb,g,a)
    out('Crown',rgb,m)
def links():
    q=math.sqrt(.5)
    for right in(0,1):
        ax,ay=(q,-q) if not right else (-q,-q)
        X,Y=grid(15,15,7.5,7.5); u=X*ax+Y*ay; v=X*-ay+Y*ax
        uu=np.sign(u)*np.maximum(np.abs(u)-2.6,0); d=np.hypot(uu,v); e=d-3.3; w=1.28
        th=np.where(np.abs(u)<2.6,u*1.0,2.6*np.sign(u)+np.arctan2(uu,np.abs(v))*3.3)
        h=1.5*np.sqrt(np.clip(1-(e/w)**2,0,1)); h-=.13*(np.exp(-((e-.42)/.08)**2)+np.exp(-((e+.42)/.08)**2)); h+=.10*np.cos(th*5.2)*sm(.36,.2,np.abs(e))
        m=sm(w+.03,w-.03,np.abs(e)); rgb,_=shade(h,ao=.3); rgb=edge(rgb,(m*255).astype(np.uint8),.14); out('LinkA'+('_R' if right else ''),rgb,m)
        uu=np.maximum(np.abs(u)-4.0,0); d=np.hypot(uu,v); w=1.5; h=1.75*np.sqrt(np.clip(1-(d/w)**2,0,1))+.5
        h-=.12*(np.exp(-((np.abs(v)-.55)/.08)**2)); h+=.09*np.cos(u*5.2)*sm(.5,.35,np.abs(v)); m=sm(w+.03,w-.03,d); h=h*(m>.5)
        rgb,_=shade(h,ao=.3); rgb=edge(rgb,(m*255).astype(np.uint8),.14); out('LinkB'+('_R' if right else ''),rgb,m)
    X,Y=grid(17,17,8.5,8.5); D=np.hypot(X,Y); cv=Cv(17,17,8.5,8.5)
    for ring,(n,ln,wd,of) in enumerate(((8,7.6,1.75,0),(8,7.0,1.2,math.pi/8))):
        for i in range(n):
            a=i*2*math.pi/n+of; T=np.linspace(0,1,40); pts=[(math.sin(a)*ln*t+math.cos(a)*wd*math.sin(math.pi*t**1.3)*s,math.cos(a)*ln*t-math.sin(a)*wd*math.sin(math.pi*t**1.3)*s) for s,r in((1,T),(-1,T[::-1])) for t in r]; cv.poly(pts)
    A=np.arctan2(X,Y); h=bevel(cv.m,1.5,1.2)-.18*np.abs(np.cos(A*4))**40*(D>3.4); h=np.where(D<3.9,np.maximum(h,.9+1.0*np.sqrt(np.clip(1-((D-3.1)/.75)**2,0,1))),h)
    pb=np.hypot((np.mod(A+math.pi/20,math.pi/10)-math.pi/20)*4.15,D-4.15); h=np.where(pb<.5,np.maximum(h,1.0+.5*np.sqrt(np.clip(1-(pb/.5)**2,0,1))),h)
    m=np.maximum(cv.m/255.,sm(4.4,4.3,D)).astype(np.float32); rgb,_=shade(h,ao=.35); rgb=edge(rgb,(m*255).astype(np.uint8),.14); g,a=gem(X,Y,0,0,2.75); rgb=over(rgb,g,a); out('Mount',rgb,m)
    X,Y=grid(104,104,52,52); out('Shadow',np.zeros(X.shape+(3,),np.float32),sm(50,41,np.hypot(X,Y)))
def background():
    H,W=1080,1920; y,x=np.mgrid[0:H,0:W].astype(np.float32); d=np.hypot((x-960)/1150,(y-480)/760)
    rgb=grad(np.clip(d,0,1),[(0,'134953'),(.3,'0c3640'),(.6,'06222b'),(.85,'04151c'),(1,'030f14')]); n=cv2.resize(rng.standard_normal((14,24)).astype(np.float32),(W,H),interpolation=cv2.INTER_CUBIC)
    rgb*=(1+.05*n)[...,None]; return np.clip(rgb+rng.normal(0,.0035,(H,W,1)).astype(np.float32),0,1)
def compose(deg=0,sec=20,lit=True,z=8,BG=None,crop=None):
    W,H=480*z,270*z; a=math.radians(deg); cx,cy=240,103; HH=71; c,s=math.cos(a),math.sin(a)
    hang=lambda ox,oy:(cx+ox*c-(oy-HH)*s,cy+HH+ox*s+(oy-HH)*c)
    top=cv2.resize(BG,(W,H),interpolation=cv2.INTER_CUBIC)
    def put(dst,n,x,y,ang,px=None,py=None,op=1):     # ang: saat yonunun tersi derece
        im=L[n]; h,w=im.shape[:2]; px=w/K/2 if px is None else px; py=h/K/2 if py is None else py
        t=math.radians(ang); k=z/K; cc,ss=k*math.cos(t),k*math.sin(t); ux,uy=px*K,h-py*K; X0,Y0=x*z,H-y*z
        R=int(math.hypot(w,h)*k)+4; x0,y0=max(0,int(X0)-R),max(0,int(Y0)-R); x1,y1=min(W,int(X0)+R),min(H,int(Y0)+R)
        M=np.float32([[cc,ss,X0-x0-cc*ux-ss*uy],[-ss,cc,Y0-y0+ss*ux-cc*uy]]); 
        src=cv2.GaussianBlur(im,(0,0),.35/k) if k<.6 else im
        o=cv2.warpAffine(src,M,(x1-x0,y1-y0),flags=cv2.INTER_LINEAR)*op; dst[y0:y1,x0:x1]=dst[y0:y1,x0:x1]*(1-o[...,3:])+(o if dst.shape[2]==4 else o[...,:3])
    def light(rgb):
        yy,xx=np.mgrid[0:H,0:W].astype(np.float32); d=np.hypot((xx/z-240)/32+3,(135-yy/z)/32-2.6); k=np.clip((6-d)/5.5,0,1)**2
        o=np.empty_like(rgb)
        for i,(g,mm) in enumerate(zip((.72,.86,.9),(.25,.8,.75))): o[...,i]=np.clip(np.clip(rgb[...,i],0,1)**2.2*(.7*g**2.2+.55*mm**2.2*k),0,1)**(1/2.2)
        return o
    bgc=light(top) if lit else top; x,y=hang(4,-6); put(bgc,'Shadow',x,y,deg,op=.5)
    LY=np.zeros((H,W,4),np.float32)
    for right in(0,1):
        sg=1 if right else -1; ex,ey=hang(sg*7.5,.5+HH); sx,sy=cx+sg*90,262; N=15
        pts=[(sx+(ex-sx)*t,sy+(ey-sy)*t-math.sin(t*math.pi)*(3.2-sg*deg*.5)) for t in np.linspace(0,1,N+1)]
        for odd in(0,1):
            for i in range(odd,N,2):
                (x0,y0),(x1,y1)=pts[i],pts[i+1]; an=math.degrees(math.atan2(y1-y0,x1-x0)); base=-45 if not right else -135
                put(LY,('LinkB' if odd else 'LinkA')+('_R' if right else ''),(x0+x1)/2,(y0+y1)/2,an-base)
        put(LY,'Mount',sx,sy,0)
    for n,px,py,oy,ang in(('Crown',10,0,45,0),('Dial',40,40,0,0),('Body',48,48,0,0),('HourHand',4.5,7.5,0,269.5),('MinuteHand',4.5,8.5,0,354),('SecondHand',3.5,9.5,0,sec*6),('CenterCap',3.5,3.5,0,0)):
        x,y=hang(0,oy); put(LY,n,x,y,deg-ang,px,py)
    al=LY[...,3:]; col=LY[...,:3]/np.maximum(al,1e-4); col=light(col) if lit else col; r=bgc*(1-al)+col*al; x,y=hang(0,0); put(r,'Glass',x,y,deg); return np.clip(r,0,1)
def save(n,im): cv2.imwrite(OUT+n,(np.clip(im[...,::-1],0,1)*255+.5).astype(np.uint8))
def build():
    for f in(body,dial,hands,glass,crown,links): f()
NAMES={'Body':'Clock/PH_Clock_Body','Dial':'Clock/PH_Clock_Dial','HourHand':'Clock/PH_Clock_HourHand','MinuteHand':'Clock/PH_Clock_MinuteHand','SecondHand':'Clock/PH_Clock_SecondHand','CenterCap':'Clock/PH_Clock_CenterCap','Glass':'Clock/PH_Clock_Glass','Crown':'Clock/PH_Clock_Crown','Shadow':'Clock/PH_Clock_Shadow',
'LinkA':'Clock/PH_Chain_LinkA','LinkB':'Clock/PH_Chain_LinkB','LinkA_R':'Clock/PH_Chain_LinkA_R','LinkB_R':'Clock/PH_Chain_LinkB_R','Mount':'Clock/PH_Chain_Mount','GlassMask':'Clock/PH_Clock_GlassMask','GlintStrip':'Effects/PH_FX_GlintStrip','GoldDust':'Effects/PH_FX_GoldDust'}
def effects():
    W1=lambda sh:np.ones(sh+(3,),np.float32)
    X,Y=grid(84,84,42,42); D=np.hypot(X,Y); out('GlassMask',W1(D.shape),sm(35.6,35.45,D))
    X,Y=grid(12,110,6,55); a=sm(-4.6,-2.6,X)*sm(1.4,-.2,X)+.45*sm(2.6,3.0,X)*sm(4.2,3.8,X); a*=sm(55,40,np.abs(Y)); out('GlintStrip',W1(X.shape)*hx('fffff0'),a)
    X,Y=grid(6,6,3,3); D=np.hypot(X,Y); out('GoldDust',grad(np.clip(1-D/2.6,0,1),[(0,'d99a3c'),(.5,'ffd58a'),(1,'fff6dc')]),np.exp(-(D/1.25)**2)*sm(3,2.2,D))
def backdrop():                                     # 2880x1620, 192 px/dunya birimi; desen yok, yalnizca hafif doku
    H,W=1620,2880; y,x=np.mgrid[0:H,0:W].astype(np.float32); d=np.sqrt(((x-W/2)/(W*.6))**2+((y-H*.5)/(H*.72))**2+.03)
    rgb=grad(np.clip(d,0,1),[(0,'144b55'),(.3,'0d3843'),(.6,'07252e'),(.85,'04161d'),(1,'030f14')]); r=np.random.default_rng(1859)
    def nz(cx,cy): return cv2.resize(r.standard_normal((int(H/cy)+3,int(W/cx)+3)).astype(np.float32),(W,H),interpolation=cv2.INTER_CUBIC)
    tex=.016*nz(420,340)+.014*nz(90,70)+.014*nz(26,20)+.012*nz(9,7)+.010*nz(3,3); rgb*=(1+tex)[...,None]
    return np.clip(rgb+r.normal(0,.004,(H,W,1)).astype(np.float32),0,1)
if __name__=='__main__':                            # kullanim: python pocketwatch_art.py <cikti klasoru>
    import os,shutil
    dst=sys.argv[1].rstrip('/')+'/'; OUT=dst
    for s in('layers','Clock','Effects','Backgrounds'): os.makedirs(dst+s,exist_ok=True)
    build(); effects()
    for k,v in NAMES.items(): shutil.move(dst+'layers/'+k+'.png',dst+v+'.png')
    g=dst+NAMES['Glass']+'.png'; im=cv2.imread(g,cv2.IMREAD_UNCHANGED); al=im[...,3]/255.; im[...,3]=np.round(al**1.6*255).astype(np.uint8); cv2.imwrite(g,im)   # Unity dogrusal renk uzayinda karistirir
    os.rmdir(dst+'layers'); save('Backgrounds/PH_BG_PetrolVignette.png',backdrop())
