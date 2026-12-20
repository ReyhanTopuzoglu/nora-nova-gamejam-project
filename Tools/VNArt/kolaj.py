import sys; from PIL import Image
C='C:/Users/busra/UnityProjects/Nora-vn-cikti/'; n=sys.argv[2:]; s=Image.new('RGB',(1920,540*((len(n)+1)//2)))
for i,x in enumerate(n): s.paste(Image.open(C+x+'.png').resize((960,540),Image.LANCZOS),(i%2*960,i//2*540))
s.save(sys.argv[1])
