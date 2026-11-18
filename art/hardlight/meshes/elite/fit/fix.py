import sys, json, numpy as np, trimesh
sys.path.insert(0,'/home/kr0/Developer/Metr0niks/.claude/worktrees/festive-sinoussi-8f93d0/art/hardlight/meshes/warden/fit')
import wj
D='/tmp/claude-1000/elite-dec/'
fits=json.load(open('fits.json'))
m,P,N=wj.load(D+'upper-arm.glb'); k=(P[:,0]<-0.08)&(P[:,1]>0.0)
for s in (1,2,3): print('ua ball', wj.sphere(P[k],N[k],+1,0.03,0.12,iters=6000,seed=s))
# remove thigh ball b (mesh -X): drop faces with all verts inside 1.25 r of its centre and above the stem base
s=trimesh.load(D+'thigh.glb',force='scene'); g=list(s.geometry.values())[0]
c=np.array(fits['thigh.hip_b']['center']); r=fits['thigh.hip_b']['r']
V=np.asarray(g.vertices); inside=(np.linalg.norm(V-c,axis=1)<1.3*r)|((V[:,0]<c[0]+0.3*r)&(np.abs(V[:,1]-c[1])<0.7*r)&(np.abs(V[:,2]-c[2])<0.6*r)&(V[:,0]<-0.07))
keep=~inside[g.faces].all(1); print('thigh faces drop',(~keep).sum())
g.update_faces(keep); g.remove_unreferenced_vertices(); g.export(D+'thigh.glb')
