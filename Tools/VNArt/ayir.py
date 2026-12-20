# "=== yol" satırlarıyla ayrılmış tek metni dosyalara böler: python ayir.py <paket> <kök>
import sys,os,re
t=open(sys.argv[1],encoding='utf8').read()
for p,b in re.findall(r'^=== (\S+)\n(.*?)(?=^=== |\Z)',t,re.S|re.M):
    f=os.path.join(sys.argv[2],p); os.makedirs(os.path.dirname(f),exist_ok=True); open(f,'w',encoding='utf8',newline='\n').write(b)
    print(p)
