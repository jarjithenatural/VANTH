"""The Plant: common ground of its model scripts. fkit's tools, own names (Pla_...), own folder, own lettering sheet."""
import json; import fkit; from fkit import *
OUT=ROOT+'/Assets/Facility/Plant'; CELL=json.load(open(HERE+'/pcells.json')); fkit.CELL=CELL
def write(objs,name):
    for m in bpy.data.materials:
        if m.name.startswith('Sta_'): m.name='Pla_'+m.name[4:]
    save(objs,f'{OUT}/Models/{name}.fbx'); print('wrote',name,len(objs),'parts',sum(tris(o) for o in objs),'triangles')
class Bag(list):
    """collects finished parts"""
    def add(s,m,uv=lmuv,ao=True,reach=.25): o=m.build(ao=ao,reach=reach); r=uv(o) if uv else None; s.append(o); print(' ',m.name,tris(o),r); return o
def angle(m,p,q,a,b,mat,t=.006,h=.06,w=.06):
    """steel angle from p to q; a, b: the directions of its two legs"""
    p,q,a,b=V(p),V(q),unit(a),unit(b); d=(q-p).normalized(); L=(q-p).length
    for j,(u,v,l) in enumerate(((a,b,h),(b,a,w))):      # each leg as a flat bar; the second begins behind the first, so that no two faces share a plane
        o=t*.98 if j else 0.; k=[p+u*o,p+u*l,p+u*l+v*t,p+u*o+v*t]; n=[-v,u,v,-u]
        for i in range(4): c,e=k[i],k[(i+1)%4]; m.part(); m.poly((c,e,e+d*L,c+d*L),[n[i]]*4,[(0,(c-p).length),(0,(e-p).length),(L,(e-p).length),(L,(c-p).length)],mat)
        for s,z in ((-1,0),(1,L)): m.part(); m.poly([c+d*z for c in k],[d*s]*4,[(0,0),(l,0),(l,t),(0,t)],mat)
def beam(m,p,q,up,h,w,mat,tf=.012,tw=.008):
    """rolled I-beam"""
    a,b=w/2,h/2; m.extr([(-a,-b),(a,-b),(a,-b+tf),(tw/2,-b+tf),(tw/2,b-tf),(a,b-tf),(a,b),(-a,b),(-a,b-tf),(-tw/2,b-tf),(-tw/2,-b+tf),(-a,-b+tf)],p,q,up,mat)
def flange(m,p,n,r,R,t,mat,bolts=8,seg=28,bm='steel'):
    """pair of flanges with a gasket and bolts, middle at p"""
    p=V(p); n=unit(n); u=n.orthogonal().normalized(); w=n.cross(u); g=.0025
    for s in (-1,1): m.lathe([(r,0),(R-.003,0),(R,.003),(R,t-.003),(R-.003,t),(r+.004,t),(r,t+.010)],p+n*s*g,n*s,mat,seg)
    m.lathe([(R-.012,-g),(R-.012,g)],p,n,'rubber',seg)
    for i in range(bolts):
        a=2*PI*(i+.5)/bolts; c=p+(u*math.cos(a)+w*math.sin(a))*((r+R)/2+.004)
        for s in (-1,1): m.bolt(c+n*s*(g+t),n*s,min(.011,(R-r)*.22),.008,bm)
def pipe(m,path,r,mat,seg=20,bend=None): m.tube(arc(path,bend or r*2.2,7),r,mat,seg)
def pull2(m,x,y,z,w,mat): pull(m,x,y,z,w,True,mat)
