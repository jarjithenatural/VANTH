"""Office of Public Health: every door, machine, lamp and piece of furniture that is new. Front of a part looks to -y, origin on the floor
(wall parts: on the wall's face). blender -b --factory-startup --python health_parts.py -- <project root> [preview.png]     writes Hea_Parts.fbx"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from hkit import *
import json,time; t0=time.time(); CJ=json.load(open(HERE+'/hcells.json')); CE=CJ['signs']; PA=CJ['papers']; ALL=[]; MAPPED=set()
class grain:
    """inside this block the wood grain runs along z (or along y for flat tops) instead of along x"""
    def __init__(s,m): s.m=m
    def __enter__(s): s.a=len(s.m.F)
    def __exit__(s,*a):
        for i in range(s.a,len(s.m.F)): s.m.U[i]=[(v,u) for u,v in s.m.U[i]]
def part(name,mapped=False):
    def d(f):
        m=Mod(name); f(m); ALL.append(m)
        if mapped: MAPPED.add(name)
        return f
    return d
def sign(m,cell,cx,cz,w,y=0.,t=.006,back='black',mat='sign',src=None,h=None):
    q=(src or CE)[cell]; h=h or w*q[3]/q[2]; x0,x1,z0,z1=cx-w/2,cx+w/2,cz-h/2,cz+h/2
    if t: m.box(x0-.002,x1+.002,y-t,y,z0-.002,z1+.002,back,.0015,'+y')
    m.sheet((x0,y-t-.0004,z0),(x1,y-t-.0004,z0),(x1,y-t-.0004,z1),(x0,y-t-.0004,z1),q,mat); return h
def disc(m,cell,c,r,mat='sign',seg=48,f=.99):
    x,y,w,h=CE[cell]; u0,v0,R=(x+w/2)/2048,1-(y+h/2)/2048,w/4096*f; c=V(c); m.part()
    for i in range(seg):
        a,b=2*PI*i/seg,2*PI*(i+1)/seg; P=[c]+[c+V((math.cos(q)*r,0,math.sin(q)*r)) for q in (a,b)]; m.poly(P,[V((0,-1,0))]*3,[(u0,v0)]+[(u0+R*math.cos(q),v0+R*math.sin(q)) for q in (a,b)],mat)
def bolts(m,pts,n,r=.010,h=.008,mat='steel'):
    k=m.keep; m.part(keep=False); [m.bolt(p,n,r,h,mat) for p in pts]; m.part(keep=k)
def frame(m,x0,x1,z0,z1,w,y0,y1,mat,b=.005):
    m.box(x0-w,x0,y0,y1,z0,z1+w,mat,b,'-z'); m.box(x1,x1+w,y0,y1,z0,z1+w,mat,b,'-z'); m.box(x0,x1,y0,y1,z1,z1+w,mat,b,'-x+x')
BOX=lambda m,x,y,z,sx,sy,sz,mat,b=.006,**k:m.box(x-sx/2,x+sx/2,y-sy/2,y+sy/2,z,z+sz,mat,b,**k)
# ================================================================ sealed doors. Origin: middle of the wall (.4 thick), middle of the opening (1.5 x 2.25)
@part('Air_Frame',True)
def f(m):
    for s in (-1,1):
        y0,y1=sorted((s*.2,s*.262)); frame(m,-.75,.75,0,2.25,.17,y0,y1,'frame',.010); m.box(-.75,.75,*sorted((s*.2,s*.25)),2.25,2.42,'frame',.004,'-x+x'); n=(0,s,0)
        bolts(m,[(x,s*.262,z) for x in (-.835,.835) for z in (.12,.55,.98,1.41,1.84,2.27)]+[(x,s*.262,2.335) for x in (-.5,-.17,.17,.5)],n,.014,.012)
        # yellow and black edge, as on everything here that comes down
        for i in range(10): x=-.745+i*.149; m.box(x,x+.0745,*sorted((s*.2505,s*.2525)),2.262,2.292,'yellow',0); m.box(x+.0745,x+.149,*sorted((s*.2505,s*.2525)),2.262,2.292,'black',0)
    for s in (-1,1): m.box(*sorted((s*.75,s*.70)),-.075,-.045,0,2.25,'steel',.003,'-z'); m.box(*sorted((s*.75,s*.70)),.045,.075,0,2.25,'steel',.003,'-z'); m.box(*sorted((s*.75,s*.742)),-.2,-.075,0,2.25,'frame',.002,'-z'); m.box(*sorted((s*.75,s*.742)),.075,.2,0,2.25,'frame',.002,'-z')
    m.box(-.75,.75,-.2,-.06,2.235,2.25,'frame',.002,'+z'); m.box(-.75,.75,.06,.2,2.235,2.25,'frame',.002,'+z'); m.box(-.75,.75,-.075,.075,-.004,.012,'steelw',.004,'-z'); m.box(-.75,.75,-.05,.05,2.246,2.252,'void',0)
@part('Air_Leaf')
def f(m):
    m.box(-.735,.735,-.036,.036,.014,2.30,'door',.006)
    for s in (-1,1):
        n=(0,s,0); a=s*.036
        for x in (-.70,.70): m.box(x-.035,x+.035,*sorted((a,a+s*.012)),.05,2.24,'door',.004)
        for z in (.05,.80,1.55,2.17): m.box(-.665,.665,*sorted((a,a+s*.012)),z,z+.07,'door',.004)
        for x in (-.36,0,.36): m.extr([(-.05,0),(.05,0),(.032,.016),(-.032,.016)],(x,a,.12),(x,a,.80),n,'door',(0,0)); m.extr([(-.05,0),(.05,0),(.032,.016),(-.032,.016)],(x,a,.87),(x,a,1.55),n,'door',(0,0))
        bolts(m,[(x,a+s*.012,z) for x in (-.70,.70) for z in (.14,.46,.7,.96,1.28,1.46,1.70,2.0)],n,.009,.007)
        m.tube(arc([(-.16,a,1.60),(-.16,a+s*.06,1.60),(.16,a+s*.06,1.60),(.16,a,1.60)],.03,5),.013,'steel',12)
    m.box(-.735,.735,-.04,.04,.0,.016,'rubber',.004)
@part('Air_Gauge')       # stands on the wall's face right of the door; origin: middle of the dial
def f(m):
    r=.150; m.box(-.21,.21,-.050,0,-.215,.215,'frame',.012,'+y'); m.lathe([(r*1.14,0),(r*1.14,.030),(r*1.08,.038),(r*1.0,.038),(r*.985,.012)],(0,-.050,0),(0,-1,0),'bronze',56); disc(m,'gauge',(0,-.063,0),r*.985)
    bolts(m,[(x,-.05,z) for x in (-.18,.18) for z in (-.185,.185)],(0,-1,0),.009,.007); m.tube(arc([(-.11,-.028,-.215),(-.11,-.028,-.36),(-.17,-.028,-.36),(-.17,-.028,-.62)],.03,5),.010,'copper',12); m.tube(arc([(.11,-.028,.215),(.11,-.028,.42),(.11,.02,.42)],.03,5),.010,'copper',12)
    m.lathe([(.030,0),(.030,.012),(.022,.018),(.022,.030),(0,.031)],(-.17,-.028,-.60),(0,0,-1),'brass',18)
@part('Air_GaugeGlass')
def f(m): m.lathe([(.148,0),(.147,.003),(.10,.007),(.05,.009),(0,.010)],(0,-.080,0),(0,-1,0),'glass',40)
def needle(name,mat,w,y,L):
    @part(name)
    def f(m): m.part(); P=[(-w*.7,y,-L*.26),(w*.7,y,-L*.26),(w*.5,y,0),(w*.18,y,L),(-w*.18,y,L),(-w*.5,y,0)]; m.poly(P,[V((0,-1,0))]*6,[(p[0],p[2]) for p in P],mat); m.lathe([(.012,0),(.012,.004),(0,.005)],(0,y,0),(0,-1,0),mat,20)
needle('Air_NeedleA','black',.011,-.068,.112); needle('Air_NeedleB','lens_r',.011,-.074,.095)
@part('Air_LeverBase')      # under the gauge; origin: axis of the lever on the wall's face
def f(m):
    m.box(-.105,.105,-.045,0,-.19,.30,'frame',.010,'+y'); m.box(-.018,.018,-.062,-.044,-.15,.25,'black',.002,'+y'); m.lathe([(.062,0),(.062,.034),(.052,.044),(0,.044)],(-.055,-.045,0),(0,-1,0),'steel',28); m.lathe([(.062,0),(.062,.034),(.052,.044),(0,.044)],(.055,-.045,0),(0,-1,0),'steel',28)
    bolts(m,[(x,-.045,z) for x in (-.08,.08) for z in (-.16,.27)],(0,-1,0),.009,.007)
@part('Air_Lever')          # hangs up, is pulled down; turns about x
def f(m): m.cyl((-.10,-.075,0),(.10,-.075,0),.017,'steel',16); m.box(-.014,.014,-.094,-.060,-.02,.23,'steel',.004); m.cyl((0,-.080,.225),(0,-.080,.36),.021,'grip',20,.006); m.lathe([(.021,0),(.027,.008),(.024,.022),(0,.028)],(0,-.080,.355),(0,0,1),'grip',20)
# ================================================================ air cabinet. Origin: wall's face, floor
@part('Air_Cabinet',True)
def f(m):
    m.box(-.36,.36,-.20,0,.86,1.86,'panel',.014,'+y'); m.box(-.335,.335,-.212,-.20,.885,1.835,'panel',.005,'+y'); bolts(m,[(x,-.212,z) for x in (-.315,.315) for z in (.905,1.36,1.815)],(0,-1,0),.008,.006); sign(m,'cab',0,1.745,.58,-.212,.004)
    for i,w in enumerate('ABCDEF'): x=-.265+i*.106; sign(m,'f_'+w,x,1.565,.084,-.212,.004); m.lathe([(.034,0),(.034,.010),(.029,.015),(.024,.015),(.023,.003),(0,.003)],(x,-.212,1.472),(0,-1,0),'bronze',28)
    m.box(-.10,.10,-.222,-.212,.93,1.40,'black',.003,'+y'); m.box(-.016,.016,-.226,-.221,.97,1.36,'void',0); m.lathe([(.062,0),(.062,.028),(.05,.036),(0,.036)],(-.055,-.222,1.12),(0,-1,0),'steel',28); m.lathe([(.062,0),(.062,.028),(.05,.036),(0,.036)],(.055,-.222,1.12),(0,-1,0),'steel',28)
    r=.075; m.lathe([(r*1.12,0),(r*1.12,.018),(r*1.05,.024),(r,.024),(r*.98,.008)],(.225,-.212,1.30),(0,-1,0),'bronze',40); disc(m,'dial',(.225,-.220,1.30),r*.98)
    for x in (-.24,-.12,.0,.12,.24): m.tube([(x,-.10,1.86),(x,-.10,2.85)],.021,'galv',14); m.lathe([(.030,0),(.030,.03),(.024,.034)],(x,-.10,1.86),(0,0,1),'brass',16)
    for z in (2.15,2.62): m.box(-.29,.29,-.125,0,z,z+.028,'steel',.003,'+y')
    m.box(-.34,.34,-.17,0,.80,.86,'frame',.006,'+y'); [m.tube([(x,-.08,.80),(x,-.08,.11)],.016,'galv',12) for x in (-.25,.25)]
@part('Air_Jewel')          # small round lamp before a letter
def f(m): m.lathe([(.0225,0),(.0225,.006),(.0195,.013),(.0125,.0185),(0,.021)],(0,0,0),(0,-1,0),'signal',22)
@part('Air_CabLever')       # turns about x: up lets the air out, down blows it in
def f(m): m.cyl((-.10,-.035,0),(.10,-.035,0),.017,'steel',16); m.box(-.014,.014,-.056,-.020,-.02,.19,'steel',.004); m.cyl((-.075,-.042,.20),(.075,-.042,.20),.018,'grip',18,.005); [m.box(x-.010,x+.010,-.054,-.030,.175,.215,'steel',.003) for x in (-.08,.08)]
@part('Air_CabNeedle')
def f(m): m.part(); P=[(-.004,-.012,-.018),(.004,-.012,-.018),(.001,-.012,.056),(-.001,-.012,.056)]; m.poly(P,[V((0,-1,0))]*4,[(p[0],p[2]) for p in P],'lens_r'); m.lathe([(.008,0),(.008,.004),(0,.005)],(0,-.012,0),(0,-1,0),'black',16)
# ================================================================ the plant: pipes with rings, wheels, blower
RING=dict(A=0,B=1,C=2,D=3,E=4,F=5)
def riser(w,H,name,z0=.0):
    @part(name,True)
    def f(m):
        c='pipe'+w; m.tube([(0,0,z0),(0,0,1.0)],.095,c,28); m.tube([(0,0,1.42),(0,0,H)],.095,c,28)
        for z in (1.0,1.36): m.lathe([(.095,0),(.150,0),(.150,.028),(.095,.028)] ,(0,0,z),(0,0,1),'valve',32); [m.bolt((.125*math.cos(a),.125*math.sin(a),z+.028 if z<1.1 else z),(0,0,1 if z<1.1 else -1),.010,.010) for a in np.arange(0,2*PI,PI/4)]
        m.lathe([(.12,0),(.148,.05),(.155,.165),(.148,.28),(.12,.33)],(0,0,1.03),(0,0,1),'valve',32); m.lathe([(.075,0),(.075,.12),(.055,.13),(.050,.20),(.026,.21),(.026,.24)],(0,-.09,1.195),(0,-1,0),'valve',28); bolts(m,[(.064*math.cos(a),-.21,1.195+.064*math.sin(a)) for a in (.8,2.3,3.9,5.5)],(0,-1,0),.008,.008)
        for j in range(RING[w]): m.lathe([(.095,0),(.107,.004),(.107,.041),(.095,.045)],(0,0,1.62+j*.075),(0,0,1),'ring'+w,32)
        for z in ((2.5,3.6) if H>3.8 else (2.35,)): m.lathe([(.095,0),(.118,0),(.118,.05),(.095,.05)],(0,0,z),(0,0,1),'steel',28); m.box(-.02,.02,.09,.30,z+.005,z+.045,'steel',.003)
        sign(m,'f_'+w,0,2.16,.13,-.10,.005)
for w in 'ABCDEF': riser(w,4.42,'Riser_'+w)
riser('B',2.86,'Riser_B_low')
@part('Wheel')               # turns about y
def f(m):
    n=26; m.tube([(.20*math.cos(2*PI*i/40),-.02,.20*math.sin(2*PI*i/40)) for i in range(41)],.016,'wheel',12); m.lathe([(.040,0),(.040,.045),(.030,.05),(0,.05)],(0,.01,0),(0,-1,0),'wheel',22); m.lathe([(.018,0),(.018,.02),(0,.022)],(0,-.04,0),(0,-1,0),'steel',6,True)
    for k in range(5): a=2*PI*k/5; d=V((math.cos(a),0,math.sin(a))); m.tube([d*.03+V((0,-.012,0)),d*.11+V((0,-.026,0)),d*.19+V((0,-.02,0))],.0115,'wheel',10)
@part('Chain')               # wheel that is chained, with its tag
def f(m):
    r=random.Random(3)
    for i in range(26):
        a=PI*.15+i*.17; R=.17+.03*math.sin(i*1.3); c=V((R*math.cos(a),-.055+.02*math.sin(i),R*math.sin(a)-.03)); 
        with m.at(m=TR(c)@Matrix.Rotation(-a,4,'Y')@Matrix.Rotation(PI/2*(i%2),4,'Z')): m.tube([(.011*math.cos(2*PI*k/10),0,.019*math.sin(2*PI*k/10)) for k in range(11)],.0042,'steelw',6)
    m.box(-.03,.03,-.10,-.075,-.30,-.235,'brass',.006); m.tube([(-.018,-.0875,-.235),(-.018,-.0875,-.20),(0,-.0875,-.185),(.018,-.0875,-.20),(.018,-.0875,-.235)],.005,'steel',8)
    with m.at(m=TR((.05,-.085,-.36))@Matrix.Rotation(.13,4,'Y')): sign(m,'tag_e',0,-.05,.20,0,.0015,'wood')
@part('Blower',True)
def f(m):
    # scroll housing: a spiral, two side plates, the outlet that goes up into the header
    def sp(a): return .62+.30*a/(2*PI)
    c=V((0,0,1.18)); n=56; O=[c+V((sp(2*PI*i/n)*math.cos(2*PI*i/n),0,sp(2*PI*i/n)*math.sin(2*PI*i/n))) for i in range(n+1)]; y0,y1=-.42,.36; m.chart()
    l=0
    for i in range(n):
        a,b=O[i],O[i+1]; q=(b-a).length; N=[(p-c).normalized() for p in (a,b,b,a)]; m.poly([a+V((0,y0,0)),b+V((0,y0,0)),b+V((0,y1,0)),a+V((0,y1,0))],N,[(l,y0),(l+q,y0),(l+q,y1),(l,y1)],'mach'); l+=q
    m.chart(False)
    for y,s in ((y0,-1),(y1,1)):
        for i in range(n): m.poly([c+V((0,y,0)),O[i]+V((0,y,0)),O[i+1]+V((0,y,0))],[V((0,s,0))]*3,[(p.x,p.z) for p in (c,O[i],O[i+1])],'mach')
        m.tube([p+V((0,y,0)) for p in O],.022,'mach',10); bolts(m,[tuple(c+(O[i]-c)*.94+V((0,y+s*.001,0))) for i in range(0,n,4)],(0,s,0),.012,.010)
    m.lathe([(.40,0),(.40,.05),(.36,.06),(.30,.20),(.33,.34),(.35,.35),(.35,.30),(.29,.18),(.28,.02)],(0,y0,1.18),(0,-1,0),'mach',48); m.lathe([(0,0),(.30,0)],(0,y0-.012,1.18),(0,-1,0),'void',32)
    for r in (.10,.17,.24,.31): m.tube([(r*math.cos(2*PI*i/36),y0-.335,1.18+r*math.sin(2*PI*i/36)) for i in range(37)],.004,'steelw',6)
    for a in np.arange(0,PI,PI/4): m.tube([(-.34*math.cos(a),y0-.335,1.18-.34*math.sin(a)),(.34*math.cos(a),y0-.335,1.18+.34*math.sin(a))],.005,'steelw',6)
    m.box(.52,.96,-.36,.30,1.18,2.10,'mach',.012,'-z'); m.box(.48,1.0,-.40,.34,2.10,2.16,'mach',.006); bolts(m,[(x,y,2.16) for x in (.52,.74,.96) for y in (-.37,.31)],(0,0,1),.011,.010)
    # feet, base frame with springs, motor, belt guard
    for x in (-.55,.55): m.extr([(-.10,0),(.10,0),(.06,.5),(-.06,.5)],(x,-.40,.20),(x,.34,.20),(0,0,1),'mach')
    for y in (-.40,.34): m.extr([(-.05,0),(.05,0),(.05,.014),(.006,.014),(.006,.106),(.05,.106),(.05,.12),(-.05,.12),(-.05,.106),(-.006,.106),(-.006,.014),(-.05,.014)],(-1.0,y,.08),(2.35,y,.08),(0,0,1),'frame')
    for x in (-.85,.2,1.2,2.2):
        for y in (-.40,.34): m.box(x-.09,x+.09,y-.09,y+.09,0,.02,'steelw',.003,'-z'); m.tube([(x+.045*math.cos(k*.7),y+.045*math.sin(k*.7),.02+.06*k/40) for k in range(41)],.008,'steelw',7)
    m.lathe([(0,0),(.20,0),(.235,.04),(.235,.60),(.20,.64),(.16,.66),(.16,.74),(0,.74)],(1.62,-.36,.58),(0,1,0),'mach2',40); [m.box(1.62+(.235)*math.cos(a)-.004,1.62+.235*math.cos(a)+.004,-.30,.20,.58+.235*math.sin(a)-.004,.58+.235*math.sin(a)+.03,'mach2',.002) for a in np.arange(.2,3.0,.17)]
    m.box(1.42,1.82,-.30,.20,.20,.36,'mach2',.008,'-z'); m.box(1.50,1.74,-.16,.10,.80,.96,'mach2',.010,'-z'); m.cyl((0,.36,1.18),(0,.52,1.18),.045,'steel',20); m.extr([(-.30,-.30),(.30,-.30),(.36,0),(.30,.30),(-.30,.30),(-.36,0)],(0,.40,1.18),(0,.52,1.18),(0,0,1),'yellow'); m.extr([(-.18,-.18),(.18,-.18),(.22,0),(.18,.18),(-.18,.18),(-.22,0)],(1.62,.40,.58),(1.62,.52,.58),(0,0,1),'yellow'); d=V((1.62,0,-.60)).normalized(); k=V((-d.z,0,d.x)); m.extr([(-.19,-.055),(.19,-.055),(.19,.055),(-.19,.055)],(.26,.46,1.083),(1.45,.46,.643),(0,1,0),'yellow',(0,0))
    sign(m,'cab',-.22,.52,.34,-.4245,.003,h=.073)
@part('Header',True)         # the box that all six pipes stand on
def f(m): m.box(-2.05,2.05,-.28,.28,.34,.86,'duct',.010); [m.box(x-.02,x+.02,-.31,.31,.31,.89,'galv',.004) for x in (-2.0,-1.0,0,1.0,2.0)]; [m.box(x-.05,x+.05,-.22,.22,0,.34,'frame',.006,'-z+z') for x in (-1.6,0,1.6)]; bolts(m,[(x+s*.0,-.31,z) for x in (-2.0,-1.0,0,1.0,2.0) for z in (.36,.6,.84) for s in (0,)],(0,-1,0),.010,.009)
@part('Header_Neck',True)
def f(m): m.box(-.24,.24,-.35,.35,0,.60,'duct',.008,'-z'); m.box(-.28,.28,-.39,.39,0,.03,'galv',.004); [m.tube([(-.25,y,.10+i*.05),(.25,y,.10+i*.05)],.012,'rubber',8) for i in range(5) for y in (-.352,.352)]
# ================================================================ ducts
DW,DH=.52,.36
def ductbody(m,x0,x1,mat='duct'):
    n=max(1,round((x1-x0)/1.0))
    for i in range(n):
        a,b=x0+(x1-x0)*i/n,x0+(x1-x0)*(i+1)/n; e=.012; P=lambda x,y,z:(x,y,z)
        for (y0,z0,y1,z1,ny,nz) in ((-DW/2,0,DW/2,0,0,-1),(DW/2,0,DW/2,DH,1,0),(DW/2,DH,-DW/2,DH,0,1),(-DW/2,DH,-DW/2,0,-1,0)):    # every sheet has a cross pressed into it
            q=[P(a,y0,z0),P(b,y0,z0),P(b,y1,z1),P(a,y1,z1)]; c=V(((a+b)/2,(y0+y1)/2+ny*e,(z0+z1)/2+nz*e))
            for j in range(4): u,v=V(q[j]),V(q[(j+1)%4]); N=(v-u).cross(c-u).normalized(); N=N if N.dot(V((0,ny,nz)))>0 else -N; m.poly([u,v,c],[N]*3,[(p.x,p.y+p.z) for p in (u,v,c)],mat)
        for x in ((a,) if i else ()): flange(m,x)
def flange(m,x,g=.030): 
    for q in ((-DW/2-g,DW/2+g,-g,0),(-DW/2-g,DW/2+g,DH,DH+g),(-DW/2-g,-DW/2,0,DH),(DW/2,DW/2+g,0,DH)): m.box(x-.014,x+.014,*q,'galv',.003)
    k=m.keep; m.part(keep=False); [m.bolt((x-.014,y,z),(-1,0,0),.006,.006) for y in (-DW/2-.015,DW/2+.015) for z in (-.015,DH+.015)]; m.part(keep=k)
@part('Duct_2',True)
def f(m): ductbody(m,0,2.); flange(m,0); [m.box(.99,1.01,y-.01,y+.01,DH,DH+.35,'steel',.002,'-z') for y in (-DW/2-.05,DW/2+.05)]; m.box(.97,1.03,-DW/2-.09,DW/2+.09,-.06,-.032,'galv',.003)
@part('Duct_1',True)
def f(m): ductbody(m,0,1.); flange(m,0)
@part('Duct_End')
def f(m): flange(m,0); m.quad((0,-DW/2,0),(0,DW/2,0),(0,DW/2,DH),(0,-DW/2,DH),'duct')
@part('Duct_Grille')         # hangs under a duct: louvres, number on both sides, hook for the paper strips
def f(m):
    m.box(-.30,.30,-.19,-.16,-.035,0,'white',.004); m.box(-.30,.30,.16,.19,-.035,0,'white',.004); m.box(-.30,-.27,-.16,.16,-.035,0,'white',.004); m.box(.27,.30,-.16,.16,-.035,0,'white',.004); m.quad((-.27,.16,-.001),(.27,.16,-.001),(.27,-.16,-.001),(-.27,-.16,-.001),'void')
    for i in range(9): y=-.14+i*.035; m.extr([(-.013,-.012),(-.011,-.013),(.013,.011),(.011,.013)],(-.27,y,-.018),(.27,y,-.018),(0,0,1),'white')
@part('Strips')              # paper strips: they stand out in the wind of a full wing and hang still in an empty one
def f(m):
    r=random.Random(9)
    for i in range(7):
        x=-.21+i*.07; w=.016; L=r.uniform(.20,.32); n=7; tw=r.uniform(-.5,.5); P=[(x+math.sin(k/n*2+i)*.012*k/n,-.02+.01*math.sin(k*.9+i),-.03-L*k/n,tw*k/n) for k in range(n+1)]
        for a,b in zip(P,P[1:]): q=lambda p,s:(p[0]+s*w*math.cos(p[3]),p[1]+s*w*math.sin(p[3]),p[2]); m.quad(q(b,-1),q(b,1),q(a,1),q(a,-1),'strip',[(p[0],p[2]) for p in (b,b,a,a)])
def grid(m,P,U,mat,R=None,flip=False):
    """a bent sheet: P[i][j] points, smooth normals taken from the neighbours"""
    P=np.array(P,float); du=np.gradient(P,axis=0); dv=np.gradient(P,axis=1); N=np.cross(du,dv); N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-9); N=-N if flip else N; m.part()
    for i in range(P.shape[0]-1):
        for j in range(P.shape[1]-1):
            for k in (((i,j),(i+1,j),(i+1,j+1)),((i,j),(i+1,j+1),(i,j+1))):          # the same diagonal always, so that two sheets close together never cross
                n=(V(P[k[1]])-V(P[k[0]])).cross(V(P[k[2]])-V(P[k[0]])); n=-n if flip else n; m.poly([V(P[q]) for q in k],[V(N[q]) if V(N[q]).dot(n)>0 else n.normalized() for q in k],[U[q[0]][q[1]] for q in k],mat,[R[q[0]][q[1]] for q in k] if R is not None else 0.)
def torn(name,seed,L,drop):
    """a duct that was bent, crushed and pulled apart: thin sheet with dents, and an end that hangs in strips"""
    from mathutils import noise
    @part(name)
    def f(m):
        r=random.Random(seed); c=.022; per=[]                                  # the section: a box with small round corners, one point about every 3.5 cm
        for (x0,z0,x1,z1,cx,cz,a0) in ((-DW/2+c,0,DW/2-c,0,DW/2-c,c,-PI/2),(DW/2,c,DW/2,DH-c,DW/2-c,DH-c,0),(DW/2-c,DH,-DW/2+c,DH,-DW/2+c,DH-c,PI/2),(-DW/2,DH-c,-DW/2,c,-DW/2+c,c,PI)):
            n=max(5,round(math.hypot(x1-x0,z1-z0)/.035)); per+=[(x0+(x1-x0)*i/n,z0+(z1-z0)*i/n) for i in range(n+1)]+[(cx+c*math.cos(a0+PI/2*i/4),cz+c*math.sin(a0+PI/2*i/4)) for i in range(1,4)]
        M=len(per); per.append(per[0]); arcl=[0.]
        for a,b in zip(per,per[1:]): arcl.append(arcl[-1]+math.hypot(b[0]-a[0],b[1]-a[1]))
        cuts=sorted(r.sample(range(3,M-3),7)); cuts=[0]+[q for i,q in enumerate(cuts) if i==0 or q-cuts[i-1]>=3]+[M]; n=round(L/.055); crush=r.uniform(.42,.55)
        def P(s,j,cut,peel,twist):
            t=s/L; y,z=per[j]; cy,cz=0,DH/2; q=math.exp(-((t-crush)/.13)**2); hz=1-.62*q; wy=1+.16*q; y,z=y*wy,cz+(z-cz)*hz                          # flattened where it was bent
            e=noise.noise(V((s*2.1+seed,arcl[j]*2.3,1.7*seed))); d=noise.noise(V((s*6.3,arcl[j]*6.8,seed*3.1))); k=1-abs(noise.noise(V((s*3.4+9,arcl[j]*3.1,seed))))*2; w=min(1,t*3.2); o=V((0,y,z-cz)); o=o.normalized() if o.length else o
            y+=o.y*(e*.060+d*.018-max(0,k-.55)*.060)*w; z+=o.z*(e*.060+d*.018-max(0,k-.55)*.060)*w
            a=drop*2*t/L*.85; tw=twist*t*t; y,z=y*math.cos(tw)-(z-cz)*math.sin(tw),cz+y*math.sin(tw)+(z-cz)*math.cos(tw)      # it hangs and turns
            p=V((s-math.sin(a)*-(z-cz)*.9,y+.10*math.sin(t*4+seed)*t,z-drop*t*t)); u=max(0,(s-(L-.50))/.50); return p+V((-peel*u**3*.30,o.y*peel*u*u*.36,o.z*peel*u*u*.36))+V((0,0,-.02*u*u))
        flange(m,0)
        for a,b in zip(cuts,cuts[1:]):
            peel=r.choice((.15,.35,.7,1.1)); tip=r.uniform(.0,.34); lean=r.uniform(-.5,.5); G=[]; U=[]; R=[]
            for i in range(n+1):
                g=[];u=[];w=[]
                for j in range(a,b+1):
                    e=(j-a)/(b-a); end=L-tip-.05*abs(noise.noise(V((j*.9,seed,3))))-(.16*abs(e-.5-lean*.4)); s=end*i/n; g.append(P(s,j%M if j<M else 0,0,peel,.35 if seed%2 else -.28)); u.append((s,arcl[j])); w.append(min(1,max(0,(i/n-.93)/.07))*.9+.25*(noise.noise(V((s*5,arcl[j]*5,2)))>.28))
                G.append(g);U.append(u);R.append(w)
            grid(m,G,U,'ductp',R,True); I=np.array(G,float); du=np.gradient(I,axis=0); dv=np.gradient(I,axis=1); N=np.cross(du,dv); N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-9); J=I+N*.0022; k=int(n*.62)
            grid(m,J[:k+1],U[:k+1],'void',None,False); grid(m,J[k:],U[k:],'ductp',R[k:],False)
        for s0 in (.55,1.25,1.95):                                         # the joints that went with it
            if s0<L-.55:
                ring=[P(s0,j,0,0,.35 if seed%2 else -.28) for j in range(M)]; c0=sum(ring,V())/M; O=[(q-c0).normalized() for q in ring]
                for w0,w1 in ((-.012,.012),): grid(m,[[ring[j%M]+O[j%M]*h+V((x,0,0)) for j in range(M+1)] for x,h in ((w0,.0),(w0,.026),(w1,.026),(w1,.0))],[[(x,arcl[j]) for j in range(M+1)] for x in (0,.026,.05,.076)],'galv')
torn('Duct_TornA',2,1.7,1.05); torn('Duct_TornB',5,2.4,.42); torn('Duct_TornC',8,2.2,.0)
# ================================================================ lamps
@part('Lamp_Tube')           # corridor lamp: white tray with two tubes, 1.25 m
def f(m):
    m.extr([(-.115,0),(.115,0),(.085,-.055),(-.085,-.055)][::-1],(-.66,0,0),(.66,0,0),(0,0,1),'white'); [m.box(*sorted((s*.66,s*.632)),-.10,.10,-.088,-.02,'white',.004) for s in (-1,1)]
@part('Lamp_Tubes')
def f(m): [m.lathe([(0,0),(.012,0),(.013,.004),(.013,1.226),(.012,1.23),(0,1.23)],(-.615,y,-.073),(1,0,0),'tube',14) for y in (-.042,.042)]
@part('Lamp_Opal')           # hall: glowing square in a bronze frame, sits in a coffer
def f(m):
    for s in (-1,1): m.box(*sorted((s*.82,s*.74)),-.82,.82,-.10,0,'bronze',.006,'+z'); m.box(-.74,.74,*sorted((s*.82,s*.74)),-.10,0,'bronze',.006,'+z-x+x'); 
    m.box(-.012,.012,-.74,.74,-.095,-.05,'bronze',.002); m.box(-.74,.74,-.012,.012,-.095,-.05,'bronze',.002)
@part('Lamp_OpalGlass')
def f(m): m.quad((-.74,.74,-.07),(.74,.74,-.07),(.74,-.74,-.07),(-.74,-.74,-.07),'opal')
@part('Lamp_Cage')           # plant and stores: a bulb behind bars, on the wall
def f(m):
    m.lathe([(.085,0),(.085,.02),(.06,.035),(.06,.07)],(0,0,0),(0,-1,0),'frame',28); [m.tube([(.066*math.cos(a),-.06,.066*math.sin(a)),(.074*math.cos(a),-.13,.074*math.sin(a)),(.055*math.cos(a),-.20,.055*math.sin(a)),(0,-.225,0)],.0035,'steel',6) for a in np.arange(0,2*PI,PI/3)]; m.tube([(.074*math.cos(2*PI*i/24),-.13,.074*math.sin(2*PI*i/24)) for i in range(25)],.0035,'steel',6)
@part('Lamp_CageBulb')
def f(m): m.lathe([(.050,0),(.052,.03),(.050,.08),(.036,.115),(0,.128)],(0,-.07,0),(0,-1,0),'bulb',24)
@part('Lamp_Exit')           # battery lamp with the way to the lift; the only one that stays
def f(m): m.box(-.20,.20,-.07,0,-.075,.075,'frame',.008,'+y'); m.box(-.185,.185,-.074,-.07,-.062,.062,'black',.002,'+y')
for s in ('lift','liftr'):
    @part('Lamp_Exit_'+s)
    def f(m): sign(m,s,0,0,.36,-.0745,0,mat='exit',h=.112)
@part('Lamp_Desk')           # brass foot, green glass shade with a brass rail and a pull chain
def f(m):
    m.lathe([(0,0),(.082,0),(.088,.005),(.088,.012),(.080,.018),(.040,.026),(.020,.034),(.013,.046),(.010,.060),(.010,.205),(.016,.212),(.016,.224),(.010,.231),(.010,.330)],(0,0,0),(0,0,1),'brass',40)
    n,k=30,18; w=.142
    def S(u,a,g=0.): x=-w+2*w*u; e=max(0.,(abs(x)-(w-.040))/.040); q=math.sqrt(max(0.,1-e**2.2))*.55+.45; return V((x,-(.064-g)*q*math.cos(a),.333+(.070-g)*(q if e>0 else 1)*math.sin(a)**.80))
    uv=[[(i/n,j/k) for j in range(k+1)] for i in range(n+1)]; A=[[S(i/n,PI*j/k) for j in range(k+1)] for i in range(n+1)]; B=[[S(i/n,PI*j/k,.004) for j in range(k+1)] for i in range(n+1)]
    f0=(np.cross(np.array(A[1][k//2])-np.array(A[0][k//2]),np.array(A[0][k//2+1])-np.array(A[0][k//2])))[2]<0; grid(m,A,uv,'glassg',None,f0); grid(m,B,uv,'glassg',None,not f0)
    for u in (0,n): m.part(); m.poly(A[u],[V((-1 if u==0 else 1,0,0))]*(k+1),[(u/n,j/k) for j in range(k+1)],'glassg')
    m.tube([(-w-.004,0,.343),(-w-.004,0,.398),(-w+.02,0,.412),(w-.02,0,.412),(w+.004,0,.398),(w+.004,0,.343)],.0035,'brass',10,True); m.lathe([(0,0),(.012,0),(.012,.006),(.006,.010),(.006,.018),(0,.022)],(0,0,.408),(0,0,1),'brass',20)
    for i in range(9): m.lathe([(0,0),(.0022,.0012),(.0022,.0034),(0,.0046)],(.062,-.018,.318-i*.0078),(0,0,1),'brass',8)
    m.lathe([(0,0),(.004,.002),(.0045,.010),(.002,.016),(0,.017)],(.062,-.018,.235),(0,0,1),'brass',12)
# ================================================================ doors
@part('Door_WoodFrame',True)
def f(m):
    for s in (0,1):
        y0,y1=(-.035,.0) if not s else (.30,.335)
        with grain(m): m.box(-.62,-.52,y0,y1,0,2.20,'woodd',.008,'-z'); m.box(.52,.62,y0,y1,0,2.20,'woodd',.008,'-z')
        m.box(-.52,.52,y0,y1,2.10,2.20,'woodd',.008,'-x+x')
    for s in (-1,1): m.box(*sorted((s*.52,s*.505)),.02,.06,0,2.10,'woodd',.003,'-z')
    m.box(-.505,.505,.02,.06,2.085,2.10,'woodd',.003,'+z')
@part('Door_Wood')           # leaf; hinge at x=0, opens to +y (into the room); 1.0 wide
def f(m):
    with grain(m): m.box(.004,1.004,-.022,.022,.012,2.082,'wood',.004)
    for s in (-1,1):
        y=s*.022; m.box(.03,.978,*sorted((y,y+s*.0025)),.03,.27,'brass',.001); bolts(m,[(x,y+s*.0025,z) for x in (.05,.35,.65,.95) for z in (.05,.25)],(0,s,0),.004,.002,'brass')
        with grain(m): [m.box(x-.012,x+.012,*sorted((y,y+s*.009)),.42,1.98,'woodd',.004) for x in (.12,.888)]
        [m.box(.132,.876,*sorted((y,y+s*.009)),z,z+.024,'woodd',.004) for z in (.42,1.06,1.956)]
        m.box(.905,.955,*sorted((y,y+s*.006)),.94,1.16,'brass',.003); m.tube(arc([(.93,y,1.07),(.93,y+s*.055,1.07),(.80,y+s*.055,1.07)],.02,5),.0105,'brass',12,True); m.lathe([(.007,0),(.007,.002),(0,.002)],(.93,y+s*.006,.98),(0,s,0),'black',12)
    [m.cyl((0,-.026,z),(0,-.026,z+.11),.009,'brass',12) for z in (.22,1.02,1.82)]
@part('Door_WoodFallen')     # one that was torn out: split along its middle
def f(m):
    with m.at(m=RX(-PI/2)@TR((0,0,0))):
        with grain(m): m.box(.004,.52,-.022,.022,.012,2.08,'wood',.004); 
        with m.at((.0,.035,.0),.0),grain(m): m.box(.53,1.0,-.022,.022,.06,2.10,'wood',.004)
    r=random.Random(8); [m.box(.50+r.uniform(-.05,.05),.53+r.uniform(-.02,.05),y,y+r.uniform(.05,.2),.0,r.uniform(.03,.07),'woodd',.001) for y in np.arange(.1,2.0,.12)]
@part('Door_SteelFrame',True)
def f(m):
    for y0,y1 in ((-.03,.0),(.30,.33)): frame(m,-.52,.52,0,2.10,.075,y0,y1,'white',.006)
    [m.box(*sorted((s*.52,s*.505)),.02,.06,0,2.10,'white',.003,'-z') for s in (-1,1)]; m.box(-.505,.505,.02,.06,2.085,2.10,'white',.003,'+z')
@part('Door_Steel')
def f(m):
    m.box(.004,1.004,-.022,.022,.012,2.082,'white',.004)
    for s in (-1,1): y=s*.022; m.box(.03,.978,*sorted((y,y+s*.002)),.03,.32,'steelw',.001); m.box(.12,.88,*sorted((y,y+s*.004)),.98,1.03,'steelw',.001); m.box(.905,.955,*sorted((y,y+s*.006)),.94,1.16,'steel',.003); m.tube(arc([(.93,y,1.09),(.93,y+s*.055,1.09),(.80,y+s*.055,1.09)],.02,5),.0105,'steel',12,True)
@part('Door_Iso',True)       # isolation room, shut: frame and leaf in one, with hatch and three bolts. Origin on the wall's face
def f(m):
    frame(m,-.50,.50,0,2.08,.11,-.045,0,'frame',.008); m.box(-.50,.50,-.022,0,.01,2.08,'door',.004,'+y'); [m.box(-.44,.44,-.034,-.022,z,z+.05,'door',.004,'+y') for z in (.10,.74,1.42,1.98)]; [m.box(x-.025,x+.025,-.034,-.022,.15,1.98,'door',.004,'+y') for x in (-.42,.42)]
    m.box(-.17,.17,-.040,-.022,1.12,1.32,'steelw',.004,'+y'); m.box(-.15,.15,-.046,-.040,1.135,1.305,'door',.003,'+y'); m.cyl((-.10,-.052,1.11),(.10,-.052,1.11),.008,'steel',10); m.box(-.03,.03,-.062,-.046,1.285,1.30,'steel',.002)
    for z in (.45,1.02,1.75): m.cyl((.24,-.052,z),(.60,-.052,z),.017,'steel',16); [m.box(x-.022,x+.022,-.074,-.030,z-.028,z+.028,'steelw',.004) for x in (.28,.40,.555)]; m.cyl((.34,-.052,z),(.34,-.115,z),.009,'steel',10)
@part('Door_ColdFrame',True)
def f(m): [frame(m,-.75,.75,0,2.20,.12,y0,y1,'steelw',.010) for y0,y1 in ((-.05,.0),(.40,.45))]; m.box(-.75,.75,.0,.4,-.005,.006,'steelw',.002,'-z')
@part('Door_Cold')           # insulated leaf .14 thick; hinge at x=0; 1.5 wide; the front (to -y) is the corridor's side
def f(m):
    m.box(.01,1.49,-.14,0,.02,2.18,'white',.022); m.box(.10,1.40,-.150,-.140,.12,2.08,'white',.010,'+y'); m.box(.05,1.45,.0,.02,.05,2.15,'rubber',.008,'-y')
    for z in (.35,1.80): m.box(-.03,.62,-.170,-.150,z,z+.09,'steel',.006); bolts(m,[(x,-.17,z+.045) for x in (.08,.25,.42,.57)],(0,-1,0),.010,.008); m.cyl((-.02,-.13,z-.03),(-.02,-.13,z+.12),.028,'steel',18)
    m.box(1.14,1.44,-.172,-.150,.98,1.16,'steel',.008); m.tube(arc([(1.30,-.17,1.07),(1.30,-.25,1.07),(1.30,-.25,1.42)],.05,6),.017,'steel',14,True); m.lathe([(.040,0),(.040,.03),(.03,.036),(0,.036)],(1.30,-.172,1.07),(0,-1,0),'steel',22); sign(m,'d_COLD_STORE',.75,1.62,.42,-.150,.004)
# ================================================================ hall
@part('Reception',True)
def f(m):
    L=2.75
    with grain(m):
        x=-L
        while x<L-.02: m.box(x+.003,min(x+.107,L)-.003,-.32,-.28,.10,1.014,'wood',.007,'+y-z+z'); x+=.107
    m.box(-L,L,-.30,.30,.0,.10,'black',.004,'-z'); m.box(-L-.05,L+.05,-.40,.10,1.06,1.10,'slab',.010); m.box(-L-.02,L+.02,-.34,.06,1.02,1.06,'bronze',.004); m.box(-L,L,-.28,.42,.72,.755,'wood',.005); m.box(-L,L,-.285,-.26,.10,1.02,'black',0,'-z')
    for x in (-L,L-.04): 
        with grain(m): m.box(x,x+.04,-.28,.42,.0,1.02,'wood',.005,'-z')
    for x in (-1.6,-.5,.6,1.7):
        with grain(m): m.box(x-.22,x+.22,-.10,.40,.05,.72,'woodd',.005,'-z+z')
        for z in (.12,.32,.52): m.box(x-.205,x+.205,.40,.412,z,z+.18,'wood',.004,'-y'); m.box(x-.05,x+.05,.412,.424,z+.08,z+.10,'brass',.003)
    m.box(-L-.01,L+.01,-.326,-.318,.50,.53,'bronze',.002)
@part('Bench',True)
def f(m):
    for x in (-.85,0,.85): m.tube(arc([(x,-.24,0),(x,-.24,.40),(x,.20,.40),(x,.32,.88)],.06,6),.018,'bronze',14); m.tube([(x,.20,.40),(x,.24,0)],.018,'bronze',14); m.lathe([(.032,0),(.032,.008),(.02,.012)],(x,-.24,0),(0,0,1),'black',14); m.lathe([(.032,0),(.032,.008),(.02,.012)],(x,.24,0),(0,0,1),'black',14)
    for i in range(5): m.box(-1.05,1.05,-.245+i*.092,-.165+i*.092,.42,.445,'wood',.008)
    for i in range(3): z=.55+i*.11; y=.232+i*.028; m.box(-1.05,1.05,y,y+.022,z,z+.085,'wood',.008)
@part('Gate',True)           # folding gate across the stair, shut: 8.0 x 3.1
def f(m):
    n=34; w=8./n; m.box(-4,4,-.05,.05,3.04,3.10,'gate',.006); m.box(-4,4,-.03,.03,0,.016,'steelw',.003,'-z')
    for i in range(n+1): x=-4+i*w; m.box(x-.010,x+.010,-.014,.014,.016,3.04,'gate',.002,'-z+z')
    for i in range(n):
        x=-4+i*w; s=1 if i%2 else -1
        for z in np.arange(.12,2.7,.62): a,b=((x,z),(x+w,z+.31)) if s>0 else ((x,z+.31),(x+w,z)); m.extr([(-.010,-.002),(.010,-.002),(.010,.002),(-.010,.002)],(a[0],-.018,a[1]),(b[0],-.018,b[1]),(0,-1,0),'gate',(0,0)); m.extr([(-.010,-.002),(.010,-.002),(.010,.002),(-.010,.002)],(a[0],.018,a[1]+.31),(b[0],.018,b[1]+.31 if False else b[1]+.31),(0,1,0),'gate',(0,0))
    m.box(-.09,.09,-.05,.05,1.02,1.26,'steelw',.006); 
    for i in range(16): a=i*.42; c=V((.15*math.cos(a),-.065+.02*math.cos(a*2),1.10+.10*math.sin(a))); 
    m.tube([(.15*math.cos(i*.3),-.06+.03*math.sin(i*.6),1.10+.09*math.sin(i*.3)) for i in range(22)],.010,'steelw',8); m.box(-.035,.035,-.115,-.085,.90,.98,'brass',.008); m.tube([(-.02,-.10,.98),(-.02,-.10,1.02),(0,-.10,1.035),(.02,-.10,1.02),(.02,-.10,.98)],.006,'steel',8)
@part('Plan_Board',True)     # the plan in the hall: enamel 2.2 m wide in a bronze frame, lamp above. Origin: wall, floor
def f(m):
    w=2.2; h=sign(m,'plan',0,1.62,w,-.030,.008,'white','enamel'); z0,z1=1.62-h/2,1.62+h/2
    for s in (-1,1): m.box(*sorted((s*w/2,s*(w/2+.05))),-.055,0,z0-.05,z1+.05,'bronze',.006,'+y'); 
    for z in (z0-.05,z1): m.box(-w/2,w/2,-.055,0,z,z+.05,'bronze',.006,'+y-x+x')
    m.box(-w/2,w/2,-.030,0,z0,z1,'black',0,'+y-y'); [m.tube(arc([(x,-.02,z1+.03),(x,-.02,z1+.20),(x,-.22,z1+.22)],.05,6),.010,'bronze',10) for x in (-.7,.7)]; m.extr([(-.035,0),(.035,0),(.045,-.05),(-.045,-.05)][::-1],(-.85,-.24,z1+.245),(.85,-.24,z1+.245),(0,0,1),'bronze')
@part('Plan_Tube')
def f(m): z=1.62+.70+.19; m.lathe([(0,0),(.011,0),(.012,.004),(.012,1.596),(0,1.60)],(-.8,-.24,z),(1,0,0),'tube',12)
@part('Plan_Flag')           # round window before a wing on the plan: lit when the wing holds air
def f(m): m.lathe([(.026,0),(.026,.012),(.021,.016),(.018,.016)],(0,0,0),(0,-1,0),'bronze',24)
@part('Directory',True)
def f(m): h=sign(m,'dir',0,1.62,.62,-.04,.006,'black'); frame(m,-.31,.31,1.62-h/2,1.62+h/2,.035,-.055,0,'bronze',.005); m.box(-.345,.345,-.055,0,1.62-h/2-.035,1.62-h/2,'bronze',.005,'+y'); m.box(-.31,.31,-.034,0,1.62-h/2,1.62+h/2,'black',0,'+y')
@part('Staff_Board',True)
def f(m): sign(m,'staff',0,1.55,.86,-.02,.018,'wood')
for n,c in (('Poster_1','poster1'),('Poster_2','poster2')):
    @part(n)
    def f(m): h=sign(m,c,0,1.55,.56,-.006,.002,'white'); frame(m,-.28,.28,1.55-h/2,1.55+h/2,.022,-.014,0,'black',.003); m.box(-.302,.302,-.014,0,1.55-h/2-.022,1.55-h/2,'black',.003,'+y')
for n in ('n_door','n_knock','n_low','n_last'):
    @part('Notice_'+n[2:])
    def f(m): h=sign(m,n,0,0,.30,-.001,.0012,'white'); [m.lathe([(.006,0),(.006,.002),(0,.004)],(x,-.002,h/2-.016),(0,-1,0),'brass',10) for x in (-.13,.13)]
for w in 'ABCDEF':
    @part('Wing_'+w)
    def f(m): sign(m,'w_'+w,0,0,.66,-.002,.010,'black','enamel'); bolts(m,[(x,-.0125,z) for x in (-.31,.31) for z in (-.13,.13)],(0,-1,0),.005,.003)
for n in [k for k in CE if k.startswith('d_')]:
    @part('Name_'+n[2:])
    def f(m): sign(m,n,0,0,.30,-.001,.006,'black','enamel')
for i in range(1,7):
    @part(f'Room_{i}')
    def f(m): sign(m,f'no_{i}',0,0,.24,-.001,.006,'black','enamel')
for g in [k for k in CE if k.startswith('g_')]:
    @part('Grille_'+g[2:])
    def f(m): sign(m,g,0,0,.10,-.001,.002,'black')
@part('Clock',True)
def f(m): r=.21; m.lathe([(r*1.1,0),(r*1.1,.05),(r*1.05,.062),(r,.062),(r*.985,.03)],(0,0,0),(0,-1,0),'black',56); disc(m,'clock',(0,-.034,0),r*.985); 
def hand(L,w,a,y,m): d=V((math.sin(a),0,math.cos(a))); s=V((d.z,0,-d.x)); m.part(); P=[-d*L*.2+s*w,-d*L*.2-s*w,d*L-s*w*.6,d*L+s*w*.6]; m.poly([p+V((0,y,0)) for p in P],[V((0,-1,0))]*4,[(p.x,p.z) for p in P],'black')
@part('Clock_Hands')         # 21.14, like every clock in this building
def f(m): hand(.115,.008,2*PI*((9+14/60)/12),-.040,m); hand(.165,.0055,2*PI*14/60,-.044,m); m.lathe([(.012,0),(.012,.012),(0,.014)],(0,-.036,0),(0,-1,0),'black',18)
@part('Clock_Second')        # turns about y
def f(m): m.part(); P=[(-.0016,-.040),(.0016,-.040),(.0010,.170),(-.0010,.170)]; m.poly([V((x,-.0475,z)) for x,z in P],[V((0,-1,0))]*4,P,'lens_r'); m.lathe([(.006,0),(.006,.002),(0,.002)],(0,-.0475,0),(0,-1,0),'lens_r',14)
def suitcase(name,mat,w,h,d):
    @part(name)
    def f(m):
        m.box(-w/2,w/2,-d/2,d/2,.01,h,mat,.022); m.box(-w/2-.002,w/2+.002,-.008,.008,.012,h-.001,'black',.002); [m.box(x-.018,x+.018,-d/2-.004,d/2+.004,.008,h+.003,'leather',.004) for x in (-w*.3,w*.3)]
        m.tube(arc([(-.07,0,h),(-.07,0,h+.05),(.07,0,h+.05),(.07,0,h)],.025,5),.010,'leather',10); [m.box(sx*w/2-.03,sx*w/2+.004*sx if False else sx*w/2+.03,sy*d/2-.03,sy*d/2+.03,z,z+.05,'brass',.006) for sx in (-.94,.94) for sy in (-.94,.94) for z in (.008,h-.056)]
suitcase('Suitcase_1','leatherg',.62,.42,.19); suitcase('Suitcase_2','leather',.48,.34,.16)
@part('Bell')
def f(m): m.lathe([(.05,0),(.05,.008),(.012,.010),(.012,.02),(.045,.022),(.043,.035),(.028,.050),(.006,.055),(.006,.066),(0,.067)],(0,0,0),(0,0,1),'brass',32)
@part('Book')                # visitors' book, open. Origin: middle, on the desk; lies flat, read from -y
def f(m):
    m.box(-.30,.30,-.19,.19,0,.008,'leatherg',.003)
    for s in (-1,1):
        P=[(s*x,z) for x,z in ((.002,.018),(.03,.032),(.10,.034),(.20,.028),(.285,.020))]; q=PA['book']; e=1.5
        for (a,z0),(b,z1) in zip(P,P[1:]):
            A=sorted(((a,z0),(b,z1))); (a,z0),(b,z1)=A; f0,f1=((a-(0 if s>0 else -.285))/.285,(b-(0 if s>0 else -.285))/.285); U=lambda f:(q[0]+e+f*(q[2]-2*e))/2048; v0,v1=1-(q[1]+q[3]-e)/2048,1-(q[1]+e)/2048
            m.quad((a,-.18,z0),(b,-.18,z1),(b,.18,z1),(a,.18,z0),'papers' if s>0 else 'paperb',((U(f0),v0),(U(f1),v0),(U(f1),v1),(U(f0),v1)) if s>0 else None)
        m.box(*sorted((s*.002,s*.285)),-.18,.18,.008,.018,'paperb',.001)
for n in ('memo','log','air','disp','blank'):
    @part('Sheet_'+n)        # lies flat, upper edge at +y
    def f(m): q=PA[n]; w=dict(air=.84,log=.23).get(n,.21); h=w*q[3]/q[2]; b=.0015; k=[(x,y,.0012+b*math.sin(x*21+y*13)) for x,y in ((-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2))]; m.sheet(*k,q,'papers'); m.quad(*[(p[0],p[1],p[2]-.0006) for p in k][::-1],'paperb')
@part('Paper_Pile')
def f(m):
    r=random.Random(5)
    for i in range(9): 
        with m.at((r.uniform(-.012,.012),r.uniform(-.012,.012),i*.006),r.uniform(-.09,.09)): m.box(-.105,.105,-.148,.148,0,.0055,'paperb',.0006)
def litter(name,seed,n,R):
    @part(name)
    def f(m):
        r=random.Random(seed); q=PA['blank']
        for i in range(n):
            a=r.uniform(0,2*PI); d=R*math.sqrt(r.random())
            with m.at((d*math.cos(a),d*math.sin(a),.0015+i*.0007),r.uniform(0,6.28)):
                c=r.uniform(.0,.022); k=[(-.105,-.148,c*r.random()),(.105,-.148,c*r.random()),(.105,.148,c),(-.105,.148,c*r.random())]
                if r.random()<.55: m.sheet(*k,q,'papers')
                else: m.quad(*k,'paperb')
litter('Litter_1',1,14,.9); litter('Litter_2',2,26,1.5); litter('Litter_3',3,8,.6)
# ================================================================ offices
@part('Desk_Director',True)
def f(m):
    m.box(-1.05,1.05,-.48,.48,.72,.765,'wood',.008); m.box(-.62,.62,-.30,.30,.766,.768,'leatherg',.001,'-z')
    for s in (-1,1):
        with grain(m): m.box(*sorted((s*1.0,s*.56)),-.42,.42,.04,.72,'woodd',.006,'-z+z')
        for z in (.08,.29,.50): m.box(*sorted((s*.98,s*.58)),.42,.436,z,z+.195,'wood',.005,'-y'); m.box(*sorted((s*.83,s*.73)),.436,.450,z+.09,z+.11,'brass',.004)
    m.box(-.56,.56,-.42,-.395,.20,.72,'wood',.005,'-x+x+z'); m.box(-1.0,1.0,-.40,.40,0,.04,'black',.003,'-z')
@part('Chair_Leather')
def f(m):
    m.box(-.29,.29,-.29,.27,.40,.52,'leatherg',.045); m.box(-.29,.29,.20,.32,.46,1.12,'leatherg',.05); [m.box(*sorted((s*.35,s*.27)),-.24,.27,.60,.68,'leatherg',.030) for s in (-1,1)]; [m.box(*sorted((s*.33,s*.30)),-.05,.05,.42,.62,'brass',.006) for s in (-1,1)]
    m.cyl((0,0,.12),(0,0,.40),.028,'brass',18); 
    for i in range(5): a=2*PI*i/5+.3; d=V((math.cos(a),math.sin(a),0)); m.extr([(-.022,-.012),(.022,-.012),(.016,.016),(-.016,.016)],d*.02+V((0,0,.12)),d*.30+V((0,0,.075)),(0,0,1),'brass'); m.lathe([(.027,-.012),(.030,0),(.027,.012)],d*.29+V((0,0,.03)),d.cross(V((0,0,1))),'black',16)
@part('Shelf_Books',True)    # wall of books behind the director
def f(m):
    r=random.Random(12); W=1.2
    for s in (-1,1):
        with grain(m): m.box(*sorted((s*W/2,s*(W/2-.03))),-.32,0,0,2.3,'woodd',.004,'+y-z')
    m.box(-W/2,W/2,-.012,0,0,2.3,'woodd',0,'+y')
    for z in (.08,.50,.88,1.26,1.64,2.0,2.27): m.box(-W/2+.03,W/2-.03,-.31,-.012,z,z+.028,'woodd',.003,'-x+x')
    for z in (.108,.528,.908,1.288,1.668):
        x=-W/2+.04
        while x<W/2-.09:
            if r.random()<.08: x+=r.uniform(.05,.16); continue
            w=r.uniform(.022,.055); h=r.uniform(.22,.31); d=r.uniform(.17,.23); c=r.choice(('bookr','bookg','bookb','bookk','bookg','bookr')); m.box(x,x+w-.0015,-.025-d,-.025,z,z+h,c,.004,'-z',tone=r.random()); 
            if r.random()<.5: m.box(x+.0005,x+w-.002,-.0256-d,-.025-d,z+h*.72,z+h*.76,'brass',0,'+y')
            x+=w
@part('Table_Conf',True)     # broken in the middle: two halves that lean on each other
def f(m):
    for s in (-1,1):
        with m.at(m=TR((s*.06,0,0))@RY(s*.24)):
            m.box(*sorted((s*.0,s*1.55)),-.62,.62,.66,.71,'wood',.010); m.box(*sorted((s*.1,s*1.45)),-.50,.50,.60,.66,'woodd',.006)
        with grain(m): m.box(*sorted((s*1.30,s*1.20)),-.42,.42,.0,.36,'woodd',.008,'-z'); m.box(*sorted((s*1.44,s*1.04)),-.46,.46,0,.05,'woodd',.006,'-z')
    r=random.Random(4); [m.box(x,x+r.uniform(.03,.10),y,y+.035,.40,.40+r.uniform(.06,.17),'woodd',.001) for y in np.arange(-.6,.6,.055) for x in (r.uniform(-.05,.02),)]
@part('Phone')
def f(m): m.box(-.10,.10,-.09,.09,0,.05,'black',.016); m.box(-.07,.07,-.02,.06,.05,.085,'black',.012,'-z'); m.lathe([(.045,0),(.045,.006),(.02,.012),(0,.012)],(0,-.05,.045),(0,-.5,1),'steelw',28); m.tube([(-.10,.02,.115),(-.05,.02,.12),(.05,.02,.12),(.10,.02,.115)],.014,'black',12,True); [m.lathe([(.026,0),(.028,.02),(.018,.035)],(s*.10,.02,.085),(0,0,1),'black',18) for s in (-1,1)]
@part('Typewriter')
def f(m):
    m.box(-.17,.17,-.18,.16,0,.09,'grey',.016); m.box(-.16,.16,-.02,.15,.09,.16,'grey',.020,'-z'); m.cyl((-.20,.09,.185),(.20,.09,.185),.020,'rubber',20); [m.lathe([(.024,0),(.024,.018),(0,.02)],(s*.20,.09,.185),(s,0,0),'black',18) for s in (-1,1)]; m.sheet((-.09,.105,.19),(.09,.105,.19),(.09,.14,.36),(-.09,.14,.36),PA['blank'],'papers')
    [m.lathe([(.0075,0),(.0075,.006),(.005,.009),(0,.009)],(-.125+c*.025+rw*.008,-.155+rw*.032,.088+rw*.012),(0,-.25,1),'black',10) for rw in range(4) for c in range(10)]
# ================================================================ tube post
@part('Post_Station',True)
def f(m):
    m.box(-.95,.95,-.30,0,.0,.84,'panel',.010,'+y-z'); m.box(-1.0,1.0,-.42,0,.84,.88,'steelw',.006,'+y'); m.box(-.95,.95,-.10,0,.88,2.15,'panel',.008,'+y'); [m.box(x-.44,x+.44,-.312,-.30,.08,.78,'panel',.005,'+y') for x in (-.47,.47)]; [m.box(x-.05,x+.05,-.33,-.312,.62,.64,'steel',.004) for x in (-.47,.47)]
    for i,(x,w) in enumerate(((-.66,'A'),(-.22,'D'),(.22,'E'),(.66,'F'))):
        m.tube(arc([(x,-.22,1.42),(x,-.22,2.02),(x,-.05,2.30),(x,-.05,2.86)],.12,8),.055,'bronze',28); m.lathe([(.055,0),(.072,0),(.072,.03),(.055,.03)],(x,-.22,1.62),(0,0,1),'brass',28); m.lathe([(.055,0),(.082,-.03),(.082,-.06),(.062,-.06)],(x,-.22,1.42),(0,0,1),'brass',28); m.box(x-.10,x+.10,-.14,-.10,1.66,1.72,'bronze',.004)
        sign(m,'f_'+w,x,1.93,.11,-.102,.004); m.box(x-.15,x+.15,-.40,-.36,.88,.94,'steelw',.004); m.box(x-.15,x-.135,-.40,-.10,.88,.98,'steelw',.004); m.box(x+.135,x+.15,-.40,-.10,.88,.98,'steelw',.004); m.box(x-.135,x+.135,-.36,-.10,.881,.895,'felt',.003)
@part('Post_Capsule')        # lies along x
def f(m): m.lathe([(0,0),(.030,0),(.046,.004),(.046,.026),(.040,.030),(.040,.20),(.046,.204),(.046,.226),(.030,.23),(0,.23)],(-.115,0,.046),(1,0,0),'brass',28); m.lathe([(.047,0),(.050,.003),(.050,.017),(.047,.02)],(-.112,0,.046),(1,0,0),'felt',28); m.lathe([(.047,0),(.050,.003),(.050,.017),(.047,.02)],(.092,0,.046),(1,0,0),'felt',28)
# ================================================================ laboratories
def glassware(m,seed,x0,x1,y0,y1,z,n):
    r=random.Random(seed); P=[]
    for i in range(n*6):
        if len(P)>=n: break
        x,y=r.uniform(x0,x1),r.uniform(y0,y1)
        if any(math.hypot(x-a,y-b)<.10 for a,b in P): continue
        P.append((x,y)); k=r.randrange(4); g=r.choice(('glassb','glass','glass','glassb'))
        if k==0: s=r.uniform(.7,1.15); m.lathe([(a*s,b*s) for a,b in ((0,.002),(.045,.002),(.048,.01),(.048,.02),(.018,.095),(.016,.13),(.019,.134))],(x,y,z),(0,0,1),g,24)
        elif k==1: h=r.uniform(.12,.22); m.lathe([(0,.002),(.034,.002),(.036,.008),(.036,h*.62),(.030,h*.70),(.013,h*.78),(.013,h*.9)],(x,y,z),(0,0,1),'glassb',24); m.lathe([(.015,0),(.015,.03),(0,.032)],(x,y,z+h*.88),(0,0,1),'black',16)
        elif k==2: h=r.uniform(.09,.15); m.lathe([(0,.002),(h*.33,.002),(h*.36,.008),(h*.36,h),(h*.38,h+.004)],(x,y,z),(0,0,1),'glass',26)
        else: m.lathe([(0,.012),(.050,.012),(.052,.0),(.055,.0),(.055,.018)],(x,y,z),(0,0,1),'glass',26)
def bench(name,seed,shelf,mess=False):
    @part(name,True)
    def f(m):
        L=1.5; m.box(-L,L,-.38,.38,.86,.90,'tilew',.006); m.box(-L-.01,L+.01,-.39,-.38,.855,.905,'steelw',.003); m.box(-L,L,-.30,.36,.0,.08,'black',.003,'-z')
        for i in range(5): x=-L+.02+i*.592; m.box(x,x+.582,-.35,.36,.08,.86,'white',.005,'-z+z'); m.box(x+.02,x+.562,-.364,-.35,.10,.62,'white',.005,'+y'); m.box(x+.02,x+.562,-.364,-.35,.65,.84,'white',.005,'+y'); [m.box(x+.22,x+.36,-.384,-.364,z,z+.014,'steel',.004) for z in (.56,.74)]
        if shelf:
            [m.box(x-.012,x+.012,.10,.34,.90,1.62,'steelw',.003,'-z') for x in (-1.45,0,1.45)]; [m.box(-1.46,1.46,.09,.35,z,z+.016,'glassb' if False else 'steelw',.002) for z in (1.20,1.52)]; glassware(m,seed,-1.4,1.4,.16,.28,1.216,15); glassware(m,seed+1,-1.4,1.4,.16,.28,1.536,12)
        glassware(m,seed+2,-1.35,.7,-.28,-.02,.90,9); m.box(.88,1.36,-.26,.12,.901,.906,'steelw',.002); m.quad((.91,-.23,.9065),(1.33,-.23,.9065),(1.33,.09,.9065),(.91,.09,.9065),'void'); m.tube(arc([(1.12,.20,.90),(1.12,.20,1.18),(1.12,-.04,1.18),(1.12,-.04,1.10)],.09,8),.011,'steel',12)
bench('Bench_Lab',30,True); bench('Bench_Lab2',50,False)
@part('Microscope')
def f(m): m.box(-.075,.075,-.12,.10,0,.03,'black',.010); m.extr([(-.02,0),(.02,0),(.02,.045),(-.02,.045)],(0,.07,.03),(0,.03,.30),(0,1,0),'black'); m.box(-.06,.06,-.10,.03,.11,.125,'black',.003); m.cyl((0,-.035,.18),(0,-.075,.40),.017,'brass',18); m.cyl((0,-.025,.14),(0,-.035,.19),.012,'steel',14); [m.lathe([(.024,0),(.024,.018),(0,.02)],(s*.02,.055,.12),(s,0,0),'black',18) for s in (-1,1)]
@part('Lab_Board',True)
def f(m): h=sign(m,'board',0,1.52,1.75,-.012,.010,'white','enamel'); frame(m,-.875,.875,1.52-h/2,1.52+h/2,.028,-.03,0,'steelw',.003); m.box(-.90,.90,-.075,0,1.52-h/2-.03,1.52-h/2,'steelw',.004,'+y')
@part('Fridge',True)
def f(m): m.box(-.36,.36,-.34,.34,.06,1.85,'white',.040); m.box(-.355,.355,-.375,-.345,.10,1.82,'white',.020); m.box(-.30,-.27,-.42,-.375,.95,1.25,'steel',.008); m.box(-.32,.32,-.30,.32,0,.06,'black',.003,'-z')
@part('Trolley')
def f(m): [m.box(-.45,.45,-.26,.26,z,z+.02,'steelw',.005) for z in (.28,.82)]; [m.tube([(x,y,.10),(x,y,.96)],.012,'steel',10) for x in (-.44,.44) for y in (-.25,.25)]; [m.lathe([(.05,-.012),(.055,0),(.05,.012)],(x,y,.055),(0,1,0),'rubber',18) for x in (-.44,.44) for y in (-.25,.25)]; m.tube([(-.44,-.25,.95),(-.44,.25,.95)],.012,'steel',10); m.tube([(.44,-.25,.95),(.44,.25,.95)],.012,'steel',10)
# ================================================================ isolation
@part('Bed',True)
def f(m):
    for x in (-.45,.45):
        for y in (-1.0,1.0): m.tube([(x,y,.06),(x,y,.98 if y>0 else .78)],.018,'bed',14); m.lathe([(.035,-.012),(.04,0),(.035,.012)],(x,y,.04),(1,0,0),'rubber',16)
    for y,z in ((1.0,.98),(-1.0,.78)): m.tube([(-.45,y,z),(.45,y,z)],.018,'bed',14); [m.tube([(x,y,.42),(x,y,z)],.007,'bed',8) for x in (-.3,-.15,0,.15,.3)]; m.tube([(-.45,y,.42),(.45,y,.42)],.014,'bed',12)
    for x in (-.45,.45): m.box(x-.012,x+.012,-1.0,1.0,.36,.41,'bed',.003)
    [m.tube([(-.44,y,.40),(.44,y,.40)],.005,'steelw',6) for y in np.arange(-.92,.96,.115)]; m.box(-.43,.43,-.95,.95,.41,.55,'fabric',.045); m.box(-.30,.30,.58,.92,.55,.65,'fabric',.045); m.box(-.44,.44,-.93,-.42,.55,.61,'blanket',.028)
@part('Drip')
def f(m): m.tube([(0,0,.08),(0,0,1.95)],.010,'steel',12); [m.tube([(0,0,.09),(.26*math.cos(a),.26*math.sin(a),.04)],.010,'steel',10) for a in np.arange(.3,6.3,2*PI/5)]; m.tube([(-.10,0,1.88),(-.08,0,1.95),(.08,0,1.95),(.10,0,1.88)],.005,'steel',8); m.lathe([(0,0),(.035,.006),(.040,.02),(.040,.14),(.018,.165),(.014,.18)],(-.10,0,1.70),(0,0,1),'glassb',22); m.tube(smooth([(-.10,0,1.70),(-.11,-.01,1.3),(-.02,-.05,.9),(.10,.02,1.2),(.16,.05,.7)],8),.003,'glassb',6)
@part('Shutter')             # roller shutter 2.94 wide, 2.62 high; origin: middle, floor, when it is down
def f(m):
    z=.05; m.box(-1.47,1.47,-.028,.028,0,.055,'yellow',.006); [m.box(-1.47+i*.245,-1.47+i*.245+.12,s*.0282-.0002,s*.0282+.0002,.006,.049,'black',0) for i in range(12) for s in (-1,1)]
    [(m.tube(arc([(x-.09,s*.024,.30),(x-.09,s*.085,.30),(x+.09,s*.085,.30),(x+.09,s*.024,.30)],.025,6),.011,'steelw',12),m.box(x-.12,x+.12,*sorted((s*.020,s*.030)),.27,.33,'steelw',.002)) for x in (-.42,.42) for s in (-1,1)]
    while z<2.62: m.extr([(-.012,0),(.012,0),(.021,.030),(.021,.052),(.012,.082),(-.012,.082),(-.004,.052),(-.004,.030)],(-1.47,0,z),(1.47,0,z),(0,0,1),'shut',(0,0)); z+=.084
@part('Shutter_Guide',True)
def f(m):
    for s in (-1,1): m.box(*sorted((s*1.5,s*1.45)),-.055,-.030,0,2.6,'frame',.004,'-z'); m.box(*sorted((s*1.5,s*1.45)),.030,.055,0,2.6,'frame',.004,'-z'); bolts(m,[(s*1.47,-.055,z) for z in (.2,.9,1.6,2.3)],(0,-1,0),.008,.007)
    m.box(-1.5,1.5,-.21,.21,2.32,2.6,'frame',.010,'+z-x+x'); m.box(-1.44,1.44,-.026,.026,2.316,2.322,'void',0); [sign(m,'shut',s*.0 if s<0 else 0,2.46,1.10,-.21,.004) for s in (-1,)]
@part('Shutter_SignBack')
def f(m): sign(m,'shut',0,0,1.10,0,.004)
# ================================================================ cold store
@part('Cold_Shelf',True)
def f(m): [m.tube([(x,y,.0),(x,y,1.9)],.013,'steel',12) for x in (-.6,.6) for y in (-.22,.22)]; [[m.tube([(-.6,y,z),(.6,y,z)],.005,'steel',6) for y in np.arange(-.22,.23,.055)]+[m.tube([(x,-.22,z-.008),(x,.22,z-.008)],.005,'steel',6) for x in (-.6,-.2,.2,.6)] for z in (.25,.75,1.25,1.75)]
@part('Cold_Unit')
def f(m):
    m.box(-.80,.80,-.45,0,-.48,-.02,'white',.018,'+y'); [m.lathe([(.19,0),(.19,.02),(.172,.024),(.172,.004)],(x,-.45,-.25),(0,-1,0),'steelw',36) for x in (-.40,.40)]; [m.lathe([(0,0),(.172,0)],(x,-.4515,-.25),(0,-1,0),'void',28) for x in (-.40,.40)]; [m.tube([(x+r*math.cos(2*PI*i/28),-.472,-.25+r*math.sin(2*PI*i/28)) for i in range(29)],.0028,'steel',5) for x in (-.40,.40) for r in (.05,.09,.13,.17)]; m.tube([(.70,-.2,-.48),(.70,-.2,-.60),(.70,-.02,-.62),(.70,-.02,-1.6)],.013,'copper',10)
@part('Vaccine_Case')        # white carrying case .44 x .30 x .30. Origin: middle of its floor
def f(m):
    m.box(-.22,.22,-.15,.15,.008,.225,'casew',.018); m.box(-.223,.223,-.153,.153,.228,.29,'casew',.018); m.box(-.215,.215,-.145,.145,.222,.231,'rubber',.002); [m.box(x-.022,x+.022,-.164,-.150,.185,.262,'steel',.004) for x in (-.13,.13)]
    m.tube(arc([(-.09,0,.288),(-.09,0,.335),(.09,0,.335),(.09,0,.288)],.03,6),.011,'black',12); sign(m,'case',0,.115,.185,-.150,.0008,'white'); [m.lathe([(.018,0),(.018,.008),(0,.008)],(x,y,0),(0,0,1),'rubber',12) for x in (-.18,.18) for y in (-.11,.11)]
# ================================================================ damage
def rubble(name,seed,n,R,kinds):
    @part(name)
    def f(m):
        r=random.Random(seed)
        for i in range(n):
            a=r.uniform(0,6.283); d=R*r.random()**.8; s=r.uniform(.02,.15)*(1.2-d/R*.6); q=Matrix.Translation((d*math.cos(a),d*math.sin(a),r.uniform(0,.03)))@Matrix.Rotation(r.uniform(0,6),4,'Z')@Matrix.Rotation(r.uniform(-.35,.35),4,'X'); k=r.choice(kinds)
            with m.at(m=q):
                if k=='ceilb': m.box(-s*1.6,s*1.6,-s,s*1.3,0,.016,'ceilb',.002)
                else: m.box(-s,s,-s*.7,s*.7,0,s*r.uniform(.3,.8),k,s*.12)
rubble('Rubble_1',1,60,.95,('plastb','plastb','ceilb','ceilb')); rubble('Rubble_2',2,85,1.35,('plastb','ceilb','ceilb','brickb')); rubble('Rubble_3',3,26,.55,('plastb','ceilb'))
@part('Ceil_Tile')           # a whole 60 cm tile that came down
def f(m): m.box(-.295,.295,-.295,.295,0,.016,'ceilb',.002)
@part('Ceil_Bar')
def f(m): m.extr([(-.012,0),(.012,0),(.012,.003),(.002,.003),(.002,.036),(-.002,.036),(-.002,.003),(-.012,.003)],(-1.2,0,0),(.1,0,0),(0,0,1),'white'); m.extr([(-.012,0),(.012,0),(.012,.003),(.002,.003),(.002,.036),(-.002,.036),(-.002,.003),(-.012,.003)],(.1,0,0),(1.0,.18,.10),(0,0,1),'white')
@part('Conduit_Run',True)    # 2 m of pipes on a wall
def f(m): [m.tube([(0,-.04-.004*i,i*.06),(2,-.04-.004*i,i*.06)],r,c,12) for i,(r,c) in enumerate(((.019,'galv'),(.014,'galv'),(.022,'pipeD'),(.012,'copper')))]; m.box(.96,1.0,-.075,0,-.04,.24,'steel',.003,'+y')
# ================================================================ archive, reading room, blind doors, last pieces
def rack(name,seed,gaps):
    @part(name,True)
    def f(m):
        r=random.Random(seed); W=1.75
        for x in (-W/2,0,W/2):
            for y in (-.45,-.02,.02,.45): m.box(x-.016,x+.016,y-.016,y+.016,0,2.22,'rack',.002,'-z')
        for j,z in enumerate((.09,.51,.93,1.35,1.77,2.19)):
            m.box(-W/2,W/2,-.45,.45,z,z+.024,'rack',.003)
            if j==5: 
                for i in range(5): x=r.uniform(-.7,.7); y=r.uniform(-.25,.25); m.box(x-.19,x+.19,y-.14,y+.14,z+.024,z+.024+r.uniform(.16,.27),'card',.003,'-z',tone=r.random())
                continue
            for sd in (-1,1):
                x=-W/2+.02
                while x<W/2-.10:
                    q=r.random()
                    if q<gaps: x+=r.uniform(.08,.34); continue
                    if q>.80:                    # a box with a label
                        w=min(r.uniform(.26,.34),W/2-.02-x); h=r.uniform(.24,.33); d=r.uniform(.33,.38); o=r.uniform(.0,.03); m.box(x,x+w-.006,*sorted((sd*(.43-o),sd*(.43-o-d))),z+.024,z+.024+h,'card',.003,'-z',tone=r.random()); m.box(x+w*.3,x+w*.7,*sorted((sd*(.43-o),sd*(.4312-o))),z+.024+h*.45,z+.024+h*.75,'paperb',0); x+=w; continue
                    for k in range(r.randint(3,9)):
                        w=r.uniform(.030,.072); h=r.uniform(.27,.335); d=r.uniform(.25,.30); o=r.uniform(.0,.028)
                        if x+w>W/2-.02: break
                        c=r.choice(('binder','binder','bookg','bookk')); m.box(x,x+w-.002,*sorted((sd*(.43-o),sd*(.43-o-d))),z+.024,z+.024+h,c,0,'-z',tone=r.random()); m.box(x+.006,x+w-.008,*sorted((sd*(.43-o),sd*(.4306-o))),z+.024+h*.56,z+.024+h*.84,'paperb',0); x+=w
rack('Rack_1',1,.05); rack('Rack_2',2,.16); rack('Rack_3',3,.40)
@part('Card_Cabinet',True)
def f(m):
    W,H=1.5,1.36; m.box(-W/2,W/2,-.44,0,.10,H,'woodd',.008,'+y'); m.box(-W/2+.03,W/2-.03,-.40,-.02,0,.10,'black',.003,'-z'); m.box(-W/2-.03,W/2+.03,-.47,0,H,H+.035,'wood',.008,'+y')
    for i in range(9):
        for j in range(8):
            x=-W/2+.045+i*.1575; z=.135+j*.151; o=.0 if (i*7+j*3)%23 else .16; m.box(x,x+.150,-.452-o,-.44 if not o else -.30,z,z+.143,'wood',.003,'+y'); m.box(x+.045,x+.105,-.456-o,-.452-o,z+.075,z+.115,'brass',.001); m.box(x+.050,x+.100,-.4565-o,-.456-o,z+.080,z+.110,'paperb',0); m.lathe([(.006,0),(.006,.008),(.010,.013),(.010,.019),(0,.021)],(x+.075,-.452-o,z+.040),(0,-1,0),'brass',12)
@part('Table_Read',True)
def f(m):
    m.box(-.95,.95,-.45,.45,.73,.765,'wood',.008); m.box(-.88,.88,-.38,.38,.64,.73,'woodd',.004,'+z')
    for x in (-.86,.86):
        for y in (-.36,.36):
            with grain(m): m.box(x-.032,x+.032,y-.032,y+.032,0,.70,'woodd',.005,'-z')
@part('Duct_Up',True)        # 2.3 m straight up
def f(m):
    with m.at(m=TR((DH/2,0,0))@RY(-PI/2)): ductbody(m,0,2.3); flange(m,0); flange(m,2.27)
@part('Poster_Air',True)
def f(m): h=sign(m,'air',0,1.72,1.35,-.012,.010,'white','papers',PA); frame(m,-.675,.675,1.72-h/2,1.72+h/2,.024,-.022,0,'black',.003); m.box(-.70,.70,-.022,0,1.72-h/2-.024,1.72-h/2,'black',.003,'+y')
@part('Pipe_Entry')
def f(m): m.box(-.34,.34,-.21,0,0,.20,'frame',.010,'+y'); [m.lathe([(.034,0),(.034,.014),(.024,.018)],(x,-.10,0),(0,0,-1),'brass',16) for x in (-.24,-.12,0,.12,.24)]
@part('Shut_Wood',True)      # a door that stays shut: only what is seen, on the wall's face
def f(m):
    with grain(m): m.box(-.62,-.50,-.040,0,0,2.20,'woodd',.008,'-z+y'); m.box(.50,.62,-.040,0,0,2.20,'woodd',.008,'-z+y'); m.box(-.50,.50,-.012,0,.006,2.09,'wood',.002,'+y'); [m.box(x-.012,x+.012,-.020,-.012,.42,1.98,'woodd',.004,'+y') for x in (-.38,.38)]
    m.box(-.50,.50,-.040,0,2.09,2.20,'woodd',.008,'-x+x+y'); [m.box(-.368,.368,-.020,-.012,z,z+.024,'woodd',.004,'+y') for z in (.42,1.06,1.956)]; m.box(-.47,.47,-.0145,-.012,.03,.27,'brass',.001,'+y'); m.box(.40,.45,-.018,-.012,.94,1.16,'brass',.003,'+y'); m.tube(arc([(.425,-.012,1.07),(.425,-.067,1.07),(.295,-.067,1.07)],.02,5),.0105,'brass',12,True)
@part('Shut_Steel',True)
def f(m): frame(m,-.50,.50,0,2.09,.085,-.036,0,'white',.006); m.box(-.50,.50,-.012,0,.006,2.09,'white',.003,'+y'); m.box(-.47,.47,-.0142,-.012,.03,.32,'steelw',.001,'+y'); m.box(.40,.45,-.018,-.012,.94,1.16,'steel',.003,'+y'); m.tube(arc([(.425,-.012,1.09),(.425,-.067,1.09),(.295,-.067,1.09)],.02,5),.0105,'steel',12,True)
@part('Return_Open')         # the open end of the return duct, low in a wall: its grille was pushed out from inside. Origin: wall, floor
def f(m):
    frame(m,-.42,.42,.10,.82,.05,-.045,0,'frame',.006); m.box(-.47,.47,-.045,0,.05,.10,'frame',.006,'+y'); m.box(-.42,.42,-.006,0,.10,.82,'void',0,'+y'); bolts(m,[(x,-.045,z) for x in (-.445,.445) for z in (.16,.76)],(0,-1,0),.010,.008)
    for x,z,l in ((-.42,.30,.10),(-.42,.52,.06),(.42,.40,-.12),(.42,.66,-.05)): m.box(*sorted((x,x+l)),-.075,-.040,z,z+.006,'steelw',.001)      # what is left of the slats
@part('Return_Grille')       # the grille itself, bent, on the floor
def f(m):
    r=random.Random(5)
    for i in range(11):
        z=-.34+i*.068; b=.11*math.cos(i/10*PI-PI/2)+r.uniform(-.012,.012); P=[(-.40,z,.02),(-.2,z+r.uniform(-.02,.02),.02+b*.7),(0,z+r.uniform(-.03,.03),.025+b),(.2,z,.02+b*.6),(.40,z,.02)]; m.tube(arc(P,.06,4),.0075,'steelw',8)
    for x in (-.41,.41): m.box(x-.02,x+.02,-.38,.38,.004,.03,'frame',.004)
    m.box(-.39,.39,-.38,-.345,.004,.03,'frame',.004); m.box(-.39,.10,.345,.38,.004,.03,'frame',.004)
# ================================================================ every door its own way. Origin: middle of the wall (.4 thick), middle of the opening (1.5 x 2.25); front to -y
@part('Swing_Frame',True)
def f(m):
    for s in (-1,1):
        y0,y1=sorted((s*.2,s*.262)); frame(m,-.75,.75,0,2.25,.17,y0,y1,'frame',.010); bolts(m,[(x,s*.262,z) for x in (-.835,.835) for z in (.12,.84,1.56,2.27)]+[(x,s*.262,2.335) for x in (-.5,.5)],(0,s,0),.014,.012)
        m.box(*sorted((s*.75,s*.744)),-.2,.2,0,2.25,'frame',.002,'-z')
    m.box(-.75,.75,-.2,.2,2.243,2.25,'frame',.002,'+z'); m.box(-.75,.75,-.075,.075,-.004,.010,'steelw',.004,'-z')
LW=.712
def leaf(m,s,mat,kick=.42):
    X=lambda a,b:sorted((s*a,s*b)); m.box(*X(.006,LW),-.025,.025,.014,2.236,mat,.005)
    for q in (-1,1):
        a=q*.025; m.box(*X(.03,LW-.024),*sorted((a,a+q*.0025)),.035,kick,'steelw',.001); bolts(m,[(s*x,a+q*.0025,z) for x in (.05,.36,LW-.045) for z in (.055,kick-.02)],(0,q,0),.005,.003)
    for z in (.20,1.10,1.98): m.cyl((s*.004,-.030,z),(s*.004,-.030,z+.14),.013,'steel',14)
@part('Door_Fire')           # hinge at x=0, 0.71 wide; the same on both sides, swings both ways. The other leaf is this one, turned half a turn
def f(m):
    leaf(m,1,'pipeE')
    for q in (-1,1):
        a=q*.025; b=a+q*.010
        for x0,x1,z0,z1 in ((.03,.09,.46,2.20),(LW-.084,LW-.024,.46,2.20),(.09,LW-.084,2.14,2.20),(.09,LW-.084,.46,.52)): m.box(x0,x1,*sorted((a,b)),z0,z1,'pipeE',.004)
        m.box(LW-.215,LW-.095,*sorted((a,a+q*.003)),.98,1.40,'steel',.001); bolts(m,[(x,a+q*.003,z) for x in (LW-.205,LW-.105) for z in (.995,1.385)],(0,q,0),.005,.003)
    w=.230; sign(m,'push',LW-.24,1.56,w,-.025,.003)
    with m.at(m=TR((2*(LW-.24),0,0))@Matrix.Rotation(PI,4,'Z')): sign(m,'push',LW-.24,1.56,w,-.025,.003)
for n,s in (('L',1),('R',-1)):
    @part('Door_Bar_'+n)     # riveted plate; a hook on its front carries the beam. Hinge at x=0
    def f(m,s=s):
        X=lambda a,b:sorted((s*a,s*b)); leaf(m,s,'mach2',.30)
        for q in (-1,1):
            a=q*.025; bolts(m,[(s*x,a,z) for x in (.04,LW-.035) for z in np.arange(.42,2.2,.145)]+[(s*x,a,z) for x in (.18,.32,.46,.58) for z in (.42,2.16)],(0,q,0),.009,.006); m.box(*X(.02,LW-.012),*sorted((a,a+q*.008)),1.22,1.29,'mach2',.003)
        m.box(*X(.34,.44),-.040,-.025,.90,1.20,'steelw',.004); m.box(*X(.36,.42),-.176,-.036,.985,1.005,'steelw',.004); m.box(*X(.36,.42),-.182,-.166,.985,1.115,'steelw',.004); bolts(m,[(s*.39,-.040,z) for z in (.93,1.17)],(0,-1,0),.010,.008)
        m.tube(arc([(s*(LW-.10),.025,1.00),(s*(LW-.10),.085,1.00),(s*(LW-.10),.085,1.24),(s*(LW-.10),.025,1.24)],.025,5),.011,'steel',12)
    @part('Door_Out_'+n)     # way out only: a bar across the inside, and nothing to hold on the other side
    def f(m,s=s):
        X=lambda a,b:sorted((s*a,s*b)); leaf(m,s,'door',.34); m.box(*X(.03,.09),-.075,-.025,.97,1.09,'steel',.008); m.box(*X(LW-.085,LW-.025),-.075,-.025,.97,1.09,'steel',.008); a=.025
        for x0,x1,z0,z1 in ((.03,.09,.38,2.20),(LW-.084,LW-.024,.38,2.20),(.09,LW-.084,2.14,2.20),(.09,LW-.084,.38,.44)): [m.box(*X(x0,x1),*sorted((q*a,q*(a+.008))),z0,z1,'door',.004) for q in (-1,1)]
        m.box(*X(LW-.20,LW-.10),.025,.028,.96,1.22,'door',.001); bolts(m,[(s*x,.028,z) for x in (LW-.19,LW-.11) for z in (.975,1.205)],(0,1,0),.006,.004)        # where a handle was taken off
        m.box(*X(LW-.050,LW-.036),-.045,-.025,1.09,2.20,'steel',.003); m.box(*X(LW-.050,LW-.036),-.045,-.025,.05,.97,'steel',.003)
    @part('Out_Bar_'+n)      # the bar itself: goes in when it is leaned on
    def f(m,s=s): X=lambda a,b:sorted((s*a,s*b)); m.box(*X(.09,LW-.085),-.105,-.058,.995,1.065,'steelw',.012); m.box(*X(.12,LW-.115),-.1065,-.104,1.012,1.048,'grip',.001)
@part('Bar_Hooks',True)      # on the frame, left and right of the door
def f(m):
    for s in (-1,1): X=sorted((s*.80,s*.90)); m.box(*X,-.278,-.262,.90,1.20,'steelw',.004); m.box(X[0]+.02,X[1]-.02,-.372,-.272,.985,1.005,'steelw',.004); m.box(X[0]+.02,X[1]-.02,-.376,-.360,.985,1.115,'steelw',.004); bolts(m,[(s*.85,-.278,z) for z in (.93,1.17)],(0,-1,0),.010,.008)
@part('Bar_Beam')            # origin: its middle
def f(m):
    m.box(-1.02,1.02,-.035,.035,-.065,.065,'woodd',.006)
    for x in (-.98,-.60,0,.60,.98): m.box(x-.025,x+.025,-.038,.038,-.068,.068,'steelw',.002); bolts(m,[(x,-.038,z) for z in (-.04,.04)],(0,-1,0),.007,.005)
    for x in (-.30,.30): m.tube(arc([(x-.07,-.036,.0),(x-.07,-.085,.0),(x+.07,-.085,.0),(x+.07,-.036,.0)],.025,6),.010,'steel',12)
@part('Crank_Box',True)      # beside the door (which is to its left). Origin: axis of the crank on the wall's face
def f(m):
    m.box(-.17,.17,-.13,0,-.21,.21,'mach',.014,'+y'); m.box(-.15,.15,-.142,-.13,-.19,.19,'mach',.005,'+y'); bolts(m,[(x,-.142,z) for x in (-.13,.13) for z in (-.17,0,.17)],(0,-1,0),.010,.008); m.lathe([(.075,0),(.075,.012),(.055,.020),(.055,.034),(0,.034)],(0,-.142,0),(0,-1,0),'steelw',32)
    for x in (-.045,.045): m.tube(arc([(x,-.06,.21),(x,-.06,1.30-.0*x),(-.20+x*.0,-.06,1.30+x)],.05,6),.013,'galv',12)
    m.box(-.36,-.16,-.12,0,1.19,1.42,'mach',.010,'+y'); m.lathe([(.05,0),(.05,.02),(0,.02)],(-.26,-.12,1.305),(0,-1,0),'steelw',24); sign(m,'crank',.43,.40,.42,0,.004); bolts(m,[(x,-.004,z) for x in (.24,.62) for z in (.34,.46)],(0,-1,0),.005,.003)
@part('Crank_Handle')        # turns about y; origin: axis on the wall's face
def f(m):
    m.cyl((0,-.142,0),(0,-.215,0),.020,'steel',18); m.lathe([(.042,0),(.042,.040),(.034,.046),(0,.046)],(0,-.180,0),(0,-1,0),'wheel',26); m.extr([(-.021,-.008),(.021,-.008),(.021,.008),(-.021,.008)],(0,-.205,0),(0,-.205,.27),(1,0,0),'wheel'); m.lathe([(.030,0),(.030,.028),(0,.028)],(0,-.190,.262),(0,-1,0),'wheel',22); m.cyl((0,-.21,.262),(0,-.36,.262),.019,'grip',18,.007); m.lathe([(.019,0),(.026,.008),(.022,.020),(0,.025)],(0,-.355,.262),(0,-1,0),'grip',18)
@part('Fuse_Box',True)       # its cover stands open. Origin: wall's face, floor
def f(m):
    x0,x1,z0,z1=-.27,.27,1.10,1.78; m.box(x0,x1,-.012,0,z0,z1,'panel',.002,'+y'); [m.box(*q,-.15,0,z0,z1,'panel',.006,'+y') for q in ((x0-.012,x0),(x1,x1+.012))]; [m.box(x0,x1,-.15,0,*q,'panel',.006,'+y-x+x') for q in ((z0-.012,z0),(z1,z1+.012))]
    with m.at(m=TR((x0-.012,-.15,0))@Matrix.Rotation(-2.05,4,'Z')): m.box(0,.56,-.014,0,z0-.01,z1+.01,'panel',.005); m.box(.02,.54,0,.004,z0+.01,z1-.01,'panel',.002)
    m.box(-.23,.23,-.034,-.012,1.18,1.70,'black',.006)
    for x,c in ((-.115,'light'),(.115,'doore')):
        m.box(x-.062,x+.062,-.060,-.034,1.25,1.53,'grey',.010); [m.box(x-.030,x+.030,-.086,-.058,z-.018,z+.018,'copper',.003) for z in (1.29,1.49)]; [m.box(x-.026,x+.026,-.0875,-.074,z-.010,z+.010,'void',0) for z in (1.29,1.49)]; sign(m,c,x,1.605,.170,-.034,.003); m.tube([(x,-.045,1.25),(x,-.045,1.18)],.009,'grip',10)
    sign(m,'onefuse',0,1.140,.44,-.012,.0010,'paperb')
    m.tube([(0,-.07,1.792),(0,-.07,2.84)],.021,'galv',14); m.lathe([(.031,0),(.031,.03),(.024,.034)],(0,-.07,1.792),(0,0,1),'brass',16); bolts(m,[(x,-.012,z) for x in (-.25,.25) for z in (1.13,1.75)],(0,-1,0),.007,.005)
@part('Fuse')                # origin: its middle, between the two clips
def f(m): m.cyl((0,-.080,-.075),(0,-.080,.075),.025,'casew',22,.004); [m.cyl((0,-.080,z),(0,-.080,z+.030),.0275,'brass',22,.003) for z in (-.105,.075)]; [m.box(-.004,.004,-.090,-.070,z,z+.026,'brass',.001) for z in (-.128,.102)]; m.tube(arc([(0,-.104,-.05),(0,-.150,-.05),(0,-.150,.05),(0,-.104,.05)],.02,5),.009,'grip',12)
@part('Sign_WayOut')
def f(m): sign(m,'wayout',0,0,.62,0,.006); bolts(m,[(x,-.006,z) for x in (-.29,.29) for z in (-.10,.10)],(0,-1,0),.005,.003)
# ================================================================ steam. The parts lie as on the plan; origin of A: 43.6, 1.0 (corner of the passage); of B: 47.55, -2.0 (corridor's wall)
def steam(m,P,r=.052):
    m.tube(arc(P,.13,8),r,'white',20)
    for a,b in zip(P,P[1:]):
        a,b=V(a),V(b); d=(b-a); L=d.length; d.normalize(); k=max(1,int(L/1.15))
        if L<.5: continue
        for i in range(k): q=a+d*(L*(i+.5)/k); m.lathe([(r,0),(r+.006,.002),(r+.006,.058),(r,.060)],q-d*.03,d,'pipeE',20); m.lathe([(r,0),(r+.003,.001),(r+.003,.013),(r,.014)],q+d*.075,d,'steelw',20)
@part('Steam_Pipe_A',True)
def f(m):
    x=-.11; z=2.47; steam(m,[(x,7.55,z),(x,1.6,z),(x,-2.86,z),(3.95,-2.86,z),(3.95,-3.02,z)]); steam(m,[(x,1.6,z),(x,1.6,1.46)])
    [m.box(x-.01,0,y-.02,y+.02,z+.05,z+.065,'steel',.002) for y in (6.6,4.4,2.6)]; [m.box(x-.012,x+.012,y-.02,y+.02,z+.05,2.10+1.0,'steel',.002) for y in (.1,-2.2)]; [m.box(q-.02,q+.02,-2.99,-2.86,z+.05,z+.065,'steel',.002) for q in (.9,2.4)]
    m.lathe([(.052,0),(.095,0),(.095,.022),(.052,.022)],(x,1.6,1.50),(0,0,-1),'steelw',28); m.lathe([(.0,.0),(.095,0),(.095,.022),(.030,.024),(.028,.055),(.0,.055)],(x+.012,1.6,1.462),(-.12,.05,-1),'steelw',28); bolts(m,[(x+.075*math.cos(a),1.6+.075*math.sin(a),1.50) for a in np.arange(.4,6.2,1.047)],(0,0,1),.009,.010); m.lathe([(.095,0),(.055,.004),(.05,.03)],(x,1.6,2.40),(0,0,1),'steelw',24)
@part('Steam_Pipe_B',True)   # through the machine room to the wheel on its far wall
def f(m):
    z=2.47; e=-7.88; steam(m,[(0,-.28,z),(0,e,z),(0,e,1.62)]); steam(m,[(0,e,1.10),(0,e,.0)]); [m.tube([(0,y,z+.05),(0,y,4.4)],.007,'steel',8) for y in (-1.6,-3.6,-5.6)]; [m.lathe([(.056,0),(.062,.0),(.062,.03),(.056,.03)],(0,y-.015,z),(0,1,0),'steel',18) for y in (-1.6,-3.6,-5.6)]
    for q in (1.62,1.10): m.lathe([(.052,-.012),(.10,-.012),(.10,.012),(.052,.012)],(0,e,q),(0,0,1),'steelw',28); bolts(m,[(.078*math.cos(a),e+.078*math.sin(a),q+.012) for a in np.arange(.3,6.2,1.047)],(0,0,1),.009,.008)
    m.lathe([(.05,1.112),(.075,1.16),(.105,1.26),(.112,1.36),(.105,1.46),(.075,1.56),(.05,1.608)],(0,e,0),(0,0,1),'valve',30); m.cyl((0,e+.08,1.36),(0,e+.215,1.36),.052,'valve',22,.006); m.cyl((0,e+.20,1.36),(0,e+.30,1.36),.016,'steel',14)
    m.box(-.05,.05,e-.12,e-.05,1.88,1.92,'steel',.003); 
    with m.at(m=TR((0,e+.056,2.02))@Matrix.Rotation(PI,4,'Z')): sign(m,'steam',0,0,.42,0,.006,'black')
# ================================================================ desk fan
@part('Fan_Base')            # origin: where it stands
def f(m):
    m.lathe([(0,0),(.098,0),(.104,.006),(.100,.018),(.070,.030),(.026,.040),(.020,.060),(.0165,.10),(.0165,.215),(.024,.222),(.024,.250),(0,.252)],(0,0,0),(0,0,1),'fang',44); m.lathe([(.017,0),(.017,.006),(.012,.010),(0,.010)],(0,-.070,.028),(0,-.25,1),'steel',20); m.box(-.004,.004,-.076,-.062,.036,.046,'steel',.001); [m.lathe([(.012,0),(.012,-.0)],(.07*math.cos(a),.07*math.sin(a),0),(0,0,-1),'rubber',10) for a in (0,2.1,4.2)]
    m.tube(smooth([(0,.095,.012),(.02,.17,.006),(.10,.24,.005),(.16,.36,.005)],8),.0035,'grip',8)
@part('Fan_Head')            # origin: the axis it turns on; the wind goes to -y
def f(m):
    z=.075; m.cyl((0,0,-.030),(0,0,.030),.020,'fang',18,.004); m.lathe([(0,0),(.028,.002),(.050,.018),(.058,.050),(.058,.115),(.046,.140),(.030,.146)],(0,.085,z),(0,-1,0),'fang',36); m.box(-.014,.014,-.012,.050,.0,z-.045,'fang',.005); m.cyl((0,.070,z+.055),(0,.070,z+.080),.007,'steel',12); R0=.168
    ring=lambda r,y,w=.0021:m.tube([(r*math.cos(2*PI*i/48),y,z+r*math.sin(2*PI*i/48)) for i in range(49)],w,'steel',6); ring(R0,-.098,.0042); ring(R0*.99,-.078,.0026); ring(.045,-.140,.003); [ring(r,y) for r,y in ((.085,-.136),(.125,-.126),(.11,-.050))]
    for i in range(30): a=2*PI*i/30; c,s=math.cos(a),math.sin(a); m.tube([(r*c,y,z+r*s) for r,y in ((.040,-.141),(.085,-.137),(.125,-.127),(.155,-.113),(R0,-.098),(.155,-.066),(.11,-.050),(.055,-.040))],.0014,'steel',5)
    m.lathe([(.047,0),(.047,.004),(.035,.010),(0,.012)],(0,-.139,z),(0,-1,0),'fang',32)
@part('Fan_Blur')            # what is seen of the blades while they turn
def f(m): [m.lathe([(.030,0),(.090,.006),(.146,.0)],(0,-.088+q*.0008,.075),(0,q,0),'fanx',48) for q in (-1,1)]
@part('Fan_Blades')          # turns about y; origin: the same axis as the head's
def f(m):
    z=.075; m.lathe([(.034,0),(.034,.030),(.026,.040),(0,.042)],(0,-.066,z),(0,-1,0),'fang',28)
    for k in range(3):
        G=[];U=[]
        for i in range(9):
            u=i/8; r=.026+u*.124; g=[];q=[]
            for j in range(9): v=j/8-.5; a=2*PI*k/3+v*(1.05-.12*u)+.25*u; y=-.088+v*.050*(1-.35*u)-.004*math.cos(v*3.1); e=r if u<1 else r-.030*(abs(v)*2)**3; e=min(e,.150-.032*(abs(v)*2)**3) if u>.7 else e; g.append((e*math.cos(a),y,z+e*math.sin(a))); q.append((e,v*.1))
            G.append(g);U.append(q)
        grid(m,G,U,'fanb'); grid(m,[[(x,y+.0016,w) for x,y,w in g] for g in G],U,'fanb',None,True)
# ================================================================ bronze letters
def letters(name,text,size,depth,mat):
    c=bpy.data.curves.new(name,'FONT'); c.body=text; c.size=size; c.extrude=depth/2; c.bevel_depth=.0025; c.bevel_resolution=1; c.resolution_u=5; c.align_x='CENTER'; c.space_character=1.12; c.font=bpy.data.fonts.load('C:/Windows/Fonts/bahnschrift.ttf',check_existing=True); o=bpy.data.objects.new(name,c); bpy.context.scene.collection.objects.link(o); dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o)
    m=Mod(name); P=[V((v.co.x,-v.co.z-depth/2,v.co.y)) for v in me.vertices]
    for p in me.polygons: q=[P[i] for i in p.vertices]; n=p.normal; N=V((n.x,-n.z,n.y)); m.part(); m.poly(q,[N]*len(q),[m.buv(a,N) for a in q],mat)
    ALL.append(m)
letters('Letters_Name','OFFICE OF PUBLIC HEALTH',.40,.035,'black'); letters('Letters_Motto','WE KEEP THE AIR',.20,.022,'black')
objs=[]
for m in ALL:
    big=m.name.startswith(('Duct_','Header','Gate')); o=m.build(ao=len(m.F)<9000,rays=12,reach=.22); lmuv(o,.10,.010); objs.append(o)     # 3 pixels of the final light map between two faces: with less, light bleeds from one to the next
os.makedirs(OUT,exist_ok=True); json.dump(dict(mapped=sorted(MAPPED),parts=[dict(name=o.name,lo=[round(min(v.co[i] for v in o.data.vertices),3) for i in range(3)],hi=[round(max(v.co[i] for v in o.data.vertices),3) for i in range(3)],tris=tris(o)) for o in objs]),open(HERE+'/hparts.json','w'),indent=0)
mats=sorted({s.name for o in objs for s in o.data.materials}); write(objs,OUT+'/Hea_Parts.fbx'); print(len(mats),'materials:',' '.join(x[4:] for x in mats)); print('parts done',round(time.time()-t0,1),'s')
