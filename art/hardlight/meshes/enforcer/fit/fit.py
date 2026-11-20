# ASSET-080 joint fits (runbook step 8) on the decimated parts in /tmp/claude-0/enf/dec (decimate: warden/fit/decimate_fs.py; colour: retint.py).
import sys, json, numpy as np
sys.path.insert(0,'/home/user/metr0niks/art/hardlight/meshes/warden/fit'); import wj
D='/tmp/claude-0/enf/dec/'; out={}
for p in ['torso','pelvis','upper-arm','forearm','thigh','shin','wing','lance']:
    m,P,N=wj.load(D+p+'.glb'); print(p,'bounds',P.min(0).round(3),P.max(0).round(3))
def ball(name,part,mf,rmin,rmax):
    m,P,N=wj.load(D+part+'.glb'); k=mf(P); f=wj.sphere(P[k],N[k],+1,rmin,rmax,iters=6000); out[name]=f; print(name,f)
def cup(name,part,mf,rmin,rmax,hint):
    m,P,N=wj.load(D+part+'.glb'); k=mf(P); f=wj.cup(P[k],N[k],rmin,rmax,hint,iters=6000); out[name]=f; print(name,{x:f[x] for x in ['seat','mouth','axis','r','n','depth']} if f else None)
ball('torso.waist','torso',lambda P:P[:,1]<-0.3,0.03,0.15)
cup('torso.shoulder_r','torso',lambda P:P[:,0]>0.22,0.03,0.15,[1,0,0])
cup('torso.shoulder_l','torso',lambda P:P[:,0]<-0.22,0.03,0.15,[-1,0,0])
cup('pelvis.waist','pelvis',lambda P:P[:,1]>0.25,0.05,0.3,[0,1,0])
ball('upper-arm.shoulder','upper-arm',lambda P:(P[:,1]>0.1)&(P[:,0]>0.08),0.03,0.12)
cup('upper-arm.elbow','upper-arm',lambda P:P[:,1]<-0.3,0.02,0.15,[0,-1,0])
ball('forearm.elbow','forearm',lambda P:P[:,1]>0.25,0.03,0.15)
ball('thigh.hip','thigh',lambda P:P[:,1]>0.3,0.03,0.15)
cup('thigh.knee','thigh',lambda P:P[:,1]<-0.3,0.03,0.15,[0,-1,0])
ball('shin.knee','shin',lambda P:P[:,1]>0.3,0.03,0.15)
json.dump(out,open('fits.json','w'),indent=1)
