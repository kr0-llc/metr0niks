"""Assemble the Juggernaut from juggernaut.rig.json with the M1/M2 parts.
usage: preview_m1_m2.py <mesh dir> <out.glb> [lean_deg] [head_counter]
lean tips the upper body (torso, head, arms) forward about the hip line;
the head counter-pitches by head_counter x lean about the neck pivot."""
import sys,json,numpy as np,trimesh
from scipy.spatial.transform import Rotation as R
D,OUT=sys.argv[1],sys.argv[2];LEAN=float(sys.argv[3]) if len(sys.argv)>3 else 0;HC=float(sys.argv[4]) if len(sys.argv)>4 else 0.7
rig=json.load(open(f'{D}/juggernaut.rig.json'));A=rig['assembly']
def load(f): return trimesh.load(f'{D}/{f}',force='scene').to_geometry()
files={'super-upper-arm':'juggernaut-super-upper-arm.glb','super-forearm':'juggernaut-super-forearm.glb','small-arm':'juggernaut-small-arm.glb','thigh':'juggernaut-thigh.glb','shin':'juggernaut-shin-short.glb'}
parts={'torso':load('juggernaut-torso-headless.glb'),'head':load('juggernaut-head.glb')}
neck=np.array(rig['head']['joints']['neck']['center'])
for k,a in A.items():
    if k.startswith('_'):continue
    p=a['part'];g=load(files[p]);c=np.array(rig['shin-short' if p=='shin' else p]['joints']['ball']['center'])
    v=R.from_quat(a['rotation']).apply((g.vertices-c)*a['scale'])+np.array(a['ball_at'])
    if a.get('mirror_x'): v[:,0]*=-1;g.invert()
    g.vertices=v;parts[k]=g
hip=np.array([0,-0.438,0])
up=R.from_euler('x',LEAN,degrees=True)
hv=parts['head'].vertices;parts['head'].vertices=R.from_euler('x',-HC*LEAN,degrees=True).apply(hv-neck)+neck
for k in ('torso','head','super-upper-arm','super-forearm','small-arm'):
    parts[k].vertices=up.apply(parts[k].vertices-hip)+hip
sc=trimesh.Scene()
for n,g in parts.items(): sc.add_geometry(g,node_name=n,geom_name=n)
lo,hi=sc.bounds;print('height',round(hi[1]-lo[1],3));sc.export(OUT)
