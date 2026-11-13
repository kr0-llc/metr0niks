from PIL import Image,ImageDraw,ImageFont
c=Image.open('/home/user/metr0niks/art/characters/juggernaut/canon/turnaround-v1.jpg').convert('RGB')
W,H=c.size
paper=c.crop((0,0,40,40)).resize((1,1)).getpixel((0,0))
row=c.copy()
# blank the figures: fill paper, keep texture by using top strip tiled
strip=c.crop((0,0,W,120))
for y in range(0,H,120): row.paste(strip,(0,y))
xs=[275,665,1035,1430,1815]
for i,x in enumerate(xs):
    im=Image.open(f'/tmp/claude-0/r/v2/turn-{i}.png').convert('RGBA')
    im=im.crop(im.getbbox())
    s=575/im.height;im=im.resize((int(im.width*s),int(im.height*s)),Image.LANCZOS)
    row.paste(im,(int(x-im.width/2),735-im.height),im)
f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',34)
g=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',26)
o=Image.new('RGB',(W,H*2),'white');o.paste(c,(0,0));o.paste(row,(0,H))
d=ImageDraw.Draw(o)
d.text((24,20),'CANON turnaround (kr0, turnaround-v1)',fill=(30,30,30),font=f)
d.text((24,H+20),'MESH: assembled Tripo parts (r9: super arm and shins), same 5 views, matched height',fill=(30,30,30),font=f)
d.text((24,H+62),'flat unlit texture, no ink outline shader yet (Unity adds lines)',fill=(80,80,80),font=g)
d.line((0,H,W,H),fill=(60,60,60),width=4)
o.save('/home/user/metr0niks/art/hardlight/meshes/juggernaut/juggernaut-vs-canon.jpg',quality=88)
o.resize((1024,int(o.height*1024/W))).save('/tmp/claude-0/r/v2/cmp-small.jpg',quality=80)
