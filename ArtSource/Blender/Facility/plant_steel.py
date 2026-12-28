"""The Plant: steelwork and small building parts. Platform with its stair, pit stair, cage of the tool store, crane rails, cable trays, lift, lamps, shelves.
   blender -b --factory-startup --python plant_steel.py -- <root>          writes Pla_Steel.fbx (in place) and Pla_Parts.fbx (single parts)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from pkit import *
fresh(); O=Bag(); Z=3.6
def rail(m,pts,z=0.,h=1.05,mat='railp',posts=None,kick=True,ends=True):
    """hand rail along straight pieces: tubes and posts; pts are floor points (x,y[,z])"""
    P=[V((*p[:2],(p[2] if len(p)>2 else z))) for p in pts]; up=V((0,0,1)); m.part(.5); r=.0212
    top=[p+up*h for p in P]; m.tube(arc(top,.09,5),r,mat,14,True); mid=[p+up*(h*.52) for p in P]; m.tube(arc(mid,.09,5),.0134,mat,10,True)
    for a,b in zip(P,P[1:]):
        L=(b-a).length; n=max(1,round(L/1.25)); d=(b-a).normalized()
        for i in range(n+1):
            q=a+(b-a)*(i/n); q=q+d*(.05 if i==0 else -.05 if i==n else 0); m.cyl(q,q+up*(h-.004),r*.92,mat,14,0,(0,0)); m.box(q.x-.055,q.x+.055,q.y-.055,q.y+.055,q.z,q.z+.017,mat,.002,'-z') if abs(d.z)<.05 else None
        if kick and abs(d.z)<.05: s=d.cross(up)*.004; k=[(-.004,0),(.004,0),(.004,.10),(-.004,.10)]; m.extr(k,a+up*.012,b+up*.012,up,mat,(1,1))
def stair(m,x0,x1,y0,z0,y1,z1,mat='step',st='steelp'):
    """flight along y between two stringers; treads of tread plate with a nose"""
    n=round(abs(z1-z0)/.19); s=1 if y1>y0 else -1
    for x in (x0,x1): 
        a,b=V((x,y0,z0)),V((x,y1,z1)); d=(b-a).normalized(); m.part(); u=d.cross(V((1,0,0))); u=u if u.z>0 else -u; m.extr([(-.006,-.1285),(.006,-.1285),(.006,.1085),(-.006,.1085)],a-d*.018+V((0,0,.0)),b,u,st,(1,1)); [m.extr([(-.006 if x==x0 else -.05,q-.006),(.05 if x==x0 else .006,q-.006),(.05 if x==x0 else .006,q+.006),(-.006 if x==x0 else -.05,q+.006)] if False else [(-.0078,q),(.045,q),(.045,q+.008),(-.0078,q+.008)] if (x==x1) else [(-.045,q),(.0078,q),(.0078,q+.008),(-.045,q+.008)],a-d*.02,b,u,st,(1,1)) for q in (-.13,.102)]
    for i in range(1,n):
        z=z0+(z1-z0)*i/n; y=y0+(y1-y0)*(i-.5)/n; m.part(.44+.03*(i%4)); m.box(x0+.007,x1-.007,y-.135,y+.135,z-.006,z,mat,.0015); m.box(x0+.007,x1-.007,*sorted((y-s*.135,y-s*.129)),z-.045,z-.006,mat,.001,'+z'); m.box(x0+.007,x1-.007,*sorted((y+s*.129,y+s*.135)),z-.040,z-.006,mat,.001,'+z')
        for x,g in ((x0+.006,1),(x1-.006,-1)): m.box(min(x,x+g*.006),max(x,x+g*.006),y-.10,y+.10,z-.06,z-.006,st,.001,'-x' if g>0 else '+x')
# ---------------------------------------------------------------- platform: L, along the north wall and down the east wall, stair at its west end
ax0,ax1,ay0,ay1=7.6,17.7,14.5,15.7; bx0,by0=16.4,7.6; gx0,gy1=15.45,10.4      # g: the bay with the console, over the starter
m=Mod('Platform_Deck'); 
def deck(x0,x1,y0,y1):
    nx,ny=max(1,round((x1-x0)/1.25)),max(1,round((y1-y0)/1.25))
    for i in range(nx):
        for j in range(ny): a,b=x0+(x1-x0)*i/nx,x0+(x1-x0)*(i+1)/nx; c,d=y0+(y1-y0)*j/ny,y0+(y1-y0)*(j+1)/ny; m.part(.42+.04*((i*3+j*5)%5)); m.box(a+.0015,b-.0015,c+.0015,d-.0015,Z-.008,Z,'step',.001); [m.lathe([(.008,-.001),(.007,.0012),(0,.0014)],(x,y,Z),(0,0,1),'steelw',10) for x in (a+.05,b-.05) for y in (c+.05,d-.05)]
deck(ax0,ax1,ay0,ay1); deck(bx0,ax1,by0,ay0); deck(gx0,bx0,by0,gy1); O.add(m); m=Mod('Platform_Frame'); c='steelp'; up=(0,0,1)
for y in (ay0+.04,ay1-.04): beam(m,(ax0,y,Z-.108),(ax1,y,Z-.108),up,.20,.10,c)
for x in (bx0+.04,ax1-.04): beam(m,(x,by0,Z-.1105),(x,ay0,Z-.1105),up,.20,.10,c)
for x in [ax0+.05+i*1.25 for i in range(9)]: beam(m,(x,ay0+.04,Z-.075),(x,ay1-.04,Z-.075),up,.12,.06,c,.008,.006)
for y in [by0+.05+i*1.37 for i in range(6)]: beam(m,(bx0+.04,y,Z-.075),(ax1-.04,y,Z-.075),up,.12,.06,c,.008,.006)
beam(m,(gx0+.04,by0,Z-.113),(gx0+.04,gy1,Z-.113),up,.20,.10,c); [beam(m,(gx0,y,Z-.1155),(bx0+.09,y,Z-.1155),up,.20,.10,c) for y in (by0+.04,gy1-.04)]; [beam(m,(gx0+.04,y,Z-.075),(bx0,y,Z-.075),up,.12,.06,c,.008,.006) for y in (8.52,9.45)]
O.add(m,lmrun); m=Mod('Platform_Posts')
for x,y in ((ax0+.10,ay0+.05),(11.15,ay0+.05),(14.6,ay0+.05),(bx0+.05,ay0+.05),(gx0+.05,by0+.06),(gx0+.05,gy1-.06),(bx0+.05,12.55),(ax1-.06,by0+.06)):
    m.part(); beam(m,(x,y,.016),(x,y,Z-.212),(1,0,0),.12,.12,c); m.box(x-.12,x+.12,y-.12,y+.12,0,.016,c,.003,'-z'); m.box(x-.09,x+.09,y-.07,y+.07,Z-.224,Z-.210,c,.002); [m.bolt((x+a,y+b,.016),(0,0,1),.013,.014) for a in (-.092,.092) for b in (-.092,.092)]
    for s in (-1,1):      # knee braces
        if x+s*.6>ax0 and x+s*.6<ax1 and y>14: angle(m,(x+s*.06,y,Z-.75),(x+s*.56,y,Z-.22),(0,1,0),(-s*.7,0,.7),c,.006,.05,.05)
for y in (9.0,12.4,14.6): m.box(ax1-.02,17.996,y-.06,y+.06,Z-.21,Z-.02,c,.004,'+x')
for x in (9.,12.6,15.6): m.box(x-.06,x+.06,ay1-.02,15.996,Z-.21,Z-.02,c,.004,'+y')
O.add(m); m=Mod('Platform_Rail'); rail(m,[(ax0,ay0+.02),(bx0+.02,ay0+.02),(bx0+.02,gy1-.02),(gx0+.02,gy1-.02),(gx0+.02,by0+.03),(ax1-.03,by0+.03)],Z); rail(m,[(ax1-.03,by0+.03),(ax1-.03,by0+.9)],Z,kick=False) if False else None; O.add(m,lmrun)
# stair: from the west up to the platform, along x
m=Mod('Stair'); tx0,tx1=3.05,7.6
with m.at(m=TR((0,0,0))@Matrix(((0,1,0,0),(-1,0,0,30.2),(0,0,1,0),(0,0,0,1)))): stair(m,14.5,15.62,tx0,0,tx1,Z)      # (x,y) -> (y, 30.2-x)
O.add(m); m=Mod('Stair_Rail'); [rail(m,[(tx0+.10,y,.16),(tx1,y,Z+.0)],kick=False,h=1.0) for y in (14.545,15.655)]; O.add(m,lmrun); O.append
m=Mod('Platform_End'); rail(m,[(ax0,ay1-.02),(ax1-.05,ay1-.02)],Z,h=1.05,kick=False) if False else m.box(ax0-.01,ax0+.004,ay0+.02,ay1-.02,Z-.21,Z-.009,c,.002); O.add(m,None)
# ---------------------------------------------------------------- pit: stair along its south wall, down from the east edge; rails round the edge, open where the starter's shaft goes over it
m=Mod('Pit_Stair')
with m.at(m=Matrix(((0,1,0,0),(-1,0,0,11.92),(0,0,1,-1.8),(0,0,0,1)))): stair(m,5.54,6.38,9.54,0,12.0,1.8)      # (x,y) -> (y, 11.92-x)
O.add(m); m=Mod('Pit_Rail'); e=.10; rail(m,[(12+e,6.46),(12+e,8.30)],kick=False); rail(m,[(12+e,8.90),(12+e,10.5+e),(6-e,10.5+e),(6-e,5.5-e),(12+e,5.5-e)],kick=False); rail(m,[(11.92,6.415,.0),(9.62,6.415,-1.71)],kick=False,h=.98); O.add(m,lmrun)
# ---------------------------------------------------------------- crane rails on the corbels
m=Mod('Crane_Rails')
for y in (.52,15.48): beam(m,(.02,y,6.12),(17.98,y,6.12),up,.26,.16,c,.014,.010); m.extr([(-.035,0),(.035,0),(.026,.05),(-.026,.05)],(.02,y,6.25),(17.98,y,6.25),up,'steel',(1,1)); [m.box(x-.12,x+.12,y-.10,y+.10,5.982,5.992,c,.002) for x in (2.25,6.75,11.25,15.75)]
O.add(m,lmrun)
# ---------------------------------------------------------------- cable trays: hall east wall, workshop, gallery, switch room
m=Mod('Trays')
def tray(p,q,w=.30,cab=5,seed=1):
    p,q=V(p),V(q); d=(q-p).normalized(); s=d.cross(V((0,0,1))); L=(q-p).length; h=w/2
    for g in (-1,1): m.part(); m.extr([(-.001,0),(.001,0),(.001,.055),(-.001,.055)],p+s*g*h,q+s*g*h,(0,0,1),'galv',(1,1))
    for i in range(int(L/.30)+1): c0=p+d*min(L-.02,.06+i*.30); m.part(); m.extr([(-.012,0),(.012,0),(.012,.003),(-.012,.003)],c0-s*(h-.002),c0+s*(h-.002),(0,0,1),'galv',(0,0))
    for k in range(cab):
        r=(.010,.014,.008,.012,.017,.009)[(k+seed)%6]; o=-h+.035+k*(w-.07)/max(1,cab-1); n=max(3,int(L/.9)); m.tube([p+d*(L*i/n)+s*(o+.010*math.sin(i*1.7+k*2.1+seed))+V((0,0,.004+r+.002*math.cos(i*2.3+k))) for i in range(n+1)],r,('rubber','rubber','cablg','rubber','cablo','rubber')[(k+seed)%6],7)
    for i in range(max(2,round(L/1.6))): c0=p+d*(.25+i*(L-.5)/max(1,round(L/1.6)-1)); [m.cyl(c0+s*g*(h+.012)+V((0,0,-.02)),c0+s*g*(h+.012)+V((0,0,.55)),.004,'steelw',6,0,(0,0)) for g in (-1,1)]; m.box(*sorted((c0.x-abs(s.x)*(h+.03)-.012,c0.x+abs(s.x)*(h+.03)+.012)),*sorted((c0.y-abs(s.y)*(h+.03)-.012,c0.y+abs(s.y)*(h+.03)+.012)),c0.z-.022,c0.z-.001,'galv',.001)
tray((18.55,1.0,2.62),(25.6,1.0,2.62),.40,6,1); tray((25.2,1.3,2.62),(25.2,5.6,2.62),.30,4,3); tray((18.8,6.5,2.95),(18.8,15.8,2.95),.30,5,2); tray((.4,18.75,2.62),(25.7,18.75,2.62),.35,6,4); O.add(m,lmrun)
# ---------------------------------------------------------------- cage of the tool store in the workshop: x 22.9 to 26, y 9.2 to 16, opening at its south end
m=Mod('Cage'); FX,Y0,HH=22.9,9.2,3.255; c='cagep'
def mesh(p,q,z0,z1,s=.065):
    """wire mesh as real wires, 65 mm"""
    p,q=V(p),V(q); d=q-p; L=d.length; d.normalize(); n=int(L/s); k=int((z1-z0)/s)
    for i in range(1,n): a=p+d*(L*i/n); m.part(); m.cyl(a+V((0,0,z0)),a+V((0,0,z1)),.0024,'wire',5,0,(0,0))
    for j in range(1,k): z=z0+(z1-z0)*j/k; m.part(); m.cyl(p+V((0,0,z)),q+V((0,0,z)),.0024,'wire',5,0,(0,0))
posts=[Y0+(16-Y0)*i/5 for i in range(6)]
for i,y in enumerate(posts): y=min(y,15.97); m.part(); m.box(FX-.02,FX+.02,y-.02,y+.02,0,HH,c,.003,'-z+z')
for z in (.10,1.65,HH-.02): m.part(); m.box(FX-.018,FX+.018,Y0,15.99,z-.018,z+.018,c,.003)
m.part(); m.box(24.05,24.09,Y0-.02,Y0+.02,0,HH,c,.003,'-z+z'); m.box(FX,24.05,Y0-.018,Y0+.018,2.14,2.176,c,.003); m.box(FX,26,Y0-.018,Y0+.018,HH-.038,HH-.002,c,.003); [m.box(24.09,25.99,Y0-.018,Y0+.018,z-.018,z+.018,c,.003) for z in (.10,1.65)]; O.add(m,lmrun)
m=Mod('Cage_Mesh'); [mesh((FX,a,0),(FX,min(b,15.97),0),.118,HH-.04) for a,b in zip(posts,posts[1:])]; mesh((24.09,Y0,0),(25.98,Y0,0),.118,HH-.04); mesh((FX,Y0,0),(24.05,Y0,0),2.176,HH-.04); O.add(m,None,False)
# ---------------------------------------------------------------- the lift: front in the gallery's west wall, car behind it
m=Mod('Lift_Front'); y0,y1,h=17.35,18.95,2.25
m.box(0,.03,y0-.16,y0,0,h+.16,'steelz',.003,'-x-z'); m.box(0,.03,y1,y1+.16,0,h+.16,'steelz',.003,'-x-z'); m.box(0,.03,y0,y1,h,h+.16,'steelz',.003,'-x'); m.box(-.25,.0,y0-.0,y1,-.012,.002,'steelw',.001,'-z'); m.box(.0,.035,17.80,18.50,2.46,2.64,'cabd',.004,'-x'); O.add(m)
m=Mod('Lift_Car'); cx0,cx1=-2.10,-.42; p=.03
face(m,'z',0,1,cx0,cx1,y0-.18,y1+.18,'step'); face(m,'z',2.30,-1,cx0,cx1,y0-.18,y1+.18,'cabl')
for ax,at,s,a,b in (('x',cx0,1,y0-.18,y1+.18),('y',y0-.18,1,cx0,cx1),('y',y1+.18,-1,cx0,cx1)): face(m,ax,at,s,a,b,0,2.30,'cabl')
for i in range(3): z=.42+i*.36; m.box(cx0,cx0+.022,y0-.17,y1+.17,z-.06,z+.06,'wood',.004,'-x'); [m.box(cx0+.02,cx1-.0505,*sorted((y,y+s*.022)),z-.06,z+.06,'wood',.004,'-y' if s>0 else '+y') for y,s in ((y0-.18,1),(y1+.18,-1))]
m.box(cx0,cx1-.0505,y0-.18,y0-.165,0,.12,'steelw',.002,'-y'); m.box(cx0,cx1-.0505,y1+.165,y1+.18,0,.12,'steelw',.002,'+y'); m.box(cx0,cx0+.015,y0-.18,y1+.18,0,.12,'steelw',.002,'-x'); [m.box(cx1-.05,cx1,*q,0,2.30,'steelz',.003) for q in ((y0-.18,y0-.01),(y1+.01,y1+.18))]; m.box(cx1,-.25,y0,y1,-.012,.001,'steelw',.001,'-z'); m.box(cx1-.05,cx1,y0-.01,y1+.01,2.18,2.30,'steelz',.003); O.add(m)
# ---------------------------------------------------------------- stains on the floor edges: gutters of the gallery
m=Mod('Gutter'); y0,y1=18.98,19.16; L=[.4+i*.98 for i in range(27)]
for a,b in zip(L,L[1:]):
    if b>25.8: break
    m.part(.44+.03*(int(a)%4)); n=20
    for i in range(n+1): x=a+.006+(b-a-.012)*i/n; m.box(x-.002,x+.002,y0+.004,y1-.004,-.018,.0034,'galvg',0,'-z')
    [m.box(a+.004,b-.004,*q,-.018,.0038,'galvg',0,'-z') for q in ((y0+.002,y0+.007),(y1-.007,y1-.002))]
O.add(m,None,False); m=Mod('Gutter_Bed'); m.quad((.4,y0,.0012),(25.8,y0,.0012),(25.8,y1,.0012),(.4,y1,.0012),'void'); O.add(m,None,False); m=Mod('Gutter_Far'); m.quad((.4,y0,.0046),(24.9,y0,.0046),(24.9,y1,.0046),(.4,y1,.0046),'gutfar'); O.add(m,None,False)      # the same grating for the eye far away (FacWire, cover)
write(O,'Pla_Steel')
# ================================================================ single parts
fresh(); O=Bag()
m=Mod('Bay_Lamp'); m.lathe([(.055,0),(.055,.10),(.075,.13),(.10,.20),(.115,.205),(.12,.23),(.19,.33),(.235,.45),(.242,.455),(.242,.462),(.232,.452),(.185,.335),(.10,.24),(0,.235)],(0,0,0),(0,0,-1),'cabd',40); [m.box(-.004,.004,.04,.082,-.19,-.01,'cabd',.001) if False else None]
for i in range(14): a=2*PI*i/14; e=V((math.cos(a),math.sin(a),0)); m.extr([(-.0025,0),(.0025,0),(.002,.032),(-.002,.032)],e*.052+V((0,0,-.015)),e*.066+V((0,0,-.115)),e,'cabd',(1,1))
ring(m,(0,0,.035),(1,0,0),.030,.005,'steelw',18,7); m.tube([(0,0,.06),(0,0,.40)],.005,'steelw',7); m.tube(arc([(.02,0,0),(.02,0,.10),(.05,0,.40)],.05,4),.006,'rubber',8); O.add(m,None)
m=Mod('Bay_Bulb'); m.lathe([(0,.455),(.05,.452),(.085,.42),(.088,.37),(.05,.30),(.03,.26),(.03,.236)],(0,0,0),(0,0,-1),'lens',22); O.add(m,None,False)
def dome(n,r,mat): m=Mod(n); m.lathe([(r,0),(r,.006),(r*.92,.012),(r*.6,.0165),(0,.0185)],(0,0,0),(0,-1,0),mat,20); O.add(m,None,False)
for k in ('g','r','a','w'): dome('Lens_'+k.upper(),.0148,'lens'+k)
m=Mod('Glass_L'); m.lathe([(.099,0),(0,.0006)],(0,0,0),(0,-1,0),'pane',32); O.add(m,None,False); m=Mod('Glass_S'); m.lathe([(.068,0),(0,.0005)],(0,0,0),(0,-1,0),'pane',28); O.add(m,None,False)
# shutter boxes and their guides (opening w, drum box over it)
def box(n,w,h):
    m=Mod(n); a=w/2; m.box(-a-.16,a+.16,-.30,0,h+.02,h+.44,'cabg',.006,'+y'); [m.bolt((x,-.30,z),(0,-1,0),.006,.004) for x in (-a-.12,0,a+.12) for z in (h+.06,h+.40)]
    for s in (-1,1): m.part(); m.box(*sorted((s*(a-.012),s*(a+.075))),-.05,-.022,0,h+.02,'steelp',.003,'-z+z'); m.box(*sorted((s*(a+.045),s*(a+.075))),-.022,0,0,h+.02,'steelp',.002,'-z+z'); [m.bolt((s*(a+.035),-.05,z),(0,-1,0),.007,.006) for z in (.3,1.2,2.)]
    O.add(m)
box('Shutter_Box_A',1.8,2.4); box('Shutter_Box_B',1.2,2.2)
# steel shelves 2.0 x 0.5 x 2.1
m=Mod('Shelf_Rack')
for x in (-.98,.98):
    for y in (.02,.48): angle(m,(x,y,0),(x,y,2.10),(-1 if x>0 else 1,0,0),(0,1 if y<.2 else -1,0),'cagep',.003,.04,.04)
for z in (.14,.62,1.12,1.62,2.08): m.part(.42+.05*(int(z*7)%4)); m.box(-.97,.97,.025,.475,z-.030,z,'cabg',.002)
O.add(m)
# work bench 2.2 x 0.75
m=Mod('Bench'); m.part(.5); m.box(-1.10,1.10,0,.75,.86,.905,'wood',.004); m.box(-1.10,1.10,-.004,.0,.862,.903,'steelw',.001,'+y')
for x in (-1.02,1.02):
    for y in (.06,.69): m.box(x-.03,x+.03,y-.03,y+.03,0,.86,'steelp',.003,'-z')
    m.box(x-.02,x+.02,.09,.66,.16,.20,'steelp',.003)
m.box(-1.0,1.0,.66,.69,.16,.20,'steelp',.003); m.box(-1.0,1.0,.04,.08,.80,.86,'steelp',.003); m.box(-1.0,1.0,.10,.68,.20,.215,'cabg',.002)
m.dens=1.; m.box(.35,.95,.03,.60,.42,.80,'cabg',.004); [(m.box(.36,.94,.012,.03,.425+i*.125,.545+i*.125,'cabg',.003,'+y'),pull(m,.65,.012,.495+i*.125,.14)) for i in range(3)]; O.add(m)
m=Mod('Perfo'); m.box(-1.10,1.10,-.012,0,0,.90,'cabg',.003,'+y')
for i in range(43):
    for j in range(17): x,z=-1.05+i*.05,.05+j*.05; m.poly([(x-.004,-.0124,z-.004),(x+.004,-.0124,z-.004),(x+.004,-.0124,z+.004),(x-.004,-.0124,z+.004)],[(0,-1,0)]*4,[(0,0),(.01,0),(.01,.01),(0,.01)],'void')
O.add(m,lmuv,False)
# iron bar that fell against the shutter, spare pipes for the shelf, a drum of cable
m=Mod('Iron_Bar'); m.tube([(-.78,0,.021),(.78,0,.021)],.021,'steelw',14,True); O.add(m,None)
m=Mod('Loose_Flange'); m.lathe([(.075,-.108),(.128,-.108),(.128,-.092),(.080,-.088),(.080,.088),(.128,.092),(.128,.108),(.075,.108)],(0,0,0),(0,0,1),'pipea',32); m.lathe([(.079,-.1100),(.120,-.1100),(.120,-.1078)],(0,0,0),(0,0,1),'rubber',28)
for s in (-1,1): [m.bolt((.104*math.cos(a),.104*math.sin(a),s*.092),(0,0,-s),.010,.009,'steelw') for a in [2*PI*(i+.5)/8 for i in range(8)] if not (s<0 and 4.4<a<5.2)]
m.cyl((0,-.075,0),(0,-.150,0),.016,'brass',14); m.lathe([(.024,0),(.024,.030),(.015,.036),(0,.036)],(0,-.145,0),(0,-1,0),'brass',14); m.box(-.045,.012,-.172,-.166,-.006,.006,'pred',.002); O.add(m,None)      # the piece of the air line that never sat tight
m=Mod('Pipe_Stock')
for i,(x,z,r) in enumerate(((-.14,.045,.045),(-.045,.045,.045),(.055,.045,.045),(-.09,.123,.045),(.01,.123,.045),(.155,.03,.030),(.215,.03,.030),(.11,.115,.024))): m.lathe([(r,-1.45+.05*(i%3)),(r,1.45-.07*(i%4)),(r*.86,1.45-.07*(i%4)),(r*.86,1.30)],(0,x,z),(1,0,0),('galv','steelw','cast')[i%3],16)
O.add(m,lmrun)
m=Mod('Cable_Drum'); [m.lathe([(.05,-.02),(.33,-.02),(.33,.02),(.05,.02)],(s*.20,0,.33),(1,0,0),'wood',36) for s in (-1,1)]; m.lathe([(.16,-.18),(.22,-.18),(.235,-.16),(.235,.16),(.22,.18),(.16,.18)],(0,0,.33),(1,0,0),'cablg',32); [ring(m,(-.17+i*.0225,0,.33),(1,0,0),.232,.011,'rubber',40,7) for i in range(16)]; O.add(m)
# flap of the gallery's duct (hinge at y=0), its latch; lift pointer; hook chain for the crane is Chain; puddle
m=Mod('Duct_Flap'); m.box(-.30,.30,.0,.42,-.003,.0,'galv',.001); m.box(-.29,.29,.01,.03,-.020,-.003,'galv',.001,'+z'); m.box(-.29,.29,.39,.41,-.020,-.003,'galv',.001,'+z'); m.box(-.03,.03,.36,.43,-.028,-.003,'steelw',.003,'+z'); O.add(m,None)
m=Mod('Lift_Dial'); m.lathe([(.17,0),(.17,.012),(.16,.016),(.155,.008),(0,.008)],(0,0,0),(0,-1,0),'steelz',44); [m.box(.128*math.sin(a)-.003,.128*math.sin(a)+.003,-.0092,-.0078,.128*math.cos(a)-.012,.128*math.cos(a)+.012,'black',0) for a in [math.radians(d) for d in (-90,-54,-18,18,54,90)]]; m.dens=1.; label(m,'b2',0,-.0086,-.075,.085); O.add(m,None)
m=Mod('Lift_Hand'); m.lathe([(0,0),(.012,0),(.012,.006),(0,.008)],(0,0,0),(0,-1,0),'brass',16); m.poly([(-.006,-.004,-.03),(.006,-.004,-.03),(.0012,-.004,.115),(-.0012,-.004,.115)],[(0,-1,0)]*4,[(0,0),(1,0),(1,1),(0,1)],'pred'); O.add(m,None,False)
def dis(n,rx,ry,wob,seed):
    m=Mod(n); P=[(rx*math.cos(a)*(1+wob*math.sin(3*a+seed)+wob*.6*math.sin(5*a+seed*2)),ry*math.sin(a)*(1+wob*math.cos(2*a+seed)+wob*.5*math.sin(7*a)),.0022) for a in [2*PI*i/48 for i in range(48)]]
    for a,b in zip(P,P[1:]+P[:1]): m.poly([(0,0,.0022),a,b],[(0,0,1)]*3,[(0,0),a[:2],b[:2]],'water')
    O.add(m,None,False)
dis('Puddle_A',.62,.40,.16,1.); dis('Puddle_B',.34,.42,.2,2.6); m=Mod('Pit_Water'); m.quad((6,5.5,0),(12,5.5,0),(12,10.5,0),(6,10.5,0),'water'); O.add(m,None,False)
m=Mod('Board_Stand')
for s in (-1,1): m.box(s*.36-.025,s*.36+.025,.075,.125,.012,2.10,'cabd',.004); m.box(s*.36-.07,s*.36+.07,-.12,.32,0,.012,'cabd',.003,'-z'); [m.bolt((s*.36+a,b,.012),(0,0,1),.011,.012) for a in (-.045,.045) for b in (-.09,.29)]
[m.box(-.335,.335,.085,.115,z-.02,z+.02,'cabd',.003) for z in (.55,1.95)]; O.add(m)
m=Mod('Chain_Cup')
for q in ((-.16,.16,-.075,-.073),(-.16,.16,-.002,0),(-.16,-.158,-.075,0),(.158,.16,-.075,0)): m.box(*q,0,.17,'galv',.0006)
m.box(-.16,.16,-.075,0,0,.002,'galv',.0006); m.tube([(-.16,-.075,.17),(.16,-.075,.17)],.0035,'galv',8); O.add(m,None)
m=Mod('Tape'); m.quad((-.055,-.0006,-.0107),(.055,-.0006,-.0107),(.055,-.0006,.0107),(-.055,-.0006,.0107),'sheet'); O.add(m,None,False)
write(O,'Pla_Parts')
