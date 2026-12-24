# Memory Station: procedural Blender materials (metres), baked to maps by station_bake.py. Reads the CC0 scans, writes nothing.
import bpy, os
THR='C:/Unity/Editors/VANTH/Assets/Threshold/Textures/4K/'; PH='C:/Unity/Editors/VANTH/Handoff/downloads_cc0/polyhaven/'
def img(p,data=False):
    i=bpy.data.images.load(p,check_existing=True)
    if data: i.colorspace_settings.name='Non-Color'
    return i
class G:
    """tiny node-graph helper"""
    def __init__(s,name):
        s.m=bpy.data.materials.new(name); s.m.use_nodes=True; s.t=s.m.node_tree; s.n=s.t.nodes
        for x in list(s.n): s.n.remove(x)
        s.out=s.n.new('ShaderNodeOutputMaterial'); s.b=s.n.new('ShaderNodeBsdfPrincipled'); s.l(s.b.outputs[0],s.out.inputs[0])
        s.pos=s.n.new('ShaderNodeNewGeometry').outputs['Position']; s.uv=s.n.new('ShaderNodeTexCoord').outputs['UV']
        s.sep=s.n.new('ShaderNodeSeparateXYZ'); s.l(s.pos,s.sep.inputs[0])
    def l(s,a,b): s.t.links.new(a,b)
    def set(s,i,v):
        if hasattr(v,'node') or isinstance(v,bpy.types.NodeSocket): s.l(v,i)
        else:
            try: i.default_value=v
            except Exception: i.default_value=(*v,1)
    def math(s,op,a,b=0.,c=0.,clamp=False):
        n=s.n.new('ShaderNodeMath'); n.operation=op; n.use_clamp=clamp
        for i,v in zip(n.inputs,(a,b,c)): s.set(i,v)
        return n.outputs[0]
    def scale(s,v,xyz,rot=(0,0,0)):
        n=s.n.new('ShaderNodeMapping'); s.l(v,n.inputs[0]); n.inputs['Scale'].default_value=xyz; n.inputs['Rotation'].default_value=rot; return n.outputs[0]
    def noise(s,v,sc,det=6,rough=.55,dist=0.):
        n=s.n.new('ShaderNodeTexNoise'); s.l(v,n.inputs['Vector']); n.inputs['Scale'].default_value=sc; n.inputs['Detail'].default_value=det; n.inputs['Roughness'].default_value=rough; n.inputs['Distortion'].default_value=dist; return n.outputs[0]
    def ramp(s,v,a,b,lo=0.,hi=1.):
        n=s.n.new('ShaderNodeMapRange'); n.interpolation_type='SMOOTHSTEP'; s.set(n.inputs[0],v)
        for i,x in zip((1,2,3,4),(a,b,lo,hi)): n.inputs[i].default_value=x
        return n.outputs[0]
    def mix(s,f,a,b,mode='MIX'):
        n=s.n.new('ShaderNodeMix'); n.data_type='RGBA'; n.blend_type=mode; s.set(n.inputs[0],f); s.set(n.inputs[6],a); s.set(n.inputs[7],b); return n.outputs[2]
    def tex(s,path,tile,data=False,v=None):
        n=s.n.new('ShaderNodeTexImage'); n.image=img(path,data); s.l(s.scale(v or s.uv,(1/tile,)*3),n.inputs[0]); return n.outputs[0]
    def ch(s,c,i):
        n=s.n.new('ShaderNodeSeparateColor'); s.l(c,n.inputs[0]); return n.outputs[i]
    def nmap(s,c,st):
        n=s.n.new('ShaderNodeNormalMap'); n.inputs[0].default_value=st; s.l(c,n.inputs[1]); return n.outputs[0]
    def bump(s,h,dist,st=1.,nrm=None):
        n=s.n.new('ShaderNodeBump'); n.inputs['Distance'].default_value=dist; n.inputs['Strength'].default_value=st; s.l(h,n.inputs['Height'])
        if nrm: s.l(nrm,n.inputs['Normal'])
        return n.outputs[0]
    def edge(s,r):
        """1 on worn edges: how far a rounded normal leans from the real one"""
        b=s.n.new('ShaderNodeBevel'); b.samples=6; b.inputs[0].default_value=r; g=s.n.new('ShaderNodeNewGeometry')
        d=s.n.new('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; s.l(b.outputs[0],d.inputs[0]); s.l(g.outputs['Normal'],d.inputs[1]); return s.math('SUBTRACT',1.,d.outputs['Value'])
    def end(s,col,rough,metal=0.,nrm=None):
        s.set(s.b.inputs['Base Color'],col); s.set(s.b.inputs['Roughness'],rough); s.set(s.b.inputs['Metallic'],metal)
        if nrm: s.l(nrm,s.b.inputs['Normal'])
        return s.m

def concrete(name,scan,tile,tint=(1,1,1),seam=(2.4,1.8),streak=.55,skirt=1.,paint=None):
    g=G(name); c=g.tex(THR+f'Thr4K_{scan}_Color.jpg',tile); k=g.tex(THR+f'Thr4K_{scan}_Mask.png',tile,True); n=g.nmap(g.tex(THR+f'Thr4K_{scan}_Normal.jpg',tile,True),1.1)
    c=g.mix(1.,c,(*tint,1),'MULTIPLY'); big=g.noise(g.pos,.35,5); c=g.mix(1.,c,g.mix(g.ramp(big,.3,.7),(.72,.73,.74,1),(1.12,1.1,1.06,1)),'MULTIPLY')
    wav=g.noise(g.pos,1.1,3)
    if paint:   # old wall paint up to 1.35 m, worn away in flakes
        fl=g.noise(g.pos,3.2,9,.68); pk=g.math('MULTIPLY',g.ramp(g.math('ADD',g.sep.outputs[2],g.math('MULTIPLY',wav,.03)),1.365,1.36),g.ramp(fl,.40,.43)); c=g.mix(pk,c,g.mix(g.ramp(big,.3,.7),[x*.8 for x in paint]+[1],[*paint,1]))
    # formwork joints
    b=g.n.new('ShaderNodeTexBrick'); g.l(g.uv,b.inputs[0]); b.offset=0; b.inputs['Scale'].default_value=1; b.inputs['Mortar Size'].default_value=.006; b.inputs['Mortar Smooth'].default_value=.3; b.inputs['Brick Width'].default_value=seam[0]; b.inputs['Row Height'].default_value=seam[1]
    j=b.outputs['Fac'] if 'Fac' in b.outputs else b.outputs[1]
    # run-off: long vertical streaks, strongest high up and under joints
    st=g.ramp(g.noise(g.scale(g.pos,(2.6,2.6,.10)),1.,8,.62),.50,.74); st=g.math('MULTIPLY',st,g.ramp(g.noise(g.pos,.22,3),.38,.62)); c=g.mix(g.math('MULTIPLY',st,streak),c,(.055,.05,.042,1))
    lime=g.math('MULTIPLY',g.ramp(g.noise(g.scale(g.pos,(5,5,.16)),1.,6),.63,.72),g.ramp(g.noise(g.pos,.3,2),.5,.66)); c=g.mix(g.math('MULTIPLY',lime,.4),c,(.62,.6,.55,1))
    # hairline cracks
    warp=g.n.new('ShaderNodeVectorMath'); warp.operation='ADD'; nz=g.n.new('ShaderNodeTexNoise'); g.l(g.pos,nz.inputs['Vector']); nz.inputs['Scale'].default_value=1.7; nz.inputs['Detail'].default_value=8; g.l(g.pos,warp.inputs[0]); g.l(nz.outputs[1],warp.inputs[1])
    v=g.n.new('ShaderNodeTexVoronoi'); v.feature='DISTANCE_TO_EDGE'; g.l(warp.outputs[0],v.inputs['Vector']); v.inputs['Scale'].default_value=.42
    cr=g.math('MULTIPLY',g.ramp(v.outputs['Distance'],.004,.0012),g.ramp(g.noise(g.pos,.5,2),.52,.6)); c=g.mix(g.math('MULTIPLY',cr,.8),c,(.03,.028,.025,1)); c=g.mix(g.math('MULTIPLY',j,.6),c,(.05,.048,.045,1))
    # dirt where wall meets floor
    low=g.math('MULTIPLY',g.ramp(g.math('ADD',g.sep.outputs[2],g.math('MULTIPLY',wav,-.5)),.25,-.25),skirt); c=g.mix(g.math('MULTIPLY',low,.75),c,(.045,.038,.03,1))
    r=g.math('SUBTRACT',1.02,g.math('MULTIPLY',g.ch(k,1),.55)); r=g.math('SUBTRACT',r,g.math('MULTIPLY',st,.32)); h=g.math('SUBTRACT',g.math('MULTIPLY',j,-1.),cr)
    return g.end(c,r,0.,g.bump(h,.006,.9,n))

def paint(name,col,rust=.5,rough=.42,edge=.012,chip=.0,grime=.5,peel=1.):
    g=G(name); vary=g.noise(g.pos,.9,4); c=g.mix(g.ramp(vary,.3,.7),[x*.82 for x in col]+[1],[min(1,x*1.1) for x in col]+[1])
    e=g.math('MULTIPLY',g.ramp(g.edge(edge*1.8),.015,.11),g.ramp(g.noise(g.pos,14,6,.7),.38,.54)); f=g.noise(g.pos,5.5,10,.7); chips=g.ramp(f,.655-chip,.668-chip); bare=g.math('MAXIMUM',e,chips)
    halo=g.math('MULTIPLY',g.math('MAXIMUM',g.ramp(f,.575-chip,.665-chip),g.math('MULTIPLY',e,.6)),rust)
    run=g.math('MULTIPLY',g.ramp(g.noise(g.scale(g.pos,(9,9,.35)),1.,7,.6),.52,.75),grime); c=g.mix(g.math('MULTIPLY',run,.65),c,(.07,.06,.048,1))
    sc=g.math('MULTIPLY',g.ramp(g.noise(g.scale(g.pos,(1.5,60,60),(.5,.3,.7)),1.,3),.71,.76),.45); c=g.mix(sc,c,[min(1,x*1.7+.05) for x in col]+[1])
    c=g.mix(halo,c,g.mix(g.noise(g.pos,30,5),(.16,.055,.02,1),(.33,.13,.045,1)))
    steel=g.mix(g.ramp(g.noise(g.pos,22,6),.4,.6),(.11,.05,.028,1),(.34,.32,.30,1)); c=g.mix(bare,c,steel)
    low=g.math('MULTIPLY',g.ramp(g.math('ADD',g.sep.outputs[2],g.math('MULTIPLY',vary,-.3)),.22,-.1),.6); c=g.mix(low,c,(.05,.042,.034,1))
    r=g.math('ADD',rough,g.math('MULTIPLY',g.noise(g.pos,3.5,7),.22)); r=g.math('ADD',r,g.math('MULTIPLY',halo,.35)); r=g.math('ADD',r,g.math('MULTIPLY',run,.15),0,True)
    h=g.math('SUBTRACT',g.math('MULTIPLY',g.noise(g.pos,160,2),.12*peel),bare); return g.end(c,g.math('SUBTRACT',r,.08),g.math('MULTIPLY',bare,.55),g.bump(h,.0009,.8))

def galv(name,ring=None,tint=(.60,.62,.63),rough=.33):
    g=G(name); v=g.n.new('ShaderNodeTexVoronoi'); g.l(g.pos,v.inputs['Vector']); v.inputs['Scale'].default_value=38; cell=g.ch(v.outputs['Color'],0)
    c=g.mix(g.math('MULTIPLY',cell,.5),[*tint,1],[x*.72 for x in tint]+[1]); d=g.ramp(g.noise(g.scale(g.pos,(1.2,1.2,2)),1.6,8,.65),.42,.72); c=g.mix(g.math('MULTIPLY',d,.55),c,(.16,.14,.115,1))
    white=g.ramp(g.noise(g.pos,7,8,.7),.62,.7); c=g.mix(g.math('MULTIPLY',white,.35),c,(.6,.6,.57,1))
    r=g.math('ADD',rough,g.math('ADD',g.math('MULTIPLY',cell,.1),g.math('MULTIPLY',d,.35))); n=None
    if ring:
        s=g.math('FRACT',g.math('DIVIDE',g.sep.outputs[ring],.13)); h=g.ramp(g.math('ABSOLUTE',g.math('SUBTRACT',s,.5)),.10,.02); c=g.mix(g.math('MULTIPLY',h,.25),c,(.1,.095,.09,1)); n=g.bump(h,.009,1.)
    elif ring==0:
        s=g.math('FRACT',g.math('DIVIDE',g.sep.outputs[0],.13)); h=g.ramp(g.math('ABSOLUTE',g.math('SUBTRACT',s,.5)),.10,.02); c=g.mix(g.math('MULTIPLY',h,.25),c,(.1,.095,.09,1)); n=g.bump(h,.009,1.)
    return g.end(c,r,g.math('SUBTRACT',1.,g.math('MULTIPLY',d,.5)),n)

def rusty(name,base=(.12,.075,.05)):
    g=G(name); a=g.noise(g.pos,4.5,10,.68); c=g.mix(g.ramp(a,.35,.65),[*base,1],(.30,.125,.05,1)); c=g.mix(g.ramp(g.noise(g.pos,26,6),.5,.7),c,(.07,.04,.028,1))
    return g.end(c,g.math('ADD',.62,g.math('MULTIPLY',a,.3)),.25,g.bump(a,.004,.8))

def floor(name,zones,wet):
    """one slab: worn screed, painted zones [(x0,x1,y0,y1,colour)], water only along the drain path"""
    g=G(name); d=PH+'concrete_floor_worn_001/'; f={k:p for p in _files(d) for k in ('diff','nor_gl','rough') if k in p}
    c=g.tex(f['diff'],3.); a=g.tex(f['rough'],3.,True); n=g.nmap(g.tex(f['nor_gl'],3.,True),.9); c=g.mix(1.,c,(1.02,1.0,.96,1),'MULTIPLY')
    X,Y=g.sep.outputs[0],g.sep.outputs[1]; wob=g.math('MULTIPLY',g.math('SUBTRACT',g.noise(g.pos,9,4),.5),.012); wear=g.noise(g.pos,1.6,11,.72); lane=g.noise(g.pos,.33,3); r=g.math('MULTIPLY',g.ch(a,1),1.0); pk_all=0.
    for x0,x1,y0,y1,col,gone in zones:
        m=1.
        for v,a0,s in ((X,x0,1),(X,x1,-1),(Y,y0,1),(Y,y1,-1)): m=g.math('MULTIPLY',m,g.ramp(g.math('MULTIPLY',g.math('SUBTRACT',g.math('ADD',v,wob),a0),s),-.003,.003))
        k=g.math('MULTIPLY',m,g.ramp(g.math('ADD',wear,g.math('MULTIPLY',g.math('SUBTRACT',lane,.5),-.35)),gone,gone+.035)); tone=g.mix(g.ramp(g.noise(g.pos,.8,8),.3,.7),[x*.7 for x in col]+[1],[*col,1])
        c=g.mix(g.math('MULTIPLY',k,.93),c,tone); r=g.mix(k,r,g.math('ADD',.26,g.math('MULTIPLY',wear,.32))); r=g.ch(r,0)
    dirt=g.ramp(g.noise(g.pos,.55,9,.66),.48,.75); c=g.mix(g.math('MULTIPLY',dirt,.55),c,(.075,.064,.05,1)); r=g.math('ADD',r,g.math('MULTIPLY',dirt,.22))
    scuff=g.math('MULTIPLY',g.ramp(g.noise(g.scale(g.pos,(.9,14,1),(0,0,.12)),1.,5),.66,.72),.5); c=g.mix(scuff,c,(.03,.028,.026,1))
    w=None
    for x0,x1,y0,y1 in wet:   # distance to the water path, broken up by noise
        dx=g.math('MAXIMUM',g.math('SUBTRACT',x0,X),g.math('SUBTRACT',X,x1)); dy=g.math('MAXIMUM',g.math('SUBTRACT',y0,Y),g.math('SUBTRACT',Y,y1)); q=g.math('MAXIMUM',g.math('MAXIMUM',dx,dy),0.); w=q if w is None else g.math('MINIMUM',w,q)
    if w is not None:
        h=g.math('ADD',w,g.math('MULTIPLY',g.math('SUBTRACT',g.noise(g.pos,.9,6),.47),2.6)); damp=g.ramp(h,.55,-.1); pud=g.ramp(h,-.02,-.16)
        c=g.mix(g.math('MULTIPLY',damp,.55),c,(.03,.028,.026,1)); r=g.math('MULTIPLY',r,g.math('SUBTRACT',1.,g.math('MULTIPLY',damp,.45))); r=g.ch(g.mix(pud,r,(.035,.035,.035,1)),0)
        flat=g.n.new('ShaderNodeNewGeometry').outputs['Normal']; mx=g.n.new('ShaderNodeMix'); mx.data_type='VECTOR'; g.l(pud,mx.inputs[0]); g.l(n,mx.inputs[4]); g.l(flat,mx.inputs[5]); n=mx.outputs[1]
    return g.end(c,g.math('MULTIPLY',r,.92,0,True),0.,n)
def _files(d):
    o=[]
    for r,_,f in os.walk(d): o+=[os.path.join(r,x) for x in f if x.endswith(('.jpg','.png'))]
    return o
def flat(name,col,rough=.5,metal=0.):
    g=G(name); c=g.mix(g.ramp(g.noise(g.pos,6,6),.35,.7),[*col,1],[x*.6 for x in col]+[1]); return g.end(c,g.math('ADD',rough,g.math('MULTIPLY',g.noise(g.pos,11,5),.2)),metal)
def glow(name,col,e):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value=(*col,1); b.inputs['Emission Strength'].default_value=e; b.inputs['Base Color'].default_value=(.8,.8,.8,1); return m
