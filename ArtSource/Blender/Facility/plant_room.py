"""The Plant: the building. Hall 18 x 16 x 8 m with its pit, switch room, workshop, pipe gallery, lift shaft.
   blender -b --factory-startup --python plant_room.py -- <root>          writes Pla_Room.fbx"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from pkit import *
fresh(); O=Bag(); H=8.; PIT=(6.,12.,5.5,10.5); PZ=-1.8; T=.3
ENT=(3.0,4.4,0,2.3); SW=(2.35,3.65,0,2.2); CH=(10.1,11.9,0,2.4); DM=(21.4,22.6,0,2.2); FD=(12.2,13.8,0,2.3); LF=(17.35,18.95,0,2.25); HOLE=(24.6,24.96,0,.31)
def shell(name,parts,mat,step=3.3):
    m=Mod(name)
    for ax,at,s,a0,a1,b0,b1,holes in parts: face(m,ax,at,s,a0,a1,b0,b1,mat,holes,step)
    O.add(m,ao=False)
# ---- machine hall
shell('Hall_W',[('x',0,1,0,16,0,H,[ENT])],'hallw'); shell('Hall_E',[('x',18,-1,0,16,0,H,[SW,CH])],'hallw'); shell('Hall_S',[('y',0,1,0,18,0,H,[])],'hallw'); shell('Hall_N',[('y',16,-1,0,18,0,H,[FD])],'hallw')
TR_=(9.,18.,4.6,5.2)      # cable trench under plates
m=Mod('Hall_Floor'); plan(m,0,1,[(0,18,0,16)],'hallf',[PIT,TR_]); O.add(m,ao=False)
m=Mod('Hall_Ceiling'); plan(m,H,-1,[(0,18,0,16)],'hallc'); O.add(m,ao=False)
COLX=(2.25,6.75,11.25,15.75); m=Mod('Hall_Beams')
for x in COLX: m.box(x-.19,x+.19,0,16,H-.72,H,'hallc',.015,'+z-y+y')
O.add(m,ao=False); m=Mod('Hall_Columns')
for x in COLX:
    for y,s in ((0,1),(16,-1)):
        if y==16 and FD[0]-.3<x<FD[1]+.3: continue
        a,b=sorted((y,y+s*.34)); m.box(x-.24,x+.24,a,b,0,H-.72,'hallw',.018,'-z+z'+('-y' if s>0 else '+y')); a,b=sorted((y+s*.34,y+s*.62))      # corbel under the crane rail
        z=5.98; q=y+s*.34; r=y+s*.64; m.part()
        P=[(q,z-.42),(r,z-.16),(r,z),(q,z)]
        for xx,n in ((x-.24,-1),(x+.24,1)): m.poly([(xx,a_,b_) for a_,b_ in P],[(n,0,0)]*4,[(a_,b_) for a_,b_ in P],'hallw')
        nn=unit((0,s*.26,-.30)); m.poly([(x-.24,q,z-.42),(x+.24,q,z-.42),(x+.24,r,z-.16),(x-.24,r,z-.16)],[nn]*4,[(0,0),(.48,0),(.48,.4),(0,.4)],'hallw'); m.poly([(x-.24,r,z-.16),(x+.24,r,z-.16),(x+.24,r,z),(x-.24,r,z)],[(0,s,0)]*4,[(0,0),(.48,0),(.48,.16),(0,.16)],'hallw'); m.poly([(x-.24,q,z),(x+.24,q,z),(x+.24,r,z),(x-.24,r,z)],[(0,0,1)]*4,[(0,0),(.48,0),(.48,.3),(0,.3)],'hallw')
O.add(m,ao=False)
# ---- pit: walls, floor with a sump, a steel curb on its edge
SUMP=(6.25,7.05,5.75,6.55); m=Mod('Pit'); x0,x1,y0,y1=PIT
for ax,at,s,a,b in (('x',x0,1,y0,y1),('x',x1,-1,y0,y1),('y',y0,1,x0,x1),('y',y1,-1,x0,x1)): face(m,ax,at,s,a,b,PZ,0,'pitw',step=2.2)
plan(m,PZ,1,[(x0,x1,y0,y1)],'pitf',[SUMP]); a0,a1,b0,b1=SUMP
for ax,at,s,a,b in (('x',a0,1,b0,b1),('x',a1,-1,b0,b1),('y',b0,1,a0,a1),('y',b1,-1,a0,a1)): face(m,ax,at,s,a,b,PZ-.7,PZ,'pitw')
face(m,'z',PZ-.7,1,a0,a1,b0,b1,'pitf'); O.add(m,ao=False)
m=Mod('Pit_Curb'); t=.010; hh=.11; gap=(5.5,6.42)      # open where the stair begins, on the east side
def curb(p,q,n): p,q=V(p),V(q); d=(q-p); m.extr([(-.004,-.06),(t,-.06),(t,0),(.09,0),(.09,t),(t,t),(t,hh),(-.004,hh)],p,q,(0,0,1),'yellow',(1,1))
curb((x1,y0,0),(x0,y0,0),0); curb((x0,y0,0),(x0,y1,0),0); curb((x0,y1,0),(x1,y1,0),0); curb((x1,y1,0),(x1,gap[1],0),0); O.add(m)
m=Mod('Plinth'); m.box(8.50,11.62,8.08,9.12,PZ,-.72,'pitw',.03,'-z'); m.box(7.02,8.46,7.55,9.65,PZ,-1.62,'pitw',.02,'-z'); O.add(m)
# ---- trench plates with lifting slots, their steel frame
m=Mod('Trench'); a0,a1,b0,b1=TR_; face(m,'y',b0,1,a0,a1,-.4,0,'void'); 
for y,s in ((b0,1),(b1,-1)): a,b=sorted((y,y+s*.02)); m.box(a0,a1,a,b,-.03,.0,'steelw',.002,'-z')
n=10; w=(a1-a0)/n
for i in range(n):
    x=a0+i*w; m.part(.42+.16*((i*7)%5)/4); m.box(x+.003,x+w-.003,b0+.023,b1-.023,-.012,-.001-.0015*((i*3)%3),'plate',.0015,'-z')
    for sy in (b0+.12,b1-.12): m.box(x+w/2-.035,x+w/2+.035,sy-.009,sy+.009,-.0025,.0004,'void',0,'-z')
O.add(m)
# ---- switch room, workshop, gallery
S0,S1=18+T,26.; hs,hw,hg=3.2,3.6,3.2
shell('Switch_Walls',[('x',S0,1,0,6,0,hs,[SW]),('x',S1,-1,0,6,0,hs,[]),('y',0,1,S0,S1,0,hs,[]),('y',6,-1,S0,S1,0,hs,[])],'swallw'); shell('Shop_Walls',[('x',S0,1,6.3,16,0,hw,[CH]),('x',S1,-1,6.3,16,0,hw,[]),('y',6.3,1,S0,S1,0,hw,[]),('y',16,-1,S0,S1,0,hw,[DM,HOLE])],'shopw')
shell('Gallery_Walls',[('y',16+T,1,0,26,0,hg,[FD,DM,HOLE]),('y',20,-1,0,26,0,hg,[]),('x',26,-1,16+T,20,0,hg,[]),('x',0,1,16+T,20,0,hg,[LF])],'galw')
m=Mod('Side_Floors'); plan(m,0,1,[(S0,S1,0,6)],'swf'); plan(m,0,1,[(S0,S1,6.3,16)],'shopf'); O.add(m,ao=False); m=Mod('Gallery_Floor'); plan(m,0,1,[(0,26,16+T,20)],'galf'); O.add(m,ao=False)
m=Mod('Side_Ceilings'); plan(m,hs,-1,[(S0,S1,0,6)],'sidec'); plan(m,hw,-1,[(S0,S1,6.3,16)],'sidec'); O.add(m,ao=False); m=Mod('Gallery_Ceiling'); plan(m,hg,-1,[(0,26,16+T,20)],'sidec'); O.add(m,ao=False)
m=Mod('Side_Beams')
for x in (3.,6.5,10.,16.,19.5,23.): m.box(x-.13,x+.13,16+T,20,hg-.30,hg,'sidec',.012,'+z-y+y')
for y in (8.4,11.,13.6): m.box(S0,S1,y-.13,y+.13,hw-.34,hw,'sidec',.012,'+z-x+x')
O.add(m,ao=False)
# ---- the inside of the openings, thresholds, steel frames
m=Mod('Openings')
for ax,u0,u1,h,mt in (('x',18,S0,SW,'swallw'),('x',18,S0,CH,'shopw'),('y',16,16+T,DM,'galw'),('y',16,16+T,FD,'galw'),('y',16,16+T,HOLE,'galw'),('x',-.3,0,ENT,'hallw'),('x',-.25,0,LF,'galw')): reveal(m,ax,u0,u1,h,mt)
plan(m,0,1,[(18,S0,SW[0],SW[1])],'swf'); plan(m,0,1,[(18,S0,CH[0],CH[1]),],'hallf'); plan(m,0,1,[(DM[0],DM[1],16,16+T)],'shopf'); plan(m,0,1,[(FD[0],FD[1],16,16+T)],'galf'); plan(m,0,1,[(HOLE[0],HOLE[1],16,16+T)],'shopf'); plan(m,0,1,[(-.3,0,ENT[0],ENT[1])],'hallf'); O.add(m,ao=False)
m=Mod('Frames')
def frame(ax,at,s,h,w=.09,d=.022,mat='frame'):
    a0,a1,_,z1=h; e=.004
    def bar(p0,p1,q0,q1):
        u=sorted((at,at+s*d)); m.box(*((u[0],u[1],p0,p1) if ax=='x' else (p0,p1,u[0],u[1])),q0,q1,mat,.003,('-x' if s>0 else '+x') if ax=='x' else ('-y' if s>0 else '+y'))
    bar(a0-w,a0+e,0,z1+w); bar(a1-e,a1+w,0,z1+w); bar(a0+e,a1-e,z1-e,z1+w)
    for z in (.25,1.1,1.95):
        for a in (a0-w/2,a1+w/2): p=(at+s*d,a,z) if ax=='x' else (a,at+s*d,z); m.bolt(p,(s,0,0) if ax=='x' else (0,s,0),.008,.004)
frame('x',18,-1,SW); frame('x',S0,1,SW); frame('x',18,-1,CH,.11); frame('x',S0,1,CH,.11); frame('y',16,-1,DM); frame('y',16+T,1,DM); frame('y',16,-1,FD); frame('y',16+T,1,FD); frame('x',0,1,ENT,.12)
for y,s in ((16,-1),(16+T,1)):      # a thin sheet frame round the hole for pipes
    a0,a1,_,z1=HOLE; u=sorted((y,y+s*.006)); m.box(a0-.05,a0,u[0],u[1],0,z1+.05,'steelw',.001); m.box(a1,a1+.05,u[0],u[1],0,z1+.05,'steelw',.001); m.box(a0,a1,u[0],u[1],z1,z1+.05,'steelw',.001)
O.add(m)
# ---- floor marks: 2 mm of paint
m=Mod('Marks'); q=.002; L=.10
def strip(a0,a1,b0,b1,mat='mark'): m.part(.5); m.box(a0,a1,b0,b1,0,q,mat,0,'-z')
strip(5.1,12.9,4.35,4.35+L) if False else None
for r in ((5.2,5.2+L,4.0,11.4),(5.2+L,12.0,11.4-L,11.4),(5.2+L,8.9,4.0,4.0+L)): strip(*r)
for i in range(6): y=12.75+i*.32; strip(12.2-.0,13.8,y,y+.14) if i<0 else None
strip(1.6,1.6+L,16.75,18.94); strip(17.2,17.2+.001,9.5,9.501) if False else None
O.add(m,ao=False)
# ---- lift shaft seen through its doors
m=Mod('Shaft_Wall')
for a in (('y',LF[0]-.35,1,-2.6,-.25),('y',LF[1]+.35,-1,-2.6,-.25)): face(m,a[0],a[1],a[2],a[3],a[4],-.4,3.2,'pitw')
O.add(m,ao=False); write(O,'Pla_Room')
