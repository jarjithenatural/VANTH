# Turns the lists into meshes and writes them. Read by district_places.py.
# UV0 metres on the surface. Colour of a surface corner: R damage, G soot, B tone of the piece, A how much of the sky it sees.
# Ground: R asphalt, G mud, B rubble and dust, A sky; what is left is grass. Glass: R broken, G seed, B curtain, A lamp; UV1 half size, UV2.x sky.
import numpy as np,time
from mathutils.bvhtree import BVHTree
T0=time.time(); exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_clean.py'),encoding='utf-8').read()); BV=[]; BF_=[]; PART=ARG[1] if len(ARG)>1 else 'all'      # blocks, props, trees, or all of them
DECAL={'roadpaint','patch','posters','blood','scorch','shade','leak'}
FINE={'frame','iron','board','tape','pot','door'}; LONG={'board','joist','char','floorwood','frame','wood','in_wood','iron','rust','door','bark'}; WALL={'brick','render','render_lo','rose','rustic','stone','cast','plinth','mortar'}
SMALL=FINE|{'reveal','ink','paper','blood','tape','lampface','wire','window'}|DECAL
for n,(v,f,x) in G.items():
    if n[:4] in('COL_','City','TREE') or n in('Victims','Blood','Marks','Paper','Wires','Play') or n[:4]=='Sway' or PART=='trees': continue
    k=len(BV); BV+=v; BF_+=[tuple(k+i for i in q) for m,q,_ in f if m not in SMALL]
SKY=BVHTree.FromPolygons(BV,BF_); print('occluders',len(BF_))
gr=random.Random(5); DIR=[]
for i in range(22):                      # directions over a half sphere, denser towards the normal
    u=(i+.5)/22; a=i*2.399963; r=math.sqrt(u); DIR.append((r*math.cos(a),r*math.sin(a),math.sqrt(1-u)))
def sky_of(d): return (1+2*d.z)/3 if d.z>0 else .20
KEY={}
def seen(p,n,lift=0):
    k=(lift,round(p[0]*(4 if lift else 2)),round(p[1]*(4 if lift else 2)),round(p[2]*4),round(n.x*1.5),round(n.y*1.5),round(n.z*1.5)); r=KEY.get(k)
    if r is None:
        u=n.orthogonal().normalized(); w=n.cross(u); o=Vector(p)+n*(.07+lift); e=e0=0
        if -5<p[0]<195 and 20<p[1]<150: o.z=max(o.z,g(o.x,o.y)+.05)
        for a,b,c in DIR:
            d=u*a+w*b+n*c; s=sky_of(d); e0+=s; h=SKY.ray_cast(o,d,160); e+=s if h[0] is None else .10*min(1,h[3]/6+.35)
        r=KEY[k]=min(1,e/e0)
    return r
GW={}
def weights(x,y):
    k=(round(x*2),round(y*2)); r=GW.get(k)
    if r is None:
        c=[kind(x+a,y+b) for a in(-.9,-.3,.3,.9) for b in(-.9,-.3,.3,.9)]; r=GW[k]=(c.count('asph')/16,c.count('mud')/16,c.count('sand')/16)
    return r
HEAPS=[(a,b,r) for a,b,r in RUBBLE_AT]
sc=bpy.context.scene; OB=[]; MT={}; NT={}
def mesh(n,v,f,x,sel):
    ids=[i for i,q in enumerate(f) if sel(q[0])]
    if not ids: return
    use=sorted({i for k in ids for i in f[k][1]}); re_={i:j for j,i in enumerate(use)}; P=[v[i] for i in use]; me=bpy.data.meshes.new(n); ms=sorted({f[k][0] for k in ids}); ix={m:i for i,m in enumerate(ms)}
    me.from_pydata(P,[],[tuple(re_[i] for i in f[k][1]) for k in ids])
    for m in ms:
        if m not in MT: MT[m]=bpy.data.materials.new(m)
        me.materials.append(MT[m])
    me.polygons.foreach_set('material_index',[ix[f[k][0]] for k in ids]); o=bpy.data.objects.new(n,me); sc.collection.objects.link(o); OB.append(o); NT[n]=sum(len(f[k][1])-2 for k in ids)
    if n.startswith('COL_'): return
    far=n.startswith('City'); tree_=n.startswith('TREE'); uv=me.uv_layers.new(name='UV'); L=len(me.loops); U=np.zeros((L,2),np.float32); C=np.ones((L,4),np.float32); U1=np.zeros((L,2),np.float32); U2=np.zeros((L,2),np.float32); win='window' in ix
    for pl,k in zip(me.polygons,ids):
        m,q,tone=f[k]; N=pl.normal; e=x.get(k); cs=[Vector(v[i]) for i in q]; ls=pl.loop_start; mid=sum(cs,Vector())/len(cs); si=[c+(mid-c)*min(.5,.42/max(.01,(mid-c).length)) for c in cs]
        if e:
            for i in range(len(q)): U[ls+i]=e[0][i]
        else:
            if abs(N.z)<(.4 if m=='ground' else .985): t=Vector((-N.y,N.x,0)).normalized(); w=N.cross(t)
            else: t=Vector((1,0,0)); w=Vector((0,1,0))
            o_=(0,0)
            if m in LONG and len(q)==4:
                a=cs[1]-cs[0]; b=cs[2]-cs[1]; w=(a if a.length>b.length else b).normalized(); t=w.cross(N); o_=(tone*7.3,tone*3.1)
            elif tree_: pass
            elif m=='flatdoor' and abs(N.z)<.9: t,w=w,t          # this scan's grain runs across the picture
            for i,c in enumerate(cs): U[ls+i]=(c.dot(t)+o_[0],c.dot(w)+o_[1])
        if m=='window':
            for i,c in enumerate(cs): C[ls+i]=e[2]; U1[ls+i]=e[1]; U2[ls+i,0]=seen(si[i],N)
        elif m in DECAL:
            for i,c in enumerate(cs): C[ls+i]=(e[2][0] if e else 0,0,e[2][2] if e else tone,seen(c,N))
        elif far: 
            for i in range(len(q)): C[ls+i]=(*(e[2] if e and e[2] else (tone,0,0)),1)[:4]
        elif m=='ground':
            pl.use_smooth=True
            for i,c in enumerate(cs):
                a=weights(c.x,c.y); h=0
                for hx,hy,hr_ in HEAPS: h=max(h,1-sm(.75,1.5,math.hypot(c.x-hx,c.y-hy)/hr_))
                C[ls+i]=(a[0],a[1],max(a[2]*.35,h),seen(c,Vector((0,0,1)),.2))
        else:
            for i,c in enumerate(cs):
                d=s=0.
                if m in WALL:
                    d=.40*(1-sm(.1,1.7,c.z-g(c.x,c.y))) if -40<c.y<150 else 0
                    for a,b,z,r,st in DMG_[(int(c.x//8),int(c.y//8))]: d=max(d,st*(1-sm(.25,1,math.dist(c,(a,b,z))/r)))
                for a,b,z,r,st in SOOT_[(int(c.x//8),int(c.y//8))]:
                    dz=c.z-z; dh=math.hypot(c.x-a,c.y-b); s=max(s,st*(1-sm(.5,1.25,dh/r))*((1-sm(0,3.4,dz)) if dz>0 else (1-sm(.2,1.6,-dz))))
                C[ls+i]=(d,s,tone,seen(si[i],N) if not tree_ else 1.)
    uv.data.foreach_set('uv',U.ravel())
    if win: a=me.uv_layers.new(name='UV1'); a.data.foreach_set('uv',U1.ravel()); b=me.uv_layers.new(name='UV2'); b.data.foreach_set('uv',U2.ravel())
    c=me.color_attributes.new(name='Col',type='FLOAT_COLOR',domain='CORNER'); c.data.foreach_set('color',C.ravel())
from collections import defaultdict
def spread(L):
    D=defaultdict(list)
    for e in L:
        for i in range(int((e[0]-e[3]*1.3)//8),int((e[0]+e[3]*1.3)//8)+1):
            for j in range(int((e[1]-e[3]*1.3)//8),int((e[1]+e[3]*1.3)//8)+1): D[i,j].append(e)
    return D
DMG_=spread(DMG); SOOT_=spread(SOOTF)
SHARE={}; load=[0]*4                       # four parts of about the same size
for n in sorted(G,key=lambda n:-len(G[n][1])): i=load.index(min(load)); SHARE[n]='blocks%d'%i; load[i]+=len(G[n][1])*(0 if n.startswith(('COL_','City','TREE')) else 1)+1
for n,(v,f,x) in list(G.items()):
    if PART not in('all','trees' if n.startswith('TREE_') else SHARE[n]) or n in('TREE_0','TREE_1','TREE_2','TREE_3'): continue
    hs=n[0] in'HSDL' and n not in('Hall','Hill','Shop','Shelter')
    if n.startswith('COL_') or not hs: mesh(n,v,f,x,lambda m:True)
    else: mesh(n,v,f,x,lambda m:m not in FINE); mesh(n+'_Fine',v,f,x,lambda m:m in FINE)
    if n in SWAY:
        for p in OB[-1].data.polygons: p.use_smooth=True
        OB[-1].data.transform(Matrix.Translation(-Vector(SWAY[n]))); OB[-1].location=SWAY[n]
# ------------------------------------------------------------------ pieces: merged by place and kind, with their own unwrap and soft normals
OWN={}; ORG={}; GROUP=defaultdict(list); SMALLP={'WoodCrate','PlasticCrate','Trashbag','SuitcaseA','SuitcaseB','Chair','Tyre','Rim','Manhole','Television','CashRegister','Wheelchair','Planter','Aircon','Bollard','LitterBin','Hydrant','ParkBench','Rocker'}
for i,(n,M_,sd,sw,free) in enumerate(PROPS if PART in('all','props') else []):
    t=M_.translation; GROUP['%s_%s_%02d'%('Swing' if n=='SwingSeat' else 'Loose',n,i) if free else ('Car_%02d'%i if n.startswith(('Car','Bus')) and 'Stop' not in n and n!='Carousel' else ('Weeds' if n.startswith(('Weed','Branch','Shrub')) else 'Small' if n in SMALLP else 'Props')+'_%d_%d'%(t.x//32,t.y//32))].append((n,M_,sd,sw))
FACES=[Vector(d) for d in((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1))]
def emit(name,V,F,U,N,C,M,mats,U1=None):
    V=np.concatenate(V); F=np.concatenate(F); M=np.concatenate(M); me=bpy.data.meshes.new(name); me.vertices.add(len(V)); me.vertices.foreach_set('co',V.astype(np.float32).ravel()); me.loops.add(len(F)*3); me.loops.foreach_set('vertex_index',F.astype(np.int32).ravel()); me.polygons.add(len(F)); me.polygons.foreach_set('loop_start',np.arange(len(F),dtype=np.int32)*3); me.polygons.foreach_set('material_index',M.astype(np.int32))
    for m in mats:
        if m not in MT: MT[m]=bpy.data.materials.new(m)
        me.materials.append(MT[m])
    me.update(calc_edges=True); uv=me.uv_layers.new(name='UV'); uv.data.foreach_set('uv',np.concatenate(U).astype(np.float32).ravel()); _=U1 is not None and me.uv_layers.new(name='UV1').data.foreach_set('uv',U1.astype(np.float32).ravel()); c=me.color_attributes.new(name='Col',type='FLOAT_COLOR',domain='CORNER'); c.data.foreach_set('color',np.concatenate(C).astype(np.float32).ravel())
    if len(me.polygons)!=len(F): print('!! lost faces',name)
    me.normals_split_custom_set(np.concatenate(N).reshape(-1,3).tolist()); o=bpy.data.objects.new(name,me); sc.collection.objects.link(o); OB.append(o); NT[name]=len(F)
for gn,L_ in GROUP.items():
    V=[];F=[];U=[];N=[];C=[];M=[];mats=[]; k=0
    for n,Mx,sd,sw in L_:
        z=npz(n)
        if n not in OWN: OWN[n]=np.load(os.path.join(PIECES,'ao',n+'.npy'))
        A=np.array(Mx.to_3x3()); B=np.linalg.inv(A).T; v=z['V']@A.T+np.array(Mx.translation); nn=z['N']@B.T; nn/=np.maximum(np.linalg.norm(nn,axis=2,keepdims=True),1e-6)
        lo,hi=v.min(0),v.max(0); mid=Vector(((lo+hi)/2).tolist()); big=max(hi-lo)>1.6; spots=[mid] if not big else [Vector((lo[0]*(1-a)+hi[0]*a,lo[1]*(1-b)+hi[1]*b,mid.z)) for a in(.1,.9) for b in(.1,.9)]; q=np.zeros(nn.shape[:2])
        W_=[np.exp(-((v[z['F']][:,:,0]-s_.x)**2+(v[z['F']][:,:,1]-s_.y)**2)/max(.2,(max(hi[0]-lo[0],hi[1]-lo[1])*.4)**2))+1e-5 for s_ in spots]; tw=sum(W_)
        for s_,w_ in zip(spots,W_):
            o_=np.zeros(nn.shape[:2])
            for d_ in FACES: o_+=np.maximum(0,nn@np.array(d_))**2*seen(s_,d_)
            q+=o_*w_/tw
        sky=np.clip(q*OWN[n],0,1); c=np.zeros(nn.shape[:2]+(4,)); c[...,0]=.12+.3*sd*(n[:3] not in('Car','Bus')); c[...,2]=sd; c[...,3]=sky; ms=[sw.get(m,m) for m in map(str,z['mats'])]; ms=['glass_car' if m=='glass' else m for m in ms]
        gl=np.array([m.startswith(('glass','posters')) for m in ms])[z['M']]; c[gl,0]=0
        for m in ms:
            if m not in mats: mats.append(m)
        f=z['F']; u=z['U']; ix=np.array([mats.index(m) for m in ms])[z['M']]
        if np.linalg.det(A)<0: f=f[:,::-1]; u=u[:,::-1]; nn=nn[:,::-1]; c=c[:,::-1]
        if gn.startswith(('Loose_','Swing_')): ORG[gn]=Mx.translation.copy(); v=v-np.array(Mx.translation)
        V.append(v); F.append(f+k); U.append(u.reshape(-1,2)); N.append(nn); C.append(c.reshape(-1,4)); M.append(ix); k+=len(v)
    emit(gn,V,F,U,N,C,M,mats)
    if gn in ORG: OB[-1].location=ORG[gn]
# dead grass: blades as thin lines, the shader gives them their width. UV: side, height. Colour: R width, G how far it bends, B shade, A sky
gr2=random.Random(9); CELL=defaultdict(list)
for t in(TUFTS if PART in('all','props') else []): CELL[int(t[0]//16),int(t[1]//16)].append(t)
for (a,b),L_ in CELL.items():
    V=[];F=[];U=[];C=[]
    for x,y,k,s in L_:
        z=g(x,y); q=seen((x,y,z+.1),Vector((0,0,1)))
        for _ in range(gr2.randint(7,12)):
            an=gr2.random()*6.283; r=gr2.uniform(0,.09)*s; h=gr2.uniform(.12,.34)*s; ln=gr2.uniform(.25,1.0)*h; p=(x+r*math.cos(an),y+r*math.sin(an),z-.01); d=(math.cos(an),math.sin(an)); sx,sy=-d[1]*.0015,d[0]*.0015; i=len(V); sh=min(1,max(0,k*.7+gr2.random()*.3)); w_=gr2.uniform(.5,1)
            for j,(f_,l_) in enumerate(((0,0),(.55,.3),(1,1))):
                c=(p[0]+d[0]*ln*l_,p[1]+d[1]*ln*l_,p[2]+h*(f_-.35*l_*f_*(ln/h)))
                if j<2: V+=[(c[0]-sx,c[1]-sy,c[2]),(c[0]+sx,c[1]+sy,c[2])]
                else: V.append(c)
            F+=[(i,i+1,i+3),(i,i+3,i+2),(i+2,i+3,i+4)]; Q=[(-1,0),(1,0),(-1,.55),(1,.55),(0,1)]
            for f_ in F[-3:]:
                for v_ in f_: e=Q[v_-i]; U.append(e); C.append((w_,e[1],sh,q*(.45+.55*e[1])))
    N=np.zeros((len(F)*3,3)); N[:,2]=1; emit('Grass_%d_%d'%(a,b),[np.array(V)],[np.array(F)],[np.array(U)],[N],[np.array(C)],[np.zeros(len(F),int)],['grassblade'])
# bare winter trees: branches are tubes with soft normals, the last twigs are lines that the grass shader widens
def grow_tree(name,h,seed,trunk=.30,shrub=False,low=False):
    r_=random.Random(seed); cnt=[0]; V=[];F=[];U=[];N=[];C=[];M=[]
    def tube(P,R_,n):
        if low: P,R_=P[::2]+([P[-1]] if len(P)%2==0 else []),R_[::2]+([R_[-1]] if len(R_)%2==0 else [])
        k=len(V); u=(P[1]-P[0]).orthogonal().normalized(); l=0; L_=[0]
        for a,b in zip(P,P[1:]): l+=(b-a).length; L_.append(l)
        for i,(p,r) in enumerate(zip(P,R_)):
            d=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized(); u=(u-d*u.dot(d)).normalized(); w=d.cross(u)
            for j in range(n+1): a=j*2*math.pi/n; q=u*math.cos(a)+w*math.sin(a); V.append(tuple(p+q*r)); NV.append(tuple(q)); UV_.append((j/n*max(.25,round(R_[0]*6.28,2)),L_[i]))
        for i in range(len(P)-1):
            for j in range(n): a=k+i*(n+1)+j; b=a+n+1; F.extend(((a,a+1,b+1),(a,b+1,b))); M.extend((0,0))
    def line(p,d,l,w_):
        k=len(V); sh=r_.random(); e=d; P=[p]
        for t in range(2): e=(e+Vector((r_.uniform(-.3,.3),r_.uniform(-.3,.3),r_.uniform(-.05,.25)))).normalized(); P.append(P[-1]+e*l*.5)
        cnt[0]+=1
        if low and cnt[0]%3: return P
        s_=d.orthogonal().normalized()*.0015
        w_*=1.9 if low else 1
        for t,c in enumerate(P):
            for q in((-1,1) if t<2 else (0,)): V.append(tuple(c+s_*q)); NV.append(tuple(d)); UV_.append((q,t*.5)); CV[len(V)-1]=(min(1,w_*.52),min(1,.25+t*.35),sh,1)
        F.extend(((k,k+1,k+3),(k,k+3,k+2),(k+2,k+3,k+4))); M.extend((1,1,1))
        return P
    NV=[];UV_=[];CV={}
    def go(p,d,L,r,lev):
        n=5 if lev==0 else 4 if lev<3 else 3; P=[p]; R_=[r*(1.35 if lev==0 else 1)]; kids=[]
        for i in range(n):
            j_=.13 if lev==0 else .24; d=(d+Vector((r_.uniform(-j_,j_),r_.uniform(-j_,j_),r_.uniform(-.02,.16 if lev else .05)))).normalized(); P.append(P[-1]+d*L/n); R_.append(r*(1-.55*(i+1)/n)); kids.append((P[-1],d,R_[-1],(i+1)/n))
        tube(P,R_,(5,4,3,3)[min(3,lev)] if low else (8,5,4,3)[min(3,lev)])
        for q,dd,rr,t in kids:
            if lev==0 and t<(.15 if shrub else .38): continue
            for _ in range((2 if lev<2 else 1)+(r_.random()<.45)+(t==1)):
                a=r_.random()*6.28; s_=dd.orthogonal().normalized(); s_=Matrix.Rotation(a,3,dd)@s_; e=(dd*r_.uniform(.45,.9)+s_*r_.uniform(.6,1.)+Vector((0,0,.12))).normalized(); l=L*r_.uniform(.42,.66)*(1.05-.35*t)
                if lev<2: go(q,e,l,rr*r_.uniform(.5,.68),lev+1)
                else:
                    P2=line(q,e,max(.35,l*1.05),1.)
                    for _ in range(3): c=P2[r_.randint(0,1)].lerp(P2[2],r_.random()*.6); f_=(e+Vector((r_.uniform(-.8,.8),r_.uniform(-.8,.8),r_.uniform(-.2,.6)))).normalized(); line(c,f_,max(.2,l*r_.uniform(.35,.6)),.6)
    if shrub:
        for k_ in range(6): a=k_*1.05+r_.random(); go(Vector((math.cos(a)*.12,math.sin(a)*.12,-.1)),Vector((math.cos(a)*.55,math.sin(a)*.55,1)).normalized(),h*r_.uniform(.45,.7),h*.011,1)
    else: go(Vector((0,0,-.25)),Vector((r_.uniform(-.05,.05),r_.uniform(-.05,.05),1)).normalized(),h*.62,h*trunk*.055,0)
    v=np.array(V); f=np.array(F); nn=np.array(NV)[f]; u=np.array(UV_); c=np.ones((len(V),4)); c[:,0]=0; c[:,1]=0; c[:,2]=.5; c[:,3]=np.clip(.55+v[:,2]/h*.5,0,1)
    for k_,q in CV.items(): c[k_]=(q[0],q[1],q[2],min(1,.6+v[k_,2]/h*.4))
    emit(name,[v],[f],[u[f].reshape(-1,2)],[nn],[c[f].reshape(-1,4)],[np.array(M)],['bark','twig'])
if PART in('all','trees'):
    for q_ in(False,True):
        for n_,h_,sd_,t_ in((0,11,3,.30),(1,9.5,8,.33),(2,8,15,.32),(5,9,33,.30)): grow_tree('TREE_%d'%n_+('_L1' if q_ else ''),h_,sd_,t_,low=q_)
        grow_tree('TREE_3'+('_L1' if q_ else ''),2.4,21,shrub=True,low=q_)
# the city: flat faces; its trees are lumps of twigs, thinned out by the shader
if PART in('all','city'):
    for n,b in list(CB.items())+[('City_Water',WAT)]:
        V=np.array(b[0],float); F=np.array(b[1],int); q=V[F]; nn=np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]); nn/=np.maximum(np.linalg.norm(nn,axis=1,keepdims=True),1e-9); emit(n,[V],[F],[np.array(b[2])],[np.repeat(nn[:,None],3,1)],[np.array(b[3])],[np.zeros(len(F),int)],['city_water' if n=='City_Water' else 'city'],np.array(b[4]))
    import bmesh
    LUMP=[]
    for sd in range(8):                     # the last four are for far away
        m_=bmesh.new(); bmesh.ops.create_icosphere(m_,subdivisions=2 if sd<4 else 1,radius=1); r5=random.Random(sd); O_=[(Vector((r5.uniform(-1,1),r5.uniform(-1,1),r5.uniform(-.6,1))).normalized(),r5.uniform(.15,.45)) for _ in range(9)]
        for v in m_.verts: d=v.co.normalized(); v.co=d*(.72+sum(h*max(0,d.dot(o)-.55)/.45 for o,h in O_)); v.co.z=v.co.z*1.0+.95
        LUMP.append((np.array([v.co[:] for v in m_.verts]),np.array([[v.index for v in f.verts] for f in m_.faces]))); m_.free()
    TB=defaultdict(list)
    for t in TREES: TB[min(3,int(math.hypot(t[0]-90,t[1])/800)),int((t[0]+4000)//2000)].append(t)
    for (i,j),L_ in TB.items():
        V=[];F=[];U=[];N=[];C=[]; k=0
        for x,y,s in L_:
            v0,f0=LUMP[gr2.randrange(4)+(4 if i>1 else 0)]; a=gr2.random()*6.28; co,si=math.cos(a),math.sin(a); hh=gr2.uniform(.95,1.3); v=np.stack([(v0[:,0]*co-v0[:,1]*si)*s*.8,(v0[:,0]*si+v0[:,1]*co)*s*.8,v0[:,2]*s*hh],1)+(x,y,g(x,y)-1.2); nn=np.stack([v0[:,0]*co-v0[:,1]*si,v0[:,0]*si+v0[:,1]*co,v0[:,2]-.8],1); nn/=np.linalg.norm(nn,axis=1,keepdims=True); V.append(v); F.append(f0+k); N.append(nn[f0]); U.append((v0[:,[0,2]]*s+gr2.random()*40)[f0].reshape(-1,2)); tn=gr2.uniform(.7,1.2); al=np.clip(.35+.4*v0[:,2],.3,1); C.append(np.concatenate([np.tile((.060*tn,.053*tn,.043*tn),(len(f0)*3,1)),al[f0].reshape(-1,1)],1)); k+=len(v)
        emit('City_Trees_%d_%d'%(i,j),V,F,U,N,C,[np.zeros(sum(map(len,F)),int)],['city_tree'],np.zeros((sum(map(len,F))*3,2)))
print('TRIS',{k:t for k,t in NT.items() if not k.startswith('COL_') and (t>20000 or k[:4]=='TREE')},'total',sum(t for k,t in NT.items() if not k.startswith('COL_')),'keys',len(KEY),'sec',round(time.time()-T0,1)); print('MATS',sorted(MT))
os.makedirs(ARG[0],exist_ok=True); import stkit
if PART in('all','blocks0'): json.dump(DATA,open(ARG[0]+'/District_Places.json','w'),indent=0)
for f_,pre,no in(('CityA',('City_a','City_b'),()),('CityB',('City_c','City_d'),()),('CityC',('City_',),('City_a','City_b','City_c','City_d','City_Trees')),('CityD',('City_Trees',),()),('Trees',('TREE_',),()),('Props',('Car_','Props_','Small_','Weeds_','Grass_','Loose_','Swing_'),()),('Blocks'+PART[6:],('',),('TREE_','City_','Car_','Props_','Small_','Weeds_','Grass_','Loose_','Swing_'))):
    L_=[o for o in OB if o.name.startswith(pre) and not(no and o.name.startswith(no) or f_[:6]=='Blocks' and o.name.startswith('City'))]
    if L_: stkit.save(L_,ARG[0]+'/District_%s.fbx'%f_)
print('SAVED',PART,round(time.time()-T0,1))
