import sys, json, numpy as np
sys.path.insert(0,'/home/kr0/Developer/Metr0niks/.claude/worktrees/festive-sinoussi-8f93d0/art/hardlight/meshes/warden/fit')
import wj
D='/tmp/claude-1000/elite-dec/'
def region(P,N,mask): return P[mask],N[mask]
out={}
def ball(name,part,mask_fn,rmin,rmax):
    m,P,N=wj.load(D+part+'.glb'); k=mask_fn(P); f=wj.sphere(P[k],N[k],+1,rmin,rmax,iters=6000)
    out[name]=f; print(name,f)
def cup(name,part,mask_fn,rmin,rmax,hint):
    m,P,N=wj.load(D+part+'.glb'); k=mask_fn(P); f=wj.cup(P[k],N[k],rmin,rmax,hint,iters=6000)
    out[name]=f; print(name,{x:f[x] for x in ['seat','mouth','axis','r','n','depth']} if f else None)
for p in ['base','torso','upper-arm','forearm','thigh','shin']:
    m,P,N=wj.load(D+p+'.glb'); print(p,'bounds',P.min(0).round(3),P.max(0).round(3))
ball('torso.waist','torso',lambda P:P[:,1]<-0.25,0.03,0.15)
cup('torso.shoulder_r','torso',lambda P:P[:,0]>0.2,0.04,0.2,[1,0,0])
cup('torso.shoulder_l','torso',lambda P:P[:,0]<-0.2,0.04,0.2,[-1,0,0])
cup('base.waist','base',lambda P:P[:,1]>0.1,0.03,0.2,[0,1,0])
cup('base.hip_fr','base',lambda P:(P[:,0]>0.15)&(P[:,2]>0),0.03,0.2,[1,0,0])
cup('base.hip_rr','base',lambda P:(P[:,0]>0.15)&(P[:,2]<0),0.03,0.2,[1,0,0])
cup('base.hip_fl','base',lambda P:(P[:,0]<-0.15)&(P[:,2]>0),0.03,0.2,[-1,0,0])
cup('base.hip_rl','base',lambda P:(P[:,0]<-0.15)&(P[:,2]<0),0.03,0.2,[-1,0,0])
ball('upper-arm.shoulder','upper-arm',lambda P:P[:,1]>0.1,0.02,0.12)
cup('upper-arm.elbow','upper-arm',lambda P:P[:,1]<-0.25,0.03,0.2,[0,-1,0])
ball('forearm.elbow','forearm',lambda P:P[:,1]>0.2,0.04,0.2)
ball('thigh.hip_a','thigh',lambda P:(P[:,1]>0.2)&(P[:,0]>0.05),0.04,0.2)
ball('thigh.hip_b','thigh',lambda P:(P[:,1]>0.2)&(P[:,0]<-0.05),0.04,0.2)
cup('thigh.knee','thigh',lambda P:P[:,1]<-0.25,0.04,0.25,[0,-1,0])
ball('shin.knee','shin',lambda P:P[:,1]>0.2,0.03,0.15)
json.dump(out,open('/tmp/claude-1000/elite-fit/fits.json','w'),indent=1)
