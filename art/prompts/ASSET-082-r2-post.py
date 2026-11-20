# ASSET-082 r2 post: paint out State eagle seals, fix frame tiles (COMING SOON only), HEAT bar to crew pink, add W1's missing ARM R tile.
from PIL import Image, ImageDraw, ImageFont, ImageFilter
D='art/drafts/ASSET-082/'
F='unity/Assets/Hardlight/Resources/Fonts/Bangers-Regular.ttf'
c1=Image.open(D+'r1/ASSET-082-r1-C1.jpg').convert('RGB')
lens=c1.crop((860,0,1060,78))  # pink-sprayed State lens from C1
def lens_on(im,box):
    x0,y0,x1,y1=box; im.paste(lens.resize((x1-x0,y1-y0)),(x0,y0))
def stamp(im,xy,text,size,angle=12):
    f=ImageFont.truetype(F,size); w,h=f.getbbox(text)[2:]
    t=Image.new('RGBA',(w+30,h+24),(0,0,0,0)); d=ImageDraw.Draw(t)
    d.rounded_rectangle((3,3,w+26,h+20),6,fill=(255,79,154,235),outline=(40,20,30,255),width=3)
    d.text((15,8),text,font=f,fill=(255,255,255,255))
    t=t.rotate(angle,expand=True,resample=Image.BICUBIC); im.paste(t,xy,t)
def pinkify(im,box):
    reg=im.crop(box); px=reg.load()
    for y in range(reg.size[1]):
        for x in range(reg.size[0]):
            r,g,b=px[x,y]
            if r>150 and g<110 and b<110: px[x,y]=(255,79,154)
    im.paste(reg,box[:2])
src={k:Image.open(D+f'r2/raw/ASSET-082-r2-{k}-raw.jpg').convert('RGB').resize((1920,1080),Image.LANCZOS) for k in ['P2','W1','M1']}
m1=src['M1'].copy()
# P2: eagle seal top, frame tiles from M1, red HEAT bar
p=src['P2']; lens_on(p,(860,0,1060,72))
tiles=m1.crop((104,226,426,436)).resize((350,200),Image.LANCZOS); p.paste(tiles,(85,247))
pinkify(p,(1730,368,1825,392))
# W1: Longshot row -> COMING SOON only; left-edge seal; missing ARM R tile
w=src['W1']
row=w.crop((138,250,456,334))  # the BREAKER row, as a template
row=row.convert('L').point(lambda v:int(v*0.55+40)).convert('RGB')  # greyed
d=ImageDraw.Draw(row); d.rectangle((70,4,316,80),fill=row.getpixel((300,40)))
d.text((76,12),'LONGSHOT',font=ImageFont.truetype(F,46),fill=(70,70,76))
dw=ImageDraw.Draw(w); dw.rectangle((336,300,451,333),fill=(248,239,222)); dw.rectangle((336,334,452,345),fill=(30,32,38))
w.paste(Image.new('RGB',(318,92),row.getpixel((300,40))),(138,340)); w.paste(row,(138,345))
stamp(w,(300,392),'COMING SOON',24,6)
w.paste(w.crop((1830,680,1920,1080)).transpose(Image.FLIP_LEFT_RIGHT),(0,680))
tile=w.crop((134,640,272,800)); icon=tile.crop((0,0,138,108)).transpose(Image.FLIP_LEFT_RIGHT)
t2=tile.copy(); t2.paste(icon,(0,0)); dd=ImageDraw.Draw(t2)
bg=t2.getpixel((10,150)); dd.rectangle((8,118,130,158),fill=bg)
f=ImageFont.truetype(F,34); tw=f.getbbox('ARM R')[2]; dd.text(((138-tw)//2,120),'ARM R',font=f,fill=(235,235,235))
w.paste(t2,(296,462))
# M1: eagle seal top
m=src['M1']; lens_on(m,(860,0,1060,72))
for k,im in src.items(): im.save(D+f'r2/ASSET-082-r2-{k}.jpg',quality=90)
