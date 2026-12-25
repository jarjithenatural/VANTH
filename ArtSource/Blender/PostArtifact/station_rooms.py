"""Memory Station: the rooms before and after the electrical gallery.
   blender -b --factory-startup --python station_rooms.py -- <root>      writes Models/Sta_Rooms.fbx, Models/Sta_RoomParts.fbx and two see-through textures
Rooms are in world metres (x = Unity x, y = Unity z):
   lock        54.6..61.5 x 270.6..277    3.6 m      corridor   26..54.6 x 272.8..277   3.5 m      pump hall  22..44 x 279..297  6.5 m, pit 29.5..38.5 x 284..291, 1.7 m deep
   store       47..54 x 279.2..284        3.0 m      transformers 55.8..59.8 x 290.9..296 3.6 m    Room 380   75.6..102.4 x 277.6..297.4  6 m
   Room 380 has two openings in its east wall: the service lift (LIFT) and the fenced stairs (STAIR). What stands in and behind them comes from station_lift.py and station_extra.py
Names beginning with Block_ are plain stand-ins in the right size and place; the real machines replace them later."""
import sys,os,math,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,numpy as np; from mathutils import Vector as V
import station_parts as S, station_equip as E; from stkit import *
OUT=S.OUT; TEX=S.ROOT+'/Assets/PostArtifact/Station/Textures'; t0=time.time(); PI=math.pi
DOOR=(56.,60.,0.,3.3); PASS=(26.6,29.9,0.,3.); MOUTH=(284.8,290.2,0.,2.9); STORE=(51.75,53.65,0.,2.3); BAY=(56.,59.2,0.,3.); D380=(286.78,288.22,0.,2.42); LIFT=(286.15,288.85,0.,2.64); STAIR=(291.6,295.,0.,3.1); PIT=(29.5,38.5,284.,291.); ZP=-1.7
def shells():
    L=[]
    def new(n): L.append(Mod(n)); return L[-1]
    m=new('Floor_South'); plan(m,0,1,[(54.6,61.5,270.6,277),(56,60,269.5,270.6),(26,54.6,272.8,276.62),(26,30.2,276.62,278.5),(54.5,54.6,276.62,277),(26.6,29.9,278.5,279)],'floor')
    m=new('Floor_Pump'); plan(m,0,1,[(22,44,279,297),(44,44.5,284.8,290.2)],'floor',[PIT])
    m=new('Floor_Store'); plan(m,0,1,[(47,54,279.2,284),(51.75,53.65,284,284.2)],'floor'); m=new('Floor_Bay'); plan(m,0,1,[(56,59.2,290.5,290.9),(55.8,59.8,290.9,296)],'floor'); m=new('Floor_380'); plan(m,0,1,[(75.6,102.4,277.6,297.4)],'floor',step=4)
    # ---- lock
    m=new('Lock_Walls'); face(m,'x',54.6,1,270.6,277,0,3.6,'wall',[(272.8,277,0,3.5)]); face(m,'x',61.5,-1,270.6,277,0,3.6,'wall'); face(m,'y',277,-1,54.6,61.5,0,3.6,'wall'); face(m,'y',270.6,1,54.6,61.5,0,3.6,'board',[DOOR]); reveal(m,'y',269.5,270.6,DOOR,'board')
    m=new('Lock_Outer'); face(m,'y',269.5,-1,55.5,60.5,0,6,'wall2',[DOOR])
    m=new('Lock_Ceiling'); plan(m,3.6,-1,[(54.6,61.5,270.6,277)],'ceil'); m.box(54.6,61.5,273.72,274.04,3.36,3.6,'pier',.02,'+z+x')
    # ---- service corridor
    m=new('Corr_Walls'); face(m,'y',272.8,1,26,54.6,0,3.5,'wall'); face(m,'y',277,-1,30.2,54.6,0,3.5,'wall'); face(m,'x',26,1,272.8,278.5,0,3.5,'wall'); face(m,'x',30.2,-1,277,278.5,0,3.5,'wall'); face(m,'y',278.5,-1,26,30.2,0,3.5,'wall',[PASS]); reveal(m,'y',278.5,279,PASS,'board')
    m=new('Corr_Ceiling'); plan(m,3.5,-1,[(26,54.6,272.8,277),(26,30.2,277,278.5)],'ceil')
    m=new('Corr_Beams'); m.box(26,30.2,276.84,277.16,3.24,3.5,'pier',.02,'+z-x')
    for x in range(27,55,3): m.box(x-.16,x+.16,272.8,276.84 if x<30.3 else 277,3.24,3.5,'pier',.02,'+z-y+y'); m.box(x-.16,x+.16,272.8,272.92,0,3.24,'pier',.015,'-z-y+z')
    m=new('Corr_Drain'); face(m,'z',-.16,1,30.2,54.5,276.62,277,'pit'); face(m,'y',276.62,1,30.2,54.5,-.16,0,'pit'); face(m,'y',277,-1,30.2,54.5,-.16,0,'pit'); face(m,'x',30.2,1,276.62,277,-.16,0,'pit'); face(m,'x',54.5,-1,276.62,277,-.16,0,'pit')
    # ---- pump hall
    m=new('Pump_Walls'); face(m,'x',22,1,279,297,0,6.5,'board'); face(m,'x',44,-1,279,297,0,6.5,'board',[MOUTH]); face(m,'y',297,-1,22,44,0,6.5,'board'); face(m,'y',279,1,22,44,0,6.5,'board',[PASS]); reveal(m,'x',44,44.5,MOUTH,'board')
    m=new('Pump_Ceiling'); plan(m,6.5,-1,[(22,44,279,297)],'ceil',step=3.3)
    m=new('Pump_Frame')
    for x in (25.2,30.6,36.,41.4):
        m.box(x-.24,x+.24,279,297,5.75,6.5,'pier',.028,'+z-y+y')
        for a,b,k in ((279,279.35,'-y'),(296.65,297,'+y')): m.box(x-.3,x+.3,a,b,0,5.75,'pier',.028,'-z'+k)
    x0,x1,y0,y1=PIT; m=new('Pit_Walls'); face(m,'x',x0,1,y0,y1,ZP,0,'pit'); face(m,'x',x1,-1,y0,y1,ZP,0,'pit'); face(m,'y',y0,1,x0,x1,ZP,0,'pit'); face(m,'y',y1,-1,x0,x1,ZP,0,'pit'); face(m,'z',ZP,1,x0,x1,y0,y1,'pitfloor'); m.box(x0,x1,286.2,286.4,ZP,-1.05,'pit',.02,'-z-x+x')
    m=new('Pit_Edge'); a=.004
    for q in ((x0-.08,x0+a,y0-.08,y1+.08),(x1-a,x1+.08,y0-.08,y1+.08),(x0+a,x1-a,y0-.08,y0+a),(x0+a,x1-a,y1-a,y1+.08)): m.box(*q,-.12,a,'yellow',.002,'-z')
    m=new('Mouth_Frame')      # steel edge protection of the opening between pump hall and gallery
    for q in ((284.7,284.9),(290.1,290.3)): m.box(43.94,44.56,*q,0,2.97,'yellow',.006,'-z')
    m.box(43.94,44.56,284.9,290.1,2.80,2.97,'yellow',.006,'-y+y')
    # ---- cleaner's store, transformer bay, Room 380
    m=new('Store_Walls'); face(m,'x',47,1,279.2,284,0,3,'wall'); face(m,'x',54,-1,279.2,284,0,3,'wall'); face(m,'y',279.2,1,47,54,0,3,'wall'); face(m,'y',284,-1,47,54,0,3,'wall',[STORE]); reveal(m,'y',284,284.2,STORE,'wall'); m=new('Store_Ceiling'); plan(m,3,-1,[(47,54,279.2,284)],'ceil')
    m=new('Bay_Walls'); face(m,'x',55.8,1,290.9,296,0,3.6,'wall2'); face(m,'x',59.8,-1,290.9,296,0,3.6,'wall2'); face(m,'y',296,-1,55.8,59.8,0,3.6,'wall2'); face(m,'y',290.9,1,55.8,59.8,0,3.6,'wall2',[BAY]); reveal(m,'y',290.5,290.9,BAY,'wall2'); m=new('Bay_Ceiling'); plan(m,3.6,-1,[(55.8,59.8,290.9,296)],'ceil')
    m=new('R380_Walls'); face(m,'x',75.6,1,277.6,297.4,0,6,'plain',[D380]); face(m,'x',102.4,-1,277.6,297.4,0,6,'plain',[LIFT,STAIR]); reveal(m,'x',102.4,102.74,LIFT,'plain'); face(m,'y',277.6,1,75.6,102.4,0,6,'plain'); face(m,'y',297.4,-1,75.6,102.4,0,6,'plain'); m=new('R380_Ceiling'); plan(m,6,-1,[(75.6,102.4,277.6,297.4)],'ceil',step=4)
    m=new('R380_Frame')
    for x in (80.96,86.32,91.68,97.04):
        m.box(x-.25,x+.25,277.6,297.4,5.4,6,'plain',.028,'+z-y+y')
        for a,b,k in ((277.6,278.,'-y'),(297.,297.4,'+y')): m.box(x-.32,x+.32,a,b,0,5.4,'plain',.028,'-z'+k)
    return L
# ------------------------------------------------------------------------------------------------ steel: bridge, railing, stair, ladder
def ibeam(m,p0,p1,h=.18,w=.09):
    t=.009; m.extr([(-w/2,0),(w/2,0),(w/2,t),(t/2,t),(t/2,h-t),(w/2,h-t),(w/2,h),(-w/2,h),(-w/2,h-t),(-t/2,h-t),(-t/2,t),(-w/2,t)],p0,p1,(0,0,1),'beam',(0,0))
def bridge(l):
    m=Mod('Pit_Bridge',l)
    for y in (286.87,288.13): ibeam(m,(29.5,y,-.216),(38.5,y,-.216))
    for x in (31.,32.5,34.,35.5,37.): m.box(x-.004,x+.004,286.876,288.124,-.17,-.045,'beam',.001)
    return m
def grating():
    """welded grating, one metre of bridge: one sheet whose picture holds the bars. Real bars this thin flicker when walking (measured 2.7 % of the pixels, the sheet .3 %)"""
    m=Mod('Grating',0); y0,y1=-.70,.70
    m.quad((0,y0,-.004),(1,y0,-.004),(1,y1,-.004),(0,y1,-.004),'grate',((0,y0),(1,y0),(1,y1),(0,y1)))
    for y in (y0,y1): m.box(0,1,y-.002,y+.002,-.036,.0,'steelw',0,'-x+x')
    return m
def rail(m,path,post=1.45):
    """tubular railing 1.10 m high along a path on the floor: a post at each corner and between, knee rail, toe board, feet"""
    P=[V((*p,0)) for p in path]; up=lambda z:[p+V((0,0,z)) for p in P]
    top=up(1.10); top[0]+=(top[0]-top[1]).normalized()*.0235; top[-1]+=(top[-1]-top[-2]).normalized()*.0235; m.tube(arc(top,.075,2 if m.lod else 6),.0215,'yellow',6 if m.lod else 14,True); m.tube(arc(up(.56),.075,2 if m.lod else 6),.0170,'yellow',6 if m.lod else 10)
    spots=[P[0]]
    for a,b in zip(P,P[1:]): n=max(1,round((b-a).length/post)); spots+=[a+(b-a)*i/n for i in range(1,n+1)]
    corner={tuple(round(v,3) for v in q): q+((a-q).normalized()+(b-q).normalized())*.01875 for a,q,b in zip(P,P[1:],P[2:])}      # both rails cut the corner in a bend: the post stands under the middle of it
    for q in spots:
        q=corner.get(tuple(round(v,3) for v in q),q); m.cyl(q+V((0,0,.012)),q+V((0,0,1.098)),.0195,'yellow',8 if m.lod else 14,0,(0,0))
        if not m.lod: m.box(q.x-.055,q.x+.055,q.y-.055,q.y+.055,0,.012,'yellow',.002); [m.bolt((q.x+i*.038,q.y+j*.038,.012),(0,0,1),.006,.006,washer=False) for i,j in ((-1,-1),(1,1),(1,-1),(-1,1))]
    for i,(a,b) in enumerate(zip(P,P[1:])): d=(b-a).normalized(); a,b=a+d*(.019 if i else .024),b-d*(.019 if i<len(P)-2 else .024); x0,x1=sorted((a.x,b.x)); y0,y1=sorted((a.y,b.y)); e=(.0025,0) if abs(d.y)>.5 else (0,.0025); m.box(x0-e[0],x1+e[0],y0-e[1],y1+e[1],.014,.115,'yellow',0); m.cyl(a+V((0,0,.114)),b+V((0,0,.114)),.0070,'yellow',6 if m.lod else 10,0,(1,1))      # rolled top edge: a bare 5 mm sheet breaks up into dots from a few metres away
def rails(l):
    m=Mod('Pit_Rails',l); rail(m,[(38.61,284.70),(38.61,283.89),(29.39,283.89),(29.39,286.75),(38.61,286.75),(38.61,285.50)]); rail(m,[(29.39,289.93),(29.39,288.25),(38.61,288.25),(38.61,291.11),(29.39,291.11)]); return m
STEP=(.275,.2125)
def stair(l):
    """steel stair from the floor (29.5, z 0) down into the pit, along its north wall"""
    m=Mod('Pit_Stair',l); y0,y1=290.02,290.92; r,h=STEP; d=V((r,0,-h)).normalized(); n=V((h,0,r)).normalized()
    for y in (y0,y1): a=V((29.5,y,-.10)); b=a+V((8*r,0,-8*h)); q=[a+n*.05,b+n*.05+d*-.02,b-n*.13+d*-.16,a-n*.13]; [m.poly([p+V((0,s*.005,0)) for p in q],[V((0,s,0))]*4,[(p.x,p.z) for p in q],'beam') or m.part() for s in (-1,1)]; m.part(); m.poly([q[0]+V((0,-.005,0)),q[1]+V((0,-.005,0)),q[1]+V((0,.005,0)),q[0]+V((0,.005,0))],[n]*4,[(0,0),(2.7,0),(2.7,.01),(0,.01)],'beam')
    for i in range(1,8):
        x,z=29.5+r*(i-1),-h*i; m.box(x+.002,x+r+.02,y0+.006,y1-.006,z-.032,z,'steelw',.002)
        if not l: m.box(x+r-.012,x+r+.022,y0+.006,y1-.006,z-.0005,z+.0025,'yellow',0,'-z')
    top=[(29.42,y0-.03,.0),(29.42,y0-.03,0)]; p=[V((29.62,y0-.028,.93)),V((29.62+7.2*r,y0-.028,.93-7.2*h))]; m.tube(arc([(29.40,y0-.028,.98),(29.55,y0-.028,.98),tuple(p[1]),(p[1].x+.10,y0-.028,p[1].z-.35)],.09,2 if l else 6),.0205,'yellow',6 if l else 14,True)
    for i in (1.5,4.4,7.2): x=29.5+r*i; m.cyl((x,y0-.028,-h*i-.16),(x,y0-.028,.98-h*(i-.2)),.0185,'yellow',8 if l else 14,0,(1,0)); 
    m.tube([(29.5+r*1.5,y0-.028,.50-h*1.4),(29.5+r*7.2,y0-.028,.50-h*7.1)],.016,'yellow',6 if l else 10); return m
def ladder(l):
    """fixed ladder out of the sump, on the east wall"""
    m=Mod('Pit_Ladder',l)
    for y in (284.85,285.35):
        m.tube(arc([(38.33,y,ZP+.02),(38.33,y,1.10),(38.75,y,1.10),(38.75,y,.012)],.20,2 if l else 8),.021,'yellow',6 if l else 14)
        for z in (-1.35,-.35): m.box(38.33,38.498,y-.02,y+.02,z-.005,z+.005,'steelw',0)
        if not l: m.box(38.69,38.81,y-.06,y+.06,0,.012,'yellow',.002,'-z')
    z=ZP+.28
    while z<.02: m.cyl((38.33,284.85,z),(38.33,285.35,z),.0125,'steelw',6 if l else 12,0,(0,0)); z+=.28
    return m
# ------------------------------------------------------------------------------------------------ small repeated parts
def cover():
    """cast channel cover, half a metre, corner at the origin"""
    m=Mod('Drain_Cover'); a,b=.004,.496; z0,z1=-.05,.003; m.box(a,b,.010,.080,z0,z1,'coverc',.005,'-z'); m.box(a,b,.300,.370,z0,z1,'coverc',.005,'-z'); m.box(a,.170,.080,.300,z0,z1,'coverc',.004,'-z-y+y'); m.box(.330,b,.080,.300,z0,z1,'coverc',.004,'-z-y+y')
    for q in (.205,.245,.285): m.box(q-.007,q+.007,.080,.300,z0,z1-.004,'coverc',.002,'-z-y+y')
    return m
def lamp(name,on):
    """guarded corridor lamp on its conduit. Wall at y = 0, the conduit runs along x at y = -.18"""
    m=Mod(name); y=-.215; m.lathe([(.052,-.30),(.058,-.29),(.058,.29),(.052,.30)],(0,y,0),(1,0,0),'bulb' if on else 'tubeoff',22)
    for e in (-1,1): m.cyl((e*.292,y,0),(e*.375,y,0),.068,'white',22,.006); m.cyl((e*.375,y,0),(e*.42,-.18,0),.022,'galv',12,0,(0,1)); m.box(e*.33-.022,e*.33+.022,y+.05,0,-.014,.014,'galv',.002,'+y'); m.box(e*.33-.04,e*.33+.04,-.006,0,-.05,.05,'galv',.001,'+y')
    for x in (-.17,0,.17): m.lathe([(.060,-.003),(.0655,-.003),(.0655,.003),(.060,.003)],(x,y,0),(1,0,0),'steel',22)
    return m
def conduit(name,x0,x1,y,s,z,gaps):
    """conduit along a wall face at y (room towards s), interrupted at the lamps"""
    m=Mod(name); q=y+s*.18; X=[x0]+[v for g in sorted(gaps) for v in (g-.41,g+.41)]+[x1]
    for a,b in zip(X[::2],X[1::2]):
        m.cyl((a,q,z),(b,q,z),.0205,'galv',12,0,(0,0)); [m.lathe([(.0205,-.030),(.0245,-.030),(.0245,.004),(.021,.007),(0,.007)],(w,q,z),(e,0,0),'galv',14) for w,e in ((x0,-1),(x1,1)) if w in (a,b)]; n=max(1,round((b-a)/1.3))
        for i in range(n): x=a+(b-a)*(i+.5)/n; m.box(x-.016,x+.016,*sorted((y,q-s*.018)),z-.012,z+.012,'galv',.002); m.box(x-.02,x+.02,q-.026,q+.026,z-.0265,z+.0265,'galv',.003); m.box(x-.035,x+.035,*sorted((y,y+s*.006)),z-.05,z+.05,'galv',.001)
    return m
def meshfront():
    """steel mesh across the transformer bay: two framed fields on either side of the gallery's column, one of them a locked gate"""
    m=Mod('Mesh_Front'); y=290.64; f=.02
    for a,b in ((56.03,57.56),(57.64,59.17)):
        for x in (a+f,b-f): m.box(x-f,x+f,y-f,y+f,.04,2.96,'galv',.002)
        for z in (.06,1.5,2.94): m.box(a+2*f,b-2*f,y-f*.9,y+f*.9,z-f,z+f,'galv',.002,'-x+x')
        for z0,z1 in ((.08,1.48),(1.52,2.92)): m.quad((a+2*f,y,z0),(b-2*f,y,z0),(b-2*f,y,z1),(a+2*f,y,z1),'mesh')
    m.box(57.56,57.64,y-.03,y+.03,0,2.99,'galv',.003,'-z'); m.box(57.70,57.82,y-.075,y-.02,1.30,1.46,'panelD',.004); m.cyl((57.76,y-.075,1.38),(57.76,y-.085,1.38),.012,'steel',14)
    E.plaque(m,56.55,57.04,1.78,2.035,y-.024,.002,'danger'); return m
def slab():
    """STAND-IN for the steel door: right size, ribs and paint, no motor, chain or dents yet. Origin: middle of the sill"""
    m=Mod('Steel_Slab'); m.box(-2.05,2.05,-.045,.045,.004,3.36,'panelD',.004)
    for z in (.10,.72,1.34,1.96,2.58,3.20):
        for s in (-1,1): m.box(-1.93,1.93,*sorted((s*.045,s*.105)),z-.05,z+.05,'frame',.006,'-y' if s>0 else '+y')
    for x in (-1.90,-.64,.64,1.90):
        for s in (-1,1): m.box(x-.045,x+.045,*sorted((s*.045,s*.100)),.05,3.25,'frame',.006,'-y' if s>0 else '+y')
    m.box(-2.05,2.05,-.05,.05,.0,.030,'black',.004); return m
def guides():
    m=Mod('Steel_Guides')
    for x,s in ((56.,1),(60.,-1)):
        for y in (269.90,270.20): m.box(*sorted((x,x+s*.09)),y-.012 if y<270 else y-.012,y+.012,0,3.3,'steelw',.002,'-z+z')
        m.box(*sorted((x,x+s*.012)),269.912,270.188,0,3.3,'steelw',.001,'-z+z')
    m.box(56.09,59.91,269.90,270.20,-.002,.0015,'steelw',0,'-z'); return m
def blocks():
    L=[]; B='block'
    def new(n): L.append(Mod('Block_'+n)); return L[-1]
    # the two pressure tanks come from station_tanks.py
    m=new('Air1'); m.box(31.0,43.2,279.36,281.3,.10,2.55,B,.012); m.box(31.05,43.15,279.40,281.25,0,.10,'beam',.004,'-z+z'); m=new('Air2'); m.box(22.005,23.3,289.5,296.,.10,2.2,B,.012); m.box(22.01,23.25,289.55,295.95,0,.10,'beam',.004,'-z+z')
    m=new('Pump')      # origin: middle of the plinth on the pit floor
    m.box(-.36,.36,-.95,.95,0,.14,'pit',.012,'-z'); m.cyl((0,-.10,.55),(0,.85,.55),.24,B,28); m.cyl((0,-.10,.55),(0,-.34,.55),.10,B,20); m.cyl((0,-.74,.56),(0,-.40,.56),.30,B,28); m.cyl((.15,-.57,.60),(.15,-.57,1.05),.085,B,18); m.cyl((0,-.95,.56),(0,-.72,.56),.10,B,18); m.box(-.17,.17,-.02,.78,.14,.36,B,.004,'-z')
    m=new('Transformer'); m.box(-.55,.55,-.95,.95,.12,1.95,B,.012); m.box(-.42,.42,-.85,.85,0,.12,'beam',.004,'-z+z'); return L
# ------------------------------------------------------------------------------------------------ see-through sheets: they already hold the average of their bars, so they stay calm at any distance
def png(name,px):
    h,w=px.shape[:2]; i=bpy.data.images.new(name,w,h,alpha=True); i.alpha_mode='STRAIGHT'; i.pixels.foreach_set(px.astype(np.float32).ravel()); i.filepath_raw=f'{TEX}/{name}.png'; i.file_format='PNG'; i.save()
def sheets():
    n=512; c=(np.arange(n)+.5)/n*8%1.; d=np.abs(c-.5)*50.; w=np.clip(2.0-d+.4,0,1)      # welded mesh: 50 mm squares, 4 mm wire, 8 x 8 squares
    a=np.maximum(w[None,:],w[:,None]); lit=.52+.20*np.clip((np.tile(c,(n,1))-.5)*14,-1,1)*(w[None,:]>0); p=np.dstack([lit*.98,lit,lit*.99,a]); png('Sta_Mesh',p)
    n=128; x=(np.arange(n)+.5)/n*3%1.; y=(np.arange(n)+.5)/n; b=np.clip((2.2-np.abs(x-.5)*33.3)*1.,0,1)[None,:]; r=np.clip((3.4-np.abs(y-.5)*100)*1.,0,1)[:,None]; k=np.maximum(np.tile(b,(n,1)),np.tile(r,(1,n))*.8); p=np.dstack([.028+.36*k]*3+[.72+.28*k]); png('Sta_Grate',p)
if __name__=='__main__':
    sheets(); fresh(); A=[m.build(ao=False) for m in shells()]; print('rooms',sum(tris(o) for o in A),'tris'); [print(o.name,lmuv(o,.20 if '380' in o.name else .16),end='  ') for o in A]; save(A,OUT+'/Sta_Rooms.fbx')
    fresh(); parts=[]
    for f in (bridge,rails,stair,ladder):
        for l in (0,1): m=f(l); m.name+=f'_LOD{l}'; parts.append(m)
    parts+=[grating(),cover(),lamp('Corr_Lamp_On',True),lamp('Corr_Lamp_Off',False),conduit('Corr_Conduit_S',26.02,54.4,272.8,1,2.02,(51.5,43.6,35.6,28.6)),conduit('Corr_Conduit_N',30.25,54.4,277.,-1,1.98,(47.6,39.6,31.6)),meshfront(),slab(),guides()]+blocks(); O=[]
    print()
    for m in parts:
        O.append(m.build(rays=12,ao=not m.name.startswith('Grating'))); q=O[-1]; print(q.name,tris(q),end='  ')
        if q.name.startswith('Block_') and q.name!='Block_Pump' or q.name=='Steel_Guides': lmuv(q)
        else: q.data.uv_layers.new(name='lm')
    save(O,OUT+'/Sta_RoomParts.fbx'); print('\nrooms done',round(time.time()-t0,1),'s')
