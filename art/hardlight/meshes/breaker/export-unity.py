"""ASSET-051 r5 to Unity: bake the pelvis, right thigh and right shin of the kept r5 assembly (assemble-preview.py)
into GLBs whose vertices are in torso units (TU, torso height 1, glTF frame: +Y up, +Z front), each relative to its own
pivot: the pelvis to the torso's preview pivot (bounds 0.5, 0, 0.5 after the torso's +5 degree yaw), the thigh to its hip
ball, the shin to its knee ball. The left leg is the right one mirrored on X. Writes the pivots to breaker-r5.unity.json.
Run: python3 export-unity.py <out dir>   (TripoRig reads the json numbers, copied into BreakerR5)"""
import os,sys,json,runpy,numpy as np,trimesh
here=os.path.dirname(os.path.abspath(__file__));out=sys.argv[1] if len(sys.argv)>1 else here
os.environ.setdefault('OUT',os.path.join(out,'_assembled-tmp.glb'))
g=runpy.run_path(os.path.join(here,'assemble-preview.py'))
parts=dict(g['parts']);shift=g['shift']
rig=json.load(open(os.path.join(here,'breaker-legs.rig.json')))
A=rig['assembly'];LG=float(os.environ.get('LG','1.18'));LY=np.radians(float(os.environ.get('LY','-41')))
Ry=np.array([[np.cos(LY),0,np.sin(LY)],[0,1,0],[-np.sin(LY),0,np.cos(LY)]])
def leg_pt(local):   # a point given relative to the hip ball in the leg's pre-yaw frame, as assemble-preview places it
    return (np.array(local)*np.array([LG,1,LG]))@Ry.T
hipR=g['hipR'];knee_rel=leg_pt(A['breaker-shin']['ball_at'])
piv=shift.copy()   # the torso preview pivot sits at shift after the r5 move; everything below is relative to it
res={}
def save(name,mesh,origin):
    m=mesh.copy();m.vertices=m.vertices-origin
    t=m.visual.material.baseColorTexture   # keep the bake a JPEG (trimesh writes anything else as PNG, 4x the size)
    if t is not None and t.format!='JPEG':
        import io;from PIL import Image;b=io.BytesIO();t.convert('RGB').save(b,'JPEG',quality=92);b.seek(0);m.visual.material.baseColorTexture=Image.open(b)
    m.export(os.path.join(out,f'breaker-r5-{name}.glb'))
    res[name]={'origin_tu':(origin-piv).round(5).tolist(),'min_tu':(m.vertices.min(0)).round(5).tolist(),'max_tu':(m.vertices.max(0)).round(5).tolist()}
save('pelvis',parts['pelvis'],piv)
save('thigh',parts['breaker-thighR'],hipR)
save('shin',parts['breaker-shinR'],hipR+knee_rel)
sole=min(parts['breaker-shinR'].vertices[:,1].min(),parts['breaker-shinL'].vertices[:,1].min())
res['_how']=__doc__.strip();res['hipR_tu']=(hipR-piv).round(5).tolist();res['hipL_tu']=(g['hipL']-piv).round(5).tolist()
res['knee_from_hip_tu']=knee_rel.round(5).tolist();res['sole_y_tu']=round(float(sole-piv[1]),5)
res['torso_yaw_deg']=float(os.environ.get('TY','5'));res['upper_body_shift_tu']=shift.round(5).tolist()
json.dump(res,open(os.path.join(out,'breaker-r5.unity.json'),'w'),indent=1)
os.remove(os.environ['OUT']) if os.environ['OUT'].endswith('_assembled-tmp.glb') else None
print(json.dumps({k:v for k,v in res.items() if k!='_how'},indent=1))
