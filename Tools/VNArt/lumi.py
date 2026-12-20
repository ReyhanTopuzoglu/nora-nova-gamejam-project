"""Lumi'nin yeni görseli (Büşra, 2026-12-20): kare görselden 16:9 arka plan ve portre. Tavşana dokunulmaz; yalnız eksik yanlar görselin kendi kenarlarının yansımasıyla dolar, dışa doğru yumuşar."""
from PIL import Image, ImageFilter, ImageDraw
K='C:/Users/busra/UnityProjects/Nora-vn-cikti/Gelen-gorseller/lumi_yeni.jpg'; H='Assets/NoraVN/Art/'
o=Image.open(K).convert('RGB'); Y0,B=34,960; w=round(1254*1080/B); o2=o.crop((0,Y0,1254,Y0+B)).resize((w,1080),Image.LANCZOS)
x=(1920-w)//2; t=Image.new('RGB',(1920,1080)); a=o2.transpose(Image.FLIP_LEFT_RIGHT)
t.paste(a,(x-w,0)); t.paste(a.crop((0,0,200,1080)).resize((x+2,1080),Image.LANCZOS),(x+w,0)); t.paste(o2,(x,0));  # sağda yansıma kulağa varmadan kesilir
b=Image.blend(t.filter(ImageFilter.GaussianBlur(7)),Image.new('RGB',t.size,(40,28,70)),.42)
m=Image.new('L',(1920,1080),0); d=ImageDraw.Draw(m)
for i in range(x):
    k=min(1,i/(x*.75)); v=round(255*k*k*(3-2*k)); d.line((x-1-i,0,x-1-i,1080),fill=v); d.line((x+w+i,0,x+w+i,1080),fill=v)
t.paste(b,(0,0),m); t.save(H+'Backgrounds/BG_Tavsan.png'); o.crop((395,70,1035,710)).resize((512,512),Image.LANCZOS).save(H+'Portraits/PR_Tavsan_Normal.png')
