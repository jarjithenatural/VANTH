# Preview pictures of the template. Read by district_blocks.py when called with: <out> <render dir> <views> <samples>
FOG=(.36,.385,.41); K=.00042
for n,mt in MT.items():
    mt.use_nodes=True; t=mt.node_tree; b=t.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*COL[n],1); b.inputs['Roughness'].default_value=.25 if n in('glass','water') else .85; out=t.nodes['Material Output']
    if n=='lampface': b.inputs['Emission Color'].default_value=(.9,.97,1,1); b.inputs['Emission Strength'].default_value=4
    L=t.nodes.new('ShaderNodeLightPath'); m=t.nodes.new('ShaderNodeMath'); m.operation='MULTIPLY'; m.inputs[1].default_value=-K; e=t.nodes.new('ShaderNodeMath'); e.operation='EXPONENT'; s=t.nodes.new('ShaderNodeMath'); s.operation='SUBTRACT'; s.inputs[0].default_value=1; q=t.nodes.new('ShaderNodeMath'); q.operation='MULTIPLY'; em=t.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value=(*FOG,1); mx=t.nodes.new('ShaderNodeMixShader')
    t.links.new(L.outputs['Ray Length'],m.inputs[0]); t.links.new(m.outputs[0],e.inputs[0]); t.links.new(e.outputs[0],s.inputs[1]); t.links.new(s.outputs[0],q.inputs[0]); t.links.new(L.outputs['Is Camera Ray'],q.inputs[1]); t.links.new(q.outputs[0],mx.inputs[0]); t.links.new(b.outputs[0],mx.inputs[1]); t.links.new(em.outputs[0],mx.inputs[2]); t.links.new(mx.outputs[0],out.inputs[0])
for o in OB:
    if o.name.startswith('COL_') or o.name.startswith('TREE_'): o.hide_render=True
for x,y,k,a,s in T:
    o=bpy.data.objects.new('t',bpy.data.objects['TREE_%d'%k].data); o.location=(x,y,g(x,y)-.05); o.rotation_euler=(0,0,a); o.scale=(s,)*3; sc.collection.objects.link(o)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; t=w.node_tree; bg=t.nodes['Background']; c0=t.nodes.new('ShaderNodeTexCoord'); s=t.nodes.new('ShaderNodeSeparateXYZ'); r=t.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color=(*FOG,1); r.color_ramp.elements[0].position=.02; r.color_ramp.elements[1].color=(.20,.215,.235,1); r.color_ramp.elements[1].position=.45
nz=t.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=3.2; nz.inputs['Detail'].default_value=7; mp=t.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(1,1,3.2); mm=t.nodes.new('ShaderNodeMix'); mm.data_type='RGBA'; mm.blend_type='MULTIPLY'; mm.inputs[0].default_value=.75
t.links.new(c0.outputs['Generated'],mp.inputs[0]); t.links.new(mp.outputs[0],nz.inputs['Vector']); r2=t.nodes.new('ShaderNodeValToRGB'); r2.color_ramp.elements[0].position=.35; r2.color_ramp.elements[0].color=(.45,.47,.5,1); r2.color_ramp.elements[1].position=.65; r2.color_ramp.elements[1].color=(1.3,1.3,1.3,1); t.links.new(nz.outputs[0],r2.inputs[0]); t.links.new(c0.outputs['Generated'],s.inputs[0]); t.links.new(s.outputs[2],r.inputs[0]); t.links.new(r.outputs[0],mm.inputs[6]); t.links.new(r2.outputs[0],mm.inputs[7]); t.links.new(mm.outputs[2],bg.inputs[0]); bg.inputs[1].default_value=1.5
su=bpy.data.lights.new('s','SUN'); su.energy=.7; su.angle=.5; su.color=(1,.95,.88); so=bpy.data.objects.new('s',su); so.rotation_euler=(math.radians(58),0,math.radians(-62)); sc.collection.objects.link(so)
for x,y,z,e_ in((70.9,122.4,3.6,26),(70.9,127.8,3.15,14),(67,125,6.2,12)):
    l=bpy.data.lights.new('l','AREA'); l.energy=e_; l.size=.8; l.color=(.9,.97,1); o=bpy.data.objects.new('l',l); o.location=(x,y,z); sc.collection.objects.link(o)
for x,y,h,H_ in SMOKE:
    pass
sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=int(ARG[3]); sc.cycles.use_denoising=True; sc.cycles.max_bounces=3; sc.view_settings.view_transform='AgX'; sc.view_settings.exposure=.45; sc.render.resolution_x=960; sc.render.resolution_y=540; sc.render.image_settings.file_format='JPEG'; sc.render.image_settings.quality=88; sc.render.threads_mode='FIXED'; sc.render.threads=10
E_=lambda x,y,h=1.62:(x,y,g(x,y)+h)
VW=dict(door=((70.9,116.2,1.8),(88,40,-6),70),lookout=(E_(80,25,1.75),(120,-300,-70),66),lookw=(E_(60,25,1.75),(-160,-400,-60),66),yard=(E_(98,99),(40,64,2),66),ruin=(E_(40,72),(24,58,5),66),street=(E_(112,34.8,1.75),(172,46,3),66),school=(E_(153,50,1.75),(168,150,4),60),shelter=(E_(158,118),(168,133,2.2),60),hall=((70.9,128.6,2.52),(70.9,118,1.3),66),stair=((67.2,125.6,5.2),(67.2,118,3.9),66),garage=(E_(72,55),(70,44,-3.6),60),shop=(E_(134,36,1.75),(140,46,-3.3),62),bird=((-46,-110,92),(96,92,-8),50),pit=(E_(107.5,100),(111,96,-1.4),60),sheet=(E_(127,82),(132,84,-1.6),60),h12=(E_(118,74),(136,72,5),66))
c=bpy.data.cameras.new('c'); c.sensor_fit='VERTICAL'; c.clip_end=9000; co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co
for n in ARG[2].split(','):
    p,t_,fv=VW[n]; co.location=p; co.rotation_euler=(Vector(t_)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.angle=math.radians(fv); sc.render.filepath=f'{ARG[1]}/v_{n}.jpg'; bpy.ops.render.render(write_still=True)
print('VIEWS DONE')
