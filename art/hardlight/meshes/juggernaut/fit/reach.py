"""Reach check for a gorilla gait: lean the upper body forward about the hips, pop the
super shoulder out to the cup mouth, swing the arm, and see how close the fist gets to
the ground. Torso units (torso height 1). Ground = lowest shin vertex.  python3 reach.py
"""
import json,numpy as np,trimesh
from scipy.spatial.transform import Rotation as Rot
D='/home/user/metr0niks/art/hardlight/meshes/juggernaut/'
rig=json.load(open(D+'juggernaut.rig.json'))
def load(n): return trimesh.load(D+f'juggernaut-{n}.glb',force='scene').to_geometry()
T=load('torso');T.apply_scale(1/np.ptp(T.vertices[:,1]))
def placed(key):
    a=rig['assembly'][key];n=a['part'];B=np.array(rig[n]['joints']['ball']['center'])
    v=load(n).vertices-B
    if a.get('mirror_x'): v=v*[-1,1,1]
    return Rot.from_quat(a['rotation']).apply(v*a['scale'])+np.array(a['ball_at']),np.array(a['ball_at'])
UA,Pu=placed('super-upper-arm');FA,Pf=placed('super-forearm');SA,Ps=placed('small-arm')
SH,_=placed('shin');SHm,_=placed('shin_m')
ground=min(SH[:,1].min(),SHm[:,1].min());top=T.vertices[:,1].max()
H=top-ground
hip=np.array([0,-0.44,0.0])
mouthR=np.array([-0.3423,0.1252,-0.0058])           # right shoulder cup mouth (jp.shR)
def tipy(v): return v[:,1].min()
rest=min(tipy(FA),tipy(UA));print(f'height {H:.3f}  ground {ground:.3f}  super fist rest {(rest-ground)/H*100:.1f}% of height up; small arm {(tipy(SA)-ground)/H*100:.1f}%')
def best(lean,pop,arm):
    Rl=Rot.from_euler('x',lean,degrees=True)          # +x rotation: top tips toward +z (front)
    L=lambda p:Rl.apply(p-hip)+hip
    out=None
    for f in range(-50,61,5):
      for y in (-20,0,20):
        Rs=Rot.from_euler('y',y,degrees=True)*Rot.from_euler('x',-f,degrees=True)
        if arm=='super':
          piv=Pu+(mouthR-Pu)*pop
          for e in (0,20,40):
            Re=Rs*Rot.from_euler('x',-e,degrees=True)
            pf=Rs.apply(Pf-Pu)+piv
            fa=Re.apply(FA-Pf)+pf
            g=(tipy(L(fa))-ground)/H
            if out is None or g<out[0]: out=(g,f,y,e)
        else:
          sa=Rs.apply(SA-Ps)+Ps
          g=(tipy(L(sa))-ground)/H
          if out is None or g<out[0]: out=(g,f,y,0)
    return out
print('lean  pop   super fist gap  (flex,yaw,elbow)   small arm gap')
for lean in (0,25,30,35):
  for pop in (0,1):
    g,f,y,e=best(lean,pop,'super');gs=best(lean,0,'small')
    print(f'{lean:3d}  {"mouth" if pop else "seat ":5s}  {g*100:6.1f}% ({g*H:.3f} tu)  ({f},{y},{e})   {gs[0]*100:6.1f}%')
# Crouch (hips drop by thigh/shin bend, a 30/30 bend ~0.11 tu) and a longer forearm (scale about its ball).
def bend_drop(a,b): return 0.30*(1-np.cos(np.radians(a)))+0.517*(1-np.cos(np.radians(b)))
FA0=FA.copy()
print('\nlean35 + mouth + crouch, forearm scale -> fist gap')
for kb in (20,30,40):
  for s in (1.0,1.05,1.10,1.15):
    FA=(FA0-Pf)*s+Pf
    g,f,y,e=best(35,1,'super');drop=bend_drop(kb,kb)
    print(f'knee/hip bend {kb:2d} (drop {drop:.3f})  forearm x{s:.2f}: gap {(g*H-drop):+.3f} tu ({(g*H-drop)/H*100:+.1f}%)')
FA=FA0
