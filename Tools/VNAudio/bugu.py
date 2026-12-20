"""Nora'nın iç sesine buğu: hafif yumuşatma + kısa, koyu, geniş bir yankı. Kullanım: bugu.py <temiz klasör> <çıktı klasörü> [miktar=1]"""
import sys,os,wave,glob,numpy as np
SR=48000
def oku(f):
    w=wave.open(f);assert w.getframerate()==SR and w.getnchannels()==1;return np.frombuffer(w.readframes(w.getnframes()),'<i2')/32768
def evr(a,b):
    n=len(a)+len(b)-1;m=1<<(n-1).bit_length();return np.fft.irfft(np.fft.rfft(a,m)*np.fft.rfft(b,m),m)[:n]
def suz(x,f):   # frekansa göre kazanç
    X=np.fft.rfft(x);h=np.fft.rfftfreq(len(x),1/SR);return np.fft.irfft(X*f(h),len(x))
def yanki(tohum,rt=1.25,on=.024):
    n=int(rt*SR);t=np.arange(n)/SR;g=np.random.default_rng(tohum).standard_normal(n)*10**(-3*t/rt)*np.minimum(1,t/.018)
    g=suz(g,lambda h:(1/(1+(h/3200)**2))*(h**2/(h**2+220**2)));g/=np.sqrt((g**2).sum());return np.r_[np.zeros(int(on*SR)),g]
IR=[yanki(1),yanki(2)]
def bugula(x,miktar=1.0):
    kuru=suz(np.r_[x,np.zeros(int(.02*SR))],lambda h:1-.38*miktar*(h**2/(h**2+6500**2)))
    n=len(x)+int(1.0*SR);y=np.zeros((n,2));rms=np.sqrt((x**2).mean())
    for k in(0,1):
        w=evr(x,IR[k])[:n];w=np.pad(w,(0,n-len(w)));w*=rms/np.sqrt((w[:len(x)]**2).mean())*.30*miktar
        y[:,k]=w;m=min(n,len(kuru));y[:m,k]+=kuru[:m]*.97
    s=int(.45*SR);y[-s:]*=(np.linspace(1,0,s)**1.5)[:,None]
    y*=rms/np.sqrt((y[:len(x)]**2).mean());return y*min(1,.89/abs(y).max())
def yaz(f,y):
    w=wave.open(f,'wb');w.setnchannels(2);w.setsampwidth(2);w.setframerate(SR);w.writeframes((np.clip(y,-1,1)*32767).astype('<i2').tobytes());w.close()
if __name__=='__main__':
    g,c=sys.argv[1:3];m=float(sys.argv[3]) if len(sys.argv)>3 else 1;os.makedirs(c,exist_ok=True);F=sorted(glob.glob(g+'/*.wav'))
    for f in F:yaz(os.path.join(c,os.path.basename(f)),bugula(oku(f),m))
    print(len(F),'dosya')
