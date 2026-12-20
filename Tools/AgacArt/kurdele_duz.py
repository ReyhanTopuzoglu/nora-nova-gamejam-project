import cv2,numpy as np
im=cv2.imread('Referans_Orijinal.png')
SV=[0,.15,.35,.55,.72,.80,.86,.93,1]
SL=[(935,368),(926,400),(919,440),(915,480),(913,515),(930,526),(957,541),(957,565),(957,581)]
SR=[(946,368),(957,398),(961,440),(966,485),(970,520),(973,541),(975,556),(973,570),(961,583)]
def kenar(v): return [np.stack([np.interp(v,SV,[p[k] for p in S]) for k in(0,1)],-1) for S in(SL,SR)]
def duz(w,h,img=im,pay=0.0):
    v=np.linspace(0,1,h); L,R=kenar(v); u=np.linspace(pay,1-pay,w)[None,:,None]; m=(L[:,None]*(1-u)+R[:,None]*u).astype(np.float32)
    return cv2.remap(img,m[...,0],m[...,1],cv2.INTER_CUBIC)
if __name__=='__main__':
    d=duz(512,2048); d=cv2.resize(d,(400,1600))
    for i in range(1,10): cv2.putText(d,f'{i/10}',(0,i*160),0,.5,(0,255,0),1)
    cv2.imwrite('C:/Users/busra/AppData/Local/Temp/claude/s/154471061100/scratchpad/duz.png',np.hstack([d[:800],d[800:]]))
