import sys, json, numpy as np, trimesh
rng=np.random.default_rng(1)
def load(p):
    s=trimesh.load(p,force='scene')
    m=s.to_geometry() if hasattr(s,'to_geometry') else s.dump(concatenate=True)
    v=np.asarray(m.vertices); n=np.asarray(m.vertex_normals)
    # Tripo scene frame: raw (x,y,z)->(-z,y,x)  (the glb scene node already applies it in to_geometry? check by flag)
    return m,v,n
def fit(v,n,sign,mask,rmin,rmax,iters=4000,tol=0.012):
    idx=np.where(mask)[0]; best=None
    if len(idx)<20: return None
    P=v[idx];N=n[idx]
    for _ in range(iters):
        i,j=rng.choice(len(idx),2,replace=False)
        a,b=P[i],P[j]; na,nb=N[i]*sign,N[j]*sign
        # c = a - r na = b - r nb  -> r (nb-na) = b-a
        d=nb-na; dd=d@d
        if dd<1e-4: continue
        r=(b-a)@d/dd
        if not (rmin<r<rmax): continue
        c=a-r*na
        dist=np.linalg.norm(P-c,axis=1)
        dirs=(P-c)/np.maximum(dist[:,None],1e-9)
        ok=(np.abs(dist-r)<tol*max(r,0.05)/0.05*0.5+0.004)&((dirs*N*sign).sum(1)>0.8)
        k=ok.sum()
        # coverage: spread of inlier directions
        if k<15: continue
        cov=np.linalg.norm(dirs[ok].mean(0))  # 0=full sphere,1=a patch
        score=k*(1.2-cov)
        if best is None or score>best[0]:
            best=(score,c.copy(),r,int(k),float(cov))
    if best is None: return None
    # refine center with inliers (least squares sphere)
    s,c,r,k,cov=best
    return dict(center=c.round(4).tolist(),r=round(float(r),4),inliers=k,cov=round(cov,2))

def slab(v,n,d,mask,eps=0.03):
    d=np.asarray(d,float);d/=np.linalg.norm(d)
    idx=np.where(mask)[0];t=v[idx]@d
    sel=idx[t>t.max()-eps*(t.max()-t.min())]
    c=v[sel].mean(0)
    w=v[sel]-c; w-=np.outer(w@d,d)
    return dict(center=c.round(4).tolist(),r=round(float(np.linalg.norm(w,axis=1).mean()),4),axis=d.round(3).tolist(),n=int(len(sel)))

def cup2(v,n,mask,rmin,rmax,away_from,iters=6000):
    f=fit(v,n,-1,mask,rmin,rmax,iters=iters,tol=0.02)
    if f is None: return None
    c=np.array(f['center']);r=f['r']
    idx=np.where(mask)[0];P=v[idx];N=n[idx]
    dist=np.linalg.norm(P-c,axis=1);dirs=(P-c)/np.maximum(dist[:,None],1e-9)
    # inliers for a cylinder: radial distance ~ r, normals pointing to axis; first approximate with sphere inliers widened
    ok=(np.abs(dist-r)<0.35*r)&((dirs*-N).sum(1)>0.5)
    Q=P[ok];M=N[ok]
    w,U=np.linalg.eigh(np.cov(M.T)); ax=U[:,0]
    if (c-np.asarray(away_from))@ax<0: ax=-ax
    # refine: radial distance to the axis line through c
    rad=np.linalg.norm((Q-c)-np.outer((Q-c)@ax,ax),axis=1)
    keep=np.abs(rad-np.median(rad))<0.25*np.median(rad)
    Q=Q[keep]; cc=Q.mean(0); cc=c+ax*((cc-c)@ax)  # project centroid onto axis
    t=(Q-cc)@ax; mouth=cc+ax*np.quantile(t,0.95)
    return dict(center=mouth.round(4).tolist(),seat=cc.round(4).tolist(),r=round(float(np.median(rad[keep])),4),axis=ax.round(3).tolist(),n=int(keep.sum()))
