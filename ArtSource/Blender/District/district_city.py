# The city in the valley: districts with their own street grids, blocks of town houses round courtyards, ruins, landmarks, river, parks.
# Read by district_places.py. Vertex colour: RGB colour (linear), A how open the place is. UV0 metres on the surface. UV1: kind (0 wall with
# windows, 1 roof, 2 plain, 3 street level), burnt.
cy=random.Random(41); CB={}; EYE=Vector((90,24,-5))
RIV=lambda x:-820+420*math.tanh((x-90)/1200)+120*math.sin(x*.0021)          # comes from the far right, passes close on the left
HIT=[(x,y,170) for x,y,_,_ in SMOKE]+[(-120,-900,90),(300,-520,80),(1500,-900,120),(-1100,-1300,140),(700,-1900,200),(-500,-2300,220),(2000,-2200,240),(150,-1480,110)]
def buf(x,y):
    d=math.hypot(x-EYE.x,y-EYE.y); k='City_%s%d'%('abcde'[min(4,int(d/700))],int((x+4000)//1100) if d<2800 else int((x+6000)//2500)); return CB.setdefault(k,([],[],[],[],[]))
def put(b,V,uv,col,ao,kind_,burnt=0.):
    """one flat face; ao a number or one for each corner"""
    k=len(b[0]); b[0].extend(tuple(p) for p in V); n=len(V); a=ao if isinstance(ao,(list,tuple)) else [ao]*n
    for i in range(1,n-1):
        b[1].append((k,k+i,k+i+1))
        for j in(0,i,i+1): b[2].append(uv[j]); b[3].append((*col,a[j])); b[4].append((kind_,burnt))
WALLS=[(.34,.315,.27),(.36,.29,.19),(.42,.405,.37),(.225,.115,.085),(.27,.275,.27),(.30,.255,.20),(.20,.125,.10),(.31,.32,.30)]; ROOFS=[(.115,.060,.045),(.135,.075,.055),(.060,.064,.070),(.075,.078,.082),(.095,.055,.045)]
def heat(x,y): return max([0.]+[1-sm(.45,1.15,math.hypot(x-a,y-b)/r) for a,b,r in HIT])
def row(b,p,u,L,D,H,z,wall,roof,burnt,ends,near,court=.45,rise=None):
    """a house: p corner on the street, u along the street, the yard lies to the left of u. Pitched roof, ridge along the street."""
    v=Vector((-u.y,u.x)); q=lambda a,c,h:(p.x+u.x*a+v.x*c,p.y+u.y*a+v.y*c,h); so=cy.randint(0,400)*2.7; top=z+H; r=rise if rise is not None else D*cy.uniform(.36,.48); base=z-7; ov=.45
    if burnt>.62:                                      # burnt out: the walls stand, unequal, no roof
        n=max(3,int(L/4)); hs=[H*min(1,max(.12,cy.gauss(.86 if burnt<.85 else .55,.20))) for _ in range(n+1)]; hb=[H*min(1,max(.08,cy.gauss(.66,.25))) for _ in range(n+1)]
        for i in range(n):
            a0,a1=L*i/n,L*(i+1)/n
            for c,hh,s,o in((0,hs,1,1.),(D,hb,-1,.6)):
                P=[q(a0,c,base),q(a1,c,base),q(a1,c,z+hh[i+1]),q(a0,c,z+hh[i])]; U=[(so+a0,-7),(so+a1,-7),(so+a1,hh[i+1]),(so+a0,hh[i])]; A_=[.3*o,.3*o,o,o]
                put(b,P if s>0 else P[::-1],U if s>0 else U[::-1],wall,A_ if s>0 else A_[::-1],0,burnt); P2=[q(a0,c+s*.6,base),q(a1,c+s*.6,base),q(a1,c+s*.6,z+hh[i+1]),q(a0,c+s*.6,z+hh[i])]; put(b,P2[::-1] if s>0 else P2,U[::-1] if s>0 else U,tuple(k*.6 for k in wall),[.55,.55,.12,.12] if s>0 else [.12,.12,.55,.55],0,1.)
        if near and cy.random()<.6:
            for i in range(int(L/3)): a=1.5+i*3; h0=z+H*.8; put(b,[q(a,.4,h0),q(a+.3,.4,h0),q(a+.3,D/2,h0+r*.9),q(a,D/2,h0+r*.9)],[(0,0)]*4,(.02,.018,.017),.8,2)
        put(b,[q(0,0,z+1.5),q(L,0,z+1.5),q(L,D,z+1.5),q(0,D,z+1.5)],[(0,0),(L,0),(L,D),(0,D)],(.10,.09,.08),.45,2); return
    f=[q(0,0,base),q(L,0,base),q(L,0,top),q(0,0,top)]; put(b,f,[(so,-7),(so+L,-7),(so+L,H),(so,H)],wall,[.32,.32,1,1],0,burnt); f=[q(L,D,base),q(0,D,base),q(0,D,top),q(L,D,top)]; put(b,f,[(so+60,-7),(so+60+L,-7),(so+60+L,H),(so+60,H)],wall,[court*.35,court*.35,court*1.7,court*1.7],0,burnt)
    R0=q(0,D/2,top+r); R1=q(L,D/2,top+r)
    for e,(a,s) in enumerate(((0,-1),(L,1))):
        if not ends[e]: continue
        P=[q(a,D,base),q(a,0,base),q(a,0,top),(R0 if a==0 else R1),q(a,D,top)]; U=[(so+D,-7),(so,-7),(so,H),(so+D/2,H+r),(so+D,H)]; A_=[.3,.3,1,1,1]
        if s>0: P,U,A_=P[::-1],U[::-1],A_[::-1]
        put(b,P,U,tuple(k*.93 for k in wall),A_,2 if cy.random()<.7 else 0,burnt)
    s=math.hypot(D/2,r); put(b,[q(0,-ov,top-ov*r/D*2),q(L,-ov,top-ov*r/D*2),R1,R0],[(so,0),(so+L,0),(so+L,s),(so,s)],roof,1.,1,burnt); put(b,[q(L,D+ov,top-ov*r/D*2),q(0,D+ov,top-ov*r/D*2),R0,R1],[(so+L,50),(so,50),(so,50+s),(so+L,50+s)],roof,.95,1,burnt)
    if near:
        def bx(a0,c0,a1,c1,h0,h1,col,kn=2,ao=.9):
            Q=[q(a0,c0,h0),q(a1,c0,h0),q(a1,c1,h0),q(a0,c1,h0),q(a0,c0,h1),q(a1,c0,h1),q(a1,c1,h1),q(a0,c1,h1)]
            for f_ in((0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)): put(b,[Q[i] for i in f_],[(so,0),(so+1,0),(so+1,1.4),(so,1.4)],col,ao,kn)
        for i in range(cy.randint(1,3)): a=cy.uniform(.8,L-1.4); c=D/2+cy.uniform(-1.8,1.8); bx(a,c,a+.75+cy.random()*.7,c+.6,top+r*.5,top+r+cy.uniform(.7,1.7),(.17,.115,.09))
        if near>1 and L>8:
            n=int(L/3.6)
            for i in range(n):
                if cy.random()<.35: continue
                a=(i+.5)*L/n-.7; h0=top+r*.12; bx(a,D*.10,a+1.4,D*.36,h0,h0+1.75,tuple(k*.9 for k in wall),2,1.); w_=[q(a+.2,D*.10-.03,h0+.3),q(a+1.2,D*.10-.03,h0+.3),q(a+1.2,D*.10-.03,h0+1.5),q(a+.2,D*.10-.03,h0+1.5)]; put(b,w_,[(0,0)]*4,(.02,.024,.028),1.,2)
def poly(b,P,z0,z1,col,kn=0,ao=(.4,1),cap=True,capcol=None,burnt=0.):
    """walls round a convex outline (counter-clockwise) and a flat top"""
    n=len(P); u=0; so=cy.randint(0,300)*2.7
    for i in range(n):
        a,c=P[i],P[(i+1)%n]; l=math.dist(a,c); put(b,[(*a,z0),(*c,z0),(*c,z1),(*a,z1)],[(so+u,0),(so+u+l,0),(so+u+l,z1-z0),(so+u,z1-z0)],col,[ao[0],ao[0],ao[1],ao[1]],kn,burnt); u+=l
    if cap: put(b,[(*p,z1) for p in P],[(p[0],p[1]) for p in P],capcol or (.12,.118,.112),1.,2)
def ring(x,y,r,n,a=0.): return [(x+r*math.cos(a+i*2*math.pi/n),y+r*math.sin(a+i*2*math.pi/n)) for i in range(n)]
def rect(x,y,w,d,a): c,s=math.cos(a),math.sin(a); return [(x+p*w/2*c-q*d/2*s,y+p*w/2*s+q*d/2*c) for p,q in((-1,-1),(1,-1),(1,1),(-1,1))]
def cone(b,P,z,tip,col,ao=1.):
    n=len(P)
    for i in range(n): put(b,[(*P[i],z),(*P[(i+1)%n],z),tip],[(0,0),(3,0),(1.5,8)],col,ao,1)
# ------------------------------------------------------------------ districts
SEEDS=[]
for _ in range(900):
    x,y=cy.uniform(-3300,3500),-cy.uniform(60,4700); far=math.hypot(x-90,y); need=170 if far<900 else 300 if far<2200 else 480
    if all(math.hypot(x-a,y-b)>need for a,b,*_ in SEEDS): SEEDS.append((x,y,cy.choice((0,.12,-.2,.35,-.45,.7,.95,-.8,.5)),cy.choice('oooobbbbbvpi' if far<2300 else 'bbbvvvpbi')))
SEEDS=[(x,y,a,'o' if math.hypot(x-60,y+640)<260 or math.hypot(x-150,y+1500)<240 else 'p' if k=='p' and math.hypot(x-90,y)<350 else k) for x,y,a,k in SEEDS]
def near2(x,y):
    q=sorted(((x-s[0])**2+(y-s[1])**2,i) for i,s in enumerate(SEEDS))[:2]; return q[0][1],(math.sqrt(q[1][0])-math.sqrt(q[0][0]))/2
LM=[(-150,-690,60),(330,-815,46),(-420,-1450,120),(-330,-1560,70),(980,-1900,80),(1500,-1350,60),(760,-1010,75),(150,-1720,55),(1230,-700,60),(-900,-820,70)]      # room for landmarks
KEEP=[(20,-62,76,-30),(86,-82,176,-50),(-58,-68,16,-36),(106,-44,156,-12),(180,-70,236,-37),(192,-36,240,4)]; TREES=[]; NB=[0,0]
def free(x,y,m=0):
    if y>-86 or y<-4750 or -98-m<y-RIV(x)<(150 if -500<x<900 else 100)+m: return False      # the near bank is an open promenade
    if any(math.hypot(x-a,y-b)<r+m for a,b,r in LM) or any(a-m-8<x<c+m+8 and b-m-8<y<d+m+8 for a,b,c,d in KEEP): return False
    return not(abs(x-90)<75 and y>-105)
def block(x,y,a,w,d,kd,far):
    b=buf(x,y); z=g(x,y)-.6; u=Vector((math.cos(a),math.sin(a))); v=Vector((-u.y,u.x)); c=Vector((x,y)); near=2 if far<620 else 1 if far<1150 else 0; NB[0]+=1; dp=cy.uniform(10.5,13); st=cy.choice((3,4,4,5,5,6)) if kd=='b' else cy.choice((2,3,3,4)); FL=3.3; ho=heat(x,y)
    if kd=='v':                                      # villas and small houses in gardens
        for i in range(max(1,int(w/21))):
            for s in(-1,1):
                if cy.random()<.22: continue
                p=c+u*((i+.5)*21-w/2+cy.uniform(-2,2))+v*(s*(d/2-9)); aa=a+(1.57 if cy.random()<.35 else 0); uu=Vector((math.cos(aa),math.sin(aa))); vv=Vector((-uu.y,uu.x)); L_,D_=cy.uniform(9,13),cy.uniform(8,10); hb=1. if cy.random()<ho*.8+.03 else cy.random()*.3; row(b,p-uu*L_/2-vv*D_/2,uu,L_,D_,FL*cy.choice((1.2,2,2,2.4)),z,cy.choice(WALLS),cy.choice(ROOFS),hb,(1,1),near); NB[1]+=1
            if far<2600:
                for _ in range(3): q=c+u*((i+cy.random())*21-w/2)+v*cy.uniform(-d/2+4,d/2-4); TREES.append((q.x,q.y,cy.uniform(3.4,6)))
        return
    if kd=='i':                                      # halls with saw-tooth roofs
        n=max(2,int(d/16)); col=cy.choice(((.19,.115,.09),(.25,.25,.24),(.21,.17,.14)))
        for i in range(n): hb=1. if cy.random()<ho*.7+.08 else cy.random()*.4; row(b,c-u*w/2+v*(i*d/n-d/2),u,w*cy.uniform(.8,1),d/n,cy.uniform(6,10),z,col,(.09,.085,.08),hb,(1,1),0,rise=4.); NB[1]+=1
        if cy.random()<.5: p=c+u*(w/2+6); poly(b,ring(p.x,p.y,2.2,10),z-6,z+cy.uniform(26,48),(.17,.10,.08),2,(.6,1))
        return
    sides=[(c-u*w/2-v*d/2,u,w),(c+u*w/2-v*d/2,v,d),(c+u*w/2+v*d/2,-u,w),(c-u*w/2+v*d/2,-v,d)]; deep=d<34
    for i,(p,dr_,L_) in enumerate(sides):
        if deep and i%2: continue
        a0,a1=(0,L_) if i%2==0 else (dp,L_-dp); s=a0; first=True
        while s<a1-4:
            l=cy.uniform(12,23) if far<1900 else cy.uniform(26,48)
            if a1-s-l<9: l=a1-s
            if cy.random()<.045: s+=l; first=True; continue          # a gap where a house stood
            hb=cy.uniform(.7,1.) if cy.random()<ho*.75+.035 else min(.6,cy.random()*.35+ho*.5); H=FL*max(2,st+cy.choice((-1,0,0,0,0,1)))+.8; row(b,p+dr_*s,dr_,l,dp if not deep else min(dp,d*.45),H,z,cy.choice(WALLS),cy.choice(ROOFS),hb,(1,1),near); NB[1]+=1; s+=l; first=False
    if far<1500 and cy.random()<.7 and w>40 and d>44: q=c; row(b,q-u*6-v*4,u,cy.uniform(10,20),8,FL*cy.choice((1,2,3)),z,cy.choice(WALLS),cy.choice(ROOFS),0,(1,1),0)
for si,(sx,sy,a,kd) in enumerate(SEEDS):
    far0=math.hypot(sx-90,sy); R_=420 if far0<1100 else 640 if far0<2600 else 860; u=Vector((math.cos(a),math.sin(a))); v=Vector((-u.y,u.x)); bw=cy.uniform(62,96)*(1 if far0<2600 else 1.25); bd=cy.uniform(46,66); st_=13.; X=int(R_/(bw+st_))+1; Y=int(R_/(bd+st_))+1
    if kd=='o': bw*=.62; bd*=.62; st_=8.
    if kd=='v': bd=48; st_=9.
    if kd=='p':
        for _ in range(int(120 if far0<1500 else 90)):
            q=(sx+cy.gauss(0,R_*.26),sy+cy.gauss(0,R_*.26))
            if near2(*q)[0]==si and free(*q): TREES.append((*q,cy.uniform(4.5,8)))
        continue
    X=int(R_/(bw+st_))+1; Y=int(R_/(bd+st_))+1
    for i in range(-X,X+1):
        for j in range(-Y,Y+1):
            c=Vector((sx,sy))+u*(i*(bw+st_))+v*(j*(bd+st_)); C4=[c+u*(p*bw/2)+v*(q*bd/2) for p,q in((-1,-1),(1,-1),(1,1),(-1,1))]
            if abs(c.x)>3600 or not all(free(p.x,p.y,4) for p in C4) or near2(c.x,c.y)[0]!=si: continue
            if any(near2(p.x,p.y)[0]!=si for p in C4) and min(near2(p.x,p.y)[1] for p in C4)>9: continue
            if sum(near2(p.x,p.y)[0]!=si for p in C4)>1: continue
            far=math.hypot(c.x-90,c.y)
            if c.y<-1700 and abs(c.x-90)>abs(c.y)*1.25+300: continue
            if cy.random()<(.06 if far<1500 else .10+max(0,(far-2400)/6000)):
                [TREES.append((c.x+cy.uniform(-bw/2,bw/2),c.y+cy.uniform(-bd/2,bd/2),cy.uniform(4.5,7.5))) for _ in range(14 if far<2600 else 5)]; continue
            block(c.x,c.y,a+cy.uniform(-.02,.02),bw,bd,kd,far)
# ------------------------------------------------------------------ landmarks
def ground(x,y): return g(x,y)-.6
def church(x,y,a,s,towers,broken=None,stone=(.27,.255,.225),lead=(.075,.105,.095)):
    b=buf(x,y); z=ground(x,y); u=Vector((math.cos(a),math.sin(a))); v=Vector((-u.y,u.x)); c=Vector((x,y)); row(b,c-u*26*s-v*8*s,u,46*s,16*s,20*s,z,stone,(.065,.068,.072),.1 if not broken else .5,(1,1),0,rise=11*s); row(b,c+u*4*s-v*17*s,v,34*s,11*s,19*s,z,stone,(.065,.068,.072),.1,(1,1),0,rise=9*s)
    for i,(o,h,sp) in enumerate(towers):
        p=c-u*30*s+v*o*s; poly(b,rect(p.x,p.y,9*s,9*s,a),z-6,z+h*s,stone,0,(.4,1)); 
        if broken==i: [poly(b,rect(p.x+math.cos(a+k*1.57+.78)*5*s,p.y+math.sin(a+k*1.57+.78)*5*s,2.6*s,2.6*s,a),z+h*s,z+(h+cy.uniform(3,13))*s,stone,2) for k in range(4)]
        else:
            [cone(b,rect(p.x+math.cos(a+k*1.57+.78)*5.4*s,p.y+math.sin(a+k*1.57+.78)*5.4*s,1.7*s,1.7*s,a),z+h*s,(p.x+math.cos(a+k*1.57+.78)*5.4*s,p.y+math.sin(a+k*1.57+.78)*5.4*s,z+(h+7)*s),stone) for k in range(4)]; cone(b,ring(p.x,p.y,5.1*s,8,a+.39),z+h*s,(p.x,p.y,z+(h+sp)*s),lead); poly(b,rect(p.x,p.y,.35,.35,a),z+(h+sp)*s-1,z+(h+sp)*s+4,(.05,.05,.05),2,(1,1))
church(-150,-690,.3,1.25,((-9,46,36),(9,46,36)),broken=1); church(150,-1720,-.4,1.1,((0,40,34),)); church(-1450,-1480,.8,1.,((0,34,30),)); church(1230,-700,-.6,.85,((0,30,24),)); church(560,-2650,.2,1.2,((0,44,40),)); church(-900,-2900,.5,1.2,((-9,40,30),(9,40,30)))
x,y=330,-815; b=buf(x,y); z=ground(x,y); a=-.15; row(b,Vector(rect(x,y,56,18,a)[0]),Vector((math.cos(a),math.sin(a))),56,18,19,z,(.33,.29,.22),(.07,.10,.09),.2,(1,1),2); p=rect(x,y+1,10,10,a); poly(b,p,z,z+50,(.33,.29,.22),0,(.6,1)); poly(b,rect(x,y+1,11.4,11.4,a),z+50,z+51.2,(.25,.23,.19),2,(1,1)); poly(b,ring(x,y+1,4.2,8,a+.39),z+51,z+60,(.33,.29,.22),2,(1,1)); cone(b,ring(x,y+1,4.9,8,a+.39),z+60,(x,y+1,z+74),(.07,.105,.095))
for s_ in range(4): c_=Vector((x,y+1))+Matrix.Rotation(a+s_*1.5708,2)@Vector((0,-5.06)); t_=Matrix.Rotation(a+s_*1.5708,2)@Vector((1,0)); put(b,[(c_.x+t_.x*3*math.cos(k*.5236),c_.y+t_.y*3*math.cos(k*.5236),z+44+3*math.sin(k*.5236)) for k in range(12)],[(0,0)]*12,(.42,.41,.37),1.,2); put(b,[(c_.x+t_.x*q-(t_.y*-.05),c_.y+t_.y*q-(t_.x*.05),z+44+h) for q,h in((-.15,-.4),(.15,-.4),(1.4,2.0),(1.15,2.15))],[(0,0)]*4,(.02,.02,.02),1.,2)
x,y=760,-1010; b=buf(x,y); z=ground(x,y); poly(b,rect(x,y,74,46,.25),z-6,z+20,(.31,.29,.25),0); poly(b,ring(x,y,16,20),z+20,z+31,(.31,.29,.25),2,(.8,1))      # a hall with a dome, half of the dome is only ribs
for i in range(20):
    for j in range(5):
        a0,a1=i*math.pi/10,(i+1)*math.pi/10; t0,t1=j*math.pi/10,(j+1)*math.pi/10; q=lambda a,t,r=15.5:(x+r*math.cos(t)*math.cos(a),y+r*math.cos(t)*math.sin(a),z+31+r*1.1*math.sin(t))
        if 9<=i<16 and not(j<1): put(b,[q(a0,t0),q(a0+.035,t0),q(a0+.035,t1),q(a0,t1)],[(0,0)]*4,(.05,.045,.04),.8,2); put(b,[q(a0,t1),q(a1,t1),q(a1,t1+.03),q(a0,t1+.03)],[(0,0)]*4,(.05,.045,.04),.8,2)
        else: put(b,[q(a0,t0),q(a1,t0),q(a1,t1),q(a0,t1)],[(a0*15,t0*15),(a1*15,t0*15),(a1*15,t1*15),(a0*15,t1*15)],(.07,.105,.095),1.,1)
for x,y,r,h,fill in((-420,-1450,33,44,.75),(-345,-1520,27,38,.3)):                                                     # gas holders in their iron frames
    b=buf(x,y); z=ground(x,y); poly(b,ring(x,y,r-2,28),z-4,z+h*fill,(.13,.115,.10),2,(.5,1)); P=ring(x,y,r,18)
    for i,p in enumerate(P): poly(b,ring(*p,.55,4),z-4,z+h,(.07,.068,.065),2,(.8,1)); [put(b,[(*P[i],z+k*h),(*P[(i+1)%18],z+k*h),(*P[(i+1)%18],z+k*h+.8),(*P[i],z+k*h+.8)],[(0,0)]*4,(.07,.068,.065),1.,2) for k in(.33,.66,.985)]; [put(b,[(*P[(i+1)%18],z+k*h),(*P[i],z+k*h),(*P[i],z+k*h+.8),(*P[(i+1)%18],z+k*h+.8)],[(0,0)]*4,(.07,.068,.065),.8,2) for k in(.33,.66,.985)]
for x,y,h,r in((980,-1900,96,4.2),(1010,-1935,96,4.2),(1500,-1350,72,3.4),(-900,-820,58,2.8),(-930,-845,41,2.8),(-1950,-1500,85,4),(1850,-820,60,3)): b=buf(x,y); z=ground(x,y); P0,P1=ring(x,y,r,12),ring(x,y,r*.62,12); [put(b,[(*P0[i],z-6),(*P0[(i+1)%12],z-6),(*P1[(i+1)%12],z+h),(*P1[i],z+h)],[(i,0),(i+1,0),(i+1,h),(i,h)],(.18,.11,.09),[.5,.5,.9,.9],2) for i in range(12)]
for x,y,w,d,h,hb in((-560,-560,42,15,46,.5),(640,-640,36,15,40,.35),(1080,-1150,46,16,52,.55),(-1230,-1050,50,16,44,.2),(-60,-1980,44,16,50,.3),(1700,-1700,60,18,58,.4),(-1800,-2250,60,18,52,.3)):          # offices from quieter years
    b=buf(x,y); z=ground(x,y); a=cy.uniform(-.5,.5); c=Vector((x,y)); u=Vector((math.cos(a),math.sin(a))); n=5; hs=[h*(1 if hb<.45 else max(.35,min(1,cy.gauss(.85,.25)))) for _ in range(n)]
    for i in range(n): q=c+u*((i+.5)/n-.5)*w; poly(b,rect(q.x,q.y,w/n,d,a),z-6,z+hs[i],(.24,.245,.24),0,(.45,1),True,(.09,.088,.085),hb if i in(1,2,3) else .1)
# ------------------------------------------------------------------ river, quays, bridges
CX=[x for x in range(-3900,4300,50)]; WAT=([],[],[],[],[]); WZ=-91.8
for x0,x1 in zip(CX,CX[1:]):
    y0,y1=RIV(x0),RIV(x1); put(WAT,[(x0,y0-78,WZ),(x1,y1-78,WZ),(x1,y1+78,WZ),(x0,y0+78,WZ)],[(x0,-78),(x1,-78),(x1,78),(x0,78)],(.05,.055,.055),1.,2); b=buf(x0,y0)
    for s in(1,-1):
        P=[(x0,y0+s*78,WZ-3),(x1,y1+s*78,WZ-3),(x1,y1+s*78,WZ+3.4),(x0,y0+s*78,WZ+3.4)]; put(b,P[::-1] if s<0 else P[::-1] if False else (P if s<0 else P[::-1]),[(x0,0),(x1,0),(x1,6),(x0,6)],(.20,.19,.17),[.5,.5,.9,.9],2); P=[(x0,y0+s*78,WZ+3.4),(x1,y1+s*78,WZ+3.4),(x1,y1+s*92,WZ+3.4),(x0,y0+s*92,WZ+3.4)]; put(b,P if s>0 else P[::-1],[(p[0],p[1]) for p in P],(.13,.128,.12),.9,2)
        if cy.random()<.8 and x0>-2200 and x0<2400: TREES.append((x0+cy.uniform(0,40),y0+s*88+(y1-y0)*.4,cy.uniform(3.,4.2)))
def bridge(x,kind_,gone=()):
    b=buf(x,RIV(x)); y0=RIV(x)-92; n=6; l=184/n; dk=WZ+9.5
    for i in range(n+1):
        y=y0+i*l
        if 0<i<n: poly(b,rect(x,y,11,3.4,0),WZ-3,dk,(.21,.20,.175),2,(.5,.9))
    for i in range(n):
        ya,yb=y0+i*l,y0+(i+1)*l
        if i in gone:
            s=1 if i==gone[0] else -1; P=[(x-5,ya+2,dk-1 if s>0 else WZ-1),(x+5,ya+2,dk-1 if s>0 else WZ-1),(x+5,yb-3,WZ-1 if s>0 else dk-1),(x-5,yb-3,WZ-1 if s>0 else dk-1)]; put(b,P,[(p[0],p[1]) for p in P],(.13,.128,.12),.9,2); put(b,[(*p[:2],p[2]-1.6) for p in P[::-1]],[(0,0)]*4,(.08,.078,.07),.4,2); [put(b,[P[k],P[m],(*P[m][:2],P[m][2]-1.6),(*P[k][:2],P[k][2]-1.6)][::t_],[(0,0)]*4,(.16,.15,.13),.7,2) for k,m,t_ in((0,3,1),(1,2,-1))]; continue
        poly(b,rect(x,(ya+yb)/2,10,l,0),dk-1.2,dk+.9,(.20,.19,.165),2,(.6,1),True,(.115,.112,.105))
        if kind_=='arch':
            for t in range(8):
                f0,f1=t/8,(t+1)/8; h=lambda f:dk-1.2-7*(1-math.sqrt(max(0,1-(2*f-1)**2)))
                for sx_,o in((-5,1),(5,-1)): P=[(x+sx_,ya+f0*l,dk-1.1),(x+sx_,ya+f1*l,dk-1.1),(x+sx_,ya+f1*l,h(f1)),(x+sx_,ya+f0*l,h(f0))]; put(b,P[::o],[(0,0)]*4,(.20,.19,.165),.75,2); put(b,P[::-o],[(0,0)]*4,(.12,.11,.10),.4,2)
        else:
            for sx_ in(-4.6,4.6):
                for t in range(4): f0,f1=t/4,(t+1)/4; lo,hi=dk+.9,dk+7.5; q=lambda f:(x+sx_,ya+f*l); [(put(b,[(*q(A0),z0),(*q(A0+.02),z0),(*q(A1+.02),z1),(*q(A1),z1)],[(0,0)]*4,(.075,.07,.065),1.,2),put(b,[(*q(A1),z1),(*q(A1+.02),z1),(*q(A0+.02),z0),(*q(A0),z0)],[(0,0)]*4,(.075,.07,.065),1.,2)) for A0,z0,A1,z1 in((f0,lo,(f0+f1)/2,hi),((f0+f1)/2,hi,f1-.02,lo))]
                poly(b,rect(x+sx_,(ya+yb)/2,.5,l*.86,0),dk+7.2,dk+8,(.075,.07,.065),2,(1,1))
bridge(430,'arch',(2,3)); bridge(-240,'arch'); bridge(1150,'truss'); bridge(-1250,'truss',(3,)); bridge(2150,'arch')
# trees along the big streets and on the slope below the parapet's houses
for _ in range(700):
    x,y=cy.uniform(-900,1100),-cy.uniform(88,330)
    if free(x,y): TREES.append((x,y,cy.uniform(3.5,6.5)))
print('city: blocks %d houses %d trees %d tris %d'%(NB[0],NB[1],len(TREES),sum(len(b[1]) for b in CB.values())))
