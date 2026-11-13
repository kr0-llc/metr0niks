import joints,numpy as np,json
out={}
def L(n):
    m,v,nn=joints.load(f'../jv2-{n}.glb');lo,hi=v.min(0),v.max(0);return v,nn,(v-lo)/(hi-lo),np.linalg.norm(hi-lo)
def far_cup(v,nn,ball,frac=0.03):
    d=np.linalg.norm(v-ball,axis=1);far=v[d>np.quantile(d,0.97)].mean(0);ax=far-ball
    return joints.slab(v,nn,ax,np.ones(len(v),bool),frac)
v,nn,u,D=L('torso')
out['torso']=dict(shoulder_l_cup=joints.slab(v,nn,[1,0,0],u[:,1]>0.45),shoulder_r_cup=joints.slab(v,nn,[-1,0,0],u[:,1]>0.45),
  hip_l_cup=joints.slab(v,nn,[0,-1,0],u[:,0]>0.5),hip_r_cup=joints.slab(v,nn,[0,-1,0],u[:,0]<0.5))
for n,mask_fn,cup in [('super-upper-arm',lambda u:np.ones(len(u),bool),True),('super-forearm',lambda u:u[:,1]>0.6,False),('small-arm',lambda u:u[:,1]>0.6,False),('thigh',lambda u:u[:,1]>0.5,True),('shin',lambda u:u[:,1]>0.6,False)]:
    v,nn,u,D=L(n)
    b=joints.fit(v,nn,1,mask_fn(u),0.02*D,(0.1 if n=='super-upper-arm' else 0.2)*D,iters=6000)
    e=dict(ball=b)
    if cup: e['cup']=far_cup(v,nn,np.array(b['center']))
    if n=='super-forearm' or n=='small-arm':
        d=np.linalg.norm(v-np.array(b['center']),axis=1);e['tip']=v[d>np.quantile(d,0.98)].mean(0).round(4).tolist()
    if n=='shin':
        e['sole_y']=float(v[:,1].min())
    e['bounds']=[v.min(0).round(4).tolist(),v.max(0).round(4).tolist()]
    out[n]=e
json.dump(out,open('joints.json','w'),indent=1)
for k,x in out.items(): print(k,json.dumps(x)[:400])
