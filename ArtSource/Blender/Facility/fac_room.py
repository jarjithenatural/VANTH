"""Research facility, laboratories: the room (20 x 14 x 4.4 m), its services under the ceiling, and everything made of glass or light.
   blender -b --factory-startup --python fac_room.py -- <root>          writes Fac_Room.fbx, Fac_Services.fbx, Fac_Clear.fbx"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fkit import *
X,Y,H=20.,14.,4.4; DOOR=(1.9,3.7,2.15); TILE=2.2; COL=((7.6,3.6),(14.8,3.6)); BY=3.6; BW=.175; BD=.48; fresh(); objs=[]
def add(m,uv=lmuv,ao=True): o=m.build(ao=ao); r=uv(o) if uv else None; objs.append(o); print(m.name,tris(o),r); return o
# ---------------------------------------------------------------- walls: tiles to 2.2 m, plaster above, a steel strip between them
def wall(name,ax,at,s,a0,a1,holes=()):
    m=Mod('Wall_'+name); low=[(h[0],h[1],0,min(h[3],TILE)) for h in holes]; face(m,ax,at,s,a0,a1,.0,TILE,'tilew',low); face(m,ax,at,s,a0,a1,TILE,H,'plast',[h for h in holes if h[3]>TILE]); o=add(m,ao=False)
wall('N','y',Y,-1,0,X); wall('S','y',0,1,0,X); wall('W','x',0,1,0,Y,[(*DOOR[:2],0,DOOR[2])]); wall('E','x',X,-1,0,Y,[(*DOOR[:2],0,DOOR[2])])
m=Mod('Floor'); plan(m,0,1,[(0,X,0,Y)],'floor'); add(m,ao=False)
m=Mod('Ceiling'); plan(m,H,-1,[(0,X,0,Y)],'ceil'); add(m,ao=False)
m=Mod('Beams')
for cx,_ in COL: m.box(cx-BW,cx+BW,0,Y,H-BD,H,'beam',.012,'+z-y+y')
for a,b in ((0,COL[0][0]-BW),(COL[0][0]+BW,COL[1][0]-BW),(COL[1][0]+BW,X)): m.box(a,b,BY-BW,BY+BW,H-BD,H,'beam',.012,'+z-x+x')
add(m,ao=False)
m=Mod('Columns')
for cx,cy in COL:
    for ax,at,s,a in (('x',cx-.2,-1,cy),('x',cx+.2,1,cy),('y',cy-.2,-1,cx),('y',cy+.2,1,cx)): face(m,ax,at,s,a-.2,a+.2,0,TILE,'tilew'); face(m,ax,at,s,a-.2,a+.2,TILE,H,'plast')
add(m,ao=False)
# trims: cove at the floor, strip on the tiles, corner guards
m=Mod('Trim'); cove=[(0,0),(-.045,0),(-.040,.004),(-.018,.018),(-.0085,.040),(-.0075,.092),(-.0045,.099),(0,.100)]
def run(p,q,prof,mat): m.extr(prof,p,q,(0,0,1),mat,(0,0))      # side = up x direction: the wall is on the left of the run
R=[((X,Y,0),(0,Y,0)),((0,Y,0),(0,DOOR[1]+.066,0)),((0,DOOR[0]-.066,0),(0,0,0)),((0,0,0),(X,0,0)),((X,0,0),(X,DOOR[0]-.066,0)),((X,DOOR[1]+.066,0),(X,Y,0))]
for p,q in R: run(q,p,cove,'cove'); run((*q[:2],TILE-.012),(*p[:2],TILE-.012),[(0,0),(-.006,0),(-.009,.004),(-.009,.022),(0,.026)],'steelz')
def skirt(cx,cy,z,prof,mat,h=.2):      # the same strips round a column: on the OUTSIDE of its faces, mitred at the corners
    out=[(-q[0],q[1]) for q in prof]; l=0.
    for (o0,z0),(o1,z1) in zip(out,out[1:]):
        w=math.hypot(o1-o0,z1-z0)
        for k in range(4 if not (z==0 and z0==z1==0) else 0):      # nobody sees the underside on the floor
            n=((0,-1),(1,0),(0,1),(-1,0))[k]; t=(-n[1],n[0]); P=[V((cx+n[0]*(h+o)+t[0]*e*(h+o),cy+n[1]*(h+o)+t[1]*e*(h+o),z+q)) for o,q,e in ((o0,z0,-1),(o0,z0,1),(o1,z1,1),(o1,z1,-1))]
            N=(P[1]-P[0]).cross(P[2]-P[1]); N.normalize(); c=k*2*h; m.poly(P,[N]*4,((c-h-o0,l),(c+h+o0,l),(c+h+o1,l+w),(c-h-o1,l+w)),mat,0.)
        l+=w
for cx,cy in COL:
    skirt(cx,cy,0,cove,'cove'); skirt(cx,cy,TILE-.012,[(0,0),(-.006,0),(-.009,.004),(-.009,.022),(0,.026)],'steelz')
    for sx in (-1,1):
        for sy in (-1,1):      # corner guard: one angle, not two plates through each other
            x,y=cx+sx*.2,cy+sy*.2; k=sx*sy; m.extr([(k*u,v) for u,v in ((.0005,.0005),(-.045,.0005),(-.045,.0025),(.0025,.0025),(.0025,-.045),(.0005,-.045))],(x,y,.0995),(x,y,1.45),(0,sy,0),'steelz',(0,1)); [m.bolt((x-sx*.022,y+sy*.0025,z),(0,sy,0),.0035,.001,'steelz',False) for z in (.16,.78,1.39)]; [m.bolt((x+sx*.0025,y-sy*.022,z),(sx,0,0),.0035,.001,'steelz',False) for z in (.16,.78,1.39)]
add(m)
# floor drain under the shower
m=Mod('Drain'); q=(.70,4.6); m.box(q[0]-.10,q[0]+.10,q[1]-.10,q[1]+.10,-.002,.0025,'steelz',.0012,'-z'); m.lathe([(.078,0),(.078,.0006),(0,.0006)],(*q,.0025),(0,0,1),'void',28)
for i in range(-4,5): w=math.sqrt(.074**2-(i*.0165)**2); m.box(q[0]-w,q[0]+w,q[1]+i*.0165-.0045,q[1]+i*.0165+.0045,.0026,.0046,'steelz',.0008,'-z')
add(m,None); write(objs,'Fac_Room'); objs=[]
# ---------------------------------------------------------------- services
FX=[2.0+1.6*i for i in range(6)]; FY=13.56; CZ=3.38
m=Mod('Extract_Main'); L=[.95]+[FX[0]+2.4+3.2*i for i in range(5)]+[X]
for a,b in zip(L,L[1:]):      # pieces of spiral duct with a sleeve where they meet
    m.cyl((a,FY,CZ),(b,FY,CZ),.225,'duct',40,.002,(a==L[0],0))
    if a!=L[0]: m.lathe([(.2255,-.075),(.232,-.072),(.232,-.062),(.2285,-.058),(.2285,.058),(.232,.062),(.232,.072),(.2255,.075)],(a,FY,CZ),(1,0,0),'galv',40); [m.bolt((a+dx,FY+.2285*math.cos(t),CZ+.2285*math.sin(t)),(0,math.cos(t),math.sin(t)),.004,.003,'steelz',False) for dx in (-.03,.03) for t in [i*PI/4+.2 for i in range(8)]]
add(m,lmrun)
m=Mod('Extract_Risers')
for i,x in enumerate(FX):
    m.cyl((x,FY,2.690),(x,FY,CZ-.195),.125,'duct',32,0,(0,0)); m.lathe([(.126,-.012),(.150,-.010),(.150,-.004),(.126,.030)],(x,FY,CZ-.215),(0,0,1),'galv',32); z=2.90; m.box(x-.150,x+.150,FY-.150,FY+.150,z,z+.018,'galv',.002); m.box(x-.135,x+.135,FY-.30,FY-.150,z+.006,z+.012,'steelz',.001); m.box(x-.030,x+.030,FY-.335,FY-.298,z-.002,z+.020,'black',.004)
    m.part(.5,False); [m.bolt((x+sx*.138,FY+sy*.138,z+.018),(0,0,1),.005,.005,'steelz') for sx in (-1,1) for sy in (-1,1)]; m.lathe([(.1255,0),(.131,.003),(.131,.022),(.1255,.025)],(x,FY,2.78),(0,0,1),'steelz',32); m.part(.5,True)
add(m,lmrun)
SX,SZ=9.0,3.60; m=Mod('Supply_Main'); L=[0,2.9,5.9,8.9,11.9,14.9,17.9,X]
for a,b in zip(L,L[1:]):
    m.cyl((a,SX,SZ),(b,SX,SZ),.20,'duct',36,0,(0,0))
    if a: m.lathe([(.2005,-.07),(.207,-.067),(.207,-.058),(.2035,-.054),(.2035,.054),(.207,.058),(.207,.067),(.2005,.07)],(a,SX,SZ),(1,0,0),'galv',36)
for x in (2.0,5.8,9.4,13.0,17.4):      # grilles above the aisles
    m.box(x-.26,x+.26,SX-.11,SX+.11,SZ-.285,SZ-.155,'galv',.003,'+z'); m.box(x-.285,x+.285,SX-.135,SX+.135,SZ-.300,SZ-.285,'white',.003); m.box(x-.25,x+.25,SX-.10,SX+.10,SZ-.3012,SZ-.2995,'void',0,'+z')
    for i in range(9): y=SX-.088+i*.022; m.quad((x-.25,y-.006,SZ-.311),(x+.25,y-.006,SZ-.311),(x+.25,y+.008,SZ-.301),(x-.25,y+.008,SZ-.301),'white'); m.quad((x-.25,y+.008,SZ-.3005),(x+.25,y+.008,SZ-.3005),(x+.25,y-.006,SZ-.3105),(x-.25,y-.006,SZ-.3105),'white')
add(m,lmrun)
m=Mod('Hangers')
def band(x,y,z,r): 
    ring(m,(x,y,z),(1,0,0),r+.003,.0032,'steelz',32,6)
    for s in (-1,1): m.cyl((x,y+s*(r+.010),z),(x,y+s*(r+.010),H),.0045,'steelz',8,0,(0,0)); m.box(x-.012,x+.012,y+s*(r+.010)-.012,y+s*(r+.010)+.012,z-.006,z+.006,'steelz',.001); m.box(x-.030,x+.030,y+s*(r+.010)-.022,y+s*(r+.010)+.022,H-.005,H,'steelz',.001,'+z')
for x in (1.2,2.8,4.4,6.0,9.2,10.8,12.6,14.2,16.4,18.4): band(x,FY,CZ,.228)
for x in (1.4,4.2,7.0,10.2,13.4,16.2,19.0): band(x,SX,SZ,.203)
add(m,None)
# cable tray, cables, water and gas along the south ends of the islands; a drop to every island
TY,TZ=5.02,3.46; m=Mod('Tray'); 
for s in (-1,1): m.box(0,X,TY+s*.15-.0012,TY+s*.15+.0012,TZ,TZ+.055,'galv',.0005); m.box(0,X,TY+s*.150-(.012 if s>0 else 0),TY+s*.150+(0 if s>0 else .012),TZ+.0535,TZ+.055,'galv',0)
n=int(X/.25)
for i in range(n): x=.125+i*.25; m.box(x-.018,x+.018,TY-.15,TY+.15,TZ,TZ+.006,'galv',.0006)
for x in (.9,3.0,5.4,7.0,9.4,11.8,14.2,16.4,18.8): m.box(x-.016,x+.016,TY-.42,TY+.20,TZ-.030,TZ-.0005,'galv',.002); [m.cyl((x,TY+q,TZ-.03),(x,TY+q,H),.0045,'steelz',8,0,(0,0)) for q in (-.395,.18)]
add(m,lmuv); rr=random.Random(3); m=Mod('Cables')
for i in range(7):
    y0=TY-.115+i*.037; r=(.0085,.0065,.011,.0065,.0085,.0065,.0055)[i]; P=[(x,y0+rr.uniform(-.008,.008),TZ+.006+r+(.0 if (k%2) else rr.uniform(0,.004))) for k,x in enumerate([j*1. for j in range(21)])]; m.tube(smooth(P,2),r,('black','cgrey','black','cblue','black','cgrey','cgreen')[i],8)
add(m,None); m=Mod('Pipes')
for y,r,mat in ((-.355,.0165,'copper'),(-.285,.0165,'copper'),(-.215,.0175,'pipeg')):
    m.tube([(0,TY+y,TZ+.0185),(X,TY+y,TZ+.0185)],r,mat,14)
    for x in (2.2,6.1,10.2,13.1,17.2): m.lathe([(r+.0005,0),(r+.004,.002),(r+.004,.026),(r+.0005,.028)],(x,TY+y,TZ+.0185),(1,0,0),'copper' if mat=='copper' else mat,16)
    for x in (.9,3.0,5.4,7.0,9.4,11.8,14.2,16.4,18.8): ring(m,(x,TY+y,TZ+.0185),(1,0,0),r+.0025,.0022,'steelz',16,5)
for cx in (4.0,7.6,11.2,14.8):      # drops: a steel column with the cables inside, pipes at its sides, behind the drying pegs
    ys=5.75
    for k,(y,r,mat,dx) in enumerate(((-.355,.0125,'copper',-.128),(-.285,.0125,'copper',-.088),(-.215,.0135,'pipeg',.088))):
        xx=cx+dx; zk=TZ-.10-.05*k; m.tube(arc([(xx,TY+y,TZ+.005),(xx,TY+y,zk),(xx,ys,zk),(xx,ys,.8995)],.06,6),r,mat,12); m.lathe([(r+.013,0),(r+.013,.003),(r+.001,.009)],(xx,ys,.8995),(0,0,1),'steelz',18)
    for z in (1.35,2.1,2.85): m.box(cx-.150,cx-.0535,ys+.0125,ys+.0165,z-.010,z+.010,'steelz',.001); m.box(cx+.0535,cx+.110,ys+.0135,ys+.0175,z-.010,z+.010,'steelz',.001)
add(m,lmrun); m=Mod('Drops')
for cx in (4.0,7.6,11.2,14.8): m.box(cx-.055,cx+.055,5.665,5.775,.900,TZ-.02,'cabp',.004,'-z'); m.box(cx-.075,cx+.075,5.645,5.795,.900,.930,'cabp',.004,'-z'); [m.box(cx-.0565,cx+.0565,5.6635,5.7765,z,z+.002,'void',0) for z in (1.9,2.7)]; m.tube(arc([(cx+.02,5.72,TZ-.02),(cx+.02,5.72,TZ+.12),(cx+.02,TY+.06,TZ+.12),(cx+.02,TY+.06,TZ+.02)],.09,6),.017,'black',10)
add(m); write(objs,'Fac_Services'); objs=[]
# ---------------------------------------------------------------- glass and light: drawn live, nothing baked
def pane(name,x0,x1,z0,z1,y,mat='glass',back=True):
    m=Mod(name); m.quad((x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1),mat); m.part()
    if back: m.quad((x1,y+.004,z0),(x0,y+.004,z0),(x0,y+.004,z1),(x1,y+.004,z1),mat)
    add(m,None,False); return m
pane('Fume_Pane',-.582,.582,.062,1.165,-.002); pane('Fume_Lens',-.455,.455,0,.12,0,'tube',False)
pane('Incubator_Glass',-.205,.205,.133,.527,-.590); pane('Door_Glass_L',-.42,-.16,1.02,1.88,.075); pane('Door_Glass_R',.16,.42,1.02,1.88,.075)
m=Mod('Balance_Glass')
for a,b,c in (((-.1,-.112),(.1,-.112),0),((-.103,-.108),(-.103,.085),1),((.103,-.108),(.103,.085),1)): m.part(); m.quad((*a,.076),(*b,.076),(*b,.322),(*a,.322),'glass'); m.part(); m.quad((b[0],b[1]+.002,.076),(a[0],a[1]+.002,.076),(a[0],a[1]+.002,.322),(b[0],b[1]+.002,.322),'glass')
add(m,None,False)
m=Mod('Shelf_Tube'); m.cyl((-.725,0,0),(.725,0,0),.0080,'tube',12,.001); add(m,None,False); m=Mod('Arm_Bulb'); m.lathe([(0,0),(.018,.004),(.026,.018),(.024,.034),(.012,.052),(.012,.062)],(0,0,0),(0,0,1),'bulb',18); add(m,None,False)
for n,c in (('Led_g','ledg'),('Led_r','ledr'),('Led_off','ledx')): m=Mod(n); m.lathe([(.0092,0),(.0085,.003),(.005,.0055),(0,.006)],(0,0,0),(0,-1,0),c,16); add(m,None,False)
def ware(name,out,wall_,fill=None,liq=None,seg=30,extra=None):
    """thin glass: outside and inside, and what stands in it up to a height"""
    m=Mod(name); m.lathe(out,(0,0,0),(0,0,1),'glass',seg); inn=[(max(r-wall_,.0005),max(h,wall_*1.4)) for r,h in out if r>wall_*1.2]; m.lathe(inn[::-1],(0,0,0),(0,0,1),'glass',seg)
    if fill:
        q=[]
        for (r0,h0),(r1,h1) in zip(inn,inn[1:]):
            q.append((r0*.985,h0))
            if h1>=fill: t=(fill-h0)/max(h1-h0,1e-6); q.append(((r0+(r1-r0)*t)*.985,fill)); break
        m.lathe([(0,wall_*1.5)]+q+[(0,fill)],(0,0,0),(0,0,1),liq,seg)
    if extra: extra(m)
    add(m,None,False)
def cone(R,h,n,nr): return [(R*.90,0),(R,.004),(R*.985,.012),(nr+.004,h*.74),(nr,h*.80),(nr,h-.006),(nr+.004,h-.002),(nr+.0035,h)]
def ball(R,nr,nh,n=9): a1=PI/2-math.asin(nr/R); return [(R*math.cos(a),R+R*math.sin(a)) for a in [-PI/2+.05+(a1+PI/2-.05)*i/n for i in range(n+1)]]+[(nr,2*R+nh-.004),(nr+.003,2*R+nh-.002),(nr+.003,2*R+nh)]
ware('Flask_250',cone(.042,.140,0,.0155),.0012,.045,'liqp'); ware('Flask_500',cone(.052,.180,0,.0175),.0013,.062,'liqw'); ware('Flask_1000',cone(.066,.225,0,.021),.0015); ware('Flask_Empty',cone(.042,.140,0,.0155),.0012)
beak=lambda R,h:[(R*.93,0),(R,.005),(R,h-.006),(R+.0035,h-.001),(R+.003,h)]; ware('Beaker_100',beak(.025,.070),.001,.022,'liqw',26); ware('Beaker_400',beak(.040,.110),.0012,.048,'liqb'); ware('Beaker_1000',beak(.054,.148),.0014)
ware('Flask_Round',ball(.048,.013,.055),.0013,.040,'liqa'); ware('Flask_Vol',[(.030,0),(.036,.006),(.040,.026),(.034,.052),(.016,.075),(.0085,.095),(.0080,.215),(.0105,.218),(.0100,.222)],.001,.12,'liqb'); ware('Petri',[(.043,0),(.045,.002),(.045,.013),(.0445,.014),(0,.014)],.001,None,None,26)
def still(m):      # bent head, condenser with its jacket, spout into the receiver; same places as Still_Base
    g='glass'; m.tube(arc([(0,0,.245),(0,0,.395),(.300,0,.215)],.030,8),.0085,g,14); m.lathe([(.0105,0),(.0200,.008),(.0205,.020),(.0205,.150),(.0200,.162),(.0105,.170)],V((.125,0,.320))+V((0,0,0)),V((.857,0,-.514)),g,22)
    for p in ((.160,.299),(.258,.240)): m.tube([(p[0],0,p[1]+.0),(p[0]+(.0 if p[1]>.27 else .008),0,p[1]+(.055 if p[1]>.27 else -.0))] if p[1]>.27 else [(p[0]+.004,0,p[1]-.012),(p[0]+.010,0,p[1]+.020)],.0042,g,8)
    m.tube(arc([(.300,0,.215),(.318,0,.204),(.318,0,.165)],.012,4),.0070,g,12); m.cyl((0,0,.398),(0,0,.500),.0032,'glass',10); m.lathe([(.0110,0),(.0125,.004),(.0110,.022),(0,.022)],(0,0,.386),(0,0,1),'liqp',14)
def moved(name,out,wall_,fill,liq,at):
    ware(name,out,wall_,fill,liq); o=objs[-1]; o.data.transform(Matrix.Translation(at))
ware('Still_Glass',[(r,h+.052) for r,h in ball(.062,.0135,.075,11)],.0014,None,None,32,still); moved('Still_Liquid',ball(.0605,.0125,.01,11),.0010,.050,'liqa',(0,0,.0535)); moved('Still_Receiver',cone(.038,.125,0,.0145),.0011,.022,'liqw',(.318,0,.012+.028))
write(objs,'Fac_Clear')
