"""M1 and M2 (2026-11-16, tech-artist gorilla-read review, 0 CU).
M1: shorter shin. Squash the shank between the ankle (y=-0.20) and the knee ball's
    underside (y=0.19) to SHANK of its height; the foot stays, the knee ball moves rigidly.
M2: head split. Whole mesh shells reaching above y=0.33 whose median distance from the head
    axis is under 0.118 become the head; both openings get a dark cap (the collar ring hides the cut).
Writes new files and leaves the originals: juggernaut-shin-short.glb,
juggernaut-torso-headless.glb, juggernaut-head.glb. Prints the numbers for rig.json."""
import sys,numpy as np,trimesh
D=sys.argv[1] if len(sys.argv)>1 else '.'
SHANK=float(sys.argv[2]) if len(sys.argv)>2 else 0.70
def load(f): return trimesh.load(f'{D}/{f}',force='scene').to_geometry()
import io
from PIL import Image
def jpg(m):
    # keep the texture as JPEG so the glb stays the size of the original
    b=io.BytesIO();m.visual.material.baseColorTexture.convert('RGB').save(b,'JPEG',quality=90);b.seek(0)
    m.visual.material.baseColorTexture=Image.open(b);return m
# M1
s=load('juggernaut-shin.glb');v=s.vertices.copy();y=v[:,1]
A,B=-0.20,0.19
mid=(y>A)&(y<B);v[mid,1]=A+(y[mid]-A)*SHANK;v[y>=B,1]-=(B-A)*(1-SHANK)
s.vertices=v;jpg(s).export(f'{D}/juggernaut-shin-short.glb')
ball=np.array([0.0736,0.2476,-0.1663]);ball[1]-=(B-A)*(1-SHANK)
print('M1 shin ball',ball.round(4).tolist(),'ball->sole mesh',round(ball[1]+0.3,4),'torso units',round((ball[1]+0.3)*0.945,3))
# M2
t=load('juggernaut-torso.glb');C=np.array([-0.008,0.042]);RAD=0.118
fc=t.triangles_center;r=np.hypot(fc[:,0]-C[0],fc[:,2]-C[1])
# whole connected pieces, so the cut follows Tripo's own shells instead of slicing triangles
head=np.zeros(len(t.faces),bool)
for c in trimesh.graph.connected_components(t.face_adjacency,nodes=np.arange(len(t.faces)),min_len=1):
    c=np.asarray(c)
    # small inner-collar shells (under 60 tris) stay with the torso, hidden in the collar (critic 2026-11-16)
    if len(c)>=60 and fc[c,1].max()>0.33 and np.median(r[c])<RAD: head[c]=True
uv=t.visual.uv;img=np.asarray(t.visual.material.baseColorTexture.convert('RGB'))
# darkest texel as the cap colour
h,w,_=img.shape;dk=np.unravel_index(img.sum(2).argmin(),(h,w));cuv=[dk[1]/w,1-dk[0]/h]
def part(mask,cap_y,cap_r,up):
    m=t.submesh([np.where(mask)[0]],append=True)
    n=32;a=np.linspace(0,2*np.pi,n,endpoint=False)
    ring=np.c_[C[0]+cap_r*np.cos(a),np.full(n,cap_y),C[1]+cap_r*np.sin(a)]
    V=np.vstack([m.vertices,[C[0],cap_y,C[1]],ring]);b=len(m.vertices)
    F=[[b,b+1+i,b+1+(i+1)%n] for i in range(n)]
    F=np.array(F);F=F if up else F[:,::-1]
    UV=np.vstack([m.visual.uv,np.tile(cuv,(n+1,1))])
    out=trimesh.Trimesh(V,np.vstack([m.faces,F]),process=False,
        visual=trimesh.visual.TextureVisuals(uv=UV,material=t.visual.material))
    return out
hy=t.vertices[t.faces[head]].reshape(-1,3)[:,1].min()
hd=part(head,hy+0.01,0.095,False);tr=part(~head,0.25,0.15,True)
jpg(hd).export(f'{D}/juggernaut-head.glb');jpg(tr).export(f'{D}/juggernaut-torso-headless.glb')
neck=np.array([C[0],0.31,C[1]])
print('M2 head faces',int(head.sum()),'torso faces',int((~head).sum()),'neck pivot',neck.round(4).tolist(),'head bounds',hd.bounds.round(3).tolist())
