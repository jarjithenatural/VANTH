"""parts whose surface points inwards: closed parts by their volume, open ones by which side can see further"""
import bpy,sys,os,numpy as np
from mathutils import Vector; from mathutils.bvhtree import BVHTree
a=sys.argv[sys.argv.index('--')+1:]; D=a[0]
for f in a[1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{D}/{f}.fbx'); n=0; bad=[]
    for o in bpy.data.objects:
        if o.type!='MESH' or 'LOD1' in o.name or 'LOD2' in o.name: continue
        m=o.data; V=[v.co.copy() for v in m.vertices]; key={}; idx=[key.setdefault((round(v.x,5),round(v.y,5),round(v.z,5)),i) for i,v in enumerate(V)]; par=list(range(len(V)))
        def r(i):
            while par[i]!=i: par[i]=par[par[i]]; i=par[i]
            return i
        for p in m.polygons:
            q=[idx[i] for i in p.vertices]
            for i in q[1:]: par[r(i)]=r(q[0])
        G={}
        for p in m.polygons: G.setdefault(r(idx[p.vertices[0]]),[]).append(p)
        tree=None
        for g in G.values():
            n+=1; E={}; vol=0.; area=sum(p.area for p in g); c0=V[g[0].vertices[0]]
            for p in g:
                q=[idx[i] for i in p.vertices]
                for i in range(len(q)): e=(q[i],q[(i+1)%len(q)]); E[e]=E.get(e,0)+1
                for i in range(1,len(q)-1): vol+=(V[q[0]]-c0).dot((V[q[i]]-c0).cross(V[q[i+1]]-c0))/6
            opened=sum(1 for e in E if (e[1],e[0]) not in E)
            c=sum((p.center*p.area for p in g),Vector())/max(area,1e-12); inv=False; why=''
            if opened==0: inv=vol<-1e-10; why='closed, volume %.2e'%vol
            elif area>4e-5 and len(g)>=3:
                fl=sum(p.area*(1 if (p.center-c).dot(p.normal)>0 else -1) for p in g)/area; inv=fl<-.6; why='open edges %d, outward share %.2f'%(opened,fl)
            if inv and area>2e-5: bad.append((round(area*1e4,1),o.name,m.materials[g[0].material_index].name if m.materials else '',len(g),[round(x,3) for x in c],why))
    bad.sort(key=lambda b:-b[0]); print('INV',f,n,'parts,',len(bad),'to look at'); [print('INV    ',*b) for b in bad[:14]]
