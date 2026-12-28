"""Houses of an old neutral city: brick or render over a stone-grey ground floor, real window openings, cornices, slate roofs with
dormers and chimneys. Read by district_blocks.py. No panel blocks, no lettering, nothing that belongs to one country."""
hr=random.Random(41)
# damage and soot live in fields; every wall vertex reads them on export. DMG: x y z radius strength. SOOTF: the same, but it climbs.
DMG=[]; SOOTF=[]
STYLE=dict(
 brick =dict(wall='brick', low='rustic', trim='stone',roof='hip',    win=(.5,.5,.78,.5),hood=True, quoin=True, bal='iron',every=5),
 render=dict(wall='render',low='render_lo',trim='stone',roof='mansard',win=(.52,.52),    hood=True, quoin=True, bal='iron',every=4),
 rose  =dict(wall='rose',  low='rustic', trim='cast', roof='flat',   win=(.86,.56,.56), hood=False,quoin=False,bal='solid',every=3),
 tower =dict(wall='rose',  low='rustic', trim='cast', roof='flat',   win=(.72,),        hood=False,quoin=False,bal=None,every=99),
 school=dict(wall='brick', low='rustic', trim='stone',roof='hip',    win=(.8,),         hood=True, quoin=True, bal=None,every=99))
LOW=.72; TOP=2.28; REV=.2            # window sill and head above the floor, depth of the opening
def bx(m,x0,y0,z0,x1,y1,z1,skip=()):
    x0,x1=sorted((x0,x1)); y0,y1=sorted((y0,y1)); z0,z1=sorted((z0,z1)); V=[(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0),(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)]; add(m,V,[f for i,f in enumerate(BF) if i not in skip])
class Side:
    """one face of a house in its own measure: u along the wall (east or north), z up, o outwards"""
    def __init__(s,k,x0,y0,x1,y1): s.k=k; s.b=(x0,y0,x1,y1); s.L=(x1-x0) if k in 'NS' else (y1-y0); s.back={'S':4,'N':2,'W':3,'E':5}[k]
    def p(s,u,z,o):
        x0,y0,x1,y1=s.b; return (x0+u,y0-o,z) if s.k=='S' else (x0+u,y1+o,z) if s.k=='N' else (x0-o,y0+u,z) if s.k=='W' else (x1+o,y0+u,z)
    def quad(s,m,u0,z0,u1,z1,o,uv=None,uv2=None,col=None):
        P=[(u0,z0),(u1,z0),(u1,z1),(u0,z1)]; T=uv
        if s.k in 'NW': P=P[::-1]; T=uv[::-1] if uv else None
        add(m,[s.p(a,b,o) for a,b in P],[(0,1,2,3)],T,uv2,col)
    def box(s,m,u0,z0,u1,z1,o0,o1,back=True): a=s.p(u0,z0,o0); b=s.p(u1,z1,o1); bx(m,*a,*b,skip=() if back else (s.back,))
    def cyl(s,m,u,z0,z1,o,r,n=6): cyl(m,s.p(u,z0,o),s.p(u,z1,o),r,n=n,cap=False)
def window(S,c,z,ww,h0,h1,near,war,style,bu,lit=False,o=0.):
    """opening, casement, glass with a room behind it (the shader paints the room). colour of the glass: how broken, seed, curtain, lamp"""
    r=hr.random(); st=1. if bu else 1. if r<war*.35 else hr.uniform(.45,.8) if r<war*.8 else .12 if r<war*1.5 else 0.; seed=hr.random(); cur_=0. if st>.9 else hr.choice((0,0,.35,.5,.65,.8,1.)); D=-REV+o; Z0,Z1=z+h0,z+h1; hw,hh=ww,(h1-h0)/2
    board=not bu and near and st>.4 and hr.random()<.42
    for q in(((c-ww,Z0,0),(c-ww,Z0,D),(c-ww,Z1,D),(c-ww,Z1,0)),((c+ww,Z0,D),(c+ww,Z0,0),(c+ww,Z1,0),(c+ww,Z1,D)),((c-ww,Z1,0),(c-ww,Z1,D),(c+ww,Z1,D),(c+ww,Z1,0)),((c-ww,Z0,D),(c-ww,Z0,0),(c+ww,Z0,0),(c+ww,Z0,D))):
        P=[S.p(*k) for k in q]; add('reveal',P if S.k in 'SE' else P[::-1],[(0,1,2,3)])
    S.quad('window',c-ww,Z0,c+ww,Z1,D-.02,[(-hw,-hh),(hw,-hh),(hw,hh),(-hw,hh)],(hw,hh),(st,seed,cur_,1. if lit else 0.))
    if not near: return st
    f='frame'; t=.055
    if st<.93 or hr.random()<.6:
        S.box(f,c-ww,Z0,c-ww+t,Z1,D-.01,D+.06,False); S.box(f,c+ww-t,Z0,c+ww,Z1,D-.01,D+.06,False); S.box(f,c-ww+t,Z1-t,c+ww-t,Z1,D-.01,D+.06,False); S.box(f,c-ww+t,Z0,c+ww-t,Z0+t*1.3,D-.01,D+.06,False)
        zt=Z0+(Z1-Z0)*.70; S.box(f,c-ww+t,zt-.03,c+ww-t,zt+.03,D-.01,D+.07,False)
        for q in((0,) if ww<.62 else (-ww/3,ww/3)): S.box(f,c+q-.03,Z0+t,c+q+.03,zt-.03,D-.01,D+.055,False)
        if ww<.62: S.box(f,c-.02,zt+.03,c+.02,Z1-t,D-.01,D+.045,False)
    if board:
        n=int((Z1-Z0)/.24); 
        for j in range(n):
            if hr.random()<.12: continue
            a=hr.uniform(-.03,.03); e=hr.uniform(0,.1); P=[S.p(c-ww-.06-e,Z0+j*.24+.02-a,.02),S.p(c+ww+.06+e*.5,Z0+j*.24+.02+a,.02),S.p(c+ww+.06+e*.5,Z0+j*.24+.22+a,.02),S.p(c-ww-.06-e,Z0+j*.24+.22-a,.02)]; Q=[S.p(c-ww-.06-e,Z0+j*.24+.02-a,.05),S.p(c+ww+.06+e*.5,Z0+j*.24+.02+a,.05),S.p(c+ww+.06+e*.5,Z0+j*.24+.22+a,.05),S.p(c-ww-.06-e,Z0+j*.24+.22-a,.05)]
            add('board',P+Q,BF if S.k in 'SE' else [q[::-1] for q in BF])
    elif st<.3 and hr.random()<.17:           # paper strips against the blast
        for a in(-1,1):
            for s_ in(-1,1):
                cc=c+s_*ww/2; w2=ww/2-.07; zb,zt=Z0+.1,Z0+(Z1-Z0)*.66; P=[(cc-a*w2,zb),(cc-a*w2+.05*a,zb),(cc+a*w2,zt),(cc+a*w2-.05*a,zt)]; V=[S.p(u,v,D-.008) for u,v in P]; add('tape',V,[(0,1,2,3),(3,2,1,0)])
    return st
def trim(S,c,z,ww,h0,h1,st):
    m=st['trim']; Z0,Z1=z+h0,z+h1; b=.13
    e=.006; S.box(m,c-ww-b-.05,Z0-.13,c+ww+b+.05,Z0-e,-.02,.13,False)                                     # sill
    if st['hood']: S.box(m,c-ww-b,Z0-e,c-ww-e,Z1+e,-.02,.05,False); S.box(m,c+ww+e,Z0-e,c+ww+b,Z1+e,-.02,.05,False); S.box(m,c-ww-b,Z1+e,c+ww+b,Z1+.2,-.02,.06,False); S.box(m,c-ww-b-.05,Z1+.2,c+ww+b+.05,Z1+.28,-.02,.15,False)
    else: S.box(m,c-ww-.1,Z1+e,c+ww+.1,Z1+.22,-.02,.03,False)
def balcony(S,c,z,kind,near):
    S.box('cast',c-1.25,z-.16,c+1.25,z,-.02,.95); [S.box('cast',c+e-.09,z-.5,c+e+.09,z-.16,-.02,.55) for e in(-.95,.95)]
    if kind=='solid': S.box('render_lo',c-1.25,z,c+1.25,z+.92,.85,.95); [S.box('render_lo',c+e,z,c+e+.1,z+.92,-.02,.85) for e in(-1.25,1.15)]; S.box('stone',c-1.3,z+.92,c+1.3,z+.99,.80,1.0); return
    for h in(.12,.95): S.box('iron',c-1.22,z+h,c+1.22,z+h+.035,.89,.925); [S.box('iron',c+e-.015,z+h,c+e+.015,z+h+.035,0,.9) for e in(-1.2,1.2)]
    if not near: return
    lean=hr.random()<.15
    for i in range(20):
        u=c-1.2+i*2.4/19; 
        if lean and hr.random()<.3: continue
        S.box('iron',u-.008,z+.12,u+.008,z+.97,.90,.916)
    for e in(-1.2,1.2): [S.box('iron',c+e-.008,z+.12,c+e+.008,z+.97,.1+j*.115,.116+j*.115) for j in range(7)]
    if hr.random()<.4: q=hr.uniform(-.8,.5); S.box(hr.choice(('wood','crate','cloth_b')),c+q,z,c+q+hr.uniform(.3,.6),z+hr.uniform(.3,.7),.25,.7)
def facade(S,base,fl,st,near=True,war=.2,burnt=(),blind=False,ent=False,skip=None,lamps=.0,ends=(1,1)):
    L=S.L; H=base+PL+fl*SH+.7; n=max(1,round(L/2.94)); w=L/n; U={0.,L}; Z={base+PL,H}; op=[]; sec=max(1,round(L/20.6)) if ent else 0; doors={int((i+.5)/sec*n) for i in range(sec)} if sec else set(); g1=base+PL+SH-.05
    if blind: cols=[]
    elif L<16: cols=[(L*.27,.5),(L*.73,.5)]
    else: cols=[((k+.5)*w,st['win'][k%len(st['win'])]) for k in range(n)]
    for i in range(int(L/3)+1): U.add(L*i/(int(L/3)+1))
    Z.add(g1); [Z.add(base+PL+s*SH) for s in range(1,fl)]
    for k,(c,ww) in enumerate(cols):
        U|={c-ww,c+ww}
        for s in range(fl):
            z=base+PL+s*SH; rect=(c-ww,z+LOW,c+ww,z+TOP)
            if skip and skip(c,z+LOW+.1): continue
            if k in doors and s==0: continue
            op.append((k,s,c,ww,z)); Z|={rect[1],rect[3]}
    if skip: U|=set(skip.u); Z|=set(skip.z)
    U=sorted(U); Z=sorted(Z); U=[a for i,a in enumerate(U) if i==0 or a-U[i-1]>1e-3]; Z=[a for i,a in enumerate(Z) if i==0 or a-Z[i-1]>1e-3]; I={}; V=[]; Fw={}
    def vi(i,j):
        if (i,j) not in I: I[i,j]=len(V); V.append(S.p(U[i],Z[j],0))
        return I[i,j]
    holes=[(c-ww,z+LOW,c+ww,z+TOP) for _,_,c,ww,z in op]
    for i in range(len(U)-1):
        for j in range(len(Z)-1):
            u,z=(U[i]+U[i+1])/2,(Z[j]+Z[j+1])/2
            if any(a<u<c_ and b<z<d for a,b,c_,d in holes) or (skip and skip(u,z)): continue
            q=(vi(i,j),vi(i+1,j),vi(i+1,j+1),vi(i,j+1)); Fw.setdefault(st['low'] if z<g1 else st['wall'],[]).append(q if S.k in 'SE' else q[::-1])
    for m,q in Fw.items(): add(m,V,q)
    # plinth, courses, cornice, corners
    def run(m,z0,z1,o,near_=True):
        cuts=[(0,L)]
        if skip and z0<skip.top: a,b=skip.u[0],skip.u[-1]; cuts=[(0,a),(b,L)]
        for a,b in cuts:
            k=max(1,round((b-a)/6)); [S.box(m,a+(b-a)*i/k-((o if S.k in 'SN' else -.02)*ends[0] if a==0 and i==0 else 0),z0,a+(b-a)*(i+1)/k+((o if S.k in 'SN' else -.02)*ends[1] if b==L and i==k-1 else 0),z1,-.02,o,False) for i in range(k)] if b-a>.05 else None
    run('plinth',base-8 if not skip else base-3,base+PL-.06,.07); run(st['trim'],base+PL-.06,base+PL+.04,.12); run(st['trim'],g1-.02,g1+.16,.09); run(st['trim'],g1+.16,g1+.22,.15)
    z=H; run(st['trim'],z-.62,z-.5,.07); run(st['trim'],z-.30,z-.16,.14); run(st['trim'],z-.16,z,.30)
    if near and st['roof']!='flat': [S.box(st['trim'],u,z-.46,u+.13,z-.30,-.02,.24,False) for u in[.1+i*.42 for i in range(int((L-.3)/.42)+1)]]
    if st['quoin']:
        for i in range(int((H-.7-g1)/.38)):
            a=.46 if i%2 else .30; zq=g1+.24+i*.38; [S.box(st['trim'],u0,zq,u1,zq+.33,-.02,.045,False) for u0,u1 in((-.045,a),(L-a,L+.045))]
    for _ in range(int(L*war*.30)): q=S.p(hr.uniform(0,L),hr.uniform(base+.5,H),0); DMG.append((*q,hr.uniform(1.2,3.6),hr.uniform(.45,1.)))
    for k,s,c,ww,z in op:
        bu=any(b[0]==S.k and abs(c-b[1])<b[3] and abs(s-b[2])<b[4] for b in burnt); 
        if bu: p=S.p(c,z+TOP,0); SOOTF.append((*p,1.5,1.)); DMG.append((*p,1.2,.5))
        window(S,c,z,ww,LOW,TOP,near,war,st,bu,hr.random()<lamps); 
        if near or st['hood']: trim(S,c,z,ww,LOW,TOP,st)
        if st['bal'] and s>0 and k%st['every']==2 and len(cols)>3 and k not in doors: balcony(S,c,z+.02,st['bal'],near)
    for k in doors:
        c=cols[k][0]
        if skip and skip(c,base+1.2): continue
        door(S,c,base,st)
    if near:
        for t in(.6,L*.335,L*.66,L-.6):
            if skip and skip(t,base+2): continue
            S.cyl('iron',t,base-.3,H-.1,.13,.05); [S.box('iron',t-.08,base+1+i*2.6,t+.08,base+1.06+i*2.6,-.02,.19) for i in range(int((H-base)/2.6))]
def door(S,c,base,st):
    """the common entrance: pilasters, a flat hood on brackets, two worn leaves, a light above, steps"""
    t=st['trim']; z=base+.12; S.box('dark',c-.75,z,c+.75,z+2.75,-.05,.012,False)
    for s in(-1,1): S.box(t,c+s*.78,z-.2,c+s*1.1,z+2.85,-.02,.16,False); S.box(t,c+s*.75,z+2.6,c+s*1.13,z+2.85,-.02,.24,False); a,b=sorted((s*.03,s*.74)); S.box('door',c+a,z,c+b,z+2.12,-.02,.05,False); S.box('door',c+a+.1,z+.2,c+b-.1,z+.85,.04,.075,False); S.box('door',c+a+.1,z+1.0,c+b-.1,z+1.9,.04,.075,False)
    S.box('frame',c-.75,z+2.12,c+.75,z+2.2,-.02,.07,False); S.quad('window',c-.72,z+2.2,c+.72,z+2.58,.03,[(-.72,-.19),(.72,-.19),(.72,.19),(-.72,.19)],(.72,.19),(.3,hr.random(),0,0)); S.box(t,c-1.3,z+2.85,c+1.3,z+3.02,-.02,.55); S.box(t,c-1.2,z+3.02,c+1.2,z+3.1,-.02,.42); S.box('stone',c-1.25,base-1.2,c+1.25,base+.12,-.02,.5); S.box('stone',c-1.45,base-1.2,c+1.45,base-.04,.5,.85); S.box('iron',c+.12,z+1.0,c+.16,z+1.15,.05,.12)
# ------------------------------------------------------------------ roofs
def roof(x0,y0,x1,y1,H,st,near,ends='hh',gone=(),every=3):
    """gone: bays where the slates and boards have burnt away and the rafters stand open"""
    lon=x1-x0>y1-y0; L=(x1-x0) if lon else (y1-y0); D=(y1-y0) if lon else (x1-x0); P=lambda u,v,z:(x0+u,y0+v,z) if lon else (x0+v,y0+u,z); n=max(2,round(L/2.94)); w=L/n; flip=not lon
    def poly(m,Q): add(m,[P(*q) for q in Q],[tuple(range(len(Q)))[::-1] if flip else tuple(range(len(Q)))])
    def slab(m,u0,v0,z0,u1,v1,z1): a,b=P(u0,v0,z0),P(u1,v1,z1); bx(m,*a,*b)
    def stack(u,v,z,h=1.9):
        slab('brick',u-.62,v-.36,z-1.6,u+.62,v+.36,z+h); slab('stone',u-.70,v-.44,z+h,u+.70,v+.44,z+h+.12); [cyl('pot',P(u+q,v,z+h+.1),P(u+q,v,z+h+.1+hr.uniform(.35,.6)),.11,.09,8) for q in(-.4,0,.4) if hr.random()<.8]
    if st['roof']=='flat':
        slab('tar',.3,.3,H,L-.3,D-.3,H+.06); [slab(st['wall'],*q) for q in((0,0,H,L,.3,H+.75),(0,D-.3,H,L,D,H+.75),(0,.3,H,.3,D-.3,H+.75),(L-.3,.3,H,L,D-.3,H+.75))]; [slab('cast',*q) for q in((-.06,-.06,H+.75,L+.06,.36,H+.85),(-.06,D-.36,H+.75,L+.06,D+.06,H+.85),(-.06,.36,H+.75,.36,D-.36,H+.85),(L-.36,.36,H+.75,L+.06,D-.36,H+.85))]
        for i in range(max(1,int(L/19))): u=(i+.5)*L/max(1,int(L/19)); slab(st['wall'],u-1.6,D/2-1.4,H,u+1.6,D/2+1.4,H+2.5); slab('cast',u-1.75,D/2-1.55,H+2.5,u+1.75,D/2+1.55,H+2.64); stack(u+4.5,D/2,H+1.6,.6)
        return
    e=.42; man=st['roof']=='mansard'; hd=D/2; tn=.74; rise=2.5; inset=1.05
    def prof(t): # height over the eaves at distance t from them
        return (t/inset*rise if t<inset else rise+(t-inset)*.24) if man else t*tn
    cutA,cutB=ends[0]=='h',ends[1]=='h'; T=[-e,inset,hd] if man else [-e,hd*.5,hd]
    lim=lambda u:min(hd,u+e if cutA else 99,L-u+e if cutB else 99)
    X=[-e if cutA else 0.]+[k*w for k in range(1,n)]+[L+e if cutB else L]
    if cutA: X=sorted(set(X+[hd-e]+([inset-e] if man else [])))
    if cutB: X=sorted(set(X+[L-hd+e]+([L-inset+e] if man else [])))
    for a,b in zip(X,X[1:]):
        if b-a<1e-4: continue
        k=int(((a+b)/2)//w)
        for sd in(0,1):
            V=lambda u,t:(u,(t if sd==0 else D-t),H+prof(max(t,0))+(t*tn if t<0 and not man else t*.4 if t<0 else 0))
            open_=k in gone and lim(a)>hd-.01 and lim(b)>hd-.01
            if open_:
                for j in range(4):
                    u=a+(b-a)*(j+.3)/4; 
                    if hr.random()<.2: continue
                    te=hd if hr.random()<.6 else hr.uniform(1.5,hd-1); p,q=Vector(P(*V(u,-e))),Vector(P(*V(u,te))); cyl('char',p,q,.09,.08,4)
                if hr.random()<.7: p,q=Vector(P(*V(a,hd*.5))),Vector(P(*V(b,hd*.5))); cyl('char',p,q,.09,.09,4)
                poly('dark',[(a,0,H+.02),(b,0,H+.02),(b,D,H+.02),(a,D,H+.02)]) if sd==0 else None
                if hr.random()<.5: Q=[V(a,-e),V(b,-e),V(b,1.),V(a,hr.uniform(.6,1.8))]; poly('slate',Q if sd==0 else Q[::-1])
                continue
            for t0,t1 in zip(T,T[1:]):
                A=min(t1,lim(a)-e if lim(a)<hd else t1); B=min(t1,lim(b)-e if lim(b)<hd else t1)
                if max(A,B)<=t0+1e-4: continue
                Q=[V(a,t0) if A>=t0 else V(a,A),V(b,t0) if B>=t0 else V(b,B),V(b,max(B,t0) if B>t0 else B),V(a,max(A,t0) if A>t0 else A)]; R_=[]; [R_.append(q) for q in Q if not R_ or math.dist(q,R_[-1])>1e-3]
                if len(R_)>2 and math.dist(R_[0],R_[-1])<1e-3: R_=R_[:-1]
                if len(R_)>2: poly('slate' if not man or t0<inset-.1 else 'tar',R_ if sd==0 else R_[::-1])
    for on,sg,u0 in((cutA,1,0.),(cutB,-1,L)):
        if on:
            for t0,t1 in zip(T,T[1:]):
                hz=lambda t:H+prof(max(t,0))+(t*tn if t<0 and not man else t*.4 if t<0 else 0); Q=[(u0+sg*t0,D-t0,hz(t0)),(u0+sg*t0,t0,hz(t0)),(u0+sg*t1,t1,hz(t1)),(u0+sg*t1,D-t1,hz(t1))]
                if D-2*t1<1e-3: Q=Q[:3]
                poly('slate' if not man or t0<inset-.1 else 'tar',Q if sg>0 else Q[::-1])
        else: # a gable of brick, a little higher than the slates
            Q=[(u0,0,H)]+[(u0,t,H+prof(t)+.12) for t in([0.]+T[1:])]+[(u0,D-t,H+prof(t)+.12) for t in(T[1:-1][::-1]+[0.])]+[(u0,D,H)]; poly(st['wall'],Q if sg<0 else Q[::-1]); poly(st['wall'],[(u+sg*.3,v,z) for u,v,z in (Q[::-1] if sg<0 else Q)]); 
            for q0,q1 in zip(Q[1:],Q[2:-1]): poly('stone',[q for q in((q0 if sg<0 else q1),(q1 if sg<0 else q0),((q1 if sg<0 else q0)[0]+sg*.3,)+(q1 if sg<0 else q0)[1:],((q0 if sg<0 else q1)[0]+sg*.3,)+(q0 if sg<0 else q1)[1:])][::-1])
    # gutters, ridge
    for v,s in((-e-.02,0),(D+e+.02,1)): z=H-(e*tn if not man else e*.4)-.02; cyl('iron',P(-e if cutA else 0,v,z),P(L+e if cutB else L,v,z),.075,n=6)
    if not man: cyl('pot',P(hd if cutA else 0,hd,H+hd*tn+.02),P(L-hd if cutB else L,hd,H+hd*tn+.02),.1,n=6)
    # dormers
    for k in range(n):
        u=(k+.5)*w
        if k in gone or (not man and k%every!=1) or u<(hd+1 if cutA and not man else 1.6) or u>L-(hd+1 if cutB and not man else 1.6): continue
        for sd in(0,1):
            hw=.62; t=.28 if man else 1.05; z0=H+(.35 if man else t*tn-.05); h=1.55; tb=inset+1.2 if man else min(hd,t+(h+.1)/tn); v=lambda q:q if sd==0 else D-q; sg=1 if sd==0 else -1
            fr=lambda a,b:[P(u+a,v(t),b) for a,b in ()]
            S_=Side('S' if lon and sd==0 else 'N' if lon else 'W' if sd==0 else 'E',*( (x0+u-hw,y0+v(t),x0+u+hw,y0+v(t)) if lon else (x0+v(t),y0+u-hw,x0+v(t),y0+u+hw)))
            for a,b in((0,.12),(2*hw-.12,2*hw)): S_.box('frame',a,z0,b,z0+h,-.12,0)
            S_.box('frame',0,z0+h-.12,2*hw,z0+h,-.12,0); S_.box('frame',0,z0,2*hw,z0+.12,-.12,.04)
            S_.quad('window',.12,z0+.12,2*hw-.12,z0+h-.12,-.08,[(-hw+.12,-h/2+.12),(hw-.12,-h/2+.12),(hw-.12,h/2-.12),(-hw+.12,h/2-.12)],(hw-.12,h/2-.12),(hr.choice((0,0,.12,.6,1.)),hr.random(),hr.choice((0,.5)),0))
            if near: S_.box('frame',hw-.025,z0+.12,hw+.025,z0+h-.12,-.09,-.03,False)
            for a in(-hw,hw): Q=[(u+a,v(t),z0-.4),(u+a,v(t),z0+h),(u+a,v(tb),z0+h),(u+a,v(tb),z0-.4)]; poly('slate',Q if (a<0)==(sd==0) else Q[::-1])
            pk=z0+h+.42
            for a,s in((-hw-.12,1),(hw+.12,-1)): Q=[(u+a,v(t-.14),z0+h-.06),(u,v(t-.14),pk),(u,v(tb+.6),pk),(u+a,v(tb+.6),z0+h-.06)]; poly('slate',Q if (s>0)!=(sd==0) else Q[::-1]); 
            Q=[(u-hw,v(t),z0+h),(u+hw,v(t),z0+h),(u,v(t),pk-.05)]; poly('frame',Q if sd==0 else Q[::-1])
    top=H+(rise+(hd-inset)*.24 if man else hd*tn)
    for i in range(max(1,int(L/10))):
        u=(i+.5)*L/max(1,int(L/10))
        if int(u//w) in gone and hr.random()<.5: continue
        if hd-1<u<L-hd+1: stack(u,hd+(.9 if i%2 else -.9),top-.3,1.5)
def house(name,x0,y0,x1,y1,fl,style,base,ent='',near=True,hall=False,war=.18,burnt=(),nocol=False,blind='',ends='hh',gone=(),lamps=0.):
    cur[0]=name; st=STYLE[style]; H=base+PL+fl*SH+.7; so=near and not nocol
    if so and not hall: box(None,x0,y0,base-8,x1,y1,H,True)
    if so and hall: [box(None,*q,True) for q in((x0,y0,-6,65.4,y1,H),(73.2,y0,-6,x1,y1,H),(68.6,y0,3.9,73.2,y1,H),(65.4,y0,9.2,68.6,y1,H),(65.4,126.47,-6,69.2,y1,9.3),(72.6,126.47,-6,73.2,y1,4),(65.4,129.75,-6,73.2,y1,4))]
    for k in 'NSEW':
        S=Side(k,x0,y0,x1,y1); sk=None
        if hall and k=='S':
            sk=lambda u,z:65.3<x0+u<73.3 and z<(6.5 if x0+u<68.6 else 3.95); sk.u=(65.3-x0,68.6-x0,73.3-x0); sk.z=(3.95,6.5); sk.top=3.0
        q=(0,0) if k in blind and k in 'SN' else (int('S' not in blind),int('N' not in blind)) if k in 'EW' else (1,1); facade(S,base,fl,st,near,war,burnt,k in blind,k==ent,sk,lamps,q)
    roof(x0,y0,x1,y1,H,st,near,ends,gone)
# ------------------------------------------------------------------ a house torn open
def brickset(m,p,n,sx,sy,sz):
    for _ in range(n): obox(m,(p[0]+hr.uniform(-sx,sx),p[1]+hr.uniform(-sy,sy),p[2]+hr.uniform(-sz,sz)),(.25,.12,.075),(hr.uniform(-.25,.25),hr.uniform(-.2,.2),hr.choice((0,1.57))+hr.uniform(-.2,.2)))
def ruin(name,x0,y0,x1,y1,base,fl,front,back,along='y',near=True,furn=True,pile=True,foot=8,style='render'):
    """front/back: how many storeys still stand, bay by bay. Papered rooms, timber floors, chimney breasts, broken edges of brick."""
    cur[0]=name; st=STYLE[style]; W_=st['wall']; n=len(front); L=(y1-y0) if along=='y' else (x1-x0); D=(x1-x0) if along=='y' else (y1-y0); w=L/n; hd=D/2; TH=.34
    Q=(lambda u,v,z:(x0+v,y0+u,z)) if along=='y' else (lambda u,v,z:(x0+u,y0+v,z))
    def b(m,u0,v0,z0,u1,v1,z1,col=False):
        a,c=Q(u0,v0,z0),Q(u1,v1,z1)
        if m: bx(m,*a,*c)
        if col: box(None,*a,*c,True)
    top=lambda k,d:(front,back)[d][k] if 0<=k<n else 0; b('plinth',-.06,-.06,base-foot,L+.06,D+.06,base+PL-.02,near)
    def teeth(u,v0,v1,z0,z1,side):           # a wall broken off: courses of brick that end at different lengths
        z=z0
        while z<z1: h=hr.choice((.15,.225,.3)); l=hr.uniform(0,.5)**1.4; b(W_,u,v0,z,u+side*(l+.03),v1,min(z+h,z1)); z+=h
    for d in(0,1):
        a,o=(0,hd) if d==0 else (hd,D)
        for k in range(n):
            t=top(k,d); wal=INNER[(k*3+d*5)%4]; q=k*w
            for s in range(t):
                z=base+PL+s*SH; last=s==t-1; gl,gr=top(k-1,d)<=s,top(k+1,d)<=s; ai,oi=(a+TH,o) if d==0 else (a,o-TH)
                if s>0:
                    b('floorwood',q,ai,z-.05,q+w,oi,z); 
                    if near: [b('joist',q+w*(j+.5)/6-.04,ai-(.0 if d==0 else 0),z-.24,q+w*(j+.5)/6+.04,oi+(hr.uniform(-.2,.5) if last else 0)*(1 if d==0 else 0),z-.05) for j in range(6)]
                    b('in_plaster',q,ai,z-.27,q+w,oi,z-.24)
                for e,u in((0,q),(1,q+w)):    # cross walls
                    if e==1 and not gr: continue
                    ua,ub=(u-(0 if gl else .055),u+.055) if e==0 else (u-.055,u)
                    if (gl if e==0 else gr) or last:
                        m=7
                        for i in range(m): h=SH*(hr.uniform(.3,1.) if last else 1.); b(wal,ua,ai+(oi-ai)*i/m,z,ub,ai+(oi-ai)*(i+1)/m,z+h-.27)
                    else: b(wal,ua,ai,z,ub,oi,z+SH-.27)
                if k%2==0: v=(ai+oi)/2; b('brick',q+.05,v-.75,z,q+.42,v+.75,z+SH-.0); b('stone',q+.42,v-.6,z,q+.5,v-.42,z+1.05); b('stone',q+.42,v+.42,z,q+.5,v+.6,z+1.05); b('stone',q+.42,v-.7,z+1.05,q+.6,v+.7,z+1.13); b('dark',q+.415,v-.42,z,q+.43,v+.42,z+.95)
                va,vb=(hd-.05,hd+(0 if top(k,1)>s else .05)) if d==0 else (hd-(0 if top(k,0)>s else .05),hd+.05); b(wal,q,va,z,q+w*.3,vb,z+SH-.27); b(wal,q+w*.3+.85,va,z,q+w,vb,z+SH-.27); b(wal,q+w*.3,va,z+2.05,q+w*.3+.85,vb,z+SH-.27)
                f0,f1=(0,TH) if d==0 else (D-TH,D); i0,i1=(TH,TH+.02) if d==0 else (D-TH-.02,D-TH); ww=.52; c=q+w/2; zt=z+SH if not last else z+SH-hr.uniform(0,.5)
                if not(last and hr.random()<.35):
                    for m,p0,p1,g_ in((W_,f0,f1,0),(wal,i0,i1,.0)): b(m,q,p0,z-.24 if g_==0 and m==W_ else z,q+w,p1,z+LOW); b(m,q,p0,z+LOW,c-ww,p1,z+TOP); b(m,c+ww,p0,z+LOW,q+w,p1,z+TOP); b(m,q,p0,z+TOP,q+w,p1,zt)
                    v0,v1=(-.1,.02) if d==0 else (D-.02,D+.1); b('stone',c-ww-.18,v0,z+LOW-.13,c+ww+.18,v1,z+LOW+.006); b('stone',c-ww-.13,v0+.04 if d==0 else v0,z+TOP-.006,c+ww+.13,v1 if d==0 else v1-.04,z+TOP+.2)
                    fr=(TH-.1,TH-.04) if d==0 else (D-TH+.04,D-TH+.1); b('frame',c-ww,fr[0],z+LOW,c-ww+.06,fr[1],z+TOP); b('frame',c+ww-.06,fr[0],z+LOW,c+ww,fr[1],z+TOP); b('frame',c-ww,fr[0],z+TOP-.06,c+ww,fr[1],z+TOP)
                    if hr.random()<.4: P_=Q(c,f0 if d==0 else f1,z+TOP); SOOTF.append((*P_,1.7,1.))
                    if gl: teeth(q,f0,f1,z-.24,zt,-1)
                    if gr: teeth(q+w,f0,f1,z-.24,zt,1)
                    if last: [b(W_,q+w*i/8,f0,zt-.05,q+w*(i+1)/8,f1,zt+hr.choice((0,.075,.15,.3))) for i in range(8)]
                else: brickset(W_,Q(c,(f0+f1)/2,z+.1),14,w/2 if along!='y' else .2,w/2 if along=='y' else .2,.08); b(W_,q,f0,z-.24,q+w,f1,z+hr.uniform(.05,.4))
                if furn and hr.random()<.7:
                    r=hr.random(); v=ai+1.2 if d else oi-1.3
                    if r<.3: b('mattress',q+.6,v-.5,z+.28,q+2.5,v+.4,z+.48); b('iron',q+.55,v-.5,z,q+.6,v+.4,z+1.0); b('iron',q+2.5,v-.5,z,q+2.55,v+.4,z+.7); [b('iron',q+.6,v+e,z+.24,q+2.5,v+e+.04,z+.28) for e in(-.5,.36)]
                    elif r<.55: b('in_wood',q+.6,v-.3,z,q+1.6,v+.3,z+1.9); b('dark',q+.62,v-.305,z+.05,q+1.1,v-.30,z+1.85)
                    elif r<.8: b('in_wood',q+.8,v-.45,z+.72,q+2.0,v+.45,z+.76); [b('in_wood',q+.8+e*1.14,v-.45+f*.84,z,q+.86+e*1.14,v-.39+f*.84,z+.72) for e in(0,1) for f in(0,1)]
                    else: [b('radiator',q+.7+i*.08,(ai+.08 if d==0 else oi-.2),z+.12,q+.75+i*.08,(ai+.2 if d==0 else oi-.08),z+.72) for i in range(10)]
            if t>0:
                z=base+PL+t*SH
                for i in range(5):
                    if hr.random()<.75: v=a+(o-a)*(i+hr.random())/5; l=hr.uniform(.4,1.1)*w; p=Vector(Q(k*w,v,z-.12)); e=Vector(Q(k*w+l,v+hr.uniform(-.2,.2),z-.12-hr.choice((0,0,.3,1.1)))); cyl('char' if hr.random()<.5 else 'joist',p,e,.06,.055,4)
                if t<fl and hr.random()<.7: v=(a+o)/2; P_=Q(k*w+w/2,v,z-1.); obox('floorwood',P_,(w*.8,2.2,.06),(hr.uniform(.6,1.)*hr.choice((-1,1)),hr.uniform(-.25,.25),0)); 
            if near and t>0: b(None,k*w,a,base-1,k*w+w,o,base+PL+t*SH,True)
    # a stack that did not fall
    ks=[k for k in range(n) if max(front[k],back[k])<fl and max(front[k],back[k])>0 and k%2==0]
    if ks and near: k=ks[-1]; z=base+PL+max(front[k],back[k])*SH; b('brick',k*w+.05,hd-.6,z-1,k*w+.62,hd+.6,base+PL+fl*SH+2.4); b('stone',k*w-.02,hd-.68,base+PL+fl*SH+2.4,k*w+.69,hd+.68,base+PL+fl*SH+2.52); DMG.append((*Q(k*w,hd,z),3,.6))
    if not pile: return
    lo=[k for k in range(n) if front[k]<fl-1 or back[k]<fl-1]
    if lo: u=(lo[0]+lo[-1]+1)/2*w; r=(lo[-1]-lo[0]+1)*w/2; P_=Q(u,hd,0); R=(D*.5+3.2,r*.95+1.6) if along=='y' else (r*.95+1.6,D*.5+3.2); heap(P_[0],P_[1],*R,2.3 if near else 2.4,int(34*r) if near else int(8*r),W_,near)
def heap(x,y,rx,ry,h,n,wall='brick',near=True,z=None,col=True):
    """fallen house: a mound of broken brick and mortar, on it loose bricks, wall pieces, beams, pipes"""
    if z is None: RUBBLE_AT.append((x,y,max(rx,ry)))
    N=22; M=9; ph=[hr.uniform(0,6.28) for _ in range(6)]; gz=(lambda X,Y:g(X,Y)) if z is None else (lambda X,Y:z)
    def top(a,q): k=max(0,1-q*q); return h*(k**1.25)*(.74+.26*math.sin(3*a+ph[0]+q*4)+.2*math.sin(7*a+ph[1]-q*6))+.10*math.sin(17*a+q*23+ph[2])*k-.12*(1-k)
    V=[]; F=[]
    for i in range(M+1):
        q=i/M
        for j in range(N): a=j/N*6.2832; e=1+.13*math.sin(2*a+ph[3])+.09*math.sin(5*a+ph[4]); X=x+math.cos(a)*rx*q*e; Y=y+math.sin(a)*ry*q*e; V.append((X,Y,gz(X,Y)+top(a,q)+(hr.uniform(-.09,.09) if 0<i<M else 0)))
    for i in range(M):
        for j in range(N): F.append((i*N+j,(i+1)*N+j,(i+1)*N+(j+1)%N,i*N+(j+1)%N))
    add('rubble',V,F)
    if col: solid([(a,b,c-.08) for a,b,c in V],F)
    for i in range(n):
        a=hr.uniform(0,6.283); q=hr.random()**.65*1.08; X=x+math.cos(a)*rx*q; Y=y+math.sin(a)*ry*q; Z=gz(X,Y)+max(0,top(a,min(q,1))); r=hr.random(); R=(hr.uniform(-.7,.7),hr.uniform(-.7,.7),hr.uniform(0,3.14))
        if r<.70: [obox(hr.choice((wall,'brick','brick','mortar')),(X+hr.uniform(-.4,.4),Y+hr.uniform(-.4,.4),Z+.05),(.25,.12,.075),(hr.uniform(-.6,.6),hr.uniform(-.6,.6),hr.uniform(0,3.14))) for _ in range(3 if near else 1)]
        elif r<.80: obox(wall,(X,Y,Z+.1),(hr.uniform(.6,1.5),hr.uniform(.4,1.0),.34),R,near and col)
        elif r<.86: obox('stone',(X,Y,Z+.1),(hr.uniform(.5,1.2),.22,.2),R,near and col)
        elif r<.96: l=hr.uniform(1.2,3.4); obox(hr.choice(('joist','char','char')),(X,Y,Z+.25),(l,.1,.16),(R[0]*.4,R[1]*.8,R[2]),near and col)
        else: cyl('rust',(X,Y,Z),(X+hr.uniform(-1,1),Y+hr.uniform(-1,1),Z+hr.uniform(.3,1.2)),.025,n=5)
