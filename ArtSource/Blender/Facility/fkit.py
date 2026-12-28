"""Research facility: common ground of its model scripts. Uses the station's kit (read only) and gives every material its own name (Fac_...).
Plan metres: x to the right, y up, z height. Unity: x, z, y. The front of a part looks to -y, its origin is on the floor."""
import sys,os,json; sys.dont_write_bytecode=True; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE+'/../PostArtifact'); sys.path.insert(0,HERE)
from stkit import *
ARG=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['.']; ROOT=ARG[0]; OUT=ROOT+'/Assets/Facility'; PI=math.pi
TR=Matrix.Translation; RX=lambda a:Matrix.Rotation(a,4,'X'); RY=lambda a:Matrix.Rotation(a,4,'Y'); RZ=lambda a:Matrix.Rotation(a,4,'Z'); CELL=json.load(open(HERE+'/fcells.json'))
def write(objs,name):
    for m in bpy.data.materials:
        if m.name.startswith('Sta_'): m.name='Fac_'+m.name[4:]
    save(objs,f'{OUT}/Models/{name}.fbx'); print('wrote',name,len(objs),'parts',sum(tris(o) for o in objs),'triangles')
def label(m,cell,cx,y,cz,w,mat='sheet'):
    """a printed plate that looks to -y, centre cx/cz, w metres wide"""
    c=CELL[cell]; h=w*c[3]/c[2]; m.sheet((cx-w/2,y,cz-h/2),(cx+w/2,y,cz-h/2),(cx+w/2,y,cz+h/2),(cx-w/2,y,cz+h/2),c,mat); return h
def pull(m,x,y,z,w=.16,up=False,mat='steel'):
    """bow handle on a front at y"""
    q=(lambda a,b:(x,y-b,z+a)) if up else (lambda a,b:(x+a,y-b,z)); m.tube(arc([q(-w/2,0),q(-w/2,.034),q(w/2,.034),q(w/2,0)],.013,4),.0052,mat,8)
    for a in (-w/2,w/2): m.lathe([(.0095,0),(.0095,.002),(.006,.004)],q(a,0),(0,-1,0),mat,12)
def louvre(m,x0,x1,y,z,mat): m.extr([(0,0),(-.009,.001),(-.008,.006),(0,.019)],(x0,y,z),(x1,y,z),(0,0,1),mat); m.box(x0+.004,x1-.004,y-.0012,y,z-.006,z,'void',0,'+y')
def ring(m,c,n,r,t,mat,seg=28,cs=8):
    n=unit(n); u=n.orthogonal().normalized(); w=n.cross(u); c=V(c); m.tube([c+(u*math.cos(2*PI*i/seg)+w*math.sin(2*PI*i/seg))*r for i in range(seg+1)],t,mat,cs)
def knob(m,p,n,mat,r=.021,h=.030):
    """service valve: rosette, stem, a knob with six lobes"""
    p=V(p); n=unit(n); m.lathe([(r*1.15,0),(r*1.15,.003),(r*.9,.006),(.007,.006),(.007,.020)],p,n,'chrome',20); u=n.orthogonal().normalized(); w=n.cross(u); P=[]
    for i in range(24): a=2*PI*i/24; q=r*(1+.10*math.cos(6*a)); P.append((q*math.cos(a),q*math.sin(a)))
    a,b=p+n*.018,p+n*(.018+h*.6); m.extr(P,a,b,u,mat,(1,1)); m.lathe([(r*.55,0),(r*.5,.003),(0,.004)],b,n,'chrome',14)
def nozzle(m,p,n,cap,l=.05):
    """serrated hose tail with a coloured base"""
    p=V(p); n=unit(n); m.lathe([(.019,0),(.019,.004),(.013,.007),(.012,.018)],p,n,cap,16); pr=[(.0085,.018)]
    for i in range(5): z=.022+i*(l-.022)/5; pr+=[(.0062,z),(.0080,z+.004)]
    m.lathe(pr+[(.0045,l),(.0045,l-.01)],p,n,'chrome',12)
def socket(m,x,y,z,mat='plast',n=1):
    """double socket on a wall that looks to -y"""
    m.box(x-.073,x+.073,y-.010,y,z-.043,z+.043,mat,.004,'+y')
    for s in (-1,1):
        cx=x+s*.034; m.lathe([(.0215,0),(.0205,.0012),(.0195,.0002),(0,.0002)],(cx,y-.010,z-.006),(0,-1,0),mat,20)
        for a,b in ((-.0095,0),(.0095,0),(0,.0085)): m.box(cx+a-.0032,cx+a+.0032,y-.0112,y-.0101,z-.006+b-.0018,z-.006+b+.0018,'void',0,'+y')
        m.box(cx-.007,cx+.007,y-.0135,y-.010,z+.022,z+.034,mat,.001,'+y')
    m.bolt((x-.066,y-.010,z),(0,-1,0),.003,.0012,'steel',False); m.bolt((x+.066,y-.010,z),(0,-1,0),.003,.0012,'steel',False)

def lmown(o,margin=.070,big=.010,least=.02):
    """second uv set for baked light, like stkit.lmuv, but a small thing that touches no larger face (a peg, a handle, a socket) gets a place of its own.
    There it was squeezed to a point on the panel behind it, and Unity wrote that thing's light into the panel: pale or black blots around every handle."""
    me=o.data; Pp=me.polygons; co=[v.co.copy() for v in me.vertices]; key=lambda v:(round(v.x,4),round(v.y,4),round(v.z,4)); K=[key(c) for c in co]; vis=BVHTree.FromPolygons(co,[tuple(p.vertices) for p in Pp]); B=[]
    for p in Pp:
        e=max((co[a]-co[b]).length for a,b in zip(p.vertices,list(p.vertices)[1:]+[p.vertices[0]]))
        if p.area<big or p.area/e<.030: continue
        if vis.ray_cast(p.center+p.normal*.0008,p.normal,.045)[0] is None: B.append(p.index)
    if not B: B=[max(Pp,key=lambda p:p.area).index]
    def groups(faces,name):
        par={}
        def f(k):
            par.setdefault(k,k)
            while par[k]!=k: par[k]=par[par[k]]; k=par[k]
            return k
        for i in faces:
            q=[name(i,v) for v in Pp[i].vertices]
            for k in q[1:]: par[f(k)]=f(q[0])
        G={}
        for i in faces: G.setdefault(f(name(i,Pp[i].vertices[0])),[]).append(i)
        return list(G.values())
    def flat(i,v): n=Pp[i].normal; return (round(n.x,2)+0.,round(n.y,2)+0.,round(n.z,2)+0.,round(n.dot(Pp[i].center),3)+0.),K[v]
    def place(g,n,m): z=V((0,0,1)) if abs(n.z)<.7 else V((0,1,0)); u=z.cross(n).normalized(); w=n.cross(u); Q=[(co[v].dot(u),co[v].dot(w)) for i in g for v in Pp[i].vertices]; x0,y0=min(q[0] for q in Q),min(q[1] for q in Q); return dict(g=g,u=u,w=w,n=n.copy(),x0=x0,y0=y0,W=max(q[0] for q in Q)-x0,H=max(q[1] for q in Q)-y0,m=m,own=False)
    ch=[place(g,Pp[g[0]].normal,margin) for g in groups(B,flat)]; own={i:c for c in ch for i in c['g']}; near=BVHTree.FromPolygons(co,[tuple(Pp[i].vertices) for i in B]); bk={K[v] for i in B for v in Pp[i].vertices}; loose=0
    for g in groups([p.index for p in Pp if p.index not in own],lambda i,v:K[v]):
        if any(K[v] in bk for i in g for v in Pp[i].vertices): continue
        mid=sum((Pp[i].center*Pp[i].area for i in g),V((0,0,0)))/max(1e-12,sum(Pp[i].area for i in g)); n=Pp[B[near.find_nearest(mid)[2]]].normal; n=n if sum(Pp[i].area for i in g if Pp[i].normal.dot(n)>.3)>.12*sum(Pp[i].area for i in g) else Pp[max(g,key=lambda i:Pp[i].area)].normal; c=place(g,n,margin*.8); c['own']=True; loose+=1
        for a,x in (('W','x0'),('H','y0')):
            if c[a]<least: c[x]-=(least-c[a])/2; c[a]=least
        ch.append(c); own.update({i:c for i in g})
    ch.sort(key=lambda c:-c['H']); tot=sum((c['W']+c['m'])*(c['H']+c['m']) for c in ch); RW=max(math.sqrt(tot*1.12),max(c['W']+c['m'] for c in ch)); x=y=row=0.
    for c in ch:
        if x+c['W']+c['m']>RW+1e-6: x=0.; y+=row; row=0.
        c['ox'],c['oy']=x+c['m']/2,y+c['m']/2; x+=c['W']+c['m']; row=max(row,c['H']+c['m'])
    Z=max(RW,y+row); D=me.uv_layers.new(name='lm').data
    def at(c,p,clamp,back=False):
        a,b=p.dot(c['u'])-c['x0'],p.dot(c['w'])-c['y0']
        if clamp: a,b=min(max(a,.004),c['W']-.004),min(max(b,.004),c['H']-.004)
        if back: a,b=(a,.0) if c['W']>=c['H'] else (.0,b)
        return ((a+c['ox'])/Z,(b+c['oy'])/Z)
    for p in Pp:
        c=own.get(p.index)
        if c:
            for l,v in zip(p.loop_indices,p.vertices): D[l].uv=at(c,co[v],False,c['own'] and p.normal.dot(c['n'])<-.05)
            continue
        m=p.center; hit=[(h[3]+.06*(1-Pp[B[h[2]]].normal.dot(p.normal)),h[2]) for h in near.find_nearest_range(m,.12)] or [(0,near.find_nearest(m)[2])]; c=own[B[min(hit)[1]]]; E=[co[a]-co[b] for a,b in zip(p.vertices,list(p.vertices)[1:]+[p.vertices[0]])]; e=max(E,key=lambda q:q.length); lg=e.length>.25; e=e.normalized()
        for l,v in zip(p.loop_indices,p.vertices): D[l].uv=at(c,m+e*(co[v]-m).dot(e) if lg else m,True)
    return len(ch)-loose,loose,round(Z,2)
