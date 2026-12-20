from hazirla import *
F='C:/Users/busra/UnityProjects/Nora-letter-preview/Assets/Letter/Fonts/CormorantGaramond-SemiBoldItalic.ttf'
# --- arka planlar (Büşra'nın kendi görselleri, yalnızca 16:9 kadraja alındı)
BG={'Kopru':(src('3db339b7'),.5),'IkinciEvren':(glob.glob(DL+'B*Kitaplar Denizi*')[0],.5),'AniAgaci':(glob.glob(DL+'*Baloncuk A*.png')[0],.5),
    'Tavsan':(src('46f86bea'),.45),'NarAgaci':(glob.glob(DL+'Akdeniz*Nar*')[0],.5),'Hastane':(UP+'Nora-bird-preview-cikti/6_bekleme.png',.5)}
BG['FanuslarUlkesi']=(UP+'Nora-vn-cikti/Gelen-gorseller/fanuslar_ulkesi_yeni.jpg',.5)
BG['CatiKati']=(UP+'Nora-vn-cikti/Gelen-gorseller/cati_kati.png',.5)
BG['TabloOdasi']=(UP+'Nora-vn-cikti/Gelen-gorseller/tablo_odasi.png',.5)
BG['LetheNehri']=(UP+'Nora-vn-cikti/Gelen-gorseller/lethe_golu.jpg',.5)
BG['YolAyrimi']=(UP+'Nora-vn-cikti/Gelen-gorseller/yol_ayrimi.jpg',.5)
BG['HastaneOda']=(UP+'Nora-vn-cikti/Gelen-gorseller/hastane_odasi.jpeg',.5)
for n,(p,cy) in BG.items(): im=cover(p,cy=cy); save(im,'Backgrounds',f'BG_{n}.png'); print(n,Image.open(p).size)
# çeşme 16:9 değil: yanlar mevcut sahnedeki SideFill ile dolar
N=UP+'Nora/Assets/NovaCesme/Art/'; s=Image.open(N+'Nova_SideFill.png').convert('RGB'); o=Image.open(N+'Nova_Reference_Original.png').convert('RGB')
s.paste(o,((s.width-o.width)//2,(s.height-o.height)//2)); t=s.resize((1932,1080),Image.LANCZOS).crop((6,0,1926,1080)); save(t,'Backgrounds','BG_Cesme.png')
# --- kartlar ve portreler (kesit)
k=Image.open(glob.glob(DL+'Mor ve*Mektup Ku*')[0]).convert('RGB'); save(k.crop((270,30,955,490)),'Cards','CARD_KusMektup.png'); save(k.crop((560,50,860,350)).resize((512,512),Image.LANCZOS),'Portraits','PR_Kus_Normal.png')
r=Image.open(src('46f86bea')).convert('RGB'); save(r.crop((480,200,1010,730)).resize((512,512),Image.LANCZOS),'Portraits','PR_Tavsan_Normal.png')
a=Image.open(src('e309a8f5')).convert('RGB'); save(a.crop((455,30,815,390)).resize((512,512),Image.LANCZOS),'Portraits','PR_Anne_Normal.png')
b=Image.open(src('c4eb4483')).convert('RGB'); save(b.crop((385,15,765,395)).resize((512,512),Image.LANCZOS),'Portraits','PR_Baba_Normal.png')
# --- yer tutucular
def ph(name,label,c0,c1,size=(1920,1080)):
    w,h=size; y=np.linspace(0,1,h)[:,None,None]; g=(np.array(c0)*(1-y)+np.array(c1)*y)*np.ones((h,w,1)); im=Image.fromarray(g.astype(np.uint8)); d=ImageDraw.Draw(im)
    for q in range(-h,w,90): d.line((q,h,q+h,0),fill=tuple(int(v*1.06) for v in c1),width=2)
    f=ImageFont.truetype(F,84); g2=ImageFont.truetype(F,44); d.text((w/2,h*.36),label,font=f,fill=(236,222,240),anchor='mm'); d.text((w/2,h*.36+84),'yer tutucu: görsel bekleniyor',font=g2,fill=(206,184,214),anchor='mm'); save(im,'Placeholder',name+'.png')
ph('PH_BG_FanuslarUlkesi','Fanusların Ülkesi',(74,58,104),(128,92,132)); ph('PH_BG_LetheNehri','Lethe Nehri',(48,58,98),(92,92,140)); ph('PH_BG_NovaAnisi','Nova\'nın anısı',(58,48,72),(98,74,96)); ph('PH_BG_Orman','Sincabın ormanı',(54,66,84),(90,92,110)); ph('PH_BG_Kabul','Gerçeği kabul etme',(82,66,106),(150,112,140)); ph('PH_BG_YolAyrimi','Yol Ayrımı',(60,52,96),(112,84,124)); ph('PH_BG_NarAnisi','Nar yeme anısı (video gelecek)',(110,48,44),(168,104,60)); ph('PH_BG_TabloOdasi','Tablo odası',(70,50,44),(120,88,66))
def phc(name,label,w,h):
    S=2; im=Image.new('RGBA',(w*S,h*S)); d=ImageDraw.Draw(im); d.rounded_rectangle((6,6,w*S-6,h*S-6),60,fill=(62,48,84,225),outline=(214,178,120,255),width=5)
    f=ImageFont.truetype(F,76); g=ImageFont.truetype(F,44)
    for i,l in enumerate(label.split('\n')): d.text((w*S/2,h*S*.3+i*84),l,font=f,fill=(240,228,240),anchor='mm')
    d.text((w*S/2,h*S*.3+len(label.split('\n'))*84+20),'yer tutucu',font=g,fill=(206,184,214),anchor='mm'); save(im.resize((w,h),Image.LANCZOS),'Placeholder',name+'.png')
phc('PH_CH_KopruBekcisi','Köprü\nBekçisi',380,960); phc('PH_CH_Sincap','Sincap',380,460)
# --- arayüz parçaları
def rr(name,size,rad,fill,line=None,lw=2,inner=None):
    S=4; w,h=size; im=Image.new('RGBA',(w*S,h*S)); d=ImageDraw.Draw(im); d.rounded_rectangle((S,S,w*S-S,h*S-S),rad*S,fill=fill,outline=line,width=lw*S if line else 0)
    if inner: d.rounded_rectangle((inner*S,inner*S,(w-inner)*S,(h-inner)*S),max(2,rad-inner)*S,outline=line[:3]+(90,),width=S)
    save(im.resize(size,Image.LANCZOS),'UI',name+'.png')
G=(222,186,132,255)
rr('UI_Panel',(96,96),22,(40,28,58,255),G,2,7); rr('UI_Dugme',(96,96),24,(255,255,255,255)); rr('UI_DugmeCizgi',(96,96),24,(0,0,0,0),(255,255,255,255),2); rr('UI_Daire',(256,256),127,(255,255,255,255)); rr('UI_DaireCizgi',(256,256),127,(0,0,0,0),(255,255,255,255),4)
y=np.linspace(0,1,256)[:,None]; al=(255*np.sin(y*np.pi/2)**1.1*np.ones((256,8))).astype(np.uint8); g=np.dstack([np.full((256,8,3),255,np.uint8),al]); save(g,'UI','UI_Gecis.png'); save(np.rot90(g,-1).copy(),'UI','UI_GecisYatay.png'); save(np.full((8,8,4),255,np.uint8),'UI','UI_Beyaz.png')
def icon(name,fn):
    S=4; im=Image.new('RGBA',(128*S,128*S)); fn(ImageDraw.Draw(im),S); save(im.resize((128,128),Image.LANCZOS),'UI',name+'.png')
W=(255,255,255,255)
icon('UI_Buyutec',lambda d,S:(d.ellipse((22*S,22*S,80*S,80*S),outline=W,width=8*S),d.line((74*S,74*S,104*S,104*S),fill=W,width=11*S)))
icon('UI_Menu',lambda d,S:[d.rounded_rectangle((28*S,y*S,100*S,(y+7)*S),3*S,fill=W) for y in (38,60,82)])
icon('UI_Ok',lambda d,S:d.polygon([(40*S,48*S),(88*S,48*S),(64*S,82*S)],fill=W))
# açılış: köy görseli 2:1 olduğu için soldan kırpılır, nar ağacı tam kalır
g=Image.open(UP+'Nora-vn-cikti/Gelen-gorseller/giris_nar_agacli_koy.png').convert('RGB'); w=round(g.height*16/9); save(g.crop((g.width-w,0,g.width,g.height)).resize((1920,1080),Image.LANCZOS),'Backgrounds','BG_Koy.png')
