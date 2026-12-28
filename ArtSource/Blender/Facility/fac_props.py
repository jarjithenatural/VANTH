"""Research facility: the CC0 models of Poly Haven that the laboratory uses, as one FBX with a near and a far version each.
   blender -b --factory-startup --python fac_props.py -- <root>          reads Blender Graphics/cc0_facility, writes Fac_Props.fbx"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fkit import *
CC=ROOT+'/Blender Graphics/cc0_facility/'; fresh(); out=[]
# our name: (asset, its pieces, share of the triangles far away)
WANT=[('Microscope','industrial_microscope',['industrial_microscope','industrial_microscope_cable'],.18),('Cart','industrial_storage_cart',None,.2),('Rack','worn_metal_rack',None,.35),('Crate','industrial_pastic_container',None,.25),('Crate_Open','industrial_pastic_container',['industrial_pastic_container'],.3),('Aid_Box','medical_box',None,.3),('Book_Open','binder_notebook',['binder_notebook'],.2),('Book','binder_notebook',['binder_notebook_closed'],.2),('Burner','bunsen_burner',['bunsen_burner'],.25),('Tripod','bunsen_burner',['burner_stand'],.25),
 ('Tube_Stand','chemistry_set',['chemistry_set_test_tube_stand_a'],.25),('Clamp_Stand','chemistry_set',['chemistry_set_clamp_stand','chemistry_set_clamp'],.4),('Dropper_a','chemistry_set',['chemistry_set_bottle_dark_e','chemistry_set_bottle_dark_e_dropper'],.3),('Vial_a','chemistry_set',['chemistry_set_bottle_dark_a','chemistry_set_bottle_dark_a_lid'],.4),('Vial_b','chemistry_set',['chemistry_set_bottle_dark_c','chemistry_set_bottle_dark_c_lid'],.4),('Sconce','industrial_caged_sconce',['industrial_caged_sconce_a'],.3)]
for name,asset,pieces,far in WANT:
    d=CC+asset; g=[f for f in os.listdir(d) if f.endswith('.gltf')][0]; had=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{d}/{g}'); new=[o for o in bpy.data.objects if o not in had]; bpy.context.view_layer.update(); use=[o for o in new if o.type=='MESH' and (pieces is None or o.name.split('.')[0] in pieces)]; assert use and (pieces is None or len(use)==len(pieces)),(name,[o.name for o in new])
    base=use[0].matrix_world.translation.copy() if pieces else V((0,0,0)); bpy.ops.object.select_all(action='DESELECT')
    for o in use: o.data=o.data.copy(); mw=o.matrix_world.copy(); o.parent=None; o.data.transform(Matrix.Translation(-base)@mw); o.matrix_world=Matrix(); o.select_set(True)
    if name=='Clamp_Stand' : pass
    bpy.context.view_layer.objects.active=use[0]; bpy.ops.object.join() if len(use)>1 else None; o=bpy.context.view_layer.objects.active
    for q in new:
        try:
            if q!=o: bpy.data.objects.remove(q)
        except ReferenceError: pass
    P=[v.co for v in o.data.vertices]; lo=V([min(p[i] for p in P) for i in range(3)]); hi=V([max(p[i] for p in P) for i in range(3)]); c=V(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z)); o.data.transform(Matrix.Translation(-c)); print(name,'size',[round(v,3) for v in hi-lo],tris(o),end=' ')
    for i,s in enumerate(o.material_slots): m=s.material; w='Fac_P_'+m.name.split('.')[0]; s.material=bpy.data.materials.get(w) or bpy.data.materials.new(w)
    while len(o.data.uv_layers)>1: o.data.uv_layers.remove(o.data.uv_layers[-1])
    f=o.copy(); f.data=o.data.copy(); bpy.context.scene.collection.objects.link(f); md=f.modifiers.new('d','DECIMATE'); md.ratio=far; bpy.ops.object.select_all(action='DESELECT'); f.select_set(True); bpy.context.view_layer.objects.active=f; bpy.ops.object.modifier_apply(modifier='d'); print('far',tris(f))
    o.name=o.data.name='P_'+name+'_LOD0'; f.name=f.data.name='P_'+name+'_LOD1'; out+=[o,f]
save(out,f'{OUT}/Models/Fac_Props.fbx'); print('wrote',len(out),sum(tris(o) for o in out))
