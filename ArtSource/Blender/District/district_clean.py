# Two surfaces in one place flicker. Before anything is written, every flat piece is held against the others that lie in the same plane and
# face the same way: one that is wholly covered by its like is dropped, any other is lifted off by 2.5 mm, the smaller over the larger.
# Read by district_export.py.
from collections import defaultdict
_t=__import__("time").time(); LOOK=defaultdict(list); BYID=[]; SKIPM={'ground','glass','tape','wire','col','window','rubble'}|{'roadpaint','patch','posters','blood','scorch','shade','leak'}
for n,(v,f,x) in G.items():
    if n.startswith(('COL_','City','TREE','Sway','Hill','L1','L2','L3','L4')) or n in('Wires','Victims','Blood','Marks','Play'): continue
    for k,(m,q,_) in enumerate(f):
        if m in SKIPM or len(q)<3: continue
        P=[v[i] for i in q]; nx=ny=nz=0.
        for a,b in zip(P,P[1:]+P[:1]): nx+=(a[1]-b[1])*(a[2]+b[2]); ny+=(a[2]-b[2])*(a[0]+b[0]); nz+=(a[0]-b[0])*(a[1]+b[1])
        l=math.sqrt(nx*nx+ny*ny+nz*nz)
        if l<8e-4: continue
        nx/=l; ny/=l; nz/=l; o=sum(p[0]*nx+p[1]*ny+p[2]*nz for p in P)/len(P)
        if max(abs(p[0]*nx+p[1]*ny+p[2]*nz-o) for p in P)>.002: continue
        ax=max(range(3),key=lambda i:abs((nx,ny,nz)[i])); u,w=[(1,2),(2,0),(0,1)][ax]; Q=[(p[u],p[w]) for p in P]; i=len(BYID)
        BYID.append((n,k,m,(nx,ny,nz),l/2,Q,o)); key=(round(nx*50),round(ny*50),round(nz*50)); LOOK[key].append((o,i,min(p[0] for p in Q),max(p[0] for p in Q),min(p[1] for p in Q),max(p[1] for p in Q)))
def _over(A,B,e=.004):
    """convex shapes that share more than an edge"""
    for P,O in((A,B),(B,A)):
        for (x0,y0),(x1,y1) in zip(P,P[1:]+P[:1]):
            a,b=y1-y0,x0-x1; l=math.hypot(a,b)
            if l<1e-6: continue
            a/=l; b/=l; pa=[p[0]*a+p[1]*b for p in P]; po=[p[0]*a+p[1]*b for p in O]
            if min(max(pa),max(po))-max(min(pa),min(po))<e: return False
    return True
def _in(A,B,e=.003):
    """A lies wholly in B"""
    s=0
    for (x0,y0),(x1,y1) in zip(B,B[1:]+B[:1]):
        l=math.hypot(x1-x0,y1-y0)
        if l<1e-6: continue
        D=[((x1-x0)*(p[1]-y0)-(y1-y0)*(p[0]-x0))/l for p in A]
        if s==0: s=1 if max(D)>-min(D) else -1
        if min(d*s for d in D)<-e: return False
    return True
NEXT=defaultdict(set)
for L_ in LOOK.values():
    L_.sort(); CELLS=defaultdict(list)
    for o,i,x0,x1,y0,y1 in L_:
        for c in{(a,b) for a in range(int(x0//2),int(x1//2)+1) for b in range(int(y0//2),int(y1//2)+1)}: CELLS[c].append((o,i,x0,x1,y0,y1))
    for C_ in CELLS.values():
        for a in range(len(C_)):
            o,i,x0,x1,y0,y1=C_[a]
            for b in range(a+1,len(C_)):
                p,j,u0,u1,w0,w1=C_[b]
                if p-o>.0018: break
                if u0>x1-.004 or u1<x0+.004 or w0>y1-.004 or w1<y0+.004 or j in NEXT[i]: continue
                if _over(BYID[i][5],BYID[j][5]): NEXT[i].add(j); NEXT[j].add(i)
GONE=defaultdict(set); LAY={}; lifted=0
for i in sorted((i for i in NEXT if NEXT[i]),key=lambda i:(-BYID[i][4],i)):
    n,k,m,N_,ar,Q,o=BYID[i]; under=[j for j in NEXT[i] if j in LAY]
    if any(BYID[j][2]==m and _in(Q,BYID[j][5]) for j in under): GONE[n].add(k); continue
    h=1+max((LAY[j] for j in under),default=-1); LAY[i]=min(h,5)
    if h:
        v,f,x=G[n]; d=.0025*min(h,5); s=len(v); q=f[k][1]; v+=[(v[a][0]+N_[0]*d,v[a][1]+N_[1]*d,v[a][2]+N_[2]*d) for a in q]; f[k]=(m,tuple(range(s,s+len(q))),f[k][2]); lifted+=1
for n,D_ in GONE.items():
    v,f,x=G[n]; keep=[k for k in range(len(f)) if k not in D_]; G[n]=(v,[f[k] for k in keep],{j:x[k] for j,k in enumerate(keep) if k in x})
print('surfaces in one place: %d dropped, %d lifted, %.1f s'%(sum(map(len,GONE.values())),lifted,__import__('time').time()-_t))
