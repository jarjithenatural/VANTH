"""The Plant: everything that moves or that the player stands right in front of. plant_hero.py bakes these sets to real 4K.
Origins: a moving part turns about its own origin. Fronts look to -y. Shafts lie along x."""
from pkit import *
STILL=('Motor','Pedestal','Starter_Body','Switch_Main','Switch_Feeder','Console','Board','Valve_Body','Drain_Body','Lever_Base','Dynamo_Body')
def bolts(m,c,n,r,k,d,h,mat='steel',a0=0.):
    c=V(c); n=unit(n); u=n.orthogonal().normalized(); w=n.cross(u)
    for i in range(k): a=a0+2*PI*i/k; m.bolt(c+(u*math.cos(a)+w*math.sin(a))*r,n,d,h,mat)
def plate(m,x,y,z,w,cell,t=.0016):
    """printed plate screwed to a front at y"""
    c=CELL[cell]; h=w*c[3]/c[2]; m.box(x-w/2,x+w/2,y-t,y,z-h/2,z+h/2,'alu',.0004,'+y'); m.dens=1.7; label(m,cell,x,y-t-.0004,z,w-.002); m.dens=1.
    if w>.1: [m.bolt((x+s*(w/2-.007),y-t,z),(0,-1,0),.0024,.001,'steel',False) for s in (-1,1)]
def dialf(m,x,y,z,r,cell,mat='black'):
    """round instrument on a front: rim, printed face set back; needle and glass are own parts"""
    m.part(.5,True); m.lathe([(r+.012,0),(r+.012,.014),(r+.007,.019),(r+.001,.019),(r-.001,.006),(0,.006)],(x,y,z),(0,-1,0),mat,40); m.dens=2.; disc(m,x,y-.0066,z,r*.99,cell); m.dens=1.; m.part(.5,False); bolts(m,(x,y-.014,z),(0,-1,0),r+.0095,3,.0026,.0016,'steel',.5)
def disc(m,x,y,z,r,cell,n=32):
    """round printed face"""
    c=CELL[cell]; R=c[2]/2-1.; q=[(x+r*math.cos(2*PI*i/n),z+r*math.sin(2*PI*i/n)) for i in range(n)]; m.poly([(a,y,b) for a,b in q],[(0,-1,0)]*n,[((c[0]+c[2]/2+(a-x)/r*R)/2048,1-(c[1]+c[3]/2-(b-z)/r*R)/2048) for a,b in q],'sheet')
def seat(m,x,y,z,r=.017):
    """collar of a signal lamp"""
    m.lathe([(r+.006,0),(r+.006,.004),(r+.002,.008),(r-.002,.008),(r-.003,.003),(0,.003)],(x,y,z),(0,-1,0),'chrome',24)
# ================================================================ drive: what turns, and what holds it
def motor():
    m=Mod('Motor'); R=.43; c='mach'; ax=(1,0,0); m.part(.5,True); m.lathe([(R-.05,.0),(R,.0),(R,1.16),(R-.05,1.16)],(0,0,0),ax,c,48)      # frame, drive end at x=0
    m.part(.5,False)
    for i in range(44):      # cooling ribs, none where the feet and the box sit
        a=2*PI*i/44; d=math.degrees(a)%360
        if 232<d<308 or 62<d<118: continue
        e=V((0,math.cos(a),math.sin(a))); t=V((0,-e.z,e.y)); p=e*(R-.004); q=e*(R+.038); K=[p-t*.005,q-t*.0028,q+t*.0028,p+t*.005]
        for (A,B),n in (((K[0],K[1]),-t),((K[1],K[2]),e),((K[2],K[3]),t)): m.poly([A+V((.05,0,0)),B+V((.05,0,0)),B+V((1.11,0,0)),A+V((1.11,0,0))],[n]*4,[(0,0),(.04,0),(.04,1),(0,1)],c)
        for x,s in ((.05,-1),(1.11,1)): m.poly([k+V((x,0,0)) for k in K],[(s,0,0)]*4,[(0,0),(.04,0),(.04,.01),(0,.01)],c)
    m.part(.5,True)
    m.lathe([(.056,-.158),(.080,-.158),(.165,-.150),(.17,-.105),(.30,-.085),(R+.02,-.055),(R+.045,-.035),(R+.045,0),(R-.012,0)],(0,0,0),ax,c,48); m.lathe([(R-.012,1.16),(R+.045,1.16),(R+.045,1.195),(R+.02,1.21),(R+.02,1.40),(R-.02,1.43),(.17,1.45),(.165,1.49),(.080,1.50),(.05,1.50)],(0,0,0),ax,c,48); m.part(.5,False)
    for r in (.21,.255,.30,.345,.39): m.lathe([(r+.012,1.438),(r+.012,1.445),(r-.012,1.447),(r-.012,1.441)],(0,0,0),ax,'dark',40)
    bolts(m,(-.036,0,0),(-1,0,0),R+.012,12,.014,.012); bolts(m,(1.196,0,0),(1,0,0),R+.012,12,.014,.012); bolts(m,(-.150,0,0),(-1,0,0),.125,6,.010,.009)
    m.part(.5,True); [m.box(a,a+.24,s*.27-.10,s*.27+.10,-.57,-.535,c,.006,'-z') for a in (.06,.86) for s in (-1,1)]; [m.box(a+.03,a+.05,min(s*.20,s*.35),max(s*.20,s*.35),-.535,-.24,c,.004,'-z+z') for a in (.06,.86,.22-.0,1.02) for s in (-1,1)]; [m.box(a+.05,a+.20,s*.27-.012,s*.27+.012,-.535,-.27,c,.004,'-z+z') for a in (.06,.86) for s in (-1,1)]; m.part(.5,False)
    [m.bolt((a+.12,s*.335,-.535),(0,0,1),.019,.020) for a in (.06,.86) for s in (-1,1)]
    m.part(.5,True); m.box(.36,.82,-.17,.17,.41,.62,c,.010,'-z'); m.box(.345,.835,-.185,.185,.62,.640,c,.006); m.part(.5,False); [m.bolt((x,y,.640),(0,0,1),.008,.007) for x in (.365,.59,.815) for y in (-.165,.165)]
    m.lathe([(.040,0),(.040,.02),(.030,.024),(.030,.05),(.036,.052),(.036,.085),(.028,.09)],(.59,-.17,.51),(0,-1,0),'brass',20); m.tube(arc([(.59,-.24,.51),(.59,-.55,.51),(.59,-.62,-.57),(.59,-.95,-.57)],.16,7),.026,'rubber',14)
    [ring(m,(x,0,R+.115),(0,1,0),.045,.013,'cast',22,8) for x in (.20,.98)]; [m.lathe([(.034,0),(.034,.02),(.02,.028)],(x,0,R+.035),(0,0,1),'cast',16) for x in (.20,.98)]
    with m.at((0,-R-.041,0)): m.box(.50,.80,-.004,.002,-.075,.065,'alu',.001,'+y'); m.dens=1.8; label(m,'maker2',.65,-.0046,-.005,.29); m.dens=1.
    return m
def pedestal():
    """bearing between fan and coupling, split across the shaft, cooled by water"""
    m=Mod('Pedestal'); c='mach'; m.part(.5,True); m.box(-.12,.12,-.30,.30,-.57,-.53,c,.006,'-z'); m.box(-.075,.075,-.17,.17,-.53,-.012,c,.016,'-z'); m.box(-.10,.10,-.215,.215,-.052,-.002,c,.007); m.box(-.10,.10,-.215,.215,.002,.045,c,.007)
    P=[(.165*math.cos(PI*i/14),.165*math.sin(PI*i/14)) for i in range(15)]; m.extr(P,(-.088,0,.004),(.088,0,.004),(0,0,1),c,(1,1)); m.part(.5,False)
    for s in (-1,1): m.lathe([(.120,0),(.120,.012),(.085,.022),(.058,.024)],(s*.088,0,0),(s,0,0),'cast',30); [m.bolt((x,s*.190,.045),(0,0,1),.015,.020) for x in (-.055,.055)]; [m.bolt((x,s*.255,-.53),(0,0,1),.017,.018) for x in (-.07,.07)]
    m.lathe([(.026,0),(.026,.012),(.018,.014),(.018,.045),(.030,.048),(.030,.10),(.024,.106),(0,.108)],(0,0,.168),(0,0,1),'brass',20)      # oiler
    for s in (-1,1): m.lathe([(.019,0),(.019,.012),(.013,.014)],(0,s*.170,-.10),(0,s,0),'brass',6); m.tube(arc([(0,s*.175,-.10),(0,s*.255,-.10),(0,s*.255,-.36),(0,s*.42,-.36),(0,s*.42,-.57)],.05,6),.011,'copper',12); m.lathe([(.017,0),(.017,.016)],(0,s*.255,-.22),(0,0,1),'brass',6)
    m.lathe([(.035,0),(.035,.010),(.030,.014),(.028,.012),(0,.012)],(-.055,-.171,-.30),(0,-1,0),'chrome',22); return m
def fan():
    """the wheel: back plate at x=0, twelve blades, inlet ring at x=-0.62; axis through the origin"""
    m=Mod('Fan_Wheel'); c='fan'; m.part(.5,True); m.lathe([(.10,0),(.97,0),(.975,.004),(.975,.012),(.97,.016),(.10,.016)],(-.008,0,0),(1,0,0),c,56); m.lathe([(.56,0),(.62,.015),(.96,.10),(.97,.10),(.97,.094),(.625,.006),(.56,-.008)],(-.60,0,0),(1,0,0),c,56); m.lathe([(.0,-.34),(.045,-.335),(.10,-.29),(.135,-.20),(.150,-.02),(.155,0)],(-.008,0,0),(1,0,0),'cast',32)
    n=12
    for i in range(n):
        a0=2*PI*i/n; L=[]; 
        for j in range(9): t=j/8; r=.40+.57*t; a=a0-.62*t**1.15; L.append((r,a))
        P=lambda r,a,x,d:(x,r*math.cos(a)-d*math.sin(a),r*math.sin(a)+d*math.cos(a))
        for (r,a),(q,b) in zip(L,L[1:]):
            x0,x1=[-.59+.0*r+max(0,(k-.62))*.295 for k in (r,q)]; e=V((0,q*math.cos(b)-r*math.cos(a),q*math.sin(b)-r*math.sin(a))); nn=V((0,-e.z,e.y)).normalized()
            for s in (-1,1): m.poly([P(r,a,-.008,s*.003),P(q,b,-.008,s*.003),P(q,b,x1,s*.003),P(r,a,x0,s*.003)],[nn*s if nn.dot(V((0,-math.sin(a),math.cos(a))))>0 else -nn*s]*4,[(r,0),(q,0),(q,.6),(r,.6)],c)
        for (r,a),s in ((L[0],-1),(L[-1],1)): x=-.59+max(0,r-.62)*.295; m.poly([P(r,a,-.008,-.003),P(r,a,-.008,.003),P(r,a,x,.003),P(r,a,x,-.003)],[V((0,math.cos(a),math.sin(a)))*s]*4,[(0,0),(.006,0),(.006,.6),(0,.6)],c)
    m.part(.5,False); bolts(m,(-.012,0,0),(-1,0,0),.20,10,.012,.010); [m.box(-.0305,-.0085,-.030+.62*math.cos(a),.030+.62*math.cos(a),.62*math.sin(a)-.018,.62*math.sin(a)+.018,'steel',.003,'+x') for a in (1.9,)]; return m
def shaft():
    """from the casing's seal to the motor: shaft and coupling with its pins; x=0 is the motor's drive end"""
    m=Mod('Shaft'); m.part(.5,True); m.cyl((-1.62,0,0),(-.44,0,0),.056,'steel',28,.004,(1,0)); m.lathe([(.056,-.47),(.092,-.465),(.096,-.455),(.096,-.395),(.175,-.385),(.180,-.380),(.180,-.332),(.176,-.328),(.06,-.328)],(0,0,0),(1,0,0),'cast',36); m.lathe([(.06,-.320),(.176,-.320),(.180,-.316),(.180,-.268),(.175,-.263),(.096,-.253),(.096,-.178),(.092,-.172),(.056,-.170)],(0,0,0),(1,0,0),'cast',36); m.lathe([(.172,-.329),(.172,-.319)],(0,0,0),(1,0,0),'rubber',30); m.part(.5,False)
    bolts(m,(-.268,0,0),(1,0,0),.140,8,.013,.013); bolts(m,(-.380,0,0),(-1,0,0),.140,8,.013,.013); m.box(-.445,-.395,-.012,.012,.050,.0985,'steel',.002); m.box(-.253,-.18,-.012,.012,.050,.0985,'steel',.002); return m
def clamp():
    """shaft lock: a yellow clamp with one long screw that bites the coupling; origin on the shaft's axis"""
    m=Mod('Clamp'); y='yellow'; m.part(.5,True); m.box(-.055,.055,-.30,-.225,-.21,.27,y,.010); m.box(-.055,.055,.225,.30,-.21,.27,y,.010); m.box(-.055,.055,-.30,.30,.27,.345,y,.010); [m.box(-.045,.045,min(s*.184,s*.226),max(s*.184,s*.226),-.07,.07,'steelw',.006) for s in (-1,1)]; m.part(.5,False); m.lathe([(.040,0),(.040,.030),(.030,.034)],(0,0,.345),(0,0,1),'steel',6)
    [m.box(-.0565,.0565,s*.262-.012,s*.262+.012,-.23,-.19,'steelw',.003) for s in (-1,1)]; [m.tube(arc([(s*.030,-.262,-.215),(s*.030,-.262,-.57)],.02,3),.009,'steelw',10) for s in (-1,1)]; [m.tube([(s*.030,.262,-.215),(s*.030,.262,-.57)],.009,'steelw',10) for s in (-1,1)]
    with m.at((0,-.300,0)): plate(m,0,0,.03,.105,'lock')
    return m
def screw():
    """the clamp's screw with its bar; it rises along z when unscrewed; the origin is its lower tip on the coupling"""
    m=Mod('Clamp_Screw'); m.part(.5,True); pr=[(0,0),(.016,.0),(.019,.004)]
    for i in range(34): z=.02+i*.0075; pr+=[(.0165,z),(.0195,z+.00375)]
    m.lathe(pr+[(.0185,.285),(.026,.290),(.026,.335),(.022,.340),(0,.342)],(0,0,0),(0,0,1),'steelw',18); m.part(.5,False); m.cyl((-.17,0,.312),(.17,0,.312),.0085,'steelw',12,.002); [m.lathe([(.0085,-.012),(.013,-.010),(.013,.010),(.0085,.012)],(s*.165,0,.312),(1,0,0),'steelw',14) for s in (-1,1)]; return m
def starter():
    """hand starter on the hall floor: bed, two bearings, gear box with the crank's shaft at the +x end (z=0.88), shaft over the pit's edge, chain case down to the motor. x=0 is the middle of the flywheel, y=0 its axis, z=0 the floor"""
    m=Mod('Starter_Body'); c='mach'; m.part(.5,True); m.box(-.42,.86,-.38,-.27,0,.12,c,.008,'-z'); m.box(-.42,.86,.27,.38,0,.12,c,.008,'-z'); [m.box(x-.05,x+.05,-.27,.27,.02,.12,c,.006,'-y+y') for x in (-.34,.33,.74)]
    for x in (-.24,.24): m.box(x-.050,x+.050,-.13,.13,.12,.60,c,.012,'-z'); m.box(x-.060,x+.060,-.17,.17,.12,.15,c,.005,'-z'); P=[(.105*math.cos(PI*i/12),.105*math.sin(PI*i/12)) for i in range(13)]; m.extr(P,(x-.055,0,.62),(x+.055,0,.62),(0,0,1),c,(1,1)); m.box(x-.055,x+.055,-.145,.145,.585,.62,c,.005)
    m.part(.5,False); [m.bolt((x,s*.122,.62),(0,0,1),.012,.016) for x in (-.24,.24) for s in (-1,1)]; [m.lathe([(.012,0),(.012,.018),(.016,.020),(.016,.045),(0,.05)],(x,0,.724),(0,0,1),'brass',14) for x in (-.24,.24)]
    m.part(.5,True); m.box(.36,.78,-.24,.24,.12,.98,c,.022,'-z'); m.box(.345,.795,-.255,.255,.50,.530,c,.006); m.part(.5,False); [m.bolt((x,s*.248,.530),(0,0,1),.009,.010) for x in (.40,.57,.74) for s in (-1,1)]; m.lathe([(.11,0),(.11,.014),(.075,.022),(.058,.05),(.030,.052)],(.78,0,.88),(1,0,0),'cast',30); bolts(m,(.794,0,.88),(1,0,0),.092,6,.008,.007); m.lathe([(.030,0),(.030,.016),(.024,.020),(0,.020)],(.57,0,.98),(0,0,1),'brass',6); m.lathe([(.030,0),(.030,.006),(.024,.008),(0,.007)],(.780,.15,.66),(1,0,0),'chrome',24)
    # clutch housing and shaft over the pit's edge
    m.part(.5,True); m.cyl((-1.78,0,.62),(-.29,0,.62),.032,'steel',20,0,(0,0)); m.lathe([(.032,-1.02),(.12,-1.00),(.165,-.96),(.170,-.94),(.170,-.72),(.165,-.70),(.12,-.66),(.032,-.64)],(0,0,.62),(1,0,0),c,36); m.box(-1.0,-.66,-.10,.10,0,.50,c,.010,'-z'); m.box(-1.03,-.63,-.19,.19,0,.03,c,.004,'-z'); m.part(.5,False); bolts(m,(-.72,0,.62),(1,0,0),.150,8,.008,.02); [m.bolt((x,y,.03),(0,0,1),.012,.012) for x in (-.98,-.68) for y in (-.15,.15)]; m.lathe([(.18,-.86),(.18,-.80)],(0,0,.62),(1,0,0),'steelw',36); m.box(-.845,-.815,-.02,.02,.80,.94,'steelw',.004); m.tube([(-.83,0,.93),(-.83,-.30,.93),(-.83,-.30,.20)],.012,'steelw',10)
    # chain case, upright, over the motor's rear end
    P=[(.17*math.cos(a),.62+.17*math.sin(a)) for a in [PI*i/12 for i in range(13)]]+[(.17*math.cos(a),-.15+.17*math.sin(a)) for a in [PI+PI*i/12 for i in range(13)]]; m.part(.5,True); m.extr(P,(-1.86,0,0),(-1.72,0,0),(0,0,1),'yellow',(1,1)); m.part(.5,False); Q=[(a*1.09,(b-.235)*1.045+.235) for a,b in P]; m.extr(Q,(-1.795,0,0),(-1.785,0,0),(0,0,1),'yellow',(1,1)); 
    for i in range(0,26,3): a,b=Q[i]; m.bolt((-1.785,a*.955,(b-.235)*.978+.235),(1,0,0),.007,.006)
    [m.bolt((x,s*.33,.12),(0,0,1),.015,.016) for x in (-.36,.10,.55,.80) for s in (-1,1)]
    with m.at((0,-.24,0)): plate(m,.57,0,.80,.26,'starter')
    return m
def flywheel():
    """solid rim, web with six holes, turning in its frame; axis along x through the origin"""
    m=Mod('Flywheel'); m.part(.5,True); ax=(1,0,0); m.lathe([(.36,-.085),(.485,-.085),(.495,-.075),(.495,.075),(.485,.085),(.36,.085),(.35,.075),(.35,.022)],(0,0,0),ax,'cast',64); m.lathe([(.35,-.022),(.35,-.075),(.36,-.085)],(0,0,0),ax,'cast',64); m.lathe([(.032,-.115),(.085,-.115),(.090,-.110),(.090,.110),(.085,.115),(.032,.115)],(0,0,0),ax,'cast',32)
    n=6; k=10
    for i in range(n):      # six spokes
        a=2*PI*i/n; e=V((0,math.cos(a),math.sin(a))); t=V((0,-e.z,e.y)); P=[(-.030,-.016),(.030,-.016),(.034,-.010),(.034,.010),(.030,.016),(-.030,.016),(-.034,.010),(-.034,-.010)]; m.extr(P,e*.085,e*.353,(1,0,0),'cast',(0,0))
    m.cyl((-.30,0,0),(.36,0,0),.032,'steel',20,0,(0,0)); m.part(.5,False); bolts(m,(.115,0,0),ax,.060,4,.007,.006); [m.box(-.0755,.0755,.4945*math.cos(a)-.012,.4945*math.cos(a)+.012,.4945*math.sin(a)-.006,.4945*math.sin(a)+.006,'yellow',.002) for a in (.0,PI)]; m.lathe([(.4955,-.02),(.4965,-.019),(.4965,.019),(.4955,.02)],(0,0,0),ax,'yellow',64); return m
def pump():
    """the pit's drowned pump: motor on top, hose, handle; stands on the sump's floor"""
    m=Mod('Pit_Pump'); m.part(.5,True); m.lathe([(0,.0),(.13,.0),(.135,.01),(.135,.10),(.15,.11),(.15,.13),(.115,.14),(.115,.44),(.105,.46),(.05,.475),(0,.475)],(0,0,0),(0,0,1),'cylb',32); m.part(.5,False); [m.box(.134*math.cos(a)-.012,.134*math.cos(a)+.012,.134*math.sin(a)-.012,.134*math.sin(a)+.012,.012,.09,'dark',.002) for a in [2*PI*i/12 for i in range(12)]]; m.tube(arc([(-.07,0,.46),(-.07,0,.56),(.07,0,.56),(.07,0,.46)],.03,5),.009,'steel',10); m.lathe([(.035,0),(.035,.08),(.042,.085),(.042,.115),(.035,.12)],(.15,0,.07),(0,0,1),'cast',18); m.tube(arc([(.15,0,.19),(.15,0,.60),(.22,.05,1.35),(.22,.25,2.42),(.22,.75,2.58)],.25,7),.030,'rubber',16); m.tube(arc([(0,.03,.47),(0,.03,.70),(-.10,-.20,1.2),(-.12,-.26,2.52),(-.12,-.6,2.58)],.15,6),.011,'rubber',10); return m
def drive(): return [motor(),pedestal(),fan(),shaft(),clamp(),screw(),starter(),flywheel(),pump()]
def at_drive(n): return {'Motor':[TR((9.62,8.6,2.))],'Pedestal':[TR((8.78,8.6,2.))],'Fan_Wheel':[TR((7.2,8.6,2.))],'Shaft':[TR((9.62,8.6,2.))],'Clamp':[TR((9.30,8.6,2.))],'Clamp_Screw':[TR((9.30,8.6,2.182))],'Starter_Body':[TR((12.95,8.6,2.15))],'Flywheel':[TR((12.95,8.6,2.77))],'Pit_Pump':[TR((8.0,7.2,0))]}[n]
views_drive=[((5.2,7.6,2.6),(7.2,8.6,2.),58),((9.4,6.9,2.7),(9.5,8.6,2.1),50),((14.6,6.6,3.6),(12.4,8.7,2.5),58)]; lamps_drive=[(8.5,6.6,5),(12.5,6.4,5),(11,11,5)]

# ================================================================ ctrl: what hands touch, and what tells you how it stands
def lever_base():
    """spring lever on a wall plate: quadrant, coil spring on the axle, pivot at (0,-0.085,0)"""
    m=Mod('Lever_Base'); m.part(.5,True); m.box(-.11,.11,-.014,0,-.20,.20,'cabg',.004,'+y'); [m.box(min(s*.034,s*.052),max(s*.034,s*.052),-.130,-.014,-.055,.055,'cast',.010,'+y') for s in (-1,1)]; m.part(.5,False); [m.bolt((x,-.014,z),(0,-1,0),.009,.009) for x in (-.085,.085) for z in (-.17,.17)]
    m.cyl((-.075,-.085,0),(.075,-.085,0),.013,'steel',16,.002); [m.lathe([(.022,0),(.022,.010),(.017,.013)],(s*.052,-.085,0),(s,0,0),'steel',6) for s in (-1,1)]
    P=[V((.058+.022*i/60*1.,-.085+.030*math.cos(2*PI*i/12),.030*math.sin(2*PI*i/12))) for i in range(61)]; m.tube(P,.0032,'steelw',7); m.tube([P[-1],(.080,-.014,.055)],.0032,'steelw',7)
    for i in range(15): a,b=math.radians(4+i*5.2),math.radians(4+(i+1)*5.2); f=lambda q,r:(-.085-r*math.sin(q),r*math.cos(q)); p,q,r,s=f(a,.105),f(b,.105),f(b,.128),f(a,.128); [m.poly([(x,*p),(x,*q),(x,*r),(x,*s)],[(g,0,0)]*4,[(0,0),(.01,0),(.01,.02),(0,.02)],'steelw') for x,g in ((-.062,-1),(-.056,1))]; m.poly([(-.062,*s),(-.056,*s),(-.056,*r),(-.062,*r)],[(0,-math.sin(a),math.cos(a))]*4,[(0,0),(.006,0),(.006,.01),(0,.01)],'steelw')
    m.box(-.0625,-.0555,-.125,-.014,.092,.106,'steelw',.002,'+y'); return m
def lever_arm():
    """origin on the pivot; stands up, swings to the front and down"""
    m=Mod('Lever_Arm'); m.part(.5,True); m.lathe([(.013,-.030),(.030,-.030),(.032,-.027),(.032,.027),(.030,.030),(.013,.030)],(0,0,0),(1,0,0),'cast',22); m.extr([(-.011,-.005),(.011,-.005),(.011,.005),(-.011,.005)],(0,-.004,.026),(0,-.030,.345),(1,0,0),'steelw',(0,1)); m.part(.5,True); m.lathe([(.010,0),(.0155,.004),(.0165,.030),(.0150,.060),(.0165,.095),(.0170,.130),(.0140,.147),(0,.152)],(0,-.0275,.315),unit((0,-.081,.997)),'grip',20); return m
def dynamo():
    """hand dynamo on the wall: cast round housing over a gear case, terminal box, conduit; the crank's shaft at (0,-0.26,0)"""
    m=Mod('Dynamo_Body'); m.part(.5,True); m.box(-.24,.24,-.018,0,-.32,.34,'cabg',.005,'+y'); m.lathe([(.185,0),(.190,.006),(.190,.10),(.180,.115),(.150,.125),(.148,.17),(.138,.182),(.075,.190),(.060,.215),(.028,.218)],(0,-.018,0),(0,-1,0),'mach',44); m.part(.5,False); bolts(m,(0,-.136,0),(0,-1,0),.168,8,.008,.007); bolts(m,(0,-.203,0),(0,-1,0),.110,6,.007,.006)
    [m.bolt((x,-.018,z),(0,-1,0),.011,.011) for x in (-.21,.21) for z in (-.29,.31)]
    for i in range(10): a=2*PI*i/10; e=V((math.cos(a),0,math.sin(a))); m.extr([(-.004,0),(.004,0),(.003,.022),(-.003,.022)],e*.1885+V((0,-.030,0)),e*.1885+V((0,-.115,0)),e,'mach',(1,1))
    m.part(.5,True); m.box(-.08,.08,-.10,-.018,.215,.325,'cabg',.006,'+y'); m.part(.5,False); seat(m,0,-.10,.270,.016); m.cyl((0,-.055,.325),(0,-.055,.60),.012,'steelw',12,0,(0,0)); m.lathe([(.018,0),(.018,.022),(.012,.024)],(0,-.055,.325),(0,0,1),'brass',6); plate(m,0,-.018,-.265,.24,'dynamo'); return m
def crank():
    """origin on the shaft's end, turns about y; the grip runs free at 0.155 m"""
    m=Mod('Crank_Arm'); m.part(.5,True); m.lathe([(.0,-.016),(.022,-.016),(.026,-.012),(.026,.026),(.022,.030),(0,.030)],(0,0,0),(0,-1,0),'cast',22); m.extr([(-.013,-.006),(.013,-.006),(.013,.006),(-.013,.006)],(0,-.012,0),(0,-.012,.155),(1,0,0),'steelw',(1,1)); m.lathe([(0,-.007),(.019,-.007),(.020,-.005),(.020,.008),(0,.010)],(0,-.012,.155),(0,-1,0),'steelw',18); m.lathe([(.010,.010),(.0155,.013),(.0170,.035),(.0165,.080),(.0175,.110),(.0140,.122),(0,.126)],(0,-.012,.155),(0,-1,0),'grip',20); m.part(.5,False); m.bolt((0,-.030,0),(0,-1,0),.010,.006); return m
def valve_body():
    """gate valve in the main (axis x, 0.66 between its flanges), its bonnet towards -y; the wheel's shaft ends at (0,-0.60,0)"""
    m=Mod('Valve_Body'); c='mach'; m.part(.5,True); [m.lathe([(.150,-.0125),(.222,-.0125),(.225,-.0095),(.225,.0125),(.222,.0155),(.165,.018),(.158,.05),(.158,.12)],(s*.318,0,0),(-s,0,0),c,36) for s in (-1,1)]
    m.lathe([(.158,-.21),(.185,-.17),(.21,-.10),(.215,0),(.21,.10),(.185,.17),(.158,.21)],(0,0,0),(1,0,0),c,36); m.lathe([(.17,.05),(.165,.23),(.235,.235),(.235,.262),(.232,.265),(.235,.268),(.235,.295),(.16,.300),(.11,.34),(.085,.40),(.080,.43),(.062,.435)],(0,0,0),(0,-1,0),c,36); m.part(.5,False); bolts(m,(0,-.295,0),(0,-1,0),.205,12,.012,.013); [bolts(m,(s*.336,0,0),(s,0,0),.192,12,.012,.013) for s in (-1,1)]
    [m.box(min(s*.050,s*.068),max(s*.050,s*.068),-.53,-.41,-.020,.020,c,.005) for s in (-1,1)]; m.box(-.072,.072,-.555,-.525,-.034,.034,c,.007); m.lathe([(.034,0),(.034,.022),(.024,.026)],(0,-.44,0),(0,-1,0),'brass',6); m.cyl((0,-.44,0),(0,-.615,0),.0165,'steel',18,.002); return m
def valve_wheel():
    """hand wheel 0.60 across, five spokes, red; turns about y, origin in its hub"""
    m=Mod('Valve_Wheel'); m.part(.5,True); ring(m,(0,-.020,0),(0,1,0),.285,.0165,'wheelr',56,12); m.lathe([(.0175,-.030),(.040,-.030),(.044,-.026),(.044,.022),(.036,.028),(.0175,.028)],(0,0,0),(0,-1,0),'wheelr',24); 
    for i in range(5): a=2*PI*i/5+.3; e=V((math.cos(a),0,math.sin(a))); m.extr([(-.016,-.006),(.016,-.006),(.016,.006),(-.016,.006)],e*.038,e*.274+V((0,-.020,0)),(0,-1,0) if False else e.cross(V((0,1,0))),'wheelr',(0,0))
    m.part(.5,False); m.bolt((0,-.028,0),(0,-1,0),.017,.016); return m
def drain_body():
    """spring return drain valve in the main (0.44 between flanges): lever pivot at (0,-0.235,0.0); the drain leaves below through a sight glass"""
    m=Mod('Drain_Body'); c='mach'; m.part(.5,True); [m.lathe([(.150,-.0125),(.222,-.0125),(.225,-.0095),(.225,.0125),(.222,.0155),(.165,.018),(.158,.05),(.158,.20)],(s*.208,0,0),(-s,0,0),c,36) for s in (-1,1)]; m.lathe([(.075,.10),(.075,.21),(.125,.215),(.125,.232),(.122,.235),(.125,.238),(.125,.255),(.072,.258)],(0,0,0),(0,0,-1),c,30); m.lathe([(.10,.11),(.095,.165),(.085,.175),(.050,.18),(.045,.205),(.016,.207)],(0,0,0),(0,-1,0),c,28); m.part(.5,False)
    bolts(m,(0,0,-.255),(0,0,-1),.100,8,.010,.010); [bolts(m,(s*.226,0,0),(s,0,0),.192,12,.012,.013) for s in (-1,1)]; bolts(m,(0,-.176,0),(0,-1,0),.066,4,.008,.007)
    [m.box(min(s*.036,s*.052),max(s*.036,s*.052),-.275,-.165,-.040,.040,'cast',.008) for s in (-1,1)]; m.cyl((-.070,-.235,0),(.070,-.235,0),.012,'steel',14,.002); P=[V((.056+.020*i/60,-.235+.028*math.cos(2*PI*i/12),.028*math.sin(2*PI*i/12))) for i in range(61)]; m.tube(P,.0032,'steelw',7); m.tube([P[-1],(.076,-.17,.05)],.0032,'steelw',7)
    m.part(.5,True); m.lathe([(.062,.258),(.062,.30),(.080,.302),(.080,.318),(.062,.320)],(0,0,0),(0,0,-1),c,26); m.lathe([(.062,.460),(.080,.462),(.080,.478),(.062,.480),(.062,1.10),(.13,1.10),(.13,1.12)],(0,0,0),(0,0,-1),c,26); m.part(.5,False); [m.cyl((.071*math.cos(a),.071*math.sin(a),-.312),(.071*math.cos(a),.071*math.sin(a),-.468),.005,'steel',8) for a in [PI/4+i*PI/2 for i in range(4)]]; return m
def switch_main():
    """the main switch's cabinet, 0.90 wide, 2.30 high, 0.75 deep; the front plane is y=0. Socket of the charging lever at (0.24,-0.03,1.02)"""
    m=Mod('Switch_Main'); c='cabg'; m.part(.5,True); m.box(-.45,.45,.02,.75,0,.10,'dark',.003,'-z+y'); m.dens=.35; m.box(-.45,.45,.018,.75,.10,2.30,c,.004,'+y-z'); m.dens=1.; m.box(-.447,.447,0,.018,.105,.62,c,.004,'+y'); m.box(-.447,.447,0,.018,.625,1.72,c,.004,'+y'); m.box(-.447,.447,0,.018,1.725,2.295,c,.004,'+y'); m.part(.5,False)
    for z0 in (.16,1.80): [louvre(m,-.20,.20,0,z0+i*.028,c) for i in range(4 if z0>1 else 7)]
    for z in (.68,1.66,.16,.56,1.78,2.24): [m.lathe([(.011,0),(.011,.003),(.007,.005),(0,.005)],(s*.415,0,z),(0,-1,0),'steel',14) for s in (-1,1)]
    m.part(.5,True); m.box(-.36,.36,-.010,0,.80,1.48,'plate',.004,'+y'); m.part(.5,False); [m.bolt((x,-.010,z),(0,-1,0),.006,.005) for x in (-.335,.335) for z in (.825,1.455)]
    with m.at((0,-.010,0)):
        plate(m,0,0,1.565-.0,.38,'main') if False else None
        dialf(m,-.19,0,1.27,.105,'d_volt'); plate(m,-.19,0,1.125,.17,'ctrlv'); plate(m,.24,0,.925,.17,'charge'); plate(m,-.24,0,.99,.105,'close'); plate(m,-.09,0,.99,.105,'trip')
        for x,c2 in ((-.24,'pgreen'),(-.09,'pred')): m.lathe([(.040,0),(.040,.006),(.034,.010),(.032,.004),(0,.004)],(x,0,.905),(0,-1,0),'chrome',30)
        for x,z in ((.03,1.33),(.03,1.21)): m.box(x-.062,x+.062,-.012,0,z-.037,z+.037,'black',.004,'+y'); m.box(x-.050,x+.050,-.0135,-.011,z-.025,z+.025,'void',0,'+y')
        m.lathe([(.055,0),(.055,.010),(.042,.018),(.036,.018),(.034,.004),(0,.004)],(.24,0,1.02),(0,-1,0),'cast',28); bolts(m,(.24,-.010,1.02),(0,-1,0),.0485,4,.005,.004)
    plate(m,0,0,1.60,.36,'main'); m.part(.5,False); m.box(-.445,-.425,-.012,0,1.05,1.25,'steelw',.003,'+y'); return m
def flag(name,a,b):
    """a two-sided drum behind a window: turns half round about x; side one looks to -y"""
    m=Mod(name); w=.049; m.box(-w,w,-.0006,.0006,-.0235,.0235,'black',0); m.dens=2.; label(m,a,0,-.0012,0,.092); c=CELL[b]; h=.092*c[3]/c[2]; m.sheet((.046,.0012,h/2),(-.046,.0012,h/2),(-.046,.0012,-h/2),(.046,.0012,-h/2),(c[0],c[1],c[2],c[3]),'sheet'); m.dens=1.; return m
def push(name,mat):
    m=Mod(name); m.lathe([(0,-.004),(.029,-.004),(.030,.006),(.0285,.014),(.024,.0165),(0,.0175)],(0,0,0),(0,-1,0),mat,30); return m
def charge():
    """charging lever: origin in the socket, stands up at an angle, pumped down and up about x"""
    m=Mod('Charge_Arm'); m.lathe([(0,-.004),(.030,-.004),(.030,.012),(.026,.016),(0,.018)],(0,0,0),(0,-1,0),'steelw',22); m.tube(arc([(0,-.008,0),(0,-.045,.02),(0,-.075,.30)],.03,5),.0105,'steelw',14); m.lathe([(.0105,0),(.0160,.004),(.0170,.05),(.0165,.10),(.0140,.118),(0,.122)],(0,-.0655,.215),unit((0,-.107,.994)),'grip',20); return m
def feeder():
    """one feeder cabinet, 0.60 wide, 2.30 high; handle's axle at (0.0,-0.012,1.16), earth lamp at (0.17,-0.004,1.62), running lamp at (-0.17,…)"""
    m=Mod('Switch_Feeder'); c='cabg'; m.part(.5,True); m.box(-.30,.30,.02,.75,0,.10,'dark',.003,'-z+y'); m.dens=.35; m.box(-.30,.30,.018,.75,.10,2.30,c,.004,'+y-z'); m.dens=1.; m.box(-.297,.297,0,.018,.105,.78,c,.004,'+y'); m.box(-.297,.297,0,.018,.785,1.86,c,.004,'+y'); m.box(-.297,.297,0,.018,1.865,2.295,c,.004,'+y'); m.part(.5,False); [louvre(m,-.17,.17,0,.20+i*.030,c) for i in range(7)]; [louvre(m,-.17,.17,0,1.98+i*.030,c) for i in range(4)]
    [m.cyl((-.2995,-.004,z-.035),(-.2995,-.004,z+.035),.0055,'steel',10) for z in (.22,.66,.90,1.74,1.95,2.21)]; [(m.lathe([(.014,0),(.014,.004),(.009,.006),(0,.006)],(.262,0,z),(0,-1,0),'steel',16),m.box(.2605,.2635,-.0068,-.0060,z-.007,z+.007,'void',0)) for z in (.44,1.32,2.08)]
    m.part(.5,True); m.lathe([(.088,0),(.088,.008),(.080,.012),(.046,.013),(.040,.022),(.018,.023)],(0,0,1.16),(0,-1,0),'black',36); m.part(.5,False); bolts(m,(0,-.012,1.16),(0,-1,0),.070,4,.005,.004,'steel',PI/4); plate(m,0,0,1.295,.055,'on'); plate(m,.135,0,1.16,.055,'off'); seat(m,.17,0,1.62); seat(m,-.17,0,1.62); plate(m,.17,0,1.565,.10,'earth'); m.box(-.055,.055,-.014,0,1.565,1.675,'black',.005,'+y'); m.dens=2.; label(m,'d_amp',0,-.0146,1.62,.092); m.dens=1.; m.tube([(0,-.0165,1.612),(-.026,-.0165,1.588)],.0008,'black',5); return m
def handle():
    """rotary handle of a feeder: origin on its axle, points up = on; turns about y"""
    m=Mod('Feeder_Handle'); m.part(.5,True); m.lathe([(0,.0),(.030,0),(.032,.004),(.032,.020),(.026,.028),(0,.030)],(0,0,0),(0,-1,0),'pred',26); m.extr([(-.013,-.010),(.013,-.010),(.015,.0),(.011,.012),(-.011,.012),(-.015,0)],(0,-.022,-.040),(0,-.022,.100),(1,0,0),'pred',(1,1)); m.box(-.002,.002,-.0355,-.033,.06,.095,'plast',0); return m
def console():
    """desk on the platform, 1.50 wide: sloped front with two large and two small instruments, lamps of the four conditions, a bracket for the clutch at the right, the damper's column at the left. Front to -y, the desk's edge at y=0"""
    m=Mod('Console'); c='cabg'; m.part(.5,True); m.box(-.75,.75,.10,.60,0,.09,'dark',.003,'-z'); m.dens=.5; m.box(-.75,.75,.07,.62,.09,.80,c,.005,'-z'); m.dens=1.
    P=[(0,.80),(0,.845),(.30,.93),(.42,1.28),(.62,1.28),(.62,.80)]; W=.75
    F=lambda a,b,mt:(m.part(.5,True),m.poly([(-W,*a),(W,*a),(W,*b),(-W,*b)],[V((0,b[1]-a[1],-(b[0]-a[0]))).normalized()*(-1 if (b[1]-a[1])>=0 and False else 1)]*4,[(0,0),(1.5,0),(1.5,.3),(0,.3)],mt))
    pts=[(y,z) for y,z in P]; 
    for i in range(6):
        a,b=pts[i],pts[(i+1)%6]; d=(b[0]-a[0],b[1]-a[1]); n=V((0,-d[1],d[0])).normalized(); m.part(.5,True); m.poly([(-W,*a),(W,*a),(W,*b),(-W,*b)],[n]*4,[(0,0),(1.5,0),(1.5,math.hypot(*d)),(0,math.hypot(*d))],c)
    for s in (-1,1): m.part(.5,True); m.poly([(s*W,y,z) for y,z in pts],[(s,0,0)]*6,pts,c); m.box(min(s*W,s*(W+.012)),max(s*W,s*(W+.012)),-.006,.626,.794,.850,'steelw',.004)
    m.part(.5,False); m.box(-W,W,-.008,.002,.798,.848,'steelw',.004)
    [pull(m,x,.07,.62,.14,True) for x in (-.05,.05)]; [m.box(x-.0015,x+.0015,.0685,.0705,.12,.78,'void',0) for x in (0,)]
    t=math.atan2(.35,.12); 
    with m.at((0,.36,1.105),0): pass
    M=TR((0,.36,1.105))@RX(-(PI/2-t))      # the upright panel: y=0 plane, z up along the slope
    with m.at(m=M):
        m.part(.5,True); m.box(-.70,.70,-.006,.001,-.150,.150,'plate',.002,'+y'); m.part(.5,False); [m.bolt((x,-.006,z),(0,-1,0),.005,.004) for x in (-.68,0.,.68) for z in (-.135,.135)]
        with m.at((0,-.006,0)):
            dialf(m,-.46,0,.020,.100,'d_start'); dialf(m,-.18,0,.020,.100,'d_blow'); dialf(m,.055,0,.028,.075,'d_air'); 
            for x,k in ((-.46,'n_start'),(-.18,'n_blow'),(.055,'n_air')): plate(m,x,0,-.118,.095,k)
            for i in range(4): z=.105-i*.068; seat(m,.225,0,z,.015); plate(m,.455,0,z,.36,f'cond_{i+1}')
    M=TR((0,.15,.8875))@RX(-(PI/2-math.atan2(.085,.30)))
    with m.at(m=M): m.part(.5,False); plate(m,.0,0,.0,.21,'n_blow') if False else None; m.dens=1.5; label(m,'c_start',-.42,-.0012,.0,.25); m.dens=1.; m.box(-.55,-.29,-.0008,.0002,-.125,.125,'plast',0,'+y')
    # clutch: a slotted housing at the right
    m.part(.5,True); m.box(.44,.64,.06,.24,.86,.985,'cast',.012,'-z'); m.part(.5,False); m.box(.528,.552,.055,.235,.984,.9865,'void',0,'-z'); [m.bolt((x,y,.985),(0,0,1),.006,.005) for x in (.46,.62) for y in (.08,.22)]
    with m.at((.54,.06,0)): plate(m,0,0,.928,.135,'clutch')
    m.part(.5,True); m.lathe([(.075,0),(.075,.010),(.045,.014),(.042,.20),(.052,.205),(.052,.225),(.020,.228)],(.18,.15,.885),(0,0,1),'cast',28) if False else None
    return m
def clutch():
    """clutch lever: origin on its axle 0.1 below the slot; stands towards +y (out), pulled to -y (in)"""
    m=Mod('Clutch_Arm'); m.part(.5,True); m.extr([(-.010,-.006),(.010,-.006),(.010,.006),(-.010,.006)],(0,0,.0),(0,0,.34),(1,0,0),'steelw',(1,1)); m.lathe([(.011,0),(.018,.004),(.0195,.03),(.017,.07),(.019,.11),(.0150,.128),(0,.133)],(0,0,.30),(0,0,1),'gripr',20); m.tube(arc([(0,-.014,.26),(0,-.040,.30),(0,-.034,.38)],.02,4),.0042,'steel',8); return m
def damper():
    """column with a hand wheel for the damper, beside the console: origin on the floor, wheel's hub at z=1.00"""
    m=Mod('Damper_Column'); m.part(.5,True); m.lathe([(.13,0),(.13,.014),(.060,.022),(.052,.05),(.050,.80),(.066,.82),(.070,.90),(.060,.94),(.034,.955),(.018,.957)],(0,0,0),(0,0,1),'mach',32); m.part(.5,False); bolts(m,(0,0,.014),(0,0,1),.105,4,.011,.012,'steel',PI/4); m.cyl((0,0,.95),(0,0,1.02),.015,'steel',14,.002); m.box(-.014,.014,-.0535,-.048,.30,.70,'steel',.002,'+y'); m.box(-.004,.004,-.0545,-.053,.31,.69,'void',0,'+y')
    with m.at((0,-.075,0)): m.box(-.085,.085,0,.02,.735,.80,'alu',.002); plate(m,0,0,.7675,.16,'damper')
    for z,k in ((.66,'open'),(.34,'shut')): 
        with m.at((.0,-.0535,0)): plate(m,.055,0,z,.06,k)
    return m
def damper_wheel():
    m=Mod('Damper_Wheel'); m.part(.5,True); ring(m,(0,0,.018),(0,0,1),.190,.0125,'wheelr',44,11); m.lathe([(.0155,-.022),(.032,-.022),(.034,-.018),(.034,.020),(.028,.024),(0,.024)],(0,0,0),(0,0,1),'wheelr',22)
    for i in range(4): a=PI/2*i+.4; e=V((math.cos(a),math.sin(a),0)); m.extr([(-.012,-.005),(.012,-.005),(.012,.005),(-.012,.005)],e*.030,e*.182+V((0,0,.018)),e.cross(V((0,0,1))),'wheelr',(0,0))
    m.lathe([(.008,0),(.0135,.004),(.0145,.04),(.012,.065),(0,.07)],(.17,.085,.030),(0,0,1),'grip',16); return m
def pointer(name,r,w): m=Mod(name); m.lathe([(0,-.001),(.009*r/.1,-.001),(.009*r/.1,.004),(0,.005)],(0,0,0),(0,-1,0),'black',16); m.extr([(-.0008,-w),(.0008,-w),(.0008,w),(-.0008,w)],(0,-.001,-r*.22),(0,-.001,r*.0),(1,0,0),'black',(1,1)); k=[(-w,0),(w,0),(w*.25,r*.80),(-w*.25,r*.80)]; m.poly([(a,-.0018,b) for a,b in k],[(0,-1,0)]*4,k,'pred'); return m
def board():
    """the four conditions on the wall, 0.86 wide; lamps at x=-0.34, z = 0.135, 0.015, -0.105, -0.225"""
    m=Mod('Board'); m.part(.5,True); m.box(-.43,.43,-.075,0,-.31,.33,'cabg',.007,'+y'); m.box(-.40,.40,-.079,-.074,-.285,.305,'plate',.002,'+y'); m.part(.5,False); [m.bolt((x,-.079,z),(0,-1,0),.006,.005) for x in (-.385,.385) for z in (-.27,.29)]; m.dens=1.6; label(m,'ready',0,-.0796,.245,.70); m.dens=1.
    for i in range(4): z=.135-i*.120; seat(m,-.34,-.079,z,.020); m.dens=1.4; label(m,f'cond_{i+1}',.03,-.0796,z,.60); m.dens=1.
    m.cyl((.30,-.035,.33),(.30,-.035,.75),.012,'steelw',12,0,(0,0)); m.lathe([(.018,0),(.018,.02),(.012,.022)],(.30,-.035,.33),(0,0,1),'brass',6); return m
def gauge():
    """pressure gauge with a syphon pipe, stands on a line; face centre at (0,-0.055,0.24)"""
    m=Mod('Gauge'); m.part(.5,True); m.lathe([(.078,0),(.080,.004),(.080,.040),(.076,.046),(.069,.046),(.067,.030),(0,.030)],(0,-.010,.24),(0,-1,0),'brass',40); m.dens=2.; disc(m,0,-.0406,.24,.0668,'d_press'); m.dens=1.; m.part(.5,False); m.tube(arc([(0,-.030,.165),(0,-.030,.12),(.028,-.03,.105),(0,-.03,.075),(0,-.02,.05),(0,0,0)],.012,4),.0065,'copper',10); m.lathe([(.013,0),(.013,.018)],(0,-.030,.145),(0,0,1),'brass',6); return m
def chainwheel():
    """sheave on the shutter's box, turns about y"""
    m=Mod('Chain_Wheel'); m.lathe([(.012,-.022),(.03,-.022),(.03,-.012),(.085,-.010),(.100,-.022),(.106,-.020),(.094,0),(.106,.020),(.100,.022),(.085,.010),(.03,.012),(.03,.030),(.012,.030)],(0,0,0),(0,-1,0),'cast',36); return m
def chain():
    """0.40 m of round link chain, pitch 0.040; stacked, and moved by whole pairs of links it runs for ever"""
    m=Mod('Chain'); P=.0400; r=.0036
    for i in range(10):
        z=.02+i*P; h=.0145; w=.0095; L=[]
        for k in range(17): a=2*PI*k/16; x=w*math.cos(a); y=(h if math.sin(a)>0 else -h)*(1 if abs(math.sin(a))>1e-6 else 0)+w*math.sin(a); L.append((x,y))
        m.tube([(x,0,z+y) if i%2 else (0,x,z+y) for x,y in L],r,'steelw',7)
    return m
def button():
    """lift call: plate with a button's collar and a pilot; front y=0"""
    m=Mod('Call_Plate'); m.box(-.055,.055,-.006,0,-.085,.085,'steel',.003,'+y'); m.lathe([(.030,0),(.030,.004),(.025,.007),(.023,.002),(0,.002)],(0,-.006,-.020),(0,-1,0),'chrome',28); seat(m,0,-.006,.045,.010); [m.bolt((0,-.006,z),(0,-1,0),.004,.002,'steel',False) for z in (-.072,.072)]; return m
def ctrl(): return [lever_base(),lever_arm(),dynamo(),crank(),valve_body(),valve_wheel(),drain_body(),switch_main(),flag('Flag_Charge','chg_n','chg_y'),flag('Flag_Main','off','on'),push('Push_Green','pgreen'),push('Push_Red','pred'),charge(),feeder(),handle(),console(),clutch(),damper(),damper_wheel(),pointer('Needle_L',.1,.0032),pointer('Needle_S',.066,.0024),board(),gauge(),chainwheel(),chain(),button()]
def at_ctrl(n):
    f=[TR((1.0+i*.6,0,0)) for i in range(2)]; return {'Lever_Base':[TR((-1.2,0,1.3))],'Lever_Arm':[TR((-1.2,-.085,1.3)),TR((4.7,.065,1.12))],'Dynamo_Body':[TR((-2.0,0,1.15))],'Crank_Arm':[TR((-2.0,-.25,1.15))@RY(.6)],'Valve_Body':[TR((3.6,.3,1.12))],'Valve_Wheel':[TR((3.6,-.29,1.12))],'Drain_Body':[TR((4.7,.3,1.12))],'Switch_Main':[TR((.2,0,0))],'Flag_Charge':[TR((.23,-.0225,1.33))],'Flag_Main':[TR((.23,-.0225,1.21))],'Push_Green':[TR((-.04,-.018,.905))],'Push_Red':[TR((.11,-.018,.905))],'Charge_Arm':[TR((.44,-.02,1.02))],'Switch_Feeder':f,'Feeder_Handle':[a@TR((0,-.022,1.16)) for a in f[:1]]+[f[1]@TR((0,-.022,1.16))@RY(PI/2)],'Console':[TR((-4.3,0,0))],'Clutch_Arm':[TR((-3.76,.15,.88))@RX(-.35)],'Damper_Column':[TR((-5.35,.15,0))],'Damper_Wheel':[TR((-5.35,.15,1.0))],'Needle_L':[TR((.01,-.024,1.27))@RY(-1.2)],'Needle_S':[TR((-1.2,-.055,1.95))@RY(-2)],'Board':[TR((-1.2,0,2.1))] if False else [TR((-2.95,.0,1.75))],'Gauge':[TR((-1.2,0,1.71))],'Chain_Wheel':[TR((-1.6,-.05,1.95))],'Chain':[TR((-1.7,-.05,1.55-i*.4)) for i in range(3)],'Call_Plate':[TR((-1.6,0,1.35))]}[n]
views_ctrl=[((.6,-1.7,1.6),(.75,0,1.2),56),((-4.5,-1.35,1.75),(-4.5,.3,.98),58),((-1.75,-1.25,1.5),(-1.75,0,1.45),58),((3.4,-1.7,1.7),(4.0,.2,1.05),58)]; lamps_ctrl=[(.6,-1.6,3.),(-4.4,-1.6,3.),(-1.8,-1.6,3.),(4.,-1.6,3.)]

# ================================================================ doors
def slats(name,W,H,gap=.0):
    """rolling shutter: curved steel slats, a heavy foot with a rubber lip, guides left out. Origin at the floor, middle; seen from both sides"""
    m=Mod(name); w=W/2+.045; p=.095; n=int((H+.10)/p); t='shut'; m.part(.5,True); m.box(-w,w,-.022,.022,.012,.105,'steelw',.005); m.box(-w,w,-.016,.016,.0,.014,'rubber',.002)
    A=[(-.012,0),(-.020,.020),(-.022,.045),(-.018,.070),(-.008,.082),(-.008,.0905),(-.012,.095)]
    for i in range(n):
        z=.105+i*p; m.part(.46+.08*((i*5)%7)/6,True)
        for s in (-1,1):
            for (y,a),(q,b) in zip(A,A[1:]): e=V((0,q-y,b-a)); nn=V((0,-e.z,e.y)).normalized(); y1,y2=y+(.004 if s>0 else 0),q+(.004 if s>0 else 0); m.poly([(-w,y1,z+a),(w,y1,z+a),(w,y2,z+b),(-w,y2,z+b)],[nn if s<0 else -nn]*4,[(0,z+a),(2*w,z+a),(2*w,z+b),(0,z+b)],t)
    m.part(.5,False); [m.bolt((x,s*.022,.06),(0,s,0),.010,.007) for x in (-w*.75,-w*.25,w*.25,w*.75) for s in (-1,1)]; [m.tube(arc([(x-.07,-.022,.075),(x-.07,-.062,.075),(x+.07,-.062,.075),(x+.07,-.022,.075)],.018,4),.0075,'steelw',10) for x in (0.,)]
    m.dens=1.; m.part(.5,True); return m
def leaf(name,W,H,s,mat='doorp',bar=True,glass=False,lab=None):
    """steel door leaf: origin at the hinge line, floor; the leaf runs to x = s*W; front -y, thickness 0.05 (y 0 to 0.05)"""
    m=Mod(name); X=lambda a:s*a; bx=lambda a,b,*r:m.box(min(X(a),X(b)),max(X(a),X(b)),*r); m.part(.5,True); bx(.004,W-.003,0,.05,.010,H-.004,mat,.004); m.part(.5,False)
    for y0,y1,k in ((-.0035,0,'+y'),(.05,.0535,'-y')): bx(.10,W-.10,y0,y1,.22,.98,mat,.003,k); bx(.10,W-.10,y0,y1,1.16,H-.16,mat,.003,k)
    [m.cyl((X(.0),.054,z-.07),(X(.0),.054,z+.07),.012,'steel',14,.002) for z in (.24,H-.26)]; m.box(min(X(.03),X(W-.03)),max(X(.03),X(W-.03)),-.0022,0,.02,.17,'steel',.001,'+y'); bx(.03,W-.03,.05,.0522,.02,.17,'steel',.001,'-y')
    if bar:      # push bar on the back (+y), lever plate on the front
        [m.box(min(X(a),X(a+.05)),max(X(a),X(a+.05)),.05,.115,1.00,1.12,'cast',.006,'-y') for a in (.06,W-.12)]; m.lathe([(.014,0),(.014,abs(W-.20))],(X(.10),.098,1.06),(s,0,0),'steel',16); m.cyl((X(W-.095),.060,1.12),(X(W-.095),.060,H-.03),.007,'steel',10); m.cyl((X(W-.095),.060,.03),(X(W-.095),.060,1.0),.007,'steel',10); [m.box(min(X(W-.115),X(W-.075)),max(X(W-.115),X(W-.075)),.05,.075,z-.015,z+.015,'cast',.003,'-y') for z in (.35,1.62,H-.08)]
    m.box(min(X(W-.115),X(W-.065)),max(X(W-.115),X(W-.065)),-.006,0,.93,1.17,'steel',.002,'+y'); m.lathe([(.012,0),(.012,.045),(.010,.048)],(X(W-.09),-.006,1.09),(0,-1,0),'steel',14); m.tube(arc([(X(W-.09),-.046,1.09),(X(W-.09)-s*.115,-.046,1.09)],.01,3),.0095,'steel',12); m.lathe([(.0105,0),(.0105,.003),(0,.004)],(X(W-.09),-.006,.985),(0,-1,0),'brass',16)
    if lab: m.dens=1.4; label(m,lab,X(W/2),-.0042,1.62,.44); m.dens=1.
    return m
def liftdoor():
    """one panel of the lift's doors, 0.82 wide, 2.27 high, ribbed; origin at its middle, floor"""
    m=Mod('Lift_Door'); w=.41; m.part(.5,True); m.box(-w,w,0,.030,.008,2.27,'liftp',.003); m.part(.5,False)
    for i in range(6): x=-.33+i*.132; m.extr([(-.018,0),(.018,0),(.012,.007),(-.012,.007)],(x,0,.20),(x,0,2.12),(0,-1,0) if False else (1,0,0),'liftp',(1,1))
    m.box(-w,w,-.0018,0,.012,.165,'steel',.001,'+y'); m.box(w-.012,w+.004,.006,.024,.01,2.268,'rubber',.003); return m
def doors(): return [slats('Shutter_A',1.8,2.4),slats('Shutter_B',1.2,2.2),leaf('Fire_L',.80,2.30,1,lab='keepshut'),leaf('Fire_R',.80,2.30,-1),leaf('Entrance',1.40,2.30,1,bar=False),liftdoor()]
def at_doors(n): return {'Shutter_A':[TR((-2.2,0,0))],'Shutter_B':[TR((-.3,0,.35))],'Fire_L':[TR((.8,0,0))],'Fire_R':[TR((2.42,0,0))@RZ(-.7)],'Entrance':[TR((2.9,0,0))],'Lift_Door':[TR((4.8,0,0)),TR((5.63,0,0))]}[n]
views_doors=[((-.6,-3.2,1.6),(-1.0,0,1.2),56),((2.2,-2.6,1.6),(2.2,0,1.2),58),((4.6,-2.3,1.6),(4.7,0,1.2),58)]; lamps_doors=[(-1.4,-2.4,3.2),(2.,-2.4,3.2),(4.8,-2.2,3.2)]
