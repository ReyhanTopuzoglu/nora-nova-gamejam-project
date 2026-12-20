"""İlk dil dosyasını kurar: hikâye çevirileri (sırayla eşlenir) + arayüz çevirileri. Sonradan metin eklemek için doğrudan metinler.csv düzenlenir."""
import sys
tr={};sira=[]
for l in open('Logs/metinler.tsv',encoding='utf-8').read().split('\n'):
    if l.startswith('dugum/'):
        y,m=l.split('\t',1);n=y[6:].split('|')[0]
        if n not in tr:tr[n]=[];sira.append(n)
        tr[n].append(m)
en={};n=None
for l in open('Tools/VNDil/en_hikaye.txt',encoding='utf-8').read().strip().split('\n'):
    if l[0]=='@':n=l[1:];en[n]=[]
    else:en[n].append(l)
rows=[]
for n in sira:
    if len(tr[n])!=len(en.get(n,[])):
        print('SAYI',n,len(tr[n]),len(en.get(n,[])))
        for a,b in zip(tr[n],en.get(n,[])):print('  ',a[:50],'|',b[:50])
        sys.exit(1)
    rows+=zip(tr[n],en[n])
gor={a for a,_ in rows}
for l in open('Tools/VNDil/en_arayuz.tsv',encoding='utf-8').read().strip('\n').split('\n'):
    a,b=l.split('\t')
    if a not in gor:gor.add(a);rows.append((a,b))
q=lambda s:'"'+s.replace('"','""')+'"' if any(c in s for c in ';"\n') else s
open('Assets/NoraDil/Resources/NoraDil/metinler.csv','w',encoding='utf-8-sig',newline='\n').write('tr;en\nTürkçe;English\n'+''.join(q(a)+';'+q(b)+'\n' for a,b in rows))
print(len(rows),'satır; em dash:',sum('—' in b for _,b in rows))
