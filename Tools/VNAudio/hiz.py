"""Konuşmayı perdesini bozmadan hızlandırır (WSOLA). Kullanım: hiz.py <kaynak klasör> <çıktı klasörü> <hız>. Kaynağa dokunmaz."""
import sys,os,glob,wave,numpy as np
def wsola(x,sr,hiz):
    N=int(.030*sr)//2*2;H=N//2;A=int(.010*sr);w=np.hanning(N+1)[:N];n=int(len(x)/hiz);p=np.concatenate([np.zeros(N),x,np.zeros(2*N+2*A)]);y=np.zeros(n+2*N);k=np.zeros(n+2*N);onceki=None
    for i in range(0,n+N,H):
        a=int(i*hiz)+N-H
        if onceki is not None:
            h=p[onceki+H:onceki+H+N]   # bir öncekinin doğal devamı
            if len(h)==N and a+A+N<=len(p):
                b=p[max(0,a-A):a+A+N];c=np.correlate(b,h,'valid');e=np.cumsum(np.concatenate([[0],b*b]));g=np.sqrt(e[N:]-e[:-N]+1e-6);a=max(0,a-A)+int(np.argmax(c/g))
        s=p[a:a+N]
        if len(s)<N or i+N>len(y):break
        y[i:i+N]+=s*w;k[i:i+N]+=w;onceki=a
    return (y/np.maximum(k,1e-3))[H:H+n]
if __name__=='__main__':
    K,C,v=sys.argv[1],sys.argv[2],float(sys.argv[3]);os.makedirs(C,exist_ok=True);t0=t1=0
    for f in sorted(glob.glob(K+'/*.wav')):
        r=wave.open(f);sr=r.getframerate();c=r.getnchannels();x=np.frombuffer(r.readframes(r.getnframes()),'<i2').reshape(-1,c).mean(1)/32768;y=wsola(x,sr,v);q=int(.008*sr);y[:q]*=np.linspace(0,1,q);y[-q:]*=np.linspace(1,0,q)
        o=wave.open(os.path.join(C,os.path.basename(f)),'wb');o.setnchannels(1);o.setsampwidth(2);o.setframerate(sr);o.writeframes((np.clip(y,-1,1)*32767).astype('<i2').tobytes());o.close();t0+=len(x)/sr;t1+=len(y)/sr
    print(round(t0,1),'->',round(t1,1),'sn, oran',round(t0/t1,3))
