"""The Plant: the CC0 crane and tube lamps of Poly Haven (Blender Graphics/cc0_facility), split into the pieces the game moves.
   blender -b --factory-startup --python plant_props.py -- <root>          writes Pla_Props.fbx"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from pkit import *; import bmesh
CC=ROOT+'/Blender Graphics/cc0_facility/'; fresh(); out=[]; K=1.226
def load(asset,want):
    d=CC+asset; g=[f for f in os.listdir(d) if f.endswith('.gltf')][0]; bpy.ops.import_scene.gltf(filepath=f'{d}/{g}'); bpy.context.view_layer.update(); r={}
    for o in list(bpy.data.objects):
        if o in out: continue
        if o.type=='MESH' and o.name in want: o.data=o.data.copy(); mw=o.matrix_world.copy(); o.parent=None; o.data.transform(mw); o.matrix_world=Matrix(); r[o.name]=o
    for o in list(bpy.data.objects):
        if o not in out and o not in r.values(): bpy.data.objects.remove(o)
    return r
def clean(o):
    for s in o.material_slots: w='Pla_P_'+s.material.name.split('.')[0].replace('mounted_fluorescent_lights','tubes').replace('overhead_crane','crane'); s.material=bpy.data.materials.get(w) or bpy.data.materials.new(w)
    while len(o.data.uv_layers)>1: o.data.uv_layers.remove(o.data.uv_layers[-1])
def lod(o,name,near,far):
    for i,r in ((1,far),(0,near)):
        f=o.copy(); f.data=o.data.copy(); bpy.context.scene.collection.objects.link(f)
        if r<1: md=f.modifiers.new('d','DECIMATE'); md.ratio=r; bpy.ops.object.select_all(action='DESELECT'); f.select_set(True); bpy.context.view_layer.objects.active=f; bpy.ops.object.modifier_apply(modifier='d')
        f.name=f.data.name=f'{name}_LOD{i}'; out.append(f); print(f.name,tris(f),end='  ')
    bpy.data.objects.remove(o)
def cut(o,keep,name):
    """a copy with only the loose pieces for which keep(lowest, highest, middle) holds"""
    f=o.copy(); f.data=o.data.copy(); bpy.context.scene.collection.objects.link(f); bm=bmesh.new(); bm.from_mesh(f.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5) if False else None; seen=set(); gone=[]; key={}
    for v in bm.verts: key.setdefault((round(v.co.x,4),round(v.co.y,4),round(v.co.z,4)),[]).append(v)
    for v0 in bm.verts:
        if v0 in seen: continue
        st=[v0]; seen.add(v0); L=[]
        while st:
            v=st.pop(); L.append(v)
            for w in [e.other_vert(v) for e in v.link_edges]+key[(round(v.co.x,4),round(v.co.y,4),round(v.co.z,4))]:
                if w not in seen: seen.add(w); st.append(w)
        z=[v.co.z for v in L]; m=sum((v.co for v in L),V((0,0,0)))/len(L)
        if not keep(min(z),max(z),m): gone+=L
    bmesh.ops.delete(bm,geom=gone,context='VERTS'); bm.to_mesh(f.data); bm.free(); f.name=name; return f
r=load('overhead_crane',('overhead_crane','overhead_crane_winch')); R=Matrix.Rotation(PI/2,4,'Z')@Matrix.Scale(K,4)      # spans y in the Plant
b,w=r['overhead_crane'],r['overhead_crane_winch']; [clean(o) for o in (b,w)]
low=lambda a,z,m: a<-1.6; h=cut(w,low,'hook'); t=cut(w,lambda a,z,m: not low(a,z,m),'trolley'); P=[v.co for v in h.data.vertices]; print('hook z',round(min(p.z for p in P),2),round(max(p.z for p in P),2),'x',round(min(p.x for p in P),2),round(max(p.x for p in P),2))
zs=sorted({round(p.z,1) for p in P}); print('levels',zs)
up=1.45      # the ropes are shorter here: the block hangs higher, over people's heads
for v in h.data.vertices:
    if v.co.z<-2.0: v.co.z+=up
x=[(min(q)+max(q))/2 for q in (([p.co.x for p in h.data.vertices]),([p.co.y for p in h.data.vertices]))]; top=max(v.co.z for v in h.data.vertices); print('hook pivot',round(x[0],3),round(x[1],3),round(top,3))
h.data.transform(R@Matrix.Translation((-x[0],-x[1],-top))); t.data.transform(R@Matrix.Translation((-x[0],-x[1],0))); b.data.transform(R); print('in the plant: pivot below rail level',round(top*K,3)); bpy.data.objects.remove(w)
lod(b,'P_Crane_Bridge',.5,.10); lod(t,'P_Crane_Winch',.5,.10); lod(h,'P_Crane_Hook',.6,.2)
r=load('mounted_fluorescent_lights',('mounted_fluorescent_lights_a','mounted_fluorescent_lights_c'))
for n,o in r.items(): clean(o); P=[v.co for v in o.data.vertices]; c=V(((min(p.x for p in P)+max(p.x for p in P))/2,(min(p.y for p in P)+max(p.y for p in P))/2,max(p.z for p in P))); o.data.transform(Matrix.Scale(1.32,4)@Matrix.Translation(-c)); lod(o,'P_Tube_'+n[-1].upper(),1,.35)
save(out,f'{OUT}/Models/Pla_Props.fbx'); print('\nwrote',len(out),sum(tris(o) for o in out))
