"""Memory Station: production model kit. 1 unit = 1 m, z up. Blender (x, y, z) becomes Unity (x, z, y).
Every primitive writes its own corner normals (bevels shade round), uv in metres, and vertex colour:
R edge wear, G occlusion, B tone of the part, A palette index / 8 (cables)."""
import bpy, math, random, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
V=Vector
def unit(v): v=V(v); return v.normalized()
class Mod:
    def __init__(s,name,lod=0): s.name=name; s.lod=lod; s.V=[]; s.F=[]; s.N=[]; s.U=[]; s.C=[]; s.M=[]; s.K=[]; s.mats=[]; s.st=[Matrix()]; s.tone=.5; s.pal=0.; s.keep=True; s.dens=1.; s.D=[]; s._w={}; s.L=[]; s.cur=-1; s.nch=0
    def at(s,p=(0,0,0),rz=0.,m=None): s.st.append(s.st[-1]@(m or (Matrix.Translation(p)@Matrix.Rotation(rz,4,'Z')))); return s
    def __enter__(s): return s
    def __exit__(s,*a): s.st.pop()
    def part(s,tone=None,keep=None): s._w={}; s.tone=s.tone if tone is None else tone; s.keep=s.keep if keep is None else keep
    def poly(s,P,N,U,mat,R=0.):
        m=s.st[-1]; r=m.to_3x3(); idx=[]
        for p in P:
            q=m@V(p); k=(round(q.x,5),round(q.y,5),round(q.z,5)); i=s._w.get(k)
            if i is None: i=len(s.V); s.V.append(q); s._w[k]=i
            idx.append(i)
        if len(set(idx))<3: return
        if len(set(idx))<len(idx): keep=[j for j in range(len(idx)) if idx[j] not in idx[:j]]; idx=[idx[j] for j in keep]; N=[N[j] for j in keep]; U=[U[j] for j in keep]; R=[R[j] for j in keep] if isinstance(R,(list,tuple)) else R
        q=[s.V[i] for i in idx]; w=V((0,0,0))      # the winding always follows the given normals
        for i in range(len(q)): w+=(q[i-1]-q[0]).cross(q[i]-q[0])
        if w.dot(sum((r@V(n) for n in N),V((0,0,0))))<0: idx=idx[::-1]; N=list(N)[::-1]; U=list(U)[::-1]; R=R[::-1] if isinstance(R,(list,tuple)) else R; s.flips=getattr(s,'flips',0)+1
        if mat not in s.mats: s.mats.append(mat)
        s.F.append(idx); s.N.append([(r@V(n)).normalized() for n in N]); s.U.append([tuple(u) for u in U]); s.M.append(s.mats.index(mat)); s.K.append(s.keep); s.D.append(s.dens); s.L.append(s.cur)
        s.C.append([(x,1.,s.tone,s.pal) for x in (R if isinstance(R,(list,tuple)) else [R]*len(idx))])
    # ---- primitives
    def chart(s,on=True):
        """the faces that follow are one unrolled strip in the baked light (their uv is already in metres)"""
        if on: s.nch+=1
        s.cur=s.nch if on else -1
    @staticmethod
    def buv(p,n): a=max(range(3),key=lambda i:abs(n[i])); return (p[1],p[2]) if a==0 else (p[0],p[2]) if a==1 else (p[0],p[1])
    def quad(s,a,b,c,d,mat,uv=None,R=0.):
        n=(V(b)-V(a)).cross(V(d)-V(a)).normalized(); s.part(); s.poly((a,b,c,d),[n]*4,uv or [s.buv(p,n) for p in (a,b,c,d)],mat,R)
    def box(s,x0,x1,y0,y1,z0,z1,mat,b=.004,skip='',tone=None):
        """chamfered box. skip: faces that nobody can see, for example '-z+y'"""
        s.part(tone); lo=(min(x0,x1),min(y0,y1),min(z0,z1)); hi=(max(x0,x1),max(y0,y1),max(z0,z1)); b=min(b,.32*min(hi[i]-lo[i] for i in range(3)))
        if s.lod: b=0.
        def co(sx,sy,sz,ax):   # corner of the face on axis ax
            g=[]
            for i,q in enumerate((sx,sy,sz)): g.append((hi[i] if q>0 else lo[i]) if i==ax else ((hi[i]-b) if q>0 else (lo[i]+b)))
            return tuple(g)
        E=[V((1,0,0)),V((0,1,0)),V((0,0,1))]
        for ax in range(3):
            u,w=(ax+1)%3,(ax+2)%3
            for sg in (-1,1):
                if ('-+'[sg>0]+'xyz'[ax]) in skip: continue
                P=[]
                for a,c in ((-1,-1),(1,-1),(1,1),(-1,1)): q=[0,0,0]; q[ax]=sg; q[u]=a; q[w]=c; P.append(co(*q,ax))
                if sg<0: P.reverse()
                n=E[ax]*sg; s.poly(P,[n]*4,[s.buv(p,n) for p in P],mat)
        if b<=0: return
        for ax in range(3):   # edges run along ax
            u,w=(ax+1)%3,(ax+2)%3
            for a in (-1,1):
                for c in (-1,1):
                    if ('-+'[a>0]+'xyz'[u]) in skip or ('-+'[c>0]+'xyz'[w]) in skip: continue
                    def q(e,f): t=[0,0,0]; t[ax]=e; t[u]=a; t[w]=c; return co(*t,f)
                    P=[q(-1,u),q(1,u),q(1,w),q(-1,w)]; N=[E[u]*a,E[u]*a,E[w]*c,E[w]*c]
                    if (V(P[1])-V(P[0])).cross(V(P[2])-V(P[1])).dot(E[u]*a+E[w]*c)<0: P.reverse(); N.reverse()
                    s.poly(P,N,[s.buv(p,E[u]*a) for p in P],mat,1.)
        for a in (-1,1):
            for c in (-1,1):
                for d in (-1,1):
                    if any(('-+'[t>0]+'xyz'[i]) in skip for i,t in enumerate((a,c,d))): continue
                    P=[co(a,c,d,0),co(a,c,d,1),co(a,c,d,2)]; N=[E[0]*a,E[1]*c,E[2]*d]
                    if (V(P[1])-V(P[0])).cross(V(P[2])-V(P[0])).dot(V((a,c,d)))<0: P.reverse(); N.reverse()
                    s.poly(P,N,[s.buv(p,E[0]*a) for p in P],mat,1.)
    def lathe(s,prof,p,axis,mat,seg=24,flat=False,tone=None,arc=None):
        """prof: [(radius, height)] outwards along `axis` from p. Short slanted steps count as worn edges."""
        s.part(tone); d=unit(axis); u=d.orthogonal().normalized(); w=d.cross(u); p=V(p); seg=max(6,seg//2) if s.lod and seg>8 else seg
        nr=[]
        for (r0,h0),(r1,h1) in zip(prof,prof[1:]): q=Vector((h1-h0,-(r1-r0))); nr.append(q.normalized() if q.length>1e-9 else Vector((1,0)))
        L=[0.]; 
        for (r0,h0),(r1,h1) in zip(prof,prof[1:]): L.append(L[-1]+math.hypot(r1-r0,h1-h0))
        for k,((r0,h0),(r1,h1)) in enumerate(zip(prof,prof[1:])):
            n0=n1=nr[k]; ln=L[k+1]-L[k]
            if k and nr[k-1].dot(nr[k])>.6: n0=(nr[k-1]+nr[k]).normalized()
            if k+1<len(nr) and nr[k+1].dot(nr[k])>.6: n1=(nr[k+1]+nr[k]).normalized()
            e=1. if ln<.012 and abs(nr[k].x*nr[k].y)>.1 else 0.; s.chart(ln>.25 and abs(nr[k].x)>.9 and min(r0,r1)>.012)
            for i in range(seg):
                a,b=2*math.pi*i/seg,2*math.pi*(i+1)/seg; A,B=u*math.cos(a)+w*math.sin(a),u*math.cos(b)+w*math.sin(b); m=(A+B).normalized()
                P=[p+A*r0+d*h0,p+B*r0+d*h0,p+B*r1+d*h1,p+A*r1+d*h1]; X=[m,m,m,m] if flat else [A,B,B,A]; N=[(x*q.x+d*q.y) for x,q in zip(X,(n0,n0,n1,n1))]; rr=max(r0,r1)
                U=[(L[k],a*rr),(L[k],b*rr),(L[k+1],b*rr),(L[k+1],a*rr)] if abs(nr[k].x)>.3 else [((q-p).dot(u),(q-p).dot(w)) for q in P]; s.poly(P,N,U,mat,e)
        s.chart(False)
    def cyl(s,p0,p1,r,mat,seg=20,b=.002,caps=(1,1),tone=None):
        p0,p1=V(p0),V(p1); L=(p1-p0).length; b=0 if s.lod else min(b,r*.4,L*.3); pr=[]
        if caps[0]: pr+=[(0,0),(r-b,0)] if b else [(0,0)]
        pr+=[(r,b if caps[0] else 0),(r,L-b if caps[1] else L)]
        if caps[1]: pr+=[(r-b,L),(0,L)] if b else [(0,L)]
        s.lathe(pr,p0,p1-p0,mat,seg,tone=tone)
    def tube(s,path,r,mat,seg=8,caps=False,tone=None,u0=0.):
        s.part(tone); P=[V(p) for p in path]; T=[(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized() for i in range(len(P))]; n=T[0].orthogonal().normalized(); seg=max(4,seg//2) if s.lod else seg
        if abs(T[0].z)<.9: n=(V((0,0,1))-T[0]*T[0].z).normalized()
        R=[]
        for i,t in enumerate(T): n=(n-t*n.dot(t)).normalized(); b=t.cross(n); R.append([(n*math.cos(2*math.pi*k/seg)+b*math.sin(2*math.pi*k/seg)) for k in range(seg)])
        l=u0; s.chart(r>=.012 and sum((b-a).length for a,b in zip(P,P[1:]))>.3)
        for i in range(len(P)-1):
            d=(P[i+1]-P[i]).length
            for k in range(seg):
                j=(k+1)%seg; a,b=2*math.pi*k/seg*r,2*math.pi*(k+1)/seg*r; s.poly((P[i]+R[i][k]*r,P[i]+R[i][j]*r,P[i+1]+R[i+1][j]*r,P[i+1]+R[i+1][k]*r),(R[i][k],R[i][j],R[i+1][j],R[i+1][k]),((l,a),(l,b),(l+d,b),(l+d,a)),mat)
            l+=d
        s.chart(False)
        if caps:
            for i,sg in ((0,-1),(-1,1)): q=[P[i]+x*r for x in R[i]]; q=q[::-1] if sg<0 else q; s.poly(q,[T[i]*sg]*seg,[(a.x,a.z) for a in q],mat)
    def extr(s,prof,p0,p1,up,mat,caps=(1,1),tone=None,edge=.012):
        """closed profile [(side, up)] counter-clockwise seen from p1 looking back to p0, swept from p0 to p1"""
        s.part(tone); p0,p1=V(p0),V(p1); d=(p1-p0).normalized(); up=unit(up); side=up.cross(d) ; L=(p1-p0).length; l=0.; n=len(prof); c=lambda q:side*q[0]+up*q[1]; b0=p0.dot(d)
        area=sum(prof[i][0]*prof[(i+1)%n][1]-prof[(i+1)%n][0]*prof[i][1] for i in range(n)); prof=prof if area>0 else prof[::-1]
        for i in range(n):
            a,b=prof[i],prof[(i+1)%n]; w=math.hypot(b[0]-a[0],b[1]-a[1]); m=side*(b[1]-a[1])-up*(b[0]-a[0]); m.normalize()
            P=(p0+c(a),p0+c(b),p1+c(b),p1+c(a)); 
            if (P[1]-P[0]).cross(P[2]-P[1]).dot(m)<0: P=P[::-1]; U=((b0+L,l),(b0+L,l+w),(b0,l+w),(b0,l))
            else: U=((b0,l),(b0,l+w),(b0+L,l+w),(b0+L,l))
            s.poly(P,[m]*4,U,mat,1. if w<edge and abs((b[0]-a[0])*(b[1]-a[1]))>1e-9 else 0.); l+=w
        for q,sg,on in ((p0,-1,caps[0]),(p1,1,caps[1])):
            if on: P=[q+c(a) for a in prof]; k=sum((P[i].cross(P[(i+1)%n]) for i in range(n)),V()); P=P if k.dot(d)*sg>0 else P[::-1]; s.poly(P,[d*sg]*n,[s.buv(a,d) for a in P],mat)
    def clip(s,x):
        """cuts everything beyond this x away: for pieces that end inside a wall"""
        F,N,U,C,M,K,D,L=s.F,s.N,s.U,s.C,s.M,s.K,s.D,s.L; s.F,s.N,s.U,s.C,s.M,s.K,s.D,s.L=[],[],[],[],[],[],[],[]
        for f,n,u,c,*rest in zip(F,N,U,C,M,K,D,L):
            o=[]
            for i in range(len(f)):
                j=(i+1)%len(f); p,q=s.V[f[i]],s.V[f[j]]
                if p.x<=x: o.append((f[i],n[i],u[i],c[i]))
                if (p.x<=x)!=(q.x<=x):
                    t=(x-p.x)/(q.x-p.x); s.V.append(p.lerp(q,t)); mix=lambda a,b:tuple(v+(w-v)*t for v,w in zip(a,b)); o.append((len(s.V)-1,n[i].lerp(n[j],t).normalized(),mix(u[i],u[j]),mix(c[i],c[j])))
            if len(o)>2:
                for l,v in zip((s.F,s.N,s.U,s.C),zip(*o)): l.append(list(v))
                for l,v in zip((s.M,s.K,s.D,s.L),rest): l.append(v)
        return s
    # ---- hardware
    def bolt(s,p,n,r=.012,h=.009,mat='steel',washer=True):
        if s.lod: return
        n=unit(n); p=V(p)
        if washer: s.lathe([(r*1.55,0),(r*1.55,.0022),(r*.9,.0022)],p,n,mat,12)
        s.lathe([(r,.002),(r,h),(r*.82,h+.0018),(0,h+.0018)],p,n,mat,6,True)
    def rod(s,p0,p1,r=.005,mat='steel'): s.pal=r/.05; s.cyl(p0,p1,r,mat,8,0,(0,0)); s.pal=0.      # the shader keeps rods at least a pixel wide
    def sheet(s,a,b,c,d,cell,mat='sheet'):
        """a picture from the lettering sheet: a lower left, b lower right, c upper right, d upper left. cell in pixels: x, y, w, h"""
        x,y,w,h=cell; e=1.5; u0,u1,v0,v1=(x+e)/2048,(x+w-e)/2048,1-(y+h-e)/2048,1-(y+e)/2048; s.quad(a,b,c,d,mat,((u0,v0),(u1,v0),(u1,v1),(u0,v1)))
    # ---- to Blender
    def build(s,ao=True,rays=20,reach=.25,only=None,strips=True):
        me=bpy.data.meshes.new(s.name); I=[i for i in range(len(s.F)) if only is None or s.K[i]==only] if only is not None else range(len(s.F)); F=[s.F[i] for i in I]; used=sorted({v for f in F for v in f}); mp={v:i for i,v in enumerate(used)}
        me.from_pydata([s.V[v] for v in used],[],[[mp[v] for v in f] for f in F]); uv=me.uv_layers.new(name='m'); col=me.color_attributes.new('Col','FLOAT_COLOR','CORNER')
        U=[u for i in I for u in s.U[i]]; uv.data.foreach_set('uv',np.array(U,np.float32).ravel()); C=np.array([c for i in I for c in s.C[i]],np.float32)
        N=[n for i in I for n in s.N[i]]; me.polygons.foreach_set('material_index',[s.M[i] for i in I]); me.polygons.foreach_set('use_smooth',[True]*len(F))
        if ao:
            t=BVHTree.FromPolygons([s.V[v] for v in used],[[mp[v] for v in f] for f in F]); rng=random.Random(5); D=[]
            for k in range(rays): z=(k+.5)/rays; a=k*2.399963; q=math.sqrt(1-z*z); D.append(V((q*math.cos(a),q*math.sin(a),z**.5+.05)).normalized())
            j=0; memo={}
            for i in I:
                f=s.F[i]; P=[s.V[v] for v in f]; big=max((P[a]-P[a-1]).length for a in range(len(P)))
                for p,n in zip(P,s.N[i]):
                    if big<.3 and (strips or s.L[i]<0):      # strips with baked light need no occlusion of their own
                        k=(round(p.x,4),round(p.y,4),round(p.z,4),round(n.x,1),round(n.y,1),round(n.z,1))
                        if k not in memo:
                            m=n.to_track_quat('Z','Y').to_matrix(); o=p+n*.0012; h=0.
                            for d in D:
                                r=t.ray_cast(o,m@d,reach)
                                if r[0] is not None: h+=1-r[3]/reach
                            memo[k]=1-.85*min(1,h/rays*1.25)
                        C[j,1]=memo[k]
                    j+=1
        me.attributes.new('chart','INT','FACE').data.foreach_set('value',[s.L[i] for i in I]); col.data.foreach_set('color',C.ravel()); me.validate(clean_customdata=False); me.normals_split_custom_set([tuple(n) for n in N]); 
        for m in s.mats: me.materials.append(bpy.data.materials.get('Sta_'+m) or bpy.data.materials.new('Sta_'+m))
        o=bpy.data.objects.new(s.name,me); bpy.context.scene.collection.objects.link(o); return o
def arc(pts,f,n=6):
    """rounded corners along a path"""
    P=[V(p) for p in pts]; out=[P[0]]
    for a,b,c in zip(P,P[1:],P[2:]):
        u,w=(a-b).normalized(),(c-b).normalized(); k=min(f,(a-b).length*.49,(c-b).length*.49)
        if abs(u.dot(w))>.999: out.append(b); continue
        for i in range(n+1): t=i/n; out.append((1-t)**2*(b+u*k)+2*t*(1-t)*b+t*t*(b+w*k))
    return out+[P[-1]]
def smooth(pts,n=6):
    """Catmull-Rom through the points"""
    P=[V(p) for p in pts]; P=[P[0]*2-P[1]]+P+[P[-1]*2-P[-2]]; o=[]
    for a,b,c,d in zip(P,P[1:],P[2:],P[3:]):
        for i in range(n): t=i/n; o.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return o+[P[-2]]
# ---- room shells: flat faces cut into tiles so that neighbours always share their corners
def cuts(a,b,step,ex=()):
    k=sorted({round(v,4) for v in [a,b,*ex] if a-1e-4<=v<=b+1e-4}); o=[k[0]]
    for p,q in zip(k,k[1:]): n=max(1,math.ceil((q-p)/step-.2)); o+=[p+(q-p)*i/n for i in range(1,n+1)]
    return o
def facing(m,p,n,mat): a=(V(p[1])-V(p[0])).cross(V(p[3])-V(p[0])); m.quad(*(p if a.dot(V(n))>0 else p[::-1]),mat)
def face(m,ax,at,s,a0,a1,b0,b1,mat,holes=(),step=3.3):
    """flat face across axis ax at `at`, looking towards s; a and b are the two other axes in xyz order. holes (a0,a1,b0,b1) stay open"""
    A,B=cuts(a0,a1,step,[v for h in holes for v in h[:2]]),cuts(b0,b1,step,[v for h in holes for v in h[2:]]); k='xyz'.index(ax); n=[0,0,0]; n[k]=s
    P=(lambda a,b:(at,a,b)) if k==0 else (lambda a,b:(a,at,b)) if k==1 else (lambda a,b:(a,b,at))
    for p,q in zip(A,A[1:]):
        for r,t in zip(B,B[1:]):
            if any(h[0]<(p+q)/2<h[1] and h[2]<(r+t)/2<h[3] for h in holes): continue
            facing(m,(P(p,r),P(q,r),P(q,t),P(p,t)),n,mat)
def reveal(m,ax,u0,u1,h,mat):
    """the inside of an opening h=(a0,a1,b0,b1) through a wall that lies from u0 to u1 along ax (no floor)"""
    a0,a1,b0,b1=h; o='y' if ax=='x' else 'x'
    for at,s in ((a0,1),(a1,-1)): face(m,o,at,s,u0,u1,b0,b1,mat)
    face(m,'z',b1,-1,*((u0,u1,a0,a1) if ax=='x' else (a0,a1,u0,u1)),mat)
def plan(m,z,s,rects,mat,holes=(),step=2.6):
    """floor or ceiling out of rectangles (x0,x1,y0,y1), one common grid"""
    R=list(rects)+list(holes); X=cuts(min(r[0] for r in rects),max(r[1] for r in rects),step,[v for r in R for v in r[:2]]); Y=cuts(min(r[2] for r in rects),max(r[3] for r in rects),step,[v for r in R for v in r[2:]])
    inside=lambda q,x,y:q[0]<x<q[1] and q[2]<y<q[3]
    for p,q in zip(X,X[1:]):
        for r,t in zip(Y,Y[1:]):
            x,y=(p+q)/2,(r+t)/2
            if any(inside(h,x,y) for h in rects) and not any(inside(h,x,y) for h in holes): facing(m,((p,r,z),(q,r,z),(q,t,z),(p,t,z)),(0,0,s),mat)
def save(objs,path):
    """one FBX. Turned half a turn first, because Unity's import turns it back: x stays x, y becomes z."""
    bpy.ops.object.select_all(action='DESELECT'); R=Matrix.Rotation(math.pi,4,'Z')
    for o in objs:
        N=[(-c.vector.x,-c.vector.y,c.vector.z) for c in o.data.corner_normals]; l=o.location.copy(); o.data.transform(R); o.data.normals_split_custom_set(N); o.location=R@l; o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'MESH','EMPTY'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='OFF',use_mesh_modifiers=False,use_tspace=False,colors_type='LINEAR',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
def fresh(): bpy.ops.wm.read_factory_settings(use_empty=True)
def tris(o): return sum(len(p.vertices)-2 for p in o.data.polygons)
# lettering sheet cells (station_labels.html)
SHEET={'dialA':(1208,0,296,296),'dialV':(1512,0,296,296),'dialA0':(1208,304,296,296),'dialV0':(1512,304,296,296),'iso':(1816,0,224,224),'volt':(0,680,300,270),'danger':(308,680,520,270),'auth':(836,680,360,270),'powder':(0,1160,420,300),'fire':(428,1160,300,300),'B2':(736,1160,460,300),'clear':(1204,1160,400,300),'tag':(1612,1160,420,300)}
for i in range(24): SHEET[f'c{i+1}']=((i%4)*300,(i//4)*110,292,102)
for i,n in enumerate((378,379,380,381,382)): SHEET[str(n)]=(i*408,960,400,190)
for i,n in enumerate(('db1','db2','jb14','jb15','mcc1','mcc2')): SHEET[n]=((i%3)*400,1670+(i//3)*130,392,122)
def lmuv(o,margin=.075,big=.010,flat_y=None):
    """second uv set for baked light. Every larger flat face gets its own place, in true scale. Small details do not: they are squeezed
    to a point or a line on the face behind them, so they take that face's light and no two faces ever share a lightmap pixel."""
    me=o.data; Pp=me.polygons; co=[v.co.copy() for v in me.vertices]; key=lambda v:(round(v.x,4),round(v.y,4),round(v.z,4)); B=[]; vis=BVHTree.FromPolygons(co,[tuple(p.vertices) for p in Pp])
    for p in Pp:
        e=max((co[a]-co[b]).length for a,b in zip(p.vertices,list(p.vertices)[1:]+[p.vertices[0]]))
        if p.area<big or p.area/e<.030: continue
        h=vis.ray_cast(p.center+p.normal*.0008,p.normal,.045)
        if h[0] is None: B.append(p.index)
    if not B: B=[max(Pp,key=lambda p:p.area).index]
    par={i:i for i in B}
    def f(i):
        while par[i]!=i: par[i]=par[par[i]]; i=par[i]
        return i
    seen={}
    for i in B:
        n=Pp[i].normal; pl=(round(n.x,2)+0.,round(n.y,2)+0.,round(n.z,2)+0.,round(n.dot(Pp[i].center),3)+0.)
        for v in Pp[i].vertices:
            k=(pl,key(co[v]))
            if k in seen: par[f(i)]=f(seen[k])
            else: seen[k]=i
    G={}
    for i in B: G.setdefault(f(i),[]).append(i)
    ch=[]
    for g in G.values():
        n=Pp[g[0]].normal; z=V((0,0,1)) if abs(n.z)<.7 else V((0,1,0)); u=z.cross(n).normalized(); w=n.cross(u); Q=[(co[v].dot(u),co[v].dot(w)) for i in g for v in Pp[i].vertices]
        x0,y0=min(q[0] for q in Q),min(q[1] for q in Q); W,H=max(q[0] for q in Q)-x0,max(q[1] for q in Q)-y0; ch.append(dict(g=g,u=u,w=w,x0=x0,y0=y0,W=W,H=H))
    ch.sort(key=lambda c:-c['H']); tot=sum((c['W']+margin)*(c['H']+margin) for c in ch); RW=max(math.sqrt(tot*1.15),max(c['W'] for c in ch)+margin); x=y=row=0.
    for c in ch:
        if x+c['W']+margin>RW+1e-6: x=0.; y+=row; row=0.
        c['ox'],c['oy']=x+margin/2,y+margin/2; x+=c['W']+margin; row=max(row,c['H']+margin)
    S=max(RW,y+row); own={i:c for c in ch for i in c['g']}; near=BVHTree.FromPolygons(co,[tuple(Pp[i].vertices) for i in B]); lay=me.uv_layers.new(name='lm'); D=lay.data
    def at(c,p,clamp): a,b=p.dot(c['u'])-c['x0'],p.dot(c['w'])-c['y0']; a,b=(min(max(a,.004),c['W']-.004),min(max(b,.004),c['H']-.004)) if clamp else (a,b); return ((a+c['ox'])/S,(b+c['oy'])/S)
    for p in Pp:
        c=own.get(p.index)
        if c:
            for l,v in zip(p.loop_indices,p.vertices): D[l].uv=at(c,co[v],False)
            continue
        m=p.center; hit=[(h[3]+.06*(1-Pp[B[h[2]]].normal.dot(p.normal)),h[2]) for h in near.find_nearest_range(m,.12)] or [(0,near.find_nearest(m)[2])]; c=own[B[min(hit)[1]]]; E=[co[a]-co[b] for a,b in zip(p.vertices,list(p.vertices)[1:]+[p.vertices[0]])]; e=max(E,key=lambda q:q.length); lg=e.length>.25; e=e.normalized()
        for l,v in zip(p.loop_indices,p.vertices): D[l].uv=at(c,m+e*(co[v]-m).dot(e) if lg else m,True)
    return len(ch),round(S,2)

def lmrun(o,margin=.075,flat=.02):
    """second uv set for baked light on pipes, ducts and conduits: every unrolled strip and every larger flat face gets its own place, in true
    scale. Flanges, bolts and clamps are squeezed to a point on the nearest strip, on the side they look to, and take its light."""
    me=o.data; Pp=me.polygons; co=[v.co.copy() for v in me.vertices]; ch=[a.value for a in me.attributes['chart'].data]; uv=me.uv_layers['m'].data; G={}; own={}
    for p in Pp:
        if ch[p.index]>=0: G.setdefault(('t',ch[p.index]),[]).append(p.index); continue
        e=max((co[a]-co[b]).length for a,b in zip(p.vertices,list(p.vertices)[1:]+[p.vertices[0]]))
        if p.area>flat and p.area/e>.05: G[('f',p.index)]=[p.index]
    if not G: return lmuv(o)
    C=[]
    for k,g in G.items():
        Q={}
        if k[0]=='t':
            for i in g:
                for l in Pp[i].loop_indices: Q[l]=(uv[l].uv[0],uv[l].uv[1])
        else:
            p=Pp[g[0]]; n=p.normal; z=V((0,0,1)) if abs(n.z)<.7 else V((0,1,0)); u=z.cross(n).normalized(); w=n.cross(u)
            for l,v in zip(p.loop_indices,p.vertices): Q[l]=(co[v].dot(u),co[v].dot(w))
        x0,y0=min(q[0] for q in Q.values()),min(q[1] for q in Q.values()); Q={l:(a-x0,b-y0) for l,(a,b) in Q.items()}; W,H=max(q[0] for q in Q.values()),max(q[1] for q in Q.values())
        if H>W: Q={l:(b,a) for l,(a,b) in Q.items()}; W,H=H,W
        c=dict(g=g,Q=Q,W=W,H=H); C.append(c)
        for i in g: own[i]=c
    C.sort(key=lambda c:-c['H']); tot=sum((c['W']+margin)*(c['H']+margin) for c in C); RW=max(math.sqrt(tot*1.15),max(c['W'] for c in C)+margin); x=y=row=0.
    for c in C:
        if x+c['W']+margin>RW+1e-6: x=0.; y+=row; row=0.
        c['ox'],c['oy']=x+margin/2,y+margin/2; x+=c['W']+margin; row=max(row,c['H']+margin)
    S=max(RW,y+row); D=me.uv_layers.new(name='lm').data; ids=list(own); near=BVHTree.FromPolygons(co,[tuple(Pp[i].vertices) for i in ids])
    for c in C:
        for l,(a,b) in c['Q'].items(): D[l].uv=((a+c['ox'])/S,(b+c['oy'])/S)
    for p in Pp:
        if p.index in own: continue
        m=p.center; hit=[(h[3]+.10*(1-Pp[ids[h[2]]].normal.dot(p.normal)),h[2]) for h in near.find_nearest_range(m,.10)] or [(0,near.find_nearest(m)[2])]; i=ids[min(hit)[1]]; L=list(Pp[i].loop_indices); q=V((0,0))
        # on a long face: the point next to the detail, not the middle of the face
        P=[co[v] for v in Pp[i].vertices]; w=[1/max((m-a).length,.02)**2 for a in P]; t=sum(w); u=sum(D[l].uv[0]*k for l,k in zip(L,w))/t; v=sum(D[l].uv[1]*k for l,k in zip(L,w))/t
        for l in p.loop_indices: D[l].uv=(u,v)
    return len(C),round(S,2)
