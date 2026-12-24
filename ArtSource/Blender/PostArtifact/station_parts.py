"""Memory Station: structure and services of the electrical gallery and the door hall.
   blender -b --factory-startup --python station_parts.py -- <root>      writes Models/Sta_Shell.fbx and Models/Sta_Parts.fbx
Shell pieces are in world metres (x = Unity x, y = Unity z). Parts are repeated by the Unity builder; the pitch is half a bay (1.65 m)."""
import sys,os,math,random,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy; from mathutils import Vector as V
from stkit import *; import station_equip as E
ROOT=sys.argv[sys.argv.index('--')+1:][0]; OUT=ROOT+'/Assets/PostArtifact/Station/Models'; t0=time.time(); PI=math.pi; P=1.65
def shell():
    L=[]; X0,X1,XE=44.5,61.,75.; Y0,Y1=284.5,290.5; H0,H1=283.5,291.5; h,hh=4.6,4.6
    f=Mod('Floor')
    def fl(x0,x1,y0,y1):
        nx,ny=max(1,round((x1-x0)/2.2)),max(1,round((y1-y0)/2.))
        for i in range(nx):
            for j in range(ny): a,b,c,d=x0+(x1-x0)*i/nx,x0+(x1-x0)*(i+1)/nx,y0+(y1-y0)*j/ny,y0+(y1-y0)*(j+1)/ny; f.quad((a,c,0),(b,c,0),(b,d,0),(a,d,0),'floor')
    fl(X0,X1,Y0,Y1); fl(X1,XE,H0,H1); f.quad((51.75,284.2,0),(53.65,284.2,0),(53.65,Y0,0),(51.75,Y0,0),'floor')
    for c,s in ((64.8,1),(70.6,1),(64.8,-1),(70.6,-1)): a,b=sorted((H1 if s>0 else H0,(H1 if s>0 else H0)+s*.36)); f.quad((c-.72,a,0),(c+.72,a,0),(c+.72,b,0),(c-.72,b,0),'floor')
    f.quad((XE,286.78,0),(76.6,286.78,0),(76.6,288.22,0),(XE,288.22,0),'floor'); L.append(f)
    def wall(name,x0,x1,y,s,z1,mat,holes=()):
        """wall facing s along y; holes = (x0, x1, height, depth): cast recesses with splayed edges"""
        m=Mod(name); N=V((0,s,0))
        def q(a,b,c,d,yy=y): p=((a,yy,c),(b,yy,c),(b,yy,d),(a,yy,d)); m.quad(*(p if s<0 else p[::-1]),mat)
        x=x0
        def span(a,b,z=0.):
            n=max(1,round((b-a)/3.3)); 
            for i in range(n): q(a+(b-a)*i/n,a+(b-a)*(i+1)/n,z,z1)
        for a,b,hz,dp,*thru in holes:
            span(x,a); q(a,b,hz,z1)
            if not thru: q(a,b,0,hz,y-s*dp)
            for xx,sg in ((a,1),(b,-1)): p=((xx,y,0),(xx,y-s*dp,0),(xx,y-s*dp,hz),(xx,y,hz)); n=(V(p[1])-V(p[0])).cross(V(p[3])-V(p[0])); m.quad(*(p if n.x*sg>0 else p[::-1]),mat)
            p=((a,y,hz),(b,y,hz),(b,y-s*dp,hz),(a,y-s*dp,hz)); n=(V(p[1])-V(p[0])).cross(V(p[3])-V(p[0])); m.quad(*(p if n.z<0 else p[::-1]),mat); x=b
        span(x,x1); L.append(m); return m
    wall('Wall_Gallery_S',X0,X1,Y0,1,h,'wall',((51.75,53.65,2.3,.3,1),)); n_=Mod('Wall_Gallery_N'); face(n_,'y',Y1,-1,X0,X1,0,h,'wall',[(56.,59.2,0,3.)]); L.append(n_)   # opening to the transformer bay
    D=((64.08,65.52,2.42,.36),(69.88,71.32,2.42,.36)); wall('Wall_Hall_S',X1,XE,H0,1,hh,'wall',D); wall('Wall_Hall_N',X1,XE,H1,-1,hh,'wall',D)
    e=Mod('Wall_380')     # board-formed end wall with the opening for door 380, 0.6 m thick
    def ex(a,b,c,d,x=XE,m=e,mat='board',s=-1): p=((x,a,c),(x,b,c),(x,b,d),(x,a,d)); m.quad(*(p if s>0 else p[::-1]),mat)
    ex(H0,286.78,0,hh); ex(288.22,H1,0,hh); ex(286.78,288.22,2.42,hh)
    for y,s in ((286.78,1),(288.22,-1)): p=((XE,y,0),(XE+.6,y,0),(XE+.6,y,2.42),(XE,y,2.42)); n=(V(p[1])-V(p[0])).cross(V(p[3])-V(p[0])); e.quad(*(p if n.y*s>0 else p[::-1]),'board')
    e.quad((XE,288.22,2.42),(XE+.6,288.22,2.42),(XE+.6,286.78,2.42),(XE,286.78,2.42),'board'); L.append(e)
    w=Mod('Wall_West'); face(w,'x',X0,1,Y0,Y1,0,h,'board',[(284.8,290.2,0,2.9)]); L.append(w)   # opening to the pump hall
    c=Mod('Ceiling')
    for a,b,y0,y1,z in ((X0,X1,Y0,Y1,h),(X1,XE,H0,H1,hh)):
        n=round((b-a)/3.3)
        for i in range(n): p,q=a+(b-a)*i/n,a+(b-a)*(i+1)/n; c.quad((p,y1,z),(q,y1,z),(q,y0,z),(p,y0,z),'ceil')
    L.append(c)
    g=Mod('Gallery_Mouth')   # where the gallery opens into the hall: returns, a lintel, steel edge protection
    for a,b in ((H0,Y0),(Y1,H1)): g.quad((X1,b,0),(X1,a,0),(X1,a,hh),(X1,b,hh),'wall') if False else ex(a,b,0,hh,X1,g,'wall',1)
    L.append(g)
    pr=Mod('Hall_Piers')
    for x in (61.9,67.7,73.4):
        for y0,y1,sk in ((H1-.42,H1,'+y'),(H0,H0+.42,'-y')): pr.box(x-.32,x+.32,y0,y1,0,hh,'pier',.028,'-z+z'+sk)
        pr.box(x-.28,x+.28,H0+.42,H1-.42,4.28,hh,'pier',.028,'+z-y+y')
    L.append(pr); return L
# ------------------------------------------------------------------------------------------------ steel
def bay(l):
    """portal frame of the gallery: two H columns, one I beam, haunches, base plates. Local y 0..6 between the walls"""
    m=Mod('Bay_Frame',l); a,t,b=.18,.014,.0095; h=4.2
    I=lambda w,d,tf,tw:[(-w/2,0),(w/2,0),(w/2,tf),(tw/2+.012,tf),(tw/2,tf+.012),(tw/2,d-tf-.012),(tw/2+.012,d-tf),(w/2,d-tf),(w/2,d),(-w/2,d),(-w/2,d-tf),(-tw/2-.012,d-tf),(-tw/2,d-tf-.012),(-tw/2,tf+.012),(-tw/2-.012,tf),(-w/2,tf)]
    for y,s in ((0.,1),(6.,-1)):
        m.extr([(p[0],p[1]*1.0) for p in I(a,a,t,b)],(0,y,.02),(0,y,h),(0,s,0),'beam',(0,0)); y0,y1=sorted((y,y+s*.27)); m.box(-.15,.15,y0,y1,0,.02,'beam',.003,'-z')
        for x in (-.115,.115): m.bolt((x,y+s*.225,.02),(0,0,1),.012,.016); m.rod((x,y+s*.225,.03),(x,y+s*.225,.062),.008)
        for z in (h-.012,h-.42): m.box(-a/2+.006,a/2-.006,*sorted((y+s*t,y+s*(a-t))),z-.012,z,'beam',.001)
        k=[(y+s*a,h-.40),(y+s*(a+.42),h),(y+s*a,h)]; w=.005      # haunch
        for x,n in ((-w,-1),(w,1)): p=[(x,q[0],q[1]) for q in k]; nn=(V(p[1])-V(p[0])).cross(V(p[2])-V(p[0])).x; m.part(); m.poly(p if nn*n>0 else p[::-1],[V((n,0,0))]*3,[(q[1],q[2]) for q in p],'beam')
        q0,q1=V((0,k[0][0],k[0][1])),V((0,k[1][0],k[1][1])); d=(q1-q0).normalized(); up=V((1,0,0)).cross(d)*s; m.extr([(-.075,-.012),(.075,-.012),(.075,0),(-.075,0)],q0,q1,-up if up.z>0 else up,'beam')
    m.extr(I(.18,.40,.014,.009),(0,0,h),(0,6,h),(0,0,1),'beam',(0,0))
    for y in (.75,2.25,3.75,5.25):       # web stiffeners
        for s in (-1,1): m.box(*sorted((s*.005,s*.086)),y-.005,y+.005,h+.014,h+.386,'beam',0)
    return m
# ------------------------------------------------------------------------------------------------ cable trays
def strut(m,x0,x1,y0,y1,z,axis='y',w=.041):
    """slotted strut channel, open side up"""
    t=.0025; pr=[(-w/2,0),(w/2,0),(w/2,w),(w/2-.009,w),(w/2-.009,w-t),(w/2-t,w-t),(w/2-t,t),(-w/2+t,t),(-w/2+t,w-t),(-w/2+.009,w-t),(-w/2+.009,w),(-w/2,w)]
    if m.lod: pr=[(-w/2,0),(w/2,0),(w/2,w),(-w/2,w)]
    a,b=((x0,y0,z),(x0,y1,z)) if axis=='y' else ((x0,y0,z),(x1,y0,z)); m.extr(pr,a,b,(0,0,1),'galv')
def hanger(m,x,y,w,z,top):
    """trapeze: strut on two threaded rods with nuts"""
    strut(m,x,x,y-w/2-.075,y+w/2+.075,z-.041)
    for s in (-1,1):
        q=y+s*(w/2+.045); m.rod((x,q,z-.075),(x,q,top),.005)
        if not m.lod:
            for zz,n in ((z-.041,-1),(z+.0,1)): m.box(x-.02,x+.02,q-.02,q+.02,*sorted((zz,zz+n*.004)),'steel',0); m.lathe([(.0095,.004),(.0095,.012),(.0075,.0135),(.005,.0135)],(x,q,zz),(0,0,n),'steel',6,True)
            m.lathe([(.022,0),(.022,.006),(.012,.022),(.005,.022)],(x,q,top),(0,0,-1),'steel',12)
PAL=dict(blk=0,gry=1,blu=2,org=3,red=4,grn=5,wht=6,brn=7)
def cables(m,w,z,spec,seed,L=P):
    """bundle that starts and ends at the same places in every variant, and wanders between"""
    r=random.Random(seed)
    for off,lay,rad,c in spec:
        A=r.uniform(-.022,.022); B=r.uniform(-.012,.012); dz=r.uniform(0,.004); n=4 if m.lod else 11; m.pal=(PAL[c]+.5)/8
        pts=[(L*i/n,off+A*math.sin(PI*i/n)**2+B*math.sin(2*PI*i/n)*math.sin(PI*i/n),z+rad+lay+dz*math.sin(PI*i/n)) for i in range(n+1)]; m.tube(pts,rad,'cable',8 if rad>.012 else 7,tone=.35+.3*r.random())
    m.pal=0.
def spec(seed,w,mix,lo,hi):
    r=random.Random(seed); o=[]; y=-w/2+.035
    while y<w/2-.045: rad=r.uniform(lo,hi); y+=rad; o.append((y,0.,rad,r.choice(mix))); y+=rad+r.uniform(.001,.012 if r.random()<.75 else .05)
    for k in range(len(o)//2): i=r.randrange(len(o)-1); a,b=o[i],o[i+1]; rad=r.uniform(lo,lo+(hi-lo)*.5); o.append(((a[0]+b[0])/2,(a[2]+b[2])*.80,rad,r.choice(mix)))
    return o
def tray(name,l,w,sp,seed,top):
    """ladder tray, one half bay, bottom of the rails at z = 0"""
    m=Mod(name,l); h=.075
    for s in (-1,1):
        y=s*w/2; t=.002; pr=[(0,0),(-s*.022,0),(-s*.022,t),(-s*t,t),(-s*t,h-t),(-s*.014,h-t),(-s*.014,h),(0,h)] if not l else [(0,0),(-s*.012,0),(-s*.012,h),(0,h)]
        m.extr([(-a,b) for a,b in pr],(0,y,0),(P,y,0),(0,0,1),'galv',(0,0))
        if not l:     # splice plate at the joint
            m.box(P-.10,P+.10,*sorted((y+s*.0005,y+s*.0035)),.012,h-.012,'galv',.001); [m.bolt((P+q,y+s*.0035,.0375),(0,s,0),.0055,.005) for q in (-.075,-.03,.03,.075)]
    n=6
    for i in range(n):
        x=P*(i+.5)/n
        if l: m.box(x-.012,x+.012,-w/2+.004,w/2-.004,.008,.022,'galv',0,'-y+y')
        else: m.extr([(-.0165,0),(.0165,0),(.0165,.014),(.0145,.014),(.0145,.002),(-.0145,.002),(-.0145,.014),(-.0165,.014)],(x,-w/2+.003,.008),(x,w/2-.003,.008),(0,0,1),'galv',(0,0))
    cables(m,w,.0235,sp,seed)
    hanger(m,P/2,0,w,0.,top); return m
MA=('blk','blk','blk','gry','gry','blk','red','blk'); MB=('blk','gry','blk','blu','org','blk','grn','gry','wht')
S1,S2,S3=spec(11,.60,MA,.009,.020),spec(12,.60,MB,.006,.015),spec(13,.75,('blk','blk','blk','red','gry'),.011,.023)
# ------------------------------------------------------------------------------------------------ ducts, conduits, drops
def duct(name,l,r,hz):
    """spiral duct, one half bay along x, with a joint collar and a two-part hanger band"""
    m=Mod(name,l); s=20 if l else 56; m.cyl((0,0,0),(P,0,0),r,'duct',s,0,(0,0))
    m.lathe([(r+.001,-.055),(r+.007,-.052),(r+.007,-.012),(r+.016,-.008),(r+.016,.008),(r+.007,.012),(r+.007,.052),(r+.001,.055)],(P,0,0),(1,0,0),'galv',s)
    x=P/2; m.lathe([(r+.001,-.015),(r+.0045,-.015),(r+.0045,.015),(r+.001,.015)],(x,0,0),(1,0,0),'steel',s)
    for q in (-1,1): m.box(x-.02,x+.02,q*(r+.022)-.022,q*(r+.022)+.022,-.005,.005,'steel',.001); m.rod((x,q*(r+.026),-.03),(x,q*(r+.026),hz),.005); m.bolt((x,q*(r+.026),-.005),(0,0,-1),.009,.008); m.bolt((x,q*(r+.026),.005),(0,0,1),.009,.008)
    if not l:
        for i in range(10): a=2*PI*i/10; m.bolt((P-.032,(r+.007)*math.cos(a),(r+.007)*math.sin(a)),(0,math.cos(a),math.sin(a)),.005,.004,washer=False)
    return m
def grille():
    """supply register cut into the side of the big duct"""
    m=Mod('Duct_Grille'); m.box(-.30,.30,-.012,.012,-.11,.11,'white',.003); m.box(-.27,.27,-.0145,-.012,-.082,.082,'void',0,'+y')
    for i in range(7): z=-.07+i*.0235; m.box(-.27,.27,-.024,-.0125,z-.0016,z+.0016,'white',0)
    for x in (-.285,.285):
        for z in (-.095,.095): m.bolt((x,-.012,z),(0,-1,0),.004,.003,washer=False)
    return m
CY=[.052*i for i in range(9)]
def conduits(l):
    """nine red power conduits on one strut, one half bay, first one at y = 0"""
    m=Mod('Conduits',l)
    for i,y in enumerate(CY): m.tone=.42+.16*((i*37)%5)/4; m.cyl((0,y,.0165),(P,y,.0165),.0165,'conduit',6 if l else 12,0,(0,0))
    m.tone=.5; strut(m,P/2,P/2,-.075,CY[-1]+.075,-.041)
    for y in (-.05,CY[-1]+.05): m.rod((P/2,y,-.07),(P/2,y,1.6),.005)
    if not l:
        for i,y in enumerate(CY):
            m.lathe([(.0168,-.010),(.0185,-.010),(.0185,.010),(.0168,.010)],(P/2,y,.0165),(1,0,0),'steel',12); m.box(P/2-.008,P/2+.008,y-.004,y+.004,.034,.046,'steel',0)
            if i%3==0: q=.32+.09*i; m.lathe([(.0168,-.030),(.0205,-.028),(.0205,.028),(.0168,.030)],(q,y,.0165),(1,0,0),'conduit',12)
    return m
def risers(l):
    """the same nine conduits coming up out of the wall panels: x is along the wall, wall face at y = 0, conduits leave towards +y at z = 1.05"""
    m=Mod('Conduit_Risers',l)
    for i,y in enumerate(CY):
        x=i*.072; m.tone=.42+.16*((i*37)%5)/4; m.tube(arc([(x,.06,0.),(x,.06,1.0665),(x,1.05+y,1.0665),(x+1.2 if False else 2.2,1.05+y,1.0665)],.15 if True else 0,2 if l else 7),.0165,'conduit',6 if l else 12)
        m.tone=.5
        if not l: m.lathe([(.0168,0),(.026,0),(.026,.016),(.0168,.018)],(x,.06,0.),(0,0,1),'steel',6,True); m.box(x-.030,x+.030,.0,.042,.52,.545,'galv',.001)
    return m
def drop(name,l,dx,seed):
    """armoured cable from the tray down into the bus duct: tray cable level at z = 0, gland on the duct at z = -.70, .95 further back"""
    m=Mod(name,l); r=random.Random(seed); m.pal=.5/8; Q=[(-.50,.0,.02),(-.24,.03,.045),(0,.17,.13),(dx*.5,.62,.09),(dx,.93,-.12),(dx,1.0,-.40),(dx,1.0,-.655)]; m.tube(smooth(Q,2 if l else 7),.0205,'cable',6 if l else 12); m.pal=0.
    m.lathe([(.034,0),(.034,.012),(.028,.014),(.028,.034),(.0245,.040),(.0205,.044)],(dx,1.0,-.70),(0,0,1),'brass',6 if l else 12,True); return m
# ------------------------------------------------------------------------------------------------ lamps
def batten(name,state,rod):
    """twin fluorescent fitting along x, centred; underside of the tubes at z = 0. state: 2 both, 1 one, 0 none"""
    m=Mod(name); a=.76; pr=[(-.030,.028),(.030,.028),(.046,.050),(.046,.086),(.040,.092),(-.040,.092),(-.046,.086),(-.046,.050)]; m.extr(pr,(-a,0,0),(a,0,0),(0,0,1),'white')
    for s in (-1,1):      # folded reflector wings
        m.part(); p=[(-a+.01,s*.046,.052),(a-.01,s*.046,.052),(a-.01,s*.118,.022),(-a+.01,s*.118,.022)]; n=(V(p[1])-V(p[0])).cross(V(p[3])-V(p[0])).normalized(); q=p if n.z<0 else p[::-1]; N=-n if n.z>0 else n; m.poly(q,[N]*4,[(z[0],z[1]) for z in q],'white'); m.poly([(z[0],z[1],z[2]+.0016) for z in q[::-1]],[-N]*4,[(z[0],z[1]) for z in q],'white')
        m.box(-a+.01,a-.01,s*.118-.0015,s*.118+.0015,.016,.0245,'white',0)
        t='tube' if state==2 or (state==1 and s<0) else 'tubeoff'; m.cyl((-a+.045,s*.066,.013),(a-.045,s*.066,.013),.0130,t,14,.0,(0,0))
        for e in (-1,1): m.cyl((e*(a-.047),s*.066,.013),(e*(a-.022),s*.066,.013),.0142,'steel',14,.002); m.box(*sorted((e*(a-.022),e*(a-.004))),s*.066-.017,s*.066+.017,-.006,.05,'white',.003)
    for x in (-.5,.5): m.rod((x,0,.092),(x,0,rod),.004 if rod<2 else .0065); m.box(x-.02,x+.02,-.012,.012,.0915,.0985,'steel',.001); m.lathe([(.020,0),(.020,.006),(.010,.018),(.004,.018)],(x,0,rod),(0,0,-1),'steel',12)
    m.pal=.5/8; m.tube(smooth([(.62,.02,.09),(.64,.03,.22),(.58,.0,.5),(.60,-.02,rod)],5),.0045,'cable',6); m.pal=0; return m
def bulkhead(name,on):
    """guarded lamp over a numbered door, wall at y = 0, light towards -y"""
    m=Mod(name); m.box(-.36,.36,-.030,0,-.055,.055,'white',.006,'+y'); m.lathe([(.030,-.315),(.040,-.300),(.040,.300),(.030,.315)],(0,-.068,0),(1,0,0),'bulb' if on else 'tubeoff',20)
    for e in (-1,1): m.lathe([(0,-.045) if e<0 else (.046,-.0),(.040,-.045) if e<0 else (.046,.03),(.046,-.036) if e<0 else (.040,.045),(.046,0) if e<0 else (0,.045)],(e*.315,-.068,0),(1,0,0),'white',20); m.box(e*.345-.03,e*.345+.03,-.06,-.03,-.03,.03,'white',.003)
    for x in (-.24,-.12,0,.12,.24): m.tube([(x,-.03+.0,-.050)]+[(x,-.068-.052*math.sin(a),-.052*math.cos(a)) for a in [PI*k/8 for k in range(9)]]+[(x,-.03,.050)],.0038,'steel',6)
    for z in (-.034,.034): m.tube([(-.30,-.112 if False else -.068-.040,z),(.30,-.108,z)],.0025,'steel',6)
    return m
# ------------------------------------------------------------------------------------------------ wall equipment
def panel(name,w,h,d,mat,cell=None,two=False,volt=True,seed=1,free=()):
    """wall enclosure: lower left corner at the origin, wall at y = 0, front towards +y (it hangs on the south wall).
    free: it stands on a frame instead, seen from all sides; the heights of the rails that hold it"""
    m=Mod(name); g=.0035; wall='' if free else '+y'
    with m.at((w,0,0),PI):     # built facing -y, then turned
        m.box(0,w,-d,0,0,h,mat,.006,wall); F=-d; ds=[(.012,w-.012)] if not two else [(.012,w/2-g),(w/2+g,w-.012)]
        m.box(-.004,w+.004,-d-.004,.004 if free else -.0,h,h+.010,mat,.002,wall)   # drip edge
        if free:      # screwed cover sheet on the back, and the blocks between the box and its rails
            m.box(.028,w-.028,-.001,.0022,.030,h-.030,mat,.0009,'-y')
            for i in range(5):
                for z in (.046,h-.046): m.bolt((.05+(w-.10)*i/4,.0022,z),(0,1,0),.0055,.003,washer=False)
            for i in (1,2,3):
                for x in (.044,w-.044): m.bolt((x,.0022,.046+(h-.092)*i/4),(0,1,0),.0055,.003,washer=False)
            for z in free:
                for x in (.16,w-.16): m.box(x-.024,x+.024,.002,.0105,z-.018,z+.018,'steelw',.001,'-y+y')
        for i,(a,b) in enumerate(ds):
            m.box(a,b,F-.020,F,.012,h-.012,mat,.0055,'+y'); hx,lx=(a,b) if i==0 else (b,a); s=1 if i==0 else -1
            for z in ((.10,h-.10) if h<1.1 else (.12,h/2,h-.12)): E.hinge(m,hx-.004 if s>0 else hx-.024,z,F-.020)
            for z in ((h/2,) if h<1.1 else (h*.30,h*.70)): m.lathe([(.017,0),(.017,.005),(.014,.007),(0,.007)],(lx-s*.045,F-.020,z),(0,-1,0),'steel',18); m.box(lx-s*.045-.0045,lx-s*.045+.0045,F-.0285,F-.0268,z-.0045,z+.0045,'void',0)
        if volt: E.plaque(m,w/2-.058,w/2+.058,h-.245,h-.140,F-.020,.0018,'volt')
        if cell: E.plaque(m,w/2-.095,w/2+.095,h-.115,h-.056,F-.020,.0022,cell)
        for x in (.05,w-.05):
            for z in (.05,h-.05): m.lathe([(.013,0),(.013,.004),(0,.004)],(x,F-.0,z),(0,-1,0),mat,10)
    return m
def doorbox(name,on):
    """lock supply box beside a numbered door, wall at y = 0, front towards -y"""
    m=Mod(name); m.box(-.12,.12,-.105,0,0,.36,'panel',.008,'+y'); m.box(-.108,.108,-.113,-.105,.012,.348,'panel',.005,'+y'); m.box(-.040,.040,-.116,-.113,.19,.29,'black',.002,'+y'); m.box(-.034,.034,-.1168,-.116,.197,.283,'void',0,'+y')
    for i in range(4): m.box(-.026,.026,-.1185,-.1168,.205+i*.019,.215+i*.019,'black',0,'+y')
    E.lamp(m,0,.105,-.113,'lamp_on' if on else 'lens_r',.017)
    for x in (-.09,.09):
        for z in (.03,.33): m.bolt((x,-.113,z),(0,-1,0),.006,.004,washer=False)
    for x,z1 in ((-.035,1.955),(.035,1.955)):
        m.lathe([(.0135,0),(.021,0),(.021,.018),(.0135,.020)],(x,-.05,.36),(0,0,1),'steel',6,True); m.cyl((x,-.05,.37),(x,-.05,z1),.0125,'galv',10,0,(0,1))
        for z in (.62,1.15,1.70): m.box(x-.026,x+.026,-.066,0,z-.010,z+.010,'galv',.001,'+y')
    return m
def seal(name,w,h):
    """fire-stop where services pass a wall: a mortar pad in a steel frame, centred, wall at y = 0, front towards -y"""
    m=Mod(name); m.box(-w/2,w/2,-.022,0,-h/2,h/2,'mortar',.004,'+y')
    for a,b,c,d in ((-w/2-.035,w/2+.035,h/2,h/2+.035),(-w/2-.035,w/2+.035,-h/2-.035,-h/2),(-w/2-.035,-w/2,-h/2,h/2),(w/2,w/2+.035,-h/2,h/2)): m.box(a,b,-.030,0,c,d,'galv',.002,'+y')
    for x in (-w/2-.018,w/2+.018):
        for z in (-h*.3,h*.3): m.bolt((x,-.030,z),(0,-1,0),.007,.006)
    return m
def feed(n):
    """bare steel conduits from the top of a wall panel (z = 0 is the panel top, 1.95 above the floor) up the wall and over the red conduits into the tray. wall at y = 0, room towards +y"""
    m=Mod(f'Panel_Feed_{n}'); top=1.255
    for i in range(n):
        x=(i-(n-1)/2)*.07; m.tube(arc([(x,.055,.0),(x,.055,top),(x,1.62,top)],.13,7),.0125,'galv',10); m.lathe([(.0127,0),(.021,0),(.021,.016),(.0127,.018)],(x,.055,.0),(0,0,1),'steel',6,True); m.lathe([(.0127,-.012),(.0165,-.012),(.0165,.006),(.0105,.006),(.0105,-.01)],(x,1.62,top),(0,1,0),'steel',10)
        m.lathe([(.0127,-.022),(.0155,-.020),(.0155,.020),(.0127,.022)],(x,.055,.60),(0,0,1),'galv',10)
    w=(n-1)*.035+.045
    for z in (.32,.92): m.box(-w,w,.0,.0425,z-.010,z+.010,'galv',.001,'-y'); m.box(-w,w,.0675,.0705,z-.010,z+.010,'galv',.0008); [m.box(q-.003,q+.003,.04,.075,z-.006,z+.006,'steel',0) for q in (-w+.008,w-.008)]
    return m
def steeldoor(what):
    """double steel door into the cleaner's store; opening 1.9 x 2.3, wall face at y = 0, front towards +y. what: 'frame', or 0 / 1 for a leaf, whose origin is its hinge"""
    m=Mod('Store_Frame' if what=='frame' else f'Store_Leaf_{what}'); w,h=1.9,2.3; a,b=(.073,w/2-.002) if what!=1 else (w/2+.002,w-.073); piv=(0,0,0) if what=='frame' else (-(w-(a if what==0 else b)),.074,0)
    with m.at(piv):
      with m.at((w,0,0),PI):
        if what=='frame':
            for p,q in ((0,.07),(w-.07,w)): m.box(p,q,-.012,.10,0,h,'frame',.004,'-z')
            m.box(.07,w-.07,-.012,.10,h-.07,h,'frame',.004); m.box(-.06,0.0,-.012,.0,0,h+.06,'frame',.003,'-z+y'); m.box(w,w+.06,-.012,0,0,h+.06,'frame',.003,'-z+y'); m.box(0,w,-.012,0,h,h+.06,'frame',.003,'+y'); return m
        m.box(a,b,.030,.074,.008,h-.073,'whitep',.004)
        for z in (.25,1.1,1.95): m.cyl((a if what==0 else b,.022,z-.05),(a if what==0 else b,.022,z+.05),.010,'steel',12)
        x0,x1=a+.13,b-.13; m.box(x0,x1,.026,.030,.16,.62,'whitep',.002,'+y'); [m.box(x0+.03,x1-.03,.014,.027,.20+k*.052,.232+k*.052,'whitep',.004,'+y') for k in range(8)]
        if what==0: x=w/2-.075; m.box(x-.024,x+.024,.024,.030,.96,1.20,'steel',.002,'+y'); m.tube(arc([(x,.024,1.12),(x,-.030,1.12),(x-.125,-.030,1.12),(x-.125,-.008,1.12)],.014,5),.009,'steel',10,True)
        else: E.plaque(m,w*.75-.12,w*.75+.12,1.48,1.66,.030,.002,'auth'); m.box(w/2+.004,w/2+.05,.022,.030,.10,h-.16,'whitep',.002,'+y')
    return m
def bollard():
    m=Mod('Bollard'); m.lathe([(.12,0),(.12,.012),(.060,.012)],(0,0,0),(0,0,1),'steel',28); m.lathe([(.057,.012),(.057,.93),(.054,.955),(.045,.975),(.028,.988),(0,.992)],(0,0,0),(0,0,1),'yellow',28)
    [m.bolt((.092*math.cos(a),.092*math.sin(a),.012),(0,0,1),.009,.010) for a in (PI/4,3*PI/4,5*PI/4,7*PI/4)]; return m
def trunk():
    """white cable trunking along the wall at skirting height, one half bay"""
    m=Mod('Trunking'); m.box(0,P,0,.055,0,.085,'whitep',.004,'-y-x+x'); m.box(P-.02,P+.02,.0,.058,-.002,.087,'whitep',.002,'-y'); return m
def fire_sign():
    m=Mod('Sign_Fire'); 
    with m.at((0,0,0),PI): E.plaque(m,-.10,.10,-.10,.10,0,.002,'fire')
    return m
if __name__=='__main__':
    fresh(); A=[m.build(ao=False) for m in shell()]; print('shell',sum(tris(o) for o in A),'tris',[(o.name,)+lmuv(o,.16) for o in A]); save(A,OUT+'/Sta_Shell.fbx')
    fresh(); parts=[]
    def lods(f,name,*a):
        for l in (0,1): m=f(l,*a); m.name=f'{name}_LOD{l}'; parts.append(m)
    lods(bay,'Bay_Frame'); top=4.6-3.12; top2=4.2-3.72
    for n,w,s,sd,t in (('Tray_R_a',.6,S1,1,top),('Tray_R_b',.6,S1,2,top),('Tray_L_a',.6,S2,3,top),('Tray_L_b',.6,S2,4,top),('Tray_M_a',.75,S3,5,4.6-3.72),('Tray_M_b',.75,S3,6,4.6-3.72)): lods(lambda l:tray(n,l,w,s,sd,t),n)
    lods(lambda l:duct('d',l,.40,4.6-3.72),'Duct_40'); lods(lambda l:duct('d',l,.31,4.6-3.78),'Duct_31'); lods(conduits,'Conduits'); lods(risers,'Conduit_Risers'); lods(lambda l:drop('d',l,.06,1),'Drop_a'); lods(lambda l:drop('d',l,-.11,2),'Drop_b')
    def ends(f,name,x):      # the last piece of a run: it stops inside the wall of Room 380
        for l in (0,1): m=f(l).clip(x); m.name=f'{name}_LOD{l}'; parts.append(m)
    ends(lambda l:tray('t',l,.6,S1,1,top),'Tray_R_End',1.05); ends(lambda l:tray('t',l,.6,S2,4,top),'Tray_L_End',1.05); ends(lambda l:tray('t',l,.75,S3,5,4.6-3.72),'Tray_M_End',1.05)
    ends(lambda l:duct('d',l,.40,4.6-3.72),'Duct_40_End',1.05); ends(lambda l:duct('d',l,.31,4.6-3.78),'Duct_31_End',1.05); ends(conduits,'Conduits_End',1.20)
    parts+=[grille(),batten('Batten_On',2,1.68),batten('Batten_Half',1,1.68),batten('Batten_Off',0,1.68),batten('Batten_On_S',2,.30),batten('Batten_Half_S',1,.30),batten('Batten_On_H',2,2.65),batten('Batten_Half_H',1,2.65),batten('Batten_Off_H',0,2.65),batten('Batten_On_HH',2,3.40),batten('Batten_On_M',2,2.95),batten('Batten_Half_M',1,2.95),bulkhead('Bulkhead_On',True),bulkhead('Bulkhead_Off',False),
        panel('Panel_A',.90,1.20,.24,'panel','db1'),panel('Panel_B',1.28,1.60,.34,'panelD','mcc2',True),panel('Panel_Pump',1.28,1.60,.34,'panelD','mcc2',True,free=(.17,1.45)),panel('Panel_C',.62,.95,.20,'panel','jb14'),panel('Panel_D',.56,.75,.18,'panelB','jb15',volt=False),panel('Panel_E',1.0,1.35,.28,'panel','db2'),
        seal('Seal_Tray',.80,.34),seal('Seal_Tray_M',.96,.34),seal('Seal_Cond',.62,.17),seal('Seal_Duct_40',1.0,1.0),seal('Seal_Duct_31',.8,.8),feed(2),feed(3),doorbox('DoorBox_On',True),doorbox('DoorBox_Off',False),steeldoor('frame'),steeldoor(0),steeldoor(1),bollard(),fire_sign()]
    O=[]; 
    for m in parts:
        O.append(m.build(rays=16)); q=O[-1]; print(m.name,tris(q),end='  ')
        if q.name.startswith(('Bay','Panel','Store')): print('charts',lmuv(q),end='  ')
        else: q.data.uv_layers.new(name='lm')      # small or moving things take light from the probes
    save(O,OUT+'/Sta_Parts.fbx'); print('\nparts done',round(time.time()-t0,1),'s')
