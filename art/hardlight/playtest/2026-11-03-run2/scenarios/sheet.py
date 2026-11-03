import sys
from PIL import Image, ImageDraw
out=sys.argv[1]; files=sys.argv[2:]
ims=[Image.open('shots/%s.png'%f).convert('RGB').resize((800,450)) for f in files]
cols=2; rows=(len(ims)+1)//2
S=Image.new('RGB',(800*cols,450*rows))
for i,(f,im) in enumerate(zip(files,ims)):
    d=ImageDraw.Draw(im); d.text((6,6),f,fill=(255,255,0))
    S.paste(im,((i%cols)*800,(i//cols)*450))
S.save('shots/sheet-%s.png'%out)
