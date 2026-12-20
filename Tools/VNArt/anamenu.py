"""Giriş ekranı (Büşra'nın görseli, 2026-12-20). Görseldeki düğme yazıları silinir (oyun yazıyı seçili dilde kendisi yazar); çerçeveler, başlık ve çizim olduğu gibi kalır.
Kullanım: python Tools/VNArt/anamenu.py <çıktı klasörü>  -> BG_AnaMenu.png, UI_MenuCerceve.png"""
import cv2, numpy as np, sys, os
from PIL import Image
K='C:/Users/busra/UnityProjects/Nora-vn-cikti/Gelen-gorseller/ana_menu.jpg'; a=cv2.cvtColor(np.array(Image.open(K).convert('RGB')),cv2.COLOR_RGB2BGR); C=sys.argv[1]
rng=np.random.default_rng(7)
for y in (371,471,570,668):
    x0,x1,y0,y1=262,448,y-27,y+27; kutu=a[y0:y1,x0:x1].astype(np.float32)
    # yazının altındaki duvar: satırlar kutunun iki yanındaki temiz duvardan yumuşakça geçer, üstüne duvarın kendi dokusu
    sol=cv2.GaussianBlur(a[y0:y1,x0-14:x0-2].astype(np.float32),(0,0),5).mean(1,keepdims=True); sag=cv2.GaussianBlur(a[y0:y1,x1+2:x1+14].astype(np.float32),(0,0),5).mean(1,keepdims=True)
    t=np.linspace(0,1,x1-x0)[None,:,None]; dolgu=sol*(1-t)+sag*t
    p=a[285:322,262:448].astype(np.float32); p=np.vstack([p,p[::-1]])[:y1-y0]; dolgu+=(p-cv2.GaussianBlur(p,(0,0),9))*.9
    m=np.zeros((y1-y0,x1-x0),np.float32); m[5:-5,6:-6]=1; m=cv2.GaussianBlur(m,(0,0),2.5)[...,None]; a[y0:y1,x0:x1]=np.clip(kutu*(1-m)+dolgu*m,0,255)
b=cv2.resize(a,(1920,1080),interpolation=cv2.INTER_LANCZOS4); cv2.imwrite(os.path.join(C,'BG_AnaMenu.png'),b)
# düğmenin içi: çerçeve çizgisinin çevrelediği alan (üzerine gelince parlar)
x0,y0,w,h=210,391,430,108; g=b[y0:y0+h,x0:x0+w].astype(int); cizgi=((g[...,2]>150)&(g[...,2]>g[...,0]+8)).astype(np.uint8); cizgi=cv2.morphologyEx(cizgi,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8))
d=np.zeros((h+2,w+2),np.uint8); f=cizgi.copy(); cv2.floodFill(f,d,(0,0),2); ic=(f!=2).astype(np.uint8)*255; print('iç alan oranı',(ic>0).mean()); ic=cv2.GaussianBlur(ic,(0,0),1)
Image.fromarray(np.dstack([np.full((h,w,3),255,np.uint8),ic])).save(os.path.join(C,'UI_MenuCerceve.png'))
