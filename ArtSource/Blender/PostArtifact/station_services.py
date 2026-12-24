"""Memory Station: every pipe, duct, cable tray and conduit outside the electrical gallery, with its supports.
   blender -b --factory-startup --python station_services.py -- <root> [--check | --part N]
Written in three parts that can run side by side (services.sh starts them): Models/Sta_Services1..3.fbx. Part 1 also writes station_runs.txt (beside this file).
station_runs.txt is what the Unity builder reads:   P part x y z yaw gi far      a piece and its place (Unity axes)
                                                    S x0 x1 y0 y1 z0 z1          a collider
                                                    C x0 y0 z0 x1 y1 z1 r        a thick run, so that no light probe ends up inside it
Straight trays and ducts are repeated modules. Everything else is modelled in place (x = Unity x, y = Unity z).
Water: leak -> channel -> outlet into the sump -> three pumps -> header -> north wall.  Process water: west wall -> two tanks -> north wall.
Power: transformers -> cabinets -> trays -> pump panel, fans, door locks.               Air: plant -> two ducts -> one branch into every locked section."""
import sys,os,math,random,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy; from mathutils import Vector as V
from mathutils.geometry import intersect_line_line
import station_parts as S; from stkit import *
OUT=S.OUT; HERE=os.path.dirname(os.path.abspath(__file__)); t0=time.time(); PI=math.pi; Z=V((0,0,1))
PIECES={}; PLACE=[]; SOLID=[]; CAPS=[]; BOXES=[]      # BOXES and CAPS feed the clash check
ROD=(.0065,.0065); PUMPS=(32.7,35.1,37.5); PZ=289.2; PB=-1.7; AX=.47     # pump x, z, pit floor, height of the shaft
def piece(name,fn,lod=True):
    if name not in PIECES: PIECES[name]=(fn,lod)
    return name
MAPPED=('Corr_Water','Corr_Return','Corr_Old','Header','Rise','Suck','Process','Tap','Drain1','Drain2','Hall_S_','Hall_N_','Duct_','Crane_Rail')      # long runs: baked light. The rest takes its light from probes
mapped=lambda n:n.startswith(MAPPED)
def put(name,x,y,z,yaw=0.,gi='P',far=.14): PLACE.append((name,x,z,y,yaw,'M' if mapped(name) else gi,far,.5 if name.startswith('Crane') else 1.5 if 'Conduits' in name else 1.))
def world(name,fn,far=.16,lod=True): put(piece(name,fn,lod),0,0,0,0,'P',far)
def solid(x0,x1,y0,y1,z0,z1): SOLID.append((x0,x1,z0,z1,y0,y1))      # arguments in Blender axes, stored in Unity axes
def cap(group,a,b,r): CAPS.append((group,V(a),V(b),r))
def aabb(group,x0,x1,y0,y1,z0,z1): BOXES.append((group,x0,x1,y0,y1,z0,z1))
def seg(r,l): return (8 if r<.03 else 10 if r<.08 else 14) if l else (12 if r<.03 else 20 if r<.08 else 28 if r<.2 else 48)
# ------------------------------------------------------------------------------------------------ fittings
def ring(m,p,d,r0,r1,w,mat,n=None,b=.002):
    n=n or seg(r1,m.lod); m.lathe([(r0,-w/2),(r1,-w/2),(r1,w/2),(r0,w/2)] if m.lod or b<=0 else [(r0,-w/2),(r1-b,-w/2),(r1,-w/2+b),(r1,w/2-b),(r1-b,w/2),(r0,w/2)],p,d,mat,n if not m.lod else n*2)
def round_(m,d): d=unit(d); u=d.orthogonal().normalized(); return u,d.cross(u)
def flange(m,p,d,r,mat):
    """a bolted pair with its gasket"""
    p,d=V(p),unit(d); R=r*1.42+.028; t=.012+r*.05
    if m.lod: ring(m,p,d,r,R,2*t+.004,mat); return
    for s in (-1,1): ring(m,p+d*s*(t/2+.002),d,r,R,t,mat); ring(m,p+d*s*(t+.002+r*.16),d,r,r*1.10+.004,r*.32,mat,b=.003)
    ring(m,p,d,r,R-.008,.004,'black',b=0); u,w=round_(m,d); n=12 if r>.12 else 8 if r>.05 else 4; c=(r+.010+R)/2+.002
    for i in range(n):
        a=2*PI*(i+.5)/n; q=u*math.cos(a)+w*math.sin(a)
        for s in (-1,1): m.bolt(p+q*c+d*s*(t+.002),d*s,.0075+r*.018,.008+r*.02,'steelw',False)
def blind(m,p,d,r,mat):
    """the closed end of a pipe that comes from d: welding neck, flange, gasket, and a solid plate bolted over it"""
    p,d=V(p),unit(d); R=r*1.42+.028; t=.012+r*.05; n=seg(R,0) if not m.lod else 28
    if m.lod: m.lathe([(r,2*t),(R,2*t),(R,0),(0,0)][::-1],p,d,mat,n); return
    ring(m,p+d*(t*1.5+.004),d,r,R,t,mat); ring(m,p+d*(2*t+.004+r*.16),d,r,r*1.10+.004,r*.32,mat,b=.003); ring(m,p+d*(t+.002),d,r,R-.008,.004,'black',b=0)
    m.lathe([(0,0),(R*.52,0),(R*.54,.002),(R-.002,.002),(R,.004),(R,t),(r,t)],p,d,mat,n); u,w=round_(m,d); k=12 if r>.12 else 8 if r>.05 else 4; c=(r+.010+R)/2+.002
    for i in range(k):
        a=2*PI*(i+.5)/k; q=u*math.cos(a)+w*math.sin(a); m.bolt(p+q*c+d*.002,-d,.0075+r*.018,.008+r*.02,'steelw',False); m.bolt(p+q*c+d*(2*t+.004),d,.0075+r*.018,.008+r*.02,'steelw',False)
def weld(m,p,d,r):
    if not m.lod: ring(m,p,d,r-.001,r+.0035,.009,'steelw',b=.003)
def sleeve(m,p,n,r,mat='mortar'):
    """where a pipe enters a wall or floor: mortar plug and a bolted steel collar. p on the wall, n out of the wall"""
    p,n=V(p),unit(n); m.lathe([(r+.050,0),(r+.046,.009),(r+.004,.014),(r-.001,.014)],p,n,mat,seg(r+.05,m.lod)*(2 if m.lod else 1)); m.lathe([(r+.085,0),(r+.085,.006),(r+.050,.006)],p,n,'steelw',seg(r+.05,m.lod)*(2 if m.lod else 1))
    if not m.lod: u,w=round_(m,n); [m.bolt(p+(u*math.cos(a)+w*math.sin(a))*(r+.068)+n*.006,n,.006,.006,'steelw') for a in (PI/4,3*PI/4,5*PI/4,7*PI/4)]
def saddle(m,c,d,n,R,r,mat,w=.007):
    """bead where a branch of radius r leaves a run of radius R: c on the run's axis, d along the run, n along the branch"""
    if m.lod: return
    c,d,n=V(c),unit(d),unit(n); t=d.cross(n); k=36; P=[]
    for i in range(k+3): a=2*PI*i/k; s=math.sin(a)*(r+w*.4); P.append(c+d*math.cos(a)*(r+w*.4)+t*s+n*math.sqrt(max(0,R*R-s*s)))
    m.tube(P,w,mat,6)
def wheel(m,p,ax,R,mat='pred'):
    p,ax=V(p),unit(ax); u,w=round_(m,ax); k=24 if not m.lod else 12; g=R*.085; j=8 if not m.lod else 4; m.part()
    def c(i,q): a=2*PI*i/k; o=u*math.cos(a)+w*math.sin(a); b=2*PI*q/j; nn=o*math.cos(b)+ax*math.sin(b); return p+o*R+nn*g,nn
    for i in range(k):
        for q in range(j): A=[c(i,q),c(i+1,q),c(i+1,q+1),c(i,q+1)]; m.poly([a[0] for a in A],[a[1] for a in A],[(i*.02,q*.01),(i*.02+.02,q*.01),(i*.02+.02,q*.01+.01),(i*.02,q*.01+.01)],mat)
    m.lathe([(0,-g*1.6),(R*.24,-g*1.6),(R*.24,g*1.6),(0,g*1.6)],p,ax,mat,12)
    for i in range(5): a=2*PI*i/5+.3; o=u*math.cos(a)+w*math.sin(a); m.cyl(p+o*R*.2,p+o*R*.97,g*.72,mat,8 if not m.lod else 5,0,(0,0))
def valve(m,p,d,up,r,mat):
    """gate valve: two flanges, body, bonnet, yoke, handwheel"""
    p,d,up=V(p),unit(d),unit(up); h=r*2.15
    for s in (-1,1): flange(m,p+d*s*(h+.012+r*.05),d,r,mat)
    n=seg(r*1.4,m.lod)*(2 if m.lod else 1); m.lathe([(r*1.02,-h),(r*1.10,-h*.72),(r*1.42,-h*.38),(r*1.48,0),(r*1.42,h*.38),(r*1.10,h*.72),(r*1.02,h)],p,d,mat,n)
    m.lathe([(r*.92,r*.9),(r*.86,r*1.75),(r*1.22,r*1.78),(r*1.22,r*2.02),(r*.80,r*2.05),(r*.52,r*2.5),(r*.34,r*2.62),(r*.30,r*3.1),(0,r*3.1)],p,up,mat,n)
    if not m.lod: u,w=round_(m,up); [m.bolt(p+up*r*2.02+(u*math.cos(a)+w*math.sin(a))*r*1.04,up,.0055+r*.012,.006+r*.01,'steelw',False) for a in [2*PI*i/6 for i in range(6)]]
    m.cyl(p+up*r*3.0,p+up*r*4.35,r*.12,'steel',10); wheel(m,p+up*r*4.08,up,max(.062,r*1.65)); cap('valve',p,p+up*r*4.2,r*.5)
def checkvalve(m,p,d,r,mat,side):
    p,d,side=V(p),unit(d),unit(side); h=r*1.7
    for s in (-1,1): flange(m,p+d*s*(h+.012+r*.05),d,r,mat)
    n=seg(r*1.4,m.lod)*(2 if m.lod else 1); m.lathe([(r*1.02,-h),(r*1.36,-h*.45),(r*1.40,h*.35),(r*1.02,h)],p,d,mat,n); m.lathe([(r*.85,r*.9),(r*.85,r*1.55),(r*1.05,r*1.58),(r*1.05,r*1.78),(0,r*1.82)],p,side,mat,n)
def band(m,p,d,r,top,mat='steel',w=.036):
    """two-part clamp on two threaded rods up to the ceiling"""
    p,d=V(p),unit(d); s=V((-d.y,d.x,0)).normalized(); ring(m,p,d,r+.0008,r+.0055,w,mat,b=.001)
    for k in (-1,1):
        q=p+s*k*(r+.024); m.rod(q+V((0,0,-.03)),V((q.x,q.y,top(q) if callable(top) else top)),ROD[m.lod])
        if not m.lod:
            a=[p+s*k*(r+.003)+d*(-w/2),p+s*k*(r+.046)+d*(w/2)]; m.box(a[0].x,a[1].x,a[0].y,a[1].y,p.z-.005,p.z+.005,mat,.001); m.bolt(q+V((0,0,-.005)),-Z,.009,.008); m.bolt(q+V((0,0,.005)),Z,.009,.008)
def chan(m,p0,p1,up,w=.041,mat='galv'):
    """slotted strut channel from p0 to p1; its open side looks towards `up`, its closed back lies on the line"""
    t=.0025; pr=[(-w/2,0),(w/2,0),(w/2,w),(w/2-.009,w),(w/2-.009,w-t),(w/2-t,w-t),(w/2-t,t),(-w/2+t,t),(-w/2+t,w-t),(-w/2+.009,w-t),(-w/2+.009,w),(-w/2,w)]
    if m.lod: pr=[(-w/2,0),(w/2,0),(w/2,w),(-w/2,w)]
    m.extr(pr,p0,p1,up,mat)
def ubolt(m,p,d,r,rest):
    """U-bolt over a pipe (axis d, horizontal) that lies on a strut whose top is at height `rest`"""
    if m.lod: return
    p,d=V(p),unit(d); s=V((-d.y,d.x,0)).normalized(); q=r+.0055; P=[p-s*q+V((0,0,rest-p.z-.03)),p-s*q]+[p+s*(-q*math.cos(a))+Z*q*math.sin(a) for a in [PI*i/10 for i in range(1,10)]]+[p+s*q,p+s*q+V((0,0,rest-p.z-.03))]; m.tube(P,.005,'steel',7)
    for k in (-1,1): m.bolt(p+s*k*q+V((0,0,rest-p.z+.001)),Z,.009,.007,'steel')
# ------------------------------------------------------------------------------------------------ runs
def bend(a,b,c,R,n):
    u,w=(V(a)-V(b)).normalized(),(V(c)-V(b)).normalized(); k=V(b)+(u+w)*R; return [k-w*R*math.cos(t)-u*R*math.sin(t) for t in [PI/2*i/n for i in range(n+1)]]
def sub(P,cum,a,b):
    def at(s):
        for i in range(len(P)-1):
            if s<=cum[i+1]+1e-6: return P[i]+(P[i+1]-P[i]).normalized()*(s-cum[i])
        return P[-1].copy()
    return [at(a)]+[P[i] for i in range(1,len(P)-1) if a+1e-6<cum[i]<b-1e-6]+[at(b)]
def pipe(name,pts,r,mat,every=2.7,R=None,hang=(),top=None,ends=(None,None),fl=True,group=None,extra=None,far=.34):
    """a pipe along square corners, cut into pieces at its flanges. hang: (x, y) places of its clamps; ends: 'wall' = sleeve, 'blind' = blank flange. extra(m, i, a, b): more on piece i"""
    P=[V(p) for p in pts]; R=R or r*3; cum=[0.]; group=group or name
    for a,b in zip(P,P[1:]): cum.append(cum[-1]+(b-a).length); cap(group,a,b,r)
    C=[0.]
    for i in range(len(P)-1):
        L0,L1=cum[i],cum[i+1]; a,b=L0+(R+.05 if i else 0),L1-(R+.05 if i<len(P)-2 else 0); n=max(1,math.ceil((L1-L0)/every-.05)); q=[L0+(L1-L0)*k/n for k in range(1,n)]
        if i<len(P)-2 and L1-L0>.9: q.append(b-r*.3)
        for v in q:
            if v-C[-1]>.45 and a-1e-6<=v<=b+1e-6: C.append(v)
    if cum[-1]-C[-1]<.35 and len(C)>1: C.pop()
    C.append(cum[-1]); H=[V((x,y,0)) for x,y in hang]; done=set()
    for k,(a,b) in enumerate(zip(C,C[1:])):
        Q=sub(P,cum,a,b); mine=[]
        for j,h in enumerate(H):
            for p,q in zip(Q,Q[1:]):
                d=(q-p).normalized();
                if j in done or abs(d.z)>.5: continue
                t=(V((h.x,h.y,p.z))-p).dot(d);
                if -1e-6<=t<(q-p).length and (p+d*t-V((h.x,h.y,p.z))).length<.02:
                    c=p+d*t; mine.append((c,d)); done.add(j); s_=V((-d.y,d.x,0)); [cap(group,c+s_*e*(r+.024),V((*(c+s_*e*(r+.024)).xy,top(c+s_*e*(r+.024)) if callable(top) else top)),.005) for e in (-1,1)]
        def make(l,Q=Q,a=a,k=k,mine=mine,last=(k==len(C)-2)):
            m=Mod(f'{name}_{k}',l); path=[Q[0]]
            for i in range(1,len(Q)-1): path+=bend(Q[i-1],Q[i],Q[i+1],R,3 if l else 9)
            path.append(Q[-1]); m.tube(path,r,mat,seg(r,l) if not l else seg(r,l)*2,u0=a,tone=.42+.16*((k*37)%5)/4); m.tone=.5
            for i in range(1,len(Q)-1): u,w=(Q[i-1]-Q[i]).normalized(),(Q[i+1]-Q[i]).normalized(); weld(m,Q[i]+u*R,u,r); weld(m,Q[i]+w*R,w,r)
            d0,d1=(Q[1]-Q[0]).normalized(),(Q[-1]-Q[-2]).normalized()
            if k==0 and ends[0]=='wall': sleeve(m,Q[0],d0,r)
            if k==0 and ends[0]=='blind': blind(m,Q[0],d0,r,mat)
            if last and ends[1]=='wall': sleeve(m,Q[-1],-d1,r)
            if not last and fl: flange(m,Q[-1],d1,r,mat)
            for p,d in mine: band(m,p,d,r,top)
            if extra: extra(m,k,V(Q[0]),V(Q[-1]),Q)
            return m
        world(f'{name}_{k}',make,far)
    if len(done)<len(H): print('  hanger not on',name,[tuple(h) for j,h in enumerate(H) if j not in done])
def yaw_of(d): return -math.degrees(math.atan2(d.y,d.x))
def ductmod(r,L,hz,at=.5):
    """straight spiral duct along x with one joint collar and one hanger"""
    n='Duct_%d_%d_%d_%d'%(round(r*100),round(L*1000),round(hz*100),round(at*100))
    def f(l):
        m=Mod(n,l); s=20 if l else 56; m.cyl((0,0,0),(L,0,0),r,'duct',s,0,(0,0)); collar(m,(L,0,0),(1,0,0),r)
        if hz: band(m,(L*at,0,0),(1,0,0),r,hz,w=.03)
        return m
    return piece(n,f)
def collar(m,p,d,r):
    s=20 if m.lod else 56
    if m.lod: m.lathe([(r,-.05),(r+.010,-.05),(r+.010,.05),(r,.05)],p,d,'galv',s); return
    m.lathe([(r+.001,-.055),(r+.007,-.052),(r+.007,-.012),(r+.016,-.008),(r+.016,.008),(r+.007,.012),(r+.007,.052),(r+.001,.055)],p,d,'galv',s); u,w=round_(m,d); d=unit(d)
    for i in range(10): a=2*PI*i/10; o=u*math.cos(a)+w*math.sin(a); m.bolt(V(p)+d*-.032+o*(r+.007),o,.005,.004,washer=False)
def ducts(group,p,q,r,n,top,at=.5):
    """n equal modules from p to q (level)"""
    p,q=V(p),V(q); d=(q-p).normalized(); L=(q-p).length/n; cap(group,p,q,r)
    for i in range(n):
        a=p+d*L*i; h=top(a+d*L*at) if callable(top) else top; put(ductmod(r,L,h-p.z,at),a.x,a.y,a.z,yaw_of(d),'P',.24); s=V((-d.y,d.x,0)); [cap(group,a+d*L*at+s*e*(r+.024),V((*(a+d*L*at+s*e*(r+.024)).xy,h)),.005) for e in (-1,1)]
def gores(m,a,b,c,r,R,n=5):
    """segmented duct elbow with a raised seam between the segments"""
    P=bend(a,b,c,R,n if not m.lod else 3); s=20 if m.lod else 48; u,w=(V(a)-V(b)).normalized(),(V(c)-V(b)).normalized(); ax=u.cross(w).normalized(); k=len(P)-1; m.part(); l=0.; m.chart()
    T=[(w*math.sin(PI/2*i/k)-u*math.cos(PI/2*i/k)) for i in range(k+1)]; ringpt=lambda i,j:(lambda o:(P[i]+o*r,o))(ax*math.cos(2*PI*j/s)+ax.cross(T[i])*math.sin(2*PI*j/s))
    for i in range(k):
        ch=(P[i+1]-P[i]).normalized(); d=(P[i+1]-P[i]).length; m.part()
        for j in range(s):
            A=[ringpt(i,j),ringpt(i,j+1),ringpt(i+1,j+1),ringpt(i+1,j)]; N=[(q[1]-ch*q[1].dot(ch)).normalized() for q in A]; m.poly([q[0] for q in A],N,[(l,2*PI*j/s*r),(l,2*PI*(j+1)/s*r),(l+d,2*PI*(j+1)/s*r),(l+d,2*PI*j/s*r)],'ductp')
        l+=d
    m.chart(False)
    if not m.lod:
        for i in range(k+1): ring(m,P[i],T[i],r-.001,r+.006,.010,'ductp',48,.003)
def plenum(m,x0,x1,y0,y1,z0,z1):
    """sheet-metal box between a unit and its duct: folded corners, flange at the foot"""
    m.box(x0,x1,y0,y1,z0,z1,'ductp',.004,'-z'); m.box(x0-.03,x1+.03,y0-.03,y1+.03,z0,z0+.005,'galv',.001,'-z')
    if m.lod: return
    for x in (x0,x1):
        for y in (y0,y1): m.box(x-.012,x+.012,y-.012,y+.012,z0+.005,z1+.001,'galv',.002,'-z')
    for i in range(6): x=x0+(x1-x0)*(i+.5)/6; [m.bolt((x,y,z0+.005),Z,.006,.005) for y in (y0-.015,y1+.015)]
def trapeze(m,x,w,tops):
    S.strut(m,x,x,-w/2-.075,w/2+.075,-.041)
    for s,top in zip((-1,1),tops):
        q=s*(w/2+.045); m.rod((x,q,-.075),(x,q,top),ROD[m.lod])
        if not m.lod: [(m.box(x-.02,x+.02,q-.02,q+.02,*sorted((zz,zz+n*.004)),'steel',0),m.lathe([(.0095,.004),(.0095,.012),(.0075,.0135),(.005,.0135)],(x,q,zz),(0,0,n),'steel',6,True)) for zz,n in ((-.041,-1),(0.,1))]
def traymod(tag,w,sp,seed,L,tops):
    """tops: how far above the tray its two rods end (None = this piece is carried by what it lies on)"""
    n='TrayX_%s_%d_%d'%(tag,round(L*1000),seed)+('_%d_%d'%tuple(round(t*100) for t in tops) if tops else '_free')
    def f(l): m=Mod(n,l); traybody(m,w,L,sp,seed); tops and trapeze(m,L/2,w,tops); return m
    return piece(n,f)
def traybody(m,w,L,sp,seed,splice=True):
    h=.075; l=m.lod
    for s in (-1,1):
        y=s*w/2; t=.002; pr=[(0,0),(-s*.022,0),(-s*.022,t),(-s*t,t),(-s*t,h-t),(-s*.014,h-t),(-s*.014,h),(0,h)] if not l else [(0,0),(-s*.012,0),(-s*.012,h),(0,h)]
        m.extr([(-a,b) for a,b in pr],(0,y,0),(L,y,0),Z,'galv',(0,0))
        if not l and splice: m.box(L-.10,L+.10,*sorted((y+s*.0005,y+s*.0035)),.012,h-.012,'galv',.001); [m.bolt((L+q,y+s*.0035,.0375),(0,s,0),.0055,.005) for q in (-.075,-.03,.03,.075)]
    n=max(1,round(L/.275))
    for i in range(n): x=L*(i+.5)/n; m.box(x-.0165,x+.0165,-w/2+.003,w/2-.003,.008,.022,'galv',0,'-y+y')
    S.cables(m,w,.0235,sp,seed,L)
def trayrun(tag,pts,w,sp,top,n,Rin=.3,seeds=(1,2),free=()):
    """ladder tray along square corners; n = modules per straight. The cables keep their places in the bundle all the way"""
    P=[V(p) for p in pts]; Rc=w/2+Rin
    for i,(a,b) in enumerate(zip(P,P[1:])):
        d=(b-a).normalized(); a,b=a+d*(Rc if i else 0),b-d*(Rc if i<len(P)-2 else 0); L=(b-a).length/n[i]; lo=[min(a[k],b[k])-(w/2 if abs(d[k])<.5 else 0) for k in (0,1)]; hi=[max(a[k],b[k])+(w/2 if abs(d[k])<.5 else 0) for k in (0,1)]; aabb('tray_'+tag,lo[0],hi[0],lo[1],hi[1],a.z,a.z+.10)
        for j in range(n[i]):
            q=a+d*L*j; s=V((-d.y,d.x,0)); c=q+d*L/2; R_=[c+s*e*(w/2+.045) for e in (-1,1)]; tp=None if (i,j) in free else [(top(r) if callable(top) else top)-a.z for r in R_]
            put(traymod(tag,w,sp,seeds[j%len(seeds)],L,tp),q.x,q.y,q.z,yaw_of(d),'P',.28)
            if not tp: continue
            for r,t in zip(R_,tp): cap('tray_'+tag,r+V((0,0,-.075)),V((r.x,r.y,a.z+t)),.005)
            cap('tray_'+tag,c-s*(w/2+.075)+V((0,0,-.02)),c+s*(w/2+.075)+V((0,0,-.02)),.021)
        if i<len(P)-2:
            A,B,C=P[i],P[i+1],P[i+2]
            def f(l,A=A,B=B,C=C,i=i):
                m=Mod(f'TrayBend_{tag}_{i}',l); u,v=(A-B).normalized(),(C-B).normalized(); K=B+(u+v)*Rc; k=4 if l else 12; din=-u; left=V((-din.y,din.x,0)); sg=1 if v.dot(left)>0 else -1
                at=lambda t,rad,z:K-v*rad*math.cos(t)-u*rad*math.sin(t)+V((0,0,z))
                for s in (-1,1):
                    rad=Rc+s*w/2; m.part()
                    for j in range(k):
                        t0_,t1=PI/2*j/k,PI/2*(j+1)/k
                        for q,nn in ((rad,1),(rad-s*.0022,-1)): N=[(at(t,1,0)-at(t,0,0)).normalized()*s*nn for t in (t0_,t1,t1,t0_)]; m.poly([at(t0_,q,0),at(t1,q,0),at(t1,q,.075),at(t0_,q,.075)],N,[(t0_*q,0),(t1*q,0),(t1*q,.075),(t0_*q,.075)],'galv')
                        for z,nz in ((0,-1),(.002,1),(.073,-1),(.075,1)):
                            wd=.022 if z<.05 else .014; m.poly([at(t0_,rad,z),at(t1,rad,z),at(t1,rad-s*wd,z),at(t0_,rad-s*wd,z)],[Z*nz]*4,[(t0_*rad,0),(t1*rad,0),(t1*rad,wd),(t0_*rad,wd)],'galv')
                for j in range(4): t=PI/2*(j+.5)/4; m.tube([at(t,Rc-w/2+.004,.015),at(t,Rc+w/2-.004,.015)],.011,'galv',4)
                r=random.Random(5)
                for off,lay,rad,c in sp: m.pal=(S.PAL[c]+.5)/8; q=Rc-sg*off; m.tube([at(PI/2*j/k,q,.0235+rad+lay) for j in range(k+1)],rad,'cable',8 if rad>.012 else 7,tone=.35+.3*r.random())
                m.pal=0.; return m
            world(f'TrayBend_{tag}_{i}',f,.10); aabb('tray_'+tag,*[v for k in (0,1) for v in (min(B[k],(B+((A-B).normalized()+(C-B).normalized())*Rc)[k])-w/2*0,max(B[k],(B+((A-B).normalized()+(C-B).normalized())*Rc)[k]))],B.z,B.z+.10)
def seal(name,x,y,z,yaw): put(name,x,y,z,yaw,'P',.1)
def newseal(name,w,h): piece(name,lambda l:S.seal(name,w,h),False); return name
def wire(m,pts,r,mat='cable',c='blk',n=7,sides=8): m.pal=(S.PAL[c]+.5)/8; m.tube(smooth(pts,2 if m.lod else n),r,mat,sides); m.pal=0.
def cond(m,pts,r,mat='galv',R=.07): m.tube(arc(pts,R,2 if m.lod else 6),r,mat,6 if m.lod else 10)
MIX=('blk','blk','gry','blk','org','blu','blk','gry','grn'); S4=S.spec(21,.42,MIX,.008,.018); S5=S.spec(22,.60,('blk','blk','gry','blk','org','blk','blu'),.010,.021)[:15]; S6=[(-.135,0.,.024,'blk'),(-.045,0.,.024,'blk'),(.045,0.,.024,'blk'),(.135,0.,.024,'blk')]; BEAMS=(25.2,30.6,36.,41.4)
def roof(p): return 5.75 if any(abs(p.x-x)<.24 for x in BEAMS) else 6.5
# ================================================================================================ 1  lock and service corridor
def corridor():
    X0,X1=26.,61.5; n=277.
    def bv(m,k,a,b,Q):
        if a.x<=51.2<b.x: valve(m,(51.2,n-.28,2.72),(1,0,0),(0,-1,.25),.11,'pblue')
    pipe('Corr_Water',[(X0,n-.28,2.72),(X1,n-.28,2.72)],.11,'pblue',2.96,ends=('wall','wall'),hang=((28.1,n-.28),),top=lambda p:3.24 if p.y>276.84 else 3.5,extra=bv)
    pipe('Corr_Return',[(X0,n-.58,3.0),(X1,n-.58,3.0)],.075,'pgreen',2.96,ends=('wall','wall'),hang=((28.1,n-.58),),top=lambda p:3.5)
    pipe('Corr_Old',[(31.,n,2.35),(31.,n-.30,2.35),(44.5,n-.30,2.35),(44.5,n-.30,1.2),(44.5,n,1.2)],.055,'rustp',2.7,ends=('wall','wall'))
    def bracket(old):
        def f(l):
            m=Mod('Corr_Bracket'+('_Old' if old else ''),l); chan(m,(0,-.041,2.17 if old else 2.44),(0,-.041,3.08),(0,1,0)); m.tone=.5
            for z,y,r,yy in ((2.61,-.46,.11,-.28),(2.925,-.71,.075,-.58))+(((2.295,-.42,.055,-.30),) if old else ()):
                chan(m,(0,-.041,z-.041),(0,y,z-.041),Z)
                if not l: m.box(-.0205,.0205,-.110,-.041,z-.110,z-.041,'galv',.001); m.bolt((0,-.041-.02,z-.075),(1,0,0),.009,.022)
                ubolt(m,(0,yy,z+r),(1,0,0),r,z)
            if not l: [m.bolt((0,-.043,z),(0,-1,0),.011,.010) for z in ((2.22,2.75,3.02) if old else (2.50,2.75,3.02))]
            return m
        return piece('Corr_Bracket'+('_Old' if old else ''),f)
    for x in (32.4,35.4,38.4,41.4,43.8): put(bracket(True),x,n,0,0,'P',.12)
    for x in (46.5,49.3,53.1,56.4,59.6): put(bracket(False),x,n,0,0,'P',.12)
    trayrun('C',[(X0,275.75,3.06),(X1,275.75,3.06)],.42,S4,lambda p:3.5 if p.x<54.6 else 3.6,(24,)); newseal('Seal_TrayC',.58,.24)
    seal('Seal_TrayC',X0,275.75,3.115,-90); seal('Seal_TrayC',X1,275.75,3.115,90)
    def loose(i):     # an old cable, clipped to the south wall and to every pilaster
        def f(l,i=i):
            m=Mod(f'Corr_Cable_{i}',l); a=27.+3*i; b=min(a+3,54.4); P=[(a,272.948,1.74),(a+.22,272.925,1.735),(a+.34,272.835,1.725),(a+1.0,272.822,1.655+.02*((i*7)%3)),(a+1.5,272.82,1.64),(a+2.1,272.822,1.67),(a+2.66,272.835,1.725),(a+2.78,272.925,1.735),(b,272.948,1.74)]; wire(m,P if i<9 else P[:4]+[(54.,272.82,1.70),(54.4,272.82,1.70)],.0095)
            if not l:
                for x,y in ((a+.0,272.92),(a+1.5,272.8)): m.box(x-.012,x+.012,y,y+.034,1.725 if x==a else 1.625,1.757 if x==a else 1.657,'galv',.002,'-y')
            return m
        world(f'Corr_Cable_{i}',f,.08)
    for i in range(9): loose(i)
    solid(30.2,X1,n-.72,n,2.2,3.2); solid(26,30.2,n-.72,n-.16,2.58,3.2)
# ================================================================================================ 2  pump hall
def hall():
    N,W,E=297.,22.,44.
    # ---- water: sump -> pumps -> header -> north wall
    pipe('Header',[(32.25,290.75,2.8),(42.6,290.75,2.8),(42.6,N,2.8)],.135,'pgreen',2.7,ends=('blind','wall'),hang=((34.1,290.75),(36.45,290.75),(39.,290.75),(41.75,290.75),(42.6,292.7),(42.6,295.5)),top=roof,extra=lambda m,k,a,b,Q:[saddle(m,(x+.15,290.75,2.8),(1,0,0),(0,0,-1),.135,.075,'pgreen') for x in PUMPS if a.x<x+.15<b.x and abs(a.y-290.75)<.01])
    for i,x in enumerate(PUMPS):
        px=x+.15; pz=PZ-.57
        def ex(m,k,a,b,Q,px=px,pz=pz):
            if k==0: flange(m,(px,pz,PB+AX+.50),Z,.075,'pgreen')
            if a.z<.05<b.z or a.z<.05 and k==0: checkvalve(m,(px,pz,-.10),Z,.075,'pgreen',(0,-1,0)); valve(m,(px,pz,.80),Z,(0,-1,0),.075,'pgreen')
        pipe(f'Rise{i+1}',[(px,pz,PB+AX+.49),(px,pz,1.32),(px,290.75,1.32),(px,290.75,2.70)],.075,'pgreen',2.4,extra=ex,group='Header')
        def su(m,k,a,b,Q,x=x):
            if k==0: flange(m,(x,PZ-.95,PB+AX),(0,1,0),.085,'pgreen')
            y=287.35
            if min(a.y,b.y)<y<=max(a.y,b.y):     # stand
                r=.085; z=PB+AX; m.box(x-.10,x+.10,y-.10,y+.10,PB,PB+.012,'steelw',.002,'-z'); m.cyl((x,y,PB+.012),(x,y,z-r-.03),.030,'beam',14,0,(0,0)); m.box(x-.075,x+.075,y-.03,y+.03,z-r-.034,z-r-.004,'beam',.003); ubolt(m,(x,y,z),(0,1,0),r,z-r-.004)
            for yy,nn in ((286.4,1),(286.2,-1)):
                if min(a.y,b.y)<yy<=max(a.y,b.y): sleeve(m,(x,yy,PB+AX),(0,nn,0),.085)
        pipe(f'Suck{i+1}',[(x,PZ-.95,PB+AX),(x,285.55,PB+AX),(x,285.55,-1.62)],.085,'pgreen',2.0,extra=su)
        solid(x-.09,x+.09,285.45,288.25,PB,PB+AX+.09); solid(px-.09,px+.09,pz-.09,pz+.09,PB+.9,1.42); solid(px-.08,px+.08,pz,290.84,1.23,1.41); solid(px-.09,px+.09,290.66,290.84,1.23,2.7)
    solid(42.45,42.75,291.,N,2.65,2.95)
    # a guard on the kerb behind the last suction pipe: the narrow corner between that pipe, its pump and the wall must not be entered
    def guard(l):
        m=Mod('Kerb_Guard',l)
        for x in (37.70,38.44):
            m.box(x-.05,x+.05,286.22,286.38,-1.05,-1.040,'beam',.002,'-z'); m.cyl((x,286.3,-1.04),(x,286.3,-.24),.021,'yellow',14,.004)
            if not l: [m.bolt((x+k*.032,286.3+k*.05,-1.04),Z,.006,.007) for k in (-1,1)]
        for z in (-.30,-.66): m.cyl((37.62,286.3,z),(38.48,286.3,z),.021,'yellow',14,.004)
        return m
    world('Kerb_Guard',guard); solid(37.6,38.5,286.26,286.34,-1.05,-.24)
    # ---- process water: west wall -> tanks -> north wall
    pipe('Process',[(W,291.9,3.55),(43.4,291.9,3.55),(43.4,N,3.55)],.16,'pblue',2.8,ends=('wall','wall'),hang=((23.4,291.9),(26.3,291.9),(29.3,291.9),(32.2,291.9),(35.,291.9),(37.9,291.9),(39.9,291.9),(42.2,291.9),(43.4,293.7),(43.4,295.9)),top=roof,extra=lambda m,k,a,b,Q:[saddle(m,(x,291.9,3.55),(1,0,0),(0,1,0),.16,.10,'pblue') for x in (28.5,36.6) if a.x<x<b.x])
    for i,(cx,x) in enumerate(((27.3,28.5),(35.4,36.6))):
        pipe(f'Tap{i+1}',[(x,294.55,2.80),(x,294.55,3.55),(x,292.04,3.55)],.10,'pblue',3.,R=.24,group='Process',extra=lambda m,k,a,b,Q,x=x:(flange(m,(x,294.55,2.98),Z,.10,'pblue') if k==0 else None,valve(m,(x,293.2,3.55),(0,1,0),Z,.10,'pblue') if min(a.y,b.y)<293.2<max(a.y,b.y) else None))
        d=cx-.6; pipe(f'Drain{i+1}',[(d,294.55,.66),(d,294.55,.38),(d,293.12,.38),(d,293.12,0)],.045,'pgreen',2.6,R=.10,ends=(None,'wall'),extra=lambda m,k,a,b,Q,d=d:valve(m,(d,293.62,.38),(0,1,0),(0,0,1),.045,'pgreen') if min(a.y,b.y)<293.62<max(a.y,b.y) else None); solid(d-.1,d+.1,293.0,293.43,0,.62)
    # ---- outlet of the corridor's channel into the sump
    def outlet(l): m=Mod('Drain_Outlet',l); p=V((30.2,284.,-1.0)); m.cyl(p,p+V((0,.16,0)),.080,'rustp',20,.0,(0,0)); m.lathe([(.080,.16),(.070,.16),(.070,.0)],p,(0,1,0),'rustp',20); m.lathe([(.070,.004),(0,.004)],p,(0,1,0),'void',16); sleeve(m,p,(0,1,0),.080); return m
    world('Drain_Outlet',outlet)
    # ---- floor gully between the tanks: their drains run into the slab, this takes what is spilt
    def gully(l):
        m=Mod('Floor_Gully',l); w=.19
        for x0,x1,y0,y1 in ((-w,w,-w,-w+.035),(-w,w,w-.035,w),(-w,-w+.035,-w+.035,w-.035),(w-.035,w,-w+.035,w-.035)): m.box(x0,x1,y0,y1,0,.007,'steelw',.002,'-z')
        m.quad((-w+.035,-w+.035,.0015),(w-.035,-w+.035,.0015),(w-.035,w-.035,.0015),(-w+.035,w-.035,.0015),'void'); m.quad((-w+.035,-w+.035,.0055),(w-.035,-w+.035,.0055),(w-.035,w-.035,.0055),(-w+.035,w-.035,.0055),'grate'); return m
    put(piece('Floor_Gully',gully,False),31.15,293.5,0)
    # ---- air: big duct
    D=.40; y,z=285.22,3.72; t=33.9; yb=280.35
    ducts('Air40',(E,y,z),(t+.7,y,z),D,6,roof,.42); ducts('Air40',(t-.7,y,z),(24.,y,z),D,6,roof)
    def tee(l,y=y,z=z): m=Mod('Duct_Tee',l); m.cyl((t+.7,y,z),(t-.7,y,z),D,'duct',20 if l else 56,0,(0,0)); m.cyl((t,y-D*.55,z),(t,y-.75,z),D-.01,'ductp',20 if l else 56,0,(0,0)); saddle(m,(t,y,z),(1,0,0),(0,-1,0),D,D-.012,'galv',.010); collar(m,(t-.7,y,z),(-1,0,0),D); collar(m,(t,y-.75,z),(0,-1,0),D-.01); return m
    world('Duct_Tee',tee,.12); cap('Air40',(t+.7,y,z),(t-.7,y,z),D); cap('Air40',(t,y,z),(t,y-.75,z),D); ducts('Air40',(t,y-.75,z),(t,yb+.6,z),D-.01,2,roof)
    def down(l,y=y,z=z): m=Mod('Duct_Down40',l); r=D-.01; gores(m,(t,yb+2,z),(t,yb,z),(t,yb,z-2),r,.6); m.cyl((t,yb,z-.6),(t,yb,2.95),r,'ductp',20 if l else 56,0,(0,0)); m.lathe([(r+.04,0),(r+.04,.006),(r+.002,.006)],(t,yb,2.95),Z,'galv',20 if l else 56); plenum(m,t-.7,t+.7,279.70,281.,2.55,2.95); return m
    world('Duct_Down40',down,.12); cap('Air40',(t,yb+.6,z),(t,yb,z),D); cap('Air40',(t,yb,z),(t,yb,2.95),D); aabb('Air40',t-.73,t+.73,279.67,281.03,2.55,2.95)
    def end(l,y=y,z=z): m=Mod('Duct_End',l); s=20 if l else 56; m.lathe([(D+.001,0),(D+.012,0),(D+.012,.03),(D-.01,.034),(0,.034)],(24.,y,z),(-1,0,0),'galv',s); [m.box(23.955,23.967,y-.24,y+.24,z+q-.004,z+q+.004,'ductp',0) for q in (-.12,0,.12)]; return m
    world('Duct_End',end)
    for x in (42.0,38.6,30.2,26.4): put('Duct_Grille',x,y+(.399 if x>40 or x<28 else -.399),z,180 if x>40 or x<28 else 0,'P',.1)
    # ---- air: the smaller duct climbs over everything and comes down on the other end of the plant
    r=.31; y,z=289.80,3.78; x=40.6; zz=4.75; R=.465; ducts('Air31',(E,y,z),(x+R,y,z),r,2,roof); ducts('Air31',(x,y-R,zz),(x,yb+R,zz),r,4,roof)
    def up(l,y=y,z=z): m=Mod('Duct_Up31',l); gores(m,(x+2,y,z),(x,y,z),(x,y,z+2),r,R); gores(m,(x,y,zz-2),(x,y,zz),(x,y-2,zz),r,R); m.cyl((x,y,z+R),(x,y,zz-R),r,'ductp',20 if l else 48,0,(0,0)); collar(m,(x,y-R,zz),(0,1,0),r); return m
    world('Duct_Up31',up,.12); cap('Air31',(x+R,y,z),(x,y,z),r); cap('Air31',(x,y,z),(x,y,zz),r); cap('Air31',(x,y,zz),(x,y-R,zz),r)
    def dn(l,y=y,z=z): m=Mod('Duct_Down31',l); gores(m,(x,yb+2,zz),(x,yb,zz),(x,yb,zz-2),r,R); m.cyl((x,yb,zz-R),(x,yb,2.95),r,'duct',20 if l else 48,0,(0,0)); collar(m,(x,yb,zz-R-.06),(0,0,-1),r); m.lathe([(r+.04,0),(r+.04,.006),(r+.002,.006)],(x,yb,2.95),Z,'galv',20 if l else 48); plenum(m,x-.6,x+.6,279.75,280.95,2.55,2.95); return m
    world('Duct_Down31',dn,.12); cap('Air31',(x,yb+R,zz),(x,yb,zz),r); cap('Air31',(x,yb,zz),(x,yb,2.95),r); aabb('Air31',x-.63,x+.63,279.72,280.98,2.55,2.95)
    # ---- exhaust of the small unit on the west wall
    q=.25; x2,y2=22.65,294.2
    def ex2(l): m=Mod('Duct_Exhaust',l); m.cyl((x2,y2,2.2),(x2,y2,4.025),q,'duct',20 if l else 44,0,(0,0)); collar(m,(x2,y2,3.1),Z,q); gores(m,(x2,y2,2),(x2,y2,4.4),(x2-2,y2,4.4),q,.375); m.cyl((x2-.375,y2,4.4),(W,y2,4.4),q,'ductp',20 if l else 44,0,(0,0)); sleeve(m,(W,y2,4.4),(1,0,0),q); m.lathe([(q+.05,0),(q+.05,.006),(q+.002,.006)],(x2,y2,2.2),Z,'galv',20 if l else 44); return m
    world('Duct_Exhaust',ex2,.12); cap('Exhaust',(x2,y2,2.2),(x2,y2,4.4),q); cap('Exhaust',(x2,y2,4.4),(W,y2,4.4),q)
    # ---- power
    trayrun('M',[(E,287.55,3.72),(W,287.55,3.72)],.75,S.S3,roof,(13,)); trayrun('L',[(E,286.35,3.12),(43.4,286.35,3.12),(43.4,283.0,3.12),(W,283.0,3.12)],.60,S5,roof,(1,1,12),Rin=.27)
    trayrun('R',[(E,288.75,3.12),(41.0,288.75,3.12),(41.0,291.55,3.12)],.60,S5,roof,(1,1))
    for n_,yy,h in (('Seal_Tray',288.75,3.20),('Seal_Tray',286.35,3.20),('Seal_Tray_M',287.55,3.80),('Seal_Duct_40',285.22,3.72),('Seal_Duct_31',289.80,3.78)): seal(n_,E,yy,h,90)
    seal('Seal_Tray',W,283.0,3.20,-90); seal('Seal_Tray_M',W,287.55,3.80,-90); newseal('Seal_CondS',.38,.15); seal('Seal_CondS',W,283.564,3.137,-90)
    # five red conduits from the west wall, one down into each section of the air plant
    XS=(32.6,34.95,38.0,39.55,42.5); YS=[283.46+.052*i for i in range(5)]; zc=3.1365; cutx=[22.,24.1,26.3,28.5,30.7,32.9,35.2,37.4,39.8,42.6]
    for k,(a,b) in enumerate(zip(cutx,cutx[1:])):
        def f(l,a=a,b=b,k=k):
            m=Mod(f'Hall_Conduits_{k}',l)
            for i,(xe,yc) in enumerate(zip(XS,YS)):
                if xe<=a: continue
                m.tone=.42+.16*((i*37)%5)/4
                if xe<b: cond(m,[(a,yc,zc),(xe,yc,zc),(xe,yc,2.98),(xe,280.9,2.98),(xe,280.9,2.555)],.0165,'conduit',.07); m.tone=.5; m.lathe([(.0168,0),(.028,0),(.028,.014),(.0168,.016)],(xe,280.9,2.551),Z,'steel',6 if l else 12)
                else: m.cyl((a,yc,zc),(b,yc,zc),.0165,'conduit',6 if l else 12,0,(0,0))
            m.tone=.5; xs=(a+b)/2; rest=[y for x,y in zip(XS,YS) if x>xs]
            if rest:
                y0,y1=rest[0]-.07,YS[-1]+.07; chan(m,(xs,y0,zc-.0165-.041),(xs,y1,zc-.0165-.041),Z); [m.rod((xs,q,zc-.08),(xs,q,roof(V((xs,q,0)))),ROD[m.lod]) for q in (y0+.022,y1-.022)]
                if not l: [m.lathe([(.0168,-.010),(.0185,-.010),(.0185,.010),(.0168,.010)],(xs,y,zc),(1,0,0),'steel',12) for y in rest]
            return m
        world(f'Hall_Conduits_{k}',f,.24)
    for xe,yc in zip(XS,YS): cap('Red',(W,yc,zc),(xe,yc,zc),.0165); cap('Red',(xe,yc,zc),(xe,yc,2.98),.0165); cap('Red',(xe,yc,2.98),(xe,280.9,2.98),.0165); cap('Red',(xe,280.9,2.98),(xe,280.9,2.555),.0165)
    # ---- local panel of the pumps, on its own frame. The tray ends above it
    def frame(l):
        m=Mod('Pump_Panel_Frame',l)
        for x in (40.46,41.54):
            m.box(x-.030,x+.030,292.43,292.49,.012,2.16,'beam',.004); m.box(x-.09,x+.09,292.36,292.56,0,.012,'beam',.002,'-z')
            if not l: [m.bolt((x+i*.062,292.46+j*.075,.012),Z,.008,.010) for i in (-1,1) for j in (-1,1)]
        for z in (.62,1.90): chan(m,(40.36,292.43,z),(41.64,292.43,z),(0,-1,0))
        r=random.Random(8); k=len(S5)
        for i,(off,lay,rad,c) in enumerate(sorted(S5,reverse=True)):      # heading north, so left of the run is west
            x=41.0-off; e=40.58+.84*(i+.5)/k; z=3.12+.0235+rad+lay; wire(m,[(x,291.50,z),(x,291.62,z),(x+(e-x)*.25,291.86,z-.03),(x+(e-x)*.7,292.12,z-.28),(e,292.22,z-.62),(e,292.24,2.35),(e,292.24,2.075)],rad,'cable',c,5); m.lathe([(rad+.013,0),(rad+.013,.010),(rad+.009,.012),(rad+.009,.028),(rad,.034)],(e,292.24,2.06),Z,'brass',6 if l else 10,True)
        for i in range(3): x=40.66+i*.075; m.cyl((x,292.26,.0),(x,292.26,.45),.0165,'galv',10,0,(0,0)); m.lathe([(.034,0),(.034,.014),(.017,.018)],(x,292.26,0),Z,'mortar',14); m.lathe([(.017,0),(.027,0),(.027,.014),(.017,.016)],(x,292.26,.45),-Z,'steel',12)
        return m
    world('Pump_Panel_Frame',frame,.12); put('Panel_Pump',41.64,292.42,.45,180,'M',.1); solid(40.36,41.64,292.04,292.56,0,2.1); aabb('panel',40.36,41.64,292.04,292.5,.45,2.07)
    # ---- from the panel into the pit: along its north wall, down behind each motor, under a floor strip
    def pcond(l):
        m=Mod('Pit_Conduits',l); yw=291.
        for i,x in enumerate(PUMPS):
            z=-.30-.052*i; xe=x+.30; cond(m,[(38.5,yw-.030,z),(xe,yw-.030,z),(xe,yw-.030,PB+.03)],.0125,'galv',.06); m.box(xe-.055,xe+.055,PZ+.95,yw-.003,PB,PB+.026,'steelw',.004,'-z'); wire(m,[(xe,PZ+.99,PB+.02),(xe,PZ+.96,PB+.16),(xe-.03,PZ+.86,PB+.33),(xe-.06,PZ+.70,PB+AX+.02)],.0115,'cable','gry',5)
            for q in (-.75,-1.2): m.box(xe-.028,xe+.028,yw-.046,yw,q-.010,q+.010,'galv',.001,'+y')
        for x in (38.1,36.7,35.9,34.5,33.6): m.box(x-.010,x+.010,yw-.045,yw,-.33-.052*(0 if x>37 else 0)-.10 if x<36 else -.43,-.28,'galv',.001,'+y')
        m.box(38.47,38.5,290.90,yw-.003,-.45,-.25,'galv',.003,'+x'); return m
    world('Pit_Conduits',pcond)
    def feed(l): m=Mod('Pit_Lamp_Feed',l); cond(m,[(.415,-.18,0),(.56,-.18,0),(.56,-.18,.30),(.56,0,.30)],.0205,'galv',.075); m.lathe([(.05,0),(.05,.010),(.022,.014)],(.56,0,.30),(0,-1,0),'mortar',14); return m
    piece('Pit_Lamp_Feed',feed); [put('Pit_Lamp_Feed',x,284.,-.55,180) for x in (31.4,36.4)]; [put('Pit_Lamp_Feed',x,291.,-.55,0) for x in (33.9,37.6)]
    # ---- crane runway: two beams under the roof beams, clipped to each of them
    def rail(i,y):
        def f(l,i=i,y=y):
            a=22.+5.5*i; m=Mod(f'Crane_Rail_{int(y)}_{i}',0); w,h,tf,tw=.18,.32,.016,.010; m.extr([(-w/2,0),(w/2,0),(w/2,tf),(tw/2,tf),(tw/2,h-tf),(w/2,h-tf),(w/2,h),(-w/2,h),(-w/2,h-tf),(-tw/2,h-tf),(-tw/2,tf),(-w/2,tf)],(a,y,5.40),(a+5.5,y,5.40),Z,'beam',(0,0))
            for x in BEAMS:
                if a<=x<a+5.5: m.box(x-.11,x+.11,y-.15,y+.15,5.72,5.75,'beam',.002,'+z'); [m.bolt((x+u*.07,y+v*.12,5.72),-Z,.012,.012) for u in (-1,1) for v in (-1,1)]
            m.box(a-.006,a+.006,y-.075,y+.075,5.418,5.702,'beam',0) if i else None; return m
        n=f'Crane_Rail_{int(y)}_{i}'; put(piece(n,f,False),0,0,0,0,'M',.1)
    for y in (281.6,294.4): [rail(i,y) for i in range(4)]; aabb('crane',22,44,y-.09,y+.09,5.40,5.72)
# ================================================================================================ 3  transformers -> cabinets
def bay():
    trayrun('B',[(59.15,293.4,3.12),(56.6,293.4,3.12),(56.6,289.075,3.12)],.42,S6,3.6,(1,3),Rin=.25,free=((1,2),)); newseal('Seal_TrayB',.60,.26); seal('Seal_TrayB',56.6,290.5,3.18,0); seal('Seal_TrayB',56.6,290.9,3.18,180)
    def f(l):
        m=Mod('Bay_Cables',l)
        for i,(off,lay,rad,c) in enumerate(S6):        # out of the tray, along the gallery's tray, down into the cabinets' bus duct
            z=3.12+.0235+rad; x=56.6+off; g=53.75+.12*i; y=288.97-.055*i
            wire(m,[(x,289.36,z),(x,289.2,z+.012),(x-.03,289.06,z+.055),(x-.16,y+.02,z+.085),(x-.42,y,z+.082),(55.4,y,z+.085),(g+.45,y+.03,z+.09),(g+.10,289.14+.02*i,z+.10),(g,289.42,z+.04),(g,289.76,z-.10),(g,289.925,z-.36),(g,289.935,2.47)],rad,'cable','blk',6,10); m.lathe([(rad+.014,0),(rad+.014,.012),(rad+.008,.014),(rad+.008,.034),(rad,.044)],(g,289.935,2.42),Z,'brass',6 if l else 12,True)
        return m
    world('Bay_Cables',f,.10)
    def drops(l):
        m=Mod('Bay_Drops',l)
        for t,xt in enumerate((56.95,58.65)):
            for i,(off,lay,rad,c) in enumerate(S6):
                if t==0 and i==3: continue
                z=3.12+.0235+rad; e=xt-.18+.12*i; y=293.4-off if t else 293.4-off; s=58.55+.10*i if t else 57.35+.06*i
                wire(m,[(s+.30,y,z),(s+.12,y,z+.02),(e+.04,y+(293.05-y)*.5,z-.10),(e,293.05,z-.45),(e,293.05,2.3),(e,293.05,2.02)],rad*.8,'cable',('red','gry','blu','blk')[i],5); m.lathe([(.05,0),(.05,.012),(.032,.016),(.032,.075),(.019,.08)],(e,293.05,1.95),Z,'brass',8 if l else 14)
        return m
    world('Bay_Drops',drops,.10)
# ================================================================================================ 4  door hall
def doorhall():
    top=4.6; TR=(61.45,64.55,67.05,69.95,72.95,74.65)
    for side,w,s,big,small,drops,ductz,ductr,dy,boxes in (('S',283.5,1,'pgreen','pblue',(62.75,68.55),3.72,.40,285.22,(63.65,69.45)),('N',291.5,-1,'pblue','rustp',(63.05,68.85),3.78,.31,289.80,(65.95,71.75))):
        y1,y2=w+s*.58,w+s*.77; z1,z2=3.39,3.35; q=.14 if s>0 else .10
        pipe(f'Hall_{side}_Big',[(61.,y1,z1),(75.,y1,z1)],.09,big,2.8,ends=('wall','wall'),extra=lambda m,k,a,b,Q,y1=y1,s=s,z1=z1,big=big,drops=drops:[saddle(m,(x,y1,z1),(1,0,0),(0,-s,0),.09,.045,big,.005) for x in drops if a.x<x<b.x])
        pipe(f'Hall_{side}_Small',[(61.,y2,z2),(75.,y2,z2)],.05,small,2.8,ends=('wall','wall'))
        def trap(l,s=s,side=side):      # both pipes on one strut, two rods
            m=Mod('Hall_Trapeze_'+side,l); chan(m,(0,s*.44,3.259),(0,s*.90,3.259),Z); [m.rod((0,s*v,3.23),(0,s*v,top),ROD[m.lod]) for v in (.465,.875)]; ubolt(m,(0,s*.58,z1),(1,0,0),.09,3.30); ubolt(m,(0,s*.77,z2),(1,0,0),.05,3.30)
            if not l: [m.bolt((0,s*v,zz),Z*k,.009,.008) for v in (.465,.875) for zz,k in ((3.259,-1),(3.30,1))]; [m.lathe([(.022,0),(.022,.006),(.012,.022),(.005,.022)],(0,s*v,top),-Z,'steel',12) for v in (.465,.875)]
            return m
        n=piece('Hall_Trapeze_'+side,trap); [put(n,x,w,0,0,'P',.24) for x in TR]; [cap('trap'+side,(x,w+s*v,3.23),(x,w+s*v,top),.005) for x in TR for v in (.465,.875)]
        for i,x in enumerate(drops):        # one branch with a valve into every locked section
            def ex(m,k,a,b,Q,x=x,w=w,s=s,big=big):
                if k==0:
                    for z in (2.72,1.62): ring(m,(x,w+s*.17,z),Z,.0455,.050,.03,'galv',b=.001); m.box(x-.012,x+.012,*sorted((w,w+s*.125)),z-.012,z+.012,'galv',.002)
                    valve(m,(x,w+s*.17,2.05),Z,(0,s,0),.045,big)
            pipe(f'Hall_{side}_Drop{i}',[(x,y1-s*.08,z1),(x,w+s*.17,z1),(x,w+s*.17,1.30),(x,w,1.30)],.045,big,4.,R=.115,ends=(None,'wall'),fl=False,extra=ex,group=f'Hall_{side}_Big'); solid(x-.09,x+.09,*sorted((w,w+s*.36)),1.2,2.4)
        for i,x in enumerate((66.35,72.15)):        # air branch
            def br(l,x=x,s=s,w=w,dy=dy,ductz=ductz,ductr=ductr,i=i,side=side):
                r=.17; m=Mod(f'Hall_{side}_Air{i}',l); d=V((0,-s,0)); a=V((x,dy-s*ductr*.6,ductz)); e=V((x,w,ductz)); m.cyl(a,e,r,'duct',18 if l else 36,0,(0,0)); saddle(m,(x,dy,ductz),(1,0,0),d,ductr,r,'galv',.008); c=V((x,w+s*.42,ductz)); ring(m,c,d,r,r+.012,.05,'galv')
                m.box(x-.006,x+.006,*sorted((c.y+s*.10-.02,c.y+s*.10+.02)),ductz+r,ductz+r+.05,'steel',.001) if not l else None; m.box(x-.05,x+.05,*sorted((c.y+s*.10-.004,c.y+s*.10+.004)),ductz+r+.05,ductz+r+.056,'pred',.001) if not l else None; sleeve(m,e,(0,s,0),r); return m
            world(f'Hall_{side}_Air{i}',br,.12); cap('AirHall'+side,(x,dy-s*(ductr+.02),ductz),(x,w,ductz),.17)
        def cf(l,s=s,side=side,w=w):       # lock supply: from the box's conduits over to the tray
            m=Mod('Hall_Lock_Feed_'+side,l); e=286.35-.3 if s>0 else 288.75+.3
            for k in (-1,1): x=k*.035; cond(m,[(x,w+s*.05,3.095),(x,w+s*.05,3.168),(x,e,3.168)],.0125,'galv',.055); m.lathe([(.0127,-.022),(.0158,-.020),(.0158,.020),(.0127,.022)],(x,w+s*.05,3.10),Z,'galv',10); m.lathe([(.0127,-.004),(.022,-.004),(.022,.006),(.0127,.008)],(x,e,3.168),(0,-s,0),'steel',6 if l else 12,True)
            return m
        n=piece('Hall_Lock_Feed_'+side,cf); [put(n,x,0,0,0,'P',.10) for x in boxes]; [cap('feed'+side,(x,w+s*.05,3.168),(x,286.05 if s>0 else 289.05,3.168),.05) for x in boxes]
# ================================================================================================ clash check
def clashes():
    """everything that touches something it is not joined to. Runs already standing in the gallery and the door hall are included"""
    for g,a,b,r in (('Duct40',(44.5,285.22,3.72),(75,285.22,3.72),.40),('Duct31',(44.5,289.8,3.78),(75,289.8,3.78),.31)): cap(g,a,b,r)
    for g,x0,x1,y0,y1,z0,z1 in (('TrayR',44.5,75,288.45,289.05,3.12,3.20),('TrayL',44.5,75,286.05,286.65,3.12,3.20),('TrayM',44.5,75,287.175,287.925,3.72,3.81),('Red9',46.6,75,285.5,286.02,2.99,3.075)): aabb(g,x0,x1,y0,y1,z0,z1)
    for x in range(27,55,3): aabb('beam',x-.16,x+.16,272.8,277,3.24,3.5)
    aabb('beam',26,30.2,276.84,277.16,3.24,3.5); aabb('beam',54.6,61.5,273.72,274.04,3.36,3.6)
    for x in BEAMS: aabb('beam',x-.24,x+.24,279,297,5.751,6.5); aabb('beam',x-.3,x+.3,279,279.35,0,5.75); aabb('beam',x-.3,x+.3,296.65,297,0,5.75)
    for x in (61.9,67.7,73.4): aabb('beam',x-.32,x+.32,283.5,283.92,0,4.6); aabb('beam',x-.32,x+.32,291.08,291.5,0,4.6); aabb('beam',x-.28,x+.28,283.92,291.08,4.28,4.6)
    aabb('mouth',43.94,44.56,284.7,290.3,0,2.97); aabb('air',31,43.2,279.36,281.3,.1,2.54); aabb('rail',29.36,38.64,288.23,288.27,0,1.12); aabb('rail',29.36,38.64,291.09,291.13,0,1.12); aabb('stair',29.4,31.7,290.0,290.94,-1.7,.0); aabb('stair',29.4,31.7,289.97,290.01,-1.7,1.0)
    for x,y,z in LAMPS: aabb('lamp',x-.76,x+.76,y-.12,y+.12,z-.004,z+.10); [cap('lamprod',(x+k,y,z+.10),(x+k,y,6.4 if z>3.4 or x<44 else z+.2),.004) for k in (-.5,.5)] if 22<x<44 else None
    for x,y in ((51.5,273.015),(43.6,273.015),(35.6,273.015),(28.6,273.015),(47.6,276.785),(39.6,276.785),(31.6,276.785)): aabb('glamp',x-.42,x+.42,y-.07,y+.07,1.92,2.09)
    for cx,l in ((27.3,4.6),(35.4,5.4)): cap('tank',(cx-l/2+1.,294.55,1.72),(cx+l/2-1.,294.55,1.72),1.12)
    aabb('air2',22,23.3,289.5,296,0,2.19)
    cap('cond',(30.25,276.82,1.98),(54.4,276.82,1.98),.021)
    skip={frozenset(p) for p in (('Header','valve'),('Process','valve'),('Corr_Water','valve'),('Drain1','valve'),('Drain2','valve'),('Hall_S_Big','valve'),('Hall_N_Big','valve'),('AirHallS','Duct40'),('AirHallN','Duct31'),('Hall_S_Big','feedS'),('feedS','TrayL'),('feedN','TrayR'),('trapS','Hall_S_Big'),('trapS','Hall_S_Small'),('trapN','Hall_N_Big'),('trapN','Hall_N_Small'),('tray_B','TrayR'),('Air31','Duct31'),('Air40','Duct40'),('Red','air'),('Exhaust','air2'),('cond','glamp'),('lamp','lamprod'),('tank','Process'),('tank','Drain1'),('tank','Drain2'))}
    bad={}
    def note(a,b,p,d): k=tuple(sorted((a,b)));
    def segd(a,b,c,d):
        u,v,w=b-a,d-c,a-c; A,B,C,D,E=u.dot(u),u.dot(v),v.dot(v),u.dot(w),v.dot(w); den=A*C-B*B; s=0. if den<1e-9 else min(1,max(0,(B*E-C*D)/den)); t=(B*s+E)/C if C>1e-9 else 0.; t=min(1,max(0,t)); s=min(1,max(0,(B*t-D)/A)) if A>1e-9 else 0.; p,q=a+u*s,c+v*t; return (p-q).length,p
    for i,(g,a,b,r) in enumerate(CAPS):
        for h,c,d,q in CAPS[i+1:]:
            if g==h or frozenset((g,h)) in skip: continue
            l,p=segd(a,b,c,d);
            if l<r+q+.012: k=tuple(sorted((g,h))); bad[k]=min(bad.get(k,(9,())),(round(l-r-q,3),tuple(round(v,2) for v in p)))
        for h,x0,x1,y0,y1,z0,z1 in BOXES:
            if g==h or frozenset((g,h)) in skip: continue
            n=max(1,int((b-a).length/.03)); best=(9,())
            for k in range(n+1): p=a+(b-a)*k/n; l=V((max(x0-p.x,0,p.x-x1),max(y0-p.y,0,p.y-y1),max(z0-p.z,0,p.z-z1))).length-r; best=min(best,(round(l,3),tuple(round(v,2) for v in p)))
            if best[0]<.008: k=tuple(sorted((g,h))); bad[k]=min(bad.get(k,(9,())),best)
    for i,(g,*a) in enumerate(BOXES):
        for h,*b in BOXES[i+1:]:
            if g==h or frozenset((g,h)) in skip or (g,h)==('beam','mouth'): continue
            if a[0]<b[1]-.002 and b[0]<a[1]-.002 and a[2]<b[3]-.002 and b[2]<a[3]-.002 and a[4]<b[5]-.002 and b[4]<a[5]-.002: bad[tuple(sorted((g,h)))]=('boxes',(round(max(a[0],b[0]),2),round(max(a[2],b[2]),2),round(max(a[4],b[4]),2)))
    return bad
LAMPS=[(56.9,274.85,3.30),(59.4,272.2,3.30),(28.6,286.7,3.55),(32.9,286.7,3.55),(37.2,286.7,3.55),(42.2,286.7,3.55),(27.0,293.1,3.85),(33.,293.0,3.85),(38.8,293.0,3.85),(24.2,290.2,3.85),(41.3,294.0,3.85),(25.,284.4,3.10),(31.4,282.35,3.10),(37.0,282.35,3.10),(42.3,282.35,3.10),(58.2,292.,3.30)]
if __name__=='__main__':
    corridor(); hall(); bay(); doorhall(); bad=clashes(); print('CLASHES',len(bad)); [print('  ',k,v) for k,v in sorted(bad.items())]
    if '--check' in sys.argv: sys.exit()
    part=int(sys.argv[sys.argv.index('--part')+1]) if '--part' in sys.argv else 0; fresh(); O=[]; n=[0,0]
    for i,(name,(fn,lod)) in enumerate(PIECES.items()):
        if part and i%3!=part-1: continue
        for l in ((0,1) if lod else (0,)):
            m=fn(l); m.name=name+(f'_LOD{l}' if lod else ''); o=m.build(rays=12,strips=not mapped(name)); O.append(o); n[l]+=tris(o)
            if name.startswith('Crane_Rail'): lmuv(o)
            elif mapped(name): lmrun(o)
            else: o.data.uv_layers.new(name='lm')
    save(O,OUT+f'/Sta_Services{part or ""}.fbx')
    if part>1: print('part',part,'done',n,round(time.time()-t0,1),'s'); sys.exit()
    with open(HERE+'/station_runs.txt','w',newline='\n') as f:
        f.write('# written by station_services.py, read by StationBuilder.cs\n')
        for nme,x,y,z,yaw,gi,far,sc in PLACE: f.write(f'P {nme} {x:.4f} {y:.4f} {z:.4f} {yaw:.2f} {gi} {far} {sc}\n')
        for q in SOLID: f.write('S '+' '.join(f'{v:.3f}' for v in q)+'\n')
        for g,a,b,r in CAPS:
            if r>.03 and not g.startswith(('Duct','feed','valve')): f.write(f'C {a.x:.3f} {a.z:.3f} {a.y:.3f} {b.x:.3f} {b.z:.3f} {b.y:.3f} {r}\n')
    print('services done',len(PIECES),'pieces',len(PLACE),'placed, triangles near',n[0],'far',n[1],round(time.time()-t0,1),'s')
