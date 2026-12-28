"""Residential district: hill, old town houses, ruins, victims, the city in the valley. Metres; x = east, y = north, z up; z 0 = the
pavement before No. 14. Run: blender -b --factory-startup --python district_blocks.py -- <out dir for FBX and json> [render dir views samples]
Object names: COL_* is only a collider, *_C is drawn and is its own collider, everything else is only drawn."""
import bpy,sys,math,random,json,os,time
import numpy as np
from mathutils import Vector,Matrix,Euler,noise
ARG=sys.argv[sys.argv.index('--')+1:]; sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','PostArtifact'))
rnd=random.Random(7); rnd2=random.Random(3); bpy.ops.wm.read_factory_settings(use_empty=True); G={}; cur=['none']
SH=2.7; PL=.9
# ------------------------------------------------------------------ the ground
UP=1.45       # how much steeper the hill is than it was drawn first: the city has to show from the door of No. 14
PADS=[(131.8,44.9,148.2,56.2,-7.38,1.2),(43.9,41.9,84.1,53.5,-4.85*UP-.03,1.6)]        # ground levelled for the shop and the garages: x0 y0 x1 y1 height, width of the bank
PY=[(-5000,265),(-4200,225),(-3400,135),(-2700,35),(-2000,-58),(-1400,-94),(-320,-93),(-130,-66),(-60,-46),(-10,-27),(20,-11),(22,-6*UP),(36,-6*UP),(50,-4.6*UP),(64,-2.3*UP),(92,-1.4*UP),(104,0),(131,0),(150,4),(175,8),(260,26),(420,42),(1200,70)]
QY=[(-5000,265),(-4200,225),(-3400,135),(-2700,35),(-2000,-58),(-1400,-94),(-320,-93),(-130,-66),(-60,-46),(-10,-27),(20,-11),(22,-6*UP),(36,-6*UP),(106,0),(146,1.6),(175,6),(260,24),(420,42),(1200,70)]
CR=[(98,29.5,3.3,1.0),(52,83,2.7,.8),(157.5,84,2.7,.7),(110,97,2.0,.6)]                      # shell holes: x, y, radius, depth
def lin(T,y):
    for (a,p),(b,q) in zip(T,T[1:]):
        if y<=b: return p+(q-p)*max(0,(y-a)/(b-a))
    return T[-1][1]
def sm(a,b,v): t=min(1,max(0,(v-a)/(b-a))); return t*t*(3-2*t)
def seg(px,py,a,b):
    dx,dy=b[0]-a[0],b[1]-a[1]; t=min(1,max(0,((px-a[0])*dx+(py-a[1])*dy)/(dx*dx+dy*dy))); return math.hypot(px-a[0]-t*dx,py-a[1]-t*dy)
TR=((123,113.5),(134,105))
def g(x,y):
    t=sm(134,149,x); z=lin(PY,y)*(1-t)+lin(QY,y)*t; z-=12*sm(4,-140,x)+10*sm(192,330,x)*(1 if y<150 else 0)
    for x0,y0,x1,y1,h,w_ in PADS:
        q=max(x0-x,x-x1,y0-y,y-y1,0); z=h+(z-h)*sm(0,w_,q)
    for a,b,r,d in CR:
        q=math.hypot(x-a,y-b)/r
        if q<1: z-=d*(1-q*q)
        elif q<1.5: z+=.2*(1-(q-1)/.5)*(1 if q>1.02 else 0)
    q=seg(x,y,*TR); z-=1.5*(1-sm(.7,1.9,q)); d=max(abs(x-178.5)/9.5,abs(y-133)/8.5); z+=2.3*(1-sm(.62,1.1,d)); return z
# ------------------------------------------------------------------ pieces
def add(m,V,F,uv=None,uv2=None,col=None):
    """uv: a corner each, in metres (else projected on export). uv2 and col only for windows: half size; broken, seed, curtain, lamp"""
    v,f,x=G.setdefault(cur[0],([],[],{})); i=len(v); v+=[tuple(p) for p in V]; k=len(f); t=rnd2.random(); f+=[(m,tuple(i+k_ for k_ in q),t) for q in F]
    if uv: x[k]=(uv,uv2,col)
BF=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
def box(m,x0,y0,z0,x1,y1,z1,col=False):
    x0,x1=sorted((x0,x1)); y0,y1=sorted((y0,y1)); z0,z1=sorted((z0,z1)); V=[(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0),(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)]
    if m: add(m,V,BF)
    if col: solid(V,BF)
def solid(V,F): c=cur[0]; cur[0]='COL_'+c; add('col',V,F); cur[0]=c
def obox(m,c,s,r=(0,0,0),col=False):
    R=Euler(r).to_matrix(); c=Vector(c); h=Vector(s)/2; V=[c+R@Vector((a*h.x,b*h.y,d*h.z)) for a,b,d in((-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1))]
    if m: add(m,V,BF)
    if col: solid(V,BF)
def cyl(m,p,q,r0,r1=None,n=6,cap=True):
    r1=r0 if r1 is None else r1; p=Vector(p); q=Vector(q); d=(q-p).normalized(); u=d.orthogonal().normalized(); w=d.cross(u); V=[c+(u*math.cos(k*2*math.pi/n)+w*math.sin(k*2*math.pi/n))*r for c,r in((p,r0),(q,r1)) for k in range(n)]
    F=[(k,(k+1)%n,n+(k+1)%n,n+k) for k in range(n)]+([tuple(range(n))[::-1],tuple(range(n,2*n))] if cap else []); add(m,V,F)
def ball(m,c,r,s=(1,1,1),n=8,k=5):
    c=Vector(c); V=[]; F=[]
    for i in range(k+1):
        a=math.pi*i/k
        for j in range(n): b=2*math.pi*j/n; V.append(c+Vector((math.sin(a)*math.cos(b)*s[0],math.sin(a)*math.sin(b)*s[1],math.cos(a)*s[2]))*r)
    for i in range(k):
        for j in range(n): F.append((i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n))
    add(m,V,F)
def drape(m,x0,y0,x1,y1,off,st=1.):
    """a slab that follows the ground; its collider has sloping edges, the player's capsule does not climb steps"""
    nx=max(1,round((x1-x0)/st)); ny=max(1,round((y1-y0)/st)); X=[x0+(x1-x0)*i/nx for i in range(nx+1)]; Y=[y0+(y1-y0)*j/ny for j in range(ny+1)]; I=lambda i,j:j*(nx+1)+i
    V=[(x,y,g(x,y)+off) for y in Y for x in X]; F=[(I(i,j),I(i+1,j),I(i+1,j+1),I(i,j+1)) for j in range(ny) for i in range(nx)]
    ring=[I(i,0) for i in range(nx+1)]+[I(nx,j) for j in range(1,ny+1)]+[I(i,ny) for i in range(nx-1,-1,-1)]+[I(0,j) for j in range(ny-1,0,-1)]; n=len(V); k=len(ring); S=[(ring[i],n+i,n+(i+1)%k,ring[(i+1)%k]) for i in range(k)]
    add(m,V+[(V[i][0],V[i][1],V[i][2]-off-.12) for i in ring],F+S); cx,cy=(x0+x1)/2,(y0+y1)/2; e=off*2.6
    out=lambda p:(p[0]+(e if abs(p[0]-x1)<1e-6 else -e if abs(p[0]-x0)<1e-6 else 0),p[1]+(e if abs(p[1]-y1)<1e-6 else -e if abs(p[1]-y0)<1e-6 else 0))
    solid(V+[(*out(V[i]),g(*out(V[i]))-.04) for i in ring],F+S)
def strip(m,p,q,w,off):
    n=max(2,int(math.dist(p,q))); d=Vector((q[0]-p[0],q[1]-p[1])).normalized(); s=Vector((-d.y,d.x))*w/2; V=[]; F=[]
    for i in range(n+1):
        c=Vector(p).lerp(Vector(q),i/n)
        for k,z in((1.15,-.05),(1,off),(-1,off),(-1.15,-.05)): a=c+s*k; V.append((a.x,a.y,g(a.x,a.y)+z))
    for i in range(n):
        for k in range(3): F.append((i*4+k,i*4+k+1,i*4+k+5,i*4+k+4))
    F=[f[::-1] for f in F]; add(m,V,F) if off<.3 else None
def text(m,s,p,size,face='S',ext=.006):
    c=bpy.data.curves.new('t','FONT'); c.body=s; c.size=size; c.extrude=ext; c.align_x='CENTER'; c.align_y='CENTER'; c.resolution_u=2; o=bpy.data.objects.new('t',c); bpy.context.scene.collection.objects.link(o); me=o.to_mesh(); a={'S':0,'E':90,'N':180,'W':-90}[face]
    M=Matrix.Translation(p)@Matrix.Rotation(math.radians(a),4,'Z')@Matrix.Rotation(math.pi/2,4,'X'); add(m,[M@v.co for v in me.vertices],[tuple(q.vertices) for q in me.polygons]); o.to_mesh_clear(); bpy.data.objects.remove(o)
def sign(m,tm,s,p,size,face,w,h):
    x,y,z=p; d=.02; b=dict(S=(x-w/2,y,x+w/2,y+d),N=(x-w/2,y-d,x+w/2,y),E=(x-d,y-w/2,x,y+w/2),W=(x,y-w/2,x+d,y+w/2))[face]; box(m,b[0],b[1],z-h/2,b[2],b[3],z+h/2); text(tm,s,p,size,face)
RUBBLE_AT=[]
def rubble(x,y,rx,ry,n,s=1.,mats=('brick',),col=True,z=None): heap(x,y,rx,ry,.95*s,n,mats[0],True,z,col)
def fence(m,a,b,h,st=2.5,solidp=True,z=None):
    L=math.dist(a,b); n=max(1,round(L/st)); an=math.atan2(b[1]-a[1],b[0]-a[0])
    for i in range(n+1):
        t=i/n; x=a[0]+(b[0]-a[0])*t; y=a[1]+(b[1]-a[1])*t; box(m,x-.06,y-.06,g(x,y)-.3,x+.06,y+.06,g(x,y)+h+.04)
        if i<n:
            X=x+(b[0]-a[0])/n/2; Y=y+(b[1]-a[1])/n/2; Z=min(g(x,y),g(x+(b[0]-a[0])/n,y+(b[1]-a[1])/n)); l=L/n
            if solidp: obox(m,(X,Y,Z+h/2-.1),(l,.07,h+.2),(0,0,an))
            else:
                for k in(.12,h*.5,h-.05): obox(m,(X,Y,Z+k),(l,.04,.04),(0,0,an))
                for k in range(int(l/.16)): q=(k+.5)*.16/l; px=x+(b[0]-a[0])/n*q; py=y+(b[1]-a[1])/n*q; box(m,px-.008,py-.008,Z+.1,px+.008,py+.008,Z+h)
            obox(None,(X,Y,Z+1.2),(l,.12,max(h,2.3)+1.0),(0,0,an),True)
INNER=['wall_a','wall_b','wall_c','wall_d']
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_house.py'),encoding='utf-8').read())
def tree(k,h,n):
    cur[0]=k
    def go(p,d,l,r,n):
        q=p+d*l; cyl('bark',p,q,r,r*.7,5 if n>2 else 3,False)
        if n==0: return
        for i in range(3 if n<n0 else 2): e=(d+Vector((rnd.uniform(-1,1),rnd.uniform(-1,1),rnd.uniform(-.15,.7)))*.62).normalized(); go(q,e,l*rnd.uniform(.66,.86),r*.62,n-1)
    n0=n; go(Vector((0,0,-.2)),Vector((rnd.uniform(-.06,.06),rnd.uniform(-.06,.06),1)).normalized(),h*.27,h*.017,n)
# ------------------------------------------------------------------ people: stand-ins, to be sculpted later
def body(x,y,z,turn,pose,cloth='cloth_a',leg='cloth_b',grown=True):
    J=dict(prone=dict(hip=(0,0,.13),chest=(.48,.02,.16),head=(.80,.10,.12),lh=(.2,.52,.05),le=(.52,.42,.10),rh=(1.02,-.42,.05),re=(.72,-.34,.09),lk=(-.42,.16,.10),lf=(-.86,.12,.06),rk=(-.36,-.26,.10),rf=(-.70,-.52,.06)),
     side=dict(hip=(0,0,.17),chest=(.46,.06,.18),head=(.74,.20,.13),lh=(.30,.62,.06),le=(.52,.40,.12),rh=(.12,.44,.10),re=(.36,.30,.22),lk=(.10,.42,.13),lf=(-.28,.52,.07),rk=(-.02,.36,.24),rf=(-.38,.36,.16)),
     sit=dict(hip=(0,0,.14),chest=(-.10,0,.62),head=(-.02,.10,.90),lh=(.22,.36,.10),le=(.02,.36,.38),rh=(.30,-.26,.12),re=(.0,-.34,.40),lk=(.44,.16,.16),lf=(.88,.20,.07),rk=(.40,-.14,.42),rf=(.56,-.18,.06)))[pose]
    c,s=math.cos(turn),math.sin(turn); W={k:Vector((x+a*c-b*s,y+a*s+b*c,z+h)) for k,(a,b,h) in J.items()}; o=lambda a,b,t:W[a].lerp(W[b],t)
    cyl(cloth,W['hip'],W['chest'],.15,.17,8); ball(cloth,W['chest'],.175,(1,1,.85)); ball(leg,W['hip'],.16,(1,1,.85)); ball('skin',W['head'],.105,(1.1,.95,1)); ball('hair',W['head']+Vector((-.02*c,-.02*s,.025)),.108,(1,.95,.95)); cyl('skin',W['chest'],W['head'],.06,.055,6)
    for a,b in(('lh','le'),('rh','re')): cyl(cloth,o('chest',b,.3),W[b],.055,.048,6); cyl('skin',W[b],W[a],.042,.032,6); ball('skin',W[a],.05,(1.2,1,.6),6,4)
    for a,b in(('lf','lk'),('rf','rk')): cyl(leg,o('hip',b,.12),W[b],.085,.065,6); cyl(leg,W[b],W[a],.062,.045,6); ball('dark',W[a],.075,(1.3,.9,.8),6,4)
    if grown:
        for i in range(9): t=rnd.random(); p=o(*rnd.choice((('chest','head'),('hip','chest'),('chest','re'),('chest','le'))),t); ball('growth',p+Vector((rnd.uniform(-.09,.09),rnd.uniform(-.09,.09),rnd.uniform(.05,.12))),rnd.uniform(.035,.085),(1,1,.8),7,4)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_places.py'),encoding='utf-8').read())
