"""Super arm range of motion: how far the upper arm and forearm go into the torso
when the shoulder bends, for a few shoulder pivot positions. Torso units (height 1).
'pad/shaft into torso' counts only vertices that are outside the torso at rest, so the
stem buried on purpose does not count. flex = the arm swings forward (BossView: -X),
yaw = about the up axis, elbow = forearm flex.  python3 rom.py
"""
import json,sys,numpy as np,trimesh
from scipy.spatial.transform import Rotation as Rot
D='/home/user/metr0niks/art/hardlight/meshes/juggernaut/'
rig=json.load(open(D+'juggernaut.rig.json'))
def load(n):
    m=trimesh.load(D+f'juggernaut-{n}.glb',force='scene').to_geometry();return m
T=load('torso'); T.apply_scale(1/np.ptp(T.vertices[:,1]))  # torso units
def placed(n):
    a=rig['assembly'][n];j=rig[n]['joints'];B=np.array(j['ball']['center'])
    m=load(n);v=m.vertices-B
    R=Rot.from_quat(a['rotation'])
    v=R.apply(v*a['scale'])+np.array(a['ball_at'])
    m=m.copy();m.vertices=v;return m,np.array(a['ball_at'])
UA,Pu=placed('super-upper-arm');FA,Pf=placed('super-forearm')
from scipy.spatial import cKDTree
SP,SF=trimesh.sample.sample_surface_even(T,60000,seed=1);SN=T.face_normals[SF];KT=cKDTree(SP)
def inside_depth(P):
    d,i=KT.query(P,k=5);c=SP[i];n=SN[i]
    s=((P[:,None,:]-c)*n).sum(2).mean(1)
    return np.where(s<0,d[:,0],0)
def pose(flex,yaw,elbow,shift=0.0):
    # rotate about ball centre in torso frame; flex: arm swings forward (down->+z) ; yaw about +y
    Rs=Rot.from_euler('y',yaw,degrees=True)*Rot.from_euler('x',-flex,degrees=True)
    piv=Pu+np.array([shift,0,0])
    ua=Rs.apply(UA.vertices-Pu)+piv
    pf=Rs.apply(Pf-Pu)+piv
    Re=Rs*Rot.from_euler('x',-elbow,degrees=True)
    fa=Re.apply(FA.vertices-Pf)+pf
    return ua,fa
rng=np.random.default_rng(0)
iu=rng.choice(len(UA.vertices),3000,replace=False);ifa=rng.choice(len(FA.vertices),2000,replace=False)
def run(shift,label):
    ua0,fa0=pose(0,0,0,shift);outU=inside_depth(ua0[iu])<0.005;outF=inside_depth(fa0[ifa])<0.005
    print(f'--- {label}: rest buried {100*(1-outU.mean()):.0f}% of upper arm')
    rows=[('lope +-10',10,0,0),('flex 30',30,0,0),('flex 55',55,0,0),('flex 90',90,0,0),('flex 120',120,0,0),('slam flex150 elb20',150,0,20),('block flex55 yaw-30 elb40',55,-30,40),('block flex55 yaw+30 elb40',55,30,40)]
    for name,f,y,e in rows:
        ua,fa=pose(f,y,e,shift);du=inside_depth(ua[iu])[outU];df=inside_depth(fa[ifa])[outF]
        print(f'{name:28s} pad/shaft into torso: {100*(du>0.01).mean():4.1f}% max {du.max():.3f} | forearm: {100*(df>0.01).mean():4.1f}% max {df.max():.3f}')
for sh,l in [(0,'as built (ball 4.5 radii deep)'),(-0.1,'pivot 0.10 outward'),(-0.2,'pivot 0.20 outward (ball at cup mouth)')]: run(sh,l)
