"""Memory Station: CC0 props from Poly Haven, one mesh and one material each, with packed masks (R metal, G occlusion, B height, A smoothness).
   blender -b --factory-startup --python station_props.py -- <root> [names]"""
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh, numpy as np; from mathutils import Vector, Matrix
import stkit as K
A=sys.argv[sys.argv.index('--')+1:]; ROOT=A[0]; SRC=ROOT+'/Handoff/downloads_cc0/polyhaven/'; OUT=ROOT+'/Assets/PostArtifact/Station'
P=dict(industrial_storage_cart='Cart',korean_fire_extinguisher_01='Extinguisher',metal_stool_01='Stool',cardboard_box_01='CardBox',utility_box_01='UtilityBox1',utility_box_02='UtilityBox2',worn_metal_rack='Rack',plastic_broom='Broom',clipboard='Clipboard',security_camera_01='Camera',metal_toolbox='Toolbox',WetFloorSign_01='WetSign',pipe_wrench='Wrench',
    # Room 380
    metal_office_desk='Desk',desk_lamp_arm_01='DeskLamp',metal_tool_chest='ToolChest',bench_vice_01='Vice',cross_pein_hammer='Hammer',small_oil_can_01='OilCan',old_drill_press='DrillPress',old_military_crate='Crate',metal_trash_can='Bin',
    modified_thermos='Thermos',retro_multimeter='Meter',stationery_supplies='Pens',industrial_wall_lamp='WallLamp',hand_truck='HandTruck',rusted_hacksaw='Hacksaw',oil_tin='OilTin',vintage_stapler='Stapler',adjustable_wrench='Wrench2',
    barrel_03='Barrel',old_military_compressor='Compressor',ladder_sectioned_01='Ladder',tool_cart='ToolCart',plastic_jerrycan='Jerrycan',combination_wrench='Wrench3',screwdriver='Screwdriver',power_box_01='PowerBox',fire_alarm='FireAlarm')
for name,short in P.items():
    if len(A)>1 and short not in A[1:]: continue
    K.fresh(); d=SRC+name; g=[f for f in os.listdir(d) if f.endswith('.gltf')][0]; bpy.ops.import_scene.gltf(filepath=f'{d}/{g}'); bpy.context.view_layer.update()
    ms=[o for o in bpy.data.objects if o.type=='MESH']; mats={s.material for o in ms for s in o.material_slots}
    for o in ms: m=o.matrix_world.copy(); o.parent=None; o.data=o.data.copy(); o.matrix_world=Matrix(); N=None; o.data.transform(m)
    if short=='Pens':     # the asset shows its parts one above the other like on a board: the rubber and two pencils go flat on the desk, the rest into the cup
        n=0
        for o in sorted(ms,key=lambda o:o.name):
            c=np.array([v.co for v in o.data.vertices]); lo,hi=c.min(0),c.max(0); R=Matrix.Translation((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2])); L=(hi[0]-lo[0])/2
            if 'cup' in o.name: M=R
            elif 'eraser' in o.name: M=Matrix.Translation((.010,-.070,0))@Matrix.Rotation(.5,4,'Z')@R
            elif 'used' in o.name: M=Matrix.Translation((.135,.022,0))@Matrix.Rotation(.2,4,'Z')@R
            elif 'new_a' in o.name: M=Matrix.Translation((.155,-.035,0))@Matrix.Rotation(-.10,4,'Z')@R
            else: w=.5+n*1.31; n+=1; M=Matrix.Translation((.008*math.cos(w),.008*math.sin(w),.008))@Matrix.Rotation(w,4,'Z')@Matrix.Rotation(.22+.03*(n%2),4,'Y')@Matrix.Translation((0,0,L))@Matrix.Rotation(math.pi/2 if n%2 else -math.pi/2,4,'Y')@R
            o.data.transform(M)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in ms]; bpy.context.view_layer.objects.active=ms[0]
    if len(ms)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active; c=np.array([v.co for v in o.data.vertices]); lo,hi=c.min(0),c.max(0); o.data.transform(Matrix.Translation((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2]))); o.name='Prop_'+short
    if short=='Bin':      # the asset holds two cans: one is enough
        bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.x>0],context='VERTS'); bm.to_mesh(o.data); bm.free(); c=np.array([v.co for v in o.data.vertices]); lo,hi=c.min(0),c.max(0); o.data.transform(Matrix.Translation((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2])))
    names=[]; seen={}; lim=1024 if short in ('WetSign','Wrench','Clipboard','Broom','Hammer','OilCan','Thermos','Meter','Pens','WallLamp','Hacksaw','OilTin','Stapler','Wrench2','Vice','DeskLamp','Bin') else 2048
    for i,s in enumerate(o.material_slots):
        m=s.material; key='Sta_P_'+short+('' if i==0 else str(i+1)); im={}; b=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        for l in m.node_tree.links:
            n=l.from_node
            if n.type=='TEX_IMAGE' and n.image:
                f=os.path.basename(bpy.path.abspath(n.image.filepath)).lower(); im['c' if 'diff' in f or 'col' in f else 'n' if 'nor' in f else 'a' if 'arm' in f else 'r' if 'rough' in f else 'm' if 'metal' in f else f]=n.image
        print(short,i,m.name,{k:(os.path.basename(v.filepath),tuple(v.size)) for k,v in im.items()},m.blend_method if hasattr(m,'blend_method') else '')
        if im['c'].filepath in seen: names.append(seen[im['c'].filepath]); continue      # the same pictures: the same material
        seen[im['c'].filepath]=key
        def px(v):
            v.colorspace_settings.name='Non-Color'
            if v.size[0]>lim: v.scale(lim,lim)
            w,h=v.size; a=np.empty(w*h*4,np.float32); v.pixels.foreach_get(a); return a.reshape(h,w,4)
        def put(a,n,ext):
            h,w=a.shape[:2]; j=bpy.data.images.new(n,w,h,alpha=ext=='png'); j.colorspace_settings.name='Non-Color'; j.alpha_mode='CHANNEL_PACKED' if ext=='png' else 'NONE'; j.pixels.foreach_set(np.ascontiguousarray(a).ravel()); j.filepath_raw=f'{OUT}/Textures/{n}.{ext}'; j.file_format='PNG' if ext=='png' else 'JPEG'; bpy.context.scene.render.image_settings.quality=94; j.save()
        put(px(im['c']),key+'_Color','jpg'); put(px(im['n']),key+'_Normal','jpg')
        if 'a' in im: a=px(im['a']); k=np.dstack([a[...,2],a[...,0],np.full_like(a[...,0],.5),1-a[...,1]])
        else: r=px(im['r']); mt=px(im['m'])[...,2] if 'm' in im else np.zeros_like(r[...,0]); k=np.dstack([mt,np.ones_like(mt),np.full_like(mt,.5),1-r[...,1]])
        if k[...,1].mean()<.05: k[...,1]=1      # this asset has no occlusion in its packed picture
        put(k,key+'_Mask','png'); names.append(key)
    for i,n in enumerate(names): o.data.materials[i]=bpy.data.materials.new(n)
    uv=[l.name for l in o.data.uv_layers]; [o.data.uv_layers.remove(o.data.uv_layers[n]) for n in uv[1:]]
    for n in [a.name for a in o.data.color_attributes]: o.data.color_attributes.remove(o.data.color_attributes[n])
    q=o.data.color_attributes.new('Col','FLOAT_COLOR','CORNER'); q.data.foreach_set('color',[0.,1.,.5,0.]*len(o.data.loops)); print('  size',(hi-lo).round(2),'tris',K.tris(o)); K.save([o],f'{OUT}/Models/Prop_{short}.fbx')
if len(A)==1 or 'Extinguisher' in A[1:]:      # its lettering is replaced: stand, body label and inspection tag now use the station's own sheet
    K.fresh(); T=OUT+'/Textures/'; rng=np.random.default_rng(3)
    def rd(n): v=bpy.data.images.load(T+n); v.colorspace_settings.name='Non-Color'; w,h=v.size; a=np.empty(w*h*4,np.float32); v.pixels.foreach_get(a); return a.reshape(h,w,4)[::-1].copy()
    def wr(a,n):
        h,w=a.shape[:2]; al=n.endswith('png'); j=bpy.data.images.new(n,w,h,alpha=al); j.colorspace_settings.name='Non-Color'; j.alpha_mode='CHANNEL_PACKED' if al else 'NONE'; j.pixels.foreach_set(np.ascontiguousarray(a[::-1]).ravel()); j.filepath_raw=T+n; j.file_format='PNG' if al else 'JPEG'; j.save()
    def cell(n,w,h):
        x,y,cw,ch=K.SHEET[n]; s=sheet[y+2:y+ch-2,x+2:x+cw-2,:3]; yy=np.linspace(0,s.shape[0]-1,h); xx=np.linspace(0,s.shape[1]-1,w); y0=yy.astype(int); x0=xx.astype(int); y1=np.minimum(y0+1,s.shape[0]-1); x1=np.minimum(x0+1,s.shape[1]-1); fy=(yy-y0)[:,None,None]; fx=(xx-x0)[None,:,None]
        return (s[y0][:,x0]*(1-fx)+s[y0][:,x1]*fx)*(1-fy)+(s[y1][:,x0]*(1-fx)+s[y1][:,x1]*fx)*fy
    def patch(a,y0,y1,x0,x1,sy,sx,f=14):
        h,w=y1-y0,x1-x0; r=np.minimum(np.minimum(np.arange(h),np.arange(h)[::-1])[:,None],np.minimum(np.arange(w),np.arange(w)[::-1])[None]); k=np.clip(r/f,0,1)[...,None]; a[y0:y1,x0:x1]=a[y0:y1,x0:x1]*(1-k)+a[sy:sy+h,sx:sx+w].copy()*k
    sheet=rd('Sta_Labels.png'); wear=rd('Sta_Wear.png'); dirt=lambda h,w:np.clip(1.02-.55*np.clip(wear[300:300+h,200:200+w,0:1]-.55,0,1)-.35*np.clip(wear[300:300+h,200:200+w,1:2]-.8,0,1)*4,0,1)*np.array([.80,.77,.69])
    for q,e in (('Color','jpg'),('Normal','jpg'),('Mask','png')):
        n=f'Sta_P_Extinguisher_{q}.{e}'; a=rd(n); patch(a,26,244,16,654,424,130); patch(a,1190,1390,380,880,960,380)
        if q=='Color': a[1120:1380,448:812,:3]=cell('powder',364,260)*dirt(260,364)
        if q=='Normal': a[1120:1380,448:812,:3]=(.5,.5,1)
        wr(a,n)
    n='Sta_P_Extinguisher3_Color.jpg'; a=rd(n); h,w=a.shape[:2]; k=(a[...,:3].max(2,keepdims=True)>.03); art=cell('tag',w,h)*np.clip(1.02-.5*np.clip(np.tile(wear,(2,2,1))[:h,:w,0:1]-.5,0,1),0,1)*np.array([.80,.77,.69]); a[...,:3]=np.where(k,art,a[...,:3]); wr(a,n); print('extinguisher relabelled')
