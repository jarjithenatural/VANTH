"""Office of Public Health: floors, walls, ceilings. One list of rooms and one list of openings; everything else follows from them.
   blender -b --factory-startup --python health_shell.py -- <project root>      writes Hea_Shell.fbx and Hea_Plan.json (rooms, openings, solids)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from hkit import *
import json,time; t0=time.time()
# name: wing, x0, x1, y0, y1, height, floor, dado (material, height), wall, ceiling
R=dict(
 Hall=('A',4,20,0,14,5.2,'terr',None,'plast','cplast'), Stair=('A',8,16,-4.2,-.4,5.2,'terr',('mosaic',2.55),'plast','cplast'),
 CorrB=('B',20.4,55.8,9,12,2.85,'lino',('tileg',1.5),'plast','ceil'), Registry=('B',20.4,27,12.3,18,2.85,'lino',('wood',1.08),'plast','ceil'), Director=('B',34,41,12.3,18,2.85,'carpet',('wood',2.16),'plast','cplast'),
 Conf=('B',41.3,48,12.3,18,2.85,'lino',('wood',1.08),'plast','ceil'), Tube=('B',48.3,55.8,12.3,18,2.85,'lino',('tileg',1.5),'plast','ceil'),
 Archive=('C',20.4,34,-6,6,3.4,'concf',None,'conc','cconc'), Reading=('C',34.3,40,-6,6,3.0,'lino',('wood',1.08),'plast','ceil'),
 CorrD=('D',40.4,56,-2,1,3.1,'concf',None,'concp','cconc'), PassD=('D',40.4,43.6,1,8.6,3.1,'concf',None,'concp','cconc'), Plant=('D',40.4,51,-10,-2.3,4.4,'concf',None,'concp','cconc'),
 CorrE=('E',56.2,76,9,12,2.85,'ftile',('tilew',2.1),'plast','ceil'), Lab1=('E',56.2,64,12.3,18,2.85,'ftile',('tilew',2.1),'plast','ceil'), Lab2=('E',64.3,72,12.3,18,2.85,'ftile',('tilew',2.1),'plast','ceil'), Niche=('E',67,71,4,8.7,2.85,'concf',None,'concp','cconc'),
 CorrF=('F',76.4,79.4,-13,12,2.6,'ftile',('tileb',1.5),'plastd','cplast'), Room6=('F',71,76.1,-12,-7.2,2.6,'ftile',('tileb',1.5),'plastd','cplast'), Cold=('F',72.6,83,-20.4,-13.4,3.0,'ftile',('tilew',3.0),'tilew','cwhite'))
# name: kind, axis of the way through, from, to, middle, width, height, material of the inside. kinds: air (sealed door), door (leaf), open, gone (door torn out), lift, shutter
O=dict(
 Lift=('lift','x',3.66,4,7,2.7,2.64,'frame'), StairMouth=('open','y',-.4,0,12,8,3.1,'mosaic'),
 AB=('air','x',20,20.4,10.5,1.5,2.25,'frame'), AC=('air','x',20,20.4,3,1.5,2.25,'frame'), CD=('air','x',40,40.4,-.5,1.5,2.25,'frame'), DB=('air','y',8.6,9,42,1.5,2.25,'frame'), BE=('air','x',55.8,56.2,10.5,1.5,2.25,'frame'), EF=('air','x',76,76.4,10.5,1.5,2.25,'frame'),
 D_Registry=('door','y',12,12.3,23.7,1.04,2.1,'woodd'), D_Director=('door','y',12,12.3,37.2,1.04,2.1,'woodd'), D_DirConf=('gone','x',41,41.3,15.4,1.3,2.1,'woodd'), D_Conf=('gone','y',12,12.3,46.9,1.04,2.1,'woodd'), D_Tube=('door','y',12,12.3,51.2,1.04,2.1,'woodd'),
 ArchRead=('open','x',34,34.3,3,1.8,2.4,'conc'), CorrPass=('open','y',1,1,42,3.2,3.1,None), D_Plant=('open','y',-2.3,-2,45.6,1.9,2.4,'concp'),
 D_Lab1=('door','y',12,12.3,60,1.04,2.1,'white'), D_Lab2=('gone','y',12,12.3,68.2,1.04,2.1,'white'), D_Niche=('open','y',8.7,9,69,1.3,2.2,'concp'),
 D_Room6=('gone','x',76.1,76.4,-9.6,1.04,2.1,'frame'), D_Cold=('cold','y',-13.4,-13,77.9,1.5,2.2,'frame'))
HOLES=dict(Conf=[(43.7,46.1,13.9,16.3)],Lab2=[(66.7,69.7,14.1,16.5)],Room6=[(72.2,73.4,-10.2,-9.)],CorrB=[(43.2,45.6,9.6,11.4)])       # torn ceilings
solids=[]; parts=[]
def new(n): m=Mod(n); parts.append(m); return m
def sol(x0,x1,y0,y1,z0,z1,n='Wall'): solids.append([n]+[round(v,4) for v in (x0,x1,y0,y1,z0,z1)])
def sides(q):
    w,x0,x1,y0,y1,h=q[:6]; return [('x',x0,1,y0,y1),('x',x1,-1,y0,y1),('y',y0,1,x0,x1),('y',y1,-1,x0,x1)]
def cutsof(ax,at,a0,a1):
    o=[]
    for n,(k,oa,u0,u1,c,w,h,mt) in O.items():
        if oa==ax and (abs(u0-at)<.01 or abs(u1-at)<.01) and a0-.01<=c-w/2 and c+w/2<=a1+.01: o.append((c-w/2,c+w/2,0,h,n))
    return sorted(o)
def spans(a0,a1,H):
    k=a0; o=[]
    for h in H: o.append((k,h[0])); k=h[1]
    o.append((k,a1)); return [(a,b) for a,b in o if b-a>.02]
def strip(m,ax,at,s,a,b,z0,z1,d,mat,bev=.004,ends=(1,1)):
    p,q=sorted((at,at+s*d)); sk=('-' if s>0 else '+')+ax; o='y' if ax=='x' else 'x'; sk+=('' if ends[0] else '-'+o)+('' if ends[1] else '+'+o)
    m.box(*((p,q,a,b) if ax=='x' else (a,b,p,q)),z0,z1,mat,bev,sk)
SHUT=[('CorrB','y',-1,30.5,.61),('CorrB','y',1,26.0,.61),('CorrB','y',1,34.4,.61),('CorrE','y',1,62.4,.575),('CorrE','y',-1,74.0,.575),('CorrF','x',-1,9.6,.575),('CorrF','x',1,6.4,.575)]     # doors that stay shut (health_places.py): no skirting and no rail across them
for n,q in R.items():
    w,x0,x1,y0,y1,h,fl,da,wl,ce=q; W=new(n+'_Walls'); T=new(n+'_Trim')
    for ax,at,s,a0,a1 in sides(q):
        H=cutsof(ax,at,a0,a1); hs=[c[:4] for c in H]; HS=sorted(H+[(c-u,c+u,0,2.2,'') for rn,rx,rs,c,u in SHUT if (rn,rx,rs)==(n,ax,s)])
        if da and da[1]<h-.01:
            lo=[(a,b,0,min(z,da[1])) for a,b,_,z in hs]; hi=[(a,b,da[1],z) for a,b,_,z in hs if z>da[1]]; face(W,ax,at,s,a0,a1,0,da[1],da[0],lo); face(W,ax,at,s,a0,a1,da[1],h,wl,hi)
            for a,b in spans(a0,a1,[c for c in HS if c[3]>da[1]]): strip(T,ax,at,s,a,b,da[1]-.012,da[1]+.028,.016,'woodd' if da[0]=='wood' else 'tilecap',.005)
        else: face(W,ax,at,s,a0,a1,0,h,da[0] if da else wl,hs)
        if da and da[0]=='wood':        # panels: an upright every 90 cm or so, a rail above the skirting
            for a,b in spans(a0,a1,H):
                k=max(1,round((b-a)/.92)); [strip(T,ax,at,s,min(max(a+(b-a)*i/k-.028,a),b-.056),min(max(a+(b-a)*i/k-.028,a),b-.056)+.056,.11,da[1]-.012,.012,'woodd',.004) for i in range(k+1)]; strip(T,ax,at,s,a,b,.11,.19,.010,'woodd',.003)
        if fl!='concf' and not n in('Cold',):
            for a,b in spans(a0,a1,HS): strip(T,ax,at,s,a,b,0,.11,.018,'woodd' if fl=='carpet' or (da and da[0]=='wood') else 'black' if fl in('lino',) else 'terr' if fl=='terr' else 'skirt',.005)
        if ce=='ceil' : [strip(T,ax,at,s,a0,a1,h-.03,h,.022,'white',.002)]
        # what stops the player
        t=.12; p,r=sorted((at,at-s*t)); box=lambda a,b,z0,z1:sol(*((p,r,a,b) if ax=='x' else (a,b,p,r)),z0,z1)
        for a,b in spans(a0,a1,H): box(a-.05 if a==a0 else a,b+.05 if b==a1 else b,0,h)
        for c in H:
            if c[3]<h-.02: box(c[0],c[1],c[3],h)
    m=new(n+'_Floor'); plan(m,0,1,[(x0,x1,y0,y1)],fl,[(8,16,-4.2,-1.2)] if n=='Stair' else (),step=3.); C=new(n+'_Ceiling'); ho=HOLES.get(n,[]); plan(C,h,-1,[(x0,x1,y0,y1)],ce,ho,step=2.4)
    sol(x0-.2,x1+.2,y0-.2,y1+.2,-.4,0,'Floor_'+{'terr':'Terrazzo','lino':'Lino','carpet':'Carpet','ftile':'Tile','concf':'Concrete'}[fl]); sol(x0-.1,x1+.1,y0-.1,y1+.1,h,h+.2,'Ceiling')
    for a,b,c,d in ho:       # the black space above a torn ceiling
        k=new(n+'_Above'); g=.9; face(k,'x',a-g,1,c-g,d+g,h+.03,h+.95,'conc'); face(k,'x',b+g,-1,c-g,d+g,h+.03,h+.95,'conc'); face(k,'y',c-g,1,a-g,b+g,h+.03,h+.95,'conc'); face(k,'y',d+g,-1,a-g,b+g,h+.03,h+.95,'conc'); plan(k,h+.95,-1,[(a-g,b+g,c-g,d+g)],'conc'); plan(k,h+.03,1,[(a-g,b+g,c-g,d+g)],'conc',[(a,b,c,d)])
        E=Mod(n+'_Torn'); parts.append(E); r=random.Random(n)
        for p,q2,u,v in ((a,b,c,'y'),(a,b,d,'y'),(c,d,a,'x'),(c,d,b,'x')):       # bent grid bars and broken edges around the hole
            k2=p
            while k2<q2-.05:
                L=min(r.uniform(.12,.42),q2-k2); d0=r.uniform(.02,.16); z=h-r.uniform(-.004,.05)
                sg=1 if u in(a,c) else -1; P=(k2,k2+L*r.uniform(.4,.9),k2+L)
                if v=='y': E.quad((P[0],u,z),(P[2],u,z),(P[1]+.03,u+sg*d0,z-d0*.55),(P[1]-.03,u+sg*d0*.9,z-d0*.5),'ceilb')
                else: E.quad((u,P[0],z),(u,P[2],z),(u+sg*d0,P[1]+.03,z-d0*.55),(u+sg*d0*.9,P[1]-.03,z-d0*.5),'ceilb')
                k2+=L
        for i in range(5): x=r.uniform(a+.1,b-.1); y=r.uniform(c+.1,d-.1); E.tube([(x,y,h+.9),(x+r.uniform(-.1,.1),y,h+.3),(x+r.uniform(-.3,.3),y+r.uniform(-.3,.3),h-r.uniform(.15,.75))],.006,'black',6)
# ---- openings: what is seen while walking through
for n,(k,ax,u0,u1,c,w,h,mt) in O.items():
    if mt is None or k=='lift': continue
    m=new('Way_'+n); reveal(m,ax,u0,u1,(c-w/2,c+w/2,0,h),mt); fl='steelw' if k in('air','cold') else 'terr' if n=='StairMouth' else 'concf' if n in('ArchRead','D_Plant','D_Niche') else 'woodd' if mt=='woodd' else 'ftile'
    plan(m,.0,1,[(u0,u1,c-w/2,c+w/2) if ax=='x' else (c-w/2,c+w/2,u0,u1)],fl)
    sol(*((u0-.1,u1+.1,c-w/2,c+w/2) if ax=='x' else (c-w/2,c+w/2,u0-.1,u1+.1)),-.4,0,'Floor_Metal' if k in('air','cold') else 'Floor_Concrete')
    for e,g in ((c-w/2-.1,c-w/2),(c+w/2,c+w/2+.1)): sol(*((u0,u1,e,g) if ax=='x' else (e,g,u0,u1)),0,h)
    sol(*((u0,u1,c-w/2,c+w/2) if ax=='x' else (c-w/2,c+w/2,u0,u1)),h,h+.1)
# ---- the hall
def flat(m,x0,x1,y0,y1,z0,z1,mat,**k): m.box(x0,x1,y0,y1,z0,z1,mat,**k)
m=new('Hall_Columns')
for x in (8.6,15.4):
    for y in (3.6,10.4): m.lathe([(.46,0),(.46,.16),(.44,.18)],(x,y,0),(0,0,1),'black',48); m.lathe([(.41,.18),(.41,4.62)],(x,y,0),(0,0,1),'mosaic',48); m.lathe([(.44,4.60),(.47,4.63),(.47,4.70),(.44,4.72)],(x,y,0),(0,0,1),'bronze',48); sol(x-.41,x+.41,y-.41,y+.41,0,4.7,'Column')
m=new('Hall_Beams')
for x in (4.6,8.6,12.,15.4,19.4): m.box(x-.17,x+.17,0,14,4.72,5.2,'cplast',.02,'+z-y+y')
for y in (.6,3.6,7.,10.4,13.4):
    for a,b in ((4,4.43),(4.77,8.43),(8.77,11.83),(12.17,15.23),(15.57,19.23),(19.57,20)): m.box(a,b,y-.17,y+.17,4.72,5.2,'cplast',.02,'+z-x+x')
m=new('Hall_Cladding')      # polished slabs with bronze joints on both long walls, wood behind the reception
def slabs(ax,at,s,a0,a1,z1,n,mat,holes=()):
    L=(a1-a0)/n
    for i in range(n):
        a,b=a0+i*L+.004,a0+(i+1)*L-.004
        if any(a<h1-.01 and b>h0+.01 for h0,h1 in holes): continue
        for z0,zz in ((.11,z1*.5-.004),(z1*.5+.004,z1)): strip(m,ax,at,s,a,b,z0,zz,.028,mat,.003)
    p,q=sorted((at,at+s*.034)); 
slabs('x',4,1,0,4.6,2.56,4,'slab'); slabs('x',4,1,9.4,14,2.56,4,'slab'); slabs('x',20,-1,.0,2.05,2.56,2,'slab'); slabs('x',20,-1,3.95,9.55,2.56,5,'slab'); slabs('x',20,-1,11.45,14,2.56,2,'slab'); slabs('y',0,1,4,7.8,2.56,3,'slab'); slabs('y',0,1,16.2,20,2.56,3,'slab')
for a,b in ((0,4.6),(9.4,14)): strip(m,'x',4,1,a,b,2.56,2.60,.036,'bronze',.004)
for a,b in ((0,2.05),(3.95,9.55),(11.45,14)): strip(m,'x',20,-1,a,b,2.56,2.60,.036,'bronze',.004)
for a,b in ((4,7.8),(16.2,20)): strip(m,'y',0,1,a,b,2.56,2.60,.036,'bronze',.004)
m=new('Hall_Slats'); x=4.03
while x<19.95: m.box(x,x+.052,13.93,14,.11,3.9,'wood',.006,'+y-z'); x+=.0905
m.box(4,20,13.90,14,3.9,4.0,'woodd',.006,'+y'); m=new('Hall_SlatBack'); face(m,'y',13.985,-1,4,20,.0,3.92,'black')
# ---- main stair behind its gate: eleven steps up, then a steel shutter. No way out and no daylight
m=new('Stair_Steps')
for i in range(17): y=-1.2-.3*i; z=.17*(i+1); m.box(8,16,y-.32,y,z-.17 if i else 0,z,'terr',.012,'-x+x-y-z') if y>-4.1 else None
for x in (8.10,11.95,15.9): m.tube([(x,-1.05,.95),(x,-4.15,.95+.17/.3*3.1)],.026,'brass',14); [m.cyl((x,y,.17*max(0,(-1.2-y)/.3)),(x,y,.95+.17/.3*(-1.05-y)),.014,'black',10,0) for y in (-1.1,-2.3,-3.5)]
m=new('Stair_Shut'); face(m,'y',-4.18,1,8,16,1.5,5.2,'door'); [m.box(8,16,-4.18,-4.155,z,z+.05,'door',.008,'-y') for z in np.arange(1.6,5.1,.13)]
# ---- electrical and pipe pieces that belong to the walls of the plant wing: painted band
print('solids',len(solids)); P=[m for m in parts if m.F]
O2=[]
for m in P:
    big=m.name.endswith(('_Walls','_Floor','_Ceiling')) or m.name.startswith('Way_') or m.name in('Hall_SlatBack',)
    o=m.build(ao=not big,rays=14,reach=.3)
    if o.data.materials.find('Sta_wood')>=0 or o.data.materials.find('Hea_wood')>=0:        # the grain of panels and slats stands upright
        ix=max(o.data.materials.find('Sta_wood'),o.data.materials.find('Hea_wood')); uv=o.data.uv_layers[0].data
        for q in o.data.polygons:
            if q.material_index==ix and abs(q.normal.z)<.5:
                for l in q.loop_indices: u,v=uv[l].uv; uv[l].uv=(v,u)
    lmuv(o,.12 if big else .10,.010); O2.append(o)
os.makedirs(OUT,exist_ok=True); write(O2,OUT+'/Hea_Shell.fbx')
json.dump(dict(rooms=[dict(name=n,wing=q[0],x0=q[1],x1=q[2],y0=q[3],y1=q[4],h=q[5]) for n,q in R.items()],ways=[dict(name=n,kind=o[0],axis=o[1],u0=o[2],u1=o[3],c=o[4],w=o[5],h=o[6]) for n,o in O.items()],solids=[dict(name=s[0],x0=s[1],x1=s[2],y0=s[3],y1=s[4],z0=s[5],z1=s[6]) for s in solids]),open(OUT+'/Hea_Plan.json','w'),indent=0)
print('shell done',round(time.time()-t0,1),'s')
