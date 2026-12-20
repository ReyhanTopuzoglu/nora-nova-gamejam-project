from PIL import Image
import glob,sys
def sheet(fs,h,out,bg):
    ims=[Image.open(f).convert("RGBA") for f in fs]; ims=[i.resize((round(i.width*h/i.height),h)) for i in ims]
    W=sum(i.width+10 for i in ims); s=Image.new('RGB',(W,h),bg); x=0
    for i in ims: s.paste(i,(x,0),i); x+=i.width+10
    s.save(out)
A='../../Assets/NoraVN/Art/'; S='C:/Users/busra/AppData/Local/Temp/claude/s/685451826175/scratchpad/'
sheet(sorted(glob.glob(A+'Characters/*.png')),900,S+'ch.png',(60,170,90)); sheet(sorted(glob.glob(A+'Portraits/*.png')),220,S+'pr.png',(60,170,90))
