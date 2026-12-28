# How much sky each corner of a piece sees past the piece itself, standing on open ground. Run: blender -b --python district_ao.py -- <pieces> <part> <parts>
import bpy,sys,os,math,glob,numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D,A,B=sys.argv[sys.argv.index('--')+1:][:3]; os.makedirs(D+'/ao',exist_ok=True); N_=26; DIR=[]
for i in range(N_): u=(i+.5)/N_; a=i*2.399963; r=math.sqrt(u); DIR.append((r*math.cos(a),r*math.sin(a),math.sqrt(1-u)))
L=sorted(glob.glob(D+'/*.npz'),key=lambda f:-os.path.getsize(f))
for f in L[int(A)::int(B)]:
    n=os.path.basename(f)[:-4]; o=D+'/ao/'+n+'.npy'
    if os.path.exists(o) and os.path.getmtime(o)>os.path.getmtime(f): continue
    z=np.load(f); V=z['V'].astype(float); F=z['F']; N=z['N'].astype(float); mats=[str(m) for m in z['mats']]; M=z['M']; solid=[i for i in range(len(F)) if not mats[M[i]].startswith('glass') and mats[M[i]]!='posters']
    T=BVHTree.FromPolygons(V.tolist(),F[solid].tolist()); lo,hi=V.min(0),V.max(0); out=np.ones(F.shape,np.float32); K={}; big=max(hi-lo); st=max(.03,big/70)
    for i in range(len(F)):
        for j in range(3):
            p=V[F[i,j]]; nn=N[i,j]; k=(round(p[0]/st),round(p[1]/st),round(p[2]/st),round(nn[0]*2),round(nn[1]*2),round(nn[2]*2)); r=K.get(k)
            if r is None:
                q=Vector(nn).normalized() if abs(nn).sum()>1e-3 else Vector((0,0,1)); u=q.orthogonal().normalized(); w=q.cross(u); s=Vector(p)+q*(.004+st*.15); e=e0=0
                for a,b,c in DIR:
                    d=u*a+w*b+q*c; g=(1+2*d.z)/3 if d.z>0 else .20; e0+=g; h=T.ray_cast(s,d,4.)
                    if h[0] is not None: e+=.12*g
                    elif d.z<-.02:
                        t=max(0,p[2])/-d.z; x,y=p[0]+d.x*t,p[1]+d.y*t; e+=g*(.25 if lo[0]<x<hi[0] and lo[1]<y<hi[1] else 1)
                    else: e+=g
                r=K[k]=min(1,e/e0)
            out[i,j]=r
    np.save(o,out); print('##',n,len(K),round(float(out.mean()),2),flush=True)
