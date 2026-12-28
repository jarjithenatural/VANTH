# Where everything stands. Read by district_blocks.py.
# ------------------------------------------------------------------ ground
def kind(x,y):
    if 26<=y<33 and x>-120: return 'asph'
    if 154<=x<161 and y>=33: return 'asph'
    if (28<=x<131 and 107<=y<112) or ((30<=x<36 or 122<=x<129) and 33<=y<107): return 'asph'
    if 60<=x<86 and 66<=y<88: return 'sand'
    if (44<=x<84 and 48<=y<54): return 'asph'
    if seg(x,y,*TR)<2.2 or any(math.hypot(x-a,y-b)<r*1.35 for a,b,r,_ in CR): return 'mud'
    return 'grass'
cur[0]='Ground_C'; NX,NY=(0,192),(20,150)
idx={}; V=[]
for y in range(NY[0],NY[1]+1):
    for x in range(NX[0],NX[1]+1): idx[x,y]=len(V); V.append((x,y,g(x,y)))
# shell holes get a fine net of their own: 25 cm, lumpy, with its edge exactly on the coarse net
HOLE=[(max(NX[0],int(a-r*1.75)),max(NY[0],int(b-r*1.75)),min(NX[1],int(a+r*1.75)+1),min(NY[1],int(b+r*1.75)+1)) for a,b,r,_ in CR]
add('ground',V,[(idx[x,y],idx[x+1,y],idx[x+1,y+1],idx[x,y+1]) for y in range(*NY) for x in range(*NX) if not(65<=x<69 and 118<=y<127) and not any(x0<=x<x1 and y0<=y<y1 for x0,y0,x1,y1 in HOLE)])
for (x0,y0,x1,y1),(a,b,r,d) in zip(HOLE,CR):
    nx,ny=(x1-x0)*4,(y1-y0)*4; V=[]
    for j in range(ny+1):
        for i in range(nx+1):
            x,y=x0+i/4,y0+j/4; fx,fy=x%1,y%1
            if j in(0,ny): z=g(int(x),y)*(1-fx)+(g(int(x)+1,y)*fx if fx else 0)
            elif i in(0,nx): z=g(x,int(y))*(1-fy)+(g(x,int(y)+1)*fy if fy else 0)
            else:
                q=math.hypot(x-a,y-b)/r; an=math.atan2(y-b,x-a); w=max(0,1-abs(q-.85)/.85); z=g(x,y)+w*(noise.noise(Vector((x*1.1,y*1.1,3)))*.20*d+noise.noise(Vector((x*3.1,y*3.1,7)))*.08)+.10*d*max(0,1-abs(q-1.12)/.3)*(1+noise.noise(Vector((an*2.2,b,1))))
            V.append((x,y,z))
    add('ground',V,[(j*(nx+1)+i,j*(nx+1)+i+1,(j+1)*(nx+1)+i+1,(j+1)*(nx+1)+i) for j in range(ny) for i in range(nx)])
cur[0]='Hill'
def grid(X,Y,off,mt,skip=None):
    V=[(x,y,g(x,y)+off(x,y)) for y in Y for x in X]; n=len(X); F={}
    for j in range(len(Y)-1):
        for i in range(n-1):
            c=((X[i]+X[i+1])/2,(Y[j]+Y[j+1])/2)
            if skip and skip(*c): continue
            F.setdefault(mt(*c),[]).append((j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i))
    for m,q in F.items(): add(m,V,q)
R=lambda a,b,s:[a+i*s for i in range(int((b-a)/s)+1)]
inn=lambda x,y:NX[0]+4<x<NX[1]-4 and NY[0]+4<y<NY[1]-4
grid(R(-120,340,4),R(-100,240,4),lambda x,y:-.3 if NX[0]-3<x<NX[1]+3 and NY[0]-3<y<NY[1]+3 else 0,lambda x,y:'ground',inn)
grid(R(-120,0,2),[26,29.5,33],lambda x,y:.12,lambda x,y:'ground'); grid(R(192,330,2),[26,29.5,33],lambda x,y:.12,lambda x,y:'ground'); grid([154,157.5,161],R(150,236,2),lambda x,y:.12,lambda x,y:'ground')
grid(R(-3600,3900,75),R(-5000,-25,75),lambda x,y:-3 if y>-150 and -200<x<400 else -.6,lambda x,y:'far_ground',lambda x,y:-90<x<310 and y>-70)
grid(R(-3600,3900,75),R(200,950,50),lambda x,y:-2.,lambda x,y:'far_ground'); grid(R(-3600,-100,50),R(-100,250,50),lambda x,y:-2.5-max(0,-x-150)*.08,lambda x,y:'far_ground'); grid(R(300,3900,50),R(-100,250,50),lambda x,y:-2.5-max(0,x-330)*.08,lambda x,y:'far_ground')
# ------------------------------------------------------------------ pavements, paths
cur[0]='Pave'
for r in [(0,33,30,36),(36,33,122,36),(129,33,154,36),(161,33,176,36),(0,23,176,26),(151,36,154,146),(161,36,164,146),(28,112,130,114),(40,114,122,118)]: drape('pave',*r,.13)
for a,b in [((37,106),(60,86)),((76,107),(76,88)),((87,75),(121.5,62)),((60,70),(36.5,58)),((46,114),(46,118)),((165,126),(171,132.5))]: strip('path',a,b,2.2,.05)
for k in range(24): x=rnd.uniform(5,172); y=rnd.choice((rnd.uniform(23.6,25.6),rnd.uniform(33.5,35.6))); obox('pave',(x,y,g(x,y)+.15),(rnd.choice((.3,.3,.3,.6)),.3,.06),(rnd.uniform(-.08,.08),rnd.uniform(-.08,.08),rnd.random()*3))
# ------------------------------------------------------------------ the parapet: from here the city lies below
cur[0]='Parapet'
for i in range(43):
    x=4+i*4; hole=x in(88,92); z=g(x+2,24.4); box('plinth',x,22.2,z-2.5,x+4,22.75,z+(.62 if not hole else .15),not hole)
    if hole: rubble(x+2,21.6,1.6,.7,14,.7,('stone',),False); fence('wood',(x,22.5),(x+4,22.5),1.35,2,False); continue
    box('plinth',x-.18,22.1,z-.2,x+.18,22.85,z+1.42); [cyl('met',(x+.18,22.47,z+h),(x+3.82,22.47,z+h),.028,n=6) for h in(.85,1.1,1.36)]; box(None,x,22.25,z,x+4,22.7,z+3.2,True)
# ------------------------------------------------------------------ blocks around the yard
house('H14',40,118,122,130,5,'brick',0,'S',hall=True,burnt=(('S',62,4,5,.6),('S',10.3,2,2.4,1.2)),gone=(20,21,22))
house('H16',16,75.5,28,100,5,'render',-1.7*UP,'E',war=.3,burnt=(('E',4,3,6,2.1),('W',5,3,5,2)),blind='S',ends='gh',gone=(0,1,2))
ruin('H16_Ruin',16,51,28,75.45,-1.9*UP,5,[0,1,1,2,4,4,5,5],[1,2,3,3,3,5,5,5])
house('H12_S',134,56,146,79,5,'rose',-2.4*UP,'W',war=.22,burnt=(('W',12,3,2.2,.9),('E',6,1,3,1.2)),blind='N'); house('H12_N',134,79.05,146,102,5,'rose',-1.2*UP,'W',war=.22,blind='S')
cur[0]='H12_S'
for y,z,s in((68,6.3,1.5),(71,7.3,.8)): obox('dark',(133.93,y,z),(.1,s*1.3,s*1.1),(.4,0,0)); obox('dark',(133.92,y+.2,z+.1),(.1,s,s*1.5),(.9,0,0)); [obox('rose',(133.6,y+rnd.uniform(-s,s),z+rnd.uniform(-s,s)*.8),(rnd.uniform(.1,.5),.4,.3),(rnd.random()*3,rnd.random()*3,0)) for _ in range(6)]
rubble(131.8,69,2.0,2.8,40,.7)
# school, its middle fallen in
house('School_S',176,62,190,84,3,'school',-3.*UP,'W',war=.35,blind='N',ends='hg'); ruin('School_Ruin',176,84.05,190,97.95,-1.6*UP,3,[3,2,1,1,2],[3,1,0,1,3],style='school'); house('School_N',176,98,190,118,3,'school',-.4*UP,'W',war=.35,burnt=(('W',4,2,5,1.1),),blind='S',ends='gh',gone=(0,1))
# ------------------------------------------------------------------ No. 14, entrance 2: hall and stairs
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_hall.py'),encoding='utf-8').read())
# ------------------------------------------------------------------ garages, transformer, grocery, shelter
cur[0]='Garages'; zb=-4.85*UP
for i in range(10):
    x=44+i*4
    if i==6:
        box('brick',x,42,zb-3,x+4,42.25,zb+2.7,True); box('brick',x,42,zb-3,x+.12,48,zb+2.7,True); box('brick',x+3.88,42,zb-3,x+4,48,zb+2.7,True); box('in_mud',x,42,zb-3,x+4,48.1,zb+.03,True); box('in_brick',x+.12,42.25,zb,x+3.88,42.28,zb+2.7); box('in_brick',x+.12,42.28,zb,x+.15,47.98,zb+2.7); box('in_brick',x+3.85,42.28,zb,x+3.88,47.98,zb+2.7); box('in_ceil',x+.12,42.25,zb+2.66,x+3.88,47.9,zb+2.7); box('brick',x,47.9,zb+2.35,x+4,48,zb+2.7); obox('green',(x+.35,48.9,zb+1.2),(.05,1.7,2.25),(0,0,.25),True); obox('green',(x+4.3,48.7,zb+1.2),(.05,1.6,2.25),(0,0,-.55),True)
        box('wood',x+2.6,42.4,zb+.8,x+3.8,45.4,zb+.86,True); [box('wood',x+u,v,zb,x+u+.08,v+.08,zb+.8) for u in(2.65,3.7) for v in(42.5,45.2)]; box('met',x+2.8,43,zb+.86,x+3.2,43.5,zb+1.15); box('rust',x+.2,42.3,zb,x+.7,42.9,zb+1.3); [cyl('dark',(x+3.2,47.0,zb+j*.18),(x+3.2,47.0,zb+j*.18+.17),.32,n=12) for j in range(3)]; box(None,x+2.9,46.7,zb,x+3.5,47.3,zb+.55,True); box(None,x+.2,42.3,zb,x+.7,42.9,zb+1.3,True)
    else: box('brick',x,42,zb-3,x+4,48,zb+2.7,True); box(['met','rust','green','met','green','rust','','green','met','rust'][i],x+.5,48,zb+.05,x+3.5,48.05,zb+2.3); box('seam',x+1.98,48.05,zb+.05,x+2.02,48.07,zb+2.3)
    if i!=8: box('seam',x-.1,41.8-.008*(i%2),zb+2.7-.006*(i%2),x+4.1,48.4+.008*(i%2),zb+2.86+.012*(i%2))
rubble(78,45,2.2,2.6,30,.8,('brick',),False,zb+2.6); text('paintw','WE ARE STILL HERE',(56.0,48.075,zb+1.25),.62,'N')
cur[0]='Yard'; z=g(115,63); box('brick',112,60,z-3,118,66,z+4.2,True); box('seam',111.7,59.7,z+4.2,118.3,66.3,z+4.4); box('door',111.94,62,z+.1,112,64,z+2.2); sign('yel','ink','DANGER\nHIGH VOLTAGE',(111.93,63,z+1.6),.15,'W',1.15,.5)
cur[0]='Shop'; z=-7.3; box('in_tile',132,45,z-3,148,56,z,True); box('plaster',132,45,z,132.25,56,z+3.4,True); box('plaster',147.75,45,z,148,56,z+3.4,True); box('plaster',132,55.75,z,148,56,z+3.4,True); box('in_wall',141.9,45.2,z,142.1,55.8,z+3.3,True); box('in_wall',132.25,45.25,z,132.28,55.75,z+3.3); box('in_wall',147.72,45.25,z,147.75,55.75,z+3.3); box('in_wall',132.25,55.72,z,147.75,55.75,z+3.3)
for x0,x1,z0,z1 in((132,132.8,0,3.4),(132.8,136,0,.75),(136,136.4,0,3.4),(136.4,139,0,.75),(139,139.4,0,3.4),(140.8,141.4,0,3.4),(141.4,147.4,0,.75),(147.4,148,0,3.4),(132.8,147.4,2.6,3.4)): box('plaster',x0,45,z+z0,x1,45.25,z+z1,True)
for x0,x1 in((132.8,136),(136.4,139),(141.4,144.4),(144.4,147.4)): box('frame',x0,45.08,z+2.55,x1,45.16,z+2.62); box(None,x0,45,z+.7,x1,45.2,z+2.6,True); add('glass',[(x0,45.12,z+.75),(x1,45.12,z+.75),(x1,45.12,z+.75+rnd.uniform(.2,1.7)),((x0+x1)/2,45.12,z+.9+rnd.uniform(0,.5)),(x0,45.12,z+.75+rnd.uniform(.3,1.8))],[(0,1,2,3,4),(4,3,2,1,0)])
box('board',141.4,44.95,z+.75,147.4,45.0,z+2.6); box('seam',131.6,43.6,z+3.4,148.4,56.2,z+3.62); box('in_ceil',132.25,45.25,z+3.3,147.75,55.75,z+3.4); box('wood',133.5,43.5,z+3.62,140,43.56,z+4.5)
solid([(138.6,42.6,z-.35),(141.6,42.6,z-.35),(141.6,45.3,z),(138.6,45.3,z),(138.6,42.6,z-2),(141.6,42.6,z-2),(141.6,45.3,z-2),(138.6,45.3,z-2)],[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(3,7,4,0)]); add('pave',[(139,43.4,z-.12),(141.2,43.4,z-.12),(141.2,45.2,z+.005),(139,45.2,z+.005),(139,43.4,z-.6),(141.2,43.4,z-.6),(139,45.2,z-.6),(141.2,45.2,z-.6)],[(0,1,2,3),(0,4,5,1),(0,3,6,4),(1,5,7,2)])
box('in_wood',133.2,52.2,z,140.2,52.8,z+1.0,True); 
[obox(rnd.choice(('red','yel','wood','paper')),(rnd.uniform(133,141),rnd.uniform(46,51.5),z+.06),(rnd.uniform(.1,.35),rnd.uniform(.1,.3),.1),(0,0,rnd.random()*3)) for _ in range(22)]
cur[0]='Shelter'; z=1.05; box('plinth',166.4,130.6,z-2,168.2,131.35,z+2.9,True); box('plinth',166.4,133.65,z-2,168.2,134.4,z+2.9,True); box('plinth',166.2,130.4,z+2.3,171.5,134.6,z+2.95,True); box('plinth',168.2,130.6,z-2,171.5,134.4,z+2.3,True); box('in_door',168.1,131.45,z+.05,168.2,133.55,z+2.2); [box('met',168.04,131.5,z+h,168.12,133.5,z+h+.06) for h in(.4,1.1,1.8)]; cyl('met',(168.0,132.5,z+1.2),(168.12,132.5,z+1.2),.16,n=12); box('pave',164.5,131.4,z-1,168.2,133.6,z+.04,True)
sign('yel','ink','CIVIL DEFENCE SHELTER',(166.19,132.5,z+2.62),.24,'W',3.6,.42); cyl('plinth',(178,133,g(178,133)-.4),(178,133,g(178,133)+1.2),.6,.6,10); box('seam',177.2,132.2,g(178,133)+1.2,178.8,133.8,g(178,133)+1.36,True); box(None,177.45,132.45,g(178,133)-.5,178.55,133.55,g(178,133)+1.3,True)
SACKS=[]
def bags(x0,y0,x1,y1,rows):
    L=math.dist((x0,y0),(x1,y1)); n=int(L/.53); an=math.atan2(y1-y0,x1-x0); rows=round(rows*1.36)
    for r_ in range(rows):
        for i in range(n+(r_%2==0)): t=(i+(.5 if r_%2 else 0)+.02)/n; X=x0+(x1-x0)*t; Y=y0+(y1-y0)*t; SACKS.append((X+rnd.uniform(-.02,.02),Y+rnd.uniform(-.03,.03),g(X,Y)+r_*.143-.02,an+rnd.uniform(-.12,.12)+(3.14 if rnd.random()<.5 else 0),rnd.uniform(-.05,.05)))
    obox(None,((x0+x1)/2,(y0+y1)/2,g((x0+x1)/2,(y0+y1)/2)+rows*.0735),(L+.3,.4,rows*.147+.05),(0,0,an),True)
bags(163.6,129.6,166.2,129.6,6); bags(163.6,135.2,166.2,135.2,6); bags(163.6,129.7,163.6,131.0,5)
# ------------------------------------------------------------------ yard: playground, laundry, benches
cur[0]='Yard'; P=lambda x,y,h:(x,y,g(x,y)+h)
for x in(100,105.5,111):
    for y in(78,89): cyl('met',P(x,y,-.2),P(x,y,2.2),.05); cyl('met',P(x-.8,y,2.2),P(x+.8,y,2.2),.035); box(None,x-.07,y-.07,g(x,y)-.5,x+.07,y+.07,g(x,y)+2.25,True)
    for o in(-.6,0,.6): cyl('white',P(x+o,78,2.2),P(x+o,89,2.12),.008,n=3)
SWAY={}                                     # washing that was never taken in: hangs over the line, moved by the wind in its shader
for i_,(x,y,w_,h_,m,sd) in enumerate(((104.9,80.5,1.5,1.18,'laundry',1),(105.5,83.6,1.1,.86,'laundry2',2),(110.4,85,1.7,1.24,'laundry',3))):
    cur[0]='Sway_%d'%i_; r5=random.Random(sd); lz=lambda v:g(x,78)+2.2+(g(x,89)+2.12-g(x,78)-2.2)*(v-78)/11; ph=[r5.uniform(0,6.28) for _ in range(4)]; NU,NV=26,18; V=[]
    for j in range(NV+1):
        t=j/NV*(h_+.30)-.30                 # metres down the front; what is negative lies behind the line
        for i in range(NU+1):
            u=i/NU; d=abs(t); s_=1 if t>=0 else -1; pin=min(abs(u-.03),abs(u-.5),abs(u-.97)); sag=.035*math.sin(min(1,pin/.22)*math.pi/2); f_=(.030*math.sin(u*17+ph[0])+.020*math.sin(u*31+ph[1]+d*1.3)+.012*math.sin(u*9+ph[2]-d*2.1))*min(1,d*2.2+.15); V.append((x+s_*(.011+.022*min(1,d*5))+f_,y+w_*u+.02*math.sin(d*2.4+ph[3])*d,lz(y+w_*u)+.012-sag*(1 if d<.02 else 1)-d*(1-.02*math.sin(u*8+ph[1]))))
    add(m,V,[(j*(NU+1)+i,j*(NU+1)+i+1,(j+1)*(NU+1)+i+1,(j+1)*(NU+1)+i) for j in range(NV) for i in range(NU)],None); SWAY[cur[0]]=(x,y+w_/2,lz(y+w_/2)); cur[0]='Yard'
    for u in(.03,.5,.97): obox('wood',(x,y+w_*u,lz(y+w_*u)-.012),(.022,.012,.075),(.06*(u-.5),0,0))
for x in(94,97): cyl('rust',P(x,68,-.1),P(x,68,2.3),.05); box(None,x-.06,67.94,g(x,68)-.5,x+.06,68.06,g(x,68)+2.35,True)
for h in(1.4,2.3): cyl('rust',P(94,68,h),P(97,68,h),.045); box(None,94,67.94,g(95.5,68)+h-.1,97,68.06,g(95.5,68)+h+.1,True)
for i in range(3): z=g(125,103); obox('green',(124+i*1.6,103+(.5 if i==1 else 0),z+.75),(1.3,1.0,1.2),(0,0 if i<2 else .12,.1*i),True)
for x0,x1 in((41,49),(52,68),(74,89),(94,110),(114,121)): [cyl('met',P(x,114.6,0),P(x,114.6,.62),.015,n=4) for x in R(x0,x1,1.0)]; cyl('met',P(x0,114.6,.6),P(x1,114.6,.6),.015,n=4); cyl('met',P(x0,114.6,.35),P(x1,114.6,.35),.012,n=4); obox(None,((x0+x1)/2,114.6,(g(x0,114.6)+g(x1,114.6))/2+.12),(x1-x0+.06,.09,1.02),(0,-math.atan2(g(x1,114.6)-g(x0,114.6),x1-x0),0),True)
# ------------------------------------------------------------------ cars, the bus, what the war left
cur[0]='Barriers'
def hog(x,y): z=g(x,y)+.62; [obox('rust',(x,y,z),(1.9,.13,.13),r,True) for r in((.0,.78,.3),(.0,-.78,.3+2.1),(.0,.78,.3+4.2))]; obox(None,(x,y,z),(.8,.8,1.1),(0,0,0),True)
[hog(*p) for p in((9,28),(10.5,31),(8.6,25),(163.0,143),(157.5,142.5),(152.8,143.4))]
for k in range(5): y=23.6+k*2.6; obox(None,(5.2,y+1.0,g(5,y)+.45),(1.0,2.3,.95),(0,0,rnd.uniform(-.06,.06)),True); obox(None,(175.6,y+1.0,g(175,y)+.45),(1.0,2.3,.95),(0,0,rnd.uniform(-.06,.06)),True)
box(None,3.4,22,-13,4.4,36.5,0,True); box(None,176,22,-13,177,62,2,True); box(None,188.4,117.5,-3,189.2,147.2,9,True); bags(6.8,26.2,6.8,30.2,5)
[obox(None,(149.4+i*2.8,146.4,g(150,146)+.45),(2.5,.9,.95),(0,0,rnd.uniform(-.05,.05)),True) for i in range(6)]; box(None,148,146.5,-4,190,147.2,7,True)
sign('white','ink','ROAD CLOSED',(157.5,145.9,g(157,146)+1.5),.42,'S',3.2,.7); sign('white','ink','ROAD CLOSED',(5.75,29.5,g(6,29)+1.45),.42,'E',3.2,.7); box(None,155.9,145.88,g(157,146)+1.1,159.1,146.0,g(157,146)+1.9,True); box(None,5.6,27.9,g(6,29)+1.05,5.78,31.1,g(6,29)+1.85,True)
for a_,b_,m,h,s in[((122.3,117.9),(122.3,112),'met',2.0,False),((122.3,112),(133.9,102.6),'met',2.0,False),((137,111.2),(148,103.5),'met',2.0,False),((122,118.2),(148,118.2),'plinth',2.2,True),((148,118),(148,146),'plinth',2.2,True),((28,112),(28,118),'green',2.3,True),((28,118),(40,118),'green',2.3,True),((4,36.2),(16,51),'plinth',2.2,True),((28,100),(28,107),'plinth',2.2,True),((36.2,42),(44,42),'plinth',2.2,True),((84,42),(121.8,42),'plinth',2.2,True),((165,36.2),(165,122),'green',1.7,True),((165,136.2),(165,146),'green',1.7,True),((176,36.2),(176,62),'green',2.2,True),((176,118.2),(188.2,118.2),'plinth',2.2,True),((188.2,118.2),(188.2,146),'plinth',2.2,True),((129.3,45),(132,45),'plinth',2.2,True)]: fence(m,a_,b_,h,2.75,s)
box(None,28,106,-3,28.6,112.5,4,True); box(None,146,102,-3,146.4,103.5,4,True)
post=lambda x,y:box(None,x-.06,y-.06,g(x,y)-.5,x+.06,y+.06,g(x,y)+2.7,True)
sign('yel','ink','SHELTER  >',(150.6,40,g(150,40)+2.2),.36,'S',2.3,.6); cyl('met',P(150.6,40.1,-.2),P(150.6,40.1,2.6),.04); post(150.6,40.1); sign('yel','ink','SHELTER  -  SCHOOL STREET',(128,107.4,g(128,107)+1.7),.26,'S',4.4,.5); [(cyl('met',P(x,107.5,-.2),P(x,107.5,2.0),.04),post(x,107.5)) for x in(126,130)]; box(None,125.8,107.38,g(128,107)+1.4,130.2,107.56,g(128,107)+2.0,True); sign('yel','ink','<  SHELTER',(130.4,37.2,g(130,37)+2.3),.34,'S',2.3,.6); cyl('met',P(130.4,37.3,-.2),P(130.4,37.3,2.7),.04); post(130.4,37.3)
sign('balc2','white','ENTRANCE 2     FLATS 21 - 40',(70.9,115.88,2.835),.12,'S',2.4,.16)
cur[0]='Rubble'; rubble(29.5,58,2.5,4.5,50,.9); rubble(98,28,3.8,3.2,34,.45,('mortar',),True); rubble(157.5,84,3.4,3.2,30,.45,('mortar',),True); rubble(52,83,3,3,16,.4,('mortar',),True); rubble(174.6,91,2.4,4.6,60,.9); rubble(128,109.4,3.4,2.6,34,.6,('mortar',)); rubble(90.5,24,2.6,1.4,18,.5,('stone',),True)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_dress.py'),encoding='utf-8').read())
# ------------------------------------------------------------------ victims: five in all, most of them off the direct way
cur[0]='Victims'; Z=-4.85*UP+.03
prop('VictimSit',70.1,42.95,1.45,z=Z)                                                                 # inside the open garage
prop('VictimProne',163.6,137.1,2.5,lay=True); prop('VictimBurnt',25.2,60.8,2.6,z=g(29,60)+1.05)            # before the shelter door; in the ruin of No. 16
prop('VictimSide',111.0,96.4,-.6,lay=True); prop('VictimSheet',131.5,83.7,.1,lay=True)                      # in the shell hole behind the laundry; under a sheet by No. 12
cur[0]='Blood'; stain(70.2,43.5,.55,z=Z+.005); stain(110.7,96.6,.45); stain(163.9,136.9,.6); [stain(x_,y_,.14+.05*(i%2),st=.8,drops=2,z=(g(x_,y_) if x_<164.4 else 1.09)) for i,(x_,y_) in enumerate(((163.2,135.9),(162.9,134.9),(163.4,133.9),(164.3,133.2),(165.6,132.9),(166.9,132.8)))]
0 and add('blood',[(168.02,132.9+a_,2.3+b_) for a_,b_ in((-.05,.18),(.06,.2),(.09,.02),(.04,-.55),(-.02,-.62),(-.08,-.05))],[(5,4,3,2,1,0)]); stain(137.6,42.9,.3,st=1.6,z=None); 0 and add('blood',[(66.7+a_,126.075,4.6+b_) for a_,b_ in((-.06,.16),(.05,.18),(.08,0),(.03,-.5),(-.03,-.45),(-.07,0))],[(0,5,4,3,2,1)])
# ------------------------------------------------------------------ around: buildings nobody can reach
house('D1',44,160,126,172,5,'render',5.5,'S',war=.3,burnt=(('S',58,3,8,1.6),),gone=(18,19,20,21)); house('D2',-34,46,-22,96,5,'brick',-7,'E',war=.3); house('D4',-30,142,8,155,7,'tower',1.5,'S',war=.3)
house('D3',168,166,188,179,7,'tower',4,'S',war=.3); house('D3b',188.05,166,206,179,5,'rose',4,'S',war=.4); ruin('D3_Ruin',188.1,166.05,205.95,178.95,4+5*SH+.93,3,[3,3,2,1,0,0],[3,3,2,2,1,0],'x',False,False,False,0,style='rose')
house('D9',220,44,232,104,5,'render',-7.5,'W',war=.3); house('D5',124,164,160,176,5,'brick',5,'S',war=.3)
house('L1',26,-52,70,-39,5,'render',-41,'N',False); house('L2',92,-72,170,-60,5,'brick',-51,'N',False); house('L3',-52,-58,10,-46,5,'brick',-47,'N',False); ruin('L4',112,-34,150,-22,-33,5,[5,4,2,1,0,1,3,5,5,4],[5,5,3,1,1,2,3,5,5,5],'x',False,False,True,style='brick'); house('L5',186,-60,230,-47,6,'rose',-49,'N',False)
cur[0]='Tower'; x0,y0,z=206,-26,-28              # a tower that was never finished
for s in range(13): box('slab',x0,y0,z+s*3,x0+20,y0+18,z+s*3+.25)
[cyl('slab',(x0+1+i*6,y0+1+j*8,z-6),(x0+1+i*6,y0+1+j*8,z+36+(3 if (i+j)%2 else 1)),.35,n=4) for i in range(4) for j in range(3)]; box('panel',x0+7,y0+6,z-6,x0+13,y0+12,z+41); [box('panel',x0+i*5,y0-.1,z+s*3+.25,x0+i*5+5,y0+.1,z+s*3+3) for s in range(5) for i in range(4) if rnd.random()<.6]
M_=(x0-8,y0+8); [cyl('yel2',(M_[0]+a_,M_[1]+b_,z-6),(M_[0]+a_,M_[1]+b_,z+52),.09,n=4) for a_ in(-.8,.8) for b_ in(-.8,.8)]; [cyl('yel2',(M_[0]-.8,M_[1]+s,z+i*2),(M_[0]+.8,M_[1]+s,z+i*2+2),.05,n=3) for i in range(26) for s in(-.8,.8)]; cyl('yel2',(M_[0]-14,M_[1]-6,z+51),(M_[0]+34,M_[1]+15,z+53),.3,n=4); cyl('yel2',(M_[0]-14,M_[1]-6,z+51),(M_[0],M_[1],z+58),.08,n=3); cyl('yel2',(M_[0],M_[1],z+58),(M_[0]+24,M_[1]+10.5,z+52.6),.08,n=3); cyl('yel2',(M_[0],M_[1],z+52),(M_[0],M_[1],z+58),.3,n=4); box('pave',M_[0]-14,M_[1]-7,z+48,M_[0]-11,M_[1]-4.5,z+51)
cur[0]='Boiler'; box('brick',218,126,-9,238,140,4); cyl('brick',(232,146,-9),(232,146,42),2.2,1.4,14,False); cyl('dark',(232,146,42),(232,146,42.2),1.4,n=14)
# ------------------------------------------------------------------ the city in the valley
SMOKE=[(-640,-800,-93,330),(470,-930,-93,250),(1240,-1560,-93,430),(-1560,-1950,-60,460),(90,-2350,0,380),(-250,-470,-93,170),(820,-560,-93,140)]
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_city.py'),encoding='utf-8').read()) if len(ARG)<2 or ARG[1] in('all','city','blocks0') else None
# ------------------------------------------------------------------ trees: four shapes, placed in Unity
for i,(h,n) in enumerate(((11,5),(9.5,5),(8,4),(2.4,4))): tree('TREE_%d'%i,h,n)
cur[0]='TREE_4'; cyl('bark',(0,0,-.2),(.1,0,2.3),.19,.16,6,False); [cyl('wood',(.1+rnd.uniform(-.1,.1),rnd.uniform(-.1,.1),2.2),(.1+rnd.uniform(-.2,.2),rnd.uniform(-.2,.2),2.5+rnd.random()*.6),.05,.01,4) for _ in range(7)]; cyl('bark',(.5,.1,2.0),(3.9,1.0,.25),.15,.08,6); [cyl('bark',(2.4+i*.4,.6+i*.1,1.0-.2*i),(3.4+i*.5,.6+rnd.uniform(-1.4,1.4),.3+rnd.random()*.9),.05,.015,4,False) for i in range(5)]
T=[(52,105,0),(66,104,1),(82,104,0),(112,104,2),(41,97,1),(52,92,2),(41,76,0),(56,63.5,1),(69,59,0),(83,60,2),(98,57,1),(108,70,0),(91,66,2),(118,92,1),(119,80,0),(103,95,2),(85,93,0),(66,92.5,1),(48,70,4),(44,86,0),(46,57,1),(60,57,2),(74,56,0),(90,58,1),(118,56,2),(54,76,0),(93,93,1),(20,43,0),(10,38.2,1),(56,39,0),(90,39,1),(112,39,2),(168,48,0),(169,60,1),(171,78,2),(170,106,0),(168,116,1),(44,15,0),(60,12,1),(76,14,2),(20,14,0),(120,13,1),(150,14,0),(36,2,1),(74,-2,2),(100,-6,0),(8,4,2),(134,2,1),(170,6,0),(50,142,0),(70,146,1),(94,143,2),(112,147,0),(8,124,1),(-6,74,0),(-12,58,2),(200,76,1),(202,104,0),(30,150,2),(140,152,1),(168,150,0),(196,150,2),(150,128,0),(141,124,1)]
T+=[(74,97,0),(94,101,1),(60,97,2),(46,66,0),(114,74,1),(90,80,0),(97,72,2),(72,62,1),(106,62,0),(44,78,2),(119,101,0)]+[(x_+rnd.uniform(-.4,.4),65.2+rnd.uniform(-.3,.3),3) for x_ in range(60,87,2)]+[(x_+rnd.uniform(-.4,.4),88.9+rnd.uniform(-.3,.3),3) for x_ in list(range(60,74,2))+list(range(79,88,2))]
T=[(x,y,k,rnd.uniform(0,6.28),rnd.uniform(.85,1.15) if k!=3 else rnd.uniform(.45,.75)) for x,y,k in T]; T+=[(x+rnd.uniform(-.6,.6),116.6,3,rnd.uniform(0,6.28),rnd.uniform(.6,1.1)) for x in R(41.5,121,2.6) if min(abs(x-q) for q in(50.3,70.9,91.5,111.8))>2.6]
T+=[(rnd.uniform(-60,240),rnd.uniform(-30,17),rnd.choice((3,3,3,2)),rnd.uniform(0,6.28),rnd.uniform(.8,1.7)) for _ in range(90)]+[(rnd.uniform(-90,280),rnd.uniform(182,235),rnd.choice((0,1,2)),rnd.uniform(0,6.28),rnd.uniform(.8,1.3)) for _ in range(70)]+[(rnd.uniform(14,176),rnd.uniform(36.5,41.5),3,rnd.uniform(0,6.28),rnd.uniform(.5,1.)) for _ in range(26)]
T=[(x,y,5 if k==1 and i%2 else k,a,s) for i,(x,y,k,a,s) in enumerate(T)]
T=[t for t in T if not(85<t[0]<122 and 35.5<t[1]<42.2) and math.hypot(t[0]-84.6,t[1]-38.4)>2.2 and not(131<t[0]<150 and 42<t[1]<57)]
# ------------------------------------------------------------------ out
DATA=dict(trees=[[round(x,2),round(y,2),round(g(x,y)-.05,3),k,round(a,2),round(s,2)] for x,y,k,a,s in T],smoke=[[round(q,1) for q in s_] for s_ in SMOKE],lit=[[x,y,g(x,y)+4.55] for x,y,e in LAMPS if (x,y) in LIT],slide=[[[round(q,3) for q in p] for p in L] for L in SLIDE],locks=[[n,[round(q,3) for q in p],k] for n,p,k in LOCKS],points=dict(hall=[70.9,124.5,.9],yard=[76,103,g(76,103)],garage=[70,50.5,g(70,50.5)],lookout=[80,24.8,g(80,24.8)+.13],street=[125.5,40,g(125.5,40)],school=[152.6,52,g(152.6,52)+.13],shelter=[162.8,128,g(162.8,128)],ruin=[37.5,60,g(37.5,60)],floor2=[67,125,3.6],grocery=[137.5,47.5,-7.3]))
COL=dict(asph=(.085,.088,.092),pave=(.20,.20,.195),path=(.16,.155,.145),grass=(.085,.083,.052),mud=(.075,.064,.050),sand=(.16,.145,.115),far_ground=(.050,.053,.046),panel=(.30,.305,.30),panel2=(.33,.32,.29),brick=(.31,.295,.27),insul=(.34,.32,.26),plaster=(.32,.295,.235),new=(.3,.3,.3),plinth=(.17,.17,.165),seam=(.10,.10,.10),slab=(.24,.24,.235),glass=(.035,.042,.05),dark=(.018,.018,.02),soot=(.035,.033,.032),board=(.22,.18,.13),wood=(.20,.15,.10),frame=(.42,.42,.40),balc=(.26,.27,.27),balc2=(.13,.20,.23),balc3=(.30,.25,.17),bark=(.065,.058,.052),met=(.15,.18,.19),rust=(.17,.095,.06),burnt=(.075,.062,.055),red=(.26,.075,.055),yel=(.42,.32,.09),yel2=(.27,.21,.08),white=(.55,.55,.53),paintw=(.55,.55,.53),door=(.10,.12,.115),green=(.10,.165,.135),tape=(.45,.43,.36),paper=(.55,.54,.48),ink=(.02,.02,.022),sack=(.24,.21,.155),sheet=(.46,.45,.42),wall_a=(.24,.30,.24),wall_b=(.36,.30,.18),wall_c=(.24,.29,.34),wall_d=(.36,.24,.22),
 in_floor=(.15,.145,.135),in_low=(.12,.19,.18),in_wall=(.34,.35,.33),in_ceil=(.36,.36,.34),in_wood=(.17,.125,.085),in_door=(.13,.10,.08),guide=(.012,.012,.013),in_tile=(.22,.215,.20),in_mud=(.075,.064,.050),in_brick=(.26,.245,.225),lampface=(.8,.85,.8),skin=(.17,.135,.115),growth=(.20,.105,.085),hair=(.03,.025,.022),cloth_a=(.12,.13,.15),cloth_b=(.10,.085,.07),cloth_c=(.17,.15,.10),blood=(.030,.0035,.003),far_a=(.19,.195,.195),far_b=(.13,.125,.12),far_c=(.23,.215,.19),far_d=(.055,.052,.05),water=(.16,.175,.19),col=(1,0,1))
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'district_export.py'),encoding='utf-8').read())
