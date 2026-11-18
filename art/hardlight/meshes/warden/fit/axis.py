# Rotate a part image so the axis A->B is vertical, then report row widths of the foreground and
# the dark cavity (cup hole) major axis. python axis.py img ax ay bx by
import sys, numpy as np
from PIL import Image
from scipy import ndimage
f=sys.argv[1]; ax,ay,bx,by=[float(v) for v in sys.argv[2:6]]
im=Image.open(f).convert('RGB')
ang=np.degrees(np.arctan2(bx-ax, by-ay))  # angle of A->B from straight down
r=im.rotate(-ang, resample=Image.BICUBIC, center=(ax,ay), fillcolor=(255,255,255))
a=np.asarray(r).astype(int); fg=a.min(2)<215
L=np.hypot(bx-ax,by-ay)
print('angle from vertical %.1f deg, ball-centre to cup-centre %.0f px'%(ang,L))
ys,xs=np.nonzero(fg); print('fg y range',ys.min(),ys.max())
for y in range(int(ys.min()), int(ys.max())+1, 12):
    row=np.nonzero(fg[y])[0]
    if len(row): print(y, row.min(), row.max(), row.max()-row.min()+1)
# dark cavity: very dark pixels (<45) large components
dark=(a.max(2)<50)
lab,n=ndimage.label(dark)
for i in range(1,n+1):
    yy,xx=np.nonzero(lab==i)
    if len(yy)<800: continue
    print('dark blob',i,'px',len(yy),'x %d-%d (w %d)'%(xx.min(),xx.max(),xx.max()-xx.min()+1),'y %d-%d (h %d)'%(yy.min(),yy.max(),yy.max()-yy.min()+1))
r.save(f.split('/')[-1].replace('.png','')+'-rot.png')
