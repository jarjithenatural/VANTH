"""Memory Station: bakes a hero object's layered Blender materials to colour, normal and packed mask, and exports it.
   blender -b --factory-startup --python station_bake.py -- <root> <mcc|door> <pixels> [preview.jpg]"""
import sys,os,math,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np; from mathutils import Vector
from stkit import *; import stkit, station_mats as T, station_equip as E
a=sys.argv[sys.argv.index('--')+1:]; ROOT,WHAT,PX=a[0],a[1],int(a[2]); OUT=ROOT+'/Assets/PostArtifact/Station'; t0=time.time(); fresh(); sc=bpy.context.scene
def sheet():
    g=T.G('sheet'); n=g.n.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(OUT+'/Textures/Sta_Labels.png'); g.l(g.uv,n.inputs[0]); d=g.ramp(g.noise(g.pos,18,9,.7),.50,.78); s=g.ramp(g.noise(g.scale(g.pos,(9,9,.5)),1.,7),.5,.8)
    c=g.mix(1.,n.outputs[0],(.74,.71,.62,1),'MULTIPLY'); c=g.mix(g.math('MULTIPLY',d,.45),c,(.10,.08,.055,1)); c=g.mix(g.math('MULTIPLY',s,.4),c,(.09,.075,.05,1)); return g.end(c,g.math('ADD',.34,g.math('MULTIPLY',d,.35)))
def mats():
    P,GV,FL=T.paint,T.galv,T.flat; M={}
    M.update(cab=P('cab',(.185,.225,.245),.75,.40,.009,-.005,.95),dark=P('dark',(.045,.047,.05),.7,.5),frame=P('frame',(.20,.215,.21),.7,.45,.012,.0,.6),door=P('door',(.095,.185,.19),.7,.42,.013,.0,.7),steel=GV('steel',None,(.45,.45,.44),.32),steelw=GV('steelw',None,(.36,.36,.35),.42),plate=GV('plate',None,(.42,.43,.42),.45),handle=GV('handle',None,(.80,.76,.66),.16),black=FL('black',(.018,.018,.02),.42),white=FL('white',(.62,.62,.58),.4),label=FL('label',(.50,.49,.43),.55),warn=FL('warn',(.55,.36,.03),.5),void=FL('void',(.006,.006,.006),.8),rubber=FL('rubber',(.02,.02,.021),.6),cbl_r=FL('cbl_r',(.26,.022,.014),.5),cbl_b=FL('cbl_b',(.02,.07,.20),.5),cbl_o=FL('cbl_o',(.38,.13,.015),.5),lens_r=FL('lens_r',(.25,.01,.008),.12),lens_g=FL('lens_g',(.01,.12,.03),.12),lens_a=FL('lens_a',(.35,.16,.01),.12),btn_g=FL('btn_g',(.015,.10,.035),.4),btn_r=FL('btn_r',(.24,.02,.014),.4),sheet=sheet()); M['in']=P('in',(.30,.31,.29),.4,.5,.006,-.03,.7)
    for k,m in M.items(): m.name='Sta_'+k
    return M
M=mats()
if WHAT=='mcc': mods=[E.mcc('A',1),E.mcc('B',2),E.mcc('C',3),E.mcc('D',4),E.mcc_end(-1),E.busduct(),E.mcc_end(1)]; NAME='Sta_MCC'; gap=1.6; margin=3
else: mods=[E.door_frame(),E.door_leaf()]; NAME='Sta_Door'; gap=0; margin=3
objs=[]
for i,m in enumerate(mods):
    o=m.build(ao=False); near=[k for k in range(len(m.F))]; at=o.data.attributes.new('keep','INT','FACE'); at.data.foreach_set('value',[int(k) for k in m.K]); o['key']=m.name; at=o.data.attributes.new('dens','FLOAT','FACE'); at.data.foreach_set('value',m.D)
    if WHAT=='door' and i==1: o.location=(-E.DW/2,-.075,0)
    else: o.location=(i*gap,0,0)
    objs.append(o); print(m.name,'tris',tris(o))
# ---- one atlas for all of them
for o in objs: o.data.uv_layers.new(name='atlas'); o.data.uv_layers.active=o.data.uv_layers['atlas']; o.data.uv_layers['atlas'].active_render=False; o.data.uv_layers['m'].active_render=True
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(50),island_margin=0,area_weight=0,correct_aspect=True,scale_to_bounds=False); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
for o in objs:   # faces nobody can look at closely get fewer pixels
    u=o.data.uv_layers['atlas'].data; D=o.data.attributes['dens'].data
    for p in o.data.polygons:
        k=D[p.index].value
        if k<1: c=sum((u[l].uv for l in p.loop_indices),Vector((0,0)))/p.loop_total; [setattr(u[l],'uv',c+(u[l].uv-c)*k) for l in p.loop_indices]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True,scale=True,margin_method='FRACTION',margin=margin/PX,shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
uv=np.concatenate([np.array([d.uv for d in o.data.uv_layers['atlas'].data]) for o in objs]); area3=sum(p.area for o in objs for p in o.data.polygons)
ar=0
for o in objs:
    u=np.array([d.uv for d in o.data.uv_layers['atlas'].data])
    for p in o.data.polygons: q=u[p.loop_start:p.loop_start+p.loop_total]; x,y=q[:,0],q[:,1]; ar+=abs(np.dot(x,np.roll(y,-1))-np.dot(y,np.roll(x,-1)))/2
print('uv range',uv.min().round(3),uv.max().round(3),'filled',round(ar,3),'pixels per metre',round(PX*math.sqrt(ar/area3)),round(time.time()-t0,1),'s')
# ---- bake
sc.render.engine='CYCLES'; cy=sc.cycles; p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='OPTIX'; p.get_devices()
for d in p.devices: d.use=d.type=='OPTIX'
cy.device='GPU'; cy.use_denoising=False; w=bpy.data.worlds.new('w'); sc.world=w; sc.render.bake.margin=margin+2; sc.render.bake.margin_type='EXTEND'; sc.render.bake.use_clear=True
im=bpy.data.images.new('b',PX,PX,float_buffer=True,alpha=False); im.colorspace_settings.name='Non-Color'
used={s.material for o in objs for s in o.material_slots}
for m in used: n=m.node_tree.nodes.new('ShaderNodeTexImage'); n.image=im; n.name='bake'; m.node_tree.nodes.active=n
def grab(): b=np.empty(PX*PX*4,np.float32); im.pixels.foreach_get(b); return b.reshape(PX,PX,4)[::-1,:,:3].copy()
def emit(sock):
    back=[]
    for m in used:
        t=m.node_tree; b=next(n for n in t.nodes if n.type=='BSDF_PRINCIPLED'); out=next(n for n in t.nodes if n.type=='OUTPUT_MATERIAL'); e=t.nodes.new('ShaderNodeEmission'); i=b.inputs[sock]
        if i.is_linked: t.links.new(i.links[0].from_socket,e.inputs[0])
        else: v=i.default_value; e.inputs[0].default_value=tuple(v) if hasattr(v,'__len__') else (v,v,v,1)
        t.links.new(e.outputs[0],out.inputs[0]); back.append((t,b,out,e))
    bpy.ops.object.bake(type='EMIT'); r=grab()
    for t,b,out,e in back: t.links.new(b.outputs[0],out.inputs[0]); t.nodes.remove(e)
    return r
cy.samples=24; col=emit('Base Color'); rough=emit('Roughness')[...,0]; metal=emit('Metallic')[...,0]; print('surface baked',round(time.time()-t0,1),'s')
cy.samples=8; sc.render.bake.normal_space='TANGENT'; bpy.ops.object.bake(type='NORMAL'); nrm=grab()
w.light_settings.distance=.35; cy.samples=48; bpy.ops.object.bake(type='AO'); ao=grab()[...,0]; print('baked',round(time.time()-t0,1),'s')
def srgb(x): x=np.clip(x,0,1); return np.where(x<=.0031308,x*12.92,1.055*x**(1/2.4)-.055)
def store(name,a,alpha=False):
    b=np.ones((PX,PX,4),np.float32); b[...,:a.shape[2]]=np.clip(a,0,1); i=bpy.data.images.new(name,PX,PX,alpha=alpha); i.colorspace_settings.name='Non-Color'; i.alpha_mode='CHANNEL_PACKED' if alpha else 'NONE'; i.pixels.foreach_set(b[::-1].ravel()); i.filepath_raw=f'{OUT}/Textures/{name}.png'; i.file_format='PNG'; i.save(); return i
store(NAME+'_Color',srgb(col)); store(NAME+'_Normal',nrm); store(NAME+'_Mask',np.dstack([metal,np.clip(ao*1.06,0,1)**1.15,np.full_like(ao,.5),1-rough]),True)
if len(a)>3:   # quick look with the baked maps only
    m=bpy.data.materials.new('look'); m.use_nodes=True; t=m.node_tree; b=t.nodes['Principled BSDF']; L=t.links.new; un=t.nodes.new('ShaderNodeUVMap'); un.uv_map='atlas'
    def tx(n,data): x=t.nodes.new('ShaderNodeTexImage'); x.image=bpy.data.images.load(f'{OUT}/Textures/{NAME}_{n}.png'); x.image.colorspace_settings.name='Non-Color' if data else 'sRGB'; x.image.alpha_mode='CHANNEL_PACKED'; L(un.outputs[0],x.inputs[0]); return x
    L(tx('Color',0).outputs[0],b.inputs['Base Color']); k=tx('Mask',1); s=t.nodes.new('ShaderNodeSeparateColor'); L(k.outputs[0],s.inputs[0]); L(s.outputs[0],b.inputs['Metallic']); v=t.nodes.new('ShaderNodeMath'); v.operation='SUBTRACT'; v.inputs[0].default_value=1; L(k.outputs[1],v.inputs[1]); L(v.outputs[0],b.inputs['Roughness']); nm=t.nodes.new('ShaderNodeNormalMap'); nm.uv_map='atlas'; L(tx('Normal',1).outputs[0],nm.inputs[1]); L(nm.outputs[0],b.inputs['Normal'])
    keepm=[[s.material for s in o.material_slots] for o in objs]
    for o in objs:
        for s in o.material_slots: s.material=m
    old=[o.location.copy() for o in objs]
    if WHAT=='mcc':
        for i,o in enumerate(objs[:4]): o.location=(i*.602,0,0)
        objs[4].location=(0,0,0); objs[5].location=(0,0,0)
    cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co; cam.sensor_fit='VERTICAL'; cam.angle=math.radians(62); q,l=((1.55,-1.75,1.6),(1.25,0,1.15)) if WHAT=='mcc' else ((.75,-2.1,1.6),(.0,0,1.25)); co.location=q; co.rotation_euler=(Vector(l)-Vector(q)).to_track_quat('-Z','Y').to_euler()
    for pz,e,sz in (((-.6,-1.8,2.9),75,(1.6,.12)),((2.9,-2.2,2.6),40,(1.6,.12))):
        l=bpy.data.lights.new('l','AREA'); l.shape='RECTANGLE'; l.size,l.size_y=sz; l.energy=e; o=bpy.data.objects.new('l',l); o.location=pz; o.rotation_euler=(Vector((1,0,1.1))-Vector(pz)).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o)
    w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.04,.042,.045,1); cy.samples=64; cy.use_denoising=True; sc.render.resolution_x,sc.render.resolution_y=1600,1000; sc.view_settings.view_transform='AgX'; sc.render.image_settings.file_format='JPEG'; sc.render.filepath=a[3]; bpy.ops.render.render(write_still=True)
    for o,k,l in zip(objs,keepm,old):
        o.location=l
        for s,q in zip(o.material_slots,k): s.material=q
# ---- export: one material, one uv set, a far version made of the flagged polygons
bk=bpy.data.materials.new(NAME); out=[]
for o in objs:
    o.location=(0,0,0); K=[d.value for d in o.data.attributes['keep'].data]
    far=None
    if WHAT=='mcc' and not all(K):
        far=o.copy(); far.data=o.data.copy(); sc.collection.objects.link(far); import bmesh; bm=bmesh.new(); bm.from_mesh(far.data); ly=bm.faces.layers.int['keep']; tiny=[f for f in bm.faces if not f[ly] or f.calc_area()<.00006]; bmesh.ops.delete(bm,geom=tiny,context='FACES'); bm.to_mesh(far.data); bm.free(); far.name=o['key']+'_LOD1'; o.name=o['key']+'_LOD0'
    else: o.name=o['key']
    for q in (o,far):
        if not q: continue
        d=q.data; N=[tuple(c.vector) for c in d.corner_normals]; d.uv_layers.remove(d.uv_layers['m']); d.materials.clear(); d.materials.append(bk); d.polygons.foreach_set('material_index',[0]*len(d.polygons)); c=d.color_attributes['Col']; c.data.foreach_set('color',[1.,1.,.5,0.]*len(d.loops)); d.normals_split_custom_set(N); [d.attributes.remove(d.attributes[z]) for z in ('keep','dens')]; print(q.name,'tris',tris(q),'light charts',lmuv(q)); out.append(q)
save(out,f'{OUT}/Models/{NAME}.fbx')
if WHAT=='door':
    fresh(); [bpy.data.materials.new('Sta_'+k) for k in ('sheet','steelw')]; P=[]
    for n in (378,379,380,381,382): P+=[m.build(ao=False) for m in E.plate(n)]
    save(P,f'{OUT}/Models/Sta_DoorPlates.fbx')
print('done',round(time.time()-t0,1),'s')
