"""Memory Station: the equipment. Every function returns a stkit.Mod. lod 0 = near, 1 = far (flagged polygons only)."""
import math, random
from mathutils import Vector as V
from stkit import *
PI=math.pi
def plaque(m,x0,x1,z0,z1,y,t,cell,rim=0.,side='black'):
    """a real plate of thickness t on a face at y (facing -y): closed sides, the picture is its front face"""
    q=y-t; m.box(x0,x1,q,y,z0,z1,side,0,'+y-y')
    if rim:
        for a,b,c,d in ((x0,x1,z0,z0+rim),(x0,x1,z1-rim,z1),(x0,x0+rim,z0+rim,z1-rim),(x1-rim,x1,z0+rim,z1-rim)): m.quad((a,q,c),(b,q,c),(b,q,d),(a,q,d),side)
        x0+=rim; x1-=rim; z0+=rim; z1-=rim
    m.sheet((x0,q,z0),(x1,q,z0),(x1,q,z1),(x0,q,z1),SHEET[cell])
def handle_unit(m,x,z,y,on):
    """rotary isolator on a door at (x, y, z), facing -y"""
    plaque(m,x-.058,x+.058,z-.058,z+.058,y,.0045,'iso')
    m.lathe([(.034,0),(.034,.010),(.031,.013),(.026,.013),(.026,.030),(.024,.032),(0,.032)],(x,y-.0045,z),(0,-1,0),'black',24)
    with m.at((x,0,z)):
        a=(.0115,.047) if on else (.047,.0115); m.box(-a[0],a[0],y-.056,y-.030,-a[1],a[1],'black',.005)
        if on: m.box(-.0025,.0025,y-.0572,y-.0555,.012,.042,'white',0)
        else: m.box(-.042,-.012,y-.0572,y-.0555,-.0025,.0025,'white',0)
def lamp(m,x,z,y,mat,r=.0112):
    m.lathe([(r+.0055,0),(r+.0055,.006),(r+.003,.009),(r+.0005,.009)],(x,y,z),(0,-1,0),'steel',18); m.lathe([(r,.007),(r,.015),(r*.8,.0185),(r*.4,.0205),(0,.021)],(x,y,z),(0,-1,0),mat,16)
def fastener(m,x,z,y): m.lathe([(.0125,0),(.0125,.004),(.0105,.006),(0,.006)],(x,y,z),(0,-1,0),'steel',16); m.box(x-.008,x+.008,y-.0068,y-.0058,z-.0014,z+.0014,'dark',0)
def hinge(m,x,z,y): m.cyl((x,y,z-.032),(x,y,z-.001),.0062,'steel',10,.001); m.cyl((x,y,z+.001),(x,y,z+.032),.0062,'steel',10,.001); m.box(x+.002,x+.026,y+.002,y+.0075,z-.026,z+.026,'steel',.001,'+y')
def louvres(m,x0,x1,z0,z1,y,mat,pitch=.045):
    n=max(1,int((z1-z0)/pitch)); 
    for i in range(n):
        z=z0+(i+.5)*(z1-z0)/n; h=pitch*.62; pr=[(0,0),(.0,h),(-.003,h),(-.0125,.010),(-.0145,.0045),(-.013,0)]; m.part(keep=False)
        N=5; m.extr([(a*-1,b) for a,b in pr],(x0,y,z-h/2),(x1,y,z-h/2),(0,0,1),mat,edge=.01) if False else None
        P=[(x0,y,z+h/2),(x1,y,z+h/2),(x1-.004,y-.013,z-h/2+.004),(x0+.004,y-.013,z-h/2+.004)]; nn=(V(P[1])-V(P[0])).cross(V(P[2])-V(P[1])).normalized(); nn=nn if nn.y<0 else -nn; P=P if (V(P[1])-V(P[0])).cross(V(P[2])-V(P[1])).y<0 else P[::-1]; m.poly(P,[nn]*4,[(p[0],p[2]) for p in P],mat)
        Q=[(x0+.004,y-.013,z-h/2+.004),(x1-.004,y-.013,z-h/2+.004),(x1-.004,y+.004,z-h/2+.001),(x0+.004,y+.004,z-h/2+.001)]; m.poly(Q[::-1],[V((0,0,-1))]*4,[(p[0],p[2]) for p in Q[::-1]],'void')
        for a,b,s in ((x0,x0+.004,-1),(x1,x1-.004,1)): T=[(a,y,z+h/2),(b,y-.013,z-h/2+.004),(b,y+.0,z-h/2+.004)]; T=T if (V(T[1])-V(T[0])).cross(V(T[2])-V(T[1])).x*s>0 else T[::-1]; m.poly(T,[V((s,0,0))]*3,[(p[1],p[2]) for p in T],mat)
    m.part(keep=True)
W,D,H=.60,.60,2.25
LAY={'A':[(.40,'vent'),(.36,1),(.36,2),(.36,3),(.36,4),(.31,'meter')],'B':[(.40,'vent'),(.54,5),(.54,6),(.36,7),(.31,'meter')],'C':[(.72,'incomer'),(.36,20),(.36,8),(.36,9),(.35,'vent2')],'D':[(.40,'vent'),(.36,10),(.36,'open'),(.36,16),(.36,12),(.31,'blank')]}
def mcc(kind,seed):
    """one motor control section, 0.6 x 0.6 x 2.25 m, front at y = 0, body behind it"""
    m=Mod('MCC_'+kind); r=random.Random(seed); g=.0025; op=[h for h,k in LAY[kind] if k=='open']
    m.box(.0,W,.03,D,.0,.10,'dark',0,'-z+z-x+x+y'); m.box(.02,W-.02,.012,.03,.012,.088,'dark',.003,'+y')
    # carcass. The open bay keeps a real hole in the front
    z=.105; zs=[]
    for h,k in LAY[kind]: zs.append((z,z+h,k)); z+=h
    m.dens=.22     # the carcass is only seen through the gaps
    if not op: m.box(g,W-g,.0,D,.10,H,'cab',.0,'-z+z-x+x+y')
    else:
        a,b=[(p,q) for p,q,k in zs if k=='open'][0]; a+=.006; b-=.006; x0,x1=.112,W-.018
        m.box(g,W-g,.0,D,.10,a,'cab',.0,'-z+z-x+x+y'); m.box(g,W-g,.0,D,b,H,'cab',.0,'-z+z-x+x+y'); m.box(g,x0,.0,D,a,b,'cab',0,'-z+z-x+x+y'); m.box(x1,W-g,.0,D,a,b,'cab',0,'-z+z-x+x+y'); m.dens=.7; m.box(x0,x1,.33,D,a,b,'in',0,'-z+z-x+x+y')
        for q,n in ((x0,1),(x1,-1)): m.quad(*(((q,.0,a),(q,.33,a),(q,.33,b),(q,.0,b)) if n>0 else ((q,.33,a),(q,.0,a),(q,.0,b),(q,.33,b)))[::-1 if False else 1],'in')
        m.quad((x0,.0,a),(x1,.0,a),(x1,.33,a),(x0,.33,a),'in'); m.quad((x0,.33,b),(x1,.33,b),(x1,.0,b),(x0,.0,b),'in'); m.part(keep=False)
        # what is left inside: back plate, two rails, three contactors, breaker, terminals, loose wires
        zc=(a+b)/2; m.box(x0+.03,x1-.03,.322,.328,a+.025,b-.025,'plate',.002,'+y')
        for q in (zc+.075,zc-.085): m.box(x0+.04,x1-.04,.312,.321,q-.017,q+.017,'steel',.001,'+y')
        for i in range(3):
            q=x0+.075+i*.085; m.box(q-.034,q+.034,.245,.315,zc+.03,zc+.125,'black',.004); m.box(q-.025,q+.025,.228,.246,zc+.05,zc+.105,'dark',.004,'+y'); 
            for j in (-1,0,1): m.bolt((q+j*.019,.2445,zc+.118),(0,-1,0),.0045,.003,washer=False); m.bolt((q+j*.019,.2445,zc+.036),(0,-1,0),.0045,.003,washer=False)
        m.box(x0+.32,x1-.05,.24,.315,zc+.02,zc+.13,'label',.004); m.box(x0+.345,x1-.085,.222,.241,zc+.055,zc+.08,'black',.003)
        for i in range(14): q=x0+.055+i*.024; m.box(q-.0105,q+.0105,.272,.315,zc-.115,zc-.055,'label' if i%5 else 'warn',.002); m.bolt((q,.2715,zc-.07),(0,-1,0),.0045,.002,washer=False)
        for i in range(11):
            q=x0+.055+(i*1.27+.3)*.024; e=x0+.05+i*.028; m.tube(smooth([(e,.262,zc+.034),(e+r.uniform(-.01,.01),.235+r.uniform(0,.02),zc-.0),(q+.01,.25,zc-.03),(q,.275,zc-.056)],4),.0024,r.choice(('rubber','cbl_r','cbl_b','rubber')),6)
        for i in range(6): q=x0+.06+i*.055; m.tube(smooth([(q,.276,zc-.112),(q+r.uniform(-.02,.02),.24-.02*i%.05,a+.05),(q+r.uniform(-.03,.05),.15+r.uniform(-.05,.05),a+.022),(q+r.uniform(.0,.08),.08+r.uniform(-.05,.05),a+.006)],5),.0028,r.choice(('rubber','cbl_b','cbl_o')),6)
        m.part(keep=True)
    m.dens=1.
    # wireway cover on the hinge side
    m.box(.012,.098,-.020,.0,.112,H-.014,'cab',.004,'+y'); m.part(keep=False)
    for q in (.17,.85,1.5,2.18): fastener(m,.055,q,-.020)
    m.part(keep=True)
    for a,b,k in zs:
        x0,x1=.108,W-.012; cz=(a+b)/2; F=-.022
        if k=='open':     # this door hangs open on its hinges
            with m.at((x0+.004,-.004,0),-math.radians(112)): m.box(0,x1-x0,-.018,.004,a+.004,b-.004,'cab',.004); handle_unit(m,.30*W,cz,-.018,False); m.part(keep=False); m.box(.02,x1-x0-.02,.004,.007,a+.02,b-.02,'in',0,'-y'); m.part(keep=True)
            m.part(keep=False); [hinge(m,x0+.002,q,-.012) for q in (a+.06,b-.06)]; m.part(keep=True); continue
        m.box(x0,x1,F,0,a+.004,b-.004,'cab',.0045,'+y'); m.part(keep=False)
        for q in (a+.065,b-.065): hinge(m,x0-.003,q,F+.004)
        for q in ((a+.045,b-.045) if b-a<.5 else (a+.05,cz,b-.05)): fastener(m,x1-.034,q,F)
        m.part(keep=True)
        if isinstance(k,int):
            on=k in (1,9,18); x=x0+.115; handle_unit(m,x,cz,F,on); q=x0+.285; plaque(m,q-.075,q+.135,cz+.026,cz+.099,F,.0025,f'c{k}'); m.part(keep=False)
            for i,c in enumerate(('lens_r','lens_g','lens_a')): lamp(m,q-.045+i*.062,cz-.028,F,c)
            for i,c in enumerate(('btn_g','btn_r')): lamp(m,q+.150 if False else q-.045+i*.062+.031,cz-.085,F,c,.0125)
            m.part(keep=True)
        elif k in ('vent','vent2'): louvres(m,x0+.06,x1-.075,a+.07,b-.06,F,'cab')
        elif k in ('meter','incomer'):
            for i,(q,d) in enumerate(((x0+.115,'dialA0' if kind=='B' else 'dialA'),(x0+.265,'dialV0' if kind=='B' else 'dialV'))):
                w=.0525; zz=cz if k=='meter' else b-.13; plaque(m,q-w,q+w,zz-w,zz+w,F,.012,d,.0075)
            if k=='incomer': 
                handle_unit(m,x0+.12,cz-.12,F,True); q=x0+.285; plaque(m,q-.075,q+.135,cz-.112,cz-.039,F,.0025,'c18'); plaque(m,x0+.30,x0+.42,a+.05,a+.158,F,.002,'volt')
        elif k=='blank': plaque(m,x0+.13,x0+.342,cz-.055,cz+.055,F,.002,'danger')
    m.part(keep=False)
    for q in (.09,W-.09): m.lathe([(.017,0),(.017,.006),(.009,.006),(.009,.012)],(q,D/2,H),(0,0,1),'steel',12); m.tube([(q+.02*math.cos(t*PI/8),D/2,H+.03+.02*math.sin(t*PI/8)) for t in range(-4,13)],.0045,'steel',8)
    return m
def mcc_end(side=-1):
    """painted end plate and the bus duct cap that close a row. side: -1 left end (outside towards -x), 1 right end. The row starts at x = 0"""
    m=Mod('MCC_End' if side<0 else 'MCC_End_R'); m.dens=.6; o=side*.0205; m.box(side*.0005,o,-.004,D+.002,.0,H+.001,'cab',.004,'-z'); m.box(side*.0005,side*.0125,.026,.444,H-.002,H+.174,'cab',.003,'-z')
    for z in (.2,.9,1.6,2.1):
        for y in (.05,D-.05): m.bolt((o,y,z),(side,0,0),.008,.006)
    for y in (.06,.41):
        for z in (H+.035,H+.135): m.bolt((side*.0125,y,z),(side,0,0),.006,.005)
    return m
def busduct():
    """horizontal cable duct on top of the row, one section long"""
    m=Mod('MCC_Duct'); m.dens=.5; m.box(0,W,.034,.436,H,H+.1655,'dark',0,'-z+y-x+x'); m.box(.0015,W-.0015,.03,.44,H,H+.17,'cab',.004,'-z+y-x+x'); m.box(.02,W-.02,.022,.03,H+.018,H+.152,'cab',.003,'+y'); m.part(keep=False)
    for x in (.05,W-.05):
        for z in (H+.035,H+.135): m.bolt((x,.022,z),(0,-1,0),.006,.005)
    m.part(keep=True); return m
# ---------------------------------------------------------------------------------------------- door
DW,DH=1.12,2.25
def door_frame():
    m=Mod('Door_Frame'); w,h=DW,DH; F='frame'
    # pressed steel frame with a stop, set in the recess; wall plate around it
    for s in (-1,1):
        a,b=sorted((s*w/2,s*(w/2+.13))); m.box(a,b,-.09,.36,0,h+.13,F,.006,'-z+z'); a,b=sorted((s*(w/2-.018),s*(w/2+.002))); m.box(a,b,.004,.05,0,h,F,.003,'-z'); a,b=sorted((s*(w/2+.13),s*(w/2+.31))); m.box(a,b,-.026,.02,0,h+.34,F,.005,'-z+y')
        for z in (.22,.80,1.38,1.96,2.42): m.bolt((s*(w/2+.225),-.026,z),(0,-1,0),.016,.013)
    m.box(-w/2-.13,w/2+.13,-.09,.36,h,h+.13,F,.006); m.box(-w/2,w/2,.004,.05,h-.018,h+.002,F,.003); m.box(-w/2-.13,w/2+.13,-.026,.02,h+.13,h+.34,F,.005,'+y'); m.box(-w/2,w/2,-.09,.36,0,.018,'steelw',.004,'-z')
    for x in (-.50,.50): m.bolt((x,-.026,h+.235),(0,-1,0),.016,.013)
    m.box(-.225,.225,-.034,-.026,h+.143,h+.327,'steelw',.002,'+y')
    for x in (-.203,.203): m.bolt((x,-.034,h+.235),(0,-1,0),.0065,.005,washer=False)
    # keeps for the hinges and the lock
    for z in (.32,1.12,1.92): m.box(-w/2-.05,-w/2+.004,-.094,-.089,z-.075,z+.075,'steelw',.002,'+y'); [m.bolt((-w/2-.032,-.094,z+q),(0,-1,0),.007,.005,washer=False) for q in (-.05,0,.05)]
    m.box(w/2-.004,w/2+.05,-.094,-.089,.98,1.20,'steelw',.002,'+y'); return m
def door_leaf():
    """pivot on the hinge line: x = -w/2, y = -.075"""
    m=Mod('Door_Leaf'); w,h=DW,DH; m.dens=1.; y0,y1=-.066,-.002; L='door'
    with m.at((w/2,.075,0)):
        m.box(-w/2+.005,w/2-.005,y0,y1,.022,h-.005,L,.005)
        for a,b in ((.33,.70),(.80,1.30),(1.40,h-.11)):   # pressed panels: raised, with a rounded shoulder
            for yy,s in ((y0,-1),(y1,1)):
                x0,x1=-w/2+.10,w/2-.10; q=yy+s*.011; i=.014; P=[(x0,yy,a),(x1,yy,a),(x1,yy,b),(x0,yy,b)]; Q=[(x0+i,q,a+i),(x1-i,q,a+i),(x1-i,q,b-i),(x0+i,q,b-i)]; n=V((0,s,0)); m.part(); f=(lambda t:t) if s<0 else (lambda t:t[::-1]); m.poly(f(Q),[n]*4,[(p[0],p[2]) for p in f(Q)],L)
                for k in range(4):
                    j=(k+1)%4; e=(V(P[j])-V(P[k])).cross(V((0,1,0))).normalized(); c=(V(P[k])+V(P[j]))/2-V((0,yy,(a+b)/2)); e=e if e.dot(c)>0 else -e; m.poly(f([P[k],P[j],Q[j],Q[k]]),f([(n*.35+e*.94),(n*.35+e*.94),(n*.94+e*.35),(n*.94+e*.35)]),[(p[0],p[2]) for p in f([P[k],P[j],Q[j],Q[k]])],L,f([.6,.6,1.,1.]))
        m.box(-w/2+.035,w/2-.035,y0-.0025,y0,.045,.275,'steelw',.001,'+y'); [m.bolt((x,y0-.0025,z),(0,-1,0),.0055,.003,washer=False) for x in (-w/2+.06,-.17,.17,w/2-.06) for z in (.07,.25)]
        for z in (.32,1.12,1.92):    # three heavy hinges
            for k in range(3): m.cyl((-w/2,-.075,z-.075+k*.0505),(-w/2,-.075,z-.075+k*.0505+.049),.0155,'steel',18,.002)
            m.cyl((-w/2,-.075,z+.076),(-w/2,-.075,z+.088),.011,'steel',14,.004); m.box(-w/2+.010,-w/2+.115,y0-.006,y0,z-.055,z+.055,'steel',.002,'+y'); [m.bolt((-w/2+q,y0-.006,z+e),(0,-1,0),.007,.005,washer=False) for q in (.045,.09) for e in (-.032,.032)]
        x=w/2-.115     # lock case, lever, cylinder
        m.box(x-.042,x+.042,y0-.010,y0,.93,1.23,'steelw',.004,'+y'); [m.bolt((x,y0-.010,z),(0,-1,0),.0055,.003,washer=False) for z in (.95,1.21)]
        m.lathe([(.027,0),(.027,.006),(.024,.009),(.0125,.009),(.0125,.046)],(x,y0-.010,1.13),(0,-1,0),'handle',22); m.tube(arc([(x,y0-.044,1.13),(x,y0-.060,1.13),(x-.150,y0-.060,1.127),(x-.150,y0-.035,1.127)],.016,5),.0105,'handle',12,True)
        m.lathe([(.0165,0),(.0165,.005),(.014,.007),(0,.007)],(x,y0-.010,1.0),(0,-1,0),'steel',20); m.box(x-.0012,x+.0012,y0-.0176,y0-.0168,.992,1.008,'void',0)
        m.box(-.175,.175,y0-.0145,y0-.011,1.505,1.672,'steelw',.001,'+y'); [m.bolt((q,y0-.0145,1.588),(0,-1,0),.0045,.0025,washer=False) for q in (-.163,.163)]
        # closer: arm and body at the top
        m.box(w/2-.50,w/2-.20,y0-.052,y0,h-.095,h-.035,'steelw',.006,'+y')
    return m
def plate(n):
    """enamel number plates of one door: above the frame and on the leaf (two parts, because the leaf opens)"""
    s=str(n); h=DH; a=Mod('Plate_Top_'+s); plaque(a,-.17,.17,h+.154,h+.3155,-.034,.0025,s,side='steelw'); b=Mod('Plate_Leaf_'+s)
    with b.at((DW/2,.075,0)): plaque(b,-.15,.15,1.517,1.6595,-.066-.0145,.0025,s,side='steelw')
    return a,b
