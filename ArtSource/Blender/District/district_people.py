# Victims and sandbags as pieces. A figure is a skeleton with flesh and clothes round it, melted into one skin (voxels), smoothed, folded.
# Faces are turned away or under a cloth. Adults only. Run: blender -b --factory-startup --python district_people.py -- <pieces> <name|all>
import bpy,sys,os,math,random,numpy as np
from mathutils import Vector,Matrix,noise
from mathutils.bvhtree import BVHTree
D,WHAT=sys.argv[sys.argv.index('--')+1:][:2]; V3=Vector
def clear(): bpy.ops.wm.read_factory_settings(use_empty=True)
def obj(V,F,n='o'): me=bpy.data.meshes.new(n); me.from_pydata([tuple(v) for v in V],[],F); me.validate(); o=bpy.data.objects.new(n,me); bpy.context.scene.collection.objects.link(o); return o
def ell(c,r,ax=None,n=16,k=10):
    """ball stretched by r; ax: direction of its long (z) axis"""
    R=V3((0,0,1)).rotation_difference(V3(ax).normalized()).to_matrix() if ax is not None else Matrix.Identity(3); V=[];F=[]
    for i in range(k+1):
        a=math.pi*i/k
        for j in range(n): b=2*math.pi*j/n; V.append(V3(c)+R@V3((math.sin(a)*math.cos(b)*r[0],math.sin(a)*math.sin(b)*r[1],math.cos(a)*r[2])))
    for i in range(k):
        for j in range(n): F.append((i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n))
    return V,F
def limb(p,q,r0,r1,flat=1.,n=14): 
    p,q=V3(p),V3(q); V=[];F=[]; d=q-p; u=d.orthogonal().normalized(); w=d.normalized().cross(u); k=7
    for i in range(k+1):
        t=i/k; r=r0+(r1-r0)*t
        for j in range(n): a=2*math.pi*j/n; V.append(p+d*t+(u*math.cos(a)+w*math.sin(a)*flat)*r)
    F=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(k) for j in range(n)]+[tuple(range(n))[::-1],tuple(range(k*n,k*n+n))]; return V,F
def melt(parts,voxel,smooth,fold,seed,target):
    """parts: (material, V, F). One skin round all of them; each face takes the material of the part it is nearest to"""
    V=[];F=[]; T=[]
    for m,v,f in parts: k=len(V); V+=v; F+=[tuple(i+k for i in q) for q in f]; T.append((m,BVHTree.FromPolygons([tuple(x) for x in v],f)))
    o=obj(V,F); bpy.context.view_layer.objects.active=o; md=o.modifiers.new('r','REMESH'); md.mode='VOXEL'; md.voxel_size=voxel; md.use_smooth_shade=True; s=o.modifiers.new('s','SMOOTH'); s.iterations=smooth; s.factor=.5
    dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); near=lambda c:min(((t.find_nearest(c)[3] if t.find_nearest(c)[0] is not None else 9),i) for i,(m,t) in enumerate(T))[1]
    mat=[]; 
    for v in me.vertices:
        m=T[near(v.co)][0]; mat.append(m)
    nn=[v.normal.copy() for v in me.vertices]
    for v,m,n in zip(me.vertices,mat,nn):
        c=v.co; h=0
        if m.startswith('cloth'): h=(noise.noise(c*9+V3((seed,0,0)))*.010+abs(noise.noise(V3((c.x*7,c.y*16,c.z*16))+V3((seed,3,0))))*-.013+noise.noise(c*28)*.003)*fold
        elif m=='growth': h=noise.noise(c*38)*.007+noise.noise(c*90)*.003
        elif m=='hair': h=noise.noise(V3((c.x*22,c.y*60,c.z*60)))*.006
        v.co=c+n*h; v.co.z=max(v.co.z,.004+.002*noise.noise(c*20))
    me.update(); q=bpy.data.objects.new('q',me); bpy.context.scene.collection.objects.link(q); names=sorted({m for m,_,_ in parts}); 
    for m in names: me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
    for p in me.polygons: ms=[mat[i] for i in p.vertices]; p.material_index=names.index(max(set(ms),key=ms.count)); p.use_smooth=True
    d=q.modifiers.new('d','DECIMATE'); d.ratio=min(1,target/(2*len(me.polygons))); return finish(q,names)
def finish(q,names,sharp=70):
    q.modifiers.new('t','TRIANGULATE'); dg=bpy.context.evaluated_depsgraph_get(); m=bpy.data.meshes.new_from_object(q.evaluated_get(dg)); m.set_sharp_from_angle(angle=math.radians(sharp)); v=np.array([x.co[:] for x in m.vertices]); f=np.array([p.vertices[:] for p in m.polygons]); l=np.array([p.loop_indices[:] for p in m.polygons]); N=np.array([c.vector[:] for c in m.corner_normals])[l]; fn=np.array([p.normal[:] for p in m.polygons]); M=np.array([p.material_index for p in m.polygons]); ax=np.abs(fn).argmax(1); P=v[f]
    U=np.where((ax==0)[:,None,None],P[:,:,[1,2]],np.where((ax==1)[:,None,None],P[:,:,[0,2]],P[:,:,[0,1]])); return v,f,U,N,M,names
def save(name,parts):
    V=[];F=[];U=[];N=[];M=[];mats=[]; k=0
    for v,f,u,n,m,names in parts:
        ix=[]
        for x in names:
            if x not in mats: mats.append(x)
            ix.append(mats.index(x))
        V.append(v); F.append(f+k); U.append(u); N.append(n); M.append(np.array(ix)[m]); k+=len(v)
    V=np.concatenate(V); np.savez(os.path.join(D,name+'.npz'),V=V.astype(np.float32),F=np.concatenate(F).astype(np.int32),U=np.concatenate(U).astype(np.float32),N=np.concatenate(N).astype(np.float32),M=np.concatenate(M).astype(np.int32),mats=np.array(mats)); print('##',name,sum(map(len,F)),np.round(V.max(0)-V.min(0),2),mats,flush=True)
def figure(J,coat,leg,seed,long=False,grown=(),skin='skin',hair='hair',down=1.,barefoot=False):
    """J: joints; returns the parts"""
    r=random.Random(seed); P=[]; J={k:V3(v) for k,v in J.items()}; up=(J['chest']-J['hip']); side=(J['ls']-J['rs']).normalized(); fr=side.cross(up.normalized()); A=lambda m,g_:P.append((m,)+g_)
    A(coat if long else leg,ell(J['hip'],(.165,.125,.13),up)); mid=J['hip'].lerp(J['chest'],.45); A(coat,ell(mid,(.150,.115,.17),up)); A(coat,ell(J['chest'],(.175,.125,.20),up)); A(coat,limb(J['ls'],J['rs'],.075,.075)); A(coat,ell(J['hip'].lerp(J['chest'],.12),(.178,.135,.13),up)); A(coat,limb(J['chest'].lerp(J['neck'],.55),J['neck'],.085,.062)); A(skin,limb(J['neck'],J['head'],.054,.052))
    hd=(J['head']-J['neck']).normalized(); f_=V3(J['face']).normalized(); A(skin,ell(J['head']+hd*.075,(.077,.093,.105),hd)); A(skin,ell(J['head']+hd*.01+f_*.04,(.055,.05,.05),hd)); A(skin,ell(J['head']+hd*.05+f_*.096,(.012,.014,.025),hd)); A(hair,ell(J['head']+hd*.093-f_*.018,(.087,.098,.098),hd)); [A(skin,ell(J['head']+hd*.055+hd.cross(f_)*s*.08,(.012,.02,.03),hd)) for s in(-1,1)]
    for s,e,h in(('ls','le','lh'),('rs','re','rh')):
        A(coat,limb(J[s],J[e],.066,.052)); A(coat,ell(J[s],(.078,.078,.078))); A(coat,limb(J[e],J[e].lerp(J[h],.88),.053,.040)); A(coat,ell(J[e],(.054,.054,.054))); d=(J[h]-J[e]).normalized(); A(skin,limb(J[e].lerp(J[h],.8),J[h],.029,.027)); w=d.cross(V3((0,0,1))); w=w.normalized() if w.length>.1 else V3((1,0,0)); A(skin,ell(J[h]+d*.045,(.042,.016,.052),d))
        for i in range(4): b=J[h]+d*.085+w*(i-1.5)*.021; c=b+d*(.040+.006*(i in(1,2)))+V3((0,0,-.004)); t=c+(d*.026+V3((0,0,-.018*r.uniform(.3,1.6)))); A(skin,limb(b-d*.02,c,.0098,.009)); A(skin,limb(c,t,.009,.0075))
        b=J[h]+d*.03+w*.04; A(skin,limb(b,b+d*.045+w*.022,.011,.009))
    for hp,k,f in(('lp','lk','lf'),('rp','rk','rf')):
        A(leg,limb(J[hp],J[k],.092,.066)); A(leg,ell(J[k],(.068,.068,.068))); A(leg,limb(J[k],J[f],.066,.056)); t=V3(J[f+'t']).normalized(); m_=skin if barefoot and f=='rf' else 'boot'; A(m_,limb(J[k].lerp(J[f],.80),J[f],.044 if m_==skin else .053,.042)); A(m_,ell(J[f]+t*.075,(.047,.042,.130),t)); A(m_,ell(J[f]-t*.01,(.040,.040,.048),t))
    if long:                                        # a coat reaches over the thighs
        for hp,k in(('lp','lk'),('rp','rk')): A(coat,limb(J['hip'].lerp(J[hp],.5),J[hp].lerp(J[k],.55),.135,.115))
    for a,b,n,z in grown:
        c_=[(r.random(),r.uniform(-1,1)) for _ in range(3)]                 # swellings: they grow out of the flesh in patches, low and uneven, with a few raised ones
        for i in range(n*4):
            t,o=c_[i%3]; t=min(1,max(0,t+r.gauss(0,.13))); s=r.uniform(.012,.026)*(1.5 if r.random()<.14 else 1); p=J[a].lerp(J[b],t)+V3((r.uniform(-.5,.5)*z,o*z*.35+r.uniform(-.4,.4)*z,z*r.uniform(.42,.66))); A('growth',ell(p,(s*r.uniform(1.,1.7),s*r.uniform(1.,1.7),s*r.uniform(.6,1.)),(r.uniform(-.5,.5),r.uniform(-.5,.5),1),10,7))
    return P
PRONE=dict(hip=(0,0,.12),chest=(.36,.03,.135),neck=(.565,.05,.125),head=(.63,.07,.10),face=(.05,.95,-.25),ls=(.50,.215,.11),rs=(.52,-.145,.12),le=(.62,.47,.07),lh=(.83,.40,.035),re=(.74,-.26,.075),rh=(.99,-.20,.035),lp=(-.05,.095,.105),rp=(-.05,-.095,.105),lk=(-.44,.20,.075),lf=(-.84,.14,.06),lft=(-.6,.7,-.25),rk=(-.36,-.27,.085),rf=(-.70,-.10,.06),rft=(-.75,-.5,-.2))
SIDE=dict(hip=(0,0,.165),chest=(.37,.05,.175),neck=(.57,.10,.165),head=(.63,.13,.13),face=(.35,.85,-.35),ls=(.50,.12,.055),rs=(.52,.06,.30),le=(.44,.38,.05),lh=(.62,.52,.04),re=(.36,.27,.22),rh=(.42,.47,.075),lp=(-.03,.02,.09),rp=(-.03,.0,.25),lk=(.10,.42,.075),lf=(-.26,.55,.065),lft=(.35,.9,-.1),rk=(.02,.38,.20),rf=(-.33,.40,.12),rft=(.35,.9,-.25))
SIT=dict(hip=(0,0,.13),chest=(-.10,.0,.48),neck=(-.06,.02,.68),head=(.0,.035,.735),face=(.86,.25,-.60),ls=(-.09,.18,.62),rs=(-.07,-.18,.60),le=(-.02,.29,.35),lh=(.18,.33,.12),re=(.06,-.29,.34),rh=(.17,-.12,.17),lp=(.05,.09,.13),rp=(.05,-.09,.13),lk=(.46,.17,.15),lf=(.87,.21,.07),lft=(.35,.35,.9),rk=(.36,-.17,.44),rf=(.50,-.21,.07),rft=(1,-.1,.05))
BACK=dict(hip=(0,0,.12),chest=(.37,0,.14),neck=(.57,.0,.13),head=(.64,.0,.12),face=(0,.25,1),ls=(.50,.18,.13),rs=(.50,-.18,.13),le=(.28,.30,.09),lh=(.06,.26,.06),re=(.26,-.30,.09),rh=(.10,-.16,.24),lp=(-.05,.095,.12),rp=(-.05,-.095,.12),lk=(-.45,.13,.12),lf=(-.86,.16,.07),lft=(0,.35,1),rk=(-.44,-.14,.13),rf=(-.85,-.19,.07),rft=(-.1,-.4,1))
def one(n):
    clear()
    if n=='VictimProne': save(n,[melt(figure(PRONE,'cloth_a','cloth_b',3,True,(('neck','chest',12,.17),('rs','re',9,.09),('head','head',4,.10))),.0105,4,1.,2.,15000)])
    if n=='VictimSide': save(n,[melt(figure(SIDE,'cloth_b','cloth_a',5,False,(('chest','hip',11,.24),('neck','head',7,.12),('rs','re',5,.10)),barefoot=True),.0105,4,1.,7.,15000)])
    if n=='VictimSit': save(n,[melt(figure(SIT,'cloth_c','cloth_b',8,True,(('ls','le',10,.09),('neck','chest',8,.12))),.0105,4,1.,4.,15000)])
    if n=='VictimBurnt': save(n,[melt([(('charred' if m!='growth' else 'charred'),v,f) for m,v,f in figure({**SIDE,'lh':(.70,.34,.10),'rh':(.62,.40,.22)},'cloth_a','cloth_a',11,False,(('chest','hip',12,.24),))],.0115,5,.6,9.,12000)])
    if n=='VictimSheet':                                       # a cloth thrown over someone lying on their back; only the boots show
        P=figure(BACK,'cloth_a','cloth_b',13,True); V=[];F=[]
        for m,v,f in P: k=len(V); V+=v; F+=[tuple(i+k for i in q) for q in f]
        T=BVHTree.FromPolygons([tuple(x) for x in V],F); nx,ny=150,78; x0,x1,y0,y1=-.80,.98,-.56,.54; H=np.zeros((ny,nx))
        for j in range(ny):
            for i in range(nx): h=T.ray_cast(V3((x0+(x1-x0)*i/(nx-1),y0+(y1-y0)*j/(ny-1),2)),V3((0,0,-1))); H[j,i]=h[0].z if h[0] is not None else 0
        st=(x1-x0)/(nx-1); B=H+.008
        for _ in range(60):                                    # cloth hangs in a slope from the high places
            Q=B.copy()
            for s,ax in((1,0),(-1,0),(1,1),(-1,1)): R=np.roll(B,s,ax); (R.__setitem__((slice(0,1) if s>0 else slice(-1,None),slice(None)),0) if ax==0 else R.__setitem__((slice(None),slice(0,1) if s>0 else slice(-1,None)),0)); Q=np.maximum(Q,R-st*1.15)
            B=Q
        for _ in range(3): B=(B+np.roll(B,1,0)+np.roll(B,-1,0)+np.roll(B,1,1)+np.roll(B,-1,1))/5
        W=[]
        for j in range(ny):
            for i in range(nx):
                x,y=x0+(x1-x0)*i/(nx-1),y0+(y1-y0)*j/(ny-1); e=min(i,nx-1-i,j,ny-1-j)/6; hang=max(0,1-B[j,i]/.10); f_=abs(noise.noise(V3((x*7+y*2,y*5,1))))*.05*hang+noise.noise(V3((x*13,y*13,4)))*.006+abs(noise.noise(V3((x*5-y*9,x*2,8))))*.018*(1-hang); wv=noise.noise(V3((x*3,y*3,9)))*.05*max(0,1-e); W.append((x+wv+(B[j,i]*.0),y+wv*.7,max(.006+.002*noise.noise(V3((x*30,y*30,0))),B[j,i]+f_*min(1,e)+.004)))
        o=obj(W,[(j*nx+i,j*nx+i+1,(j+1)*nx+i+1,(j+1)*nx+i) for j in range(ny-1) for i in range(nx-1)]); o.data.materials.append(bpy.data.materials.new('sheet')); [setattr(p,'use_smooth',True) for p in o.data.polygons]; d=o.modifiers.new('d','DECIMATE'); d.ratio=.42; a=finish(o,['sheet'],180); boots=[q for q in P if q[0]=='boot']; save(n,[a,melt(boots,.011,3,1.,1.,2200)])
    if n.startswith('Sack'):
        r=random.Random(ord(n[-1])); V=[];F=[]; nx,ny=15,11
        for s in(1,-1):
            for j in range(ny):
                for i in range(nx):
                    u,v=i/(nx-1)*2-1,j/(ny-1)*2-1; t=max(0,(1-abs(u)**3.2)*(1-abs(v)**2.6))**.45; sq=1-.10*abs(u)**2*(abs(v)>.7)-.05*abs(v)**2; q=V3((u*.285*sq,v*.175*(1-.12*abs(u)**4),s*t*.074)); q+=V3((0,0,noise.noise(V3((u*2.2+r.random()*0+ord(n[-1]),v*2.2,s)))*.016*t)); q+=V3((0,0,abs(noise.noise(V3((u*6+ord(n[-1]),v*3,s*3))))*-.010*t*(abs(u)>.4))); V.append(q)
        for k in range(2):
            for j in range(ny-1):
                for i in range(nx-1): a=k*nx*ny+j*nx+i; f=(a,a+1,a+nx+1,a+nx); F.append(f if k==0 else f[::-1])
        lo=min(v.z for v in V); o=obj([(v.x,v.y,v.z-lo) for v in V],F); o.data.materials.append(bpy.data.materials.new('sack')); [setattr(p,'use_smooth',True) for p in o.data.polygons]; w=o.modifiers.new('w','WELD'); w.merge_threshold=.0015; save(n,[finish(o,['sack'],120)])
for n in(('VictimProne','VictimSide','VictimSit','VictimBurnt','VictimSheet','SackA','SackB','SackC') if WHAT=='all' else WHAT.split(',')): one(n)
