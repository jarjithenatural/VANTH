# What people left behind: street furniture, cars, market, playground, paper, paint on the road, weeds. Read by district_places.py.
dr=random.Random(21); PIECES=os.environ.get('DISTRICT_PIECES',os.path.expanduser('~/Desktop/VANTH/Blender Graphics/district_sources/pieces')); PROPS=[]; NPZ={}; PI=math.pi
UVS=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_posters.json')))
def npz(n):
    if n not in NPZ: z=np.load(os.path.join(PIECES,n+'.npz')); NPZ[n]={k:z[k] for k in z.files}
    return NPZ[n]
# what one bumps into, in the piece's own measure: boxes (x0,y0,z0,x1,y1,z1). 'hull': the skin stretched over it. Not named: the box round it.
P4=lambda x,y,t,h:[(sx*x-t,sy*y-t,0,sx*x+t,sy*y+t,h) for sx in(-1,1) for sy in(-1,1)]
HITS=dict(
 BusStopA=[(-2.2,-.05,0,2.2,.05,2.55),(-2.17,-1.35,0,-2.03,0,2.5),(2.05,-1.32,0,2.15,-1.22,2.5),(2.06,-1.3,0,2.14,0,.36),(-1.66,-.51,0,.96,-.13,.50),(2.80,-.75,0,2.90,-.65,2.95),(2.52,-.74,2.34,3.18,-.66,2.98),(-2.24,-1.5,2.44,2.24,.13,2.66)],
 StallA=P4(1.3,.75,.045,2.5)+[(-1.32,-.79,0,1.32,.33,.92),(-1.34,-.75,0,-1.26,.75,.67),(1.26,-.75,0,1.34,.75,.67)],
 TrafficLight=[(-.09,-.09,0,.20,.09,3.3),(.02,-.30,2.4,.34,.0,3.3)],ParkBench=[(-.89,-.27,0,.89,.20,.45),(-.89,.16,.38,.89,.35,.88)],LitterBin=[(-.30,-.21,0,.21,.21,.95)],
 Lantern=[(-.16,-.16,0,.16,.16,.75),(-.07,-.07,.7,.07,.07,3.3),(-.35,-.17,3.1,.35,.17,3.86)],Bench=[(-.58,-.25,0,.58,.25,.46),(-.58,.1,.4,.58,.25,.88)],
 Sandbox=[(-1.6,-1.6,-.02,1.6,-1.40,.29),(-1.6,1.40,-.02,1.6,1.6,.29),(-1.6,-1.4,-.02,-1.40,1.4,.29),(1.40,-1.4,-.02,1.6,1.4,.29)],
 Slide=[],Kiosk=[],Swings=[],Climber='hull',Carousel='hull',Seesaw='hull',Rocker='hull',VictimSit='hull',VictimProne='hull',VictimSide='hull',VictimBurnt='hull',VictimSheet='hull',BusBurnt='hull',
 CarSedanA='hull',CarSedanB='hull',CarHatch='hull',CarVan='hull',CarCovered='hull',CarBurntA='hull',CarBurntB='hull')
HITS['BusStopB']=HITS['BusStopA']; HITS['StallB']=HITS['StallC']=HITS['StallA']
SOFT=('Weed','Branch','Shrub','Manhole','Sack','Barrier'); LOOSE={'Trashbag','WoodCrate','PlasticCrate','SuitcaseA','SuitcaseB','Chair','Tyre','Rim','Wheelchair','SwingSeat'}      # light things: the player can push them (LooseThing)
def skin(P,n=70):
    """a closed convex skin round points, a few dozen corners"""
    import bmesh
    A=np.array([tuple(p) for p in P]); I=set()
    for i in range(n): z=1-(2*i+1)/n; r=math.sqrt(1-z*z); a=i*2.399963; I.add(int(np.argmax(A@np.array((r*math.cos(a),r*math.sin(a),z)))))
    bm=bmesh.new(); [bm.verts.new(A[i]) for i in sorted(I)]; bmesh.ops.convex_hull(bm,input=bm.verts); [bm.verts.remove(v) for v in[v for v in bm.verts if not v.link_faces]]; bm.verts.index_update(); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); solid([v.co.copy() for v in bm.verts],[tuple(v.index for v in f.verts) for f in bm.faces]); bm.free()
def prop(n,x,y,a=0.,z=None,s=1.,tilt=(0.,0.),swap=None,hit=None,on=0.,lay=False,fixed=False):
    """a piece of district_models.py or a downloaded one. z None: on the ground (+on). lay: follows the slope. hit: 'hull', or False for nothing. fixed: a light thing that does not move"""
    base=(g(x,y) if z is None else z)+on; R_=Euler((tilt[0],tilt[1],a)).to_matrix()
    if lay: nx=Vector((g(x-.4,y)-g(x+.4,y),g(x,y-.4)-g(x,y+.4),.8)).normalized(); R_=Vector((0,0,1)).rotation_difference(nx).to_matrix()@R_
    M=Matrix.Translation((x,y,base))@(R_@Matrix.Diagonal((s,s,s) if not isinstance(s,tuple) else s)).to_4x4(); loose=n in LOOSE and not fixed; PROPS.append((n,M,dr.random(),swap or {},loose))
    if hit is False or loose or n.startswith(SOFT): return
    h=hit or HITS.get(n); o_=cur[0]; cur[0]='Props'
    if n=='CarVan': solid([M@Vector(v) for v in((-2.1,-.8,0),(2.2,-.8,0),(2.2,.8,0),(-2.1,.8,0),(-2.1,-.8,1.1),(2.2,-.8,1.1),(2.2,.8,1.1),(-2.1,.8,1.1))],BF)
    if h=='hull': skin([M@Vector(v) for v in npz(n)['V'].tolist()])
    else:
        if h is None: v=npz(n)['V']; h=[(*v.min(0).tolist(),*v.max(0).tolist())]
        for x0,y0,z0,x1,y1,z1 in h: solid([M@Vector(v) for v in((x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0),(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1))],BF)
    cur[0]=o_
def decal(m,P,uv,seed=None): add(m,P,[tuple(range(len(P)))],uv,(0,0),(0,0,seed if seed is not None else dr.random(),1))
def poster(n,x,y,z,face,w,tilt=0.,o=.012,m='posters',board=None):
    """centre of the sheet; face S N E W; w metres wide"""
    c=UVS[n]; h=w*c['size'][1]/c['size'][0]; t,nr={'S':((1,0),(0,-1)),'N':((-1,0),(0,1)),'E':((0,1),(1,0)),'W':((0,-1),(-1,0))}[face]; P=[]
    for a,b in((-1,-1),(1,-1),(1,1),(-1,1)): u=a*w/2*math.cos(tilt)-b*h/2*math.sin(tilt); v=a*w/2*math.sin(tilt)+b*h/2*math.cos(tilt); P.append((x+t[0]*u+nr[0]*o,y+t[1]*u+nr[1]*o,z+v))
    decal(m,P,c['uv'])
    if board: q=o-.001-board/2; X=[(x+nr[0]*q,y+nr[1]*q,z)]; obox('iron',X[0],(w+.02,board,h+.02) if face in'NS' else (board,w+.02,h+.02),(0,tilt*(1 if face=='N' else -1),0) if face in'NS' else (tilt*(1 if face=='E' else -1),0,0))
def drapeq(m,x,y,w,l,a,off,uv=lambda u,v:(u,v),nx=2,ny=4,wear=0.,z=None):
    """a marking or stain that follows the ground"""
    c,s=math.cos(a),math.sin(a); V=[]; U=[]; sd=dr.random()
    for j in range(ny+1):
        for i in range(nx+1): p,q=(i/nx-.5)*w,(j/ny-.5)*l; X,Y=x+p*c-q*s,y+p*s+q*c; V.append((X,Y,(g(X,Y) if z is None else z)+off)); U.append(uv(i/nx,j/ny))
    for j in range(ny):
        for i in range(nx): k=[j*(nx+1)+i,j*(nx+1)+i+1,(j+1)*(nx+1)+i+1,(j+1)*(nx+1)+i]; add(m,[V[t] for t in k],[(0,1,2,3)],[U[t] for t in k],(0,0),(wear,0,sd,1))
splat=lambda u,v:(u*2-1,v*2-1)
def stain(x,y,r,m='blood',z=None,st=1.,drops=5): drapeq('blood',x,y,r*2.7*st,r*2.7,dr.random()*6,.006 if z is None else .003,splat,4,4,0,z)
# ------------------------------------------------------------------ the road: asphalt patches, lines, crossings painted in a hurry and never again
cur[0]='Marks'
def patch(x,y,w,l,a=0.): drapeq('patch',x,y,w,l,a,.005,nx=max(1,round(w)),ny=max(1,round(l)))
for q in((20,28,3.2,1.6,.1),(41,31.2,1.4,4.2,1.5),(66,30.5,2.6,2.2,-.1),(88,27.6,1.1,5.2,1.62),(103,31,2.4,1.8,.05),(133,29.4,3.4,1.5,.12),(157,60,1.3,4.6,.03),(159.2,74,2.2,1.9,.1),(155.6,118,1.6,5,.02),(64,109.6,3.6,1.3,0),(89,110.6,1.8,1.9,.1),(33,96,1.5,3.4,0)): patch(*q)
for x in R(-60,330,7.5):
    if abs(x-98)<5 or 68<x<77 or 144<x<166 or dr.random()<.12: continue
    drapeq('roadpaint',x+dr.uniform(-.1,.1),29.5+dr.uniform(-.05,.05),3.1,.13,dr.uniform(-.012,.012),.008,nx=3,ny=1,wear=dr.uniform(0,.5))
for y in R(37,230,7.5):
    if abs(y-84)<5 or 108<y<118 or dr.random()<.12: continue
    drapeq('roadpaint',157.5+dr.uniform(-.05,.05),y,.13,3.1,dr.uniform(-.012,.012),.008,nx=1,ny=3,wear=dr.uniform(0,.5))
def crossing(cx,cy,along,n,l,skew=0.,gone=()):
    """stripes: each a little off its place, some worn away, one row painted twice"""
    for i in range(n):
        if i in gone: continue
        o=(i-(n-1)/2)*1.0+dr.uniform(-.09,.09); q=dr.uniform(-.10,.10); a=skew+dr.uniform(-.045,.045); x,y=(cx+q,cy+o) if along=='y' else (cx+o,cy+q); drapeq('roadpaint',x,y,l+dr.uniform(-.25,.15) if along=='y' else .50+dr.uniform(-.06,.05),.50+dr.uniform(-.06,.05) if along=='y' else l+dr.uniform(-.25,.15),a,.009,nx=4 if along=='y' else 1,ny=1 if along=='y' else 4,wear=dr.uniform(0,.55))
crossing(72.5,29.5,'y',7,3.4,.02,(4,)); crossing(148.4,29.5,'y',7,3.2,-.03); crossing(157.5,37.4,'x',7,3.0,.02,(1,)); crossing(157.5,113.4,'x',7,3.4,-.05,(5,)); [drapeq('roadpaint',72.9+dr.uniform(-.2,.2),27.0+i,2.9,.42,.09,.010,nx=3,ny=1,wear=.35) for i in(0,1,2)]
drapeq('roadpaint',69.6,27.9,.32,2.9,.01,.008,nx=1,ny=3,wear=.2); drapeq('roadpaint',150.9,31.2,.32,2.9,0,.008,nx=1,ny=3,wear=.2); drapeq('roadpaint',155.7,40,2.9,.32,0,.008,nx=3,ny=1,wear=.2)
for x,y,r_ in((74,28.2,3.2),(159.4,103,3.0),(126,84,2.8),(171.4,29.6,5.2),(98,29.5,5.0),(157.5,84,4.2),(29.8,60,4.5),(103,108.9,1.5)): drapeq('scorch',x,y,r_*2,r_*1.6,dr.random()*3,.011,splat,6,6)
for x,y in((50,27.8),(84.4,31.4),(116,27.9),(156,50),(159,92),(155.8,128),(58,108.4),(100.5,110.9),(33.4,82)): prop('Manhole',x,y,dr.random()*3,on=-.055,s=1.0,lay=True)
# ------------------------------------------------------------------ lamps: iron posts of the old street. Three still burn.
cur[0]='Lamps'; LAMPS=[(46,33.7,0),(78,33.7,0),(110,33.7,0),(144,33.7,0),(152.2,56,1),(152.2,92,1),(152.2,126,1),(14,33.7,0),(37,96,1),(92,106.2,0),(37,64,1)]; LIT=[(92,106.2),(152.2,126),(78,33.7)]; LAMPS+=[(x,24.0,0) for x in(30,94,128,168)]+[(62.4,64.2,0),(88,89.6,0),(162.8,74,1),(162.8,110,1)]
for x,y,e in LAMPS:
    lean={(110,33.7):(.10,.05),(152.2,56):(-.03,.13),(94,24.0):(-.05,.02),(162.8,110):(.02,-.06)}.get((x,y),(dr.uniform(-.012,.012),dr.uniform(-.012,.012))); pv=.13 if (y<37 or x>150) else 0; prop('Lantern',x,y,1.57 if e else 0,s=1.28,tilt=lean,on=pv-.02,swap={'glass':'lamp_lit' if (x,y) in LIT else 'glass_car'})
prop('Lantern',121.0,58.8,.9,s=1.28,tilt=(1.50,.0),on=.16)
# wires over School Street with a lamp in the middle, as in old narrow streets; the second one hangs down
def wire(p,q,sag,m='dark',r_=.011,n=14): p,q=Vector(p),Vector(q); L_=[p.lerp(q,i/n)-Vector((0,0,4*sag*(i/n)*(1-i/n))) for i in range(n+1)]; [cyl(m,a,b,r_,n=3,cap=False) for a,b in zip(L_,L_[1:])]; return L_
cur[0]='Wires'
for y,za,zb_ in((66,4.4,4.0),(98,7.4,8.2)): c=wire((146,y,za),(176,y+1,zb_),.75)[7]; cyl('iron',c,c-Vector((0,0,.35)),.015,n=4); cyl('iron',c-Vector((0,0,.35)),c-Vector((0,0,.60)),.05,.24,12); cyl('lamp_glass',c-Vector((0,0,.60)),c-Vector((0,0,.66)),.13,.09,10)
wire((146,76,4.9),(158.4,78.2,g(158,78)+.03),.5); wire((120.5,117.9,13),(134,101,13.5),1.2); wire((40,117.9,12),(28,99,10),1.4); wire((60,36.5,g(60,36)+5.0),(84,42,g(84,42)+4.6),.6)
# ------------------------------------------------------------------ bus stops
cur[0]='Stops'; prop('BusStopA',61.5,23.45,PI,on=.13); prop('BusStopB',151.35,118.5,PI/2,on=.13)
prop('LitterBin',57.7,23.8,2.,on=.13); prop('LitterBin',151.9,115.2,.3,on=.05,tilt=(1.35,0)); prop('SuitcaseA',61.0,24.1,.3,on=.13); prop('SuitcaseB',62.2,24.45,1.9,on=.24,tilt=(-1.5,0)); prop('SuitcaseB',152.3,117.6,1.2,on=.13); prop('SuitcaseA',152.7,120.0,.4,on=.24,tilt=(-1.52,0)); prop('SuitcaseA',153.3,121.4,2.2,on=.13)
prop('Wheelchair',153.0,122.9,2.4,on=.13); prop('Trashbag',151.7,122.1,1,on=.13)
# ------------------------------------------------------------------ cars
cur[0]='Cars'
def shade(x,y,w,l,a): o_=cur[0]; cur[0]='Marks'; drapeq('shade',x,y,w,l,a,.013,splat,5,5); cur[0]=o_
def carat(n,x,y,a,swap=None,s=(4.2,1.65,1.4),**k): prop(n,x,y,a,swap=swap,lay=True,**k); shade(x,y,s[0]*1.18,s[1]*1.35,a)
carat('CarSedanA',56,110.6,0.02); carat('CarSedanB',96,110.4,PI+.03); carat('CarHatch',33.0,70,1.57,s=(3.9,1.65,1.4)); carat('CarVan',118,31.8,.05,s=(4.4,1.65,1.95)); carat('CarCovered',155.3,70,0,s=(1.7,4.3,1.35)); carat('CarSedanB',140,31.6,3.1,{'car_b':'car_e'}); carat('CarBurntA',74,28.2,.5); carat('CarBurntB',159.4,103,1.3,s=(3.9,1.65,1.4)); carat('CarBurntA',126,84,1.5); carat('CarHatch',38.5,27.4,-.06,{'car_c':'car_d'},s=(3.9,1.65,1.4)); carat('CarSedanA',159.9,53,1.55,{'car_a':'car_c'})
prop('BusBurnt',171.6,29.4,1.45,on=-.02); shade(171.6,29.4,11.5,3.3,1.45)
# ------------------------------------------------------------------ market on the strip beside the street
cur[0]='Market'; drape('pave',87,36.02,121.2,41.8,.12)
for i,(n,x,y,a) in enumerate((('StallA',90.2,39.3,.03),('StallB',94.3,39.6,-.06),('StallC',98.6,39.2,.02),('StallB',107.2,39.5,.05),('StallA',111.4,39.2,-.03),('StallC',117.4,39.4,.08))): prop(n,x,y,a,on=.12,swap={'awning_b':'awning_c'} if i==4 else {'awning_c':'awning_b'} if i==3 else None); solid([Matrix.Translation((x,y,g(x,y)+.12))@Matrix.Rotation(a,4,'Z')@Vector(v) for v in((-1.44,-1.14,1.90),(1.44,-1.14,1.90),(1.44,1.08,2.44),(-1.44,1.08,2.44),(-1.44,-1.14,2.08),(1.44,-1.14,2.08),(1.44,1.08,2.60),(-1.44,1.08,2.60))],BF)
for sx,sy,sa,n,u,v,q in((90.2,39.3,.03,'PlasticCrate',.7,1.1,.6),(111.4,39.2,-.03,'PlasticCrate',.7,1.1,.6),(94.3,39.6,-.06,'Trashbag',.9,1.0,1.),(107.2,39.5,.05,'Trashbag',.9,1.0,1.),(98.6,39.2,.02,'WoodCrate',.4,1.0,.4),(117.4,39.4,.08,'WoodCrate',.4,1.0,.4)): prop(n,sx+u*math.cos(sa)-v*math.sin(sa),sy+u*math.sin(sa)+v*math.cos(sa),sa+q,on=.12)
prop('StallB',103.2,39.0,.5,on=.35,tilt=(-.75,.12),hit='hull')
for n,x,y,a,o,t in(('WoodCrate',92.4,37.6,.4,.12,(0,0)),('WoodCrate',101.2,37.4,1.2,.12,(0,0)),('PlasticCrate',101.3,37.4,.2,.47,(0,0)),('PlasticCrate',105.2,37.5,.7,.24,(1.5,0)),('Trashbag',113.6,40.9,0,.12,(0,0)),('Trashbag',114.2,40.6,2,.12,(0,0)),('PlasticCrate',109.2,37.2,2.5,.12,(0,0)),('WoodCrate',115.1,37.8,-.3,.12,(0,0)),('Chair',96.4,37.7,.8,.12,(0,0)),('Chair',109.6,40.9,2.8,.35,(1.4,.2)),('LitterBin',88.2,37.0,0,.12,(0,0)),('Shelves',119.8,41.2,0,.12,(0,0)),('CashRegister',94.1,39.4,.2,.94,(0,0))): prop(n,x,y,a,on=o,tilt=t)
for x in R(88.2,121,2.35): prop('Bollard',x,36.35,0,on=.12,tilt=(dr.uniform(-.05,.05),dr.uniform(-.05,.05)) if dr.random()<.8 else (.4,.3))
prop('Kiosk',84.6,38.4,2.4,on=-.03,s=.92); cyl_=[(84.6+1.0*math.cos(i*PI/4),38.4+1.0*math.sin(i*PI/4)) for i in range(8)]; solid([(a,b,g(84.6,38.4)-.5) for a,b in cyl_]+[(a,b,g(84.6,38.4)+3) for a,b in cyl_],[tuple(range(8))[::-1],tuple(range(8,16))]+[(i,(i+1)%8,8+(i+1)%8,8+i) for i in range(8)])
prop('Kiosk',149.3,38.6,.6,on=0,s=.92,tilt=(.03,-.02)); cyl_=[(149.3+1.0*math.cos(i*PI/4),38.6+1.0*math.sin(i*PI/4)) for i in range(8)]; solid([(a,b,g(149.3,38.6)-.5) for a,b in cyl_]+[(a,b,g(149.3,38.6)+3) for a,b in cyl_],[tuple(range(8))[::-1],tuple(range(8,16))]+[(i,(i+1)%8,8+(i+1)%8,8+i) for i in range(8)])
prop('TrafficLight',152.9,33.5,PI,on=.13); prop('TrafficLight',162.0,25.6,.1,on=.13); prop('Hydrant',147.3,35.5,0,on=.13); prop('Hydrant',47.5,112.6,0,on=.13)
# ------------------------------------------------------------------ playground, benches, the yard's litter
cur[0]='Play'; SLIDE=[]
def prism(x,y,z,P,w,t=0.):
    """a solid with the outline P (along x and up) and the width w"""
    n=len(P); solid([(x+u,y+e*w/2,z+v) for e in(-1,1) for u,v in P],[tuple(range(n)),tuple(range(n,2*n))[::-1]]+[((i+1)%n,i,n+i,n+(i+1)%n) for i in range(n)])
def swings(x,y,z):
    """the two frames are closed to a body: legs that lean together, with a bar across"""
    for u in(-2.,2.): solid([(x+u+o,y+v,z+h) for o in(-.045,.045) for v,h in((-1.0,-.1),(1.0,-.1),(.08,2.34),(-.08,2.34))],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
    solid([(x+a_,y+b_,z+c_) for c_ in(2.24,2.36) for a_,b_ in((-2.1,-.05),(2.1,-.05),(2.1,.05),(-2.1,.05))],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
def slide(x,y,z):
    """closed right down to the ground, so nobody ends up under it: ladder, tower, chute. Up it goes only with the ladder (Slide.cs)."""
    T_=[(-.12,1.95),(.35,1.72),(2.6,.42),(3.05,.30),(3.52,.30)]; prism(x,y,z,[(-1.90,-.4),(-1.04,-.4),(-1.04,1.95),(-1.90,.0)],.70); prism(x,y,z,[(-1.04,-.4),(-.12,-.4),(-.12,1.95),(-1.04,1.95)],.70); prism(x,y,z,[(-.12,-.4),(3.52,-.4)]+T_[::-1],.66)
    for u in(-1.0,-.15):
        for v in(-.32,.32): box(None,x+u-.03,y+v-.03,z+1.9,x+u+.03,y+v+.03,z+2.78,True)
    SLIDE.append([[x-2.25,y,g(x-2.25,y)],[x-1.45,y,z+.95],[x-1.0,y,z+1.97],[x-.45,y,z+1.95]]+[[x+u,y,z+v+.01] for u,v in T_]+[[x+4.1,y,g(x+4.1,y)]])
prop('Swings',67.6,72,0,on=-.04); swings(67.6,72,g(67.6,72)-.04); prop('SwingSeat',66.6,72,0,z=g(67.6,72)-.04+2.30); prop('Slide',79.0,80.35,0,z=g(79,80)); slide(79.0,80.35,g(79,80)); prop('Climber',82.6,70.2,.2,on=-.05); prop('Carousel',72.4,79.4,.6,on=-.06); prop('Seesaw',63.4,76.6,.35,on=-.02); prop('Rocker',75.6,70.4,2.2,on=-.02); prop('Rocker',77.4,71.6,.7,on=-.05,tilt=(.35,.1)); prop('Sandbox',63.5,83.5,0,on=-.04)
for x,y,a in((56,115.6,0),(58.0,115.6,0),(64,115.6,.03),(77,115.6,0),(79.0,115.65,-.05),(95,115.6,0),(72,89.5,PI),(74.0,89.55,PI+.1),(82,64.5,0),(84.0,64.45,0),(66.5,64.6,.15)): prop('ParkBench',x,y,a+(0 if y>112 or y<66 else 0),on=.13 if y>112 else 0)
prop('ParkBench',59.6,64.9,.8,on=.24,tilt=(1.5,0)); prop('Chair',70.6,90.2,.5); prop('Chair',100.4,104.6,2.4); prop('Sofa',119.6,104.0,-.6,on=-.02); prop('Television',120.9,102.8,-1.2); prop('Trashbag',122.1,103.2,0); prop('Trashbag',122.6,104.0,1.2); prop('Trashbag',121.7,104.8,2.2); prop('Trashbag',123.0,102.2,3.); prop('Trashbag',128.6,104.6,.4); prop('SuitcaseA',118.4,102.8,.8,on=.11,tilt=(-1.5,0)); prop('Tyre',121.2,101.3,.3,on=.09,tilt=(1.57,0),z=g(121,101))
for x,y,a in((66.2,48.9,.1),(66.0,49.5,1.),(82.2,49.8,.4)): prop('Tyre',x,y,a,z=g(x,y),on=.09,tilt=(1.57,0))
prop('Tyre',61.7,48.35,0,tilt=(-.18,0)); prop('Rim',63.0,49.6,.5,on=.08,tilt=(1.57,0)); prop('WoodCrate',57.0,48.6,.1); prop('PlasticCrate',47.4,48.7,.4); prop('Planter',68.0,115.0,0,on=.13); prop('Planter',73.9,115.1,.06,on=.13); prop('Planter',55.0,115.4,1.6,on=.13); prop('Wheelchair',163.0,89.0,1.1,on=.13)
prop('Aircon',85.4,117.75,0,z=5.9); prop('Aircon',145.95,71.5,PI/2,z=1.2); prop('Aircon',146.0,90,PI/2,z=6.2); prop('Aircon',28.15,97.2,PI/2,z=5.)
for n_,x,y in(('SuitcaseB',164.2,128.6),('SuitcaseA',162.9,128.2),('SuitcaseA',162.1,127.0),('SuitcaseB',163.0,133.8)): prop(n_,x,y,dr.random()*6,on=.10,tilt=(-1.5 if dr.random()<.6 else 0,0))
# ------------------------------------------------------------------ in the shop
cur[0]='Shop'; Zs=-7.3
for i in range(5):
    if i!=3: prop('Shelves',133.8+i*1.7,55.47,0,z=Zs,s=(1.4,1.,.95))
prop('Shelves',142.1,54.4,.5,z=Zs+.28,s=(1.4,1.,.95),tilt=(1.45,0)); prop('Shelves',135.2,49.9,.3,z=Zs+.30,s=(1.4,1.,.95),tilt=(1.42,0)); prop('CashRegister',134.4,52.45,PI+.2,z=Zs+1.0); prop('CashRegister',138.0,50.8,.9,z=Zs+.25,tilt=(1.5,.2))
for n,x,y,a in(('WoodCrate',146.6,46.4,.2),('WoodCrate',146.5,47.3,1.5),('PlasticCrate',146.6,48.2,.4),('PlasticCrate',139.3,47.6,1.),('PlasticCrate',141.2,49.4,2.2),('WoodCrate',145.8,51.6,.7),('Trashbag',147.0,54.8,0),('Trashbag',146.3,55.1,1),('Chair',133.6,53.8,2.6)): prop(n,x,y,a,z=Zs)
prop('PlasticCrate',146.55,48.15,.2,z=Zs+.25); prop('Chair',143.4,47.2,.9,z=Zs+.26,tilt=(1.45,0)); prop('Trashbag',144.6,46.2,.9,z=Zs)
cur[0]='Barriers'
for x,y,z_,a,t in SACKS: prop('Sack'+dr.choice('ABC'),x,y,a,z=z_,tilt=(t,dr.uniform(-.04,.04)))
# ------------------------------------------------------------------ barriers
cur[0]='Barriers'
for k in range(8): y=23.9+k*1.63; prop('BarrierA' if k%3 else 'BarrierB',5.2+dr.uniform(-.06,.06),y,PI/2+dr.uniform(-.05,.05),on=-.02 if 26<y<33 else .11); prop('BarrierB' if k%3 else 'BarrierA',175.6+dr.uniform(-.06,.06),y,PI/2+dr.uniform(-.05,.05),on=-.02 if 26<y<33 else .11)
for k in range(11): x=149.6+k*1.63; prop('BarrierA' if k%4 else 'BarrierB',x,146.4+dr.uniform(-.08,.08),dr.uniform(-.06,.06),on=-.02)
# ------------------------------------------------------------------ paper on the walls
cur[0]='Paper'
for q in(('p_evac',102.0,41.95,g(102,42)+1.55,'S',.62,.02),('p_ration',88.9,41.95,g(89,42)+1.62,'S',.60,-.03),('p_report',112.9,41.95,g(113,42)+1.55,'S',.60,.01),('p_big',109.2,41.95,g(109,42)+1.45,'S',.95,0.),('p_curfew',105.0,41.95,g(105,42)+1.5,'S',.58,.04),('p_missing1',103.0,41.95,g(103,42)+1.45,'S',.30,-.02),('p_missing3',103.4,41.95,g(103,42)+1.52,'S',.30,.05),
 ('p_water',72.75,117.8,1.65,'S',.42,.01),('p_missing2',69.55,117.8,1.55,'S',.24,-.03),('p_report',75.4,118,1.55,'S',.50,0.),('p_evac',122.0,64,g(122,64)+1.4,'E',.5,0.),('p_evac',176,100.6,1.4,'W',.62,.02),('p_report',176,99.6,1.4,'W',.60,-.02),('p_missing1',176,98.95,1.35,'W',.30,.03),('p_missing2',176,101.4,1.5,'W',.30,-.04),('p_missing3',176,101.8,1.35,'W',.30,.02),('p_curfew',133.93,66.5,-.75,'W',.55,.02),('p_theatre',133.93,93.6,1.2,'W',.55,-.01),('p_missing2',133.93,65.8,-.7,'W',.28,.03),
 ('p_curfew',28.07,90.5,.55,'E',.55,.01),('p_missing3',28.07,89.8,.5,'E',.28,-.04),('p_report',166.19,131.0,2.35,'W',.46,.01),('p_missing1',166.19,133.95,2.45,'W',.27,.02),('p_missing3',166.19,134.25,2.2,'W',.27,-.05),('p_big2',146.07,60.6,-.65,'E',.9,0.),('p_ration',147.99,54,-5.7,'E',.6,0.)): poster(*q[:6],tilt=q[6])
b=73.2                                                                                              # the board in the hall
for n_,y,z,w_,t_ in(('p_curfew',119.2,1.60,.30,.02),('p_missing1',119.62,1.52,.20,-.05),('p_water',119.98,1.62,.28,.01),('p_report',120.38,1.55,.30,-.02)): poster(n_,b-.118,y,z,'W',w_,t_)
for n_,x,y,z,f,w_ in(('s_linden',47.4,117.98,2.95,'S',1.5),('n_14',49.0,117.98,2.95,'S',.42),('n_14',66.6,117.8,2.7,'S',.42),('s_school',146.02,58.4,-.35,'E',1.5),('n_16',28.02,84,1.05,'E',.42),('n_12',133.98,91,1.65,'W',.42),('n_12',146.02,96,1.9,'E',.42),('s_market',90.2,41.96,g(90,42)+2.35,'S',1.4),('s_grocery',136.75,43.49,-7.3+4.05,'S',6.2),('s_pharmacy',146.02,65.2,.55,'E',4.3),('s_bakery',146.02,86.5,2.55,'E',3.8),('s_books',146.02,73.2,.55,'E',4.2),('s_mines',148.6,146.0,g(150,146)+1.0,'S',.9),('s_mines',89.9,22.18,g(90,23)+1.05,'N',.85)): poster(n_,x,y,z,f,w_,o=.05 if w_>1 else .035,board=.03)
for x,w_ in((63.0,0),(67.2,0)): prop('ShutterWindow',146.0,x,PI/2,z=-3.48+.72)
for x in(84.6,88.4): prop('ShutterWindow',146.0,x,PI/2,z=-1.74+.72)
prop('ShutterDoor',146.0,65.2,PI/2,z=-3.48+.35); prop('ShutterDoor',146.0,86.5,PI/2,z=-1.74+.35)
for _ in range(46):                          # loose sheets on the ground
    x,y=dr.choice(((dr.uniform(38,122),dr.uniform(104,114)),(dr.uniform(50,170),dr.uniform(24,36)),(dr.uniform(88,120),dr.uniform(36.5,41)),(dr.uniform(151,164),dr.uniform(105,140)))); c=UVS[dr.choice(('paper','paper','p_evac','p_ration','p_report'))]; w_=dr.uniform(.20,.30); h_=w_*c['size'][1]/c['size'][0]; a=dr.random()*6; co,si=math.cos(a),math.sin(a); on_=.13 if y<26 or 33<y<36 or 112<y<114 or 151<x<154 or 161<x<164 or (87<x<121 and 36<y<41.8) else 0; decal('posters',[(x+p*co-q*si,y+p*si+q*co,g(x+p*co-q*si,y+p*si+q*co)+on_+.012+dr.random()*.01) for p,q in((-w_/2,-h_/2),(w_/2,-h_/2),(w_/2,h_/2),(-w_/2,h_/2))],c['uv'])
# ------------------------------------------------------------------ what grows: weeds in the joints, dead grass, fallen branches
cur[0]='Weeds'
for _ in range(150):
    r=dr.random(); x,y,o_=(dr.uniform(20,172),dr.choice((22.95,36.1)),.10) if r<.35 else (dr.uniform(40,122),117.8,.12) if r<.5 else (dr.uniform(44,121),42.6,0) if r<.62 else (dr.choice((151.1,164.0)),dr.uniform(37,144),.10) if r<.8 else (dr.uniform(37,121),dr.uniform(55,106),0)
    if 68<x<74 and y>112: continue
    prop('Weed'+dr.choice('ABCDE'),x,y,dr.random()*6,s=dr.uniform(1.3,2.6),on=o_)
for x,y,n_ in((54,103,'A'),(65.2,102.4,'B'),(83.6,101,'C'),(110,102,'A'),(53,79,'B'),(97.8,59.2,'C'),(120.2,90.4,'A'),(44,99,'C'),(70,59.4,'B'),(92.4,66.8,'A'),(169.2,56,'A'),(171,82,'B'),(104.6,94,'B')): prop('Branch'+n_,x,y,dr.random()*6,s=1.25,on=.0)
for x,y in((57.8,75.1),(60.4,91),(87.8,91.2),(118,69),(41,103),(167.5,58),(169,101),(47,60.2),(115.2,57.4)): prop('Shrub',x,y,dr.random()*6,s=dr.uniform(1.8,2.9))
TUFTS=[]
for _ in range(4600):
    x,y=dr.uniform(36.5,121.5),dr.uniform(54.5,106.5)
    if dr.random()<.25: x,y=dr.choice(((dr.uniform(8,176),dr.uniform(36.4,41.6)),(dr.uniform(164.4,175.5),dr.uniform(37,121)),(dr.uniform(130.5,150),dr.uniform(36.5,43.6)),(dr.uniform(163,187),dr.uniform(119,130))))
    if kind(x,y)!='grass' or (86<x<122 and 36<y<42) or 131<x<149 and 43<y<57 or seg(x,y,(37,106),(60,86))<1.3 or seg(x,y,(76,107),(76,88))<1.3 or seg(x,y,(87,75),(121.5,62))<1.3 or seg(x,y,(60,70),(36.5,58))<1.3 or (165<x and 125<y<136): continue
    k=dr.random(); TUFTS.append((x,y,k,dr.uniform(.7,1.5)))
    for t in range(dr.randint(0,3)): TUFTS.append((x+dr.uniform(-.6,.6),y+dr.uniform(-.6,.6),k,dr.uniform(.5,1.2)))
print('props',len(PROPS),'tufts',len(TUFTS))
