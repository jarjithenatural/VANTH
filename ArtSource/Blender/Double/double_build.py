"""The Double, rough model for the hand test: a flat box, two telescopes, a wrist with one lens and eight small lamps, a palm, four fingers.
Every part has its origin in its joint and runs along +y (Unity: +z), its top looks to +z (Unity: +y). Own work, uses the station's modelling kit.
blender -b --factory-startup --python double_build.py -- <project>"""
import sys,os,math; sys.dont_write_bytecode=True; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE+'/../PostArtifact')
from stkit import *
ROOT=sys.argv[sys.argv.index('--')+1:][0]; PI=math.pi; fresh(); out=[]
def done(m): o=m.build(ao=False); o.name=o.data.name=m.name; out.append(o)
def ring(m,y,r,t,mat,seg=28): m.tube([V((r*math.cos(2*PI*i/seg),y,r*math.sin(2*PI*i/seg))) for i in range(seg+1)],t,mat,8)
Y=(0,1,0)
# the box: a shell on two skids, a lid with a seam, straps, vents; the shoulder stands at its front end
m=Mod('D_Box'); m.box(-.088,.088,-.315,.070,.016,.092,'shell',.010); m.box(-.082,.082,-.300,.012,.092,.099,'shell',.004); m.box(-.0885,.0885,-.306,.061,.058,.0605,'dark',.0)
for s in (-1,1):
    m.extr([(0,0),(.016,0),(.016,.012),(0,.012)],(s*.062-.008,-.300,.004),(s*.062-.008,.050,.004),(0,0,1),'worn'); m.box(s*.062-.009,s*.062+.009,-.322,-.296,.004,.030,'worn',.004); m.box(s*.062-.009,s*.062+.009,.046,.074,.004,.030,'worn',.004)
    for i in range(6): m.box(s*.0884-.0012,s*.0884+.0012,-.262+i*.018,-.252+i*.018,.030,.050,'dark',.0)
    m.box(s*.050-.013,s*.050+.013,-.302,-.010,.0985,.1015,'strap',.001); m.box(s*.050-.017,s*.050+.017,-.190,-.158,.099,.106,'worn',.002)
for x in (-.074,.074):
    for y in (-.300,.055): m.bolt((x,y,.092),(0,0,1),.0050,.0030,'worn',False)
m.lathe([(.058,0),(.058,.006),(.050,.012),(.050,.016),(0,.016)],(0,0,.092),(0,0,1),'worn',36); done(m)
m=Mod('D_Turn'); m.lathe([(.047,0),(.047,.018),(.043,.024),(0,.024)],(0,0,.012),(0,0,1),'shell',36)
for s in (-1,1): m.extr([(-.026,-.020),(.026,-.020),(.026,.030),(.016,.052),(-.016,.052),(-.026,.030)],(s*.050-.006,0,.020),(s*.050+.006,0,.020),(0,0,1),'shell'); m.lathe([(.020,0),(.020,.004),(.012,.007),(0,.007)],(s*.056,0,.050),(s,0,0),'worn',24)
done(m)
# telescopes: a sleeve from the joint, a bare rod that ends in the next joint
for n,r in (('D_Sleeve_U',.0235),('D_Sleeve_L',.0205)):
    m=Mod(n); m.lathe([(r*.8,-.018),(r*1.10,-.012),(r*1.10,.022),(r,.030),(r,.300),(r*1.12,.306),(r*1.12,.336),(r*.86,.340),(r*.80,.340)],(0,0,0),Y,'shell',28); ring(m,.310,r*1.12,.0016,'worn'); ring(m,.331,r*1.12,.0016,'worn')
    m.box(-.0055,.0055,.050,.285,r-.002,r+.0055,'dark',.002); m.tube([V((r*.9,.030,-r*.75)),V((r*1.05,.12,-r*.9)),V((r*1.05,.24,-r*.9)),V((r*.9,.330,-r*.80))],.0032,'cable',8); done(m)
for n,r in (('D_Rod_U',.0165),('D_Rod_L',.0140)):
    m=Mod(n); m.lathe([(0,0),(r,.0),(r,.296),(r*1.45,.300),(r*1.45,.322),(0,.322)],(0,0,0),Y,'worn',26); [ring(m,y,r*1.001,.0007,'dark') for y in (.06,.11,.16,.21,.26)]; done(m)
m=Mod('D_Elbow'); m.lathe([(0,-.047),(.021,-.047),(.026,-.043),(.026,-.012),(.022,-.010),(.022,.010),(.026,.012),(.026,.043),(.021,.047),(0,.047)],(0,0,0),Y,'shell',32); m.lathe([(.013,0),(.013,.003),(0,.003)],(0,.047,0),Y,'worn',20); m.lathe([(.013,0),(.013,.003),(0,.003)],(0,-.047,0),(0,-1,0),'worn',20); done(m)
# the wrist: two rings, eight lamp seats between them, one dull lens above
m=Mod('D_Wrist'); m.lathe([(0,-.030),(.019,-.030),(.027,-.022),(.029,-.014),(.029,.000),(.0245,.002),(.0245,.012),(.029,.014),(.029,.024),(.024,.030),(0,.030)],(0,0,0),Y,'shell',36); m.lathe([(.0165,0),(.0165,.020),(.0145,.024),(.0120,.024),(.0120,.018)],(0,.004,.028),(0,.94,.34),'shell',28); m.box(-.012,.012,-.010,.018,.018,.034,'shell',.004); done(m)
m=Mod('D_Lens'); m.lathe([(.0120,.0185),(.0095,.0215),(.0050,.0232),(0,.0236)],(0,.004,.028),(0,.94,.34),'lens',28); done(m)
for i in range(8):
    a=PI/2+2*PI*(i+.5)/8*-1; m=Mod(f'D_Ring_{i}'); c=V((math.cos(a),0,math.sin(a))); t=V((-math.sin(a),0,math.cos(a))); m.extr([(-.0062,-.0034),(.0062,-.0034),(.0062,.0034),(-.0062,.0034)],V((0,.007,0))+c*.0235,V((0,.007,0))+c*.0268,Y,'lamp'); done(m)
# the palm: two plates with a gap, knuckles, tendons on the back, rubber inside
m=Mod('D_Palm'); P=[(-.030,.020),(.030,.020),(.047,.052),(.049,.090),(.040,.104),(-.040,.104),(-.049,.090),(-.047,.036)]
def plate(z0,z1,mat,k=1.): m.extr([(x*k,(y-.062)*k+.062) for x,y in P],(0,0,z0),(0,0,z1),Y,mat)
plate(-.010,.004,'shell'); plate(.004,.007,'dark',.94); plate(.007,.014,'shell',.97); m.box(-.034,.034,.034,.088,-.0135,-.009,'rubber',.003)
for x in (-.036,0,.036):
    y=.106 if x==0 else .100; m.lathe([(0,-.0135),(.0095,-.0135),(.0115,-.011),(.0115,.011),(.0095,.0135),(0,.0135)],(x,y-.001,.002),(1,0,0),'worn',22); m.tube([V((x*.45,.026,.0155)),V((x*.75,.060,.0185)),V((x*.97,.090,.0165))],.0026,'worn',8)
m.lathe([(0,-.012),(.010,-.012),(.012,-.009),(.012,.009),(.010,.012),(0,.012)],(-.044,.046,-.008),(.2,.3,1),'worn',22); done(m)
# three bones; every finger is made of the same three
def bone(n,L,r0,r1,tip=False):
    m=Mod(n); w=lambda r:[(-r,-r*.72),(-r*.72,-r),(r*.72,-r),(r,-r*.72),(r,r*.55),(r*.55,r),(-r*.55,r),(-r,r*.55)]
    for a,b,p,q in ((.008,L*.55,r0,r0*.94),(L*.55,L-.007,r0*.94,r1)):
        A,B=w(p),w(q)
        for i in range(8): j=(i+1)%8; facing(m,[(A[i][0],a,A[i][1]),(A[j][0],a,A[j][1]),(B[j][0],b,B[j][1]),(B[i][0],b,B[i][1])],V(((A[i][0]+A[j][0])/2,0,(A[i][1]+A[j][1])/2)),'shell')
    for y,q,nn in ((.008,w(r0),-1),(L-.007,w(r1),1)): m.poly([(x,y,z) for x,z in (q if nn>0 else q[::-1])][::-1] if False else [(x,y,z) for x,z in q][::(-1 if nn>0 else 1)],[(0,nn,0)]*8,[(x*2,z*2) for x,z in q],'shell')
    m.box(-r1*.62,r1*.62,.016,L-.014,-r0*1.16,-r0*.9,'rubber',.0015); m.rod(V((0,.006,r0*1.02)),V((0,L-.006,r1*1.05)),.0015,'worn')
    if not tip:
        m.lathe([(0,-r1*1.15),(r1*.95,-r1*1.15),(r1*1.12,-r1*.95),(r1*1.12,r1*.95),(r1*.95,r1*1.15),(0,r1*1.15)],(0,L,0),(1,0,0),'worn',20)
    else: m.lathe([(r1*.98,-.010),(r1*1.02,-.004),(r1*.80,.003),(r1*.42,.0068),(0,.0080)],(0,L-.008,0),(0,1,-.12),'rubber',20); m.lathe([(r1*.60,0),(r1*.42,.010),(0,.013)],(0,L-.008,r1*.55),(0,1,-.25),'worn',14)
    done(m)
bone('D_Bone_0',.068,.0102,.0092); bone('D_Bone_1',.054,.0090,.0080); bone('D_Bone_2',.043,.0078,.0062,True)
for m_ in bpy.data.materials: m_.name=m_.name.replace('Sta_','Dbl_') if m_.name.startswith('Sta_') else m_.name
save(out,ROOT+'/Assets/Double/Models/Double.fbx'); print('wrote',len(out),'parts',sum(tris(o) for o in out),'triangles; materials',sorted({s.material.name for o in out for s in o.material_slots}))
