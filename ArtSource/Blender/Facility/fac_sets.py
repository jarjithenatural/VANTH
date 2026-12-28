"""Research facility, laboratories: the machines and the furniture that get baked sets. fac_hero.py bakes them."""
from fkit import *
STILL=('Fume_Body','Fume_Fill','Bench_A','Bench_B','Bench_S','Bench_End','Bench_W','Shelf','Wall_Shelf','Lab_Door','Incubator','Shower')
# ---------------------------------------------------------------- fume cupboard: 1.50 wide, 0.90 deep, 2.55 high
def fume_body():
    m=Mod('Fume_Body'); W=.75; w='shellw'; m.part(.5,True)
    m.box(-.74,.74,.07,.86,0,.09,'dark',.002,'-z+z+y'); m.dens=.35; m.box(-W,W,.022,.90,.09,.856,w,.003,'-z+y+z'); m.dens=1.
    for s in (-1,1):      # doors of the cabinet
        a,b=sorted((s*.0018,s*.747)); m.part(.52+.02*s,True); m.box(a,b,0,.021,.096,.850,w,.003,'+y'); m.part(.5,False)
        for z in (.150,.176,.202,.228,.700,.726,.752,.778): louvre(m,a+.12,b-.12,0,z,w)
        pull(m,s*.055,0,.54,.15,True)
        for z in (.19,.74): m.cyl((s*.7485,-.003,z-.03),(s*.7485,-.003,z+.03),.0055,'steel',10)
    m.part(.5,True); m.box(-W,W,-.036,.90,.856,.886,'epoxy',.005,'+y')
    m.box(-W,W,-.036,-.014,.886,.8945,'epoxy',.003,'-z')      # raised front edge: what is spilled stays inside
    m.part(.5,False); m.lathe([(.082,0),(.082,.007),(.076,.0095),(.066,.0095),(.062,.004),(0,.004)],(-.44,.60,.886),(0,0,1),'epoxy',28)
    for i in range(-2,3): m.box(-.44+i*.021-.004,-.44+i*.021+.004,.60-.05,.60+.05,.8902,.8925,'steel',.001,'-z')
    m.part(.5,True); m.extr([(-.045,.004),(-.036,.013),(0,.017),(.045,.011),(.052,.006),(0,.009),(-.036,.001)],(-.636,.012,.912),(.636,.012,.912),(0,0,1),'steel',(0,0)); m.part(.5,False)
    for x in (-.5,0,.5): m.box(x-.012,x+.012,-.006,.03,.886,.916,'steel',.002,'-z')
    m.part(.5,True)
    for s in (-1,1):
        a,b=sorted((s*.636,s*W)); m.box(a,b,0,.13,.886,2.12,w,.004,'+y-z'); a,b=sorted((s*.642,s*W)); m.dens=.5; m.box(a,b,.13,.90,.886,2.535,w,0,'-y+y-z+z'+('+x' if s<0 else '-x')); m.dens=1.; m.box(a,b,.05,.13,2.12,2.535,w,0,'-y+y+z'+('+x' if s<0 else '-x')); a,b=sorted((s*.628,s*.642)); m.box(a,b,.13,.88,.886,2.34,'liner',.002,'-z+z+y'+('-x' if s<0 else '+x'))
        m.part(.5,False); a,b=sorted((s*.616,s*.636))
        for y0,y1 in ((.046,.050),(.090,.094)): m.box(a,b,y0,y1,.93,2.13,'alu',.001,'-z+z'+('-x' if s<0 else '+x'))
        m.part(.5,True)
    m.box(-.64,.64,.862,.90,.886,2.53,'liner',.002,'+y-z+z'); m.box(-.605,.605,.800,.812,.975,1.590,'liner',.003); m.box(-.605,.605,.790,.802,1.640,2.215,'liner',.003); m.box(-.64,.64,.13,.862,2.330,2.35,'liner',.002,'+y+z')
    m.part(.5,False)
    for x in (-.55,.55):
        for z in (1.02,1.55,1.69,2.16): m.bolt((x,.800 if z<1.6 else .790,z),(0,-1,0),.007,.005,'steel')
    # lattice for clamps
    for x in (-.42,0,.42): m.cyl((x,.745,.886),(x,.745,1.70),.0062,'steelz',10); m.lathe([(.016,0),(.016,.006),(.009,.012)],(x,.745,.886),(0,0,1),'cast',14)
    for z in (1.22,1.62): m.cyl((-.56,.732,z),(.56,.732,z),.0062,'steel',10)
    for x in (-.42,0,.42):
        for z in (1.22,1.62): m.box(x-.013,x+.013,.722,.756,z-.013,z+.013,'cast',.003); m.cyl((x+.013,.739,z),(x+.030,.739,z),.0035,'cast',8)
    # lamp frame in the ceiling
    for a in ((-.47,.47,.30,.315),(-.47,.47,.435,.45),(-.47,-.455,.315,.435),(.455,.47,.315,.435)): m.box(a[0],a[1],a[2],a[3],2.318,2.332,'alu',.002,'+z')
    # fascia
    m.part(.5,True); m.box(-W,W,0,.05,2.12,2.55,w,.004); m.dens=.35; m.box(-W,W,.05,.90,2.535,2.55,w,.002,'-y+y'); m.dens=1.; m.part(.5,False); m.box(.10,.715,-.0045,.002,2.205,2.465,'slate',.002,'+y')
    m.box(.150,.300,-.012,-.004,2.300,2.395,'dark',.003,'+y'); label(m,'meter',.225,-.0126,2.3475,.132); m.box(.236,.2375,-.0150,-.0140,2.345,2.387,'pred',0,'+y')
    m.box(.1505,.2995,-.0125,-.0118,2.295,2.300,'dark',0)
    for x in (.38,.44): m.lathe([(.0135,0),(.0135,.004),(.0105,.006),(.0095,.005)],(x,-.0045,2.352),(0,-1,0),'chrome',18)
    for x in (.53,.63): m.lathe([(.023,0),(.023,.002),(.017,.004),(.016,.016),(.013,.018),(0,.018)],(x,-.0045,2.352),(0,-1,0),'black',22); m.box(x-.0016,x+.0016,-.0232,-.0224,2.352,2.366,'plast',0)
    m.dens=1.6; label(m,'air',.225,-.0052,2.247,.115); m.dens=1.
    for x,z in ((.112,2.217),(.703,2.217),(.112,2.453),(.703,2.453)): m.bolt((x,-.0045,z),(0,-1,0),.004,.002,'steel',False)
    # services on the posts
    for z,c in ((1.16,'pyellow'),(1.29,'pyellow'),(1.42,'pgrey')): knob(m,(-.693,0,z),(0,-1,0),c); nozzle(m,(-.628,.30+(.10 if c=='pgrey' else 0)+(.0 if z<1.2 else .05),z+.02),(1,0,0),c)
    knob(m,(.693,0,1.42),(0,-1,0),'pgreen')
    with m.at((.694,0,0)):
        for z in (1.16,1.29):
            m.box(-.043,.043,-.011,0,z-.043,z+.043,'plast',.004,'+y'); m.lathe([(.0215,0),(.0205,.0012),(.0195,.0002),(0,.0002)],(0,-.011,z-.006),(0,-1,0),'plast',20); m.box(-.007,.007,-.0145,-.011,z+.022,z+.034,'plast',.001,'+y')
            for a,b in ((-.0095,0),(.0095,0),(0,.0085)): m.box(a-.0032,a+.0032,-.0122,-.0111,z-.006+b-.0018,z-.006+b+.0018,'void',0,'+y')
    # water: a swan neck over the cup, fed from the left wall
    m.lathe([(.020,0),(.020,.004),(.013,.008),(.012,.03)],(-.628,.60,1.26),(1,0,0),'pgreen',16); m.tube(arc([(-.60,.60,1.26),(-.545,.60,1.26),(-.545,.60,1.36),(-.44,.60,1.36),(-.44,.60,1.27)],.04,7),.0075,'chrome',10); m.lathe([(.0095,0),(.0095,.012),(.006,.016),(.0055,.034)],(-.44,.60,1.276),(0,0,-1),'chrome',12)
    # on the roof: collar, flange, actuator
    m.lathe([(.178,0),(.178,.008),(.127,.008),(.127,.150)],(0,.50,2.55),(0,0,1),'galvf',36)
    for i in range(8): a=PI/8+i*PI/4; m.bolt((.155*math.cos(a),.50+.155*math.sin(a),2.558),(0,0,1),.006,.006,'steel')
    m.lathe([(.1285,0),(.134,.004),(.134,.026),(.1285,.030)],(0,.50,2.655),(0,0,1),'steel',36); m.box(.13,.165,.485,.515,2.660,2.682,'steel',.003); m.box(.36,.60,.40,.62,2.55,2.675,'grey',.004,'-z'); m.tube(arc([(.42,.51,2.675),(.42,.51,2.72),(.42,.80,2.72),(.42,.80,2.55)],.05,5),.010,'steelz',8)
    return m
def fume_sash():
    """the sliding window, from its lower edge up; the glass is drawn separately"""
    m=Mod('Fume_Sash'); m.part(.5,True)
    for s in (-1,1): a,b=sorted((s*.582,s*.630)); m.box(a,b,-.013,.013,.0,1.20,'alu',.002)
    m.box(-.582,.582,-.015,.015,0,.062,'alu',.003,'-x+x'); m.box(-.582,.582,-.013,.013,1.165,1.20,'alu',.002,'-x+x'); m.part(.5,False); m.box(-.62,.62,-.011,.011,-.006,.0005,'rubber',.001)
    m.tube([(-.36,-.044,.031),(.36,-.044,.031)],.0085,'steel',12,True)
    for x in (-.32,0,.32): m.cyl((x,-.015,.031),(x,-.044,.031),.006,'steel',10,.001,(0,0)); m.lathe([(.013,0),(.013,.002),(.008,.004)],(x,-.015,.031),(0,-1,0),'steel',12)
    return m
def fume_fill():
    m=Mod('Fume_Fill'); m.box(-.052,.052,.03,.06,.0,2.55,'shellw',.002,'-x+x+y-z'); return m
def fume(): return [fume_body(),fume_sash(),fume_fill()]
def at_fume(n): return {'Fume_Body':[TR((0,0,0)),TR((1.6,0,0))],'Fume_Sash':[TR((0,.07,1.30)),TR((1.6,.07,.935))],'Fume_Fill':[TR((.8,0,0))]}[n]
views_fume=[((-1.5,-2.6,1.65),(.55,.2,1.3),58),((-.25,-.75,1.55),(-.35,.6,1.15),62),((.15,-.8,2.2),(.4,0,2.25),50)]; lamps_fume=[(0,.42,2.25),(1.6,.42,2.25),(.4,-2.6,3.2)]

# ---------------------------------------------------------------- benches: tops at 0.90, units of 0.60
def cupboard(m,x0,kind,y,back,c='cabg',n=0):
    """one cabinet of 0.60 with its front plane at y, open space behind down to `back`"""
    x1=x0+.6; m.part(.5,True)
    if kind=='KN':      # room for knees: back panel, two pipes, the underside of the top
        m.box(x0,x1,back-.02,back,.0,.870,c,.002,'-z+z+y'); m.part(.5,False); m.cyl((x0,back-.06,.20),(x1,back-.06,.20),.011,'cast',10,0,(0,0)); m.cyl((x0,back-.06,.26),(x1,back-.06,.26),.011,'brass',10,0,(0,0)); return
    m.dens=.2; m.box(x0,x1,y+.021,back,.10,.870,c,0,'-z+z+y-x+x'); m.dens=1.; m.box(x0,x1,y+.08,y+.10,0,.10,'dark',0,'-z+z+y-x+x'); g=.0016
    def front(a,b,z0,z1,t): m.part(t,True); m.box(a+g,b-g,y,y+.020,z0+g,z1-g,c,.0025,'+y'); m.part(.5,False)
    def tag(cx,z,i): m.box(cx-.026,cx+.026,y-.0022,y,z-.014,z+.014,'steel',.001,'+y'); m.dens=2.; label(m,f'draw_{i%8}',cx,y-.0027,z,.040); m.dens=1.
    if kind=='D4':
        z=.866
        for i,h in enumerate((.150,.190,.190,.236)): front(x0,x1,z-h,z,.46+.03*((i+n)%3)); pull(m,x0+.30,y,z-.052,.18); tag(x0+.30,z-.096,n+i) if i<2 else None; z-=h
    elif kind=='DR': front(x0,x1,.716,.866,.5); pull(m,x0+.30,y,.814,.18); tag(x0+.30,.770,n+4); front(x0,x1,.10,.716,.52); pull(m,x1-.055,y,.60,.15,True); [m.cyl((x0+.003,y-.002,z-.028),(x0+.003,y-.002,z+.028),.005,'steel',8) for z in (.17,.64)]
    elif kind=='DD':
        for a,b,s in ((x0,x0+.3,1),(x0+.3,x1,-1)): front(a,b,.10,.866,.5+.02*s); pull(m,(b if s>0 else a)-s*.045,y,.70,.15,True); [m.cyl(((a if s>0 else b)+s*.003,y-.002,z-.028),((a if s>0 else b)+s*.003,y-.002,z+.028),.005,'steel',8) for z in (.17,.79)]
def side(m,x0,kinds,y,back,n=0,ends=(0,0)):
    for i,k in enumerate(kinds): cupboard(m,x0+i*.6,k,y,back,n=n+i*3)
    for i in range(len(kinds)+1):      # cheeks where a cabinet stands beside a knee space
        l=kinds[i-1]!='KN' if i else ends[0]; r=kinds[i]!='KN' if i<len(kinds) else ends[1]
        if bool(l)!=bool(r): x=x0+i*.6; s=1 if l else -1; m.part(.5,True); m.box(x-.0005,x+.0005,y+.021,back,.0,.870,'cabg',0,('-x' if s>0 else '+x')+'-y+y-z+z')
def top(m,x0,x1,y0,y1,skip=''): m.part(.5,True); m.box(x0,x1,y0,y1,.870,.900,'epoxy',.0022,skip)
def bench(kind):
    m=Mod('Bench_'+kind)
    if kind=='A': side(m,-.9,('D4','DR','DD'),-.70,-.02,0)
    else: side(m,-.9,('KN','KN','D4'),-.70,-.02,2)
    with m.at((0,0,0),PI): side(m,-.9,('DD','D4','DR') if kind=='A' else ('DR','KN','DD'),-.70,-.02,5)
    top(m,-.9,.9,-.75,.75,'-z' if kind=='A' else ''); return m
def bench_s():
    """end of an island: sink, swan neck, drying pegs"""
    m=Mod('Bench_S'); side(m,-.6,('DD','DR'),-.70,-.02,1)
    with m.at((0,0,0),PI): side(m,-.6,('DR','DD'),-.70,-.02,4)
    m.part(.5,True); m.box(-.6004,-.5998,-.679,.679,0,.870,'cabg',0,'+x-y+y-z+z'); X0,X1,Y=-.44,.02,.21; m.box(-.6,.6,-.75,.75,.870,.8995,'epoxy',.0022,'+z')
    plan(m,.8995,1,[(-.578,.578,-.728,.728)],'epoxy',[(X0,X1,-Y,Y)],3.); 
    for a in ((-.6,-.578,-.75,.75),(.578,.6,-.75,.75),(-.578,.578,-.75,-.728),(-.578,.578,.728,.75)): m.box(*a,.897,.9045,'epoxy',.002,'-z')
    for at,s in ((X0,1),(X1,-1)): face(m,'x',at,s,-Y,Y,.640,.8995,'epoxy')
    for at,s in ((-Y,1),(Y,-1)): face(m,'y',at,s,X0,X1,.640,.8995,'epoxy')
    face(m,'z',.640,1,X0,X1,-Y,Y,'epoxy'); m.part(.5,False); m.lathe([(.045,0),(.045,.003),(.036,.004),(.030,.001),(0,.001)],(-.21,0,.640),(0,0,1),'steel',24)
    for i in range(6): a=i*PI/3; m.lathe([(.0045,0),(0,.0002)],(-.21+.018*math.cos(a),.018*math.sin(a),.6413),(0,0,1),'void',8)
    for a in ((X0-.012,X0,-Y-.012,Y+.012),(X1,X1+.012,-Y-.012,Y+.012),(X0,X1,-Y-.012,-Y),(X0,X1,Y,Y+.012)): m.box(*a,.8995,.9025,'epoxy',.0012,'-z')
    # mixer
    m.lathe([(.030,0),(.030,.006),(.022,.012),(.020,.070),(.016,.078),(.012,.082)],(.105,0,.8995),(0,0,1),'chrome',24); m.tube(arc([(.105,0,.97),(.105,0,1.235),(-.12,0,1.235),(-.12,0,1.13)],.085,9),.0105,'chrome',14); m.lathe([(.013,0),(.013,.022),(.010,.026),(0,.026)],(-.12,0,1.150),(0,0,-1),'chrome',14)
    for s,c in ((-1,'pgreen'),(1,'pred')): m.cyl((.105,0,.945),(.105,s*.052,.945),.010,'chrome',12); m.lathe([(.014,0),(.016,.004),(.016,.016),(.012,.020),(0,.020)],(.105,s*.052,.945),(0,s,0),c,14); m.box(.098,.112,min(s*.060,s*.066),max(s*.060,s*.066),.945,1.000,'chrome',.003)
    # pegs: glass dries here
    m.part(.5,True); m.box(.440,.462,-.36,.36,.955,1.50,'hdpe',.004); m.part(.5,False); m.box(.435,.530,-.36,.36,.9045,.925,'hdpe',.003,'-z')
    for s in (-1,1): m.box(.445,.458,s*.30-.012,s*.30+.012,.90,.96,'steel',.002,'-z')
    for i in range(6):
        for j in range(5): p=V((.440,-.30+i*.12+(.06 if j%2 else 0)-(.03 if j%2 else .0),1.03+j*.098)); d=V((-1,0,.42)).normalized(); m.lathe([(.0085,0),(.0070,.05),(.0052,.098),(.0035,.104),(0,.105)],p,d,'hdpe',8)
    return m
def bench_end(): m=Mod('Bench_End'); m.box(-.679,.679,-.004,.016,.0,.870,'cabg',.002,'+y-z+z'); m.part(.5,False); m.box(-.679,.679,-.007,-.004,.0,.10,'dark',.001,'+y-z'); return m
def bench_w():
    m=Mod('Bench_W')
    with m.at((0,-.05,0)): side(m,-.9,('D4','KN','DR'),-.70,.03,3)
    m.part(.5,True); m.box(-.9,.9,-.80,0,.870,.900,'epoxy',.0022,'+y'); m.box(-.9,.9,-.018,0,.900,1.000,'epoxy',.002,'+y-z'); return m
def lamp(m,y,z,L=.76):
    """long thin lamp housing, open below"""
    m.part(.5,True); m.box(-L,L,y-.036,y+.036,z-.006,z,'shellw',.001,'+z'); 
    for s in (-1,1): m.box(-L,L,y+s*.036-.0015,y+s*.036+.0015,z-.040,z,'shellw',.0006)
    m.part(.5,False)
    for s in (-1,1): m.box(s*L-.003,s*L+.003,y-.037,y+.037,z-.041,z,'shellw',.001); m.box(s*(L-.028)-.010,s*(L-.028)+.010,y-.009,y+.009,z-.032,z-.006,'plast',.002)
def shelf():
    """services along the middle of an island, two shelves above, a lamp under each side of the lower one"""
    m=Mod('Shelf'); m.part(.5,True); m.box(-.9,.9,-.075,.075,.900,1.075,'grey',.003,'-z'); m.part(.5,False)
    for s in (0,1):
        with m.at((0,0,0),PI*s):
            for x in (-.66,.06): socket(m,x,-.075,1.005)
            m.box(.30,.62,-.0765,-.074,.94,1.055,'slate',.001,'+y')
            for i,c in enumerate(('pyellow','pyellow','pgreen','pgrey')): knob(m,(.345+i*.077,-.0765,1.018),(0,-1,0),c,.016,.022); nozzle(m,(.345+i*.077,-.0765,.966),(0,-.85,-.5),c,.042)
            m.dens=1.5; label(m,'socket',-.30,-.0762,1.005,.13); label(m,'taps',.46,-.0773,1.046,.088); m.dens=1.
    m.part(.5,True)
    for x in (-.868,.868):
        for y in (-.055,.055): m.box(x-.016,x+.016,y-.016,y+.016,1.075,1.865,'steelz',.002,'-z')
        m.part(.5,False)
        for z in (1.385,1.700): m.box(x-.012,x+.012,-.165,.165,z-.030,z-.0005,'steel',.002); 
        m.part(.5,True)
    for z in (1.385,1.700):
        m.box(-.9,.9,-.172,.172,z,z+.018,'lam',.002)
        m.part(.5,False)
        for s in (-1,1):
            m.cyl((-.89,s*.164,z+.062),(.89,s*.164,z+.062),.0045,'steel',8,.001)
            for x in (-.88,-.3,.3,.88): m.cyl((x,s*.164,z+.018),(x,s*.164,z+.062),.0035,'steelz',8,0,(0,0))
        m.part(.5,True)
    for s in (-1,1): lamp(m,s*.112,1.385)
    return m
def wall_shelf():
    m=Mod('Wall_Shelf'); m.part(.5,True)
    for z,d in ((1.480,.30),(1.820,.26)): m.box(-.9,.9,-d,0,z,z+.022,'lam',.002,'+y'); m.part(.5,False); m.cyl((-.89,-d+.01,z+.066),(.89,-d+.01,z+.066),.0045,'steel',8,.001); [m.cyl((x,-d+.01,z+.022),(x,-d+.01,z+.066),.0035,'steelz',8,0,(0,0)) for x in (-.88,-.3,.3,.88)]; [m.extr([(0,0),(0,-.11),(.006,-.11),(d-.04,-.012),(d-.04,0)],(x-.003,0,z),(x+.003,0,z),(0,0,1),'steel') for x in (-.78,0,.78)]; m.part(.5,True)
    lamp(m,-.235,1.480); return m
def stool():
    m=Mod('Stool'); m.part(.5,True); m.lathe([(0,.0),(.10,.0),(.158,.006),(.176,.022),(.180,.038),(.172,.056),(.145,.066),(.06,.060),(0,.058)],(0,0,.600),(0,0,1),'seat',36); m.lathe([(.075,0),(.075,.006),(.028,.012)],(0,0,.590),(0,0,1),'dark',20); m.cyl((0,0,.32),(0,0,.592),.0125,'chrome',14); m.cyl((0,0,.085),(0,0,.34),.0245,'black',18,.004)
    m.part(.5,False); ring(m,(0,0,.245),(0,0,1),.205,.0095,'chrome',36,10); [m.cyl((.02*math.cos(a),.02*math.sin(a),.245),(.2*math.cos(a),.2*math.sin(a),.245),.006,'chrome',8,0,(0,0)) for a in (0,2*PI/3,4*PI/3)]; m.lathe([(.040,0),(.040,.03),(.030,.04)],(0,0,.228),(0,0,1),'black',18); m.tube([(.03,-.05,.585),(.10,-.12,.575),(.17,-.16,.585)],.004,'chrome',8,True); m.part(.5,True)
    for i in range(5):
        with m.at((0,0,0),i*2*PI/5+.2): m.extr([(-.022,.060),(-.014,.098),(.014,.098),(.022,.060)],(.0,0,0),(.255,0,-.018),(0,0,1),'black'); m.cyl((.245,0,0),(.245,0,.052),.017,'rubber',14,.003)
    m.lathe([(.045,.055),(.045,.10),(.030,.112)],(0,0,0),(0,0,1),'black',20); return m
def island(): return [bench('A'),bench('B'),bench_s(),bench_end()]
def fittings(): return [bench_w(),shelf(),wall_shelf(),stool()]
def at_island(n): Q=TR((0,1.5,0)); return {'Bench_S':[TR((-1.5,1.5,0))],'Bench_A':[Q],'Bench_B':[TR((1.8,1.5,0))],'Bench_End':[TR((2.704,1.5,0))@RZ(PI/2)]}[n]
def at_fittings(n): W=TR((4.6,2.2,0)); Q=TR((0,1.5,0)); return {'Shelf':[Q,TR((1.8,1.5,0))],'Bench_W':[W],'Wall_Shelf':[W],'Stool':[TR((1.35,.55,0)),TR((2.1,.3,0))@RZ(1.)]}[n]
views_island=[((-3.0,-1.9,1.75),(.6,1.3,.85),58),((-2.3,.35,1.55),(-1.2,1.5,.98),56)]; views_fittings=[((.1,-.35,1.5),(.5,1.5,1.12),56),((3.4,-.1,1.6),(4.7,2.1,1.1),66)]; lamps_island=lamps_fittings=[(-1.2,-.6,3.),(2.2,-.8,3.),(4.6,.2,3.)]

# ---------------------------------------------------------------- larger equipment
def wrap(m,cell,c,r,z,w,phi=-PI/2,seg=10,mat='sheet'):
    """a printed label around a bottle or a cylinder; w along the curve, z its middle"""
    X,Y,W,H=CELL[cell]; h=w*H/W; e=2.; u0,u1,v0,v1=(X+e)/2048,(X+W-e)/2048,1-(Y+H-e)/2048,1-(Y+e)/2048; m.part()
    for i in range(seg):
        a,b=[phi+(q/seg-.5)*w/r for q in (i,i+1)]; A,B=V((math.cos(a),math.sin(a),0)),V((math.cos(b),math.sin(b),0)); P=[V((c[0],c[1],z))+A*r-V((0,0,h/2)),V((c[0],c[1],z))+B*r-V((0,0,h/2)),V((c[0],c[1],z))+B*r+V((0,0,h/2)),V((c[0],c[1],z))+A*r+V((0,0,h/2))]; U=[(u0+(u1-u0)*q/seg) for q in (i,i+1)]; m.poly(P,(A,B,B,A),((U[0],v0),(U[1],v0),(U[1],v1),(U[0],v1)),mat)
def dial(m,cell,p,n,r,turn):
    """pressure gauge: case, bezel, printed face, needle"""
    p=V(p); n=unit(n); m.lathe([(r*.92,0),(r,.003),(r,.020),(r*1.05,.021),(r*1.05,.026),(r*.93,.027),(r*.92,.0235)],p,n,'chrome',26); u=V((0,0,1)); u=(u-n*u.dot(n)).normalized(); w=u.cross(n)
    X,Y,W,H=CELL[cell]; c=((X+W/2)/2048,1-(Y+H/2)/2048); k=W/2048*.485; m.part(); P,U=[],[]
    for i in range(26): a=2*PI*i/26; P.append(p+n*.0232+(w*math.sin(a)+u*math.cos(a))*r*.925); U.append((c[0]+math.sin(a)*k,c[1]+math.cos(a)*k))
    m.dens=1.5; m.poly(P,[n]*26,U,'sheet'); m.dens=1.; d=w*math.sin(turn)+u*math.cos(turn); m.extr([(-.0011,0),(.0011,0),(.0011,.0008),(-.0011,.0008)],p+n*.0245-d*r*.2,p+n*.0245+d*r*.72,n,'black'); m.lathe([(.003,0),(.003,.002),(0,.002)],p+n*.0240,n,'black',10)
def cylinder(gas,body,shoulder,hi,lo):
    m=Mod('Cyl_'+gas); R=.1145; m.part(.5,True); m.lathe([(R*.80,0),(R,.012),(R,.05),(R,1.24)],(0,0,0),(0,0,1),body,36); m.lathe([(R,1.24),(R*.985,1.29),(R*.90,1.335),(R*.72,1.375),(R*.46,1.402),(.036,1.412),(.036,1.450),(.030,1.452),(0,1.452)],(0,0,0),(0,0,1),shoulder,36); m.part(.5,False)
    m.dens=1.7; wrap(m,'gas_'+gas.lower(),(0,0),R+.0008,1.02,.21); m.dens=1.
    m.lathe([(.021,1.452),(.021,1.475),(.016,1.480),(.016,1.545),(.013,1.55)],(0,0,0),(0,0,1),'brass',20); m.lathe([(.006,1.55),(.006,1.562),(.030,1.563),(.033,1.568),(.033,1.576),(.026,1.580),(0,1.581)],(0,0,0),(0,0,1),'black',22)
    m.cyl((0,-.012,1.512),(0,-.055,1.512),.012,'brass',16); m.lathe([(.018,0),(.018,.018),(.015,.020)],(0,-.034,1.512),(0,-1,0),'brass',6,True); m.lathe([(.027,0),(.031,.004),(.031,.030),(.024,.036),(.024,.052)],(0,-.052,1.512),(0,-1,0),'brass',26); m.lathe([(.020,.052),(.020,.082),(.017,.086),(0,.086)],(0,-.052,1.512),(0,-1,0),'black',6)
    for s,c,t in ((1,'dial_hi',hi),(-1,'dial_lo',lo)): d=V((s*.78,0,.62)).normalized(); q=V((0,-.068,1.512)); m.cyl(q+d*.026,q+d*.052,.006,'brass',10); g=q+d*.080; dial(m,c,(g.x,g.y+.012,g.z),(0,-1,0),.030,t)
    m.cyl((0,-.068,1.482),(0,-.068,1.452),.007,'brass',12); m.lathe([(.011,0),(.011,.012),(.008,.014),(.006,.03)],(0,-.068,1.455),(0,0,-1),'chrome',12); return m
def bracket():
    """wall rail with two chains: two cylinders stand in front of it"""
    m=Mod('Cyl_Bracket'); m.part(.5,True); m.box(-.32,.32,-.032,0,.94,.985,'grey',.004,'+y'); m.part(.5,False)
    for x in (-.29,.29): m.bolt((x,-.032,.9625),(0,-1,0),.010,.007,'steel')
    for cx in (-.155,.155):
        for s in (-1,1): m.lathe([(.007,0),(.007,.012),(.003,.013)],(cx+s*.135,-.032,.962),(0,-1,0),'steel',10)
        n=30      # links along a loop round the cylinder
        for i in range(n):
            a=PI*(i+.5)/n; p=V((cx+math.cos(a)*.1235,-.165-math.sin(a)*.119,.962-.014*math.sin(a))); t=V((-math.sin(a),-math.cos(a),0)); u=V((0,0,1)) if i%2 else V((math.cos(a),-math.sin(a),0)); P=[p+t*(.0085*math.cos(b))+u*(.0052*math.sin(b)) for b in [2*PI*k/8 for k in range(9)]]; m.tube(P,.0017,'chain',5)
        for s in (-1,1):
            for i in range(9): p=V((cx+s*.1335,-.045-i*.0135,.962)); u=V((0,0,1)) if i%2 else V((1,0,0)); m.tube([p+V((0,1,0))*(.0085*math.cos(b))+u*(.0052*math.sin(b)) for b in [2*PI*k/8 for k in range(9)]],.0017,'chain',5)
    return m
def shower():
    """emergency shower with pull rod and eye wash; the wall is at y = 0"""
    m=Mod('Shower'); c='safe'; m.part(.5,True); m.tube(arc([(0,-.06,0.0),(0,-.06,2.32),(0,-.66,2.32),(0,-.66,2.22)],.07,8),.0195,c,16); m.part(.5,False)
    for z in (.30,1.45,2.05): m.box(-.03,.03,-.045,0,z-.012,z+.012,c,.003,'+y'); m.tube([(math.cos(a)*.0225,-.06+math.sin(a)*.0225,z) for a in [2*PI*i/16 for i in range(17)]],.005,'steel',6)
    m.part(.5,True); m.lathe([(.024,0),(.030,.02),(.060,.045),(.128,.075),(.130,.088),(.124,.092),(0,.090)],(0,-.66,2.225),(0,0,-1),c,32); m.part(.5,False)
    for q,n in ((.03,6),(.065,12),(.10,18)):
        for i in range(n): a=2*PI*i/n; m.lathe([(.0034,.0905),(0,.0908)],(q*math.cos(a),-.66+q*math.sin(a),2.225),(0,0,-1),'void',6)
    m.lathe([(.026,0),(.026,.07)],(0,-.30,2.32),(0,1,0),'brass',16); m.cyl((.0,-.335,2.32),(.055,-.335,2.32),.008,'brass',10); m.box(.050,.062,-.50,-.32,2.311,2.329,'steel',.003); m.cyl((.056,-.485,2.32),(.056,-.485,1.66),.0048,'steelz',8); T0=[(.056,-.485,1.66),(.056,-.575,1.50),(.056,-.395,1.50),(.056,-.485,1.66)]; m.tube(arc(T0,.02,4),.0065,'steel',8)
    # eye wash
    m.part(.5,True); m.tube(arc([(0,-.06,.86),(0,-.20,.86),(0,-.30,.86),(0,-.30,.93)],.05,6),.0145,c,12); m.lathe([(.022,0),(.05,.012),(.115,.050),(.138,.085),(.142,.088),(.139,.090),(.112,.056),(.045,.018),(0,.016)],(0,-.30,.925),(0,0,1),'steel',32); m.part(.5,False)
    for s in (-1,1): m.cyl((s*.0,-.30,.95),(s*.052,-.30,.985),.0075,'chrome',10,0,(0,0)); m.lathe([(.009,0),(.021,.012),(.023,.028),(.019,.031),(0,.031)],(s*.052,-.30,.980),(0,0,1),'pgreen',18)
    m.box(-.055,.055,-.480,-.468,.88,.99,c,.004); m.tube(arc([(0,-.468,.93),(0,-.445,.93),(0,-.36,.90)],.02,4),.006,'steel',8); return m
def doors():
    """double door in a steel frame, 1.80 x 2.15 clear; the leaves close flush with y = 0.06, frame at y = 0"""
    m=Mod('Lab_Door'); c='door'; f='grey'; H=2.15; W=.90; m.part(.5,True)
    for s in (-1,1):
        a,b=sorted((s*W,s*(W+.065))); m.box(a,b,-.022,.24,0,H+.065,f,.004,'-z+y'); a,b=sorted((s*(W-.022),s*W)); m.box(a,b,.112,.24,0,H,f,.002,'-z+y'+('+x' if s>0 else '-x'))
    m.box(-W,W,-.022,.24,H,H+.065,f,.004,'-x+x+y'); m.box(-W,W,.112,.24,H-.022,H,f,.002,'-x+x+y+z')
    for s in (-1,1):
        a,b=sorted((s*.0025,s*(W-.003))); X=sorted((s*.16,s*.42)); Z=(1.02,1.88); y0,y1=.060,.108; m.part(.5+.03*s,True)
        for p in ((a,X[0],.008,H-.004),(X[1],b,.008,H-.004),(X[0],X[1],.008,Z[0]),(X[0],X[1],Z[1],H-.004)): m.box(*p[:2],y0,y1,*p[2:],c,0,'+y'+('-x' if p[0]==X[0] or p[0]==X[1] else '')+('+x' if p[1]==X[1] or p[1]==X[0] else ''))
        for q in ((X[0]-.018,X[0]+.004,Z[0]-.018,Z[1]+.018),(X[1]-.004,X[1]+.018,Z[0]-.018,Z[1]+.018),(X[0]+.004,X[1]-.004,Z[0]-.018,Z[0]+.004),(X[0]+.004,X[1]-.004,Z[1]-.004,Z[1]+.018)): m.box(q[0],q[1],y0-.005,y0+.035,q[2],q[3],'steelz',.002,'+y')
        m.part(.5,True); m.box(a+.012,b-.012,y0-.0018,y0,.02,.32,'steel',.0008,'+y'); m.part(.5,False); [m.bolt((x,y0-.0018,z),(0,-1,0),.0038,.0012,'steel',False) for x in (a+.03,(a+b)/2,b-.03) for z in (.035,.305)]
        cx=s*.085; m.box(cx-.045,cx+.045,y0-.0018,y0,.98,1.30,'steelz',.0008,'+y'); m.dens=1.6; label(m,'push',cx,y0-.0022,1.255,.060); m.dens=1.; [m.bolt((cx+i*.036,y0-.0018,z),(0,-1,0),.0034,.0012,'steel',False) for i in (-1,1) for z in (.99,1.29)]
        for z in (.22,1.08,1.94): m.cyl((s*(W-.001),y0-.008,z-.05),(s*(W-.001),y0-.008,z+.05),.008,'steelz',12)
        x0,x1=sorted((s*.52,s*.80)); m.box(x0,x1,y0-.045,y0,2.04,2.10,'cast',.006,'+y'); m.box(min(s*.62,s*.645),max(s*.62,s*.645),y0-.20,y0-.022,2.104,2.110,'steel',.001); m.box(min(s*.35,s*.632),max(s*.35,s*.632),y0-.205,y0-.180,2.110,2.116,'steel',.001); m.box(min(s*.33,s*.37),max(s*.33,s*.37),y0-.205,-.018,2.112,2.150,'cast',.003)
    m.box(-.006,.006,.054,.060,.01,H-.006,'rubber',.001,'+y'); m.box(-W,W,.03,.14,0,.006,'steel',.002,'-z'); return m
def lamp_row():
    """lamp with two tubes on two rods; hangs from z = 0"""
    m=Mod('Lamp_Row'); m.part(.5,True); m.extr([(-.034,0),(.034,0),(.040,-.045),(-.040,-.045)],(-.76,0,-.92),(.76,0,-.92),(0,0,1),'shellw')
    for s in (-1,1): m.extr([(s*.040,-.040),(s*.155,-.082),(s*.156,-.094),(s*.150,-.094),(s*.149,-.0855),(s*.040,-.0455)],(-.76,0,-.92),(.76,0,-.92),(0,0,1),'shellw'); m.cyl((-.735,s*.062,-.992),(.735,s*.062,-.992),.0130,'hdpe',14,.002)
    for x in (-.76,.76): m.extr([(-.156,-.094),(-.156,-.080),(-.036,.002),(.036,.002),(.156,-.080),(.156,-.094),(.09,-.094),(-.09,-.094)],(x-.002,0,-.92),(x+.002,0,-.92),(0,0,1),'shellw')
    m.part(.5,False)
    for s in (-1,1):
        for x in (-.742,.742): m.box(x-.010,x+.010,s*.062-.017,s*.062+.017,-1.012,-.962,'plast',.003)
    m.part(.5,True)
    for x in (-.52,.52): m.cyl((x,0,-.92),(x,0,0),.0052,'steelz',8,0,(0,0)); m.lathe([(.036,0),(.034,.014),(.012,.022)],(x,0,0),(0,0,-1),'shellw',18)
    m.tube(smooth([(.30,0,-.92),(.33,.01,-.6),(.31,-.01,-.25),(.32,0,0)],5),.0042,'plast',6); return m
def incubator():
    m=Mod('Incubator'); w,d,h=.31,.58,.80; c='shellw'; m.part(.5,True)
    for a in ((-w,-w+.045,.03,h),(w-.045,w,.03,h),(-w+.045,w-.045,.03,.08),(-w+.045,w-.045,.60,h)): m.box(a[0],a[1],-d,0,a[2],a[3],c,.004 if a[0]==-w or a[1]==w else 0)
    m.box(-.265,.265,-.03,-.01,.08,.60,'steel',0,'+y'); [m.box(x-.012,x+.012,y-.012,y+.012,0,.03,'rubber',.003) for x in (-.27,.27) for y in (-.54,-.05)]
    for z in (.24,.41): [m.cyl((-.265,y,z),(.265,y,z),.0022,'steel',6,0,(0,0)) for y in [-.52+i*.040 for i in range(12)]]; m.cyl((-.26,-.525,z),(.26,-.525,z),.004,'steel',8); [m.box(s*.265-.004,s*.265+.004,-.53,-.05,z-.012,z-.004,'steel',.001) for s in (-1,1)]
    m.part(.5,False); rr=random.Random(4)
    for z in (.0835,.246,.416):
        for x in (-.20,-.09,.03,.15):
            k=rr.choice((3,4,5,2))
            for i in range(k): dx=rr.uniform(-.003,.003); m.lathe([(.043,0),(.045,.001),(.045,.012),(.0435,.0135),(0,.0135)],(x+dx,-.40+rr.uniform(-.03,.03)*.2,z+i*.0145),(0,0,1),'hdpe',20)
    m.part(.5,True); D=-d-.004      # door: frame around a window
    for a in ((-w+.006,-.215,.045,.612),(.215,w-.006,.045,.612),(-.215,.215,.045,.125),(-.215,.215,.535,.612)): m.box(a[0],a[1],D-.034,D,a[2],a[3],c,0)
    for a in ((-.223,-.205,.115,.545),(.205,.223,.115,.545),(-.205,.205,.115,.133),(-.205,.205,.527,.545)): m.box(a[0],a[1],D-.039,D-.012,a[2],a[3],'rubber',.002)
    m.part(.5,False); m.box(.236,.262,D-.072,D-.034,.24,.42,'chrome',.006); [m.cyl((-w+.003,D-.020,z-.03),(-w+.003,D-.020,z+.03),.007,'steelz',10) for z in (.11,.55)]
    m.box(-.26,.26,-d-.004,-d,.645,.765,'slate',.002,'+y'); y=-d-.004; m.lathe([(.030,0),(.030,.002),(.024,.004),(.022,.020),(.019,.022),(0,.022)],(.18,y,.705),(0,-1,0),'black',26); m.box(.1785,.1815,y-.0232,y-.0222,.707,.724,'plast',0); [m.box(.18+.036*math.sin(t)-.0006,.18+.036*math.sin(t)+.0006,y-.0006,y,.705+.036*math.cos(t)-.0035,.705+.036*math.cos(t)+.0035,'plast',0) for t in [-2.2+i*.44 for i in range(11)]]
    m.box(-.225,-.085,y-.003,y,.680,.735,'dark',.002,'+y'); m.lathe([(.007,0),(.007,.003),(.005,.005)],(.02,y,.705),(0,-1,0),'chrome',14); m.box(.055,.075,y-.006,y,.690,.720,'black',.002,'+y'); m.lathe([(.016,0),(.016,.02),(.012,.024)],(0,-.3,.80),(0,0,1),'steel',18); return m
def centrifuge():
    m=Mod('Spinner'); c='grey'; m.part(.5,True); m.extr([(-.29,.02),(-.29,.13),(-.245,.215),(-.235,.225),(.25,.225),(.27,.205),(.27,.02)],(-.225,0,0),(.225,0,0),(0,0,1),c,edge=.03); m.box(-.205,.205,-.215,.225,.226,.262,'shellw',.012); m.lathe([(.085,0),(.085,.004),(.074,.006),(.070,.002),(0,.002)],(0,.02,.262),(0,0,1),'black',30); m.part(.5,False)
    [m.lathe([(.016,0),(.018,.02)],(x,y,0),(0,0,1),'rubber',14) for x in (-.18,.18) for y in (-.24,.22)]; m.box(-.04,.04,-.232,-.212,.236,.254,'black',.004); n=V((0,-.8838,.4678)); t=V((0,.4678,.8838)); o=V((0,-.2677,.1725))
    with m.at(m=Matrix.Translation(o)@Matrix(((1,0,0,0),(0,-n.y,t.y,0),(0,-n.z,t.z,0),(0,0,0,1)))):
        m.box(-.19,.19,-.0025,0,-.036,.036,'slate',.001,'+y'); m.box(-.165,-.075,-.004,-.002,-.018,.018,'dark',.001,'+y')
        for x in (-.01,.075): m.lathe([(.021,0),(.021,.002),(.016,.004),(.015,.017),(0,.018)],(x,-.0025,0),(0,-1,0),'black',22); m.box(x-.0012,x+.0012,-.0212,-.0204,.0,.013,'plast',0)
        m.lathe([(.011,0),(.011,.006),(0,.007)],(.145,-.0025,.004),(0,-1,0),'pred',16)
    m.tube(smooth([(.12,.27,.07),(.13,.33,.05),(.10,.40,.006),(.0,.44,.005)],5),.0038,'black',6); return m
def bin_blue(): m=Mod('Glass_Bin'); m.part(.5,True); m.lathe([(.135,0),(.142,.01),(.152,.40),(.156,.402),(.156,.41)],(0,0,0),(0,0,1),'steelz',32); m.lathe([(.160,0),(.162,.012),(.150,.040),(.085,.062),(0,.066)],(0,0,.405),(0,0,1),'bluelid',32); m.part(.5,False); m.box(-.03,.03,-.185,-.14,.012,.022,'black',.003); m.box(-.018,.018,.14,.165,.36,.43,'black',.004); return m
def kit(): return [cylinder('N2','cylg','cylb',.35,-.7),cylinder('CO2','cylb','cylg',-1.1,-2.1),bracket(),shower(),doors(),lamp_row(),incubator(),centrifuge(),bin_blue()]
def at_kit(n): return {'Cyl_N2':[TR((-1.155,-.165,0))],'Cyl_CO2':[TR((-.845,-.165,0))],'Cyl_Bracket':[TR((-1.,0,0))],'Shower':[TR((-.2,0,0))],'Lab_Door':[TR((1.4,0,0))],'Lamp_Row':[TR((.4,-1.,3.2))],'Incubator':[TR((2.9,-.2,.6))],'Spinner':[TR((3.7,-.4,.6))],'Glass_Bin':[TR((.25,-.35,0))]}[n]
views_kit=[((-.2,-3.3,1.65),(.6,0,1.25),62),((-1.0,-.95,1.62),(-1.,-.1,1.38),50),((3.1,-1.9,1.35),(3.25,-.3,.95),50),((1.3,-1.1,1.6),(1.45,0,1.2),62)]; lamps_kit=[(-1.,-1.9,3.2),(1.6,-2.2,3.1),(3.3,-1.6,3.)]

# ---------------------------------------------------------------- small things on benches and shelves
def bottle(i,kind):
    """reagent bottle with a printed label: a = brown glass, w = white plastic, W = large brown bottle with a finger ring"""
    m=Mod(f'Bottle_{i}'); m.part(.45+.02*(i%5),True); big=kind=='W'; k=1.55 if big else 1.; R=.043*k if kind!='w' else .042
    if kind=='w': m.lathe([(R*.92,0),(R,.004),(R,.150),(R*.94,.166),(R*.60,.186),(.0175,.192),(.0175,.200)],(0,0,0),(0,0,1),'hdpe',28); m.lathe([(.0205,.194),(.021,.198),(.021,.214),(.0195,.217),(0,.217)],(0,0,0),(0,0,1),('pblue','pred','plast')[i%3],24)
    else: m.lathe([(R*.90,0),(R,.005*k),(R,.128*k),(R*.965,.142*k),(R*.80,.156*k),(R*.52,.166*k),(.0155*k,.172*k),(.0150*k,.186*k)],(0,0,0),(0,0,1),'amber',30); m.lathe([(.0185*k,.178*k),(.0190*k,.180*k),(.0190*k,.196*k),(.0175*k,.199*k),(0,.199*k)],(0,0,0),(0,0,1),'black' if i%2 else 'pgrey',24)
    if big: ring(m,(R*.62+.012,0,.262),(0,1,0),.017,.0055,'amber',20,8)
    m.dens=2.2; wrap(m,f'bot_{i}',(0,0),R+.0006,(.078 if kind!='w' else .085)*k,.105*k,seg=14); m.dens=1.; return m
KINDS='aawwaaWaaaWw'
def hotplate():
    m=Mod('Hotplate'); m.part(.5,True); m.extr([(-.135,.012),(-.135,.045),(-.105,.085),(.125,.085),(.125,.012)],(-.085,0,0),(.085,0,0),(0,0,1),'shellw',edge=.0); m.box(-.080,.080,-.075,.110,.086,.098,'cast',.004); m.part(.5,False); [m.lathe([(.010,0),(.011,.013)],(x,y,0),(0,0,1),'rubber',12) for x in (-.07,.07) for y in (-.11,.10)]
    n=V((0,-.8,.6)); 
    for x,c in ((-.045,'black'),(.045,'black')): p=V((x,-.121,.064)); m.lathe([(.019,0),(.019,.002),(.015,.004),(.014,.016),(0,.017)],p,n,c,22)
    m.lathe([(.004,0),(.004,.003),(0,.004)],V((0,-.121,.064)),n,'pred',10); m.tube(smooth([(.05,.125,.03),(.06,.17,.02),(.02,.24,.005),(-.05,.27,.005)],5),.0034,'black',6); return m
def balance():
    m=Mod('Balance'); m.part(.5,True); m.box(-.105,.105,-.175,.165,.012,.075,'shellw',.010); m.box(-.105,.105,.085,.165,.075,.325,'shellw',.006); m.part(.5,False); m.box(-.085,.085,-.1765,-.174,.025,.062,'slate',.001,'+y'); m.box(-.060,.030,-.1785,-.176,.031,.056,'dark',.001,'+y'); [m.box(x-.009,x+.009,-.1795,-.176,.036,.050,'pgrey',.001,'+y') for x in (.046,.070)]
    for x in (-.100,.100):
        for y in (-.112,): m.box(x-.004,x+.004,y-.004,y+.004,.075,.325,'alu',.001,'-z')
    m.box(-.105,.105,-.117,.085,.322,.330,'shellw',.003); m.lathe([(.040,0),(.042,.002),(.042,.004),(.034,.005),(0,.0045)],(0,-.015,.098),(0,0,1),'chrome',30); m.cyl((0,-.015,.075),(0,-.015,.098),.006,'chrome',10,0,(0,0)); [m.lathe([(.010,0),(.012,.012)],(x,y,0),(0,0,1),'black',14) for x in (-.08,.08) for y in (-.14,.13)]; return m
def lamp_arm():
    """jointed lamp clamped to a shelf or a bench edge: foot at the origin, the shade hangs at (0,-.36,.40) and looks down"""
    m=Mod('Lamp_Arm'); c='slate'; m.part(.5,True); m.lathe([(.075,0),(.078,.004),(.078,.018),(.060,.026),(.012,.030),(.012,.060)],(0,0,0),(0,0,1),c,30); A,B,C=V((0,0,.055)),V((0,.13,.36)),V((0,-.27,.50))
    for a,b in ((A,B),(B,C)):
        d=(b-a).normalized(); n=V((1,0,0)).cross(d)
        for s in (-1,1): m.cyl(a+n*s*.010,b+n*s*.010,.0036,'chrome',8,0)
        m.part(.5,False); L=(b-a).length*.42; [m.lathe([(.0052,q/36*L),(.0052,(q+.55)/36*L)],a+d*.02+V((s*.013,0,0)),d,'steel',8) for s in (-1,1) for q in range(36)] if a is A else None; m.part(.5,True)
    for q in (A,B,C): m.cyl(q+V((-.014,0,0)),q+V((.014,0,0)),.017,c,18,.002); m.part(.5,False); m.lathe([(.009,0),(.009,.008),(.006,.010),(0,.010)],q+V((.014,0,0)),(1,0,0),'black',14); m.part(.5,True)
    h=V((0,-.36,.40)); u=(C-h).normalized(); m.lathe([(0,.064),(.020,.064),(.032,.057),(.0735,.0005),(.0755,0),(.074,.006),(.034,.060),(.026,.070),(.026,.112),(.022,.118),(0,.118)],h,u,c,32); m.tube(smooth([C+V((0,-.01,0)),C+V((0,-.03,-.01)),h+u*.118],4),.006,c,10); return m
def gloves():
    """box of gloves on the bench, the first one half pulled out"""
    m=Mod('Gloves'); m.part(.5,True); m.box(-.12,.12,-.055,.055,0,.075,'pblue',.0015); m.dens=1.8; label(m,'box',-.062,-.0556,.0375,.068); m.dens=1.; m.part(.5,False); m.box(-.06,.06,-.022,.022,.0745,.0757,'void',.001)
    W,H,T=14,7,.0007; at=lambda u,v: V((-.042+.080*u+.010*math.sin(v*2.6+u*3)*v, (.013*math.sin(u*10.5+.6)*(1-.35*v)+.010*v*v*math.cos(u*4)), .0757+v*(.030+.022*math.sin(u*3.6+.5)+.007*math.sin(u*13))))      # the first glove stands out of the slot: one thin sheet in folds
    def nr(u,v): e=.02; return (at(u+e,v)-at(u-e,v)).cross(at(u,v+e)-at(u,v-e)).normalized()
    for sd in (1,-1):
        m.part(.5,sd>0)
        for a in range(W):
            for b in range(H): q=[(a/W,b/H),((a+1)/W,b/H),((a+1)/W,(b+1)/H),(a/W,(b+1)/H)]; m.poly([at(*k)+nr(*k)*T*sd for k in q],[nr(*k)*sd for k in q],[(k[0]*.11,k[1]*.06) for k in q],'hdpe')
    return m
def still_base():
    """what holds the glass still: heating mantle, stand, two clamps, water hoses"""
    m=Mod('Still_Base'); m.part(.5,True); m.lathe([(.082,0),(.085,.004),(.085,.092),(.080,.098),(.060,.099),(.055,.085),(.040,.062),(0,.050)],(0,0,0),(0,0,1),'grey',30); m.part(.5,False); m.lathe([(.014,0),(.014,.002),(.011,.014),(0,.015)],(0,-.084,.040),(0,-1,0),'black',18); m.lathe([(.004,0),(.004,.002),(0,.003)],(.03,-.079,.040),(.35,-.94,0),'pred',10)
    m.part(.5,True); m.box(.02,.20,.055,.175,0,.012,'cast',.003); m.cyl((.05,.115,.012),(.05,.115,.62),.006,'steelz',12); m.box(.30,.44,.055,.155,0,.012,'cast',.003); m.cyl((.33,.105,.012),(.33,.105,.42),.006,'steelz',12); m.part(.5,False)
    for (x,y,z),(a,b,c_) in (((.05,.115,.235),(0,0,.235)),((.33,.105,.300),(.225,0,.300))):
        p,q=V((x,y,z)),V((a,b,c_)); d=(q-p).normalized(); m.box(x-.012,x+.012,y-.012,y+.012,z-.012,z+.012,'cast',.003); m.cyl(p,p+d*((q-p).length-.03),.0045,'cast',10); n=d.cross(V((0,0,1))); g=p+d*((q-p).length-.03)
        for s in (-1,1): m.tube(arc([g,g+n*s*.020+d*.010,q+n*s*.018,q+n*s*.006+d*.016],.012,4),.0038,'cast',8)
        m.cyl(g-V((0,0,.016)),g+V((0,0,.020)),.0028,'chrome',8)
    m.tube(smooth([(.158,-.0,.372),(.17,.01,.42),(.16,.10,.44),(.12,.20,.30),(.08,.27,.12),(.00,.33,.02),(-.10,.36,.008)],7),.0052,'rubber',10); m.tube(smooth([(.268,-.0,.262),(.262,.01,.215),(.25,.08,.12),(.22,.18,.03),(.10,.26,.008),(-.08,.31,.008)],7),.0052,'rubber',10); return m
def rack_tubes():
    m=Mod('Tube_Rack'); m.part(.5,True); [m.box(-.125,.125,-.032,.032,z,z+.005,'hdpe',.001) for z in (.0,.042,.082)]; [m.box(s*.1225-.0025,s*.1225+.0025,-.032,.032,.005,.082,'hdpe',.0008) for s in (-1,1)]; m.part(.5,False); [m.lathe([(.0088,0),(.0088,.0004),(0,.0004)],(-.10+i*.0285,y,.087),(0,0,1),'void',14) for i in range(8) for y in (-.015,.015)]; return m
def pipettes():
    """four pipettes on their round stand"""
    m=Mod('Pipettes'); m.part(.5,True); m.lathe([(.060,0),(.062,.004),(.055,.014),(.010,.020)],(0,0,0),(0,0,1),'grey',26); m.cyl((0,0,.018),(0,0,.27),.006,'chrome',12); m.lathe([(.050,0),(.052,.002),(.052,.010),(0,.012)],(0,0,.250),(0,0,1),'grey',26)
    for i,c in enumerate(('pyellow','pblue','plast','pred')):
        with m.at((0,0,0),i*PI/2+.3): m.lathe([(.0022,.050),(.0035,.105),(.0065,.110),(.0070,.170),(.0110,.185),(.0125,.225),(.0115,.268),(.0055,.271),(.0055,.284),(.0080,.285),(.0080,.292),(0,.293)],(0,-.060,0),(0,0,1),'plast',14); m.box(-.008,.008,-.082,-.060,.240,.256,'plast',.003); m.lathe([(.0083,.2852),(.0083,.2925),(0,.2935)],(0,-.060,0),(0,0,1),c,14); m.lathe([(.0002,.012),(.0030,.052),(.0033,.070)],(0,-.060,0),(0,0,1),c if c!='plast' else 'hdpe',10)
    return m
def tray():
    """steel tray with instruments"""
    m=Mod('Tray'); m.part(.5,True); m.box(-.17,.17,-.115,.115,0,.0015,'steel',0,'-z'); 
    for a,b in (((-.179,-.115,0),(.179,-.115,0)),((.17,-.124,0),(.17,.124,0)),((.179,.115,0),(-.179,.115,0)),((-.17,.124,0),(-.17,-.124,0))): m.extr([(0,0),(-.0012,0),(-.006,.021),(-.013,.021),(-.013,.0195),(-.0070,.0195)],a,b,(0,0,1),'steel',(1,1))
    m.part(.5,False); [m.tube(smooth([(-.10,-.05+i*.028,.004),(0,-.05+i*.028+.004*i,.0045),(.11,-.045+i*.03,.004)],4),.0026,'chrome',7,True) for i in range(3)]; [ring(m,(-.115,-.05+i*.028+s*.011,.004),(0,0,1),.009,.0020,'chrome',14,6) for i in (0,2) for s in (-1,1)]; return m
def clip():
    """clipboard with the page of notes"""
    m=Mod('Clipboard'); m.part(.5,True); m.box(-.115,.115,-.16,.16,0,.004,'wood',.001); m.dens=2.4; X,Y,W,H=CELL['notes']; m.sheet((-.103,-.150,.0048),(.103,-.150,.0048),(.103,.1418,.0048),(-.103,.1418,.0048),(X,Y,W,H)); m.dens=1.; m.part(.5,False); m.box(-.045,.045,.128,.158,.004,.010,'chrome',.002); m.cyl((-.035,.150,.012),(.035,.150,.012),.005,'chrome',10); m.tube([(-.02,-.17,.009),(.09,-.09,.0095)],.0038,'pblue',8,True); return m
def small(): return [bottle(i,k) for i,k in enumerate(KINDS)]+[hotplate(),balance(),lamp_arm(),gloves(),still_base(),rack_tubes(),pipettes(),tray(),clip()]
def at_small(n):
    if n.startswith('Bottle'): i=int(n[7:]); return [TR((-.62+i*.115,.25,0))]
    return [TR({'Hotplate':(-.55,-.2,0),'Balance':(-.25,-.15,0),'Lamp_Arm':(.10,.05,0),'Gloves':(.32,-.32,0),'Still_Base':(.58,-.10,0),'Tube_Rack':(.05,-.42,0),'Pipettes':(-.05,-.22,0),'Tray':(-.5,-.55,0),'Clipboard':(.35,-.6,0)}[n])]
views_small=[((-.55,-1.25,.62),(-.12,.0,.12),46),((.75,-1.1,.55),(.42,-.1,.16),46)]; lamps_small=[(-.6,-.8,1.5),(.9,-.7,1.4)]
