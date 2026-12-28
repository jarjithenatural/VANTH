"""Things made for the district: cars, a city bus, bus shelter, market stalls, playground, street furniture. Metres, standing on z 0, front = +x.
blender -b --factory-startup --python district_models.py -- <pieces dir> [only,names]    writes one .npz per piece (corners, faces, uv in metres, normals, materials)"""
import bpy,bmesh,sys,os,math,random,numpy as np
from mathutils import Vector as V3,Matrix,Euler,noise
ARG=sys.argv[sys.argv.index('--')+1:]; OUT=ARG[0]; ONLY=ARG[1].split(',') if len(ARG)>1 else None; R=random.Random(11)
import json; UVS={k:v['uv'] for k,v in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_posters.json'))).items()}      # places on the poster sheet
class Piece:
    def __init__(s,name): s.name=name; s.P=[]; s.raw=[]; bpy.ops.wm.read_factory_settings(use_empty=True)
    def mesh(s,mat,V,F,bev=0.,seg=2,sub=0,ang=35,uv=None,solid=0.,mod=None):
        me=bpy.data.meshes.new('m'); me.from_pydata([tuple(v) for v in V],[],F); o=bpy.data.objects.new('o',me); bpy.context.scene.collection.objects.link(o)
        bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.recalc_face_normals(bm,faces=bm.faces) if uv is None and not solid else None; bm.to_mesh(me); bm.free()
        if solid: m=o.modifiers.new('s','SOLIDIFY'); m.thickness=solid; m.offset=0
        if sub: m=o.modifiers.new('u','SUBSURF'); m.levels=sub; m.render_levels=sub
        if bev: m=o.modifiers.new('b','BEVEL'); m.width=bev; m.segments=seg; m.limit_method='ANGLE'; m.angle_limit=math.radians(30)
        for k in mod or (): k(o)
        s.P.append((o,mat,ang,uv)); return o
    def box(s,mat,c,d,bev=.01,rot=(0,0,0),seg=2):
        M=Matrix.Translation(c)@Euler(rot).to_matrix().to_4x4(); h=V3(d)/2; return s.mesh(mat,[M@V3((a*h.x,b*h.y,e*h.z)) for a,b,e in((-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1))],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],min(bev,min(d)*.45),seg)
    def hexa(s,mat,P,bev=.008,seg=2): return s.mesh(mat,P,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],bev,seg)
    def tube(s,mat,path,r,n=8,cap=True):
        path=[V3(p) for p in path]; V=[]; u=None
        for i,p in enumerate(path):
            d=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized(); u=(u-d*u.dot(d)).normalized() if u is not None and (u-d*u.dot(d)).length>1e-4 else d.orthogonal().normalized(); w=d.cross(u); rr=r[i] if isinstance(r,(list,tuple)) else r; V+=[p+(u*math.cos(k*6.28318/n)+w*math.sin(k*6.28318/n))*rr for k in range(n)]
        F=[(i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k) for i in range(len(path)-1) for k in range(n)]
        if cap: F+=[tuple(range(n))[::-1],tuple(range((len(path)-1)*n,len(path)*n))]
        return s.mesh(mat,V,F,ang=50)
    def arc(s,mat,c,r,a0,a1,axis,rad,n=16,seg=8):
        c=V3(c); A,B={'x':((0,1,0),(0,0,1)),'y':((1,0,0),(0,0,1)),'z':((1,0,0),(0,1,0))}[axis]; A,B=V3(A),V3(B); return s.tube(mat,[c+(A*math.cos(a0+(a1-a0)*i/n)+B*math.sin(a0+(a1-a0)*i/n))*r for i in range(n+1)],rad,seg)
    def lathe(s,mat,prof,c=(0,0,0),n=20,axis='z',ang=40):
        V=[]; 
        for r,z in prof:
            for k in range(n): a=k*6.28318/n; p=(r*math.cos(a),r*math.sin(a),z); p=p if axis=='z' else (p[0],p[2],p[1]); V.append((p[0]+c[0],p[1]+c[1],p[2]+c[2]))
        return s.mesh(mat,V,[(i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k) for i in range(len(prof)-1) for k in range(n)],ang=ang)
    def quad(s,mat,P,uv): return s.mesh(mat,P,[(0,1,2,3)],uv=uv)
    def add(s,name,M,swap=None): s.raw.append((name,M,swap or {}))
    def save(s,warp=None):
        V=[];F=[];U=[];N=[];M=[];mats=[]; k=0; dg=bpy.context.evaluated_depsgraph_get()
        for o,mat,ang,uv in s.P:
            e=o.evaluated_get(dg); q=bpy.data.meshes.new_from_object(e); q.set_sharp_from_angle(angle=math.radians(ang)); q.calc_loop_triangles()
            if not len(q.loop_triangles): continue
            v=np.array([w.co[:] for w in q.vertices]); cn=np.array([c.vector[:] for c in q.corner_normals]); t=np.array([a.vertices[:] for a in q.loop_triangles]); l=np.array([a.loops[:] for a in q.loop_triangles]); fn=np.array([a.normal[:] for a in q.loop_triangles])
            if uv is None:
                p=v[t]; ax=np.abs(fn).argmax(1); u=np.where((ax==0)[:,None,None],p[:,:,[1,2]],np.where((ax==1)[:,None,None],p[:,:,[0,2]],p[:,:,[0,1]]))
            else: u=np.array(uv)[t]
            V.append(v); F.append(t+k); U.append(u); N.append(cn[l]); k+=len(v)
            if mat not in mats: mats.append(mat)
            M.append(np.full(len(t),mats.index(mat)))
        for name,Mx,swap in s.raw:
            z=np.load(os.path.join(OUT,name+'.npz')); A=np.array(Mx.to_3x3()); B=np.array(Mx.to_3x3().inverted().transposed()); v=z['V']@A.T+np.array(Mx.translation); n=z['N']@B.T; n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-6); f=z['F'].copy(); u=z['U'].copy()
            if Mx.to_3x3().determinant()<0: f=f[:,::-1]; u=u[:,::-1]; n=n[:,::-1]
            ix=[]
            for m in z['mats']:
                m=swap.get(str(m),str(m)); mats.append(m) if m not in mats else None; ix.append(mats.index(m))
            V.append(v); F.append(f+k); U.append(u); N.append(n); M.append(np.array(ix)[z['M']]); k+=len(v)
        V=np.concatenate(V); F=np.concatenate(F)
        if warp is not None: V=warp(V)
        np.savez(os.path.join(OUT,s.name+'.npz'),V=V.astype(np.float32),F=F.astype(np.int32),U=np.concatenate(U).astype(np.float32),N=np.concatenate(N).astype(np.float32),M=np.concatenate(M).astype(np.int32),mats=np.array(mats)); print('##',s.name,len(F),np.round(V.max(0)-V.min(0),2),mats,flush=True)
WANT=lambda n:ONLY is None or any(n.startswith(o) for o in ONLY)
def dents(seed,n,depth,box=((-2.1,2.1),(-.85,.85),(.35,1.35))):
    q=random.Random(seed); D=[(V3((q.uniform(*box[0]),q.choice((box[1][0],box[1][1])) if q.random()<.6 else q.uniform(*box[1]),q.uniform(*box[2]))),q.uniform(.25,.7),q.uniform(.4,1)*depth) for _ in range(n)]
    def f(V):
        W=V.copy()
        for c,r,d in D: k=np.clip(1-np.linalg.norm(V-np.array(c),axis=1)/r,0,1)**2; W[:,1]-=np.sign(c.y)*k*d; W[:,2]-=k*d*.6
        return W
    return f
# ------------------------------------------------------------------ cars
def car(name,kind='sedan',paint='car_a',burnt=False,windows='mmmm',flat=(0,0,0,0),hood=0.,door=0.,seed=1,dent=(3,.05)):
    """windows: front, back, left, right: g whole, m dirty and cracked, x gone"""
    if not WANT(name): return
    q=random.Random(seed); s=Piece(name); L0,L1=(-2.12,2.12) if kind=='sedan' else (-1.86,1.92) if kind=='hatch' else (-2.1,2.25); W=.82; ax=(-1.27,1.27) if kind!='hatch' else (-1.20,1.24); wr=.30
    # lower body: sections along the length, half of the width each, then rounded by subdivision
    X=[L0,L0+.05,L0+.30,-1.45,-.8,0,.62,.95,1.4,L1-.30,L1-.05,L1]; deck={'sedan':lambda x:.90 if x>.9 else .93 if x>-.9 else .935,'hatch':lambda x:.90 if x>.85 else .93,'van':lambda x:.95}[kind]
    prof=lambda x:(W-.10*max(0,(abs(x)-1.55)/.6)**2, deck(x)-.13*max(0,(x-1.0)/1.1)**2-(.03*max(0,(-x-1.5)/.6) if kind=='sedan' else 0))
    V=[]; n=8
    for i,x in enumerate(X):
        w,t=prof(x); e=.0 if 0<i<len(X)-1 else .05; b=.25+(.05 if abs(x)>1.8 else 0); H=[(0,t+.012),(w*.55,t+.008),(w*.90,t-.03),(w*.985,t-.10),(w,(t+b)*.52),(w*.97,b+.09),(w*.88,b),(0,b)]; V+=[(x,y*(1-e),z-(e*.5 if k<4 else -e if k>5 else 0)) for k,(y,z) in enumerate(H)]
    F=[(i*n+k,i*n+k+1,(i+1)*n+k+1,(i+1)*n+k) for i in range(len(X)-1) for k in range(n-1)]+[tuple(range(n))[::-1],tuple((len(X)-1)*n+k for k in range(n))]
    def mir(o): m=o.modifiers.new('m','MIRROR'); m.use_axis=(False,True,False); m.use_clip=True; m.merge_threshold=.001; u=o.modifiers.new('u','SUBSURF'); u.levels=2
    cut=[]
    for a in ax:
        c=bpy.data.meshes.new('c'); bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=28,radius1=wr+.055,radius2=wr+.055,depth=3,matrix=Matrix.Translation((a,0,wr+.01))@Matrix.Rotation(math.pi/2,4,'X')); bm.to_mesh(c); bm.free(); o=bpy.data.objects.new('cut',c); bpy.context.scene.collection.objects.link(o); cut.append(o)
    def arches(o):
        for c in cut: m=o.modifiers.new('x','BOOLEAN'); m.object=c; m.operation='DIFFERENCE'; m.solver='EXACT'
    P='car_burnt' if burnt else paint; T='car_burnt' if burnt else 'car_trim'; D='car_burnt' if burnt else 'chrome'; body=s.mesh(P,V,F,mod=(mir,arches),ang=42)
    s.box('dark',(0,0,.34),(L1-L0-.5,1.0,.2),.02); [s.box('dark',(a,0,.42),(.68,1.18,.44),.04) for a in ax]
    dg=bpy.context.evaluated_depsgraph_get(); be=body.evaluated_get(dg)
    def on(x,z,sd): h=be.ray_cast(V3((x,sd*2,z)),V3((0,-sd,0))); return h[1]+h[2]*.002 if h[0] else V3((x,sd*W,z))
    def seam(pts,sd,wd=.007,m='dark'):
        for a,b in zip(pts,pts[1:]):
            n_=max(1,int(math.dist(a,b)/.07)); Q=[(a[0]+(b[0]-a[0])*i/n_,a[1]+(b[1]-a[1])*i/n_) for i in range(n_+1)]; d=V3((b[0]-a[0],b[1]-a[1])).normalized(); o=(-d.y*wd/2,d.x*wd/2); s.mesh(m,[on(x+k*o[0],z+k*o[1],sd) for x,z in Q for k in(-1,1)],[(i*2,i*2+1,i*2+3,i*2+2) for i in range(n_)],solid=.002)
    # glass house: four corners below, four above, pillars between
    if kind=='sedan': b0,b1,t0,t1,h=-1.50,.98,-.98,.22,1.385
    elif kind=='hatch': b0,b1,t0,t1,h=-1.78,.92,-1.42,.18,1.40
    else: b0,b1,t0,t1,h=-2.02,1.35,-1.96,.70,1.92
    bw,tw=.745,.575 if kind!='van' else .70; zb=.915; B=lambda x,sd,t:V3((x[0]+(x[1]-x[0])*t,sd*(bw+(tw-bw)*t),zb+(h-zb)*t)); mid=(-.27,-.33) if kind=='sedan' else (-.42,-.46) if kind=='hatch' else (.30,.25); posts=[(b1,t1,.060),(mid[0],mid[1],.075),(b0,t0,.11 if kind=='sedan' else .09)]
    for sd in(-1,1):
        for (p,r,wd) in posts:
            lo,hi=V3((p,sd*bw,zb-.03)),V3((r,sd*tw,h-.02)); d=V3((wd/2,0,0)); i=V3((0,-sd*.05,0)); f=[lo-d,lo+d,lo+d+i,lo-d+i,hi-d,hi+d,hi+d+i,hi-d+i]; s.hexa(P,f,.010)
        s.hexa(P,[V3((b1+.03,sd*bw,zb-.04)),V3((b0-.03,sd*bw,zb-.04)),V3((b0-.03,sd*(bw-.05),zb-.04)),V3((b1+.03,sd*(bw-.05),zb-.04)),V3((b1+.02,sd*(bw-.005),zb+.02)),V3((b0-.02,sd*(bw-.005),zb+.02)),V3((b0-.02,sd*(bw-.05),zb+.02)),V3((b1+.02,sd*(bw-.05),zb+.02))],.006); s.box(D,(((b0+b1)/2),sd*(bw+.004),zb+.005),(b1-b0-.1,.008,.014),.003)
    s.mesh(P,[(x,y,z) for x,z0 in((t0-.06,h-.055),(t0+.10,h-.005),((t0+t1)/2,h+.028),(t1-.08,h+.005),(t1+.05,h-.045)) for y,z in((-tw-.012,z0-.035),(-tw*.72,z0+.012),(0,z0+.028),(tw*.72,z0+.012),(tw+.012,z0-.035))],[(i*5+k,i*5+k+1,i*5+k+6,i*5+k+5) for i in range(4) for k in range(4)],solid=.035,sub=2,ang=60)
    def pane(c,st):
        if burnt or st=='x': return
        m='glass_car' if st=='g' else 'glass_crack'; c=[V3(p) for p in c]; u=c[1]-c[0]; w=c[3]-c[0]; W_,H_=u.length,w.length; s.quad(m,c,[(0,0),(W_,0),(W_,H_),(0,H_)])
    i_=.012; fr=[(b1+.01,-bw+.03,zb),(b1+.01,bw-.03,zb),(t1+.01,tw-.03,h-.03),(t1+.01,-tw+.03,h-.03)]; bk=[(b0-.0,bw-.05,zb),(b0-.0,-bw+.05,zb),(t0-.0,-tw+.05,h-.03),(t0-.0,tw-.05,h-.03)]; pane(fr,windows[0]); 
    if kind!='van': pane(bk,windows[1])
    else: s.mesh(P,bk,[(0,1,2,3)],solid=.03)
    for sd,st in((1,windows[2]),(-1,windows[3])):
        for (p,r,_),(p2,r2,_) in zip(posts,posts[1:]):
            c=[(p2,sd*(bw-i_),zb),(p,sd*(bw-i_),zb),(r,sd*(tw-i_),h-.03),(r2,sd*(tw-i_),h-.03)]; c=c if sd<0 else [c[1],c[0],c[3],c[2]]
            if kind=='van' and p==mid[0]: s.mesh(P,c,[(0,1,2,3)],solid=.02)
            else: pane(c,st if q.random()<.7 else 'g' if st!='x' else 'm')
        dx=[(.80,.40),(.74,.86)]; k=mid[0]; seam([(.86,.36),(.80,.60),(.76,zb-.04)],sd); seam([(k,.31),(k,zb-.04)],sd); seam([(.86,.355),(k,.31)],sd)
        if kind=='sedan': seam([(k,.31),(-.86,.33),(-1.02,.55),(-1.10,zb-.05)],sd)
        [s.box(T,on(x_,.80,sd)+V3((0,sd*.012,0)),(.16,.022,.028),.008) for x_ in((k+.17,-.92) if kind=='sedan' else (k+.17,))]; s.box(T,(.84,sd*.86,.985),(.10,.16,.10),.03); s.box(T,(.86,sd*.79,.955),(.04,.08,.03),.01)
        seam([(-1.0 if kind!='hatch' else -.9,.565),(.95,.565)],sd,.028,T)
    # nose and tail
    fz=prof(L1-.02)[1]
    for e,z_ in((L1-.02,.44),(L0+.02,.44)): s.box(T,(e+(.05 if e>0 else -.05),0,z_),(.13,1.56,.13),.035,seg=3); [s.box(T,(e-(.20 if e>0 else -.20),sd*.775,z_),(.42,.06,.13),.025) for sd in(-1,1)]
    s.box('dark',(L1-.045,0,.66),(.06,.80,.13),.01); [s.box(D,(L1-.012,0,.61+.026*i),(.02,.78,.008),.002) for i in range(5)]
    for sd in(-1,1):
        s.box('dark' if burnt else 'lamp_glass',(L1-.045,sd*.555,.66),(.07,.24,.14),.018); s.box('dark' if burnt else 'lamp_amber',(L1-.075,sd*.725,.66),(.07,.075,.13),.015); s.box('dark' if burnt else 'lamp_red',(L0+.03,sd*.60,.70),(.06,.27,.15 if kind!='hatch' else .24),.015)
    s.box('car_trim',(L0-.0,0,.66),(.02,.50,.12),.004); s.box('plate',(L0-.012,0,.66),(.008,.46,.105),.002) if q.random()<.5 else None; s.box('plate',(L1+.115,0,.44),(.008,.46,.105),.002) if q.random()<.6 else None
    for a in(-.62,.62): seam([(0,0)],1) if False else None
    if kind=='sedan' or kind=='hatch':
        for sd in(-1,1): s.tube('dark',[(b1+.045,sd*.35+.1,zb+.018),(b1-.12,sd*.35-.22,zb+.105)],.007,5)
    # inside
    sm='car_burnt' if burnt else 'car_seat'
    for y in(-.36,.36): s.box(sm,(-.08,y,.50),(.50,.48,.16),.05); s.box(sm,(-.36,y,.80),(.13,.46,.56),.05,(0,-.22,0)); s.box(sm,(-.45,y,1.14),(.08,.25,.15),.03,(0,-.2,0))
    if kind!='van': s.box(sm,(-.92,0,.50),(.48,1.16,.16),.05); s.box(sm,(-1.18,0,.80),(.13,1.18,.52),.05,(0,-.28,0))
    s.box('dark' if burnt else 'car_dash',(.68,0,.80),(.34,1.32,.24),.05); s.arc('dark',(0,0,0),.18,0,6.2832,'x',.012,20,6); w_=s.P[-1][0]; w_.data.transform(Matrix.Translation((.36,.36,.88))@Matrix.Rotation(-.42,4,'Y')); s.box('dark',(0,0,.62),(2.9,1.40,.03),.0)
    if burnt: s.box('ash',(-.3,0,.65),(2.6,1.3,.04),.0); [s.tube('rust',[(-.36+q.uniform(-.1,.1),y+j*.09,.55),(-.42,y+j*.09,1.02)],.008,5) for y in(-.52,.2) for j in range(4)]
    for k,(a,sd) in enumerate((a,sd) for a in ax for sd in(-1,1)):
        fl=flat[k]; M=Matrix.Translation((a,sd*.70,wr-(.055 if fl else 0)-(.10 if burnt else 0)))@Matrix.Rotation(q.random()*6,4,'Y')@Matrix.Diagonal((1,sd,1,1)); s.add('Rim',M@Matrix.Translation((0,.0,-.195)),{'P_rusted_wheel_rim_01':'car_burnt'} if burnt else None)
        if not burnt: s.add('Tyre',Matrix.Translation((a,sd*.70,-.015 if not fl else -.045))@Matrix.Diagonal((1.03 if fl else 1,1.12 if fl else 1,.965 if fl else 1,1)))
    s.save(dents(seed,*dent) if dent[0] else None)
car('CarSedanA',paint='car_a',windows='mgmm',flat=(1,0,1,0),seed=2); car('CarSedanB',paint='car_b',windows='mxgm',flat=(1,1,1,1),seed=3,dent=(6,.09)); car('CarHatch','hatch','car_c','' and 0,'mmxg',(0,1,0,0),seed=4); car('CarVan','van','car_d',windows='mxmm',flat=(0,0,1,1),seed=5,dent=(4,.05)); car('CarBurntA','sedan',burnt=True,seed=6,dent=(12,.12)); car('CarBurntB','hatch',burnt=True,seed=7,dent=(12,.14))
# ------------------------------------------------------------------ city bus, burnt out
def bus():
    s=Piece('BusBurnt'); q=random.Random(9); B='car_burnt'; L=5.1; W=1.24; ax=(-2.9,3.0)
    prof=lambda k:[(-L,W-.12),(-L+.12,W),(L-.30,W),(L,W-.28)]
    # sides in panels between the wheels
    for sd in(-1,1):
        z0,z1=.42,1.22
        for a,b in((-L+.10,ax[0]-.56),(ax[0]+.56,ax[1]-.56),(ax[1]+.56,L-.14)): 
            n=max(1,round((b-a)/.95)); [s.box(B,(a+(b-a)*(i+.5)/n,sd*(W-.02+q.uniform(-.015,.015)),(z0+z1)/2),((b-a)/n-.006,.035,z1-z0),.006) for i in range(n)]
        for a in ax: s.arc(B,(a,sd*(W-.02),.50),.57,0,math.pi,'y',.022,14,6); s.box(B,(a,sd*(W-.02),1.15),(1.12,.035,.14),.006); [s.mesh(B,[(a+math.cos(t)*.56,sd*(W-.02),.5+math.sin(t)*.56),(a+math.cos(t2)*.56,sd*(W-.02),.5+math.sin(t2)*.56),(a+e*.56,sd*(W-.02),1.22)],[(0,1,2)],solid=.02) for e in(-1,1) for t,t2 in(((0,.8),(.8,1.57)) if e>0 else ((1.57,2.35),(2.35,3.14)))]
        for i in range(8): x=-L+.14+i*1.40; s.box(B,(min(x,L-.22),sd*(W-.05),1.78),(.09,.07,1.14),.012)
        s.box(B,(0,sd*(W-.035),1.25),(2*L-.24,.06,.07),.012); s.box(B,(0,sd*(W-.06),2.36),(2*L-.3,.07,.12),.012)
        for i in range(7):
            if q.random()<.35: x=-L+.14+i*1.40; s.box('glass_crack',(x+.7,sd*(W-.05),1.38),(1.28,.008,.18+q.random()*.2),0)
    # roof with round edges, sagging in the middle where it burnt hottest
    V=[]; Y=(-W+.02,-W+.10,-W+.34,0,W-.34,W-.10,W-.02); Z=(2.40,2.58,2.70,2.74,2.70,2.58,2.40); X=[-L+.06+i*(2*L-.12)/14 for i in range(15)]; sag=lambda x:.34*math.exp(-((x+1.2)/1.5)**2); V=[(x,y,z-sag(x)*(1-abs(y)/W*.8)) for x in X for y,z in zip(Y,Z)]; s.mesh(B,V,[(i*7+k,i*7+k+1,i*7+k+8,i*7+k+7) for i in range(14) for k in range(6)],solid=.03,ang=50)
    for x,zt in((L-.10,1.05),(-L+.08,1.25)): s.box(B,(x,0,(.42+zt)/2),(.05,2*W-.2,zt-.42),.02); s.box(B,(x,0,2.40),(.07,2*W-.22,.34),.02); [s.box(B,(x-.01,e*(W-.12),1.75),(.10,.10,1.2),.02) for e in(-1,1)]
    s.box(B,(L-.10,0,1.7),(.05,.06,1.3),.01); s.box(B,(L+.03,0,.45),(.12,2*W-.1,.24),.04); s.box(B,(-L-.02,0,.45),(.12,2*W-.1,.24),.04); [s.lathe('dark',[(.0,.0),(.11,.0),(.13,.03),(.13,.06)],(L-.05,e*.85,.80),14,'y') for e in(-1,1)]
    s.box('dark',(0,0,.62),(2*L-.3,2*W-.25,.10),.0); s.box('ash',(0,0,.70),(2*L-.4,2*W-.32,.05),.0)
    for i in range(9):
        for sd in(-1,1):
            x=-4.2+i*.92; 
            if abs(x-1.0)<.5 or q.random()<.12: continue
            y=sd*.72; t=q.uniform(-.12,.12); [s.tube('rust',[(x+t,y+e,.72),(x,y+e,1.12),(x-.05+t,y+e,1.14),(x-.38+t,y+e,1.13),(x-.46+t*1.6,y+e,1.72)],.014,6) for e in(-.36,.36)]; [s.tube('rust',[(x-.40+t-.06*j/3*.8,y-.36,1.2+j*.17),(x-.40+t-.06*j/3*.8,y+.36,1.2+j*.17)],.010,5) for j in range(4)]; [s.tube('rust',[(x-.05-j*.1+t,y-.36,1.13),(x-.05-j*.1+t,y+.36,1.13)],.008,5) for j in range(4)]
    for x in(-2.0,1.2,3.6): s.tube('rust',[(x,.32,.7),(x+q.uniform(-.1,.1),.32,2.3)],.018,6)
    for a in ax:
        for sd in(-1,1): M=Matrix.Translation((a,sd*1.02,.28))@Matrix.Diagonal((1.45,sd*1.6,1.45,1)); s.add('Rim',M@Matrix.Translation((0,0,-.195)),{'P_rusted_wheel_rim_01':'car_burnt'}); s.tube('rust',[(a-.38,sd*1.0,.02),(a+.1,sd*1.05,.03),(a+.42,sd*.9,.02)],.012,5)
    s.save(dents(5,9,.10,((-5,5),(-1.24,1.24),(.4,2.5))))
# ------------------------------------------------------------------ bus shelter: iron and glass, a bench, a frame for the poster, a post with the stop's sign
def busstop(name,wreck=False):
    s=Piece(name); q=random.Random(3 if wreck else 8); L,D,H=4.2,1.35,2.45; P='paint_grn'; lean=(lambda x,z:0) if not wreck else (lambda x,z:0)
    for x in(-L/2,-L/6,L/6,L/2): s.box(P,(x,.0,H/2),(.07,.07,H),.012); s.lathe(P,[(.09,0),(.09,.05),(.055,.09),(.05,.22),(.0,.22)],(x,0,0),12); s.tube(P,[(x,0,H-.45),(x,-.35,H-.12),(x,-D+.1,H+.02)],.022,8)
    for x in(-L/2,L/2): s.box(P,(x,-D+.08,H/2+.02),(.07,.07,H+.04),.012); s.box(P,(x,-D/2+.04,H),(.06,D,.07),.01); s.box(P,(x,-D/2+.04,.32),(.04,D-.1,.04),.008)
    s.box(P,(0,0,H),(L,.06,.08),.01); s.box(P,(0,-D+.08,H+.04),(L,.06,.08),.01); s.box(P,(0,0,.32),(L,.045,.04),.008); s.box(P,(0,0,2.1),(L,.045,.04),.008)
    V=[(x,y,H+.10+.10*math.sin((y+D)/D*3.0)+(0 if not wreck else -.5*max(0,(x-.3)/L*2)**2)) for x in[-L/2-.12+i*(L+.24)/8 for i in range(9)] for y in(-D-.12,-D*.66,-D*.33,0,.12)]; s.mesh('steel',V,[(i*5+k,i*5+k+1,i*5+k+6,i*5+k+5) for i in range(8) for k in range(4)],solid=.018,ang=50)
    for i,x in enumerate((-L/3,0,L/3)):
        st=('glass_crack','glass_crack','x') if wreck else ('glass_car','glass_crack','glass_car'); w=L/3-.10
        if st[i]!='x': s.quad(st[i],[(x-w/2,.0,.36),(x+w/2,.0,.36),(x+w/2,.0,2.08),(x-w/2,.0,2.08)],[(0,0),(w,0),(w,1.72),(0,1.72)])
        else: [s.mesh('glass_car',[(x-w/2+a,0,.34),(x-w/2+a+b,0,.34),(x-w/2+a+c,0,.34+h)],[(0,1,2)]) for a,b,c,h in((0,.3,.02,.5),(.3,.35,.2,.18),(.75,.5,.45,.30))]
    s.box('wood',(-.35,-.32,.47),(2.6,.36,.045),.012); [s.box(P,(x,-.32,.23),(.05,.30,.45),.008) for x in(-1.5,-.35,.8)]
    s.box(P,(-L/2,-D/2+.02,1.18),(.10,1.06,1.62),.015); [s.quad('posters',[(-L/2+sx*.056,-D/2+.02-sx*.46,.43),(-L/2+sx*.056,-D/2+.02+sx*.46,.43),(-L/2+sx*.056,-D/2+.02+sx*.46,1.93),(-L/2+sx*.056,-D/2+.02-sx*.46,1.93)],UVS['p_big' if sx>0 else 'p_big2']) for sx in(-1,1)]
    s.box(P,(L/6+.32,-.035,1.45),(.50,.03,.72),.008); s.quad('posters',[(L/6+.09,-.056,1.11),(L/6+.55,-.056,1.11),(L/6+.55,-.056,1.79),(L/6+.09,-.056,1.79)],UVS['timetable'])
    x=L/2+.75; s.tube(P,[(x,-.7,0),(x+(.0 if not wreck else .25),-.7,2.95)],.032,10); s.lathe(P,[(.10,0),(.10,.04),(.05,.08),(.0,.08)],(x,-.7,0),12); dx=.0 if not wreck else .22; s.box(P,(x+dx,-.7,2.66),(.62,.035,.62),.012); [s.quad('posters',[(x+dx-sg*.29,-.7-sg*.0215,2.37),(x+dx+sg*.29,-.7-sg*.0215,2.37),(x+dx+sg*.29,-.7-sg*.0215,2.95),(x+dx-sg*.29,-.7-sg*.0215,2.95)],UVS['busflag']) for sg in(1,-1)]
    s.save((lambda V:np.stack([V[:,0]+V[:,2]*.10,V[:,1]+V[:,2]*V[:,2]*.03,V[:,2]-V[:,2]*.02*np.maximum(V[:,0],0)],1)) if wreck else None)
# ------------------------------------------------------------------ market stalls
def stall(name,col,torn,seed,goods):
    s=Piece(name); q=random.Random(seed); L,D=2.6,1.5; H0,H1=2.05,2.55
    for x in(-L/2,L/2): s.box('wood',(x,-D/2,H0/2),(.07,.07,H0),.01,(q.uniform(-.02,.02),0,0)); s.box('wood',(x,D/2,H1/2),(.07,.07,H1),.01); s.box('wood',(x,0,(H0+H1)/2),(.05,D+.7,.06),.008,(math.atan2(H1-H0,D),0,0)); s.box('wood',(x,0,.62),(.05,D,.07),.008)
    s.box('wood',(0,-D/2,H0-.03),(L,.05,.07),.008); s.box('wood',(0,D/2,H1-.03),(L,.05,.07),.008); n=14; m=9
    def aw(i,j):
        x=-L/2-.12+i*(L+.24)/n; t=j/m; y=-D/2-.35+t*(D+.45); z=H0+.02+(y+D/2)*(H1-H0)/D-.10*math.sin(math.pi*t)*(.6+.4*math.sin(i*1.3+seed))-.03*math.sin(i*2.1+j)-(.0 if j else .0); 
        for hx,hy,r in torn: z-=.55*max(0,1-math.hypot(x-hx,y-hy)/r)
        return (x,y,z)
    V=[aw(i,j) for i in range(n+1) for j in range(m+1)]+[(aw(i,0)[0],aw(i,0)[1]-.02,aw(i,0)[2]-.22-.05*(i%2)) for i in range(n+1)]
    for mt,k in((col,0),('awning_a',1)):
        F=[(i*(m+1)+j,(i+1)*(m+1)+j,(i+1)*(m+1)+j+1,i*(m+1)+j+1) for i in range(n) for j in range(m) if i%2==k and not any(math.hypot(V[i*(m+1)+j][0]-hx+.1,V[i*(m+1)+j][1]-hy+.1)<r*.45 for hx,hy,r in torn)]+[(i*(m+1),(n+1)*(m+1)+i,(n+1)*(m+1)+i+1,(i+1)*(m+1)) for i in range(n) if i%2==k and q.random()>.12]; s.mesh(mt,V,F,ang=70,solid=.004)
    for i in range(6): s.box('wood',(0+q.uniform(-.02,.02),-D/2+.12+i*.165,.80),(L-.06,.15,.028),.005,(0,q.uniform(-.006,.006),q.uniform(-.006,.006)))
    for x in(-L/2+.2,0,L/2-.2): s.box('wood',(x,-.2,.76),(.05,.95,.06),.006); s.box('wood',(x,-D/2+.12,.38),(.06,.06,.76),.006); s.box('wood',(x,.26,.38),(.06,.06,.76),.006)
    s.box('board',(0,-D/2+.05,.42),(L-.1,.02,.66),.004); s.quad('posters',[(q.uniform(-.9,-.6),-D/2+.035,.30),(-.1,-D/2+.035,.30),(-.1,-D/2+.035,.62),(-.7,-D/2+.035,.62)],UVS[goods[0]])
    for g_,x,y,z,a in goods[1]: s.add(g_,Matrix.Translation((x,y,z))@Matrix.Rotation(a,4,'Z'))
    for (x,y,kd,k) in goods[2]:
        for _ in range(k): r=q.uniform(.028,.042); c=(x+q.uniform(-.17,.17),y+q.uniform(-.12,.12),.86+q.uniform(0,.07)); s.lathe(kd,[(0,-r),(r*.7,-r*.7),(r,0),(r*.7,r*.7),(0,r)],c,7,ang=80)
    s.save()
# ------------------------------------------------------------------ playground
def playground():
    s=Piece('Swings'); C=('paint_red','paint_blue','paint_yel')
    for x in(-2.0,2.0):
        for sg in(-1,1): s.tube('paint_blue',[(x,sg*.95,0),(x,0,2.3)],.035,10)
        s.tube('paint_blue',[(x,-.52,1.0),(x,.52,1.0)],.024,8)
    s.tube('paint_blue',[(-2.1,0,2.3),(2.1,0,2.3)],.038,10)
    def ch(x,y0,z0,x1,y1,z1): n=int(math.dist((x,y0,z0),(x1,y1,z1))/.05); [s.box('rust',(x+(x1-x)*(i+.5)/n,y0+(y1-y0)*(i+.5)/n,z0+(z1-z0)*(i+.5)/n),(.018,.006,.052) if i%2 else (.006,.018,.052),.002,(math.atan2(y0-y1,z0-z1),0,0),1) for i in range(n)]
    for e in(-.24,.24):                        # one seat hangs by one chain; the other is a piece of its own, it swings
        if e>0: ch(.55+e,0,2.28,.55+e+.03,.02,1.35)
        else: ch(.55+e,0,2.28,.55+e,-.05,.52)
    s.box('wood',(.60,.02,.30),(.55,.22,.035),.008,(0,.62,.15)); s.save(); s=Piece('SwingSeat'); [ch(e,0,-.02,e,0,-1.79) for e in(-.24,.24)]; s.box('wood',(0,0,-1.80),(.56,.22,.035),.008)
    s.save()
    s=Piece('Slide'); 
    for y in(-.32,.32): [s.tube('paint_red',[(x,y,0),(x,y,2.75 if x>-.9 else 2.75)],.028,8) for x in(-1.0,-.15)]; s.tube('paint_red',[(-1.0,y,2.75),(-.15,y,2.75)],.028,8); s.tube('paint_red',[(-1.0,y,2.35),(-.15,y,2.35)],.018,8); s.tube('paint_yel',[(-1.85,y,0),(-1.0,y,1.95),(-1.0,y,2.75)],.024,8)
    [s.tube('paint_yel',[(-1.85+.85*i/7,-.32,1.95*i/7),(-1.85+.85*i/7,.32,1.95*i/7)],.016,8) for i in range(1,8)]; s.box('wood',(-.57,0,1.93),(.95,.66,.04),.006)
    path=[(-.12,1.95),(.35,1.72),(2.6,.42),(3.05,.30),(3.5,.30)]; Q=[(x+(x2-x)*t/4,z+(z2-z)*t/4) for (x,z),(x2,z2) in zip(path,path[1:]) for t in range(4)]+[path[-1]]; Y=((-.30,.17),(-.28,.02),(0,0),(.28,.02),(.30,.17)); s.mesh('steel',[(x,y,z+h) for x,z in Q for y,h in Y],[(i*5+k,i*5+k+1,i*5+k+6,i*5+k+5) for i in range(len(Q)-1) for k in range(4)],solid=.006,ang=60)
    for y in(-.31,.31): s.tube('paint_red',[(x,y,z+.18) for x,z in Q],.018,8); s.tube('paint_red',[(1.6,y,0),(1.6,y,1.0)],.022,8); s.tube('paint_red',[(3.3,y,0),(3.3,y,.30)],.022,8)
    s.save()
    s=Piece('Carousel'); s.lathe('steel',[(0,.36),(1.02,.36),(1.05,.34),(1.02,.31),(0,.29)],n=28); s.lathe('paint_yel',[(.09,0),(.09,.9),(.06,.95),(0,.95)],n=14)
    for i in range(5): a=i*1.2566; d=lambda r,z:(r*math.cos(a),r*math.sin(a),z); s.tube(C[i%3],[d(.95,.36),d(.95,.95),d(.80,1.04),d(.08,.86)],.02,8); s.box('wood',(d(.62,.60)),(.55,.26,.03),.006,(0,0,a))
    s.arc('paint_red',(0,0,.97),.88,.3,6.2,'z',.018,30,8); s.save(lambda V:np.stack([V[:,0],V[:,1],V[:,2]+V[:,0]*.055],1))
    s=Piece('Seesaw'); s.box('paint_grn',(0,0,.52),(3.3,.16,.07),.012,(0,.27,0)); s.tube('paint_red',[(-.0,-.35,0),(0,-.10,.52),(0,.10,.52),(0,.35,0)],.035,8)
    for e in(-1,1): z=.52-e*.42; s.box('paint_red',(e*1.45,0,z+.07),(.40,.28,.035),.01,(0,.27,0)); s.arc('paint_yel',(e*1.10,0,.52-e*.32+.04),.16,0,math.pi,'x',.014,10,8)
    s.save()
    s=Piece('Climber')
    for i in range(6): a=i*math.pi/6; s.tube(C[i%3],[(1.5*math.cos(t)*math.cos(a),1.5*math.cos(t)*math.sin(a),1.75*math.sin(t)) for t in[math.pi*j/18 for j in range(19)]],.021,8)
    for z in(.55,1.05,1.45): r=1.5*math.sqrt(1-(z/1.75)**2); s.arc('paint_blue',(0,0,z),r,0,6.2832,'z',.018,30,8)
    s.save(lambda V:np.stack([V[:,0],V[:,1],V[:,2]-.35*np.clip(1-np.hypot(V[:,0]-.7,V[:,1]-.3)/.9,0,1)*(V[:,2]>.8)],1))
    s=Piece('Rocker'); s.tube('rust',[(.10*math.cos(t*1.9),.10*math.sin(t*1.9),.04+t*.030) for t in range(16)],.013,8); prof=[(-.42,.62),(-.36,.86),(-.10,.72),(.12,.74),(.24,1.06),(.42,1.02),(.46,.90),(.30,.84),(.30,.60),(.10,.50),(-.25,.50)]
    for y in(-.12,.12): s.mesh('paint_red' if y>0 else 'paint_red',[(x,y+e,z) for e in(-.015,.015) for x,z in prof],[tuple(range(11)),tuple(range(11,22))[::-1]]+[(i,(i+1)%11,11+(i+1)%11,11+i)[::-1] for i in range(11)],.004)
    s.box('wood',(-.05,0,.70),(.34,.30,.035),.008); s.tube('steel',[(.22,-.26,.98),(.22,.26,.98)],.014,8); s.box('steel',(0,0,.50),(.30,.22,.02),.004); s.save()
    s=Piece('Sandbox'); [s.box('board',(0 if k<2 else (-1.5,1.5)[k-2],(-1.5,1.5)[k] if k<2 else 0,.13),(3.1,.16,.30) if k<2 else (.16,2.832,.30),.012,(0,0,(.015,-.02,.01,.0)[k])) for k in range(4)]; N=14; s.mesh('sand',[(-1.42+2.84*i/N,-1.42+2.84*j/N,.13+.07*noise.noise(V3((i*.35,j*.35,2)))+.13*math.exp(-((i-9)**2+(j-5)**2)/4)) for i in range(N+1) for j in range(N+1)],[(i*(N+1)+j,(i+1)*(N+1)+j,(i+1)*(N+1)+j+1,i*(N+1)+j+1) for i in range(N) for j in range(N)],ang=80)
    s.lathe('paint_red',[(0,.0),(.075,.0),(.10,.17),(.106,.175),(.098,.172),(.073,.012),(0,.012)],(.35,.55,.17),16); s.box('paint_blue',(.75,.2,.20),(.20,.07,.02),.006,(0,.1,.6)); s.lathe('paint_yel',[(0,-.11),(.078,-.078),(.11,0),(.078,.078),(0,.11)],(-.6,-.5,.24),16,ang=80); s.save()
# ------------------------------------------------------------------ street things
def street():
    s=Piece('TrafficLight'); P='paint_grn'; s.tube(P,[(0,0,0),(0,0,3.3)],.055,12); s.lathe(P,[(.13,0),(.13,.05),(.08,.12),(.075,.7),(.0,.7)],n=14); s.box('car_trim',(0,-.14,2.85),(.26,.20,.80),.04)
    for i,c in enumerate(('lamp_red','lamp_amber','lamp_grn')): s.lathe(c,[(0,.0),(.07,.006),(.09,.02)],(0,-.262,3.10-i*.25),16,'y'); s.arc('car_trim',(0,-.30,3.10-i*.25),.10,-.3,3.44,'y',.008,12,5)
    s.save(lambda V:np.stack([V[:,0]+V[:,2]*.06,V[:,1],V[:,2]],1))
    s=Piece('ParkBench')                      # cast iron ends, slats, one of them gone
    for x in(-.78,.78): s.tube('paint_grn',[(x,-.27,0),(x,-.25,.22),(x,-.22,.42),(x,.18,.40),(x,.27,.62),(x,.33,.88)],.021,8); s.tube('paint_grn',[(x,.24,0),(x,.20,.20),(x,.18,.40)],.021,8); s.tube('paint_grn',[(x,-.23,.42),(x,-.26,.58),(x,-.20,.65),(x,.10,.64),(x,.25,.60)],.017,8)
    for i,y in enumerate((-.21,-.115,-.02,.075,.17)): s.box('board',(0,y,.432-.004*i),(1.78,.078,.032),.006,(0,0,0))
    for i,(y,z) in enumerate(((.235,.53),(.268,.63),(.30,.73),(.328,.83))):
        if i==1: s.box('board',(.42,y,z),(.94,.028,.078),.006,(-.32,0,0)); continue
        s.box('board',(0,y,z),(1.78,.028,.078),.006,(-.32,0,0))
    s.save()
    s=Piece('LitterBin'); s.lathe('paint_grn',[(0,.18),(.17,.18),(.21,.78),(.22,.80),(.20,.78),(.16,.20),(0,.20)],n=20); s.tube('paint_grn',[(-.27,0,0),(-.27,0,.95)],.025,8); s.box('paint_grn',(-.23,0,.62),(.08,.05,.04),.006); s.save()
    s=Piece('Bollard'); s.lathe('car_trim',[(.11,0),(.11,.10),(.085,.12),(.085,.66),(.075,.67),(.075,.70),(.085,.71),(.085,.80),(.105,.82),(.105,.86),(.0,.875)],n=8); s.save()
    s=Piece('Hydrant'); s.lathe('paint_red',[(.15,0),(.15,.04),(.10,.06),(.10,.50),(.13,.52),(.13,.56),(.10,.62),(.05,.68),(.03,.74),(0,.74)],n=16); [s.lathe('paint_red',[(.055,-.16),(.055,.16)],(0,0,.42),12,'y')]; s.save()
    s=Piece('Kiosk'); w=1.05; s.lathe('paint_grn',[(w+.05,0),(w+.05,.30),(w-.05,.36),(w-.05,2.45),(w+.12,2.52),(w+.16,2.68),(w+.02,2.76),(.72,3.05),(.30,3.28),(.10,3.36),(.07,3.62),(0,3.66)],n=28); r=w-.045; n=36
    for k,(u,a0,a1,z0,z1) in enumerate((('p_curfew',0,.95,.85,2.15),('p_water',1.05,1.75,1.1,2.1),('p_ration',1.95,2.9,.75,2.05),('p_missing1',3.0,3.42,1.30,1.95),('p_missing2',3.5,3.92,1.25,1.88),('p_report',4.0,4.95,.80,2.1),('p_theatre',5.1,6.1,.8,2.2))):
        U=UVS[u]; m=8; V=[((r+.004+.002*k)*math.cos(a),(r+.004+.002*k)*math.sin(a),z) for i in range(m+1) for a in[a0+(a1-a0)*i/m] for z in(z0,z1)]; uv=[(U[0][0]+(U[1][0]-U[0][0])*i/m,(U[0][1],U[3][1])[j]) for i in range(m+1) for j in(0,1)]; s.mesh('posters',V,[(i*2,i*2+2,i*2+3,i*2+1) for i in range(m)],uv=uv,ang=60)
    s.save()
if WANT('BusBurnt'): bus()
if WANT('BusStop'): busstop('BusStopA'); busstop('BusStopB',True)
if WANT('Stall'):
    stall('StallA','awning_b',[(.6,-.2,.55)],2,('g_potato',[('WoodCrate',-.8,-.1,.82,.1),('WoodCrate',.05,-.05,.82,-.08),('PlasticCrate',.85,-.1,.82,.05)],[(-.8,-.1,'veg',26),(.05,-.05,'veg',18),(.85,-.1,'veg2',12)]))
    stall('StallB','awning_c',[(-.7,.0,.7),(.9,-.5,.4)],5,('g_bread',[('PlasticCrate',-.6,.0,.82,.3),('WoodCrate',.9,-.05,.82,.0)],[]))
    stall('StallC','awning_b',[(-.2,-.3,.45)],9,('g_candle',[('WoodCrate',-.75,.02,.82,-.1),('PlasticCrate',.3,.0,.82,1.5)],[]))
if WANT('Play'): playground()
if WANT('Street'): street()
