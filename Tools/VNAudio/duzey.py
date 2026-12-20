"""Bir karakterin kayıtlarını konuşma düzeyi hedefe (dB) gelecek tek kazançla eşitler. Tepeler yumuşakça sınırlanır. Kullanım: duzey.py <klasör> [hedef=-19.5] [yaz]"""
import sys,glob,wave,numpy as np
def oku(f):
    w=wave.open(f);c=w.getnchannels();return np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,c)/32768,w.getframerate()
def duzey(F):
    e=[]
    for f in F:
        x,sr=oku(f);m=x.mean(1);h=sr//50;n=len(m)//h;p=(m[:n*h].reshape(n,h)**2).mean(1);e.append(p[p>10**(-4.2)])
    return 10*np.log10(np.concatenate(e).mean())
if __name__=='__main__':
    F=sorted(glob.glob(sys.argv[1]+'/*.wav'));d=duzey(F);h=float(sys.argv[2]) if len(sys.argv)>2 else -19.5;print(sys.argv[1].split('/')[-1],len(F),'konuşma düzeyi',round(d,1))
    if len(sys.argv)>3:
        g=10**((h-d)/20);t=0
        for f in F:
            x,sr=oku(f);y=x*g;a=abs(y);k=.7;y=np.where(a>k,np.sign(y)*(k+(.95-k)*np.tanh((a-k)/(.95-k))),y);t=max(t,(a>k).mean())
            w=wave.open(f,'wb');w.setnchannels(x.shape[1]);w.setsampwidth(2);w.setframerate(sr);w.writeframes((y*32767).astype('<i2').tobytes());w.close()
        print('kazanç dB',round(h-d,1),'yeni düzey',round(duzey(F),1),'sınırlanan oran en çok',round(t,4))
