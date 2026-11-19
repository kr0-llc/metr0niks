import sys, numpy as np, trimesh
sys.path.insert(0,'/home/kr0/Developer/Metr0niks/.claude/worktrees/festive-sinoussi-8f93d0/art/hardlight/meshes/warden/fit'); import wj
D='/tmp/claude-1000/elite-dec/'
# gun forearm: ball from -X to +Y (rotate -90 deg about Z), centre the mesh
s=trimesh.load(D+'gun-forearm.glb',force='scene'); g=s.to_geometry()
g.apply_transform(trimesh.transformations.rotation_matrix(np.radians(-90),[0,0,1]))
g.apply_translation(-g.bounds.mean(0)); g.export(D+'gun-forearm.glb')
m,P,N=wj.load(D+'gun-forearm.glb'); k=P[:,1]>0.2
print('gun ball', wj.sphere(P[k],N[k],+1,0.04,0.2,iters=6000)); print('gun bounds', P.min(0).round(3), P.max(0).round(3))
# spear: thicken the shaft (below the blade) 1.8x across, keep the blade
s=trimesh.load(D+'spear.glb',force='scene'); g=s.to_geometry(); V=np.asarray(g.vertices).copy()
c=V[:,[0,2]].mean(0) if False else np.array([np.median(V[V[:,1]<0.1,0]), np.median(V[V[:,1]<0.1,2])])
sel=V[:,1]<0.12; V[sel,0]=c[0]+(V[sel,0]-c[0])*1.8; V[sel,2]=c[1]+(V[sel,2]-c[1])*1.8
g.vertices=V; g.export(D+'spear.glb'); print('spear axis', c.round(4), 'bounds', V.min(0).round(3), V.max(0).round(3))
