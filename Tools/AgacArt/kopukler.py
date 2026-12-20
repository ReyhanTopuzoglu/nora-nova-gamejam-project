# Köpük çemberleri: elle işaretlenmiş (x, y, r), çevre kenarına göre birkaç piksel hassaslaştırılır -> work/kopukler.json
import cv2,numpy as np,json,itertools
im=cv2.imread('Referans_Orijinal.png'); g=cv2.GaussianBlur(cv2.cvtColor(im,6),(0,0),1).astype(np.float32)
C={'tac':[(701,139,76),(601,193,43),(547,160,25),(503,247,34),(543,264,31),(558,230,18),(422,272,31),(463,313,27),(592,290,22),(409,338,16),(412,366,19),(383,382,21),(348,372,14),(455,398,19),(722,225,19),(787,174,33),(842,150,39),(880,107,18),(832,183,24),(898,199,54),(817,235,29),(908,282,19),(988,171,22),(1032,221,29),(1096,216,48),(1076,258,29),(1146,261,29),(1180,275,16),(1216,306,28),(1210,227,20),(955,272,20),(996,300,29),(1011,250,20),(1085,350,32)],
'yan':[(753,412,24),(723,430,17),(662,522,18),(819,549,17),(1272,357,9)],
'zemin':[(148,592,17),(198,603,16),(1295,591,28),(1328,609,16),(1521,571,20),(1490,579,11),(1608,578,14),(1645,565,27),(40,565,41),(370,758,24),(595,740,17),(553,723,14),(777,774,21),(853,696,17),(892,740,13),(921,722,18),(957,728,15),(1044,727,16),(1351,740,15),(692,884,18),(763,877,40),(235,873,18),(409,921,30)],
'on':[(176,104,39),(322,91,39),(389,125,15),(66,67,30),(479,0,45),(567,18,22),(78,683,52),(173,824,54),(60,910,58),(1537,729,62),(1592,872,58),(1409,899,39)]}
th=np.linspace(0,2*np.pi,90,endpoint=False); cs,sn=np.cos(th),np.sin(th)
def ring(x,y,r):
    a=cv2.remap(g,(x+r*cs).astype(np.float32)[None],(y+r*sn).astype(np.float32)[None],1,borderMode=cv2.BORDER_REPLICATE)[0]; return a
out=[]
for grp,l in C.items():
    for (x,y,r) in l:
        best=None
        for dx,dy,dr in itertools.product(range(-4,5),range(-4,5),range(-3,5)):
            X,Y,R=x+dx,y+dy,r+dr
            s=np.mean(np.clip(ring(X,Y,R)-ring(X,Y,R+3),-10,60))-0.6*(abs(dx)+abs(dy)+abs(dr))*.5
            if best is None or s>best[0]: best=(s,X,Y,R)
        out.append(dict(x=best[1],y=best[2],r=best[3],g=grp))
json.dump(out,open('work/kopukler.json','w'))
v=cv2.resize(im,None,fx=2,fy=2,interpolation=2)
for i,o in enumerate(out):
    cv2.circle(v,(o['x']*2,o['y']*2),o['r']*2,(0,255,0),1); cv2.putText(v,str(i),(o['x']*2-8,o['y']*2),0,.6,(0,255,255),2)
S='C:/Users/busra/AppData/Local/Temp/claude/s/154471061100/scratchpad/'
cv2.imwrite(S+'k1.png',v[120:860,640:2560]); cv2.imwrite(S+'k2.png',cv2.resize(v,None,fx=.5,fy=.5,interpolation=3))
