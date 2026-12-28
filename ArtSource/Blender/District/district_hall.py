# No. 14, entrance 2: the hall and the stairs. Two flights are open. The way further up and the way down to the cellar go on behind barred
# gates: they are seen, lit, and shut. Read by district_places.py. LOCKS: what can be tried (name, where one looks, the way it faces).
cur[0]='Hall'; a,b,c=68.6,73.2,65.4; XW,XE,XM=c+.06,a-.2,66.9; YS,YH,YL,YN=118.1,121.3,124.,126.2; BAND=1.45; LOCKS=[]
def two(x0,y0,z0,x1,y1,z1,zb,col=True,skip=()):
    if z0<zb: bx('in_low',x0,y0,z0,x1,y1,min(z1,zb),skip)
    if z1>zb: bx('in_wall',x0,y0,max(z0,zb),x1,y1,z1,skip)
    if col: box(None,x0,y0,z0,x1,y1,z1,True)
class Face:
    """a wall seen from the front: u along it, o out of it, z up from its foot"""
    def __init__(s,k,u,w,z): s.k,s.u,s.w,s.z=k,u,w,z
    def p(s,u,o,z): u+=s.u; z+=s.z; return (s.w-o,u,z) if s.k=='W' else (s.w+o,u,z) if s.k=='E' else (u,s.w-o,z) if s.k=='S' else (u,s.w+o,z)
    def b(s,m,u0,z0,u1,z1,o0,o1): box(m,*s.p(u0,o0,z0),*s.p(u1,o1,z1))
    def c(s,m,p,q,r,n=8): cyl(m,s.p(*p),s.p(*q),r,n=n)
def panels(F,m,L,o,side=1):
    """a field in a door: a moulding round it, the field a little raised"""
    for u0,z0,u1,z1 in L:
        t=.028; [F.b(m,*q,o,o+side*.013) for q in((u0,z0,u1,z0+t),(u0,z1-t,u1,z1),(u0,z0+t,u0+t,z1-t),(u1-t,z0+t,u1,z1-t))]; F.b(m,u0+.075,z0+.075,u1-.075,z1-.075,o,o+side*.008)
def flat(k,u,w,z,num):
    """the door of a flat: architrave, leaf with four fields, number, spyhole, two locks"""
    F=Face(k,u,w,z); h=.455; H=2.05; m='flatdoor'
    F.b(m,-h-.10,0,-h,H+.10,-.02,.040); F.b(m,h,0,h+.10,H+.10,-.02,.040); F.b(m,-h,H,h,H+.10,-.02,.040); F.b('dark',-h,0,h,H,-.02,.005); F.b(m,-h+.006,.010,h-.006,H-.006,-.01,.020)
    panels(F,m,((-.36,.16,-.035,.80),(.035,.16,.36,.80),(-.36,1.22,-.035,1.90),(.035,1.22,.36,1.90)),.020)
    e=.402; F.b('brass',e-.021,.93,e+.021,1.14,.020,.026); F.c('brass',(e,.026,1.075),(e,.066,1.075),.008); F.c('brass',(e+.006,.062,1.075),(e-.115,.066,1.070),.0085); F.b('dark',e-.004,.965,e+.004,.99,.0255,.0268); F.c('brass',(e,.020,1.32),(e,.030,1.32),.021,12); F.b('dark',e-.003,1.306,e+.003,1.33,.0295,.0305)
    F.c('brass',(0,.02,1.56),(0,.034,1.56),.012,10); F.c('dark',(0,.0335,1.56),(0,.0345,1.56),.007,8); F.b('brass',-.075,1.63,.075,1.73,.020,.026); text('ink',num,F.p(0,.0285,1.68),.080,k,.0008); F.b('stone',-h-.02,-.01,h+.02,.012,-.02,.075)
    LOCKS.append(('Flat_'+num,F.p(e-.05,.05,1.1),k))
def chain(P,s=.0045,l=.034):
    """links along a line of points, every second one turned"""
    P=[Vector(p) for p in P]; D=[0]; [D.append(D[-1]+(q-p).length) for p,q in zip(P,P[1:])]; n=max(2,int(D[-1]/(l*.74)))
    def at(t):
        for i in range(len(P)-1):
            if t<=D[i+1] or i==len(P)-2: return P[i].lerp(P[i+1],min(1,(t-D[i])/max(1e-6,D[i+1]-D[i])))
    for i in range(n):
        p=at(D[-1]*(i+.5)/n); d=(at(D[-1]*min(1,(i+1)/n))-at(D[-1]*i/n)).normalized(); s0=d.cross(Vector((0,0,1))); s0=s0.normalized() if s0.length>.1 else Vector((1,0,0)); w=s0 if i%2 else d.cross(s0); e=d*l*.5; f=w*l*.27
        [cyl('steel',q0,q1,s,n=5,cap=False) for q0,q1 in((p-e*.7+f,p+e*.7+f),(p-e*.7-f,p+e*.7-f),(p+e*.7+f,p+e-f*.2),(p+e-f*-.2,p+e*.7-f),(p-e*.7+f,p-e+f*.2),(p-e-f*.2,p-e*.7-f))]
def gate(x0,x1,y,z0,z1,name,words,left):
    """bars from wall to wall and up to the ceiling, a leaf in them, its lock, a chain and a padlock. Seen from the north."""
    m='iron'; F=Face('N',0,y,z0); H=z1-z0; h=2.02; t=.045
    [F.b(m,q,0,q+t,H,-.022,.022) for q in(x0,x1-t)]; F.b(m,x0+t,h+.02,x1-t,h+.02+t,-.022,.022); F.b(m,x0+t,H-t,x1-t,H,-.022,.022); F.b(m,x0+t,0,x1-t,.012,-.022,.022)
    n=int((x1-x0-2*t)/.112); X=[x0+t+(x1-x0-2*t)*(i+1)/(n+1) for i in range(n)]; [F.c(m,(q,0,h+.02+t),(q,0,H-t),.0075,6) for q in X]
    l0,l1=x0+t+.008,x1-t-.008; s=.036; [F.b(m,q,.022,q+s,h+.008,-.016,.016) for q in(l0,l1-s)]; [F.b(m,l0+s,q,l1-s,q+s,-.016,.016) for q in(.022,.96,h+.008-s)]; [F.c(m,(q,0,.058),(q,0,h-.028),.0075,6) for q in X if l0+s+.02<q<l1-s-.02]
    q=l0+s if left else l1-s; d=1 if left else -1; F.b(m,min(q,q+d*.15),.90,max(q,q+d*.15),1.10,-.024,.024); F.c('steel',(q+d*.055,.024,1.04),(q+d*.055,.062,1.04),.008); F.c('steel',(q+d*.05,.060,1.04),(q+d*.165,.064,1.035),.0085); F.b('dark',q+d*.055-.004,.935,q+d*.055+.004,.965,.0235,.0252)
    e=x1-t-.02 if left else x0+t+.02; e=(l0+x0+t)/2 if left else (l1+x1-t)/2; [F.c(m,((l1 if left else l0),.022,v),((l1 if left else l0),.022,v+.12),.013,8) for v in(.25,1.55)]
    R=[(e+.085*math.cos(a_),.055*math.sin(a_)+.0,1.27+.02*math.sin(a_*2)) for a_ in[-1.2+i*6.283/14 for i in range(15)]]; chain([F.p(*q_) for q_ in R]); R=[(e+.09*math.cos(a_),.062*math.sin(a_),1.235-.018*math.cos(a_)) for a_ in[i*6.283/14 for i in range(15)]]; chain([F.p(*q_) for q_ in R])
    k=(e+.01,.074,1.20); F.b('brass',k[0]-.032,k[2]-.115,k[0]+.032,k[2]-.045,k[1]-.012,k[1]+.012); U=[(k[0]+.021*math.cos(a_),k[1],k[2]-.045+.052*max(0,math.sin(a_))**.8) for a_ in[math.pi*i/8 for i in range(9)]]; [F.c('steel',p_,q_,.0052,6) for p_,q_ in zip(U,U[1:])]; F.b('dark',k[0]-.0035,k[2]-.098,k[0]+.0035,k[2]-.08,k[1]+.0118,k[1]+.013)
    u=(x0+x1)/2-(.02 if left else -.02); F.b('white',u-.29,1.41,u+.29,1.70,.018,.022); [F.c('steel',(u+i*.27,.0215,v),(u+i*.27,.026,v),.007,6) for i in(-1,1) for v in(1.435,1.675)]
    for i,w_ in enumerate(words): text('ink',w_,F.p(u,.0245,1.605-i*.095),.062 if i==0 else .036,'N',.0008)
    F.b(None,x0,0,x1,H,-.04,.04); solid([F.p(q_,o_,v) for v in(0,H) for q_,o_ in((x0,-.045),(x1,-.045),(x1,.045),(x0,.045))],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]); LOCKS.append((name,F.p(q+d*.05,.06,1.06),'N'))
# ------------------------------------------------------------------ the hall: floor on two levels, walls, ceiling
box('in_floor',a,117.93,-.1,b-.03,121.2,.15,True); box('in_floor',a,122.7,-.1,b-.03,126.9,.9,True); [box('in_floor',a,121.2+i*.3,-.1,b-.03,121.5+i*.3,.15+(i+1)*.15) for i in range(5)]
solid([(a,121.05,.15),(b,121.05,.15),(b,122.7,.9),(a,122.7,.9),(a,121.05,-.3),(b,121.05,-.3),(b,122.7,-.3),(a,122.7,-.3)],[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)])
two(b-.06,118.05,-.05,b,126.45,3.88,2.35); two(XE,118.05,-.2,a,123.95,3.88,2.35,False,(5,)); two(XE,123.95,3.2,a,126.19,3.88,2.35,False,(5,)); two(a,YN,.02,69.55,126.46,3.88,2.35); two(72.25,YN,.02,b-.005,126.46,3.88,2.35); box('in_wall',69.55,YN,3.54,72.25,126.46,3.88,True)
box('guide',69.2,126.47,.88,69.56,126.88,3.53); box('guide',72.24,126.47,.88,72.6,126.88,3.53); box('guide',69.2,126.47,3.53,72.6,126.88,3.95); box('in_ceil',a-.1,118.02,3.78,b-.03,126.3,3.92)
two(a-.01,117.87,.0,70.3,118.12,2.42,2.35); two(71.5,117.87,.0,b-.01,118.12,2.42,2.35); box('in_wall',a-.01,118.01,2.42,b-.01,118.12,3.85,True); box('rustic',a-.1,117.8,2.42,b+.1,118.0,3.95); box('rustic',a-.1,117.8,-1,70.3,117.86,2.42); box('rustic',71.5,117.8,-1,b+.1,117.86,2.42)
# the house door: lining, sill, one leaf that stands open against the wall outside
box('door',70.23,117.77,.17,70.335,118.15,2.44); box('door',71.465,117.77,.17,71.57,118.15,2.44); box('door',70.335,117.775,2.37,71.465,118.145,2.44); box('stone',70.32,117.78,.12,71.48,118.14,.165)
box('door',70.30,116.70,.18,70.345,117.76,2.36,True); D_=Face('E',117.23,70.345,.18); panels(D_,'door',((-.42,.30,.42,.95),(-.42,1.12,.42,2.02)),0.); D_.b('steel',-.47,.03,.47,.22,0,.004); D_.b('steel',-.44,.98,-.38,1.10,0,.006); D_.c('steel',(-.41,.0,1.02),(-.41,.07,1.02),.009); D_.c('steel',(-.41,.07,.90),(-.41,.07,1.14),.011)
D_=Face('W',117.23,70.30,.18); panels(D_,'door',((-.42,.30,.42,.95),(-.42,1.12,.42,2.02)),0.)
box('pave',69.2,116.3,-.4,72.6,117.77,.15); solid([(68.8,115.6,-.05),(73,115.6,-.05),(73,116.4,.15),(68.8,116.4,.15),(68.8,117.95,.15),(73,117.95,.15),(68.8,115.6,-.6),(73,115.6,-.6),(73,117.95,-.6),(68.8,117.95,-.6)],[(0,1,2,3),(3,2,5,4),(6,9,8,7),(0,6,7,1),(1,7,8,5,2),(0,3,4,9,6)]); box('seam',69.0,115.9,2.75,72.8,117.79,2.92); [(cyl('met',(x,116.1,.1),(x,116.1,2.8),.04,n=10),box(None,x-.05,116.05,0,x+.05,116.15,2.8,True)) for x in(69.2,72.6)]; box('met',71.75,117.72,1.25,71.95,117.79,1.6); [box('steel',71.79+i*.05,117.715,1.31+j*.05,71.815+i*.05,117.72,1.335+j*.05) for i in range(3) for j in range(5)]
for i in range(5):                          # letter boxes, one of them forced
    for j in range(3):
        y,z=118.72+i*.40,1.0+j*.32; box('met',a-.01,y,z,a+.16,y+.36,z+.28)
        if (i,j)==(3,1): obox('met',(a+.25,y+.03,z+.14),(.17,.004,.24),(0,0,.25)); box('dark',a+.155,y+.02,z+.02,a+.163,y+.34,z+.26); continue
        box('met',a+.16,y+.012,z+.012,a+.168,y+.348,z+.268); box('dark',a+.167,y+.06,z+.20,a+.1695,y+.30,z+.218); cyl('steel',(a+.166,y+.31,z+.10),(a+.173,y+.31,z+.10),.009,n=8)
box(None,a,118.7,.9,a+.18,120.7,2.0,True); box('in_wood',b-.12,118.9,1.05,b-.055,120.7,2.05)
for z,r in((3.45,.05),(3.25,.03)): cyl('met',(b-.14,118.1,z),(b-.14,126.18,z),r,n=10)
for y0,z0,l in((122.3,3.70,1.4),(119.4,3.70,.8)): x=70.9; box('met',x-l/2-.03,y0-.02,z0+.02,x+l/2+.03,y0+.2,z0+.085); box('lampface',x-l/2,y0,z0,x+l/2,y0+.18,z0+.03)
flat('W',123.87,b-.06,.9,'24')
# ------------------------------------------------------------------ the stairs: flights beside each other, landings to the north, half landings to the south
def flight(x0,x1,ya,za,yb,zb,open_):
    """nine steps from (ya,za) up to (yb,zb); below them a smooth soffit. The collider is a ramp half way up the steps."""
    n=9; s=1 if yb>ya else -1; Y=[ya+(yb-ya)*i/n for i in range(n+1)]; Z=[za+(zb-za)*i/n for i in range(n+1)]; lo=lambda y:za+(zb-za)*(y-ya)/(yb-ya)-.15; q=lambda P:P if s>0 else P[::-1]
    for i in range(n):
        y0,y1,z=Y[i],Y[i+1],Z[i+1]; add('in_floor',[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],[q((0,1,2,3))]); add('in_floor',[(x0,y0,Z[i]),(x1,y0,Z[i]),(x1,y0,z),(x0,y0,z)],[q((0,1,2,3))])
        box('steel',x0+.02,y0-s*.004,z-.03,x1-.02,y0+s*.045,z+.003)
        for x,f in((x0,(0,3,2,1)),(x1,(0,1,2,3))): add('in_ceil',[(x,y0,lo(y0)),(x,y1,lo(y1)),(x,y1,z),(x,y0,z)],[q(f)])
    add('in_ceil',[(x0,ya,lo(ya)),(x1,ya,lo(ya)),(x1,yb,lo(yb)),(x0,yb,lo(yb))],[q((0,3,2,1))]); d=.15*s
    V=[(x0,ya-d,za),(x1,ya-d,za),(x1,yb-d,zb),(x0,yb-d,zb),(x1,yb,zb),(x0,yb,zb)]; V+=[(p,r,t-.2) for p,r,t in V]; solid(V,[q(f) for f in((0,1,2,3),(3,2,4,5),(9,8,7,6),(11,10,8,9),(0,6,7,1),(1,7,8,2),(2,8,10,4),(4,10,11,5),(5,11,9,3),(3,9,6,0))])
def slab(y0,y1,z,x1=XE+.05,col=True): box('in_floor',c+.02,y0,z-.05,x1,y1,z); box('in_ceil',c+.03,y0+.004,z-.18,x1-.01,y1-.004,z-.05); col and box(None,c,y0,z-.18,x1,y1,z,True)
for k in range(4): slab(YL,YN+.05,-1.8+2.7*k,a if k==1 else XE+.05); slab(118.03,YH,-.45+2.7*k)
box('in_floor',c+.02,YH,-1.85,XE+.05,YL,-1.8); box('in_low',c+.02,YH-.1,-1.85,XE+.05,YH-.005,-.63,True); box(None,c,YH,-2.1,a,YL,-1.8,True)
for k in range(4):
    if k<3: flight(XM+.05,XE,YL,-1.8+2.7*k,YH,-.45+2.7*k,k)
    if k<3: flight(XW,XM-.05,YH,-.45+2.7*k,YL,.9+2.7*k,k)
# walls: the brown paint goes up beside the steps
def strip_(x,nx,P,z1=99,z0=-99,mats=(('in_low',0,BAND),('in_wall',BAND,2.7))):
    for (y0,a0),(y1,a1) in zip(P,P[1:]):
        for m,h0,h1 in mats:
            V=[(x,y0,a0+h0),(x,y1,a1+h0),(x,y1,a1+h1),(x,y0,a0+h1)]; V=[(p,r,max(z0,min(z1,t))) for p,r,t in V]
            if max(V[3][2]-V[0][2],V[2][2]-V[1][2])>.01: add(m,V,[(0,1,2,3) if nx>0 else (3,2,1,0)])
for k in range(4): h=-.45+2.7*k; strip_(XW,1,[(118.02,h),(YH,h),(YL,h+1.35),(YN+.02,h+1.35)],9.2)
strip_(XW,1,[(YH-.05,-1.8),(YN+.02,-1.8)],.8)
for k in range(-1,3):
    h=2.25+2.7*k; P=[(118.02,h),(YH,h),(YL,h-1.35),(YN+.02,h-1.35)]
    if k!=0: strip_(XE,-1,P,9.2); continue
    strip_(XE,-1,[(118.02,h),(YH,h),(123.95,h-1.325)]); strip_(XE,-1,[(123.95,3.2),(YN,3.2)],3.60,mats=(('in_wall',0,.45),))
def wall_y(y,ny,Z,X,hole=None):
    for x0,x1 in zip(X,X[1:]):
        for (z0,m),(z1,_) in zip(Z,Z[1:]):
            if m and not(hole and hole[0]<=x0<hole[2] and hole[1]<=z0<hole[3]): add(m,[(x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1)],[(0,1,2,3) if ny<0 else (3,2,1,0)])
for k in range(4): z=-1.8+2.7*k; wall_y(YN,-1,[(z,'in_low'),(z+BAND,'in_wall'),(z+2.62,None)],[XW-.02,XE if k!=1 else a])
wall_y(YS,1,[(-.45,'in_low'),(1.,'in_wall'),(2.16,None)],[XW-.02,XE+.02]); wall_y(YS,1,[(2.25,'in_low'),(3.05,'in_low'),(3.70,'in_wall'),(4.30,'in_wall'),(4.86,None)],[XW-.02,66.2,67.7,XE+.02],(66.2,3.05,67.7,4.3))
for z in(4.95,7.65): wall_y(118.3,1,[(z,'in_low'),(z+BAND,'in_wall'),(z+2.62,None)],[XW-.02,XE+.02])
box('in_ceil',c,118.02,9.0,a,YN,9.1); [box(None,*q,True) for q in((c,117.85,-2.1,a,YS,9.1),(c,118,-2.1,XW,YN,9.1),(XE,118,-2.1,a,123.95,3.9),(XE,123.95,-2.1,a,YN,.72),(XE,123.95,3.2,a,YN,3.9),(XE,118,3.9,a,YN,9.1),(c,YN,-2.1,a,126.47,9.1),(c,118,9.,a,126.47,9.2))]
# the window over the first half landing, broken
for P in(((66.2,3.05),(67.7,3.05)),((67.7,3.05),(67.7,4.3)),((67.7,4.3),(66.2,4.3)),((66.2,4.3),(66.2,3.05))): (x0,z0),(x1,z1)=P; add('in_wall',[(x0,117.93,z0),(x1,117.93,z1),(x1,YS,z1),(x0,YS,z0)],[(0,1,2,3)])
box('frame',66.2,117.965,3.05,67.7,118.02,3.10); box('frame',66.2,117.965,4.25,67.7,118.02,4.30); [box('frame',x,117.965,3.10,x+.05,118.02,4.25) for x in(66.2,66.925,67.65)]; add('glass',[(66.975,117.99,3.6),(67.65,117.99,3.10),(67.65,117.99,4.25),(67.2,117.99,4.25)],[(0,1,2,3),(3,2,1,0)])
box('rustic',c-.1,117.85,-1,a-.1,118.02,3.05); box('brick',c-.1,117.935,4.3,a-.1,118.02,6.6); box('brick',c-.1,117.935,3.05,66.2,118.02,4.3); box('brick',67.7,117.935,3.05,a-.1,118.02,4.3)
# rails and bars in the eye of the stairs
def rail(ya,za,yb,zb): d=(yb-ya)/9; m=(zb-za)/9; [cyl('met',(XM,ya+d*(i+.5),za+m*(i+1)),(XM,ya+d*(i+.5),za+m*(i+.5)+.93),.0085,n=6) for i in range(9)]; [cyl('met',(XM,ya+d*(i+.05),za+m*(i+1)),(XM,ya+d*(i+.05),za+m*(i+.05)+.93),.0085,n=6) for i in range(9)]; cyl('in_wood',(XM,ya-d*.3,za+.95-m*.3),(XM,yb+d*.2,zb+.95+m*.2),.027,n=10); solid([(XM+o,y,z) for o in(-.035,.035) for y,z in((ya,za-.1),(yb,zb-.1),(yb,zb+.97),(ya,za+.97))],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)] if yb<ya else [(3,2,1,0),(4,5,6,7),(1,5,4,0),(2,6,5,1),(3,7,6,2),(0,4,7,3)])
for k in range(3): rail(YH,-.45+2.7*k,YL,.9+2.7*k)
for k in range(1,3):                        # from the steps of the right flight to the soffit of the left one above it
    z=.9+2.7*(k-1); n=24
    for i in range(n):
        y=YL-.06-i*.112; t=(YL-y)/(YL-YH); z0=z+1.35*(math.floor(t*9)+1)/9; z1=z+2.7-1.35*t-.15
        if z1-z0>.06: cyl('iron',(XM+.024,y,z0-.03),(XM+.024,y,z1+.02),.0075,n=6)
    t=.70; cyl('in_wood',(XM,YL-.03,z+.95+.02),(XM,YL-2.7*.44,z+.95+1.35*.44),.027,n=10); cyl('iron',(XM+.024,YL,z+.24),(XM+.024,YL-2.7*.79,z+.24+1.35*.79),.011,n=6)
    solid([(XM+o,y,z_) for o in(-.04,.04) for y,z_ in((YL+.02,z-.1),(YH,z+1.3),(YH,z+1.45),(YL+.02,z+2.6))],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)])
gate(XW,XM+.02,YL+.03,.9,3.42,'Gate_Cellar',('BASEMENT','KEEP THIS GATE LOCKED'),False); gate(XM-.02,XE,YL+.03,3.6,6.12,'Gate_Upper',('FLOORS 3 TO 5','CLOSED  -  NO ACCESS'),True)
flat('E',125.07,XW,3.6,'25'); flat('S',67.55,YN,3.6,'26'); D_=Face('S',67.4,YN,-1.8); D_.b('met',-.55,0,.55,2.15,-.02,.03); D_.b('steel',-.5,.02,.5,2.1,.03,.05); [D_.b('rust',-.5,v,.5,v+.05,.05,.065) for v in(.35,1.05,1.75)]
# lamps: a disc under the landing, two old bulkhead lamps on the walls behind the gates
for x,y,z in((66.95,125.1,6.12),): cyl('met',(x,y,z),(x,y,z-.03),.15,n=18); cyl('lampface',(x,y,z-.03),(x,y,z-.075),.13,.11,18)
for x,y,z in((67.9,118.3,6.75),(66.3,YS,1.55)): F=Face('N',x,y,z); F.b('iron',-.09,-.07,.09,.07,0,.03); F.b('lamp_dim',-.07,-.05,.07,.05,.03,.075); [F.b('iron',q-.004,-.055,q+.004,.055,.03,.083) for q in(-.035,0,.035)]
