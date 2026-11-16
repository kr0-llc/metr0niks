# Shield rig numbers and preview composites (2026-11-16). Prints the rig.json 'shield' block; the figure renders need the preview assembler's out.json and assembled glb (A = its folder, O = an output folder).
import json, numpy as np, trimesh
from scipy.spatial.transform import Rotation as R
J='/home/user/metr0niks/art/hardlight/meshes/juggernaut/'; O='/tmp/claude-0/r/plates/'; A='/tmp/claude-0/r/a12/'
rig=json.load(open(J+'juggernaut.rig.json')); j=rig['super-forearm']['joints']
b=np.array(j['ball']['center']); t=np.array(j['tip']); L=t-b; Lh=L/np.linalg.norm(L)
fz=np.array([0.0385,0.6226,0.7816]); fz-=(fz@Lh)*Lh; fz/=np.linalg.norm(fz)
up=np.cross(fz,Lh)                       # side that is up when the forearm is raised across the chest, band forward
base=R.from_matrix(np.stack([np.cross(-Lh,fz),-Lh,fz],1))   # plate frame at angle 0: plate +Y along -Lh (toward elbow), +Z = fz
mount=b+0.6*L+fz*0.035; K=2.185807440067622; S=1.0/K
P=[('side',0.85),('side',1.0),('centre',1.0),('side',1.0),('side',0.85)]
def plate_T(i,mode):
    n,k=P[i]; c=i-2
    if mode=='folded': a=0.0; off=np.zeros(3)
    else: a=-(90+8*c); off=Lh*(0.10*c/K)       # rail slide along the forearm, then swing up; outer plates lean out
    lift=fz*(0.004*(2-abs(c)))               # centre plate on top of the stack
    T=np.eye(4); T[:3,:3]=(base*R.from_euler('z',a,degrees=True)).as_matrix()*S*k; T[:3,3]=mount+off+lift
    return T,a,off
def check_up():
    T,_,_=plate_T(2,'deployed'); d=T[:3,:3]@[0,1,0]; return float(d@up/np.linalg.norm(d))
def plates_in_forearm(mode):
    out=[]
    for i,(n,k) in enumerate(P):
        g=list(trimesh.load(J+'juggernaut-shield-%s.glb'%n).geometry.values())[0].copy()
        T,_,_=plate_T(i,mode); g.apply_transform(T); out.append(g)
    return out
def forearm_world(q,bw):
    T=np.eye(4); T[:3,:3]=R.from_quat(q).as_matrix()*K; T[:3,3]=np.array(bw)-R.from_quat(q).apply(b*K); return T
if __name__=='__main__':
    print('deployed centre plate points along up:',round(check_up(),3))
    o=json.load(open(A+'out.json'))['super-forearm']
    s=trimesh.load(A+'r12-assembled.glb'); Tw=forearm_world(o['quat'],o['ball_world'])
    for g in plates_in_forearm('folded'): g.apply_transform(Tw); s.add_geometry(g)
    s.export(O+'fig-folded.glb')
    # block check: forearm raised across the chest (ball at the right, tip toward +X), band (fz) facing +Z
    s=trimesh.load(A+'r12-assembled.glb')
    for n in list(s.graph.nodes_geometry):
        if s.graph[n][1]=='GLTF_3': s.graph.update(n, geometry=None) if False else s.delete_geometry('GLTF_3')
    Rb=R.align_vectors([[1,0,0],[0,0,1]],[Lh,fz])[0]
    Tb=np.eye(4); Tb[:3,:3]=Rb.as_matrix()*K; Tb[:3,3]=np.array([-0.42,-0.16,0.50])-Rb.apply(b*K)
    g=trimesh.load(J+'juggernaut-super-forearm.glb',force='mesh'); g.apply_transform(Tb); s.add_geometry(g)
    for g in plates_in_forearm('deployed'): g.apply_transform(Tb); s.add_geometry(g)
    s.export(O+'fig-block.glb')
    rows=[]
    for i,(n,k) in enumerate(P):
        T,a,off=plate_T(i,'deployed')
        rows.append({'part':'shield-'+n,'scale':k,'deployed_angle_deg':a,'deployed_slide_forearm':np.round(off,4).tolist(),'stack_lift_forearm':np.round(fz*(0.004*(2-abs(i-2))),4).tolist()})
    print(json.dumps({'mount_forearm':np.round(mount,4).tolist(),'hinge_axis_forearm':np.round(fz,4).tolist(),'plate_rest_rotation_xyzw':np.round(base.as_quat(),4).tolist(),'up_forearm':np.round(up,4).tolist(),'plate_scale_in_forearm':round(1/K,4),'plates':rows}))
