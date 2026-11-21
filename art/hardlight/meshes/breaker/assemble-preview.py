import json,numpy as np,trimesh
from scipy.spatial.transform import Rotation as R
import os
D=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','')  # art/hardlight/meshes/
OUT=os.environ.get('OUT','breaker-assembled.glb')
def raw(f):
    s=trimesh.load(D+f,force='scene');g=list(s.geometry.values())[0].copy()
    g.apply_scale(1/np.ptp(g.vertices,axis=0).max());return g
def yaw(g,deg): g.apply_transform(trimesh.transformations.rotation_matrix(np.radians(deg),[0,1,0]));return g
def piv(g,u,v,w):
    lo,hi=g.bounds;return lo+(hi-lo)*np.array([u,v,w])
T=yaw(raw('breaker-torso.glb'),-90)   # raw +X forward -> +Z
k=1/np.ptp(T.vertices[:,1]);T.apply_scale(k)   # torso height 1
# proportion pass r6 (kept by kr0 2026-11-21; defaults are r6, 'a bit chunky' against the canon turnaround): torso width TW and depth TD
T.apply_transform(np.diag([float(os.environ.get('TW','0.9')),1,float(os.environ.get('TD','0.9')),1]))
T=yaw(T,float(__import__('os').environ.get('TY','5')))  # torso yaw: 5 degrees makes it mirror-symmetric about the centreline (kr0 2026-11-16)
T.apply_translation(-piv(T,0.5,0,0.5))
# shoulders: u 0.08 / 0.92 on lateral X; which is left? left = +X in glTF (+Z front, +Y up -> +X is model's left)
shL=piv(T,0.97,0.58,0.55);shR=piv(T,0.03,0.58,0.55)
hipL=piv(T,0.70,0.03,0.45);hipR=piv(T,0.30,0.03,0.45)
parts=[('torso',T)]
AP=float(__import__('os').environ.get('AP','35'))
AS=float(os.environ.get('AS','1.7'))   # arm and weapon scale (canon arms reach the knee)
def place(g,p_src,p_dst,s):
    g.apply_translation(-p_src);g.apply_scale(s)
    g.apply_transform(trimesh.transformations.rotation_matrix(np.radians(AP),[1,0,0]))
    g.apply_translation(p_dst);return g
rt=k*1  # torso raw->unit
M=yaw(raw('breaker-arm-minigun.glb'),-90); parts.append(('minigun',place(M,piv(M,0.25,0.85,0.14) if False else piv(M,0.5,0.85,0.14),shL,AS*k*1.55/2.24)))
B=yaw(raw('breaker-arm-bunker.glb'),180); parts.append(('bunker',place(B,piv(B,0.5,0.85,0.38),shR,AS*k*1.7/2.24)))
P=trimesh.load(D+'breaker/breaker-pelvis.glb',force='scene').to_geometry()
cR=np.array([0.159,-0.045,0.077]);cL=np.array([-0.170,-0.042,-0.042])
lat=(cR-cL);lat[1]=0;lat/=np.linalg.norm(lat);fwd=np.cross(lat,[0,1,0])
pc=P.vertices.mean(0);pk=np.array([-0.05,0,0.135])
if fwd@pk<0: fwd=-fwd
Rm=np.stack([lat,[0,1,0],fwd])   # rows: new x,y,z
PS=float(__import__('os').environ.get('PS','1.35'))
def tp(x): return (Rm@(x-pc).T).T*PS
P.vertices=tp(P.vertices);sR=tp(cR);sL=tp(cL)
PW=float(__import__('os').environ.get('PW','1.2'))
for a in (P.vertices,sR[None],sL[None]): a[:,0]*=PW
sR=sR;sL=sL
top=P.vertices[:,1].max();off=np.array([0,-top+0.05,0])+np.array([0,0,piv(T,0.5,0,0.45)[2]])
P.vertices+=off;sR+=off;sL+=off
# right cup must be on the model's right (-X)
if sR[0]>0: P.vertices[:,0]*=-1;P.invert();sR[0]*=-1;sL[0]*=-1
print('pelvis width',np.ptp(P.vertices[:,0]).round(3),'cups',sR.round(3),sL.round(3))
parts.append(('pelvis',P));hipR,hipL=sR,sL
rig=json.load(open(D+'breaker/breaker-legs.rig.json'));A=rig['assembly']
for side,hip,mir in (('R',hipR,False),('L',hipL,True)):
    for n in ('breaker-thigh','breaker-shin'):
        g=trimesh.load(D+f'breaker/{n}.glb',force='scene').to_geometry()
        a=A[n];c=np.array(rig[n]['joints']['ball']['center'])
        LG=float(__import__('os').environ.get('LG','1.18'))
        v=R.from_quat(a['rotation']).apply((g.vertices-c)*a['scale'])
        G=LG*float(os.environ.get('TG' if n=='breaker-thigh' else 'SG','1.25' if n=='breaker-thigh' else '1.7'))   # per-part girth on top of LG
        v[:,0]*=G;v[:,2]*=G
        v=v+np.array(a['ball_at'])*np.array([LG,1,LG])
        LY=np.radians(float(__import__('os').environ.get('LY','-41')))  # leg yaw about the hip: -41 points the feet straight ahead (kr0 2026-11-16)
        v=v@np.array([[np.cos(LY),0,np.sin(LY)],[0,1,0],[-np.sin(LY),0,np.cos(LY)]]).T
        if mir: v[:,0]*=-1
        g.vertices=v+hip
        if mir: g.invert()
        parts.append((n+side,g))
# Waist seat (kr0 fix mark 2026-11-20: "alignment of torso and pelvis aren't correct").
# The torso mesh's waist (its lower body, y 0.05-0.3) is not centred on the torso's
# bounds: it sits about 0.08 to the model's left and 0.1 in front of the pelvis plate.
# Measure both centres and move the upper body (torso and arms) so the waist sits
# square on the pelvis plate, then sink it WS so the waist ring beds into the plate.
def sl_centre(V,y0,y1):
    q=V[(V[:,1]>=y0)&(V[:,1]<y1)]
    return np.array([(q[:,0].min()+q[:,0].max())/2,(q[:,2].min()+q[:,2].max())/2])
TV=T.sample(200000,seed=1) if 'seed' in trimesh.sample.sample_surface.__code__.co_varnames else T.sample(200000)
waist=np.mean([sl_centre(TV,y,y+0.02) for y in (0.1,0.15,0.2,0.25)],axis=0)
PV=P.vertices;ptop=PV[:,1].max()
plate=PV[(PV[:,1]>ptop-0.02)]
pc2=np.array([(plate[:,0].min()+plate[:,0].max())/2,(plate[:,2].min()+plate[:,2].max())/2])
WS=float(os.environ.get('WS','0.1'))
shift=np.array([pc2[0]-waist[0],-WS,pc2[1]-waist[1]])
print('waist',waist.round(3),'pelvis plate',pc2.round(3),'upper-body shift',shift.round(3))
for n,g in parts:
    if n in ('torso','minigun','bunker'): g.apply_translation(shift)
sc=trimesh.Scene()
for n,g in parts: sc.add_geometry(g,node_name=n,geom_name=n)
lo,hi=sc.bounds;print('bounds',lo.round(3),hi.round(3),'height',round(hi[1]-lo[1],3))
sc.export(OUT)
