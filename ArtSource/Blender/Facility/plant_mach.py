"""The Plant: the big things that stand still. Blower casing with its damper box and riser, air handlers, tanks, headers, the pipes of the gallery.
   blender -b --factory-startup --python plant_mach.py -- <root>          writes Pla_Mach.fbx (everything already in its place)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from pkit import *
fresh(); O=Bag(); CY,CZ=8.6,-.15; X0,X1=7.1,8.3; ZT=1.60
# ---------------------------------------------------------------- the casing: a spiral that ends in an upright outlet
def out(a):      # a in degrees, 0 = +y, 90 = up; distance from the axis to the outer sheet
    a%=360.; r=math.radians(a); c,s=math.cos(r),math.sin(r)
    if a>=75 : return 1.16+.56*(a-75)/285
    q=1.72/c if c>1e-6 else 99; t=(ZT-CZ)/s if s>1e-6 else 99
    return min(q,t)
P=lambda x,a,r: (x,CY+r*math.cos(math.radians(a)),CZ+r*math.sin(math.radians(a)))
corner=math.degrees(math.atan2(ZT-CZ,1.72)); A=sorted({round(75+285*i/60,3) for i in range(61)}|{round(corner*i/8,3) for i in range(1,9)}|{round(corner+(75-corner)*i/5,3) for i in range(1,5)}|{74.999})
A=[a for a in A if a<360.01]; A=[a-360 if a>=75 else a for a in A]; A.sort()      # runs from -285 (cut-off) over -0 to 75
m=Mod('Casing'); m.part(.5); rows=(.0,.33,.66,1.)
for x,s,ri in ((X0,-1,.74),(X1,1,.155)):
    for a,b in zip(A,A[1:]):
        for u,v in zip(rows,rows[1:]):
            f=lambda q,t: P(x,q,ri+(out(q)-ri)*t); K=[f(a,u),f(b,u),f(b,v),f(a,v)]; m.poly(K,[(s,0,0)]*4,[(k[1],k[2]) for k in K],'mach')
    k=A[0]; 
L=0.; 
for a,b in zip(A,A[1:]):      # the scroll sheet; nothing across the outlet
    p,q=P(0,a,out(a)),P(0,b,out(b)); d=math.hypot(q[1]-p[1],q[2]-p[2])
    if a>=corner-.01: continue
    n=V((0,q[2]-p[2],-(q[1]-p[1]))).normalized(); n=n if n.dot(V((0,(p[1]+q[1])/2-CY,(p[2]+q[2])/2-CZ)))>0 else -n
    def nn(t):
        e=1.; g,h=P(0,t-e,out(t-e)),P(0,t+e,out(t+e)); w=V((0,h[2]-g[2],-(h[1]-g[1]))); return w.normalized() if w.length>0 else n
    na,nb=(nn(a),nn(b)) if A[0]+2<a and b<-1.5 else (n,n)
    m.chart(True) if False else None; m.poly([(X0,*p[1:]),(X1,*p[1:]),(X1,*q[1:]),(X0,*q[1:])],[na,na,nb,nb],[(0,L),(X1-X0,L),(X1-X0,L+d),(0,L+d)],'mach'); L+=d
cut=P(0,75,1.16); top=P(0,75,out(74.999)); w=V((0,-(top[2]-cut[2]),top[1]-cut[1])).normalized(); w=w if w.y<0 else -w; m.poly([(X0,*cut[1:]),(X1,*cut[1:]),(X1,*top[1:]),(X0,*top[1:])],[w]*4,[(0,0),(1.2,0),(1.2,.7),(0,.7)],'mach')
O.add(m,ao=False)
def band(m,F,x0,x1,d0,d1,mat):
    """a flat bar that follows the spiral, from d0 to d1 outside the sheet"""
    for a,b in zip(F,F[1:]):
        f=lambda q,d:(CY+(out(q)+d)*math.cos(math.radians(q)),CZ+(out(q)+d)*math.sin(math.radians(q))); p,q,r,s=f(a,d0),f(b,d0),f(b,d1),f(a,d1); n=V((0,r[1]-s[1],-(r[0]-s[0]))).normalized(); c=V((0,(p[0]+q[0])/2-CY,(p[1]+q[1])/2-CZ)); n=n if n.dot(c)>0 else -n
        m.part(); m.poly([(x0,*s),(x1,*s),(x1,*r),(x0,*r)],[n]*4,[(0,a*.03),(x1-x0,a*.03),(x1-x0,b*.03),(0,b*.03)],mat)
        for x,g in ((x0,-1),(x1,1)): m.part(); m.poly([(x,*p),(x,*q),(x,*r),(x,*s)],[(g,0,0)]*4,[(a*.03,0),(b*.03,0),(b*.03,d1-d0),(a*.03,d1-d0)],mat)
SP=[a for a in A if a<=.01]; ST=[-.0]+[a for a in A if 0<a<=corner+.01]; m=Mod('Casing_Ribs')
for x0,x1 in ((X0-.008,X0+.004),(X1-.004,X1+.008)): band(m,SP+ST[1:],x0,x1,0.,.050,'mach')
for x in (X0+.4,X0+.8): band(m,SP,x-.004,x+.004,0.,.045,'mach')
for x,s in ((X0-.008,-1),(X1+.008,1)):
    for i in range(38): a=-283+i*7.45; r=out(a)+.027; q=P(x,a,r); m.bolt(q,(s,0,0),.0095,.008,'steel')
for s,x in ((-1,X0),(1,X1)):      # flat bars on the cheeks, standing on edge
    for a in (-250,-215,-180,-145,-110,-70,-35):
        ri=1.02 if s<0 else .46; ro=out(a)-.012; e=V((0,math.cos(math.radians(a)),math.sin(math.radians(a)))); n=V((0,-e.z,e.y)); t=.005; b=V((x,CY,CZ)); K=[b+e*ri,b+e*ro]; X=V((s,0,0))*.050
        for g in (-1,1): m.part(); q=[K[0]+n*t*g,K[1]+n*t*g,K[1]+n*t*g+X,K[0]+n*t*g+X*.55]; m.poly(q,[n*g]*4,[(0,0),(ro-ri,0),(ro-ri,.05),(0,.03)],'mach')
        m.part(); m.poly([K[0]-n*t+X*.55,K[0]+n*t+X*.55,K[1]+n*t+X,K[1]-n*t+X],[(s,0,0)]*4,[(0,0),(.01,0),(.01,ro-ri),(0,ro-ri)],'mach')
m.lathe([(.155,0),(.30,0),(.30,.018),(.255,.018),(.225,.060),(.150,.070),(.085,.070),(.085,.04)],(X1,CY,CZ),(1,0,0),'cast',40)      # seal of the shaft
for i in range(8): a=i*PI/4+.2; m.bolt((X1+.018,CY+.278*math.cos(a),CZ+.278*math.sin(a)),(1,0,0),.011,.010,'steel')
# inspection door on the scroll, towards the walkway
a=-172.; q=P(X0+.6,a,out(a)); n=unit((0,math.cos(math.radians(a)),math.sin(math.radians(a)))); u=V((1,0,0)); w=n.cross(u); M=Matrix((( *u,q[0]),(*w,q[1]),(*n,q[2]),(0,0,0,1)));  M=Matrix([[u[i],w[i],n[i],q[i]] for i in range(3)]+[[0,0,0,1]])
with m.at(m=M):
    m.box(-.235,.235,-.185,.185,.0,.012,'mach',.003,'-z'); m.box(-.205,.205,-.155,.155,.012,.026,'mach',.004,'-z')
    for x in (-.205,.205):
        for y in (-.09,.09): m.box(x-.028,x+.028,y-.013,y+.013,.026,.040,'steelw',.003,'-z'); m.lathe([(.014,0),(.014,.02),(.008,.026),(0,.026)],(x*.93,y,.040),(0,0,1),'steel',6,True)
    m.tube(arc([(-.06,0,.026),(-.06,0,.065),(.06,0,.065),(.06,0,.026)],.02,4),.007,'steelw',8)
m.lathe([(.040,0),(.040,.006),(.022,.010),(.020,.09),(.030,.092),(.030,.105),(0,.105)],P(X0+.6,-94,out(-94)),(0,0,-1),'cast',18)
O.add(m,lmuv)
# ---------------------------------------------------------------- inlet: bell mouth and wire guard
m=Mod('Inlet'); m.lathe([(.74,-.02),(.735,.05),(.745,.12),(.785,.185),(.855,.235),(.935,.245),(.935,.253),(.850,.247),(.775,.195),(.755,.12),(.755,.02),(.98,.012),(.98,0),(.76,0)],(X0-.008,CY,CZ),(-1,0,0),'mach',56)
for i in range(16): a=2*PI*i/16; m.bolt((X0-.020,CY+.955*math.cos(a),CZ+.955*math.sin(a)),(-1,0,0),.011,.009,'steel')
O.add(m,lmrun); m=Mod('Inlet_Guard'); gx=X0-.275
for r in (.12,.22,.32,.42,.52,.62,.72,.82,.905): m.part(); ring(m,(gx,CY,CZ),(1,0,0),r,.0035,'wireg',56 if r>.4 else 30,5)
for i in range(12): a=2*PI*i/12; m.rod((gx-.005,CY+.10*math.cos(a),CZ+.10*math.sin(a)),(gx-.005,CY+.93*math.cos(a),CZ+.93*math.sin(a)),.0045,'wireg')
O.add(m,None)
# ---------------------------------------------------------------- outlet: soft joint, damper box, change to round, riser
OY0,OY1=CY+(ZT-CZ)/math.tan(math.radians(75)),CY+1.72; my=(OY0+OY1)/2; mx=(X0+X1)/2; m=Mod('Outlet')
def rim(z,x0,x1,y0,y1,w,t,mat,bolts=True):
    for a in ((x0-w,x1+w,y0-w,y0),(x0-w,x1+w,y1,y1+w),(x0-w,x0,y0,y1),(x1,x1+w,y0,y1)): m.box(*a,z,z+t,mat,.002)
    if bolts:
        for i in range(8): x=x0+(x1-x0)*(i+.5)/8; [m.bolt((x,y,z+t),(0,0,1),.009,.007) for y in (y0-w/2,y1+w/2)]; y=y0+(y1-y0)*(i+.5)/8; [m.bolt((x,y,z+t),(0,0,1),.009,.007) for x in (x0-w/2,x1+w/2)]
def tub(x0,x1,y0,y1,z0,z1,mat):
    for ax,at,s,a,b in (('x',x0,-1,y0,y1),('x',x1,1,y0,y1),('y',y0,-1,x0,x1),('y',y1,1,x0,x1)): face(m,ax,at,s,a,b,z0,z1,mat,step=2.)
rim(ZT,X0,X1,OY0,OY1,.055,.010,'mach'); rim(ZT+.24,X0,X1,OY0,OY1,.055,.010,'mach')
for i in range(5):      # canvas bellows
    z=ZT+.010+i*.046; q=.020 if i%2 else -.004; r=-.004 if i%2 else .020; k=lambda e:((X0-e,OY0-e),(X1+e,OY0-e),(X1+e,OY1+e),(X0-e,OY1+e))
    for j in range(4): a,b=k(q)[j],k(q)[(j+1)%4]; c,d=k(r)[(j+1)%4],k(r)[j]; n=V((b[1]-a[1],a[0]-b[0],0)).normalized(); n.z=-.5 if r>q else .5; m.part(); m.poly([(*a,z),(*b,z),(*c,z+.046),(*d,z+.046)],[n.normalized()]*4,[(0,z),(1.2,z),(1.2,z+.05),(0,z+.05)],'canvas')
D0,D1=ZT+.25,ZT+1.02; tub(X0,X1,OY0,OY1,D0,D1,'mach'); rim(D1,X0,X1,OY0,OY1,.055,.010,'mach'); rim(D1+.012,X0,X1,OY0,OY1,.055,.010,'galv',False)
for z in (D0+.24,D0+.53): [m.box(*a,z-.004,z+.004,'mach',.001) for a in ((X0-.035,X1+.035,OY0-.035,OY0),(X0-.035,X1+.035,OY1,OY1+.035),(X0-.035,X0,OY0,OY1),(X1,X1+.035,OY0,OY1))]
O.add(m)
m=Mod('Riser'); R=.58; z0,z1=D1+.022,D1+.95; n=48; sq=[]
for i in range(n+1):      # square to round
    a=2*PI*i/n+PI/4; c,s=math.cos(a),math.sin(a); k=1/max(abs(c),abs(s)); sq.append(((mx+c*k*(X1-X0)/2,my+s*k*(OY1-OY0)/2,z0),(mx+c*R,my+s*R,z1),V((c,s,.25)).normalized(),V((c,s,.08)).normalized(),a*R))
for p,q in zip(sq,sq[1:]): m.poly([p[0],q[0],q[1],p[1]],[p[2],q[2],q[3],p[3]],[(p[4],0),(q[4],0),(q[4],1),(p[4],1)],'galv')
m.lathe([(R,0),(R+.045,0),(R+.045,.010),(R+.004,.010)],(mx,my,z1-.004),(0,0,1),'galv',48); zz=z1
while zz<H if (H:=8.) else 0:
    e=min(zz+1.45,8.); m.cyl((mx,my,zz),(mx,my,e),R,'duct',48,0,(0,0)); 
    if e<8.: m.lathe([(R,-.085),(R+.008,-.080),(R+.008,-.066),(R+.004,-.06),(R+.004,.06),(R+.008,.066),(R+.008,.080),(R,.085)],(mx,my,e),(0,0,1),'galv',48)
    zz=e
m.lathe([(R+.001,0),(R+.11,0),(R+.11,.012),(R+.001,.012)],(mx,my,7.985),(0,0,1),'galv',48); O.add(m,lmrun)
# ---------------------------------------------------------------- air handlers: panels in a frame, doors, louvres, a duct on top
def handler(name,x0,x1,y0,y1,h,bays,doors,riser):
    m=Mod(name); f=.045; m.box(x0-.02,x1+.02,y0-.0,y1+.02,0,.10,'cabd',.004,'-z-y'); w=(x1-x0)/bays; g=.10
    for i in range(bays+1): x=x0+i*w; m.part(.5); m.box(x-f/2,x+f/2,y1-f,y1,g,h,'alup',.004,'-z')
    for z in (g+f/2,h-f/2): m.part(.5); m.box(x0,x1,y1-f*.9,y1-.001,z-f/2,z+f/2,'alup',.003)
    for i in range(bays):
        a,b=x0+i*w+f/2+.004,x0+(i+1)*w-f/2-.004; m.part(.42+.05*((i*3)%4)); m.box(a,b,y1-.030,y1-.010,g+f+.004,h-f-.004,'cabg',.004,'-y'); c=(a+b)/2
        if i in doors:
            m.box(a+.03,b-.03,y1-.010,y1+.012,g+f+.04,h-f-.04,'cabg',.006,'-y')
            for z in (.55,h-.45): m.box(a+.012,a+.05,y1+.012,y1+.030,z-.05,z+.05,'cast',.004); m.box(b-.085,b-.045,y1+.012,y1+.022,z-.028,z+.028,'steelw',.003); m.box(b-.078,b-.052,y1+.022,y1+.040,z-.085,z+.018,'black',.006)
            m.box(c-.11,c+.11,y1+.012,y1+.020,h*.64,h*.64+.22,'black',.01); m.box(c-.09,c+.09,y1+.0195,y1+.0215,h*.64+.02,h*.64+.20,'lensd',.006,'-y')
        elif i%2:
            for k in range(int((h-.5)/.075)): z=.30+k*.075; m.extr([(0,0),(.030,-.022),(.032,-.018),(.004,.030),(0,.030)],(b-.06,y1-.010,z),(a+.06,y1-.010,z),(0,0,1),'cabg',(1,1))
        else:
            for z in (.35,h-.35): [m.bolt((x,y1-.010,z),(0,1,0),.007,.005) for x in (a+.04,b-.04)]
    m.part(.5); m.box(x0,x1,y0,y1-.03,h-.004,h+.02,'cabg',.006,'-y'); 
    for x,s in ((x0,-1),(x1,1)): m.box(min(x,x-s*.02),max(x,x-s*.02),y0,y1-f,g,h,'cabg',.004,'-y'); [m.box(min(x,x+s*.006),max(x,x+s*.006),y0+.05,y1-.08,z-.012,z+.012,'cabg',.002) for z in (h*.33,h*.66)]
    for x,r in riser: m.box(x-r-.09,x+r+.09,(y0+y1)/2-r-.09,(y0+y1)/2+r+.09,h+.02,h+.05,'galv',.003,'-z'); m.lathe([(r+.05,0),(r+.05,.008),(r+.0035,.012),(r+.0035,.098),(r-.001,.100)],(x,(y0+y1)/2,h+.05),(0,0,1),'galv',36)
    O.add(m)
handler('Handler_A',12.7,17.1,.02,1.75,2.35,5,(1,3),((14.0,.30),(16.2,.30))); handler('Handler_B',3.2,6.2,.02,1.55,2.05,4,(2,),((4.7,.30),))
m=Mod('Hall_Ducts'); DY,DZ,DR=.92,4.55,.36; L=[.0,1.6,3.2,4.7,6.3,7.9,9.5,11.1,12.6,14.0,15.1,16.2,18.0]
for a,b in zip(L,L[1:]):
    m.cyl((a,DY,DZ),(b,DY,DZ),DR,'duct',44,0,(0,0))
    if a: m.lathe([(DR+.0005,-.075),(DR+.008,-.071),(DR+.008,-.060),(DR+.004,-.055),(DR+.004,.055),(DR+.008,.060),(DR+.008,.071),(DR+.0005,.075)],(a,DY,DZ),(1,0,0),'galv',44)
for x,h in ((14.0,2.35),(16.2,2.35),(4.7,2.05)): m.cyl((x,.885 if h>2.1 else .785,h+.12),(x,.885 if h>2.1 else .785,DZ-DR*.9),.30,'duct',40,0,(0,0)); m.lathe([(.3005,-.05),(.308,-.046),(.308,.046),(.3005,.05)],(x,.885 if h>2.1 else .785,3.3),(0,0,1),'galv',40); m.lathe([(.305,-.11),(.355,-.04),(.355,-.03),(.301,-.03)],(x,.885 if h>2.1 else .785,DZ-DR*.9),(0,0,1),'galv',40)
for x in (.03,17.97): m.lathe([(DR+.001,-.006),(DR+.09,-.006),(DR+.09,.006),(DR+.001,.006)],(x,DY,DZ),(1,0,0),'galv',44)
O.add(m,lmrun); m=Mod('Duct_Hangers')
for x in (.9,2.4,5.5,7.1,8.7,10.3,11.9,13.2,17.2): ring(m,(x,DY,DZ),(1,0,0),DR+.004,.0045,'steelw',40,6); [m.cyl((x,DY+s*(DR+.014),DZ),(x,DY+s*(DR+.014),8.),.006,'steelw',8,0,(0,0)) for s in (-1,1)]; [m.box(x-.02,x+.02,DY+s*(DR+.014)-.016,DY+s*(DR+.014)+.016,DZ-.010,DZ+.010,'steelw',.002) for s in (-1,1)]
O.add(m,None)
# ---------------------------------------------------------------- tanks
def tank(name,cx,cy,R,zb,zt,mat,clad):
    m=Mod(name); d=.30; pr=[(0,-d)]+[(R*math.sin(t),-d*math.cos(t)) for t in [PI/2*i/7 for i in range(1,7)]]+[(R,0)]; h=zt-zb; top=[(r,h-z) for r,z in pr[::-1]]
    if clad:      # aluminium sheet over the insulation, laid in courses, screwed
        m.lathe(pr,(cx,cy,zb),(0,0,1),'alu',64); n=4
        for i in range(n): a,b=h*i/n,h*(i+1)/n; m.lathe([(R+.002*(i%2),a),(R+.002*(i%2),b)],(cx,cy,zb),(0,0,1),'alu',64); m.lathe([(R+.002,b-.022),(R+.008,b-.018),(R+.008,b+.018),(R+.002,b+.022)],(cx,cy,zb),(0,0,1),'alu',64) if i<n-1 else None; [m.bolt((cx+(R+.003)*math.cos(t),cy+(R+.003)*math.sin(t),zb+b-.045),(math.cos(t),math.sin(t),0),.005,.002,'steel',False) for t in [2*PI*k/28 for k in range(28)]]
        for t in (.5,2.6,4.6): x,y=math.cos(t),math.sin(t); M=Matrix([[-y,x,0,cx],[x,y,0,cy],[0,0,1,zb],[0,0,0,1]]); M=Matrix([[y,x,0,cx],[-x,y,0,cy],[0,0,1,zb],[0,0,0,1]]); m.st.append(m.st[-1]@M); m.box(-.018,.018,R-.004,R+.005,.02,h-.02,'alu',.002); m.st.pop()
        m.lathe(top,(cx,cy,zb),(0,0,1),'alu',64)
    else:
        m.lathe(pr+[(R,h)]+top[1:],(cx,cy,zb),(0,0,1),mat,64)
        for z in (.0,h*.34,h*.67,h): m.lathe([(R-.002,z-.009),(R+.004,z-.005),(R+.004,z+.005),(R-.002,z+.009)],(cx,cy,zb),(0,0,1),mat,64)
    for t in (PI/4,3*PI/4,5*PI/4,7*PI/4): x,y=cx+R*.80*math.cos(t),cy+R*.80*math.sin(t); m.cyl((x,y,0),(x,y,zb+.10),.075,'cabd',18,.004,(0,0)); m.box(x-.14,x+.14,y-.14,y+.14,0,.018,'cabd',.003,'-z'); [m.bolt((x+a,y+b,.018),(0,0,1),.012,.012) for a in (-.105,.105) for b in (-.105,.105)]
    # manhole towards the hall (+x), outlet pipe below, level glass
    zq=zb+.95; m.lathe([(.23,-.05),(.23,.05),(.30,.05),(.30,.074),(.29,.078),(.30,.080),(.30,.106),(.22,.112),(0,.118)],(cx+R,cy,zq),(1,0,0),'cast' if clad else mat,36); [m.bolt((cx+R+.106,cy+.268*math.cos(a),zq+.268*math.sin(a)),(1,0,0),.013,.012) for a in [PI*i/8 for i in range(16)]]; m.tube(arc([(cx+R+.112,cy-.07,zq),(cx+R+.165,cy-.07,zq),(cx+R+.165,cy+.07,zq),(cx+R+.112,cy+.07,zq)],.03,4),.010,'steelw',8)
    gy=cy+.52; gx=cx+math.sqrt(R*R-.52**2)+.055
    for z in (zb+1.5,zb+2.9): m.cyl((gx-.10,gy,z),(gx+.012,gy,z),.016,'brass',12); m.box(gx-.018,gx+.022,gy-.018,gy+.018,z-.030,z+.030,'brass',.004); m.lathe([(.022,0),(.024,.004),(.024,.012),(.018,.016),(0,.016)],(gx+.022,gy,z),(1,0,0),'pred',14)
    m.cyl((gx,gy,zb+1.53),(gx,gy,zb+2.87),.0075,'lensd',10); [m.rod((gx+.0,gy+s*.016,zb+1.53),(gx+.0,gy+s*.016,zb+2.87),.003,'brass') for s in (-1,1)]
    pipe(m,[(cx,cy,zb-d+.03),(cx,cy,.30),(cx+R+.55,cy,.30)],.055,'pipew',18); flange(m,(cx+R*.62,cy,.30),(1,0,0),.055,.105,.016,'pipew',8,24); O.add(m,lmrun)
tank('Tank_A',1.55,8.1,1.05,.95,4.1,'tankp',False); tank('Tank_B',1.55,11.0,1.05,.95,4.1,'alu',True)
m=Mod('Tank_Pipes'); 
for y in (8.1,11.0): pipe(m,[(3.15,y,.30),(3.42,y,.30),(3.42,y,.30)][:2],.055,'pipew',18)
pipe(m,[(3.42,11.42,.30),(3.42,7.0,.30),(3.42,7.0,.0)],.055,'pipew',18,.11); m.lathe([(.057,0),(.100,0),(.100,.008),(.059,.012)],(3.42,7.0,0),(0,0,1),'steelw',28); flange(m,(3.42,9.5,.30),(0,1,0),.055,.105,.016,'pipew',8,24)      # goes under the floor: the way past the tanks stays free
for x,y in ((3.42,8.9),(3.42,10.4)): m.box(x-.05,x+.05,y-.05,y+.05,0,.236,'cabd',.004,'-z')
pipe(m,[(1.55,8.1,4.37),(1.55,8.1,4.75),(1.55,11.0,4.75),(1.55,11.0,4.37)],.045,'pipew',16); pipe(m,[(1.55,9.55,4.75),(1.55,9.55,5.15),(.10,9.55,5.15)],.045,'pipew',16); O.add(m,lmrun)
# ---------------------------------------------------------------- headers along the south and the east wall of the hall, down to the pit
m=Mod('Hall_Pipes'); 
for y,z,r,mat,xe in ((.30,3.55,.095,'pipew',17.99),(.27,3.28,.060,'pipea',17.99),(.25,3.06,.035,'pipeo',17.99)):
    pipe(m,[(.0,y,z),(xe,y,z)],r,mat,20)
    for x in (1.5,4.5,7.6,10.4,13.5,16.6): flange(m,(x,y,z),(1,0,0),r,r+.045,.014,mat,8,24) if r>.05 else m.lathe([(r+.001,0),(r+.010,.002),(r+.010,.03),(r+.001,.032)],(x,y,z),(1,0,0),mat,16)
pipe(m,[(9.4,.30,3.55),(9.4,.30,2.9),(9.4,.13,2.9),(9.4,.13,.0)],.045,'pipew',16,.075); pipe(m,[(10.9,.27,3.28),(10.9,.27,2.7),(10.9,.11,2.7),(10.9,.11,.0)],.030,'pipea',14,.07)      # down through the floor, out of the way
for x,y,r in ((9.4,.13,.045),(10.9,.11,.030)): m.lathe([(r+.002,0),(r+.040,0),(r+.040,.008),(r+.004,.012)],(x,y,0),(0,0,1),'steelw',28); [m.box(x-r-.012,x+r+.012,.0,y+.002,z-.012,z+.012,'steelw',.002,'-y') for z in (.9,2.1)]
pipe(m,[(8.72,5.50,-.9),(8.72,5.60,-.9),(8.72,5.60,-1.755),(8.72,7.96,-1.755),(8.72,7.96,-.655),(8.72,8.165,-.655)],.030,'pipew',14,.07); m.lathe([(.0,-.058),(.026,-.058),(.030,-.050),(.030,.030),(.034,.032),(.034,.058),(.022,.064),(.0,.064)],(8.78,8.18,-.655),(0,0,1),'cast',20); m.cyl((8.72,8.18,-.655),(8.78,8.18,-.655),.030,'pipew',14,0,(1,1)); m.lathe([(.033,-.016),(.040,-.012),(.040,.012),(.033,.016)],(8.72,8.10,-.655),(0,1,0),'steelw',20)
for q in (((10.21,7.665,-.72),(10.21,7.53,-.72),(10.21,7.53,-1.80)),): pipe(m,list(q),.031,'steelw',16,.085); m.lathe([(.0315,.0),(.041,.002),(.041,.030),(.0315,.034)],(10.21,7.648,-.72),(0,-1,0),'cast',20); m.lathe([(.033,0),(.066,0),(.066,.009),(.035,.013)],(10.21,7.53,-1.80),(0,0,1),'steelw',24)      # the motor's cable goes into a pipe in the floor
m.lathe([(.032,0),(.070,0),(.070,.008),(.034,.012)],(8.72,5.50,-.9),(0,1,0),'steelw',24)      # and out of the pit's wall to the bearing
O.add(m,lmrun); m=Mod('Pipe_Brackets')
for x in (.7,3.0,6.0,9.0,12.0,15.0,17.4): m.box(x-.025,x+.025,.0,.012,2.95,3.75,'steelw',.002,'-y'); [m.box(x-.02,x+.02,.012,.42,z-.02,z,'steelw',.002) for z in (3.452,3.218,3.023)]; [ring(m,(x,y,z),(1,0,0),r+.003,.004,'steel',24,5) for y,z,r in ((.30,3.55,.095),(.27,3.28,.060),(.25,3.06,.035))]
O.add(m)
# ---------------------------------------------------------------- gallery: the water main with its two valves' seats, risers, the small lines, the duct
m=Mod('Gallery_Main'); GY,GZ,GR=19.50,1.12,.150; segs=[(25.99,22.6),(22.6,20.3),(20.3,18.9325),(18.2675,16.6),(16.6,15.2225),(14.7775,12.3),(12.3,9.2),(9.2,6.0)]
for a,b in segs: m.cyl((a,GY,GZ),(b,GY,GZ),GR,'pipew',32,0,(0,0))
for x in (22.6,16.6,12.3,9.2): flange(m,(x,GY,GZ),(1,0,0),GR,.225,.022,'pipew',12,36)
for x in (18.945,18.255,15.235,14.765): m.lathe([(GR,-.0125),(.222,-.0125),(.225,-.0095),(.225,.0095),(.222,.0125),(GR,.0125)],(x,GY,GZ),(1,0,0),'pipew',36)
pipe(m,[(6.0,GY,GZ),(5.2,GY,GZ),(5.2,GY,.0)],GR,'pipew',32,.34); m.lathe([(GR+.002,.0),(GR+.08,.0),(GR+.08,.012),(GR+.004,.016)],(5.2,GY,0),(0,0,1),'steelw',36); pipe(m,[(20.3,GY,GZ),(20.3,GY,GZ+.40)],.075,'pipea',22); m.lathe([(.075,-.022),(.128,-.018),(.128,0),(.075,0)],(20.3,GY,GZ+.40),(0,0,1),'pipea',32); O.add(m,lmrun)
m=Mod('Gallery_Lines')
for y,z,r,mat in ((19.80,2.30,.075,'pipea'),(19.82,2.08,.050,'pipeo'),(19.84,2.52,.038,'pipew')):
    pipe(m,[(25.99,y,z),(.01,y,z)],r,mat,18)
    for x in (24.2,21.4,17.4,14.2,11.0,7.8,4.4,1.8): m.lathe([(r+.001,-.02),(r+.012,-.018),(r+.012,.018),(r+.001,.02)],(x,y,z),(1,0,0),mat,18)
pipe(m,[(20.3,GY,GZ+.62),(20.3,GY,2.30),(20.3,19.80,2.30)],.075,'pipea',22,.16); m.lathe([(.075,0),(.128,0),(.128,.018),(.075,.022)],(20.3,GY,GZ+.62),(0,0,1),'pipea',32); 
for y,z,r,mat in ((16.52,2.28,.060,'pipew'),(16.50,2.10,.045,'pipea')):
    pipe(m,[(25.99,y,z),(23.05,y,z),(23.05,y,2.62),(20.95,y,2.62),(20.95,y,z),(14.25,y,z),(14.25,y,2.66),(11.75,y,2.66),(11.75,y,z),(.01,y,z)] if r>.05 else [(25.99,y,z),(22.92,y,z),(22.92,y,2.46),(21.08,y,2.46),(21.08,y,z),(14.12,y,z),(14.12,y,2.52),(11.88,y,2.52),(11.88,y,z),(.01,y,z)],r,mat,18,.12)
O.add(m,lmrun); m=Mod('Gallery_Brackets')
for x in (25.2,23.2,21.2,19.4,17.0,13.6,11.4,8.4,6.4,3.6,1.0):
    m.box(x-.022,x+.022,19.985,20.,1.9,2.72,'steelw',.002,'+y'); [m.box(x-.018,x+.018,19.70,19.985,z-.018,z,'steelw',.002) for z in (2.222,2.028,2.480)]
    m.box(x-.022,x+.022,16.30,16.315,1.98,2.45,'steelw',.002,'-y') if not (20.8<x<23.2 or 11.6<x<14.4) else None
for x in (25.0,23.4,21.4,17.5,13.6,10.7,7.6):
    m.box(x-.05,x+.05,GY-.10,GY+.10,0,.02,'cabd',.003,'-z'); m.box(x-.035,x+.035,GY-.045,GY+.045,.02,GZ-GR-.012,'cabd',.004); m.box(x-.045,x+.045,GY-.16,GY+.16,GZ-GR-.012,GZ-GR+.012,'cabd',.004); m.tube([V((x,GY,GZ))+V((0,math.cos(a),math.sin(a)))*(GR+.007) for a in [PI*i/14 for i in range(15)]],.006,'steel',8); [m.cyl((x,GY+s*(GR+.007),GZ),(x,GY+s*(GR+.007),GZ-GR-.03),.006,'steel',8) for s in (-1,1)]
O.add(m)
m=Mod('Gallery_Duct'); y0,y1,z0,z1=17.55,18.15,2.36,2.70; FL=(2.35,2.95)
L=[.0,2.2,3.4,4.9,6.4,7.9,9.4,10.9,12.4,13.9,15.4,16.9,18.4,19.9,21.4,22.9,24.4,26.]
for a,b in zip(L,L[1:]):
    for ax,at,s,h,mt in (('y',y0,-1,(z0,z1),'galv'),('y',y1,1,(z0,z1),'galv')): face(m,ax,at,s,a,b,*h,mt)
    face(m,'z',z1,1,a,b,y0,y1,'galv'); face(m,'z',z0,-1,a,b,y0,y1,'galv',[(*FL,y0+.09,y1-.09)])
    if a: [m.box(*q,'steelw',.0015) for q in ((a-.016,a+.016,y0-.028,y1+.028,z0-.028,z0),(a-.016,a+.016,y0-.028,y1+.028,z1,z1+.028),(a-.016,a+.016,y0-.028,y0,z0,z1),(a-.016,a+.016,y1,y1+.028,z0,z1))]; [m.cyl((a,y,z1+.028),(a,y,3.2),.005,'steelw',8,0,(0,0)) for y in (y0-.015,y1+.015)]
for ax,at,s,a,b in (('x',FL[0],1,y0+.09,y1-.09),('x',FL[1],-1,y0+.09,y1-.09),('y',y0+.09,1,*FL),('y',y1-.09,-1,*FL)): face(m,ax,at,s,a,b,z0,z0+.05,'galv')
face(m,'z',z0+.30,-1,FL[0]-.6,FL[1]+.6,y0+.02,y1-.02,'void'); O.add(m,lmuv)
write(O,'Pla_Mach')
